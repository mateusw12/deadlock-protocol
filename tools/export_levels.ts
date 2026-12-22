/** Exporta as fases para o pré-cálculo de luz no Blender: node (via esbuild) -> tools/_cache/levels/<id>.json */
import { mkdirSync, writeFileSync } from 'node:fs';
import { MATERIALS } from '../src/data/materials';
import { propInfo } from '../src/data/props';
import { allLevels } from '../src/levels';
import { appendSolid, emptyMesh, type MeshData } from '../src/levels/geometry';
import { packLightmap, PROBE_STEP } from '../src/levels/lightmap';

const dir = 'tools/_cache/levels';
mkdirSync(dir, { recursive: true });
const round = (a: number[]): number[] => a.map((v) => Math.round(v * 1e5) / 1e5);
for (const l of allLevels()) {
  const lm = packLightmap(l.solids);
  const lit = new Map<string, MeshData>();
  const aux = new Map<string, MeshData>();
  l.solids.forEach((s, i) => {
    if (!s.visible) return;
    const m = s.unlit ? aux : lit;
    let d = m.get(s.mat);
    if (!d) m.set(s.mat, (d = emptyMesh()));
    appendSolid(d, s, i, lm);
  });
  const pack = (m: Map<string, MeshData>): object[] => [...m].map(([mat, d]) => ({ mat, def: MATERIALS[mat as keyof typeof MATERIALS], pos: round(d.pos), uv: round(d.uv), uv1: round(d.uv1), col: round(d.col), idx: d.idx }));
  writeFileSync(`${dir}/${l.id}.json`, JSON.stringify({
    id: l.id, env: l.env, bounds: l.bounds, start: l.start, probeStep: PROBE_STEP, size: lm.size, lit: pack(lit), aux: pack(aux),
    rects: lm.rects.map((r) => [r.x, r.y, r.w, r.h]), lights: l.lights, props: l.props.map((p) => ({ ...p, shadow: propInfo(p.id).castShadow })), gates: l.gates,
  }));
  console.log(l.id, 'texels/m', lm.density.toFixed(1), 'sólidos', l.solids.length, 'props', l.props.length, 'luzes', l.lights.length);
}
