import { UPGRADES, type UpgradeId } from '../data/upgrades';
import { WEAPONS, type WeaponId } from '../data/weapons';
import type { SaveData } from './save';

export type ShopResult = { ok: true; save: SaveData } | { ok: false; reason: string };
const fail = (reason: string): ShopResult => ({ ok: false, reason });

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
  return { ok: true, save: { ...s, credits: s.credits - w.cost, weapons: [...s.weapons, id], ...(w.slot === 'primary' ? { primary: id } : { sidearm: id }) } };
}

export function equipWeapon(s: SaveData, id: WeaponId): ShopResult {
  if (!s.weapons.includes(id)) return fail('Compre antes de equipar');
  return { ok: true, save: { ...s, ...(WEAPONS[id].slot === 'primary' ? { primary: id } : { sidearm: id }) } };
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

export interface LevelOutcome { level: number; objectives: number; bounty: number; levelReward: number; time: number; accuracy: number }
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

export function completeLevel(s: SaveData, o: LevelOutcome, levelCount: number): SaveData {
  if (o.level > s.completed) return s;
  const r = rewardFor(s, o);
  const old = s.records[o.level];
  return {
    ...s,
    credits: s.credits + r.total,
    completed: Math.min(levelCount, Math.max(s.completed, o.level + 1)),
    records: { ...s.records, [o.level]: { bestTime: Math.min(old?.bestTime ?? Infinity, o.time), bestAccuracy: Math.max(old?.bestAccuracy ?? 0, o.accuracy) } },
  };
}

export const isUnlocked = (s: SaveData, level: number): boolean => level <= s.completed;
