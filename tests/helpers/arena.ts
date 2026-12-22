import { emptyInput, type PlayerInput, type SimEvent } from '../../src/core/events';
import { FIXED_DT, Simulation } from '../../src/core/Simulation';
import { computeStats } from '../../src/data/stats';
import type { EnemyKind } from '../../src/data/enemies';
import { getLevel } from '../../src/levels';
import { LevelBuilder } from '../../src/levels/builder';
import type { EnemySpawn, V3 } from '../../src/levels/types';
import type { Loadout } from '../../src/player/Player';

export const foe = (x: number, z: number, yaw = 0, kind: EnemyKind = 'scout', patrol: V3[] = []): EnemySpawn => ({ kind, p: [x, 0, z], yaw, patrol, group: 'start', alerted: false });

/** Piso vazio de 40 × 40 m, com o jogador na origem olhando para -Z. */
export class Arena {
  readonly sim: Simulation;
  readonly input: PlayerInput = emptyInput();
  readonly events: SimEvent[] = [];

  constructor(spawns: EnemySpawn[], loadout: Partial<Loadout> = {}, build: (b: LevelBuilder) => void = () => undefined, health = 1) {
    const b = new LevelBuilder();
    b.floor(-20, -20, 20, 20, 'concrete');
    build(b);
    const level = {
      ...getLevel(0), solids: b.solids, props: b.props, fixtures: b.fixtures, lights: [], shafts: [], terminals: [], gates: [], pickups: [], spawns,
      bounds: { min: [-20, -2, -20] as V3, max: [20, 6, 20] as V3 }, start: { p: [0, 0, 0] as V3, yaw: 0 }, exit: { p: [18, 0, 18] as V3, r: 1 },
      objectives: [{ type: 'reach' as const, label: 'fim', zone: { p: [18, 0, 18] as V3, r: 1 }, reward: 0 }], difficulty: { reaction: 1, accuracy: 1, health },
    };
    this.sim = new Simulation(level, { primary: null, stats: computeStats({}), ...loadout }, 7);
    this.sim.drain();
    // A campanha varia o nascimento; aqui cada um fica exatamente onde o teste pediu.
    this.sim.enemies.forEach((e, i) => { const [x, y, z] = this.sim.nav.point(this.sim.nav.nearest(...spawns[i]!.p, 2.5)); Object.assign(e.pos, { x, y, z }); Object.assign(e.home, e.pos); });
  }

  /** Avança o tempo com a entrada atual, ou até a condição valer. */
  run(seconds: number, until: () => boolean = () => false): boolean {
    for (let i = 0; i < Math.round(seconds / FIXED_DT); i++) {
      this.sim.step(this.input);
      this.events.push(...this.sim.drain());
      if (until()) return true;
    }
    return false;
  }
  of<T extends SimEvent['type']>(type: T): Extract<SimEvent, { type: T }>[] { return this.events.filter((e): e is Extract<SimEvent, { type: T }> => e.type === type); }
  /** Troca para a faca e espera o saque. */
  draw(): this { this.input.slot = 3; this.run(0.6); this.events.length = 0; return this; }
  /** Põe o jogador a `d` metros do inimigo 0, de frente para ele; `yaw` 0 deixa o inimigo de costas. */
  face(d: number, yaw: number): this {
    const e = this.sim.enemies[0]!;
    Object.assign(this.sim.player.pos, { x: e.pos.x, z: e.pos.z + d });
    e.yaw = yaw;
    return this;
  }
  slash(): void { this.input.fire = true; this.run(FIXED_DT); this.input.fire = false; this.run(0.15); }
  stab(): void { this.input.aim = true; this.run(FIXED_DT); this.input.aim = false; this.run(0.25); }
}
