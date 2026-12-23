import type { P3 } from '../core/events';
import { newHit, SIGHT_MASK, SOLID_MASK, type PhysicsWorld } from '../core/physics';

/** Juntas do corpo solto, na ordem usada por `Ragdoll.at`. */
export const JOINTS = ['hips', 'neck', 'head', 'upper_arm_l', 'forearm_l', 'hand_l', 'upper_arm_r', 'forearm_r', 'hand_r', 'thigh_l', 'shin_l', 'foot_l', 'thigh_r', 'shin_r', 'foot_r', 'gun_stock', 'gun_muzzle', 'gun_top'] as const;
export type Joint = (typeof JOINTS)[number];
export const J = Object.fromEntries(JOINTS.map((n, i) => [n, i])) as Record<Joint, number>;

/** Meia espessura de cada junta: distância mínima até o chão e as paredes. */
const RADIUS: readonly number[] = [0.12, 0.13, 0.11, 0.09, 0.06, 0.05, 0.09, 0.06, 0.05, 0.1, 0.075, 0.07, 0.1, 0.075, 0.07, 0.03, 0.03, 0.03];
const BONES: readonly (readonly [Joint, Joint])[] = [
  ['hips', 'thigh_l'], ['hips', 'thigh_r'], ['thigh_l', 'thigh_r'], ['neck', 'upper_arm_l'], ['neck', 'upper_arm_r'], ['upper_arm_l', 'upper_arm_r'], ['hips', 'neck'], ['neck', 'head'],
  ['upper_arm_l', 'forearm_l'], ['forearm_l', 'hand_l'], ['upper_arm_r', 'forearm_r'], ['forearm_r', 'hand_r'], ['thigh_l', 'shin_l'], ['shin_l', 'foot_l'], ['thigh_r', 'shin_r'], ['shin_r', 'foot_r'],
  ['gun_stock', 'gun_muzzle'], ['gun_stock', 'gun_top'], ['gun_muzzle', 'gun_top'],
];
/** Tronco torce um pouco, mas não dobra como pano: distância livre dentro da folga. */
const LOOSE: readonly (readonly [Joint, Joint, number, number])[] = [
  ['thigh_l', 'upper_arm_l', 0.86, 1.08], ['thigh_r', 'upper_arm_r', 0.86, 1.08], ['thigh_l', 'upper_arm_r', 0.88, 1.08], ['thigh_r', 'upper_arm_l', 0.88, 1.08],
  ['head', 'upper_arm_l', 0.75, 1.25], ['head', 'upper_arm_r', 0.75, 1.25], ['head', 'hips', 0.86, 1.06],
];
/** Joelhos e cotovelos não fecham por completo, e os joelhos não se cruzam. */
const APART: readonly (readonly [Joint, Joint, number])[] = [
  ['thigh_l', 'foot_l', 0.36], ['thigh_r', 'foot_r', 0.36], ['upper_arm_l', 'hand_l', 0.24], ['upper_arm_r', 'hand_r', 0.24], ['shin_l', 'shin_r', 0.17], ['foot_l', 'foot_r', 0.16], ['hand_l', 'hips', 0.2], ['hand_r', 'hips', 0.2], ['neck', 'shin_l', 0.42], ['neck', 'shin_r', 0.42],
];
const GRAVITY = 9.8;
const STEP = 1 / 60;
const FRICTION = 0.42;
const MAX_TIME = 6;
const hit = newHit();

/** Corpo solto por pontos ligados (Verlet), com colisão contra o cenário. Só efeito visual: não muda a partida. */
export class Ragdoll {
  /** x, y, z por junta. */
  readonly p: Float64Array;
  private readonly q: Float64Array;
  private readonly rods: { a: number; b: number; lo: number; hi: number; k: number }[] = [];
  private acc = 0;
  private time = 0;
  private still = 0;

  /** `joints`: posições de mundo na pose do instante da morte. `vel`: velocidade do corpo. */
  constructor(joints: readonly P3[], vel: P3, shot: { dir: P3; head: boolean; power: number; blast?: boolean }, private readonly phys: PhysicsWorld, seed: number) {
    this.p = new Float64Array(JOINTS.length * 3);
    this.q = new Float64Array(JOINTS.length * 3);
    joints.forEach((j, i) => { this.p[i * 3] = j.x; this.p[i * 3 + 1] = j.y; this.p[i * 3 + 2] = j.z; });
    const len = (a: number, b: number): number => Math.hypot(this.p[a * 3]! - this.p[b * 3]!, this.p[a * 3 + 1]! - this.p[b * 3 + 1]!, this.p[a * 3 + 2]! - this.p[b * 3 + 2]!);
    for (const [a, b] of BONES) { const d = len(J[a], J[b]); this.rods.push({ a: J[a], b: J[b], lo: d, hi: d, k: 1 }); }
    for (const [a, b, lo, hi] of LOOSE) { const d = len(J[a], J[b]); this.rods.push({ a: J[a], b: J[b], lo: d * lo, hi: d * hi, k: 0.7 }); }
    for (const [a, b, lo] of APART) this.rods.push({ a: J[a], b: J[b], lo: Math.min(lo, len(J[a], J[b])), hi: Infinity, k: 0.5 });
    // Impulso do tiro no alto do corpo; as pernas ficam para trás e o corpo dobra.
    const push = (j: Joint): number => (j === 'head' ? (shot.head ? 1.5 : 0.7) : j === 'neck' || j.startsWith('upper_arm') ? 1 : j === 'hips' ? 0.45 : j.startsWith('gun') ? 0.25 : j.startsWith('foot') ? -0.1 : 0.3);
    const twist = ((seed * 37) % 11) / 11 - 0.5;
    JOINTS.forEach((n, i) => {
      // A explosão pega o corpo inteiro; a diferença entre as partes faz ele girar no ar.
      const k = (shot.blast ? this.uneven(i, seed) : push(n)) * shot.power, side = n.endsWith('_l') ? 1 : n.endsWith('_r') ? -1 : 0;
      const v = [vel.x * 0.9 + shot.dir.x * k - shot.dir.z * side * twist * 1.6, vel.y + shot.dir.y * k * (shot.blast ? 1 : 0.3) - (n.startsWith('shin') ? 0 : 0.3), vel.z * 0.9 + shot.dir.z * k + shot.dir.x * side * twist * 1.6];
      for (let c = 0; c < 3; c++) this.q[i * 3 + c] = this.p[i * 3 + c]! - v[c]! * STEP;
    });
  }

  private uneven(i: number, seed: number): number { return 1 + 0.16 * Math.sin(i * 2.3 + seed * 1.7); }

  /** Outra explosão sacode o corpo já caído. Falso se havia parede no caminho. */
  blow(at: P3, dir: P3, speed: number): boolean {
    const { p, q } = this, y = p[1]! + 0.15;
    if (!this.phys.clear(at.x, at.y, at.z, p[0]!, y, p[2]!, SIGHT_MASK)) return false;
    JOINTS.forEach((_, i) => { const k = speed * this.uneven(i, this.time) * STEP; q[i * 3]! -= dir.x * k; q[i * 3 + 1]! -= dir.y * k; q[i * 3 + 2]! -= dir.z * k; });
    this.time = this.still = 0;
    return true;
  }

  get settled(): boolean { return this.still > 0.5 || this.time > MAX_TIME; }
  at(j: Joint, out: P3): P3 { const i = J[j] * 3; out.x = this.p[i]!; out.y = this.p[i + 1]!; out.z = this.p[i + 2]!; return out; }

  update(dt: number): void {
    this.acc = Math.min(this.acc + dt, STEP * 5);
    while (this.acc >= STEP && !this.settled) { this.acc -= STEP; this.step(); }
  }

  private step(): void {
    const { p, q } = this;
    this.time += STEP;
    let fast = 0;
    for (let i = 0; i < p.length; i += 3) {
      const vx = (p[i]! - q[i]!) * 0.992, vy = (p[i + 1]! - q[i + 1]!) * 0.992, vz = (p[i + 2]! - q[i + 2]!) * 0.992;
      fast = Math.max(fast, vx * vx + vy * vy + vz * vz);
      q[i] = p[i]!; q[i + 1] = p[i + 1]!; q[i + 2] = p[i + 2]!;
      p[i]! += vx; p[i + 1]! += vy - GRAVITY * STEP * STEP; p[i + 2]! += vz;
    }
    // Abaixo de 25 cm/s o corpo é dado como parado.
    this.still = fast < (0.25 * STEP) ** 2 ? this.still + STEP : 0;
    for (let k = 0; k < 3; k++) {
      for (let n = 0; n < 4; n++) this.solve();
      this.bend();
      for (let i = 0; i < JOINTS.length; i++) this.collide(i, k === 2);
    }
  }

  private solve(): void {
    const { p } = this;
    for (const r of this.rods) {
      const a = r.a * 3, b = r.b * 3, dx = p[b]! - p[a]!, dy = p[b + 1]! - p[a + 1]!, dz = p[b + 2]! - p[a + 2]!;
      const d = Math.hypot(dx, dy, dz) || 1e-6, want = d < r.lo ? r.lo : d > r.hi ? r.hi : d;
      if (want === d) continue;
      const k = ((d - want) / d) * 0.5 * r.k;
      p[a]! += dx * k; p[a + 1]! += dy * k; p[a + 2]! += dz * k; p[b]! -= dx * k; p[b + 1]! -= dy * k; p[b + 2]! -= dz * k;
    }
  }

  /** Joelho dobra para a frente e cotovelo para trás, nunca ao contrário. */
  private bend(): void {
    const { p } = this, g = (j: Joint, c: number): number => p[J[j] * 3 + c]!;
    const r = [0, 1, 2].map((c) => g('thigh_r', c) - g('thigh_l', c)), u = [0, 1, 2].map((c) => g('neck', c) - g('hips', c));
    const f = [u[1]! * r[2]! - u[2]! * r[1]!, u[2]! * r[0]! - u[0]! * r[2]!, u[0]! * r[1]! - u[1]! * r[0]!], l = Math.hypot(...f);
    if (l < 1e-4) return;
    for (const [top, mid, end, s] of [['thigh_l', 'shin_l', 'foot_l', -1], ['thigh_r', 'shin_r', 'foot_r', -1], ['upper_arm_l', 'forearm_l', 'hand_l', 1], ['upper_arm_r', 'forearm_r', 'hand_r', 1]] as const) {
      let d = 0;
      for (let c = 0; c < 3; c++) d += (g(mid, c) - (g(top, c) + g(end, c)) / 2) * (f[c]! / l) * -s;
      if (d > 0.015) continue;
      const m = (0.015 - d) * 0.5;
      for (let c = 0; c < 3; c++) { const n = (f[c]! / l) * -s * m; p[J[mid] * 3 + c]! += n; p[J[top] * 3 + c]! -= n * 0.5; p[J[end] * 3 + c]! -= n * 0.5; }
    }
  }

  private collide(i: number, last: boolean): void {
    const { p, q, phys } = this, a = i * 3, r = RADIUS[i]!;
    const dx = p[a]! - q[a]!, dy = p[a + 1]! - q[a + 1]!, dz = p[a + 2]! - q[a + 2]!, d = Math.hypot(dx, dy, dz);
    // Trajeto do passo: impede atravessar parede fina.
    if (d > 1e-5 && phys.raycast(q[a]!, q[a + 1]!, q[a + 2]!, dx / d, dy / d, dz / d, d + r, SOLID_MASK, hit, false)) {
      const into = dx * hit.nx + dy * hit.ny + dz * hit.nz;
      if (into < 0) {
        const gap = (q[a]! + (dx / d) * hit.dist - p[a]!) * hit.nx + (q[a + 1]! + (dy / d) * hit.dist - p[a + 1]!) * hit.ny + (q[a + 2]! + (dz / d) * hit.dist - p[a + 2]!) * hit.nz + r;
        if (gap > 0) { p[a]! += hit.nx * gap; p[a + 1]! += hit.ny * gap; p[a + 2]! += hit.nz * gap; }
      }
    }
    // Apoio no piso, com atrito.
    if (phys.raycast(p[a]!, p[a + 1]! + 0.45, p[a + 2]!, 0, -1, 0, 0.45 + r, SOLID_MASK, hit, false) && hit.ny > 0.4) {
      p[a + 1] = p[a + 1]! + 0.45 - hit.dist + r;
      if (last) { q[a]! += (p[a]! - q[a]!) * FRICTION; q[a + 2]! += (p[a + 2]! - q[a + 2]!) * FRICTION; q[a + 1] = Math.min(q[a + 1]!, p[a + 1]!) + (p[a + 1]! - Math.min(q[a + 1]!, p[a + 1]!)) * 0.9; }
    }
  }
}
