import type { Player, Loadout } from '../player/Player';
import { computeStats } from '../data/stats';
import { GRENADE_LIST } from '../data/grenades';
import type { SaveData } from '../persistence/save';

/** Equipamento de quem entra numa partida livre; ninguém entra só com a pistola. */
export const matchLoadout = (s: SaveData): Loadout => ({ primary: s.primary ?? (s.shield ? null : 'smg'), sidearm: s.sidearm, melee: s.melee, grenades: s.grenades, vest: s.vest, shield: s.shield, stats: computeStats(s.upgrades) });

/** Tudo o que se conta no jogador, numa ordem só para os dois lados: por arma, munição e reserva; granadas; disparos. */
export function tally(p: Player): number[] {
  return [...p.slots.flatMap((w) => (w ? [w.ammo, w.reserve] : [0, 0])), ...GRENADE_LIST.map((g) => p.belt.count[g.id]), p.shots];
}
/** Soma a diferença que o servidor apontou. */
export function settle(p: Player, d: readonly number[]): void {
  let i = 0;
  for (const w of p.slots) {
    const a = d[i++] ?? 0, r = d[i++] ?? 0;
    if (w) { w.ammo = Math.max(0, Math.min(w.capacity, w.ammo + a)); w.reserve = Math.max(0, Math.min(w.maxReserve, w.reserve + r)); }
  }
  for (const g of GRENADE_LIST) p.belt.count[g.id] = Math.max(0, p.belt.count[g.id] + (d[i++] ?? 0));
  p.shots = Math.max(0, p.shots + (d[i] ?? 0));
}
