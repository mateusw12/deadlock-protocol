import type { WeaponDef } from '../data/weapons';

/** Alvo do sistema de dano comum a jogador e inimigos. */
export interface Vitals { health: number; armor: number }

/** Parte do dano que a proteção absorve enquanto existir. */
export const ARMOR_ABSORB = 0.6;

export function damageAtDistance(w: Pick<WeaponDef, 'damage' | 'minDamage' | 'range' | 'rangeMax'>, dist: number): number {
  if (dist <= w.range) return w.damage;
  if (dist >= w.rangeMax) return w.minDamage;
  const t = (dist - w.range) / (w.rangeMax - w.range);
  return w.damage + (w.minDamage - w.damage) * t;
}

export interface DamageResult { dealt: number; absorbed: number; killed: boolean }

export function applyDamage(v: Vitals, amount: number, absorb = ARMOR_ABSORB): DamageResult {
  if (v.health <= 0 || !(amount > 0)) return { dealt: 0, absorbed: 0, killed: false };
  const absorbed = Math.min(v.armor, amount * absorb);
  const dealt = Math.min(v.health, amount - absorbed);
  v.armor = Math.max(0, v.armor - absorbed);
  v.health = Math.max(0, v.health - dealt);
  if (v.health < 0.01) v.health = 0;
  return { dealt, absorbed, killed: v.health === 0 };
}
