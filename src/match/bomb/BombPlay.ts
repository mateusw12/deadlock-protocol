import type { P3 } from '../../core/events';
import type { Author } from '../../core/Simulation';
import type { Enemy, TargetView, Team } from '../../enemies/Enemy';
import type { MatchWorld } from '../TeamMatch';
import { ARENAS, baseSpots, type Arena } from './arenas';
import { fighterDef, shopping } from './arsenal';
import { BombMatch, type BombEvent } from './BombMatch';
import type { BombConfig } from './config';
import { PER_TEAM } from './rules';
import { Tactics, type Bot } from './Tactics';

export interface BombWorld extends MatchWorld {
  /** Tira o jogador de campo, para partidas só de bots. */
  bench(): void;
}

/** Partida com bomba dentro da simulação: monta as rodadas, avisa quedas à regra e entrega as ordens aos bots. */
export class BombPlay {
  readonly rules: BombMatch;
  readonly config: BombConfig;
  private readonly arena: Arena;
  private readonly tactics: Tactics;
  /** Quem está em campo nesta rodada, por lugar na partida. */
  private readonly bodies = new Map<number, TargetView>();
  /** Lugar na partida de cada corpo, inclusive de quem já caiu. */
  private readonly seats = new Map<number, number>();
  private bots: Bot[] = [];

  constructor(config: BombConfig, private readonly w: BombWorld) {
    const arena = ARENAS[w.level.id];
    if (!arena) throw new Error(`Cenário sem pontos de bomba: ${w.level.id}`);
    this.arena = arena;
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
    this.rules.kill(killer, id, victim.pos);
    this.tactics.fell(id);
    this.w.emit({ type: 'kill', by: killer, victim: id, weapon: by.weapon, head });
  }

  update(dt: number): void {
    this.rules.update(dt);
    this.relay();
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
      if (id === 0 && !this.config.watch) {
        w.revive(at, yaw);
        w.me.safe = true;
        w.targets.push(w.me);
        body = w.me;
      } else {
        for (const p of shopping(seat, rules.money(id), rules.members[id]!.items, side)) rules.buy(id, p.id, p.price);
        const def = fighterDef(rules.members[id]!.items, rules.squads[team]), e = w.spawn({ kind: def.kind, p: [at.x, at.y, at.z], yaw, patrol: [], group: 'match', alerted: false }, team, def);
        e.safe = true;
        this.bots.push({ id, team, body: e });
        body = e;
      }
      this.bodies.set(id, body);
      this.seats.set(body.id, id);
    });
  }
}
