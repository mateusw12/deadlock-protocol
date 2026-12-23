import type { LevelDef } from '../../levels/types';
import { freeLevel, SKILLS, type BotSkill } from '../config';
import type { Side } from './BombMatch';

/** Único cenário adaptado até aqui: Galpão 12. */
export const BOMB_LEVEL = 0;

export interface BombConfig {
  mode: 'bomb';
  skill: BotSkill;
  /** Lado em que o time do jogador começa. */
  side: Side;
  friendlyFire: boolean;
  /** Só bots; o jogador fica fora de campo. */
  watch: boolean;
}

export const defaultBomb = (): BombConfig => ({ mode: 'bomb', skill: 'normal', side: 'attack', friendlyFire: false, watch: false });

/** Aceita qualquer coisa guardada e troca o que não serve pelo padrão. */
export function parseBomb(raw: string | null): BombConfig {
  const out = defaultBomb();
  let d: unknown = null;
  try { d = JSON.parse(raw ?? 'null'); } catch { return out; }
  if (typeof d !== 'object' || d === null) return out;
  const o = d as Record<string, unknown>;
  out.skill = SKILLS.find((s) => s === o.skill) ?? out.skill;
  if (o.side === 'defense') out.side = 'defense';
  out.friendlyFire = o.friendlyFire === true;
  return out;
}

const KEY = 'linha-morta:bomba';
export function loadBomb(): BombConfig { try { return parseBomb(localStorage.getItem(KEY)); } catch { return defaultBomb(); } }
export function storeBomb(c: BombConfig): void { try { localStorage.setItem(KEY, JSON.stringify(c)); } catch { /* armazenamento bloqueado */ } }

/** O cenário sem nada da campanha e sem itens no chão: aqui munição e colete se compram. */
export const bombLevel = (l: LevelDef, skill: BotSkill): LevelDef => ({ ...freeLevel(l, skill), pickups: [] });
