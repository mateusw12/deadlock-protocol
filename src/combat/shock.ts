import type { P3 } from '../core/events';
import { GRENADES } from '../data/grenades';

/** Explosão como onda de choque. `radius` é o do dano; `power` 1 é a granada. */
export interface Blast { radius: number; power: number }
/** A bomba do ponto: mata em campo aberto até uns 11 m, e parede protege. */
export const BOMB_BLAST: Blast = { radius: 20, power: 2.2 };
export const FRAG_BLAST: Blast = { radius: GRENADES.frag.radius, power: 1 };

/** O sopro vai mais longe que o estilhaço. */
const REACH = 2;
/** Fração do raio em que a força ainda é toda. */
const CORE = 0.2;
/** O que passa por trás de uma parede. */
const WALL = 0.2;
const DAZE_MIN = 0.06;
/** Menos que isto não tira o equilíbrio de um inimigo. */
export const STAGGER_MIN = 0.25;

/** Força do choque, 0–1. `shown` é a parte do corpo exposta: 0 atrás de parede, 1 em campo aberto. */
export function shockStrength(dist: number, shown = 1, b: Blast = FRAG_BLAST): number {
  const far = b.radius * REACH, core = b.radius * CORE;
  if (dist >= far) return 0;
  const k = Math.min(1, (far - dist) / (far - core));
  return Math.min(1, b.power * k * k * (WALL + (1 - WALL) * shown));
}

/** Rumo do sopro: para fora do centro e sempre um pouco para cima. */
export function blastDir(at: P3, p: P3): P3 {
  const dx = p.x - at.x, dy = p.y - at.y, dz = p.z - at.z, l = Math.hypot(dx, dy, dz) || 1;
  const y = Math.max(0, dy / l) * 0.35 + 0.4, n = Math.hypot(dx / l, y, dz / l);
  return { x: dx / l / n, y: y / n, z: dz / l / n };
}
/** Velocidade com que um corpo é arremessado, em m/s. */
export const throwSpeed = (dist: number, b: Blast = FRAG_BLAST): number => 8 * Math.sqrt(b.power * shockStrength(dist, 1, { ...b, power: 1 }));
/** Empurrão em quem continua de pé, em m/s. */
export const shoveSpeed = (strength: number): number => 6.5 * strength;
/** Segundos que um inimigo cambaleia sem atirar. */
export const staggerSeconds = (strength: number): number => (strength < STAGGER_MIN ? 0 : 0.5 + 1.2 * strength);

/** Segundos até o jogador se recompor. */
export const dazeSeconds = (strength: number): number => (strength < DAZE_MIN ? 0 : 0.5 + 3.5 * strength);
/** Atordoamento, 0–1, `t` segundos após o choque. Só desce. */
export function dazeLevel(t: number, strength: number): number {
  const total = dazeSeconds(strength);
  if (t < 0 || t >= total) return 0;
  const hold = total * 0.12, k = Math.max(0, (t - hold) / (total - hold));
  return strength * (1 - k) ** 1.4;
}
