import type { PlayerStats } from '../data/stats';
import type { WeaponDef } from '../data/weapons';

export interface StatRow { label: string; text: string; /** 0–1 para a barra. */ ratio: number; /** Positivo é melhor. */ score: number }

const n1 = (v: number): string => v.toFixed(1).replace('.', ',');

/** Atributos como o jogador os sente, já com as melhorias. */
export function weaponStats(d: WeaponDef, s: PlayerStats): StatRow[] {
  const dmg = d.damage * d.pellets, rel = d.reloadTime * s.reloadMul, res = Math.round(d.reserve * s.reserveMul), spread = d.spread * d.aimSpread;
  const row = (label: string, text: string, ratio: number, score: number): StatRow => ({ label, text, ratio: Math.max(0.03, Math.min(1, ratio)), score });
  return [
    row('Dano por tiro', d.pellets > 1 ? `${d.damage} × ${d.pellets}` : String(d.damage), dmg / 140, dmg),
    row('Tiros por minuto', String(d.fireRate), d.fireRate / 950, d.fireRate),
    row('Alcance', `${d.range} m`, Math.sqrt(d.range / 90), d.range),
    row('Precisão mirando', `${n1(Math.max(0, 100 - spread * 30))}%`, 1 - spread / 2.6, -spread),
    row('Carregador', String(d.capacity), Math.sqrt(d.capacity / 90), d.capacity),
    row('Reserva', String(res), res / 400, res),
    row('Recarga', `${n1(rel)} s`, 1 - rel / 5.2, -rel),
    row('Mobilidade', `${Math.round(d.mobility * 100)}%`, (d.mobility - 0.75) / 0.32, d.mobility),
  ];
}
