import type { P3, PlayerInput } from '../../core/events';
import type { Author } from '../../core/Simulation';
import type { Enemy, TargetView, Team } from '../../enemies/Enemy';
import type { MatchWorld } from '../TeamMatch';
import { ARENAS, baseSpots, siteAt, type Area, type Arena } from './arenas';
import { CATALOG, fighterDef, outfit, shopping, unfit, type Outfit, type Purchase, type Refusal } from './arsenal';
import { BombMatch, type BombEvent, type Site } from './BombMatch';
import type { BombConfig } from './config';
import { DEFUSE_RANGE, PER_TEAM } from './rules';
import { SOLID_MASK } from '../../core/physics';
import { Tactics, type Bot } from './Tactics';
import { Tally } from './Tally';

export interface BombWorld extends MatchWorld {
  /** Tira o jogador de campo, para partidas só de bots. */
  bench(): void;
  equip(o: Outfit): void;
  /** Explosão da bomba plantada em `at`. */
  explode(at: P3): void;
}

/** Lugar do jogador na partida. */
export const HUMAN = 0;
/** Quanto à frente o jogador põe a bomba, em metros. */
const PLACE = 0.55;
/** Segundos olhando a própria queda, e a do aliado assistido, antes de passar a outro. */
const FALL_VIEW = 2;
const LOSS_VIEW = 1.5;
/** Mais rápido que isto não é estar parado. */
const STILL = 0.2;
const flat = (a: P3, b: P3): number => Math.hypot(a.x - b.x, a.z - b.z);
const reach = (a: P3, b: P3, r: number): boolean => flat(a, b) <= r && Math.abs(a.y - b.y) < 1;

/** Partida com bomba dentro da simulação: monta as rodadas, avisa quedas à regra e entrega as ordens aos bots. */
export class BombPlay {
  readonly rules: BombMatch;
  readonly config: BombConfig;
  /** Números da partida para o placar. */
  readonly tally = new Tally();
  /** Meio de cada ponto. */
  readonly sites: Readonly<Record<Site, P3>>;
  private readonly arena: Arena;
  private readonly tactics: Tactics;
  /** Quem está em campo nesta rodada, por lugar na partida. */
  private readonly bodies = new Map<number, TargetView>();
  /** Lugar na partida de cada corpo, inclusive de quem já caiu. */
  private readonly seats = new Map<number, number>();
  private bots: Bot[] = [];
  /** Aliado que o jogador caído assiste. */
  watching: Enemy | null = null;
  /** Segundos desde que o jogador caiu. */
  downFor = 0;
  private switchIn = 0;
  private clicked = false;
  private yaw = 0;
  /** Rumo em que o jogador nasceu nesta rodada, até a mira dele receber. */
  private facing: number | null = null;

  constructor(config: BombConfig, private readonly w: BombWorld) {
    const arena = ARENAS[w.level.id];
    if (!arena) throw new Error(`Cenário sem pontos de bomba: ${w.level.id}`);
    this.arena = arena;
    const mid = (a: Area): P3 => ({ x: (a.x0 + a.x1) / 2, y: a.y, z: (a.z0 + a.z1) / 2 });
    this.sites = { A: mid(arena.sites.A), B: mid(arena.sites.B) };
    this.config = { ...config };
    this.rules = new BombMatch(w.rng, config.side);
    this.tactics = new Tactics(w, this.rules, arena, config.skill);
    if (config.watch) w.bench();
    this.relay();
  }

  get friendlyFire(): boolean { return this.config.friendlyFire; }
  /** Participante dono de um corpo. */
  memberOf(body: number): number | null { return this.seats.get(body) ?? null; }
  bodyOf(id: number): TargetView | null { return this.bodies.get(id) ?? null; }

  goal(e: Enemy): P3 | null {
    const bot = this.bots.find((b) => b.body === e);
    return bot ? this.tactics.goal(e, bot) : null;
  }

  fell(victim: TargetView, by: Author, head: boolean): void {
    const id = this.seats.get(victim.id);
    if (id === undefined || this.bodies.get(id) !== victim) return;
    const killer = by.who === victim ? null : this.memberOf(by.who.id);
    this.remove(id);
    this.tally.kill(killer, id, head, this.rules);
    this.rules.kill(killer, id, victim.pos);
    this.tactics.fell(id);
    this.w.emit({ type: 'kill', by: killer, victim: id, weapon: by.weapon, head });
  }

  /** Vitrine do jogador: tudo o que existe, com o motivo do que não dá para levar agora. */
  get offers(): readonly (Purchase & { refused: Refusal | null })[] { return CATALOG.map((p) => ({ ...p, refused: this.refusal(p) })); }
  private refusal({ id, price }: Purchase): Refusal | null {
    const { rules } = this, m = rules.members[HUMAN]!;
    if (rules.phase !== 'buy' || this.config.watch) return 'closed';
    return unfit(id, m.items, rules.sideOf(m.team)) ?? (price > rules.money(HUMAN) ? 'money' : null);
  }
  /** O jogador compra e já veste. Falso se não pôde. */
  purchase(id: string): boolean {
    const p = CATALOG.find((q) => q.id === id);
    if (!p || this.refusal(p) || !this.rules.buy(HUMAN, id, p.price)) return false;
    this.w.equip(outfit(this.rules.members[HUMAN]!.items));
    return true;
  }

  /** Um bot gastou uma granada. */
  spend(body: number, item: string): void { const id = this.memberOf(body); if (id !== null) this.rules.use(id, item); }

  /** O que o jogador pode fazer com a bomba de onde está. */
  get chance(): 'plant' | 'defuse' | null {
    const { me } = this.w, { bomb, phase, action } = this.rules;
    if (this.bodies.get(HUMAN) !== me || (action && action.by !== HUMAN)) return null;
    if (bomb.state === 'carried') return phase === 'live' && bomb.by === HUMAN && siteAt(this.arena, me.pos) ? 'plant' : null;
    return bomb.state === 'planted' && phase === 'planted' && this.rules.sideOf(me.team) === 'defense' && reach(me.pos, bomb.at, DEFUSE_RANGE) ? 'defuse' : null;
  }

  /** Comandos que valem agora: na compra ninguém sai do lugar nem atira, e quem planta ou desarma está com as mãos ocupadas. */
  limit(input: PlayerInput): PlayerInput {
    const buying = this.rules.phase === 'buy', busy = input.interact && this.chance !== null;
    if (!buying && !busy) return input;
    const out: PlayerInput = { ...input, right: 0, forward: 0, jump: false, sprint: false, fire: false, fireTap: false, quick: false };
    if (busy) Object.assign(out, { aim: false, aimTap: false, interact: false, reload: false, inspect: false, slot: 0 });
    // Ações de um toque já foram entregues na cópia.
    input.slot = 0;
    input.reload = input.inspect = input.quick = false;
    return out;
  }

  /** Chão logo à frente do jogador, ou sob ele se houver algo no caminho. */
  private ahead(): P3 {
    const { me, phys } = this.w, { x, y, z } = me.pos, at = { x: x - Math.sin(this.yaw) * PLACE, y, z: z - Math.cos(this.yaw) * PLACE };
    return phys.clear(x, y + 0.3, z, at.x, y + 0.3, at.z, SOLID_MASK) ? at : { x, y, z };
  }

  /** Recolher ao passar; plantar e desarmar com o botão apertado. */
  private act(input: PlayerInput): void {
    const { me } = this.w, { rules } = this, { bomb } = rules;
    if (this.bodies.get(HUMAN) !== me) return;
    if (bomb.state === 'dropped' && reach(me.pos, bomb.at, Infinity)) rules.pickup(HUMAN, flat(me.pos, bomb.at));
    const what = input.interact ? this.chance : null, still = Math.hypot(me.vel.x, me.vel.y, me.vel.z) < STILL;
    if (what === 'plant') rules.plant(HUMAN, siteAt(this.arena, me.pos), this.ahead(), still);
    else if (what === 'defuse' && bomb.state === 'planted') rules.defuse(HUMAN, flat(me.pos, bomb.at), still);
    else rules.release(HUMAN);
  }

  /** Caído, o jogador acompanha um aliado; atirar passa ao próximo e mirar volta ao anterior. */
  private spectate(dt: number, input: PlayerInput): void {
    if (this.w.me.alive) { this.watching = null; this.downFor = 0; this.switchIn = FALL_VIEW; this.clicked = true; return; }
    this.downFor += dt;
    if (!this.watching || !this.watching.alive) this.switchIn -= dt;
    const click = input.fire || input.aim, fresh = click && !this.clicked;
    this.clicked = click;
    if (!fresh && (this.watching?.alive || this.switchIn > 0)) return;
    const list = this.bots.filter((b) => this.config.watch || b.team === this.w.me.team).map((b) => b.body);
    if (!list.length) return;
    const now = this.watching, at = now ? list.indexOf(now) : -1, from = now?.pos ?? this.w.me.pos;
    // Quem estava na tela caiu, ou ainda não havia ninguém: o mais perto.
    const next = at < 0 ? list.reduce((p, q) => (flat(q.pos, from) < flat(p.pos, from) ? q : p)) : list[(at + (input.fire ? 1 : list.length - 1)) % list.length]!;
    if (next === now) return;
    this.watching = next;
    this.switchIn = LOSS_VIEW;
    input.yaw = next.yaw;
    input.pitch = -0.15;
  }

  update(dt: number, input: PlayerInput): void {
    this.rules.update(dt);
    this.relay();
    if (this.facing !== null) {
      // A mira é da entrada: sem isto o jogador nasceria olhando para onde olhava antes.
      input.yaw = this.facing;
      input.pitch = 0;
      this.facing = null;
      this.w.emit({ type: 'playerSpawn' });
    }
    this.yaw = input.yaw;
    this.act(input);
    this.spectate(dt, input);
    const { bomb } = this.rules;
    this.tactics.carrier = bomb.state === 'carried' ? this.bodyOf(bomb.by) : null;
    this.tactics.update(dt, this.bots);
  }

  private relay(): void {
    for (const event of this.rules.drain()) {
      this.react(event);
      this.w.emit({ type: 'bomb', event });
    }
  }

  private react(e: BombEvent): void {
    this.tally.on(e, this.rules);
    if (e.type === 'exploded') this.w.explode(e.at);
    if (e.type === 'round') this.deploy();
    else if (e.type === 'phase' && e.phase === 'live') {
      for (const b of this.bodies.values()) (b as { safe: boolean }).safe = false;
      this.tactics.go(this.bots);
    } else if (e.type === 'matchEnd') this.w.finish();
  }

  private remove(id: number): void {
    const body = this.bodies.get(id);
    this.bodies.delete(id);
    this.bots = this.bots.filter((b) => b.id !== id);
    const i = body ? this.w.targets.indexOf(body) : -1;
    if (i >= 0) this.w.targets.splice(i, 1);
  }

  /** Nova rodada: sai quem sobrou, os bots compram e todos nascem protegidos na base do seu lado. */
  private deploy(): void {
    for (const b of this.bots) b.body.die(this.w.phys);
    for (const id of [...this.bodies.keys()]) this.remove(id);
    this.seats.clear();
    for (const team of [0, 1] as const) this.enter(team);
    this.tactics.plan(this.bots);
  }

  private enter(team: Team): void {
    const { w, rules } = this, side = rules.sideOf(team), base = this.arena.bases[side], spots = baseSpots(w.nav, w.rng, base, PER_TEAM);
    // De frente para o meio do mapa.
    const yaw = Math.atan2(-((this.arena.sites.A.x0 + this.arena.sites.B.x1) / 2 - (base.x0 + base.x1) / 2), -((this.arena.sites.A.z0 + this.arena.sites.B.z1) / 2 - (base.z0 + base.z1) / 2));
    rules.members.filter((f) => f.team === team).forEach(({ id }, seat) => {
      const at = spots[seat]!;
      let body: TargetView;
      if (id === HUMAN && !this.config.watch) {
        w.equip(outfit(rules.members[id]!.items));
        w.revive(at, yaw);
        this.facing = yaw;
        w.me.safe = true;
        w.targets.push(w.me);
        body = w.me;
      } else {
        for (const p of shopping(seat, rules.money(id), rules.members[id]!.items, side, w.level.difficulty.doctrine !== undefined)) rules.buy(id, p.id, p.price);
        const def = fighterDef(rules.members[id]!.items, rules.squads[team]), e = w.spawn({ kind: def.kind, p: [at.x, at.y, at.z], yaw, patrol: [], group: 'match', alerted: false }, team, def);
        Object.assign(e.nades, outfit(rules.members[id]!.items).grenades);
        e.safe = true;
        this.bots.push({ id, team, body: e });
        body = e;
      }
      this.bodies.set(id, body);
      this.seats.set(body.id, id);
    });
  }
}
