import type { P3 } from '../../core/events';
import type { Rng } from '../../core/rng';
import type { NavGrid } from '../../enemies/nav';
import type { Side, Site } from './BombMatch';

/** Retângulo no chão, em metros; `y` é a altura do piso. */
export interface Area { readonly x0: number; readonly z0: number; readonly x1: number; readonly z1: number; readonly y: number }
/** Onde o modo com bomba acontece em um cenário. */
export interface Arena { readonly sites: Readonly<Record<Site, Area>>; readonly bases: Readonly<Record<Side, Area>> }

/** Por `id` do cenário. Quem não está aqui ainda não serve para o modo. */
export const ARENAS: Readonly<Record<string, Arena>> = {
  warehouse: {
    sites: {
      // Corredor oeste, entre as caixas e a primeira estante.
      A: { x0: -14, z0: -9, x1: -8, z1: -1, y: 0 },
      // Triagem, entre as duas linhas de esteiras.
      B: { x0: 37, z0: -6, x1: 43, z1: 2, y: 0 },
    },
    bases: {
      // Pátio, sob a marquise e ao lado do portão, para não haver linha de visão até o depósito.
      attack: { x0: 8, z0: 31, x1: 16, z1: 35, y: 0 },
      // Depósito sob o mezanino.
      defense: { x0: 9.5, z0: -29.5, x1: 21.5, z1: -24, y: 0 },
    },
  },
  city: {
    sites: {
      // Beco oeste, na boca da viela que vem da avenida.
      A: { x0: -27.5, z0: 12, x1: -21.5, z1: 19, y: 0 },
      // Canteiro de obra a leste do cruzamento, atrás do tapume.
      B: { x0: 12.5, z0: 8, x1: 19.5, z1: 15, y: 0 },
    },
    bases: {
      // Recuo da praça, atrás do quarteirão, e vão entre dois prédios ao norte: nenhum dos dois é visto da avenida.
      attack: { x0: -22, z0: 50.4, x1: -13, z1: 54.4, y: 0 },
      defense: { x0: -19, z0: -28, x1: -10, z1: -24, y: 0 },
    },
  },
};

/** Meio andar de folga: quem está na passarela por cima não conta. */
const LEVEL = 1.2;
/** Distância entre companheiros ao nascer. */
const APART = 1.4;

const flat = (a: P3, b: P3): number => Math.hypot(a.x - b.x, a.z - b.z);
const node = (nav: NavGrid, n: number): P3 => ({ x: nav.px[n]!, y: nav.py[n]!, z: nav.pz[n]! });

export const inside = (a: Area, p: P3): boolean => p.x >= a.x0 && p.x <= a.x1 && p.z >= a.z0 && p.z <= a.z1 && Math.abs(p.y - a.y) < LEVEL;
export const siteAt = (arena: Arena, p: P3): Site | null => (inside(arena.sites.A, p) ? 'A' : inside(arena.sites.B, p) ? 'B' : null);

/** Todo o chão livre da área. */
export const floorOf = (nav: NavGrid, a: Area): P3[] => Array.from(nav.open, (n) => node(nav, n)).filter((p) => inside(a, p));
/** Ponto livre mais perto do meio da área. */
export function middle(nav: NavGrid, a: Area): P3 {
  const c = { x: (a.x0 + a.x1) / 2, y: a.y, z: (a.z0 + a.z1) / 2 };
  return floorOf(nav, a).reduce((p, q) => (flat(q, c) < flat(p, c) ? q : p));
}

/** A mesma área com `m` metros a mais, ou a menos, de cada lado. */
export const grow = (a: Area, m: number): Area => ({ x0: a.x0 - m, z0: a.z0 - m, x1: a.x1 + m, z1: a.z1 + m, y: a.y });
/** Dois caminhos da base ao ponto: o mais curto e outro que não passa por ele, fora das duas pontas. */
export function routes(nav: NavGrid, base: Area, site: Area): [P3[], P3[]] {
  const [a, b] = [base, site].map((r) => { const p = middle(nav, r); return nav.nearest(p.x, p.y, p.z); }) as [number, number];
  const free = [grow(base, 5), grow(site, 5)], end = (n: number): boolean => free.some((e) => inside(e, node(nav, n)));
  const first = nav.search(a, b), used = first.filter((n) => !end(n)).map((n) => node(nav, n)), near = new Set<number>();
  for (let n = 0; n < nav.size; n++) if (used.some((p) => Math.abs(p.x - nav.px[n]!) < 1.5 && Math.abs(p.y - nav.py[n]!) < 1 && Math.hypot(p.x - nav.px[n]!, p.z - nav.pz[n]!) < 1.5) && !end(n)) near.add(n);
  return [first.map((n) => node(nav, n)), nav.search(a, b, near).map((n) => node(nav, n))];
}

/** Lugares para nascer dentro da base, sorteados e afastados entre si. */
export function baseSpots(nav: NavGrid, rng: Rng, base: Area, count: number): P3[] {
  const free = floorOf(nav, base), out: P3[] = [];
  while (out.length < count && free.length) {
    const p = free.splice(rng.int(0, free.length - 1), 1)[0]!;
    if (out.every((q) => flat(p, q) >= APART)) out.push(p);
  }
  if (out.length < count) throw new Error(`Base pequena demais: ${out.length} de ${count} lugares`);
  return out;
}
