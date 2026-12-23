import { emptyInput, type PlayerInput, type SimEvent } from '../core/events';
import { FIXED_DT, Simulation } from '../core/Simulation';
import { WEAPON_LIST, WEAPONS } from '../data/weapons';
import { PLAYER_ID, type Team } from '../enemies/Enemy';
import { getLevel } from '../levels';
import { freeLevel, type MatchConfig } from '../match/config';
import { gunner } from '../match/roster';
import type { TeamMatch } from '../match/TeamMatch';
import { matchLoadout, packBotGear, packGear, tally } from './kit';
import { STATES, unpackInput, type Body, type NetEvent, type Tick } from './protocol';
import type { Seat, Session } from './Room';

/** Chama `step` sessenta vezes por segundo e devolve como parar. */
export type Clock = (step: () => void) => () => void;
export const realClock: Clock = (step) => {
  let last = performance.now(), acc = 0;
  // O relógio do sistema acorda tarde; o tempo acumulado mantém a conta certa.
  const id = setInterval(() => {
    const now = performance.now();
    acc = Math.min(acc + (now - last) / 1000, FIXED_DT * 8);
    last = now;
    while (acc >= FIXED_DT) { acc -= FIXED_DT; step(); }
  }, 4);
  return () => clearInterval(id);
};

/** Passos de entrada guardados além disto viram atraso; o excesso é juntado. */
const QUEUE = 6;
/** Um aviso a cada dois passos: trinta por segundo. */
const EVERY = 2;
/** Passos sem notícia (aba escondida, rede travada) até o jogador parar de andar e atirar sozinho. */
const SILENCE = 20;
/** Do que é só de uma pessoa, o que ela não consegue prever sozinha. */
const PRIVATE = new Set<SimEvent['type']>(['playerHit', 'shieldHit', 'flashed', 'shocked', 'playerDeath', 'pickup', 'denied']);
/** Cada aparelho produz estes por conta própria, ou eles não existem em partida livre. */
const LOCAL = new Set<SimEvent['type']>(['grenadeBounce', 'doorEnd', 'propLand', 'objectiveStart', 'objectiveDone', 'enemySpawn']);

interface Line { seat: Seat; team: Team; ready: boolean; gone: boolean; queue: Tick[]; ack: number; idle: number; input: PlayerInput; out: NetEvent[] }

/** A partida de verdade: roda as regras com a entrada de cada pessoa e conta o resultado a todas. */
export class ServerMatch implements Session {
  readonly sim: Simulation;
  private readonly lines: Line[];
  private halt: (() => void) | null = null;
  private tick = 0;

  constructor(match: MatchConfig, seed: number, seats: readonly Seat[], private readonly over: () => void, private readonly clock: Clock = realClock) {
    this.lines = seats.map((seat, i) => ({ seat, team: i > 0 && seat.side === 'rival' ? 1 : 0, ready: false, gone: false, queue: [], ack: 0, idle: 0, input: emptyInput(), out: [] }));
    const loadouts = seats.map((s) => matchLoadout(s.save));
    this.sim = new Simulation(freeLevel(getLevel(match.level), match.skill), loadouts[0]!, seed, match, { crew: this.lines.map((l) => ({ name: l.seat.name, team: l.team })), loadouts });
    this.lines.forEach((l, i) => { l.input.yaw = this.sim.humans[i]!.player.yaw; this.enter(i); });
    this.relay();
  }

  ready(id: number): void { const l = this.line(id); if (l) l.ready = true; this.begin(); }
  input(id: number, ticks: readonly Tick[]): void {
    const l = this.line(id);
    if (l) for (const t of ticks) if (t[0] > (l.queue.at(-1)?.[0] ?? l.ack)) l.queue.push(t);
  }
  leave(id: number): void {
    const i = this.lines.findIndex((l) => l.seat.id === id), l = this.lines[i];
    if (!l || l.gone) return;
    l.gone = true;
    this.sim.dismiss(i);
    if (this.lines.every((q) => q.gone)) { this.stop(); this.over(); } else this.begin();
  }
  stop(): void { this.halt?.(); this.halt = null; }

  private line(id: number): Line | undefined { return this.lines.find((l) => l.seat.id === id && !l.gone); }
  /** Só anda quando todos já carregaram o cenário. */
  private begin(): void { if (!this.halt && this.sim.status === 'running' && this.lines.every((l) => l.ready || l.gone)) this.halt = this.clock(() => this.step()); }

  private step(): void {
    this.sim.step(...this.lines.map((l) => this.next(l)));
    this.relay();
    const done = this.sim.status !== 'running';
    if (done || ++this.tick % EVERY === 0) this.report();
    if (done) { this.stop(); this.over(); }
  }

  /** Entrada deste passo. Sem nada novo, repete o que estava apertado, mas não os toques. */
  private next(l: Line): PlayerInput {
    const { input } = l, late = Math.max(0, l.queue.length - QUEUE);
    input.fireTap = input.aimTap = input.reload = input.inspect = input.quick = false;
    input.slot = input.buy = 0;
    l.idle = l.queue.length ? 0 : l.idle + 1;
    if (l.gone || l.idle > SILENCE) { Object.assign(input, emptyInput(), { yaw: input.yaw, pitch: input.pitch }); return input; }
    // Passos em atraso são juntados sem perder nenhum toque.
    for (let i = 0; i <= late; i++) {
      // Uma compra por passo: juntar duas perderia a primeira.
      if (input.buy && l.queue[0]?.[5]) break;
      const t = l.queue.shift();
      if (!t) break;
      const was: PlayerInput = { ...input };
      unpackInput(t, input);
      input.fireTap ||= was.fireTap; input.aimTap ||= was.aimTap; input.reload ||= was.reload; input.inspect ||= was.inspect; input.quick ||= was.quick; input.slot ||= was.slot; input.buy ||= was.buy;
      l.ack = t[0];
    }
    return input;
  }

  private born(who: number): NetEvent | null {
    const { sim } = this, match = sim.match as TeamMatch;
    if (who >= 0) {
      const e = sim.enemies[who]!;
      return { type: 'born', id: who, member: match.memberOf(who)?.id ?? 0, team: e.team, def: e.def, p: { ...e.pos }, yaw: e.yaw };
    }
    const h = sim.humans[PLAYER_ID - who]!, m = match.memberOf(who);
    const weapon = (h.player.slots[0] ?? h.player.slots[1])!.def.id;
    return m && { type: 'born', id: who, member: m.id, team: h.me.team, def: gunner(weapon as Parameters<typeof gunner>[0], match.board.sides[h.me.team].id), p: { ...h.player.pos }, yaw: h.player.yaw };
  }
  /** Pessoa em campo: ela recebe o lugar, as outras veem o corpo nascer. */
  private enter(i: number): void {
    const { player: p, me } = this.sim.humans[i]!, body = this.born(me.id);
    this.lines[i]!.out.push({ type: 'back', p: { ...p.pos }, yaw: this.lines[i]!.input.yaw });
    if (body) this.lines.forEach((l, j) => { if (j !== i) l.out.push(body); });
  }

  /** Reparte os acontecimentos do passo entre as filas de cada pessoa. */
  private relay(): void {
    const { sim } = this;
    sim.drain().forEach((e, k) => {
      const own = sim.ownerOf(k);
      if (e.type === 'enemySpawn') { const b = this.born(e.id); if (b) for (const l of this.lines) l.out.push(b); return; }
      if (e.type === 'playerSpawn') { this.enter(own); return; }
      // Estouro de barril não tem voo; o de granada cada aparelho já mostra.
      if (LOCAL.has(e.type) || (e.type === 'grenadeBurst' && e.uid >= 0)) return;
      const lob = e.type === 'grenadeThrow' ? sim.grenades.live.find((g) => g.uid === e.uid) : undefined;
      this.lines.forEach((l, i) => {
        if (own <= -2 ? i === -2 - own : false) return;
        if (e.type === 'grenadeThrow') { if (lob) l.out.push({ type: 'lob', id: e.id, how: e.how, mine: i === own, p: { ...lob.pos }, v: { ...lob.vel }, fuse: lob.fuse }); return; }
        if (own < 0 || i === own) { if (own < 0 || PRIVATE.has(e.type)) l.out.push(e); return; }
        const id = PLAYER_ID - own, p = sim.humans[own]!.player;
        if (e.type === 'playerShot') for (const to of e.ends.slice(0, 3)) l.out.push({ type: 'enemyShot', id, from: { x: p.pos.x, y: p.eyeY, z: p.pos.z }, to, hit: false });
        else if (e.type === 'shieldHit') { const x = e.from.x - e.p.x, y = e.from.y - e.p.y, z = e.from.z - e.p.z, d = Math.hypot(x, y, z) || 1; l.out.push({ type: 'impact', p: e.p, n: { x: x / d, y: y / d, z: z / d }, surface: 'metal', byPlayer: false }); }
        else if (e.type === 'footstep') l.out.push({ ...e, player: false });
        else if (e.type === 'pickup' && e.index >= 0) l.out.push({ type: 'taken', index: e.index });
      });
    });
  }

  private report(): void {
    const { sim } = this, match = sim.match as TeamMatch, { board } = match;
    const doors = sim.fixtures.doors.map((d): [number, 1 | -1, number] => [d.open ? 1 : 0, d.side, d.at]), tall = board.members.flatMap((m) => [m.kills, m.deaths]);
    this.lines.forEach((l, i) => {
      if (l.gone) return;
      const h = sim.humans[i]!, p = h.player, bodies: Body[] = [];
      for (const e of sim.enemies) if (e.alive) {
        const sees = e.seesTarget && e.target === h.me;
        bodies.push([e.id, e.pos.x, e.pos.y, e.pos.z, e.yaw, e.aimPitch, e.vel.x, e.vel.z, STATES.indexOf(e.state) | (e.crouched ? 8 : 0) | (sees ? 16 : 0), e.reel, sees ? e.awareness : 0, WEAPON_LIST.indexOf(WEAPONS[e.held]), packBotGear(e.gear), 0]);
      }
      for (const { player: q, me } of sim.humans) if (me !== h.me && q.alive) bodies.push([me.id, q.pos.x, q.pos.y, q.pos.z, q.yaw, q.pitch, q.vel.x, q.vel.z, STATES.indexOf(q.sprinting ? 'patrol' : 'attack') | (q.crouched ? 8 : 0), 0, 0, WEAPON_LIST.indexOf(q.weapon.def), packGear(q), q.guard]);
      const events = l.out;
      l.out = [];
      l.seat.peer.send({ t: 'snap', me: { n: l.ack, p: [p.pos.x, p.pos.y, p.pos.z], v: [p.vel.x, p.vel.y, p.vel.z], hp: p.health, ar: p.armor, wait: match.waitOf(i), c: tally(p), cash: h.shop?.money ?? 0 }, bodies, doors, left: board.left, score: [...board.score], tally: tall, events });
    });
  }
}
