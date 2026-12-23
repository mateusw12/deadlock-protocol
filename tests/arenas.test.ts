import { beforeAll, describe, expect, it } from 'vitest';
import type { P3 } from '../src/core/events';
import { initPhysics, PhysicsWorld } from '../src/core/physics';
import { Rng } from '../src/core/rng';
import { CELL, NavGrid } from '../src/enemies/nav';
import { allLevels } from '../src/levels';
import { ARENAS, baseSpots, inside, siteAt, type Area } from '../src/match/bomb/arenas';
import type { Side, Site } from '../src/match/bomb/BombMatch';
import { PER_TEAM } from '../src/match/bomb/rules';
import { freeLevel } from '../src/match/config';
import { exposed } from '../src/match/spawns';

const SIDES: readonly Side[] = ['attack', 'defense'], SITES: readonly Site[] = ['A', 'B'];
/** Passo médio dos bots sem adversário à vista, em m/s. */
const PACE = 3.4;
const flat = (a: P3, b: P3): number => Math.hypot(a.x - b.x, a.z - b.z);
const grow = (a: Area, m: number): Area => ({ x0: a.x0 - m, z0: a.z0 - m, x1: a.x1 + m, z1: a.z1 + m, y: a.y });
const length = (path: readonly P3[]): number => path.reduce((n, p, i) => (i ? n + flat(p, path[i - 1]!) : 0), 0);

it('todo cenário marcado existe', () => {
  expect(Object.keys(ARENAS).length).toBeGreaterThan(0);
  for (const id of Object.keys(ARENAS)) expect(allLevels().map((l) => l.id)).toContain(id);
});

describe.each(Object.entries(ARENAS))('%s', (id, arena) => {
  let phys: PhysicsWorld, nav: NavGrid;
  const at = (n: number): P3 => ({ x: nav.px[n]!, y: nav.py[n]!, z: nav.pz[n]! });
  const floor = (a: Area): P3[] => Array.from(nav.open, at).filter((p) => inside(a, p));
  /** Ponto livre mais perto do meio da área. */
  const middle = (a: Area): P3 => { const c = { x: (a.x0 + a.x1) / 2, y: a.y, z: (a.z0 + a.z1) / 2 }; return floor(a).sort((p, q) => flat(p, c) - flat(q, c))[0]!; };

  beforeAll(async () => {
    await initPhysics();
    const level = freeLevel(allLevels().find((l) => l.id === id)!, 'normal');
    phys = new PhysicsWorld(level);
    nav = new NavGrid(phys, level);
  });

  it('cada base comporta o time inteiro, sem dois no mesmo lugar', () => {
    for (const side of SIDES) for (let seed = 1; seed <= 40; seed++) {
      const spots = baseSpots(nav, new Rng(seed), arena.bases[side], PER_TEAM);
      expect(spots).toHaveLength(PER_TEAM);
      expect(spots.every((p) => inside(arena.bases[side], p))).toBe(true);
      expect(Math.min(...spots.flatMap((p, i) => spots.slice(i + 1).map((q) => flat(p, q))))).toBeGreaterThanOrEqual(1.4);
    }
  });

  it('A e B têm chão livre para plantar em vários lugares e ficam longe um do outro', () => {
    for (const s of SITES) expect(floor(arena.sites[s]).length * CELL * CELL).toBeGreaterThan(20);
    expect(length(nav.findPath(middle(arena.sites.A), middle(arena.sites.B)))).toBeGreaterThan(35);
  });

  it('quem nasce no ataque não é visto da base rival nem dos pontos', () => {
    const eyes = floor(arena.bases.attack).filter((_, i) => i % 3 === 0).map((pos) => ({ pos, eyeY: pos.y + 1.6 }));
    for (const area of [arena.bases.defense, arena.sites.A, arena.sites.B]) {
      expect(floor(area).filter((p, i) => i % 3 === 0 && exposed(phys, p, eyes))).toEqual([]);
    }
  });

  it('os dois times chegam aos dois pontos em tempo parecido, com a defesa um pouco antes', () => {
    const time = (side: Side, site: Site): number => {
      const spots = baseSpots(nav, new Rng(7), arena.bases[side], PER_TEAM), to = middle(arena.sites[site]);
      const paths = spots.map((p) => nav.findPath(p, to));
      expect(paths.every((p) => p.length > 1)).toBe(true);
      return paths.reduce((n, p) => n + length(p), 0) / PER_TEAM / PACE;
    };
    const lead = SITES.map((s) => { const attack = time('attack', s), defense = time('defense', s); expect(attack).toBeLessThan(20); return attack - defense; });
    for (const l of lead) { expect(l).toBeGreaterThan(1); expect(l).toBeLessThan(4); }
    // Nenhum dos pontos é bem mais fácil de defender que o outro.
    expect(Math.abs(lead[0]! - lead[1]!)).toBeLessThan(1);
  });

  it('há dois caminhos separados de cada base para cada ponto', () => {
    for (const side of SIDES) for (const site of SITES) {
      const base = arena.bases[side], goal = arena.sites[site], a = nav.nearest(...pos(middle(base))), b = nav.nearest(...pos(middle(goal)));
      const first = nav.search(a, b), ends = [grow(base, 5), grow(goal, 5)];
      const used = first.filter((n) => !ends.some((e) => inside(e, at(n)))).map(at);
      const near = new Set(Array.from({ length: nav.size }, (_, n) => n).filter((n) => used.some((p) => flat(p, at(n)) < 1.5 && Math.abs(p.y - nav.py[n]!) < 1) && !ends.some((e) => inside(e, at(n)))));
      const second = nav.search(a, b, near);
      expect(second.filter((n) => near.has(n)), `${side} ${site}`).toEqual([]);
      expect(length(second.map(at)) / length(first.map(at)), `${side} ${site}`).toBeLessThan(1.4);
    }
  });

  it('só vale plantar dentro do ponto e no andar dele', () => {
    for (const s of SITES) {
      const p = middle(arena.sites[s]);
      expect(siteAt(arena, p)).toBe(s);
      expect(siteAt(arena, { ...p, y: p.y + 3 })).toBeNull();
      expect(siteAt(arena, { ...p, x: arena.sites[s].x1 + 0.1 })).toBeNull();
    }
    for (const side of SIDES) expect(siteAt(arena, middle(arena.bases[side]))).toBeNull();
  });
});

const pos = (p: P3): [number, number, number] => [p.x, p.y, p.z];
