import { beforeAll, describe, expect, it } from 'vitest';
import type { P3 } from '../src/core/events';
import { initPhysics, PhysicsWorld } from '../src/core/physics';
import { JOINTS, Ragdoll, type Joint } from '../src/enemies/Ragdoll';
import { LevelBuilder } from '../src/levels/builder';
import { getLevel } from '../src/levels';

const POSE: Record<Joint, readonly [number, number, number]> = {
  hips: [0, 0.95, 0], neck: [0, 1.46, 0], head: [0, 1.62, 0], upper_arm_l: [-0.18, 1.42, 0], forearm_l: [-0.36, 1.2, -0.12], hand_l: [-0.2, 1.2, -0.34], upper_arm_r: [0.18, 1.42, 0], forearm_r: [0.36, 1.2, 0], hand_r: [0.2, 1.2, -0.2],
  thigh_l: [-0.09, 0.92, 0], shin_l: [-0.12, 0.51, -0.04], foot_l: [-0.13, 0.1, 0.02], thigh_r: [0.09, 0.92, 0], shin_r: [0.12, 0.51, -0.04], foot_r: [0.13, 0.1, 0.02], gun_stock: [0.15, 1.3, 0], gun_muzzle: [0.15, 1.3, -0.6], gun_top: [0.15, 1.42, -0.1],
};
const joints = (dy = 0): P3[] => JOINTS.map((n) => { const [x, y, z] = POSE[n]; return { x, y: y + dy, z }; });
const world = (build: (b: LevelBuilder) => void): PhysicsWorld => { const b = new LevelBuilder(); build(b); return new PhysicsWorld({ ...getLevel(0), solids: b.solids, props: [], terminals: [], gates: [] }); };
const drop = (phys: PhysicsWorld, dir: P3, vel: P3 = { x: 0, y: 0, z: 0 }, dy = 0, seed = 1): Ragdoll => { const r = new Ragdoll(joints(dy), vel, { dir, head: false, power: 2.4 }, phys, seed); for (let i = 0; i < 360 && !r.settled; i++) r.update(1 / 60); return r; };
const at = (r: Ragdoll, j: Joint): P3 => r.at(j, { x: 0, y: 0, z: 0 });

describe('corpo solto', () => {
  beforeAll(initPhysics);

  it('termina deitado no chão, sem flutuar nem afundar, em qualquer direção de tiro', () => {
    const phys = world((b) => b.floor(-20, -20, 20, 20, 'concrete'));
    for (let k = 0; k < 8; k++) {
      const a = (k * Math.PI) / 4, r = drop(phys, { x: Math.cos(a), y: 0, z: Math.sin(a) }, { x: 0, y: 0, z: -k * 0.6 }, 0, k);
      expect(r.settled).toBe(true);
      for (const j of ['hips', 'neck', 'head', 'gun_muzzle'] as const) expect(at(r, j).y, `${j} no tiro ${k}`).toBeLessThan(0.42);
      for (const j of JOINTS) expect(at(r, j).y, `${j} no tiro ${k}`).toBeGreaterThan(0);
    }
  });

  it('preserva o comprimento dos ossos', () => {
    const r = drop(world((b) => b.floor(-20, -20, 20, 20, 'concrete')), { x: 0, y: 0, z: 1 });
    const d = (a: P3, b: P3): number => Math.hypot(a.x - b.x, a.y - b.y, a.z - b.z), rest = joints();
    for (const [a, b] of [['thigh_l', 'shin_l'], ['shin_r', 'foot_r'], ['upper_arm_l', 'forearm_l'], ['hips', 'neck']] as const) expect(d(at(r, a), at(r, b))).toBeCloseTo(d(rest[JOINTS.indexOf(a)]!, rest[JOINTS.indexOf(b)]!), 1);
  });

  it('não atravessa parede e cai do parapeito até o piso de baixo', () => {
    const wall = drop(world((b) => b.floor(-20, -20, 20, 20, 'concrete').block(0.6, 0, -20, 0.7, 4, 20, 'concrete')), { x: 1, y: 0, z: 0 }, { x: 4, y: 0, z: 0 });
    for (const j of JOINTS) expect(at(wall, j).x, j).toBeLessThan(0.62);
    const fall = drop(world((b) => b.floor(-20, -20, 20, 20, 'concrete').block(-6, 2.8, -6, 0.2, 3, 6, 'concrete')), { x: 1, y: 0, z: 0 }, { x: 5, y: 0, z: 0 }, 3);
    expect(at(fall, 'hips').y).toBeLessThan(0.6);
  });
});
