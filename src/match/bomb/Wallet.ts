import type { Team } from '../../enemies/Enemy';
import { ALLY_FINE, KILL_PRIZE, LOSS_MAX, LOSS_PRIZE, LOSS_STEP, MAX_MONEY, START_MONEY, WIN_PRIZE } from './rules';

/** Dinheiro da partida, separado dos créditos da campanha. Lógica pura: quando se pode gastar é decisão da partida. */
export class Wallet {
  private readonly cash: number[];
  /** Derrotas seguidas de cada time. */
  private readonly losses: [number, number] = [0, 0];

  /** Time de cada participante, na ordem dos ids. */
  constructor(private readonly teams: readonly Team[]) { this.cash = teams.map(() => START_MONEY); }

  of(id: number): number { return this.cash[id] ?? 0; }

  /** Todos voltam ao valor inicial e as sequências de derrota zeram. */
  reset(): void { this.cash.fill(START_MONEY); this.losses.fill(0); }

  /** Soma ou desconta, sempre entre zero e o teto. */
  earn(id: number, amount: number): void {
    const now = this.cash[id];
    if (now !== undefined) this.cash[id] = Math.min(MAX_MONEY, Math.max(0, now + amount));
  }

  /** Adversário rende, aliado custa; cair sozinho não muda nada. */
  kill(by: number, victim: number): void {
    if (by !== victim) this.earn(by, this.teams[by] === this.teams[victim] ? -ALLY_FINE : KILL_PRIZE);
  }

  /** Paga os dois times pelo fim da rodada e devolve quanto coube a cada um. */
  round(winner: Team): [number, number] {
    const loser: Team = winner === 0 ? 1 : 0;
    const loss = Math.min(LOSS_MAX, LOSS_PRIZE + LOSS_STEP * this.losses[loser]);
    this.losses[winner] = 0;
    this.losses[loser]++;
    this.teams.forEach((team, id) => this.earn(id, team === winner ? WIN_PRIZE : loss));
    return winner === 0 ? [WIN_PRIZE, loss] : [loss, WIN_PRIZE];
  }

  spend(id: number, price: number): boolean {
    const now = this.cash[id];
    if (now === undefined || !(price >= 0) || price > now) return false;
    this.cash[id] = now - price;
    return true;
  }
}
