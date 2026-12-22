import type { SurfaceKind } from './physics';
import type { WeaponId } from '../data/weapons';
import type { PickupDef } from '../levels/types';

export interface P3 { x: number; y: number; z: number }

/** Tudo que a simulação comunica para render, áudio e interface. */
export type SimEvent =
  | { type: 'playerShot'; weapon: WeaponId; dirs: P3[] }
  | { type: 'impact'; p: P3; n: P3; surface: SurfaceKind; byPlayer: boolean }
  | { type: 'dry' }
  | { type: 'reloadStart'; seconds: number }
  | { type: 'reloadEnd' }
  | { type: 'switch'; weapon: WeaponId }
  | { type: 'enemyHit'; id: number; p: P3; head: boolean; killed: boolean; armored: boolean }
  | { type: 'enemyDeath'; id: number; p: P3; dir: P3; bounty: number }
  | { type: 'enemyShot'; id: number; from: P3; to: P3; hit: boolean }
  | { type: 'enemySpotted'; id: number; p: P3 }
  | { type: 'enemySpawn'; id: number }
  | { type: 'playerHit'; amount: number; from: P3 }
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
  slot: 0 | 1 | 2;
}

export const emptyInput = (): PlayerInput => ({ right: 0, forward: 0, yaw: 0, pitch: 0, jump: false, sprint: false, crouch: false, fire: false, aim: false, interact: false, reload: false, slot: 0 });
