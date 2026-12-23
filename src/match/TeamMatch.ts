import type { Author } from '../core/Simulation';
import type { P3, PlayerInput, SimEvent } from '../core/events';
import { SIGHT_MASK, type PhysicsWorld } from '../core/physics';
import type { Rng } from '../core/rng';
import type { EnemyDef } from '../data/enemies';
import { angle } from '../enemies/doctrine';
import type { Enemy, TargetView, Team } from '../enemies/Enemy';
import type { NavGrid } from '../enemies/nav';
import type { EnemySpawn, LevelDef } from '../levels/types';
import type { MatchConfig } from './config';
import { profileOf } from './roster';
import { Scoreboard, SOLO, type Crew, type Member } from './Scoreboard';
import { around, openYaw, pickBases, pickSpawn } from './spawns';
import { sidesOf } from './squads';

/** Segundos no chão antes de voltar e protegido depois. */
export const RESPAWN = 4;
export const SHIELDED = 2;
/** Quantos andam juntos nas dificuldades com estratégia. */
const FIRETEAM = 3;

/** O que a partida usa da simulação. */
export interface MatchWorld {
  level: LevelDef;
  nav: NavGrid;
  phys: PhysicsWorld;
  rng: Rng;
  me: TargetView & { safe: boolean };
  /** Todas as pessoas, na ordem de `Crew`; `me` é a primeira. */
  people: readonly (TargetView & { safe: boolean })[];
  /** Lista viva de alvos: quem cai sai dela. */
  targets: TargetView[];
  /** `crew`: assunto só dessa pessoa. */
  emit(e: SimEvent, crew?: number): void;
  spawn(s: EnemySpawn, team: Team, def: EnemyDef): Enemy;
  revive(at: P3, yaw: number, crew?: number): void;
  finish(): void;
}

interface Seat { member: Member; body: TargetView | null; downFor: number; safeFor: number; last: P3 | null }
export type Killer = { name: string; team: Team; weapon: Author['weapon'] } | null;
/** O que a interface lê de uma partida, local ou em rede. */
export interface MatchState {
  readonly board: Scoreboard;
  readonly config: Readonly<MatchConfig>;
  /** Segundos até o jogador voltar, ou zero se está de pé. */
  readonly wait: number;
  /** Quem derrubou o jogador por último. */
  readonly killer: Killer;
  memberOf(body: number): Member | null;
}
/** `wings`: onde cada um se posiciona antes de entrar; `go`: quando o ataque começa, prontos ou não. */
interface Push { at: P3; until: number; who: Set<number>; wings?: Map<number, P3>; go: number }

/** Mata-mata em times: nascer, cair, voltar, contar e mandar os bots atrás de combate. */
export class TeamMatch implements MatchState {
  readonly board: Scoreboard;
  /** Cópia da escolha do jogador; não muda durante a partida. */
  readonly config: Readonly<MatchConfig>;
  /** Quem derrubou cada pessoa por último. */
  readonly killers: Killer[] = [];
  /** Pessoas que saíram e não voltam ao campo. */
  private readonly left = new Set<number>();
  private readonly seats: Seat[];
  private readonly byBody = new Map<number, Seat>();
  private readonly push: [Push | null, Push | null] = [null, null];
  private readonly nextPush: [number, number];
  private time = 0;
  private warned = false;

  constructor(config: MatchConfig, private readonly w: MatchWorld, crew: readonly Crew[] = SOLO) {
    this.config = { ...config };
    this.board = new Scoreboard(config.perTeam, config.minutes * 60, sidesOf(config.squad), crew);
    this.seats = this.board.members.map((member) => ({ member, body: null, downFor: 0, safeFor: 0, last: null }));
    this.nextPush = [w.rng.range(8, 16), w.rng.range(8, 16)];
    const bases = pickBases(w.nav, w.phys, w.rng);
    let foes: P3[] = [bases[1]];
    for (const team of [0, 1] as const) {
      const spots = around(w.nav, w.phys, w.rng, bases[team], foes, config.perTeam);
      foes = spots;
      this.seats.filter((s) => s.member.team === team).forEach((s, i) => this.enter(s, spots[i]!));
    }
  }

  /** Tempo até o jogador voltar, ou zero se está de pé. */
  get wait(): number { return this.waitOf(0); }
  waitOf(crew: number): number { const s = this.seats.find((q) => q.member.crew === crew)!; return s.body ? 0 : Math.max(0, RESPAWN - s.downFor); }
  get killer(): Killer { return this.killers[0] ?? null; }
  memberOf(body: number): Member | null { return this.byBody.get(body)?.member ?? null; }

  private enter(s: Seat, at: P3): void {
    const { w } = this, yaw = openYaw(w.phys, at), { member: m } = s;
    s.last = { ...at };
    s.downFor = 0;
    s.safeFor = SHIELDED;
    if (m.human) {
      const me = w.people[m.crew]!;
      w.revive(at, yaw, m.crew);
      s.body = me;
      me.safe = true;
      if (!w.targets.includes(me)) w.targets.push(me);
    } else {
      const def = profileOf(m.seat, this.board.sides[m.team].id), e = w.spawn({ kind: def.kind, p: [at.x, at.y, at.z], yaw, patrol: [], group: 'match', alerted: false }, m.team, def);
      e.safe = true;
      s.body = e;
    }
    this.byBody.set(s.body.id, s);
  }

  /** Tira uma pessoa da partida; o lugar dela fica vazio. */
  retire(crew: number): void {
    const s = this.seats.find((q) => q.member.crew === crew), i = s?.body ? this.w.targets.indexOf(s.body) : -1;
    this.left.add(crew);
    if (i >= 0) this.w.targets.splice(i, 1);
    if (s) s.body = null;
  }

  /** Alguém caiu. */
  fell(victim: TargetView, by: Author, head: boolean): void {
    const s = this.byBody.get(victim.id);
    if (!s?.body) return;
    const k = by.who === victim ? null : this.memberOf(by.who.id);
    s.body = null;
    s.downFor = 0;
    const i = this.w.targets.indexOf(victim);
    if (i >= 0) this.w.targets.splice(i, 1);
    this.board.kill(k?.id ?? null, s.member.id);
    if (s.member.human) this.killers[s.member.crew] = k ? { name: k.name, team: k.team, weapon: by.weapon } : null;
    this.w.emit({ type: 'kill', by: k?.id ?? null, victim: s.member.id, weapon: by.weapon, head });
  }

  update(dt: number, inputs: readonly PlayerInput[]): void {
    this.time += dt;
    if (this.board.tick(dt)) {
      this.w.emit({ type: 'matchOver', winner: this.board.winner });
      this.w.finish();
      return;
    }
    if (!this.warned && this.board.left <= 60) { this.warned = true; this.w.emit({ type: 'lastMinute' }); }
    for (const s of this.seats) {
      if (s.body) { if (s.safeFor > 0 && (s.safeFor -= dt) <= 0) this.expose(s.body); continue; }
      if (this.left.has(s.member.crew)) continue;
      s.downFor += dt;
      if (s.downFor < RESPAWN) continue;
      const { targets, nav, phys, rng } = this.w;
      this.enter(s, pickSpawn(nav, phys, rng, targets.filter((t) => t.team !== s.member.team), targets.map((t) => t.pos), s.last));
      const input = inputs[s.member.crew];
      if (!input) continue;
      // A mira é da entrada: sem isto o jogador voltaria olhando para onde caiu.
      input.yaw = openYaw(phys, s.last!);
      input.pitch = 0;
      input.slot = 0;
      input.reload = input.inspect = input.quick = false;
      this.w.emit({ type: 'playerSpawn' }, s.member.crew);
    }
    for (const team of [0, 1] as const) this.command(team);
  }

  private expose(b: TargetView): void { (b as { safe: boolean }).safe = false; }
  private bots(team: Team): Enemy[] { return this.w.targets.filter((t) => t.team === team && !this.w.people.includes(t as MatchWorld['me'])) as Enemy[]; }
  private foe(team: Team): TargetView | null {
    const all = this.w.targets.filter((t) => t.team !== team);
    return all.length ? this.w.rng.pick(all) : null;
  }

  /** De tempos em tempos, parte do time avança junto. */
  private command(team: Team): void {
    const p = this.push[team];
    if (p && this.time > p.until) this.push[team] = null;
    if (this.time < this.nextPush[team]) return;
    const plan = this.w.level.difficulty.doctrine;
    this.nextPush[team] = this.time + this.w.rng.range(...(plan?.push ?? [18, 36] as const));
    const bots = this.bots(team), foe = this.foe(team);
    if (bots.length < 2 || !foe) return;
    if (plan) { this.pincer(team, bots.filter((e) => !e.seesTarget), foe); return; }
    const lead = this.w.rng.pick(bots), at = this.near(foe.pos, 8);
    if (!at) return;
    const d = (e: Enemy): number => Math.hypot(e.pos.x - lead.pos.x, e.pos.z - lead.pos.z);
    const who = bots.sort((a, b) => d(a) - d(b)).slice(0, this.w.rng.int(2, 4));
    this.push[team] = { at, until: this.time + 18, who: new Set(who.map((e) => e.id)), go: 0 };
    for (const e of who) e.reroute();
  }

  /** Ataque combinado: duas alas se posicionam em lados diferentes, fora da vista, e entram juntas. */
  private pincer(team: Team, bots: readonly Enemy[], foe: TargetView): void {
    const { rng, phys } = this.w, at = this.near(foe.pos, 5);
    if (bots.length < 2 || !at) return;
    const hidden = (p: P3): boolean => !phys.clear(p.x, p.y + 1.5, p.z, foe.pos.x, foe.eyeY, foe.pos.z, SIGHT_MASK);
    const dist = (e: Enemy, p: P3): number => Math.hypot(e.pos.x - p.x, e.pos.z - p.z);
    const spots: P3[] = [];
    for (let i = 0; i < 24 && spots.length < 2; i++) {
      const a = rng.range(0, Math.PI * 2), r = rng.range(13, 20), p = this.near({ x: at.x + Math.cos(a) * r, y: at.y, z: at.z + Math.sin(a) * r }, 2);
      if (p && (hidden(p) || i > 15) && spots.every((q) => angle(p, q, at) > 1.2)) spots.push(p);
    }
    const [one, two] = spots;
    if (!one || !two) return;
    // Cada um vai pela ala mais próxima, sem deixar nenhuma vazia.
    const order = [...bots].sort((p, q) => dist(p, one) - dist(p, two) - (dist(q, one) - dist(q, two))), half = Math.ceil(order.length / 2);
    const wings = new Map(order.map((e, i) => [e.id, i < half ? one : two]));
    this.push[team] = { at, until: this.time + 28, who: new Set(wings.keys()), wings, go: this.time + 12 };
    for (const e of bots) e.reroute();
  }
  /** Todos os que restam já estão na posição combinada, ou o tempo de espera acabou. */
  private ready(p: Push, team: Team): boolean {
    if (this.time < p.go && this.bots(team).some((e) => { const w = p.wings?.get(e.id); return w && !e.seesTarget && Math.hypot(e.pos.x - w.x, e.pos.z - w.z) > 5; })) return false;
    p.go = 0;
    return true;
  }

  /** Com estratégia, ninguém anda sozinho: cada trio segue o primeiro dele, ou nulo se este é quem guia. */
  private leader(e: Enemy): Enemy | null {
    const bots = this.bots(e.team).sort((a, b) => a.id - b.id), i = bots.indexOf(e), lead = bots[i - (i % FIRETEAM)];
    return lead && lead !== e ? lead : null;
  }

  /** Para onde um bot sem alvo vai agora. */
  goal(e: Enemy): P3 | null {
    const { rng, nav, people } = this.w, mates = people.filter((p) => p.team === e.team && p.alive), push = this.push[e.team], wing = push?.wings?.get(e.id);
    if (push && wing && !this.ready(push, e.team)) return Math.hypot(e.pos.x - wing.x, e.pos.z - wing.z) > 3 ? wing : null;
    if (push?.who.has(e.id) && Math.hypot(e.pos.x - push.at.x, e.pos.z - push.at.z) > 5) return this.near(push.at, 4);
    const lead = this.w.level.difficulty.doctrine ? this.leader(e) : null;
    if (lead) return Math.hypot(e.pos.x - lead.pos.x, e.pos.z - lead.pos.z) > 6 ? this.near(lead.pos, 5) : null;
    const luck = rng.next();
    if (mates.length && luck < 0.2) return this.near(mates[e.id % mates.length]!.pos, 7);
    const foe = this.foe(e.team);
    // Uma ideia vaga de onde está a briga, nunca a posição exata.
    if (foe && luck < 0.8) return this.near(foe.pos, 13);
    for (let i = 0; i < 8; i++) {
      const n = nav.open[rng.int(0, nav.open.length - 1)]!, d = Math.hypot(nav.px[n]! - e.pos.x, nav.pz[n]! - e.pos.z);
      if (d > 12 && d < 60) return { x: nav.px[n]!, y: nav.py[n]!, z: nav.pz[n]! };
    }
    return null;
  }

  private near(p: P3, r: number): P3 | null {
    const { rng, nav } = this.w;
    for (let i = 0; i < 8; i++) {
      const a = rng.range(0, Math.PI * 2), k = r * Math.sqrt(rng.next()), n = nav.nearest(p.x + Math.cos(a) * k, p.y, p.z + Math.sin(a) * k, 1.5, 2.5);
      if (n >= 0) { const q = nav.point(n); return { x: q[0], y: q[1], z: q[2] }; }
    }
    return null;
  }
}
