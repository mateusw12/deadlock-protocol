import type { PlayerInput, SimEvent } from '../core/events';
import { FIXED_DT, Simulation, type Human } from '../core/Simulation';
import { WEAPON_LIST } from '../data/weapons';
import type { GrenadeId } from '../data/grenades';
import { Enemy, PLAYER_ID, type Team } from '../enemies/Enemy';
import { getLevel } from '../levels';
import { freeLevel, type MatchConfig } from '../match/config';
import { Scoreboard, type Member } from '../match/Scoreboard';
import { sidesOf } from '../match/squads';
import type { Killer, MatchState } from '../match/TeamMatch';
import type { SaveData } from '../persistence/save';
import { matchLoadout, settle, tally, unpackGear } from './kit';
import { packInput, STATES, type Body, type ClientMsg, type NetEvent, type ServerMsg, type Snap } from './protocol';

type Load = Extract<ServerMsg, { t: 'load' }>;
interface Past { n: number; x: number; y: number; z: number; vx: number; vy: number; vz: number; c: number[] }

/** Quanto do erro de posição some a cada aviso; o resto some nos próximos, sem tranco. */
const EASE = 0.3;
/** Erro grande é outra história (renascer, empurrão perdido): vai direto. */
const SNAP = 1.5;
/** Diferença de velocidade que só uma explosão explica. */
const SHOVE = 2;
const HISTORY = 120;
/** Limite para adiantar os outros corpos até o instante deste jogador. */
const LEAD = 0.15;

/** Qual convidado é este aparelho e se ele joga pelo time que o servidor chama de 1. */
function seatOf({ guests, you }: Load): { mine: number; flip: boolean } { const mine = guests.findIndex((g) => g.id === you); return { mine, flip: mine > 0 && guests[mine]!.side === 'rival' }; }
/** A partida do ponto de vista deste aparelho. */
export const matchFor = (l: Load): MatchConfig => ({ ...l.match, squad: seatOf(l).flip ? sidesOf(l.match.squad)[1].id : l.match.squad });

class RemoteMatch implements MatchState {
  readonly board: Scoreboard;
  wait = 0;
  killer: Killer = null;
  /** Participante de cada corpo daqui. */
  readonly seats = new Map<number, number>();
  constructor(readonly config: MatchConfig, crew: readonly { name: string; team: Team }[], mine: number) { this.board = new Scoreboard(config.perTeam, config.minutes * 60, sidesOf(config.squad), crew, crew[mine]); }
  memberOf(body: number): Member | null { const m = this.seats.get(body); return m === undefined ? null : this.board.members[m] ?? null; }
}

/** A mesma partida vista deste aparelho: o próprio jogador anda e atira na hora; o resto chega do servidor. O time daqui é sempre o 0. */
export class Replica extends Simulation {
  override match: RemoteMatch;
  /** Já chegou o primeiro aviso: antes disso ninguém se mexe. */
  live = false;
  private n = 0;
  private readonly past: Past[] = [];
  private readonly inbox: Snap[] = [];
  /** Compras que o servidor ainda não descontou. */
  private spent: { n: number; paid: number }[] = [];
  /** Corpo daqui para cada identidade do servidor. */
  private readonly local = new Map<number, Enemy>();
  private readonly flip: boolean;
  private readonly mine: number;

  constructor(load: Load, save: SaveData, private readonly send: (m: ClientMsg) => void) {
    const { match, guests } = load, { mine, flip } = seatOf(load), loadout = matchLoadout(save);
    super(freeLevel(getLevel(match.level), match.skill), loadout, load.seed, undefined, { crew: [{ name: guests[mine]!.name, team: 0 }], loadouts: [loadout], index: mine });
    this.flip = flip; this.mine = mine;
    const team = (g: (typeof guests)[number], i: number): Team => ((i > 0 && g.side === 'rival') !== flip ? 1 : 0);
    this.match = new RemoteMatch(matchFor(load), guests.map((g, i) => ({ name: g.name, team: team(g, i) })), mine);
    this.fixtures.mirror = true;
    this.drain();
  }

  receive(s: Snap): void { this.inbox.push(s); }
  /** Carregou e quer começar. */
  ready(): void { this.send({ t: 'ready' }); }

  override step(input: PlayerInput): void {
    if (this.status !== 'running') return;
    for (const s of this.inbox) this.take(s, input);
    this.inbox.length = 0;
    if (!this.live) return;
    const dt = FIXED_DT, h = this.humans[0]!, p = h.player;
    this.time += dt;
    input.buy ||= h.shop!.take();
    this.send({ t: 'input', ticks: [packInput(++this.n, input)] });
    // A compra vale já aqui; o servidor a refaz no mesmo passo e, se não puder, manda `denied`.
    const paid = input.buy ? h.shop!.buy(input.buy, h.emit) : null;
    if (paid !== null) this.spent.push({ n: this.n, paid });
    input.buy = 0;
    if (p.alive) { p.update(dt, input, h.emit); this.attack(h, dt, input); }
    input.fireTap = input.aimTap = input.reload = input.inspect = input.quick = false;
    input.slot = 0;
    this.past.push({ n: this.n, x: p.pos.x, y: p.pos.y, z: p.pos.z, vx: p.vel.x, vy: p.vel.y, vz: p.vel.z, c: tally(p) });
    if (this.past.length > HISTORY) this.past.shift();
    for (const s of this.grenades.update(dt)) { this.emit(s); if (s.type === 'grenadeBurst' && s.id === 'frag') this.fixtures.blast(s.p, null as never); }
    this.fixtures.update(dt, [p], this.enemies, this.grenades.live);
    h.nearUse = p.alive ? this.fixtures.prompt(p.pos, p.yaw) : null;
    this.sync(h);
    for (const e of this.enemies) if (e.alive) e.coast(dt);
    this.phys.step();
    this.match.board.left = Math.max(0, this.match.board.left - dt);
  }

  /** Quem se fere é decisão do servidor; aqui o tiro só aparece. */
  override hurtEnemy(): void { /* chega como evento */ }
  /** A granada sai quando o servidor confirma, para todos verem o mesmo voo. */
  protected override lob(_h: Human, _id: GrenadeId): void { /* chega como `lob` */ }

  private team(t: Team): Team { return this.flip ? (t === 0 ? 1 : 0) : t; }
  /** Lugar no placar: aqui o nosso time vem primeiro. */
  private member(i: number): number { const k = this.match.config.perTeam; return this.flip ? (i + k) % (k * 2) : i; }

  private take(s: Snap, input: PlayerInput): void {
    this.live = true;
    for (const e of s.events) this.on(e, input);
    const { board } = this.match, p = this.player;
    board.left = s.left;
    for (const t of [0, 1] as const) board.score[this.team(t)] = s.score[t];
    for (let i = 0; i < board.members.length; i++) { const m = board.members[this.member(i)]!; m.kills = s.tally[i * 2] ?? 0; m.deaths = s.tally[i * 2 + 1] ?? 0; }
    this.match.wait = s.me.wait;
    this.spent = this.spent.filter((b) => b.n > s.me.n);
    this.humans[0]!.shop!.money = this.spent.reduce((m, b) => m - b.paid, s.me.cash);
    s.doors.forEach(([open, side, at], i) => this.fixtures.turn(i, open === 1, side, at));
    // Os corpos chegam no passado; adianta-os até o instante em que este jogador já está.
    const lead = Math.min(LEAD, Math.max(0, this.n - s.me.n) * FIXED_DT);
    for (const b of s.bodies) this.move(b, lead);
    if (p.alive) { p.health = Math.max(1e-3, s.me.hp); p.armor = s.me.ar; this.settle(s.me); }
    if (this.status === 'running' && board.over) this.status = 'over';
  }

  private move(b: Body, lead: number): void {
    const [id, x, y, z, yaw, pitch, vx, vz, bits, reel, aware, held, gear, guard] = b, e = this.local.get(id);
    if (e?.alive) e.mirror({ x: x + vx * lead, y, z: z + vz * lead, yaw, pitch, vx, vz, state: STATES[bits & 7] ?? 'patrol', crouched: (bits & 8) !== 0, reel, seen: (bits & 16) !== 0, aware, held: WEAPON_LIST[held]?.id ?? e.held, gear: unpackGear(gear, guard) });
  }

  /** Compara o que o servidor viu no passo `n` com o que se previu aqui e corrige a diferença. */
  private settle(me: Snap['me']): void {
    while (this.past.length && this.past[0]!.n < me.n) this.past.shift();
    const q = this.past[0], p = this.player;
    if (!q || q.n !== me.n) return;
    const dx = me.p[0] - q.x, dy = me.p[1] - q.y, dz = me.p[2] - q.z, off = Math.hypot(dx, dy, dz), k = off > SNAP ? 1 : EASE;
    const vx = me.v[0] - q.vx, vy = me.v[1] - q.vy, vz = me.v[2] - q.vz, shoved = Math.hypot(vx, vz) > SHOVE;
    const d = me.c.map((v, i) => v - (q.c[i] ?? 0)), counted = d.some((v) => v !== 0);
    if (off > 2e-3) { p.pos.x += dx * k; p.pos.y += dy * k; p.pos.z += dz * k; }
    if (shoved) { p.vel.x += vx; p.vel.y += vy; p.vel.z += vz; if (vy > 0) p.grounded = false; }
    if (counted) settle(p, d);
    // O passado guardado recebe a mesma correção: senão o próximo aviso a cobraria de novo.
    for (const o of this.past) {
      if (off > 2e-3) { o.x += dx * k; o.y += dy * k; o.z += dz * k; }
      if (shoved) { o.vx += vx; o.vy += vy; o.vz += vz; }
      if (counted) o.c = o.c.map((v, i) => v + d[i]!);
    }
  }

  private on(e: NetEvent, input: PlayerInput): void {
    const p = this.player;
    const body = (id: number): number => this.local.get(id)?.id ?? -9, author = (id: number): number => (id === PLAYER_ID - this.mine ? PLAYER_ID : body(id));
    switch (e.type) {
      case 'born': {
        const b = new Enemy(this.enemies.length, { kind: e.def.kind, p: [e.p.x, e.p.y, e.p.z], yaw: e.yaw, patrol: [], group: 'match', alerted: false }, this.phys, this.nav, this.level, this.rng, { team: this.team(e.team), def: e.def });
        this.enemies.push(b);
        this.local.set(e.id, b);
        this.match.seats.set(b.id, this.member(e.member));
        this.emit({ type: 'enemySpawn', id: b.id });
        return;
      }
      case 'back': {
        const first = !this.time;
        p.respawn(e.p, e.yaw);
        // `respawn` já afasta do piso; o servidor mandou a altura final.
        p.pos.y = e.p.y;
        this.past.length = 0;
        input.yaw = e.yaw; input.pitch = 0;
        this.sync(this.humans[0]!);
        if (!first) this.emit({ type: 'playerSpawn' });
        return;
      }
      case 'lob': {
        const g = this.grenades.throw(e.id, e.p, e.p, e.v);
        g.fuse = e.fuse;
        this.emit({ type: 'grenadeThrow', id: e.id, uid: g.uid, how: e.how, from: e.mine ? undefined : e.p });
        return;
      }
      case 'enemyHit': if (e.id !== PLAYER_ID - this.mine) this.emit({ ...e, id: body(e.id), by: author(e.by) }); return;
      case 'enemyDeath': {
        const b = this.local.get(e.id);
        if (!b?.alive) return;
        b.die(this.phys);
        this.local.delete(e.id);
        this.emit({ ...e, id: b.id, by: author(e.by) });
        return;
      }
      case 'enemyShot': { const b = this.local.get(e.id); if (b) { b.firing = 0.12; this.emit({ ...e, id: b.id }); } return; }
      case 'enemySpotted': case 'enemyStunned': if (this.local.has(e.id)) this.emit({ ...e, id: body(e.id) }); return;
      case 'kill': {
        const by = e.by === null ? null : this.member(e.by), victim = this.member(e.victim), k = by === null || by === victim ? null : this.match.board.members[by]!;
        if (this.match.board.members[victim]?.human) this.match.killer = k && { name: k.name, team: k.team, weapon: e.weapon };
        this.emit({ ...e, by, victim });
        return;
      }
      case 'playerDeath': p.health = 0; p.fall(); this.sync(this.humans[0]!); break;
      case 'denied': p.arm(e, this.humans[0]!.emit); this.past.length = 0; return;
      case 'pickup': case 'taken': if (e.index >= 0) this.pickupsTaken[e.index] = true; break;
      case 'restock': this.pickupsTaken[e.index] = false; break;
      case 'matchOver': this.match.board.over = true; this.emit({ ...e, winner: e.winner === null ? null : this.team(e.winner) }); return;
      case 'grenadeBurst': this.fixtures.blast(e.p, null as never); break;
      case 'glass': case 'tyre': case 'lamp': case 'propGone': case 'belt': this.fixtures.apply(e); return;
    }
    this.emit(e as SimEvent);
  }
}
