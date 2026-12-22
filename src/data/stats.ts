import { UPGRADES, type UpgradeId } from './upgrades';

export type UpgradeLevels = Partial<Record<UpgradeId, number>>;

export interface PlayerStats {
  maxHealth: number;
  startArmor: number;
  speedMul: number;
  reserveMul: number;
  reloadMul: number;
  recoilMul: number;
}

/** Valor do atributo num nível. Sempre calculado do zero a partir da base, então um bônus nunca se acumula duas vezes. */
export function upgradeValue(id: UpgradeId, level: number): number {
  const u = UPGRADES[id];
  const lv = Math.max(0, Math.min(level, u.costs.length));
  return u.base + u.perLevel * lv;
}

export function computeStats(levels: UpgradeLevels): PlayerStats {
  const v = (id: UpgradeId): number => upgradeValue(id, levels[id] ?? 0);
  return { maxHealth: v('vitality'), startArmor: v('armor'), speedMul: v('mobility'), reserveMul: v('reserve'), reloadMul: v('reload'), recoilMul: v('stability') };
}
