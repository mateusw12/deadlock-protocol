import type { P3 } from '../core/events';

/** Velocidade com o escudo levantado, sobre a de abaixado. */
export const GUARD_SPEED = 0.66;
/** Segundos para levantar ou abaixar. */
export const GUARD_TIME = 0.22;
/** A partir daqui o escudo cobre a frente e a arma não atira. */
export const GUARD_UP = 0.6;
/** Parte do dano de explosão que ainda passa pelo escudo. */
export const GUARD_BLAST = 0.3;
/** Dano extra do tiro na cabeça sem capacete. */
export const HEAD_BONUS = 1.5;
const HALF_W = 0.34;
const HALF_H = 0.625;

/** Posição da placa em relação ao corpo: direita, altura do centro acima dos pés, frente e giro para a esquerda. */
type Place = readonly [number, number, number, number];
const UP: Place = [0, 1.18, 0.46, 0];
const UP_CROUCHED: Place = [0, 0.66, 0.46, 0];
/** Abaixado, fica pendurado ao lado do braço esquerdo e só cobre esse flanco. */
const DOWN: Place = [-0.42, 0.78, 0.1, 1.25];

/** Onde fica a placa com o escudo `guard` levantado. */
export function shieldPlace(guard: number, crouched: boolean): Place {
  const up = crouched ? UP_CROUCHED : UP, mix = (i: 0 | 1 | 2 | 3): number => DOWN[i] + (up[i] - DOWN[i]) * guard;
  return [mix(0), mix(1), mix(2), mix(3)];
}
/** Parte da inclinação da mira que a placa acompanha; o resto é do pulso. */
export const SHIELD_TILT = 0.35;

export interface Bearer {
  readonly pos: P3;
  readonly yaw: number;
  readonly pitch: number;
  readonly crouched: boolean;
  /** 0 abaixado, 1 levantado. */
  readonly guard: number;
}
export interface ShieldHit { p: P3; /** Face de fora. */ n: P3; dist: number; /** Ponto na placa, de -1 a 1: direita de quem carrega e cima. */ u: number; v: number }

/** Onde o segmento encontra a face de fora da placa; nulo quando passa por fora ou vem de trás. */
export function shieldHit(b: Bearer, from: P3, dir: P3, max: number): ShieldHit | null {
  const [side, high, ahead, turn] = shieldPlace(b.guard, b.crouched);
  const cy = Math.cos(b.yaw), sy = Math.sin(b.yaw);
  const c = { x: b.pos.x + cy * side - sy * ahead, y: b.pos.y + high, z: b.pos.z - sy * side - cy * ahead };
  const yaw = b.yaw + turn, pitch = b.pitch * SHIELD_TILT * b.guard, cp = Math.cos(pitch), sp = Math.sin(pitch), c2 = Math.cos(yaw), s2 = Math.sin(yaw);
  const n = { x: -s2 * cp, y: sp, z: -c2 * cp };
  const facing = dir.x * n.x + dir.y * n.y + dir.z * n.z;
  if (facing > -0.05) return null;
  const dist = ((c.x - from.x) * n.x + (c.y - from.y) * n.y + (c.z - from.z) * n.z) / facing;
  if (dist < 0 || dist > max) return null;
  const p = { x: from.x + dir.x * dist, y: from.y + dir.y * dist, z: from.z + dir.z * dist };
  const dx = p.x - c.x, dy = p.y - c.y, dz = p.z - c.z;
  const u = (dx * c2 - dz * s2) / HALF_W, v = (dx * s2 * sp + dy * cp + dz * c2 * sp) / HALF_H;
  return Math.abs(u) > 1 || Math.abs(v) > 1 ? null : { p, n, dist, u, v };
}

/** Direção do ricochete, com um desvio por eixo entre -1 e 1. */
export function ricochet(dir: P3, n: P3, jx: number, jy: number, jz: number): P3 {
  const d = 2 * (dir.x * n.x + dir.y * n.y + dir.z * n.z), s = 0.25;
  const x = dir.x - n.x * d + jx * s, y = dir.y - n.y * d + jy * s, z = dir.z - n.z * d + jz * s, l = Math.hypot(x, y, z) || 1;
  return { x: x / l, y: y / l, z: z / l };
}
