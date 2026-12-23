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
};

/** Meio andar de folga: quem está na passarela por cima não conta. */
const LEVEL = 1.2;
/** Distância entre companheiros ao nascer. */
const APART = 1.4;

export const inside = (a: Area, p: P3): boolean => p.x >= a.x0 && p.x <= a.x1 && p.z >= a.z0 && p.z <= a.z1 && Math.abs(p.y - a.y) < LEVEL;
export const siteAt = (arena: Arena, p: P3): Site | null => (inside(arena.sites.A, p) ? 'A' : inside(arena.sites.B, p) ? 'B' : null);

/** Lugares para nascer dentro da base, sorteados e afastados entre si. */
export function baseSpots(nav: NavGrid, rng: Rng, base: Area, count: number): P3[] {
  const free = Array.from(nav.open, (n): P3 => ({ x: nav.px[n]!, y: nav.py[n]!, z: nav.pz[n]! })).filter((p) => inside(base, p)), out: P3[] = [];
  while (out.length < count && free.length) {
    const p = free.splice(rng.int(0, free.length - 1), 1)[0]!;
    if (out.every((q) => Math.hypot(p.x - q.x, p.z - q.z) >= APART)) out.push(p);
  }
  if (out.length < count) throw new Error(`Base pequena demais: ${out.length} de ${count} lugares`);
  return out;
}
