import type { GunId } from './weapons';

export type EnemyKind = 'scout' | 'heavy' | 'marksman';

export interface EnemyDef {
  kind: EnemyKind;
  name: string;
  health: number;
  armor: number;
  walkSpeed: number;
  runSpeed: number;
  /** Segundos entre ver o jogador e reagir. */
  reaction: number;
  sightRange: number;
  /** Meio-ângulo do cone de visão, em graus. */
  sightHalfAngle: number;
  hearing: number;
  damage: number;
  /** Disparos por rajada e intervalos, em segundos. */
  burst: [number, number];
  shotInterval: number;
  burstPause: [number, number];
  /** Erro angular da mira, em graus, com o jogador parado. */
  aimError: number;
  /** Distância em que prefere combater. */
  preferred: [number, number];
  /** 0–1: chance de avançar em vez de reposicionar. */
  aggression: number;
  /** Troca de posição lateral durante o combate. */
  strafes: boolean;
  holdsPosition: boolean;
  headY: number;
  height: number;
  radius: number;
  bounty: number;
  weapon: GunId;
  /** Modelo do corpo em `models/enemies`; sem ele vale o da função. */
  body?: string;
  /** Só na Partida Livre: circula pelo mapa atrás de combate, procura cobertura e se recupera. */
  roams?: boolean;
  /** Segundos parado em cada ponto da ronda. */
  linger?: [number, number];
}

export const ENEMIES: Record<EnemyKind, EnemyDef> = {
  scout: {
    kind: 'scout', name: 'Batedor', health: 80, armor: 0, walkSpeed: 1.5, runSpeed: 4.6, reaction: 0.55,
    sightRange: 38, sightHalfAngle: 62, hearing: 26, damage: 7, burst: [3, 5], shotInterval: 0.1, burstPause: [0.7, 1.4],
    aimError: 2.6, preferred: [6, 16], aggression: 0.7, strafes: true, holdsPosition: false,
    headY: 1.62, height: 1.76, radius: 0.32, bounty: 25, weapon: 'smg',
  },
  heavy: {
    kind: 'heavy', name: 'Couraça', health: 170, armor: 90, walkSpeed: 1.2, runSpeed: 2.7, reaction: 0.85,
    sightRange: 32, sightHalfAngle: 52, hearing: 22, damage: 10, burst: [6, 10], shotInterval: 0.12, burstPause: [1.1, 1.9],
    aimError: 3.2, preferred: [3, 12], aggression: 0.95, strafes: false, holdsPosition: false,
    headY: 1.74, height: 1.9, radius: 0.4, bounty: 60, weapon: 'carbine',
  },
  marksman: {
    kind: 'marksman', name: 'Vigia', health: 75, armor: 15, walkSpeed: 1.3, runSpeed: 3.8, reaction: 1.1,
    sightRange: 70, sightHalfAngle: 48, hearing: 34, damage: 30, burst: [1, 1], shotInterval: 0.2, burstPause: [2.0, 3.0],
    aimError: 0.9, preferred: [18, 45], aggression: 0.1, strafes: false, holdsPosition: true,
    headY: 1.66, height: 1.8, radius: 0.32, bounty: 45, weapon: 'marksman',
  },
};
