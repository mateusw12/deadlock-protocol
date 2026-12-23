import type { SurfaceKind } from './physics';
import type { GrenadeEvent } from '../combat/grenades';
import type { Team } from '../enemies/Enemy';
import type { MeleeKind, SwingSide } from '../combat/melee';
import type { VestId } from '../data/gear';
import type { GrenadeId } from '../data/grenades';
import type { GunId, WeaponId } from '../data/weapons';
import type { PickupDef } from '../levels/types';
import type { BombEvent } from '../match/bomb/BombMatch';

export interface P3 { x: number; y: number; z: number }

/** Tudo que a simulação comunica para render, áudio e interface. */
export type SimEvent =
  | GrenadeEvent
  /** Granada na mão: ao sacar ou ao trocar de tipo. */
  | { type: 'grenadeDraw'; id: GrenadeId }
  /** O clarão pegou o jogador; `strength` de 0 a 1. */
  | { type: 'flashed'; strength: number }
  | { type: 'enemyStunned'; id: number; seconds: number }
  /** Onda de choque no jogador; `strength` de 0 a 1. */
  | { type: 'shocked'; strength: number; from: P3 }
  | { type: 'playerShot'; weapon: GunId; dirs: P3[]; /** Onde cada projétil parou. */ ends: P3[] }
  /** Começo do golpe de faca; o acerto chega depois, como `enemyHit` ou `impact`. */
  | { type: 'swing'; kind: MeleeKind; side: SwingSide; seconds: number; windup: number }
  | { type: 'inspect' }
  | { type: 'impact'; p: P3; n: P3; surface: SurfaceKind; byPlayer: boolean; blade?: boolean }
  | { type: 'dry' }
  | { type: 'spin' }
  /** `next`: mais um cartucho da mesma recarga. */
  | { type: 'reloadStart'; seconds: number; next?: boolean }
  /** `cut`: interrompida por um disparo. */
  | { type: 'reloadEnd'; cut?: boolean }
  | { type: 'switch'; weapon: WeaponId }
  | { type: 'enemyHit'; id: number; p: P3; head: boolean; killed: boolean; armored: boolean; blade: boolean; /** Rumo do disparo. */ dir: P3; /** Vida perdida. */ dealt: number; /** Quem acertou; -1 é o jogador. */ by: number }
  /** `power`: empurrão no corpo, em m/s. Explosão arremessa o corpo inteiro. */
  | { type: 'enemyDeath'; id: number; p: P3; dir: P3; bounty: number; stealth: boolean; head: boolean; power: number; blast: boolean; by: number }
  /** `hit` vale para o corpo e para o escudo do jogador. */
  | { type: 'enemyShot'; id: number; from: P3; to: P3; hit: boolean }
  | { type: 'enemySpotted'; id: number; p: P3 }
  | { type: 'enemySpawn'; id: number }
  | { type: 'playerHit'; amount: number; from: P3 }
  /** Tiro repelido pelo escudo: ponto na placa (`u`, `v` de -1 a 1) e onde o ricochete termina. */
  | { type: 'shieldHit'; p: P3; to: P3; from: P3; u: number; v: number; raised: boolean }
  | { type: 'guard'; up: boolean }
  | { type: 'playerDeath' }
  /** Partida livre: `by` e `victim` são participantes; `by` nulo é queda sem autor. */
  | { type: 'kill'; by: number | null; victim: number; weapon: WeaponId | GrenadeId | 'bomb'; head: boolean }
  /** Modo com bomba: fases, bomba e resultado das rodadas. */
  | { type: 'bomb'; event: BombEvent }
  | { type: 'playerSpawn' }
  | { type: 'lastMinute' }
  | { type: 'matchOver'; winner: Team | null }
  | { type: 'footstep'; player: boolean; p: P3; surface: SurfaceKind; loud: number }
  /** Peças da fase que reagiram. */
  | { type: 'door'; kind: 'swing' | 'lift'; open: boolean; wood: boolean; p: P3 }
  | { type: 'doorEnd'; kind: 'swing' | 'lift'; open: boolean; p: P3 }
  | { type: 'glass'; pane: number; p: P3; dir: P3 }
  /** `out` aponta para fora do veículo. */
  | { type: 'tyre'; vehicle: number; tyre: number; p: P3; out: P3 }
  | { type: 'lamp'; prop: number; p: P3; dir: P3; broke: boolean }
  | { type: 'propLand'; p: P3; speed: number; metal: boolean }
  | { type: 'propGone'; prop: number }
  | { type: 'belt'; on: boolean; p: P3 }
  | { type: 'jump' }
  | { type: 'land'; speed: number }
  | { type: 'pickup'; kind: PickupDef['kind']; index: number }
  /** Compra recusada pelas regras; traz o que a pessoa tem de verdade. */
  | { type: 'denied'; primary: WeaponId | null; sidearm: WeaponId; vest: VestId | null }
  /** Outra pessoa recolheu o item. */
  | { type: 'taken'; index: number }
  /** Item recolhido voltou ao lugar. */
  | { type: 'restock'; index: number }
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
  /** Aperto novo desde o último passo, mesmo que o botão já tenha sido solto; a simulação os consome. */
  fireTap: boolean;
  aimTap: boolean;
  /** Ações de um toque; a simulação as consome. */
  reload: boolean;
  inspect: boolean;
  /** Arremesso direto da granada escolhida. */
  quick: boolean;
  slot: 0 | 1 | 2 | 3 | 4 | 'next' | 'prev' | 'last';
  /** Item comprado na partida livre, pela posição na loja a partir de 1; zero é nenhum. */
  buy: number;
}

export const emptyInput = (): PlayerInput => ({ right: 0, forward: 0, yaw: 0, pitch: 0, jump: false, sprint: false, crouch: false, fire: false, aim: false, interact: false, fireTap: false, aimTap: false, reload: false, inspect: false, quick: false, slot: 0, buy: 0 });
