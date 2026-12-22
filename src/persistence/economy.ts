import { GEAR, type GearId } from '../data/gear';
import { GRENADE_LIST, GRENADES, noGrenades, type GrenadeCounts, type GrenadeId } from '../data/grenades';
import { UPGRADES, type UpgradeId } from '../data/upgrades';
import { WEAPONS, type WeaponId } from '../data/weapons';
import type { SaveData } from './save';

export type ShopResult = { ok: true; save: SaveData } | { ok: false; reason: string };
const fail = (reason: string): ShopResult => ({ ok: false, reason });

/** Arma principal e escudo disputam a mesma mão. */
const hold = (s: SaveData, id: WeaponId): SaveData => ({ ...s, [WEAPONS[id].slot]: id, shield: s.shield && WEAPONS[id].slot !== 'primary' });

export function weaponBlocker(s: SaveData, id: WeaponId): string | null {
  const w = WEAPONS[id];
  if (s.weapons.includes(id)) return 'Você já tem este equipamento';
  if (s.completed < w.requiresLevel) return `Conclua a fase ${w.requiresLevel}`;
  if (s.credits < w.cost) return `Faltam ${w.cost - s.credits} créditos`;
  return null;
}

export function buyWeapon(s: SaveData, id: WeaponId): ShopResult {
  const no = weaponBlocker(s, id);
  if (no) return fail(no);
  const w = WEAPONS[id];
  return { ok: true, save: hold({ ...s, credits: s.credits - w.cost, weapons: [...s.weapons, id] }, id) };
}

export function equipWeapon(s: SaveData, id: WeaponId): ShopResult {
  if (!s.weapons.includes(id)) return fail('Compre antes de equipar');
  return { ok: true, save: hold(s, id) };
}

export function gearBlocker(s: SaveData, id: GearId): string | null {
  const g = GEAR[id];
  if (s.gear.includes(id)) return 'Você já tem este equipamento';
  if (s.completed < g.requiresLevel) return `Conclua a fase ${g.requiresLevel}`;
  if (s.credits < g.cost) return `Faltam ${g.cost - s.credits} créditos`;
  return null;
}

export function buyGear(s: SaveData, id: GearId): ShopResult {
  const no = gearBlocker(s, id);
  return no ? fail(no) : wear({ ...s, credits: s.credits - GEAR[id].cost, gear: [...s.gear, id] }, id, true);
}

/** Veste ou tira. Só um colete por vez; o escudo manda a arma principal para a base. */
export function wear(s: SaveData, id: GearId, on: boolean): ShopResult {
  if (!s.gear.includes(id)) return fail('Compre antes de equipar');
  if (id === 'shield') return { ok: true, save: { ...s, shield: on, primary: on ? null : s.primary } };
  return { ok: true, save: { ...s, vest: on ? id : s.vest === id ? null : s.vest } };
}

export function grenadeBlocker(s: SaveData, id: GrenadeId): string | null {
  const g = GRENADES[id];
  if (s.grenades[id] >= g.max) return g.max > 1 ? `Cabem só ${g.max} no cinto` : 'Cabe só uma no cinto';
  if (s.completed < g.requiresLevel) return `Conclua a fase ${g.requiresLevel}`;
  if (s.credits < g.cost) return `Faltam ${g.cost - s.credits} créditos`;
  return null;
}

export function buyGrenade(s: SaveData, id: GrenadeId): ShopResult {
  const no = grenadeBlocker(s, id);
  if (no) return fail(no);
  return { ok: true, save: { ...s, credits: s.credits - GRENADES[id].cost, grenades: { ...s.grenades, [id]: s.grenades[id] + 1 } } };
}

/** Preço do próximo nível, ou null no máximo. */
export function nextUpgradeCost(s: SaveData, id: UpgradeId): number | null { return UPGRADES[id].costs[s.upgrades[id] ?? 0] ?? null; }

export function upgradeBlocker(s: SaveData, id: UpgradeId): string | null {
  const u = UPGRADES[id];
  const cost = nextUpgradeCost(s, id);
  if (cost === null) return 'Nível máximo';
  if (u.requires && (s.upgrades[u.requires.upgrade] ?? 0) < u.requires.level) return `Exige ${UPGRADES[u.requires.upgrade].name} nível ${u.requires.level}`;
  if (s.credits < cost) return `Faltam ${cost - s.credits} créditos`;
  return null;
}

export function buyUpgrade(s: SaveData, id: UpgradeId): ShopResult {
  const no = upgradeBlocker(s, id);
  const cost = nextUpgradeCost(s, id);
  if (no || cost === null) return fail(no ?? 'Nível máximo');
  return { ok: true, save: { ...s, credits: s.credits - cost, upgrades: { ...s.upgrades, [id]: (s.upgrades[id] ?? 0) + 1 } } };
}

export interface LevelOutcome { level: number; objectives: number; bounty: number; levelReward: number; time: number; accuracy: number; /** Granadas gastas na fase. */ grenades?: GrenadeCounts }
export interface RewardBreakdown { objectives: number; bounty: number; completion: number; total: number; firstTime: boolean }

/** Repetir uma fase concluída rende metade. */
export function rewardFor(s: SaveData, o: LevelOutcome): RewardBreakdown {
  const firstTime = o.level >= s.completed;
  const k = firstTime ? 1 : 0.5;
  const objectives = Math.round(o.objectives * k);
  const bounty = Math.round(o.bounty * k);
  const completion = Math.round(o.levelReward * k);
  return { objectives, bounty, completion, total: objectives + bounty + completion, firstTime };
}

function spend(have: GrenadeCounts, used: GrenadeCounts = noGrenades()): GrenadeCounts {
  const left = noGrenades();
  for (const { id } of GRENADE_LIST) left[id] = Math.max(0, have[id] - used[id]);
  return left;
}

/** Só a fase concluída gasta as granadas: quem cai ou desiste volta com as que tinha, como acontece com os créditos. */
export function completeLevel(s: SaveData, o: LevelOutcome, levelCount: number): SaveData {
  if (o.level > s.completed) return s;
  const r = rewardFor(s, o);
  const old = s.records[o.level];
  return {
    ...s,
    credits: s.credits + r.total,
    grenades: spend(s.grenades, o.grenades),
    completed: Math.min(levelCount, Math.max(s.completed, o.level + 1)),
    records: { ...s.records, [o.level]: { bestTime: Math.min(old?.bestTime ?? Infinity, o.time), bestAccuracy: Math.max(old?.bestAccuracy ?? 0, o.accuracy) } },
  };
}

export const isUnlocked = (s: SaveData, level: number): boolean => level <= s.completed;
