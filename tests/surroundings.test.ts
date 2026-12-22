import { Euler, Quaternion, Vector3 } from 'three';
import { beforeAll, describe, expect, it } from 'vitest';
import { initPhysics, PhysicsWorld } from '../src/core/physics';
import { MATERIALS } from '../src/data/materials';
import { NavGrid } from '../src/enemies/nav';
import { allLevels } from '../src/levels';
import { ridge, RIDGE, surroundingsOf } from '../src/levels/surroundings';
import type { LevelDef, V3 } from '../src/levels/types';

interface Volume { c: V3; h: V3; q: Quaternion | null }
const spin = (x: number, y: number, z: number): Quaternion | null => (x || y || z ? new Quaternion().setFromEuler(new Euler(x, y, z, 'YXZ')).invert() : null);
const half = (s: V3): V3 => [s[0] / 2, s[1] / 2, s[2] / 2];
const o = new Vector3(), d = new Vector3();

function clear(list: readonly Volume[], p: V3, u: V3): boolean {
  for (const b of list) {
    o.set(p[0] - b.c[0], p[1] - b.c[1], p[2] - b.c[2]); d.set(...u);
    if (b.q) { o.applyQuaternion(b.q); d.applyQuaternion(b.q); }
    let near = 0, far = 900;
    for (const [at, to, h] of [[o.x, d.x, b.h[0]], [o.y, d.y, b.h[1]], [o.z, d.z, b.h[2]]] as const) { const i = 1 / (to || 1e-9), a = (-h - at) * i, c = (h - at) * i; near = Math.max(near, Math.min(a, c)); far = Math.min(far, Math.max(a, c)); }
    if (near <= far) return false;
  }
  return true;
}

/** Pontos onde o jogador chega a pé, um a cada 8 m. */
function reachable(lv: LevelDef): V3[] {
  const nav = new NavGrid(new PhysicsWorld(lv), lv), seen = new Set<string>(), out: V3[] = [];
  lv.gates.forEach((_, i) => nav.openGate(i));
  const region = (nav as unknown as { region: Int32Array }).region, home = region[nav.nearest(lv.start.p[0], lv.start.p[1], lv.start.p[2], 3, 3)];
  for (let i = 0; i < region.length; i++) {
    if (region[i] !== home) continue;
    const p = nav.point(i), key = p.map((v) => Math.round(v / 8)).join();
    if (!seen.has(key)) { seen.add(key); out.push(p); }
  }
  return out;
}

describe('ninguém enxerga o vazio', () => {
  beforeAll(initPhysics);
  for (const lv of allLevels()) it(lv.name, () => {
    const around = surroundingsOf(lv.id);
    // Portas e vidros não contam como parede: podem estar abertos ou quebrados.
    const list: Volume[] = lv.solids.filter((s) => s.visible && !(MATERIALS[s.mat] as { transparent?: number }).transparent && Math.max(...s.s) > 0.6).map((s) => ({ c: s.p, h: half(s.s), q: spin(s.rx, s.ry, s.rz) }));
    for (const p of around?.pieces ?? []) if (p.form !== 'blob') list.push({ c: p.p, h: half(p.s), q: spin(0, p.ry, p.rz) });
    const bad: string[] = [];
    // A céu aberto basta tapar até 2 graus acima do horizonte; em fase fechada, tudo.
    for (const p of reachable(lv)) for (let a = 0; a < 24; a++) for (const e of around ? [0, 0.03] : [-0.5, 0, 0.4, 1.2]) {
      const t = (a / 24) * Math.PI * 2;
      if (around && Math.tan(e) * RIDGE < ridge(t, around.hills.h) - 3) continue;
      if (clear(list, [p[0], p[1] + 1.65, p[2]], [Math.cos(t) * Math.cos(e), Math.sin(e), Math.sin(t) * Math.cos(e)])) bad.push(`${p.map((v) => v.toFixed(0))} para ${Math.round(t * 57.3)}°, ${e}`);
    }
    expect(bad).toEqual([]);
  }, 60000);
  it('fases a céu aberto têm entorno e as fechadas não', () => {
    for (const lv of allLevels()) expect(!!surroundingsOf(lv.id)).toBe(!!lv.env.sky);
  });
  it('na cidade não dá para sair por trás dos prédios', () => {
    const city = allLevels().find((l) => l.id === 'city')!;
    expect(reachable(city).filter(([x, , z]) => Math.abs(x) > 45 || (z < 29 && x < -42.5) || z < -56.5)).toEqual([]);
  });
});
