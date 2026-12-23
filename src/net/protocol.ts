import type { ThrowKind } from '../combat/grenades';
import type { P3, PlayerInput, SimEvent } from '../core/events';
import type { EnemyDef } from '../data/enemies';
import type { GrenadeId } from '../data/grenades';
import type { AIState, Team } from '../enemies/Enemy';
import { parseMatch, type MatchConfig } from '../match/config';

/** Muda quando uma mensagem muda de forma: dois jogos de versões diferentes não entram na mesma sala. */
export const NET_VERSION = 4;
export const NET_PATH = '/sala';
export const MAX_HUMANS = 2;
export const NAME_MAX = 14;
/** Passos de entrada aceitos numa mensagem só; mais que isso é cliente travado ou malicioso. */
const BATCH = 12;

/** De que lado o convidado joga em relação a quem criou. */
export type Side = 'same' | 'rival';
export interface Guest { id: number; name: string; side: Side; host: boolean }

/** Um passo de 1/60 s dos comandos, numerado para o servidor dizer até onde já aplicou. */
export type Tick = readonly [n: number, keys: number, yaw: number, pitch: number, slot: number, buy: number];

export type ClientMsg =
  /** `save` é o progresso cru do jogador; o servidor lê com a mesma validação do jogo. */
  | { t: 'enter'; v: number; name: string; save: string }
  | { t: 'config'; match: MatchConfig }
  | { t: 'side'; side: Side }
  | { t: 'begin' }
  /** Terminou de carregar o cenário. */
  | { t: 'ready' }
  | { t: 'input'; ticks: Tick[] };

/** Alguém entrou em campo, bot ou pessoa. `member` é o lugar dele no placar do servidor. */
export interface Born { type: 'born'; id: number; member: number; team: Team; def: EnemyDef; p: P3; yaw: number }
/** Granada solta: cada aparelho simula o voo a partir daqui. */
export interface Lob { type: 'lob'; id: GrenadeId; how: ThrowKind; mine: boolean; p: P3; v: P3; fuse: number }
/** O jogador voltou ao campo. */
export interface Back { type: 'back'; p: P3; yaw: number }
export type NetEvent = SimEvent | Born | Lob | Back;

export const STATES: readonly AIState[] = ['patrol', 'alert', 'chase', 'attack', 'search', 'return', 'dead'];
/** Corpo em campo: identidade, posição, giro, mira, velocidade, estado (com agachado em 8 e "vê você" em 16), desequilíbrio, quanto percebeu, arma na mão (posição em `WEAPON_LIST`), granada e escudo (bits de `packGear`) e quanto o escudo está levantado. */
export type Body = readonly [id: number, x: number, y: number, z: number, yaw: number, pitch: number, vx: number, vz: number, bits: number, reel: number, aware: number, held: number, gear: number, guard: number];
/** O próprio jogador, como o servidor o vê depois do passo `n`. */
export interface Self { n: number; p: [number, number, number]; v: [number, number, number]; hp: number; ar: number; wait: number; /** Munição, granadas e disparos, na ordem de `tally`. */ c: number[]; /** Dinheiro para a loja. */ cash: number }
export interface Snap {
  t: 'snap'; me: Self; bodies: Body[];
  /** Portas: aberta, lado e quanto. */
  doors: [number, 1 | -1, number][];
  left: number; score: [number, number];
  /** Abates e quedas de cada participante. */
  tally: number[];
  events: NetEvent[];
}

export type Refusal = 'version' | 'full' | 'playing';
export type ServerMsg =
  | { t: 'refused'; why: Refusal }
  /** `urls`: endereços para o convidado abrir. */
  | { t: 'room'; you: number; guests: Guest[]; match: MatchConfig; urls: string[] }
  /** Todos carregam o cenário com esta escolha. */
  | { t: 'load'; you: number; guests: Guest[]; match: MatchConfig; seed: number }
  | Snap
  | { t: 'closed' };

const FLAGS = ['jump', 'sprint', 'crouch', 'fire', 'aim', 'interact', 'fireTap', 'aimTap', 'reload', 'inspect', 'quick'] as const satisfies readonly (keyof PlayerInput)[];
const SLOTS: readonly PlayerInput['slot'][] = [0, 1, 2, 3, 4, 'next', 'prev', 'last'];
/** Os quatro primeiros bits são as direções. */
const MOVE = 4;

export function packInput(n: number, i: PlayerInput): Tick {
  let k = (i.right > 0 ? 1 : 0) | (i.right < 0 ? 2 : 0) | (i.forward > 0 ? 4 : 0) | (i.forward < 0 ? 8 : 0);
  FLAGS.forEach((f, b) => { if (i[f]) k |= 1 << (b + MOVE); });
  return [n, k, i.yaw, i.pitch, SLOTS.indexOf(i.slot), i.buy];
}

export function unpackInput(t: Tick, out: PlayerInput): void {
  const [, k, yaw, pitch, slot, buy] = t;
  out.right = (k & 1) - ((k >> 1) & 1);
  out.forward = ((k >> 2) & 1) - ((k >> 3) & 1);
  FLAGS.forEach((f, b) => { out[f] = (k & (1 << (b + MOVE))) !== 0; });
  out.yaw = yaw; out.pitch = pitch;
  out.slot = SLOTS[slot] ?? 0;
  out.buy = buy;
}

/** Milímetro e miligrau bastam; o texto cai a menos da metade. */
export const pack = (m: ServerMsg | ClientMsg): string => JSON.stringify(m, (_, v: unknown) => (typeof v === 'number' && !Number.isInteger(v) ? Math.round(v * 1e4) / 1e4 : v));

const isObj = (v: unknown): v is Record<string, unknown> => typeof v === 'object' && v !== null && !Array.isArray(v);
const isTick = (v: unknown): v is Tick => Array.isArray(v) && v.length === 6 && v.every((n) => typeof n === 'number' && Number.isFinite(n)) && Number.isInteger(v[0]) && Number.isInteger(v[1]) && Number.isInteger(v[5]) && (v[5] as number) >= 0 && Math.abs(v[3] as number) <= Math.PI / 2;

/** Sem caracteres de controle e curto o bastante para caber no placar. */
export const cleanName = (v: unknown): string => (typeof v === 'string' ? v.replace(/[\p{C}\s]+/gu, ' ').trim().slice(0, NAME_MAX).trim() : '') || 'Jogador';

/** Lê o que veio da rede; qualquer coisa fora do combinado vira nulo. */
export function parseClient(raw: string, levels: number): ClientMsg | null {
  let d: unknown;
  try { d = JSON.parse(raw); } catch { return null; }
  if (!isObj(d)) return null;
  switch (d.t) {
    case 'enter': return typeof d.v === 'number' && typeof d.save === 'string' ? { t: 'enter', v: d.v, name: cleanName(d.name), save: d.save } : null;
    case 'config': return { t: 'config', match: parseMatch(JSON.stringify(d.match ?? null), levels) };
    case 'side': return d.side === 'same' || d.side === 'rival' ? { t: 'side', side: d.side } : null;
    case 'begin': return { t: 'begin' };
    case 'ready': return { t: 'ready' };
    case 'input': return Array.isArray(d.ticks) && d.ticks.length <= BATCH && d.ticks.every(isTick) ? { t: 'input', ticks: d.ticks } : null;
    default: return null;
  }
}
