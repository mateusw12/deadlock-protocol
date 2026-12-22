import type { V3 } from './types';

/** Entorno das fases abertas: o que se vê além do muro. Não tem colisão nem entra no pré-cálculo de luz. */

/** `homes` janelas soltas, `office` janelas em fita, `shed` chapa com nervuras, `plain` liso, `leaf` copa, `box` contêiner. */
export type Look = 'plain' | 'homes' | 'office' | 'shed' | 'leaf' | 'box';
/** Prisma tem a cumeeira ao longo do lado X; copa é uma bola irregular. */
export type Form = 'box' | 'gable' | 'cyl' | 'blob';
export interface Piece { form: Form; look: Look; p: V3; s: V3; ry: number; rz: number; tint: number; seed: number }
export interface Rect { x0: number; z0: number; x1: number; z1: number }
/** Mancha pintada no chão. `dash` tracejado ao longo do lado maior. */
export interface Paint extends Rect { color: number; dash?: number }

export interface Surroundings {
  pieces: Piece[];
  paint: Paint[];
  /** Cor do terreno sem pintura e altura dele. */
  ground: number;
  y: number;
  /** Onde o chão é cortado para dar lugar à água. */
  shore?: number;
  /** Fração das janelas acesas. */
  lit: number;
  /** Distância em que a névoa toma conta. */
  haze: number;
  hills: { tint: number; h: number };
  /** Brilho do conjunto, para casar com o contraste da fase. */
  gain: number;
}

/** Raio da área desenhada, em volta do centro da fase. */
export const REACH = 390;
export const RIDGE = 330;
/** Altura do morro no horizonte em cada direção. */
export const ridge = (a: number, h: number): number => h * (0.62 + 0.2 * Math.sin(a * 3 + 1.1) + 0.12 * Math.sin(a * 7 + 0.4) + 0.06 * Math.sin(a * 17));

const ROAD = 0x4b4d50, WALK = 0x8a8780, LINE = 0xd6d1c0;
const WALLS = [0xb8a688, 0xc9c1ae, 0xa3aeb0, 0xb09a8c, 0x86594e, 0xbdb7a8, 0x8c9a88, 0xa99a7e, 0x7f8a92, 0x94705e];
const TILES = [0x84493a, 0x764030, 0x8c5440, 0x684236];
const SHEDS = [0x8fa0a6, 0xa6a08f, 0x6f8790, 0xb0aca0, 0x7d8c74, 0x9a8468];
const LEAVES = [0x3c4a2a, 0x46522e, 0x344428, 0x4e5632];

class Yard implements Surroundings {
  pieces: Piece[] = [];
  paint: Paint[] = [];
  private n = 0;
  private s: number;
  constructor(seed: number, public ground: number, public y: number, public lit: number, public haze: number, public hills: Surroundings['hills'], private readonly keep: readonly Rect[]) { this.s = seed; }
  shore?: number;
  gain = 0.8;

  rnd(a = 0, b = 1): number { this.s = (this.s + 0x6d2b79f5) | 0; let t = Math.imul(this.s ^ (this.s >>> 15), 1 | this.s); t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; return a + (b - a) * (((t ^ (t >>> 14)) >>> 0) / 4294967296); }
  pick<T>(list: readonly T[]): T { return list[Math.floor(this.rnd() * list.length)]!; }

  add(form: Form, look: Look, x: number, y: number, z: number, sx: number, sy: number, sz: number, tint: number, ry = 0, rz = 0): void {
    this.pieces.push({ form, look, p: [x, this.y + y + sy / 2, z], s: [sx, sy, sz], ry, rz, tint, seed: (this.n++ * 0.6180339) % 1 });
  }
  /** Ponto livre: fora da área jogável e do mar. */
  free(x: number, z: number, m = 0): boolean {
    return (this.shore === undefined || x > this.shore + m) && !this.keep.some((k) => x > k.x0 - m && x < k.x1 + m && z > k.z0 - m && z < k.z1 + m);
  }
  /** Encolhe o lote até ele não tocar a área jogável. */
  fit(r: Rect, min: number): Rect | null {
    const o = { ...r };
    if (this.shore !== undefined) o.x0 = Math.max(o.x0, this.shore + 8);
    for (const k of this.keep) {
      if (o.x0 >= k.x1 || o.x1 <= k.x0 || o.z0 >= k.z1 || o.z1 <= k.z0) continue;
      const cut = [k.x0 - o.x0, o.x1 - k.x1, k.z0 - o.z0, o.z1 - k.z1], best = cut.indexOf(Math.max(...cut));
      if (best === 0) o.x1 = k.x0; else if (best === 1) o.x0 = k.x1; else if (best === 2) o.z1 = k.z0; else o.z0 = k.z1;
    }
    return o.x1 - o.x0 >= min && o.z1 - o.z0 >= min ? o : null;
  }

  street(x0: number, z0: number, x1: number, z1: number, walk = 2): void {
    const alongX = x1 - x0 > z1 - z0, cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;
    if (walk) this.paint.push({ x0: x0 - walk, z0: z0 - walk, x1: x1 + walk, z1: z1 + walk, color: WALK });
    this.paint.push({ x0, z0, x1, z1, color: ROAD });
    this.paint.push(alongX ? { x0, z0: cz - 0.12, x1, z1: cz + 0.12, color: LINE, dash: 3 } : { x0: cx - 0.12, z0, x1: cx + 0.12, z1, color: LINE, dash: 3 });
  }

  tree(x: number, z: number, h = this.rnd(5.5, 9)): void {
    const w = h * this.rnd(0.55, 0.75), t = this.pick(LEAVES);
    this.add('cyl', 'plain', x, 0, z, 0.32, h * 0.5, 0.32, 0x5a4a3a);
    this.add('blob', 'leaf', x, h * 0.32, z, w, h * 0.62, w, t, this.rnd(0, 6));
    this.add('blob', 'leaf', x + w * 0.26, h * 0.28, z + this.rnd(-0.2, 0.2) * w, w * 0.62, h * 0.42, w * 0.62, t, this.rnd(0, 6));
    this.add('blob', 'leaf', x - w * 0.24, h * 0.36, z - this.rnd(-0.2, 0.2) * w, w * 0.58, h * 0.4, w * 0.58, t, this.rnd(0, 6));
  }
  lamp(x: number, z: number, dx: number, dz: number): void {
    this.add('box', 'plain', x, 0, z, 0.16, 8, 0.16, 0x5f6466);
    this.add('box', 'plain', x + dx * 0.9, 7.9, z + dz * 0.9, dx ? 2 : 0.12, 0.1, dz ? 2 : 0.12, 0x5f6466); this.add('box', 'plain', x + dx * 1.7, 7.75, z + dz * 1.7, dx ? 0.7 : 0.28, 0.14, dz ? 0.7 : 0.28, 0xc8c8bc);
  }
  car(x: number, z: number, alongX: boolean): void {
    const t = this.pick([0x9aa0a4, 0x7a2f28, 0x2f4a60, 0xd8d6cc, 0x3a3d3f, 0x5c6b58]), [l, w] = alongX ? [4.2, 1.75] : [1.75, 4.2], [cl, cw] = alongX ? [2.2, 1.55] : [1.55, 2.2];
    this.add('box', 'plain', x, 0.3, z, l, 0.62, w, t); this.add('box', 'plain', x, 0.9, z, cl, 0.55, cw, 0x22292d); this.add('box', 'plain', x, 1.42, z, cl * 0.94, 0.06, cw * 0.94, t); this.add('box', 'plain', x, 0.04, z, l * 0.86, 0.3, w * 0.94, 0x17191a);
  }

  /** Prédio de laje: platibanda, casa de máquinas, caixa-d'água e antena. */
  block(r: Rect, floors: number, look: Look = 'homes', tint = this.pick(WALLS)): void {
    const w = r.x1 - r.x0, d = r.z1 - r.z0, cx = (r.x0 + r.x1) / 2, cz = (r.z0 + r.z1) / 2, h = floors * 3.1 + 0.5;
    this.add('box', look, cx, 0, cz, w, h, d, tint);
    for (const k of [-1, 1]) { this.add('box', 'plain', cx, h, cz + k * (d / 2 - 0.1), w + 0.24, 0.7, 0.32, tint); this.add('box', 'plain', cx + k * (w / 2 - 0.1), h, cz, 0.32, 0.7, d, tint); }
    if (Math.min(w, d) > 7) {
      const ox = this.rnd(-0.22, 0.22) * w, oz = this.rnd(-0.22, 0.22) * d;
      this.add('box', 'plain', cx + ox, h, cz + oz, 3.4, 2.5, 3, tint);
      if (this.rnd() < 0.7) this.add('cyl', 'plain', cx - ox + 0.6, h, cz - oz, 1.9, 1.5, 1.9, this.rnd() < 0.6 ? 0x3f6f9a : 0xa8aaa6);
      if (this.rnd() < 0.5) { this.add('box', 'plain', cx + ox, h + 2.5, cz + oz, 0.08, 3.6, 0.08, 0x6a6e70); this.add('box', 'plain', cx + ox, h + 5.2, cz + oz, 1.3, 0.06, 0.06, 0x6a6e70); }
    }
  }
  /** Sobrado de telhado de barro. */
  house(r: Rect, floors: number): void {
    const w = r.x1 - r.x0, d = r.z1 - r.z0, cx = (r.x0 + r.x1) / 2, cz = (r.z0 + r.z1) / 2, h = floors * 2.9 + 0.3, along = w >= d;
    this.add('box', 'homes', cx, 0, cz, w, h, d, this.pick(WALLS));
    this.add('gable', 'plain', cx, h, cz, (along ? w : d) + 0.9, Math.min(w, d) * 0.27, (along ? d : w) + 0.9, this.pick(TILES), along ? 0 : Math.PI / 2);
  }
  /** Galpão industrial com lanternim, portões e janelas altas. */
  shed(r: Rect, h: number, tint = this.pick(SHEDS)): void {
    const w = r.x1 - r.x0, d = r.z1 - r.z0, cx = (r.x0 + r.x1) / 2, cz = (r.z0 + r.z1) / 2, along = w >= d, L = along ? w : d, S = along ? d : w, ry = along ? 0 : Math.PI / 2;
    this.add('box', 'shed', cx, 0, cz, w, h, d, tint);
    this.add('gable', 'shed', cx, h, cz, L + 0.8, S * 0.16, S + 0.8, 0x8b8f8e, ry);
    this.add('gable', 'shed', cx, h + S * 0.13, cz, L * 0.8, S * 0.05, S * 0.16, 0x7a7f80, ry);
    const n = Math.max(1, Math.floor(L / 9));
    for (let i = 0; i < n; i++) for (const k of [-1, 1]) {
      const o = ((i + 0.5) / n - 0.5) * L, q = k * (S / 2 + 0.03);
      if ((i + (k > 0 ? 1 : 0)) % 2) this.add('box', 'box', cx + (along ? o : q), 0, cz + (along ? q : o), along ? 4 : 0.14, 4.2, along ? 0.14 : 4, 0x565d60);
    }
  }
  silo(x: number, z: number, d: number, h: number, tint = 0xb8bab4): void { this.add('cyl', 'shed', x, 0, z, d, h, d, tint); this.add('cyl', 'plain', x, h, z, d * 0.7, d * 0.12, d * 0.7, 0x8d9090); this.add('box', 'plain', x + d / 2 + 0.2, 0, z, 0.5, h + 1, 0.6, 0x6f7476); }
  chimney(x: number, z: number, h: number, tint = 0x9a6a58): void { this.add('cyl', 'plain', x, 0, z, h * 0.11, h * 0.5, h * 0.11, tint); this.add('cyl', 'plain', x, h * 0.5, z, h * 0.085, h * 0.5, h * 0.085, tint); this.add('cyl', 'plain', x, h * 0.93, z, h * 0.1, h * 0.04, h * 0.1, 0xd8d4c8); }
  /** Caixa-d'água elevada. */
  tank(x: number, z: number, h: number): void { for (const [a, b] of [[-1, -1], [1, -1], [-1, 1], [1, 1]] as const) this.add('box', 'plain', x + a * 1.8, 0, z + b * 1.8, 0.35, h, 0.35, 0x70767a); this.add('cyl', 'shed', x, h, z, 5.6, 4.6, 5.6, 0xa9b4b8); this.add('cyl', 'plain', x, h + 4.6, z, 3.4, 0.7, 3.4, 0x8f999c); }
  crane(x: number, z: number, s: number, tint: number): void {
    for (const a of [-7, 7]) for (const c of [-4, 4]) this.add('box', 'plain', x + a * s, 0, z + c * s, 1.1 * s, 28 * s, 1.1 * s, tint);
    this.add('box', 'plain', x, 27.2 * s, z, 16 * s, 1.6 * s, 9.4 * s, tint); this.add('box', 'plain', x + 10 * s, 29.4 * s, z, 58 * s, 1.3 * s, 2.4 * s, tint); this.add('box', 'plain', x, 29 * s, z, 1.2 * s, 14 * s, 3 * s, tint);
    this.add('box', 'plain', x + 14 * s, 35.8 * s, z, 30 * s, 0.4 * s, 0.4 * s, tint, 0, -0.42); this.add('box', 'plain', x - 6 * s, 35.8 * s, z, 16 * s, 0.4 * s, 0.4 * s, tint, 0, 0.75);
  }
  stack(x: number, z: number, n: number, alongZ: boolean, len = 6): void { for (let k = 0; k < n; k++) this.add('box', 'box', x, k * 2.6, z, alongZ ? 2.44 : len, 2.56, alongZ ? len : 2.44, this.pick([0x9c3f2c, 0x2f5676, 0x47684a, 0xb08032, 0x868b88, 0x2f6b6b])); }

  /** Quarteirões em grade: ruas, calçadas, postes, carros e lotes preenchidos por `fill`. */
  grid(o: { x: number; z: number; w: number; d: number; road: number; reach: number }, fill: (lot: Rect, dist: number) => void, lot: number): void {
    const px = o.w + o.road, pz = o.d + o.road, nx = Math.ceil(o.reach / px), nz = Math.ceil(o.reach / pz);
    const line = (x0: number, z0: number, x1: number, z1: number): void => this.street(x0, z0, x1, z1, 2);
    for (let i = -nx; i <= nx; i++) line(o.x + i * px - o.road / 2, o.z - o.reach, o.x + i * px + o.road / 2, o.z + o.reach);
    for (let j = -nz; j <= nz; j++) line(o.x - o.reach, o.z + j * pz - o.road / 2, o.x + o.reach, o.z + j * pz + o.road / 2);
    for (let i = -nx; i < nx; i++) for (let j = -nz; j < nz; j++) {
      const x0 = o.x + i * px + o.road / 2 + 2, z0 = o.z + j * pz + o.road / 2 + 2, x1 = x0 + o.w - 4, z1 = z0 + o.d - 4, dist = Math.hypot((x0 + x1) / 2 - o.x, (z0 + z1) / 2 - o.z);
      if (dist > o.reach) continue;
      this.paint.push({ x0, z0, x1, z1, color: 0x7d796e });
      const n = Math.max(1, Math.round((x1 - x0) / lot));
      for (let k = 0; k < n; k++) for (const half of [0, 1]) {
        const a = x0 + (k / n) * (x1 - x0), mid = (z0 + z1) / 2, r = this.fit({ x0: a + 0.05, z0: half ? mid + 1.5 : z0, x1: a + (x1 - x0) / n - 0.05, z1: half ? z1 : mid - 1.5 }, 5);
        if (r) fill(r, dist);
      }
      if (dist > 190) continue;
      for (let q = 6; q < o.w - 6; q += 17) if (this.free(x0 + q, z0 - 1.2, 2)) { this.lamp(x0 + q, z0 - 1.2, 0, -1); if (this.rnd() < 0.6) this.car(x0 + q + 6, z0 - 3.4, true); }
      for (let q = 6; q < o.d - 6; q += 9) if (this.free(x0 - 1.2, z0 + q, 2)) { if (this.rnd() < 0.55) this.tree(x0 - 1.1, z0 + q, this.rnd(4.5, 7)); else if (this.rnd() < 0.5) this.car(x0 - 3.4, z0 + q, false); }
    }
  }
}

/** Galpão 12: distrito industrial com estrada na frente do portão. */
function warehouseYard(): Surroundings {
  const y = new Yard(1201, 0x6d6a55, -0.06, 0.1, 210, { tint: 0x59624c, h: 34 }, [{ x0: -27, z0: -44, x1: -9, z1: -29 }, { x0: -23, z0: -31, x1: 59, z1: 15 }, { x0: -23, z0: 14, x1: 23, z1: 31 }, { x0: -35, z0: 29, x1: 35, z1: 79 }]);
  y.grid({ x: -52, z: 88, w: 84, d: 58, road: 12, reach: 290 }, (r, dist) => {
    const w = r.x1 - r.x0, d = r.z1 - r.z0, k = y.rnd();
    if (w < 9 || d < 9) { y.shed(r, y.rnd(4, 5.5)); return; }
    if (k < 0.62) y.shed({ x0: r.x0 + 1.5, z0: r.z0 + 1, x1: r.x1 - 1.5, z1: r.z1 - 1 }, y.rnd(7, 12));
    else if (k < 0.78) y.block({ x0: r.x0 + 2, z0: r.z0 + 1, x1: r.x1 - 3, z1: r.z1 - 2 }, 2 + Math.floor(y.rnd(0, 3)), 'office');
    else if (k < 0.9 && dist < 220) { for (let i = 0; i < 6; i++) y.stack(r.x0 + 3 + (i % 3) * 7.4, r.z0 + 4 + Math.floor(i / 3) * 5, 1 + Math.floor(y.rnd(0, 3)), false); y.tree(r.x1 - 3, r.z1 - 3); }
    else { y.silo((r.x0 + r.x1) / 2 - 5, (r.z0 + r.z1) / 2, 8, y.rnd(12, 18)); y.silo((r.x0 + r.x1) / 2 + 5, (r.z0 + r.z1) / 2, 8, y.rnd(12, 18)); }
  }, 27);
  y.chimney(-30, 118, 34); y.chimney(66, 104, 28, 0xb0aca2); y.chimney(-92, 40, 38); y.chimney(118, -20, 32, 0xb0aca2); y.tank(56, 74, 17); y.tank(-62, 22, 15);
  y.gain = 0.52;
  // Renque de árvores e postes de luz junto às cercas.
  for (let z = 33; z < 78; z += 5.2) { y.tree(-37.6 + y.rnd(-0.6, 0.6), z, y.rnd(5, 8.5)); y.tree(38 + y.rnd(-0.6, 0.6), z + 2, y.rnd(5, 8.5)); }
  for (let x = -30; x < 34; x += 6.4) if (Math.abs(x) > 6) y.tree(x, 80.6, y.rnd(4.5, 6.5));
  for (let x = -120; x < 140; x += 30) { y.add('box', 'plain', x, 0, 96.4, 0.3, 11, 0.3, 0x6e5c48); y.add('box', 'plain', x, 9.8, 96.4, 0.14, 0.14, 2.6, 0x6e5c48); for (const k of [-1.1, 0, 1.1]) y.add('box', 'plain', x + 15, 9.75, 96.4 + k, 30, 0.035, 0.035, 0x202224); }
  return y;
}

/** Avenida do Relógio: o resto do centro, com sobrados, prédios e torres ao fundo. */
function cityBlocks(): Surroundings {
  const y = new Yard(3703, 0x77756a, -0.34, 0.03, 230, { tint: 0x5f7260, h: 46 }, [{ x0: -26, z0: -56, x1: 28, z1: -30 }, { x0: -14, z0: -62, x1: 14, z1: -56 }, { x0: -42, z0: -30, x1: 44, z1: 40 }, { x0: 26, z0: -40, x1: 44, z1: -30 }, { x0: -52, z0: -10, x1: -42, z1: 8 }, { x0: 44, z0: -10, x1: 56, z1: 8 }, { x0: -44, z0: 29, x1: 44, z1: 54 }, { x0: -54, z0: 53, x1: 54, z1: 108 }, { x0: -38, z0: 106, x1: 38, z1: 122 }]);
  y.grid({ x: 0, z: -1, w: 46, d: 40, road: 10, reach: 300 }, (r, dist) => {
    const k = y.rnd(), far = dist > 130;
    if (far && k < 0.3) y.block({ x0: r.x0 + 1, z0: r.z0 + 1, x1: r.x1 - 1, z1: r.z1 - 1 }, 9 + Math.floor(y.rnd(0, 10)), y.rnd() < 0.5 ? 'office' : 'homes');
    else if (k < 0.72) y.block(r, 3 + Math.floor(y.rnd(0, 4)));
    else if (k < 0.94) y.house({ x0: r.x0 + 0.6, z0: r.z0, x1: r.x1 - 0.6, z1: r.z1 - 1 }, 2 + Math.floor(y.rnd(0, 2)));
    else for (let i = 0; i < 4; i++) y.tree(r.x0 + 2.5 + (i % 2) * (r.x1 - r.x0 - 5), r.z0 + 2.5 + Math.floor(i / 2) * (r.z1 - r.z0 - 5));
  }, 14);
  // Torre da matriz e prédio de rádio, que se reconhecem de longe.
  y.add('box', 'plain', -78, 0, 20, 8, 26, 8, 0xd9cfb8); y.add('gable', 'plain', -78, 26, 20, 8.6, 7, 8.6, 0x7c4a3a); y.add('box', 'plain', -78, 33, 20, 0.2, 3, 0.2, 0x3a3d3f);
  y.block({ x0: 84, z0: 30, x1: 104, z1: 50 }, 17, 'office', 0x8f9aa2); y.add('box', 'plain', 94, 55, 40, 0.6, 22, 0.6, 0xb04a38);
  return y;
}

/** Cais Morto: retroporto, cidade atrás e a outra margem do canal. */
function portLand(): Surroundings {
  const y = new Yard(7105, 0x5d5a50, -0.06, 0.3, 260, { tint: 0x55605c, h: 40 }, [{ x0: -60, z0: -43, x1: 45, z1: 99 }]);
  y.shore = -28.9;
  y.grid({ x: 58, z: -56, w: 72, d: 50, road: 12, reach: 330 }, (r, dist) => {
    const k = y.rnd(), w = r.x1 - r.x0, d = r.z1 - r.z0;
    if (w < 8 || d < 8) { y.block(r, 2, 'office'); return; }
    if (dist > 190 && k < 0.45) y.block({ x0: r.x0 + 2, z0: r.z0 + 1, x1: r.x1 - 2, z1: r.z1 - 1 }, 6 + Math.floor(y.rnd(0, 11)), y.rnd() < 0.4 ? 'office' : 'homes');
    else if (k < 0.55) y.shed({ x0: r.x0 + 1, z0: r.z0 + 1, x1: r.x1 - 1, z1: r.z1 - 1 }, y.rnd(9, 14));
    else if (k < 0.8 && dist < 230) for (let i = 0; i < 9; i++) y.stack(r.x0 + 4 + (i % 3) * 6.4, r.z0 + 3 + Math.floor(i / 3) * 5, 2 + Math.floor(y.rnd(0, 4)), false);
    else if (k < 0.9) { y.silo(r.x0 + 7, (r.z0 + r.z1) / 2, 11, y.rnd(11, 16)); if (w > 22) y.silo(r.x1 - 7, (r.z0 + r.z1) / 2, 11, y.rnd(11, 16)); }
    else y.block({ x0: r.x0 + 1, z0: r.z0 + 1, x1: r.x1 - 1, z1: r.z1 - 1 }, 3 + Math.floor(y.rnd(0, 3)), 'office');
  }, 24);
  // Pátio colado ao muro leste, faixa do cais que continua e guindastes dos terminais vizinhos.
  for (let i = 0; i < 15; i++) y.stack(47.8 + (i % 2) * 0.3, -36 + i * 9, 2 + ((i * 5) % 3), true);
  for (let i = 0; i < 10; i++) { y.stack(-18 + i * 6.6, -47.6, 2 + ((i * 7) % 3), false); y.stack(-20 + i * 6.6, 103.4, 2 + ((i * 5) % 3), false); }
  y.paint.push({ x0: -29, z0: -400, x1: -14, z1: 400, color: 0x8b8a84 }); for (const x of [-26, -16]) y.paint.push({ x0: x - 0.2, z0: -400, x1: x + 0.2, z1: 400, color: 0x3a3d3f });
  for (const [x, z, s, t] of [[-21, -84, 1, 0xa8762e], [-21, -138, 1, 0x4f6a78], [-21, 142, 1.05, 0xa8762e], [-21, 196, 1, 0x4f6a78]] as const) y.crane(x, z, s, t);
  // Outra margem: cais, armazéns, guindastes e prédios.
  y.add('box', 'plain', -330, -4, 0, 384, 5.2, 760, 0x5a5c56);
  for (let i = 0; i < 40; i++) { const z = -370 + i * 19, d = y.rnd(12, 17), h = y.rnd(7, 13); if (i % 5 === 4) for (let k = 0; k < 3; k++) y.stack(-143, z - 6 + k * 4, 2 + ((i + k) % 3), false, 12); else y.add('box', i % 3 ? 'shed' : 'office', -150, 1.2, z, 16, h, d, y.pick(SHEDS)); }
  for (let i = 0; i < 70; i++) { const z = -372 + i * 10.8, x = -y.rnd(176, 268), f = 4 + Math.floor(y.rnd(0, 1) ** 2 * 17); y.add('box', y.rnd() < 0.4 ? 'office' : 'homes', x, 1.2, z, y.rnd(11, 18), f * 3.1, y.rnd(9, 15), y.pick(WALLS)); }
  for (const [z, s, t] of [[-196, 1, 0x4a5a66], [-92, 1.05, 0x8a5a34], [-40, 1.1, 0x4a5a66], [58, 0.95, 0x8a5a34], [112, 1.1, 0x4a5a66], [214, 1, 0x8a5a34]] as const) { const at = y.pieces.length; y.crane(-136, z, s, t); for (const p of y.pieces.slice(at)) p.p = [-272 - p.p[0], p.p[1] + 1.2, p.p[2]]; for (const p of y.pieces.slice(at)) p.rz = -p.rz; }
  // Navios fundeados.
  for (const [x, z, l] of [[-92, -110, 46], [-98, 150, 40]] as const) {
    y.add('box', 'plain', x, -3.4, z, 9, 7, l, 0x40302f); y.add('box', 'plain', x, 3.6, z, 9.2, 0.5, l + 0.4, 0x8f3324); y.add('box', 'office', x, 4.1, z + l * 0.36, 8, 12, 7, 0xb8b8ae); y.add('cyl', 'plain', x, 16, z + l * 0.4, 2.4, 4, 2.4, 0x8f3324);
    for (let i = 0; i < 4; i++) for (let k = 0; k < 2; k++) y.stack(x - 2 + k * 4, z - l * 0.4 + i * 7, 1 + ((i + k) % 3), true);
    for (const p of y.pieces.slice(-24)) if (p.look === 'box' && Math.abs(p.p[0] - x) < 3 && Math.abs(p.p[2] - z) < l / 2) p.p = [p.p[0], p.p[1] + 4, p.p[2]];
  }
  return y;
}

const MAKE: Partial<Record<string, () => Surroundings>> = { warehouse: warehouseYard, city: cityBlocks, port: portLand };
/** Entorno da fase, ou nulo nas que são fechadas. */
export function surroundingsOf(id: string): Surroundings | null { return MAKE[id]?.() ?? null; }
