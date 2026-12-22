import { Euler, Matrix4, Quaternion, Vector3 } from 'three';
import { MATERIALS } from '../data/materials';
import { atlasUv, CYL_SEGMENTS, type LightmapLayout } from './lightmap';
import type { Solid } from './types';

export interface MeshData { pos: number[]; nor: number[]; uv: number[]; uv1: number[]; col: number[]; idx: number[]; wear: number[] }
export const emptyMesh = (): MeshData => ({ pos: [], nor: [], uv: [], uv1: [], col: [], idx: [], wear: [] });

const srgb = (c: number): number => (c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4);
const m4 = new Matrix4(), q = new Quaternion(), e = new Euler(0, 0, 0, 'YXZ'), v = new Vector3(), n = new Vector3(), one = new Vector3(1, 1, 1), t = new Vector3();

/** Por face: normal, eixo U e eixo V locais. */
const FACES: readonly (readonly [readonly [number, number, number], readonly [number, number, number], readonly [number, number, number]])[] = [
  [[1, 0, 0], [0, 0, -1], [0, 1, 0]], [[-1, 0, 0], [0, 0, 1], [0, 1, 0]],
  [[0, 1, 0], [1, 0, 0], [0, 0, -1]], [[0, -1, 0], [1, 0, 0], [0, 0, 1]],
  [[0, 0, 1], [1, 0, 0], [0, 1, 0]], [[0, 0, -1], [-1, 0, 0], [0, 1, 0]],
];

/** Alturas de piso da fase: topo das lajes grandes. */
export function floorHeights(solids: readonly Solid[]): number[] {
  const out = new Set<number>();
  for (const s of solids) if (s.shape === 'box' && s.s[0] * s.s[2] > 60 && !s.rx && !s.rz) out.add(Math.round((s.p[1] + s.s[1] / 2) * 100) / 100);
  return [...out];
}

/** Acrescenta um sólido à malha, com UV em metros e UV do atlas de luz. */
export function appendSolid(out: MeshData, s: Solid, index: number, lm: LightmapLayout, floors: readonly number[] = []): void {
  const mat = MATERIALS[s.mat];
  m4.compose(t.set(...s.p), q.setFromEuler(e.set(s.rx, s.ry, s.rz)), one);
  const c = [srgb((s.tint >> 16) / 255), srgb(((s.tint >> 8) & 255) / 255), srgb((s.tint & 255) / 255)];
  const bottom = s.p[1] - s.s[1] / 2, grounded = !s.rx && !s.rz && floors.some((f) => Math.abs(f - bottom) < 0.08);
  /** Posição na face e meia medida, em metros; meia altura negativa = não encosta no piso. */
  const wear = (lu: number, lv: number, hu: number, hv: number, side: boolean): void => { out.wear.push(lu, lv, hu, side && grounded ? hv : -hv); };
  const put = (lx: number, ly: number, lz: number, nx: number, ny: number, nz: number, face: number, fu: number, fv: number, uu: number, vv: number): void => {
    v.set(lx, ly, lz).applyMatrix4(m4);
    n.set(nx, ny, nz).applyQuaternion(q);
    out.pos.push(v.x, v.y, v.z);
    out.nor.push(n.x, n.y, n.z);
    out.uv.push(uu / mat.tile, vv / mat.tile);
    const ri = lm.index[index * 6 + face]!;
    if (ri >= 0) out.uv1.push(...atlasUv(lm, lm.rects[ri]!, fu, fv)); else out.uv1.push(0, 0);
    out.col.push(c[0]!, c[1]!, c[2]!);
  };
  const [sx, sy, sz] = s.s;
  if (s.shape === 'box') {
    // Eixos do mundo quando não há rotação: a textura continua de uma peça para a vizinha.
    const world = s.ry === 0 && s.rx === 0 && s.rz === 0;
    FACES.forEach(([fn, fu, fv], f) => {
      const base = out.pos.length / 3;
      for (const [a, b] of [[0, 0], [1, 0], [1, 1], [0, 1]] as const) {
        const ku = a - 0.5, kv = b - 0.5;
        const x = (fn[0] * 0.5 + fu[0] * ku + fv[0] * kv) * sx, y = (fn[1] * 0.5 + fu[1] * ku + fv[1] * kv) * sy, z = (fn[2] * 0.5 + fu[2] * ku + fv[2] * kv) * sz;
        const ox = world ? s.p[0] : index * 0.37, oy = world ? s.p[1] : 0, oz = world ? s.p[2] : index * 0.61;
        const px = x + ox, py = y + oy, pz = z + oz;
        put(x, y, z, fn[0], fn[1], fn[2], f, a, b, px * fu[0] + py * fu[1] + pz * fu[2], px * fv[0] + py * fv[1] + pz * fv[2]);
        const wu = Math.abs(fu[0]) * sx + Math.abs(fu[2]) * sz, wv = fn[1] ? sz : sy;
        wear(ku * wu, kv * wv, wu / 2, wv / 2, !fn[1]);
      }
      out.idx.push(base, base + 1, base + 2, base, base + 2, base + 3);
    });
    return;
  }
  const r = sx / 2, h = sy / 2, N = sx < 0.25 ? 8 : CYL_SEGMENTS;
  let base = out.pos.length / 3;
  for (let i = 0; i <= N; i++) {
    const a = (i / N) * Math.PI * 2, x = Math.sin(a), z = Math.cos(a), k = i / N;
    put(x * r, -h, z * r, x, 0, z, 0, k, 0, k * Math.PI * sx, -h); wear(0, -h, 99, h, true);
    put(x * r, h, z * r, x, 0, z, 0, k, 1, k * Math.PI * sx, h); wear(0, h, 99, h, true);
    if (i < N) { const p = base + i * 2; out.idx.push(p, p + 2, p + 3, p, p + 3, p + 1); }
  }
  for (const [f, y] of [[2, h], [3, -h]] as const) {
    base = out.pos.length / 3;
    const up = y > 0 ? 1 : -1;
    put(0, y, 0, 0, up, 0, f, 0.5, 0.5, 0, 0); wear(0, 0, 99, 99, false);
    for (let i = 0; i <= N; i++) {
      const a = (i / N) * Math.PI * 2, x = Math.sin(a), z = Math.cos(a) * up;
      put(x * r, y, z * r, 0, up, 0, f, 0.5 + x * 0.5, 0.5 - z * up * 0.5, x * r, z * r); wear(0, 0, 99, 99, false);
      if (i < N) out.idx.push(base, base + 1 + i, base + 2 + i);
    }
  }
}
