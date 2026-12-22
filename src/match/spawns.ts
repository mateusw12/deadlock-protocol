import type { P3 } from '../core/events';
import { SIGHT_MASK, type PhysicsWorld } from '../core/physics';
import type { Rng } from '../core/rng';
import type { NavGrid } from '../enemies/nav';
import type { EnemySpawn, V3 } from '../levels/types';

/** Olhos de quem não pode ver o ponto. */
export interface Watcher { pos: P3; eyeY: number }

/** Distância que se espera de qualquer adversário ao nascer. */
export const FAR = 16;
const SIGHT = 90;
/** Dois personagens não nascem no mesmo lugar. */
const APART = 1.4;
const at = (nav: NavGrid, n: number): P3 => ({ x: nav.px[n]!, y: nav.py[n]!, z: nav.pz[n]! });
const flat = (a: P3, b: P3): number => Math.hypot(a.x - b.x, a.z - b.z);
const any = (nav: NavGrid, rng: Rng): P3 => at(nav, nav.open[rng.int(0, nav.open.length - 1)]!);

/** Alguém enxerga um corpo em pé neste ponto. */
export const exposed = (phys: PhysicsWorld, p: P3, foes: readonly Watcher[]): boolean =>
  foes.some((f) => flat(f.pos, p) < SIGHT && [1.6, 0.9].some((h) => phys.clear(f.pos.x, f.eyeY, f.pos.z, p.x, p.y + h, p.z, SIGHT_MASK)));

/** Ponto de volta: longe dos adversários, fora da vista deles e diferente do último. */
export function pickSpawn(nav: NavGrid, phys: PhysicsWorld, rng: Rng, foes: readonly Watcher[], taken: readonly P3[], last: P3 | null): P3 {
  let best = any(nav, rng), top = -Infinity;
  for (let i = 0; i < 90; i++) {
    // Achou lugar bom entre os primeiros: não precisa procurar mais.
    if (i >= 30 && top > 0) break;
    const p = any(nav, rng);
    if (taken.some((q) => flat(p, q) < APART && Math.abs(p.y - q.y) < 2)) continue;
    const d = foes.reduce((n, f) => Math.min(n, flat(f.pos, p)), Infinity);
    // Perto demais é perigo; longe demais é caminhada.
    let s = Number.isFinite(d) ? Math.min(d, 32) - Math.max(0, d - 45) * 0.5 : 0;
    if (d < FAR) s -= 100;
    if (last && flat(p, last) < 8) s -= 100;
    s += rng.range(1, 14);
    if (s <= top) continue;
    if (exposed(phys, p, foes)) s -= 100;
    if (s > top) { top = s; best = p; }
  }
  return best;
}

/** Lados do começo: duas áreas distantes, sem linha de visão entre elas. */
export function pickBases(nav: NavGrid, phys: PhysicsWorld, rng: Rng): [P3, P3] {
  let best: [P3, P3] = [any(nav, rng), any(nav, rng)], top = -Infinity;
  for (let i = 0; i < 80; i++) {
    const a = any(nav, rng), b = any(nav, rng);
    const s = -Math.abs(flat(a, b) - 52) + rng.range(0, 12);
    if (s > top && !exposed(phys, b, [{ pos: a, eyeY: a.y + 1.6 }])) { top = s; best = [a, b]; }
  }
  return best;
}

/** Lugares em volta de uma base, espaçados e fora da vista dos adversários. */
export function around(nav: NavGrid, phys: PhysicsWorld, rng: Rng, base: P3, foes: readonly P3[], count: number): P3[] {
  const out: P3[] = [], eye = foes.map((pos) => ({ pos, eyeY: pos.y + 1.6 }));
  for (let r = 7; out.length < count && r < 40; r += 5) {
    const near = [...nav.open].map((n) => at(nav, n)).filter((p) => flat(p, base) < r && Math.abs(p.y - base.y) < 1.5);
    for (let i = 0; i < 120 && near.length && out.length < count; i++) {
      const p = near[rng.int(0, near.length - 1)]!;
      if (!out.some((q) => flat(p, q) < APART) && (r > 30 || !exposed(phys, p, eye))) out.push(p);
    }
  }
  while (out.length < count) out.push(any(nav, rng));
  return out;
}

/** Olha para o lado mais aberto. */
export function openYaw(phys: PhysicsWorld, p: P3): number {
  let best = 0, top = -1;
  for (let i = 0; i < 12; i++) {
    const yaw = (i / 12) * Math.PI * 2, dx = -Math.sin(yaw), dz = -Math.cos(yaw);
    let lo = 0;
    for (const d of [2, 4, 7, 11, 16, 24]) { if (!phys.clear(p.x, p.y + 1.5, p.z, p.x + dx * d, p.y + 1.5, p.z + dz * d, SIGHT_MASK)) break; lo = d; }
    if (lo > top) { top = lo; best = yaw; }
  }
  return best;
}

/** Campanha: varia a posição marcada, sem sair do setor nem aparecer na frente do jogador. */
export function scatter(nav: NavGrid, phys: PhysicsWorld, rng: Rng, s: EnemySpawn, eye: P3, placed: readonly P3[]): V3 {
  const guard = s.kind === 'marksman', r = guard ? 2.5 : 7, from: P3 = { x: s.p[0], y: s.p[1], z: s.p[2] };
  const watch = [{ pos: eye, eyeY: eye.y }], far = Math.min(12, flat(from, eye));
  for (let i = 0; i < 10; i++) {
    const a = rng.range(0, Math.PI * 2), k = r * Math.sqrt(rng.next());
    const n = nav.nearest(from.x + Math.cos(a) * k, from.y, from.z + Math.sin(a) * k, 0.6, guard ? 0.4 : 1.2);
    if (n < 0) continue;
    const p = at(nav, n);
    if (flat(p, eye) < far || placed.some((q) => flat(p, q) < APART) || exposed(phys, p, watch)) continue;
    const path = nav.findPath(from, p);
    let len = 0;
    for (let j = 1; j < path.length; j++) len += flat(path[j]!, path[j - 1]!);
    if (path.length && len < r * 1.6 + 1) return nav.point(n);
  }
  return s.p;
}
