import type { LevelDef } from '../levels/types';

export type BotSkill = 'easy' | 'normal' | 'hard';
export const MINUTES = [3, 5, 10, 15] as const;
export const SKILLS: readonly BotSkill[] = ['easy', 'normal', 'hard'];
export const SKILL_LABEL: Record<BotSkill, string> = { easy: 'Fácil', normal: 'Normal', hard: 'Difícil' };
export const MAX_TEAM = 8;

export interface MatchConfig {
  /** Índice do cenário. */
  level: number;
  /** Personagens em cada time, contando o jogador. */
  perTeam: number;
  minutes: (typeof MINUTES)[number];
  skill: BotSkill;
}

export const defaultMatch = (): MatchConfig => ({ level: 0, perTeam: 5, minutes: 5, skill: 'normal' });

/** Aceita qualquer coisa guardada e troca o que não serve pelo padrão. */
export function parseMatch(raw: string | null, levels: number): MatchConfig {
  const out = defaultMatch();
  let d: unknown = null;
  try { d = JSON.parse(raw ?? 'null'); } catch { return out; }
  if (typeof d !== 'object' || d === null) return out;
  const o = d as Record<string, unknown>;
  const whole = (v: unknown, min: number, max: number): v is number => typeof v === 'number' && Number.isInteger(v) && v >= min && v <= max;
  if (whole(o.level, 0, levels - 1)) out.level = o.level;
  if (whole(o.perTeam, 1, MAX_TEAM)) out.perTeam = o.perTeam;
  out.minutes = MINUTES.find((m) => m === o.minutes) ?? out.minutes;
  out.skill = SKILLS.find((s) => s === o.skill) ?? out.skill;
  return out;
}

const KEY = 'linha-morta:partida-livre';
export function loadMatch(levels: number): MatchConfig { try { return parseMatch(localStorage.getItem(KEY), levels); } catch { return defaultMatch(); } }
export function storeMatch(c: MatchConfig): void { try { localStorage.setItem(KEY, JSON.stringify(c)); } catch { /* armazenamento bloqueado */ } }

const DIFFICULTY: Record<BotSkill, LevelDef['difficulty']> = {
  easy: { reaction: 1.7, accuracy: 0.6, health: 1 },
  normal: { reaction: 1, accuracy: 1, health: 1 },
  hard: { reaction: 0.6, accuracy: 1.45, health: 1 },
};

/** O cenário sem nada da campanha: portões abertos, sem objetivos, terminais nem inimigos marcados. */
export const freeLevel = (l: LevelDef, skill: BotSkill): LevelDef => ({ ...l, spawns: [], objectives: [], terminals: [], gates: [], difficulty: DIFFICULTY[skill] });
