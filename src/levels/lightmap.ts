import type { Solid } from './types';

/** Face de um sólido no atlas de luz. Coordenadas em texels. */
export interface FaceRect { solid: number; face: number; x: number; y: number; w: number; h: number }
export interface LightmapLayout { size: number; density: number; rects: FaceRect[]; /** Índice em `rects` por sólido*6+face, ou -1. */ index: Int32Array }

export const LIGHTMAP_SIZE = 3072;
const PAD = 2;
export const CYL_SEGMENTS = 20;

/** Faces: 0 +x, 1 -x, 2 +y, 3 -y, 4 +z, 5 -z. Cilindros usam 0 (lateral), 2 (topo) e 3 (base). */
export function faceSize(s: Solid, face: number): readonly [number, number] | null {
  const [x, y, z] = s.s;
  if (s.shape === 'cyl') return face === 0 ? [Math.PI * x, y] : face === 2 || face === 3 ? [x, x] : null;
  return face < 2 ? [z, y] : face < 4 ? [x, z] : [x, y];
}

function tryPack(solids: readonly Solid[], density: number, size: number): FaceRect[] | null {
  const rects: FaceRect[] = [];
  solids.forEach((s, i) => {
    if (!s.visible || s.unlit) return;
    for (let f = 0; f < 6; f++) {
      const d = faceSize(s, f);
      if (!d) continue;
      // Faces que ninguém vê (base de caixas no chão) gastam o mínimo.
      const k = f === 3 && s.p[1] - s.s[1] / 2 < 0.02 && s.rx === 0 && s.rz === 0 ? 0.05 : 1;
      const fit = (m: number): number => Math.max(2, Math.min(size - PAD * 2 - 2, Math.ceil(m * density * k)));
      rects.push({ solid: i, face: f, x: 0, y: 0, w: fit(d[0]) + PAD * 2, h: fit(d[1]) + PAD * 2 });
    }
  });
  // Prateleiras por altura: simples e determinístico.
  rects.sort((a, b) => b.h - a.h || b.w - a.w || a.solid - b.solid || a.face - b.face);
  let x = 0, y = 0, row = 0;
  for (const r of rects) {
    if (x + r.w > size) { x = 0; y += row; row = 0; }
    if (y + r.h > size) return null;
    r.x = x; r.y = y;
    x += r.w;
    row = Math.max(row, r.h);
  }
  return rects;
}

/** Maior densidade (texels/m) que cabe no atlas. O jogo e o pré-cálculo chamam a mesma função. */
export function packLightmap(solids: readonly Solid[], size = LIGHTMAP_SIZE): LightmapLayout {
  let lo = 0.5, hi = 24;
  let best: FaceRect[] | null = null;
  let density = lo;
  for (let i = 0; i < 14; i++) {
    const mid = (lo + hi) / 2;
    const r = tryPack(solids, mid, size);
    if (r) { best = r; density = mid; lo = mid; } else hi = mid;
  }
  if (!best) throw new Error('Mapa grande demais para o atlas de luz');
  const index = new Int32Array(solids.length * 6).fill(-1);
  best.forEach((r, i) => { index[r.solid * 6 + r.face] = i; });
  return { size, density, rects: best, index };
}

/** Converte (u,v) 0–1 da face para o atlas, dentro da borda de segurança. */
export function atlasUv(l: LightmapLayout, r: FaceRect, u: number, v: number): readonly [number, number] {
  const m = PAD;
  return [(r.x + m + u * (r.w - m * 2)) / l.size, (r.y + m + v * (r.h - m * 2)) / l.size];
}

/** Grade de sondas de luz ambiente para objetos sem lightmap. */
export const PROBE_STEP = 2;
