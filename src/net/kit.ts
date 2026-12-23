import type { Player, Loadout } from '../player/Player';
import { computeStats } from '../data/stats';
import { RELEASE_TIME } from '../combat/grenades';
import { GRENADE_LIST } from '../data/grenades';
import { NO_GEAR, type Gear } from '../enemies/Enemy';
import type { SaveData } from '../persistence/save';

/** Equipamento de quem entra numa partida livre; ninguém entra só com a pistola. */
export const matchLoadout = (s: SaveData): Loadout => ({ primary: s.primary ?? (s.shield ? null : 'smg'), sidearm: s.sidearm, melee: s.melee, grenades: s.grenades, vest: s.vest, shield: s.shield, stats: computeStats(s.upgrades) });

/** O que vai nas mãos, em bits: granada (1 a 3), braço armado 4, por baixo 8, já solta 16 e escudo 32. */
export function packGear({ holding, hand, belt, shield }: Player): number {
  const nade = holding ? GRENADE_LIST.findIndex((g) => g.id === belt.selected) + 1 : 0;
  const throwing = (hand.phase === 'pin' || hand.phase === 'ready' ? 4 : 0) | (hand.how === 'short' ? 8 : 0) | (hand.phase === 'throw' && hand.t >= RELEASE_TIME ? 16 : 0);
  return nade | (nade ? throwing : 0) | (shield ? 32 : 0);
}
/** O mesmo para um bot, que só leva granada na mão. */
export const packBotGear = ({ nade, armed, thrown }: Gear): number => (nade ? GRENADE_LIST.findIndex((g) => g.id === nade) + 1 + (armed ? 4 : 0) + (thrown ? 16 : 0) : 0);
export const unpackGear = (k: number, guard: number): Gear => (k ? { nade: GRENADE_LIST[(k & 3) - 1]?.id ?? null, armed: (k & 4) !== 0, low: (k & 8) !== 0, thrown: (k & 16) !== 0, shield: (k & 32) !== 0, guard } : NO_GEAR);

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
