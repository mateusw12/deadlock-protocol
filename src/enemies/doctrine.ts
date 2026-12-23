import { REST_MASK, THROW_GRAVITY } from '../combat/grenades';
import type { P3 } from '../core/events';
import { SIGHT_MASK, type PhysicsWorld } from '../core/physics';
import type { Rng } from '../core/rng';
import type { GrenadeCounts, GrenadeId } from '../data/grenades';
import type { NavGrid } from './nav';

/** Estratégia de combate em equipe. Sem ela, cada um luta por conta própria. */
export interface Doctrine {
  /** Até onde um aviso de contato chega aos aliados, em metros. */
  radio: number;
  /** Segundos atirando onde o adversário sumiu, para prendê-lo ali. */
  suppress: number;
  /** Parte do grupo que dá a volta enquanto o resto segura o adversário de frente. */
  flank: number;
  /** Vida, de 0 a 1, abaixo da qual recua quando está em desvantagem. */
  caution: number;
  /** Granadas de cada vida na Partida Livre. */
  nades: GrenadeCounts;
  /** No modo com bomba, o ataque se reúne fora da vista antes de entrar. Medido em séries de bots: ajuda no difícil e atrapalha no muito difícil. */
  regroup: boolean;
  /** No modo com bomba, os dois lados lutam de esconderijos e o ataque entra por dois lados com a arma apontada. */
  siege: boolean;
  /** Segundos entre dois ataques combinados na Partida Livre. */
  push: [number, number];
}

/** Lugar que se pretende atingir e com quê. */
export interface Lob { id: GrenadeId; at: P3 }

const flat = (a: P3, b: P3): number => Math.hypot(a.x - b.x, a.z - b.z);
const at = (nav: NavGrid, n: number): P3 => ({ x: nav.px[n]!, y: nav.py[n]!, z: nav.pz[n]! });
/** Altura do peito e dos olhos de quem está de pé. */
const CHEST = 1;
const EYES = 1.55;
const MAX_THROW = 17;

/** Velocidade para a granada sair de `from` e cair em `to` em até `limit` segundos, ou nulo se algo barra o arco. */
export function arc(phys: PhysicsWorld, from: P3, to: P3, limit: number): P3 | null {
  const d = flat(from, to), dy = to.y - from.y;
  for (const t of [0.35 + d * 0.045, 0.6 + d * 0.06]) {
    const v = { x: (to.x - from.x) / t, y: dy / t + (THROW_GRAVITY * t) / 2, z: (to.z - from.z) / t };
    if (t > limit || Math.hypot(v.x, v.y, v.z) > MAX_THROW) continue;
    let a = from, open = true;
    for (let i = 1; i <= 10 && open; i++) {
      // Para um pouco antes do fim: o próprio piso não conta.
      const s = (t * i) / 10.5, b = { x: from.x + v.x * s, y: from.y + v.y * s - (THROW_GRAVITY * s * s) / 2, z: from.z + v.z * s };
      open = phys.clear(a.x, a.y, a.z, b.x, b.y, b.z, REST_MASK);
      a = b;
    }
    if (open) return v;
  }
  return null;
}

export interface Foe { pos: P3; eyeY: number }
interface Stand {
  me: P3;
  target: Foe;
  /** Outros adversários de quem é bom se esconder. */
  others: readonly Foe[];
  /** Aliados na mesma briga: ficam espalhados e em ângulos diferentes. */
  mates: readonly P3[];
  preferred: readonly [number, number];
  /** Quanto pode andar. */
  reach: number;
}

/** Posição de tiro: vê o alvo, com o peito protegido, longe dos outros adversários e abrindo ângulo com os aliados. */
export function fightingSpot(nav: NavGrid, phys: PhysicsWorld, rng: Rng, s: Stand): P3 | null {
  const { me, target: t, preferred: [near, far] } = s;
  let best: P3 | null = null, top = -Infinity;
  for (let i = 0; i < 12; i++) {
    const a = rng.range(0, Math.PI * 2), k = i ? s.reach * Math.sqrt(rng.next()) : 0, n = nav.nearest(me.x + Math.cos(a) * k, me.y, me.z + Math.sin(a) * k, 1);
    if (n < 0) continue;
    const p = at(nav, n), d = flat(p, t.pos);
    if (!phys.clear(p.x, p.y + EYES, p.z, t.pos.x, t.eyeY, t.pos.z, SIGHT_MASK)) continue;
    let score = rng.range(0, 1.5) - flat(p, me) * 0.2 - Math.max(0, near - d) * 0.6 - Math.max(0, d - far) * 0.6;
    if (!phys.clear(p.x, p.y + CHEST, p.z, t.pos.x, t.eyeY, t.pos.z, SIGHT_MASK)) score += 4;
    for (const o of s.others) if (phys.clear(p.x, p.y + EYES, p.z, o.pos.x, o.eyeY, o.pos.z, SIGHT_MASK)) score -= 2.5;
    for (const m of s.mates) {
      if (flat(p, m) < 2.5) score -= 3;
      // Fogo cruzado: o alvo não consegue se proteger dos dois ao mesmo tempo.
      score += Math.min(2, angle(p, m, t.pos) * 1.6) / s.mates.length;
    }
    if (score > top) { top = score; best = p; }
  }
  return best;
}

/** Ângulo entre dois pontos vistos de `c`, de 0 a π. */
export function angle(a: P3, b: P3, c: P3): number {
  const d = Math.atan2(a.z - c.z, a.x - c.x) - Math.atan2(b.z - c.z, b.x - c.x);
  return Math.abs(Math.atan2(Math.sin(d), Math.cos(d)));
}

/** Lados por onde dar a volta em `target`, em relação a quem o segura de frente. */
const TURNS = [1.2, -1.2, 1.75, -1.75, 2.3, -2.3];

/** Ponto ao lado ou atrás do alvo, de preferência fora da vista dele. */
export function flankSpot(nav: NavGrid, phys: PhysicsWorld, rng: Rng, me: P3, target: Foe, front: P3, r: number): P3 | null {
  const { pos: t } = target, face = Math.atan2(front.z - t.z, front.x - t.x);
  let best: P3 | null = null, top = -Infinity;
  for (const turn of TURNS) {
    const n = nav.nearest(t.x + Math.cos(face + turn) * r, t.y, t.z + Math.sin(face + turn) * r, 2.5);
    if (n < 0) continue;
    const p = at(nav, n), hidden = !phys.clear(p.x, p.y + EYES, p.z, t.x, target.eyeY, t.z, SIGHT_MASK);
    const score = (hidden ? 4 : 0) - flat(p, me) * 0.15 + rng.range(0, 2);
    if (score > top) { top = score; best = p; }
  }
  return best;
}

/** Piso a evitar ao dar a volta: a faixa entre o alvo e quem o segura. */
export const frontLine = (nav: NavGrid, target: P3, front: P3): Pick<ReadonlySet<number>, 'has'> => ({ has: (n) => angle(at(nav, n), front, target) < 0.7 });
