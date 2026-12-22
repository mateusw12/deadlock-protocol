import { GEAR, GEAR_LIST, isVest, type GearId, type VestId } from '../data/gear';
import { GRENADE_LIST, noGrenades, type GrenadeCounts } from '../data/grenades';
import { STARTING_WEAPONS, WEAPONS, type WeaponId, type WeaponSlot } from '../data/weapons';
import { UPGRADES, type UpgradeId } from '../data/upgrades';
import type { UpgradeLevels } from '../data/stats';

export const SAVE_VERSION = 6;
const KEY = 'linha-morta:save';

export interface LevelRecord { bestTime: number; bestAccuracy: number }

export interface SaveData {
  version: number;
  credits: number;
  weapons: WeaponId[];
  primary: WeaponId | null;
  /** Arma do segundo espaço; a pistola inicial é o padrão. */
  sidearm: WeaponId;
  melee: WeaponId;
  /** Granadas compradas e ainda não usadas. */
  grenades: GrenadeCounts;
  /** Coletes e escudo comprados, e o que está em uso. O escudo ocupa o lugar da arma principal. */
  gear: GearId[];
  vest: VestId | null;
  shield: boolean;
  upgrades: UpgradeLevels;
  /** Quantas fases foram concluídas em sequência (a próxima está desbloqueada). */
  completed: number;
  records: Record<number, LevelRecord>;
}

export function newSave(): SaveData {
  return { version: SAVE_VERSION, credits: 900, weapons: [...STARTING_WEAPONS], primary: null, sidearm: 'pistol', melee: 'knife', grenades: noGrenades(), gear: [], vest: null, shield: false, upgrades: {}, completed: 0, records: {} };
}

const isObj = (v: unknown): v is Record<string, unknown> => typeof v === 'object' && v !== null && !Array.isArray(v);
const count = (v: unknown, max: number): number => (typeof v === 'number' && Number.isFinite(v) ? Math.max(0, Math.min(max, Math.floor(v))) : 0);

/** Lê qualquer versão conhecida e descarta valores inválidos em vez de falhar. */
export function parseSave(raw: string | null, levelCount: number): SaveData {
  if (!raw) return newSave();
  let data: unknown;
  try { data = JSON.parse(raw); } catch { return newSave(); }
  if (!isObj(data) || typeof data.version !== 'number' || data.version > SAVE_VERSION) return newSave();
  const save = newSave();
  save.credits = count(data.credits, 9_999_999);
  const owned = Array.isArray(data.weapons) ? data.weapons.filter((w): w is WeaponId => typeof w === 'string' && w in WEAPONS) : [];
  save.weapons = [...new Set([...STARTING_WEAPONS, ...owned])];
  if (isObj(data.upgrades)) {
    for (const id of Object.keys(UPGRADES) as UpgradeId[]) {
      const lv = count(data.upgrades[id], UPGRADES[id].costs.length);
      if (lv > 0) save.upgrades[id] = lv;
    }
  }
  // v1 guardava a lista de fases concluídas; v2 guarda só a contagem em sequência.
  if (Array.isArray(data.completed)) { while ((data.completed as unknown[]).includes(save.completed)) save.completed++; } else save.completed = count(data.completed, levelCount);
  save.completed = Math.min(save.completed, levelCount);
  const owns = (v: unknown, slot: WeaponSlot): WeaponId | null => (save.weapons.includes(v as WeaponId) && WEAPONS[v as WeaponId].slot === slot ? (v as WeaponId) : null);
  save.primary = owns(data.primary, 'primary');
  // Saves até a v2 não tinham escolha de arma secundária.
  save.sidearm = owns(data.sidearm, 'sidearm') ?? 'pistol';
  // Saves até a v3 não tinham faca; ela entra em `weapons` com o equipamento inicial.
  save.melee = owns(data.melee, 'melee') ?? 'knife';
  // Saves até a v4 não tinham granadas.
  if (isObj(data.grenades)) for (const g of GRENADE_LIST) save.grenades[g.id] = count(data.grenades[g.id], g.max);
  // Saves até a v5 não tinham coletes nem escudo.
  const gear = Array.isArray(data.gear) ? (data.gear as unknown[]) : [];
  save.gear = GEAR_LIST.map((g) => g.id).filter((id) => gear.includes(id));
  const vest = save.gear.find((id) => id === data.vest);
  save.vest = vest && isVest(vest) ? vest : null;
  save.shield = data.shield === true && save.gear.includes(GEAR.shield.id);
  if (save.shield) save.primary = null;
  if (isObj(data.records)) {
    for (const [k, r] of Object.entries(data.records)) if (isObj(r) && typeof r.bestTime === 'number' && typeof r.bestAccuracy === 'number') save.records[Number(k)] = { bestTime: r.bestTime, bestAccuracy: r.bestAccuracy };
  }
  return save;
}

export function loadSave(levelCount: number): SaveData {
  try { return parseSave(localStorage.getItem(KEY), levelCount); } catch { return newSave(); }
}

/** Falso quando o navegador bloqueia o armazenamento. */
export function storeSave(s: SaveData): boolean {
  try { localStorage.setItem(KEY, JSON.stringify(s)); return true; } catch { return false; }
}
