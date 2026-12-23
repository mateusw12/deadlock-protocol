import type { Team } from '../../enemies/Enemy';
import { SQUADS } from '../squads';
import type { BombEvent, BombMatch, EndReason, Side } from './BombMatch';
import { ALLY_FINE, DEFUSE_PRIZE, KILL_PRIZE, PER_TEAM, PLANT_PRIZE } from './rules';

/** Uma rodada encerrada: quem venceu, de que lado e como. */
export interface RoundLog { readonly winner: Team; readonly side: Side; readonly reason: EndReason }
export interface Marks { kills: number; deaths: number; plants: number; defuses: number; heads: number; survived: number }

/** Conta o que o placar mostra. Não decide nada da partida. */
export class Tally {
  readonly rounds: RoundLog[] = [];
  readonly marks: Marks[] = Array.from({ length: PER_TEAM * 2 }, () => ({ kills: 0, deaths: 0, plants: 0, defuses: 0, heads: 0, survived: 0 }));
  /** Prêmios de cada um nesta rodada, fora o do resultado: texto e valor. */
  private earned: { id: number; what: 'kill' | 'ally' | 'plant' | 'defuse'; prize: number }[] = [];
  /** Quem desarmou ou plantou nesta rodada. */
  hero: number | null = null;

  /** Chamar antes de avisar a regra: vale a fase em que a queda aconteceu. */
  kill(by: number | null, victim: number, head: boolean, rules: BombMatch): void {
    const v = this.marks[victim];
    if (v) v.deaths++;
    const k = by === null ? undefined : this.marks[by];
    if (!k || by === null || by === victim) return;
    const ally = rules.members[by]!.team === rules.members[victim]!.team, paid = rules.phase === 'live' || rules.phase === 'planted';
    k.kills += ally ? -1 : 1;
    if (head && !ally) k.heads++;
    if (paid) this.earned.push(ally ? { id: by, what: 'ally', prize: -ALLY_FINE } : { id: by, what: 'kill', prize: KILL_PRIZE });
  }

  on(e: BombEvent, rules: BombMatch): void {
    if (e.type === 'round') { this.earned = []; this.hero = null; } else if (e.type === 'planted') {
      this.marks[e.by]!.plants++;
      this.hero = e.by;
      this.earned.push({ id: e.by, what: 'plant', prize: PLANT_PRIZE });
    } else if (e.type === 'defused') {
      this.marks[e.by]!.defuses++;
      this.hero = e.by;
      this.earned.push({ id: e.by, what: 'defuse', prize: DEFUSE_PRIZE });
    } else if (e.type === 'roundEnd') {
      this.rounds.push({ winner: e.winner, side: e.side, reason: e.reason });
      for (const m of rules.members) if (m.alive) this.marks[m.id]!.survived++;
    }
  }

  /** Quantas vezes e quanto rendeu cada feito de alguém na rodada. */
  gains(id: number): { what: 'kill' | 'ally' | 'plant' | 'defuse'; times: number; total: number }[] {
    return (['defuse', 'plant', 'kill', 'ally'] as const).flatMap((what) => {
      const own = this.earned.filter((e) => e.id === id && e.what === what);
      return own.length ? [{ what, times: own.length, total: own.reduce((n, e) => n + e.prize, 0) }] : [];
    });
  }

  /** Mais abates primeiro; no empate, menos quedas. */
  ranking(team: Team): number[] {
    return this.marks.map((_, id) => id).filter((id) => (id < PER_TEAM ? 0 : 1) === team)
      .sort((a, b) => this.marks[b]!.kills - this.marks[a]!.kills || this.marks[a]!.deaths - this.marks[b]!.deaths);
  }
}

/** Nome de um participante: muda com o lado, junto com a roupa. */
export const nameOf = (id: number, rules: BombMatch, human: number | null): string => (id === human ? 'Você' : SQUADS[rules.squads[id < PER_TEAM ? 0 : 1]].names[id % PER_TEAM]!);
