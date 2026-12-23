import type { EnemyDef } from '../../data/enemies';
import { GEAR } from '../../data/gear';
import { WEAPONS, type GunId } from '../../data/weapons';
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

const isGun = (id: string): id is GunId => id in WEAPONS && WEAPONS[id as GunId].slot !== 'melee';
/** A última arma comprada é a que se usa; sem nenhuma, a pistola. */
const gunOf = (items: readonly string[]): GunId => [...items].reverse().find(isGun) ?? 'pistol';

/** Na defesa, estes lugares garantem o kit de desarme antes do colete; os outros só com o que sobrar. */
const DEFUSERS: readonly number[] = [0, 3];

/** Compras de um bot no começo da rodada: a melhor arma que o dinheiro alcança e, com o que sobrar, kit e colete. */
export function shopping(seat: number, money: number, items: readonly string[], side: Side): Purchase[] {
  const out: Purchase[] = [], wish = side === 'defense' && seat % PER_TEAM === GUARD_SEAT ? GUARD_WISH : WISH[seat % PER_TEAM]!, owned = wish.indexOf(gunOf(items));
  const take = (id: string, price: number): void => { out.push({ id, price }); money -= price; };
  const gun = wish.find((w, i) => (owned < 0 || i < owned) && WEAPONS[w].cost <= money);
  if (gun) take(gun, WEAPONS[gun].cost);
  const kit = (): void => { if (side === 'defense' && ![...items, ...out.map((p) => p.id)].includes(KIT) && KIT_PRICE <= money) take(KIT, KIT_PRICE); };
  if (DEFUSERS.includes(seat)) kit();
  if (!items.includes('military') && GEAR.military.cost <= money) take('military', GEAR.military.cost);
  else if (!items.includes('military') && !items.includes('vest') && GEAR.vest.cost <= money) take('vest', GEAR.vest.cost);
  kit();
  return out;
}

/** Como luta quem carrega estes itens. A vida é igual para todos: o que muda é a arma e o colete. */
export function fighterDef(items: readonly string[], squad: SquadId): EnemyDef {
  return { ...gunner(gunOf(items), squad), health: 100, armor: items.includes('military') ? GEAR.military.armor : items.includes('vest') ? GEAR.vest.armor : 0 };
}
