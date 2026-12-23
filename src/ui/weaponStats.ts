import { ARMOR_ABSORB } from '../combat/damage';
import { blastDamage, stunSeconds } from '../combat/grenades';
import { GUARD_BLAST, GUARD_SPEED, GUARD_TIME, HEAD_BONUS } from '../combat/shield';
import type { GearDef } from '../data/gear';
import type { GrenadeDef } from '../data/grenades';
import type { PlayerStats } from '../data/stats';
import type { WeaponDef } from '../data/weapons';

export interface StatRow { label: string; text: string; /** 0–1 para a barra. */ ratio: number; /** Positivo é melhor. */ score: number }

const n1 = (v: number): string => v.toFixed(1).replace('.', ',');

/** Atributos como o jogador os sente, já com as melhorias. */
export function weaponStats(d: WeaponDef, s: PlayerStats): StatRow[] {
  const row = (label: string, text: string, ratio: number, score: number): StatRow => ({ label, text, ratio: Math.max(0.03, Math.min(1, ratio)), score });
  const mobility = row('Mobilidade', `${Math.round(d.mobility * 100)}%`, (d.mobility - 0.6) / 0.55, d.mobility);
  if (d.melee) {
    const { slash, stab } = d.melee, n2 = (v: number): string => v.toFixed(2).replace('.', ',');
    return [
      row('Corte', `${slash.damage}`, slash.damage / 70, slash.damage),
      row('Corte em sequência', `${slash.chained}`, slash.chained / 70, slash.chained),
      row('Cortes por minuto', String(d.fireRate), d.fireRate / 220, d.fireRate),
      row('Alcance do corte', `${n2(slash.reach)} m`, slash.reach / 2, slash.reach),
      row('Corte pelas costas', `${Math.round(slash.damage * slash.back)}`, (slash.damage * slash.back) / 230, slash.damage * slash.back),
      row('Estocada', `${stab.damage}`, stab.damage / 70, stab.damage),
      row('Alcance da estocada', `${n2(stab.reach)} m`, stab.reach / 2, stab.reach),
      row('Estocada pelas costas', `${Math.round(stab.damage * stab.back)}`, (stab.damage * stab.back) / 230, stab.damage * stab.back),
      mobility,
    ];
  }
  const dmg = d.damage * d.pellets, rel = d.reloadTime * s.reloadMul * (d.perShell ? d.capacity : 1), res = Math.round(d.reserve * s.reserveMul), spread = d.spread * d.aimSpread;
  return [
    row('Dano por tiro', d.pellets > 1 ? `${d.damage} × ${d.pellets}` : String(d.damage), dmg / 140, dmg),
    row('Tiros por minuto', String(d.fireRate), d.fireRate / 1200, d.fireRate),
    row('Alcance', `${d.range} m`, Math.sqrt(d.range / 90), d.range),
    row('Precisão mirando', `${n1(Math.max(0, 100 - spread * 30))}%`, 1 - spread / 2.6, -spread),
    row('Carregador', String(d.capacity), Math.sqrt(d.capacity / 150), d.capacity),
    row('Reserva', String(res), res / 400, res),
    row('Recarga', `${n1(rel)} s`, 1 - rel / 6.5, -rel),
    mobility,
  ];
}

/** Granadas usam os mesmos medidores; os números vêm das regras. */
export function grenadeStats(g: GrenadeDef): StatRow[] {
  const row = (label: string, text: string, ratio: number): StatRow => ({ label, text, ratio: Math.max(0.03, Math.min(1, ratio)), score: 0 });
  const own = row('Preço da unidade', String(g.cost), g.cost / 200), max = row('Cabem no cinto', String(g.max), g.max / 2);
  if (g.id === 'smoke') return [row('Raio da nuvem', `${g.radius} m`, g.radius / 8), row('Duração', `${g.duration} s`, g.duration / 20), row('Abre', 'ao parar', 1), max, own];
  const fuse = row('Estoura em', `${n1(g.fuse)} s`, g.fuse / 3), reach = row('Alcance', `${g.radius} m`, g.radius / 24);
  if (g.id === 'flash') return [row('Cegueira', `até ${n1(g.duration)} s`, g.duration / 5), row('Atordoa por', `até ${n1(stunSeconds(1))} s`, stunSeconds(1) / 5), reach, fuse, max, own];
  return [row('Dano perto', String(Math.round(blastDamage(0))), 1), row('Dano a 4 m', String(Math.round(blastDamage(4))), blastDamage(4) / blastDamage(0)), reach, fuse, max, own];
}

/** Coletes e escudo nos mesmos medidores. */
export function gearStats(g: GearDef, s: PlayerStats): StatRow[] {
  const pct = (v: number): string => `${Math.round(v * 100)}%`;
  const row = (label: string, text: string, ratio: number, score: number): StatRow => ({ label, text, ratio: Math.max(0.03, Math.min(1, ratio)), score });
  const mobility = row('Mobilidade', pct(g.mobility), (g.mobility - 0.6) / 0.55, g.mobility);
  if (g.id === 'shield') {
    const up = g.mobility * GUARD_SPEED;
    return [row('Tiros de frente', 'repele todos', 1, 1), row('Explosão de frente', `segura ${pct(1 - GUARD_BLAST)}`, 1 - GUARD_BLAST, 1), row('Levanta em', `${GUARD_TIME.toFixed(2).replace('.', ',')} s`, 1 - GUARD_TIME, 1), mobility, row('Mobilidade levantado', pct(up), (up - 0.3) / 0.8, up)];
  }
  const total = s.startArmor + g.armor;
  return [
    row('Proteção ao entrar', String(total), total / 200, total),
    row('Dano que ela segura', pct(g.absorb), g.absorb, g.absorb),
    row('Tiro na cabeça', g.helmet ? 'dano normal' : `+${pct(HEAD_BONUS - 1)} de dano`, g.helmet ? 1 : 0.3, g.helmet ? 1 : 0),
    mobility,
  ];
}
/** Sem colete, para a comparação da loja. */
export const NO_VEST: Pick<GearDef, 'armor' | 'absorb' | 'helmet' | 'mobility'> = { armor: 0, absorb: ARMOR_ABSORB, helmet: false, mobility: 1 };
