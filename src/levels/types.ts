import type { MaterialId } from '../data/materials';
import type { PropId } from '../data/props';
import type { EnemyKind } from '../data/enemies';

export type V3 = readonly [number, number, number];

/** 'world' bloqueia tudo; 'clip' bloqueia só movimento (grades, corrimãos); 'none' é decorativo. */
export type SolidCollider = 'world' | 'clip' | 'none';

export interface Solid {
  shape: 'box' | 'cyl';
  p: V3;
  /** Tamanho total. Em cilindros: [diâmetro, altura, diâmetro]. */
  s: V3;
  ry: number;
  /** Inclinação (rampas), aplicada antes de ry. */
  rx: number;
  /** Rolamento, para canos horizontais. */
  rz: number;
  mat: MaterialId;
  tint: number;
  collider: SolidCollider;
  visible: boolean;
  /** Fora do lightmap (vidro, detalhes minúsculos). */
  unlit: boolean;
  castShadow: boolean;
}

export interface PropInstance {
  id: PropId;
  p: V3;
  ry: number;
  scale: number;
}

export interface LevelLight {
  kind: 'point' | 'spot';
  p: V3;
  /** Direção (spot). */
  dir: V3;
  color: number;
  /** Candela. */
  intensity: number;
  range: number;
  /** Meio-ângulo do spot, em graus. */
  angle: number;
  /** Também existe em tempo real (com sombra dos personagens). As demais são só pré-calculadas. */
  realtime: boolean;
  flicker: boolean;
}

/** Feixe de luz volumétrico falso. */
export interface LightShaft {
  p: V3;
  dir: V3;
  length: number;
  w0: number;
  w1: number;
  color: number;
  opacity: number;
}

export interface EnemySpawn {
  kind: EnemyKind;
  p: V3;
  yaw: number;
  patrol: V3[];
  /** Grupo ativado junto (onda ou setor). 'start' existe desde o início. */
  group: string;
  /** Já nasce sabendo onde o jogador está (reforços). */
  alerted: boolean;
}

export type ObjectiveDef =
  | { type: 'eliminate'; label: string; groups: string[]; spawn?: string[]; reward: number }
  | { type: 'activate'; label: string; terminals: string[]; spawn?: string[]; reward: number }
  | { type: 'defend'; label: string; seconds: number; zone: { p: V3; r: number }; waves: { at: number; group: string }[]; spawn?: string[]; reward: number }
  | { type: 'reach'; label: string; zone: { p: V3; r: number }; spawn?: string[]; reward: number };

export interface TerminalDef {
  id: string;
  label: string;
  p: V3;
  yaw: number;
  holdSeconds: number;
}

export interface PickupDef {
  kind: 'ammo' | 'armor' | 'health';
  p: V3;
}

/** Barreira que some quando o objetivo de índice `opensOn` é concluído. */
export interface GateDef {
  p: V3;
  s: V3;
  mat: MaterialId;
  tint: number;
  opensOn: number;
}

export interface LevelEnv {
  hdri: string;
  sky: string | null;
  skyRotation: number;
  skyIntensity: number;
  /** Intensidade do HDRI no pré-cálculo de luz e nos reflexos. */
  envIntensity: number;
  sun: { dir: V3; color: number; intensity: number } | null;
  fog: { color: number; near: number; far: number };
  background: number;
  exposure: number;
  /** Luz mínima que nenhum canto perde (irradiância). */
  fill: number;
  particles: 'dust' | 'rain' | 'ash' | 'none';
  /** Segundos de reverberação e brilho do eco. */
  reverb: number;
  ambience: 'warehouse' | 'station' | 'city' | 'lab' | 'port';
}

export interface LevelDef {
  index: number;
  id: string;
  name: string;
  place: string;
  briefing: string;
  bounds: { min: V3; max: V3 };
  env: LevelEnv;
  solids: Solid[];
  props: PropInstance[];
  lights: LevelLight[];
  shafts: LightShaft[];
  spawns: EnemySpawn[];
  objectives: ObjectiveDef[];
  terminals: TerminalDef[];
  pickups: PickupDef[];
  gates: GateDef[];
  start: { p: V3; yaw: number };
  exit: { p: V3; r: number };
  reward: number;
  /** Multiplicadores de dificuldade. */
  difficulty: { reaction: number; accuracy: number; health: number };
}
