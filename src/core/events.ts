import type { SurfaceKind } from './physics';
import type { GrenadeEvent } from '../combat/grenades';
import type { MeleeKind, SwingSide } from '../combat/melee';
import type { GrenadeId } from '../data/grenades';
import type { GunId, WeaponId } from '../data/weapons';
import type { PickupDef } from '../levels/types';

export interface P3 { x: number; y: number; z: number }

/** Tudo que a simulação comunica para render, áudio e interface. */
export type SimEvent =
  | GrenadeEvent
  /** Granada na mão: ao sacar ou ao trocar de tipo. */
  | { type: 'grenadeDraw'; id: GrenadeId }
  /** O clarão pegou o jogador; `strength` de 0 a 1. */
  | { type: 'flashed'; strength: number }
  | { type: 'enemyStunned'; id: number; seconds: number }
  | { type: 'playerShot'; weapon: GunId; dirs: P3[] }
  /** Começo do golpe de faca; o acerto chega depois, como `enemyHit` ou `impact`. */
  | { type: 'swing'; kind: MeleeKind; side: SwingSide; seconds: number; windup: number }
  | { type: 'inspect' }
  | { type: 'impact'; p: P3; n: P3; surface: SurfaceKind; byPlayer: boolean; blade?: boolean }
  | { type: 'dry' }
  | { type: 'spin' }
  | { type: 'reloadStart'; seconds: number }
  | { type: 'reloadEnd' }
  | { type: 'switch'; weapon: WeaponId }
  | { type: 'enemyHit'; id: number; p: P3; head: boolean; killed: boolean; armored: boolean; blade: boolean }
  | { type: 'enemyDeath'; id: number; p: P3; dir: P3; bounty: number; stealth: boolean }
  /** `hit` vale para o corpo e para o escudo do jogador. */
  | { type: 'enemyShot'; id: number; from: P3; to: P3; hit: boolean }
  | { type: 'enemySpotted'; id: number; p: P3 }
  | { type: 'enemySpawn'; id: number }
  | { type: 'playerHit'; amount: number; from: P3 }
  /** Tiro repelido pelo escudo: ponto na placa (`u`, `v` de -1 a 1) e onde o ricochete termina. */
  | { type: 'shieldHit'; p: P3; to: P3; from: P3; u: number; v: number; raised: boolean }
  | { type: 'guard'; up: boolean }
  | { type: 'playerDeath' }
  | { type: 'footstep'; player: boolean; p: P3; surface: SurfaceKind; loud: number }
  | { type: 'jump' }
  | { type: 'land'; speed: number }
  | { type: 'pickup'; kind: PickupDef['kind']; index: number }
  | { type: 'terminal'; id: string }
  | { type: 'gate'; index: number }
  | { type: 'objectiveStart'; index: number; label: string }
  | { type: 'objectiveDone'; index: number; reward: number }
  | { type: 'wave'; group: string }
  | { type: 'won' };

export interface PlayerInput {
  /** -1..1: direita e frente. */
  right: number;
  forward: number;
  /** Radianos absolutos da mira, sem recuo. */
  yaw: number;
  pitch: number;
  jump: boolean;
  sprint: boolean;
  crouch: boolean;
  fire: boolean;
  aim: boolean;
  interact: boolean;
  /** Ações de um toque; a simulação as consome. */
  reload: boolean;
  inspect: boolean;
  /** Arremesso direto da granada escolhida. */
  quick: boolean;
  slot: 0 | 1 | 2 | 3 | 4 | 'next' | 'prev' | 'last';
}

export const emptyInput = (): PlayerInput => ({ right: 0, forward: 0, yaw: 0, pitch: 0, jump: false, sprint: false, crouch: false, fire: false, aim: false, interact: false, reload: false, inspect: false, quick: false, slot: 0 });
