import type { LevelDef } from '../../levels/types';
import { freeLevel, type BotSkill } from '../config';
import type { Side } from './BombMatch';

export interface BombConfig {
  mode: 'bomb';
  skill: BotSkill;
  /** Lado em que o time do jogador começa. */
  side: Side;
  friendlyFire: boolean;
  /** Só bots; o jogador fica fora de campo. */
  watch: boolean;
}

/** O cenário sem nada da campanha e sem itens no chão: aqui munição e colete se compram. */
export const bombLevel = (l: LevelDef, skill: BotSkill): LevelDef => ({ ...freeLevel(l, skill), pickups: [] });
