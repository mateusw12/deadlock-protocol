import type { EnemyDef } from '../../data/enemies';
import { GEAR, type VestId } from '../../data/gear';
import { GRENADE_LIST, GRENADES, noGrenades, type GrenadeCounts, type GrenadeId } from '../../data/grenades';
import { WEAPON_LIST, WEAPONS, type GunId } from '../../data/weapons';
import { gunner } from '../roster';
import type { SquadId } from '../squads';
import type { Side } from './BombMatch';
import { KIT, KIT_PRICE, PER_TEAM } from './rules';

export interface Purchase { id: string; price: number }

/** O que cada lugar do time quer comprar, da preferida à de aperto. */
const WISH: readonly (readonly GunId[])[] = [
  ['carbine', 'smg'],
  ['bullpup', 'shotgun', 'smg'],
  ['marksman', 'carbine', 'smg'],
  ['pdw', 'shotgun', 'smg'],
  ['minigun', 'lmg', 'carbine', 'smg'],
];
/** Defendendo, este lugar segura o ponto de perto. */
const GUARD_SEAT = 3;
const GUARD_WISH: readonly GunId[] = ['pump', 'pdw', 'shotgun', 'smg'];

/** Toda arma que um bot pode ter na mão neste modo. */
export const ARMORY: readonly GunId[] = [...new Set<GunId>(['pistol', ...WISH.flat(), ...GUARD_WISH])];

const isGun = (id: string): id is GunId => id in WEAPONS && WEAPONS[id as GunId].slot !== 'melee';
/** A última arma comprada é a que se usa; sem nenhuma, a pistola. */
const gunOf = (items: readonly string[]): GunId => [...items].reverse().find(isGun) ?? 'pistol';

/** Na defesa, estes lugares garantem o kit de desarme antes do colete; os outros só com o que sobrar. */
const DEFUSERS: readonly number[] = [0, 3];

/** Granadas de cada lugar do time, na ordem de compra. */
const POUCH: readonly (readonly GrenadeId[])[] = [['smoke', 'flash'], ['flash', 'frag'], ['smoke', 'flash'], ['frag', 'flash'], ['flash', 'frag']];

/** Compras de um bot no começo da rodada: a melhor arma que o dinheiro alcança e, com o que sobrar, kit e colete; quem segue estratégia (`tactical`) leva também granadas. */
export function shopping(seat: number, money: number, items: readonly string[], side: Side, tactical = false): Purchase[] {
  const out: Purchase[] = [], wish = side === 'defense' && seat % PER_TEAM === GUARD_SEAT ? GUARD_WISH : WISH[seat % PER_TEAM]!, owned = wish.indexOf(gunOf(items));
  const take = (id: string, price: number): void => { out.push({ id, price }); money -= price; };
  const gun = wish.find((w, i) => (owned < 0 || i < owned) && WEAPONS[w].cost <= money);
  if (gun) take(gun, WEAPONS[gun].cost);
  const kit = (): void => { if (side === 'defense' && ![...items, ...out.map((p) => p.id)].includes(KIT) && KIT_PRICE <= money) take(KIT, KIT_PRICE); };
  if (DEFUSERS.includes(seat)) kit();
  if (!items.includes('military') && GEAR.military.cost <= money) take('military', GEAR.military.cost);
  else if (!items.includes('military') && !items.includes('vest') && GEAR.vest.cost <= money) take('vest', GEAR.vest.cost);
  kit();
  if (tactical) for (const id of POUCH[seat % PER_TEAM]!) if (!items.includes(id) && GRENADES[id].cost <= money) take(id, GRENADES[id].cost);
  return out;
}

const VESTS: readonly VestId[] = ['vest', 'military'];
/** Tudo o que o jogador pode comprar na rodada, na ordem da loja. O escudo fica de fora deste modo. */
export const CATALOG: readonly Purchase[] = [
  ...WEAPON_LIST.filter((w) => isGun(w.id) && w.cost > 0).map((w) => ({ id: w.id, price: w.cost })),
  ...VESTS.map((id) => ({ id, price: GEAR[id].cost })),
  ...GRENADE_LIST.map((g) => ({ id: g.id, price: g.cost })),
  { id: KIT, price: KIT_PRICE },
];

/** O que o jogador leva para a rodada. */
export interface Outfit { primary: GunId | null; sidearm: GunId; vest: VestId | null; grenades: GrenadeCounts }
/** Equipamento de quem carrega estes itens: de cada tipo, vale o comprado por último. */
export function outfit(items: readonly string[]): Outfit {
  const guns = items.filter(isGun), last = (slot: 'primary' | 'sidearm'): GunId | null => guns.filter((g) => WEAPONS[g].slot === slot).pop() ?? null, grenades = noGrenades();
  for (const i of items) if (i in GRENADES) grenades[i as GrenadeId]++;
  return { primary: last('primary'), sidearm: last('sidearm') ?? 'pistol', vest: items.includes('military') ? 'military' : items.includes('vest') ? 'vest' : null, grenades };
}

/** Por que um item não está à venda: fora da compra, é do outro lado, já tem, falta dinheiro ou o escudo ocupa a mão. */
export type Refusal = 'closed' | 'side' | 'owned' | 'money' | 'shield';
/** Só olha o que a pessoa carrega e o lado dela; fase e dinheiro são da partida. */
export function unfit(id: string, items: readonly string[], side: Side): Extract<Refusal, 'side' | 'owned'> | null {
  if (id === KIT) return side !== 'defense' ? 'side' : items.includes(KIT) ? 'owned' : null;
  const now = outfit(items);
  if (id in GRENADES) return now.grenades[id as GrenadeId] >= GRENADES[id as GrenadeId].max ? 'owned' : null;
  return id === now.primary || id === now.sidearm || id === now.vest || (id === 'vest' && now.vest === 'military') ? 'owned' : null;
}

/** Como luta quem carrega estes itens. A vida é igual para todos: o que muda é a arma e o colete. */
export function fighterDef(items: readonly string[], squad: SquadId): EnemyDef {
  return { ...gunner(gunOf(items), squad), health: 100, armor: items.includes('military') ? GEAR.military.armor : items.includes('vest') ? GEAR.vest.armor : 0 };
}
