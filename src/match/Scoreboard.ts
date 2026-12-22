import type { Team } from '../enemies/Enemy';
import { BOT_NAMES } from './roster';

export interface Member {
  /** Posição na lista de participantes. */
  readonly id: number;
  readonly team: Team;
  /** Lugar dentro do time. */
  readonly seat: number;
  readonly name: string;
  readonly human: boolean;
  kills: number;
  deaths: number;
}

/** Placar e relógio do mata-mata em times. Lógica pura. */
export class Scoreboard {
  readonly members: Member[] = [];
  /** Mortes feitas por cada time. */
  readonly score: [number, number] = [0, 0];
  over = false;

  constructor(perTeam: number, public left: number, player = 'Você') {
    for (const team of [0, 1] as const) for (let seat = 0; seat < perTeam; seat++) {
      const human = team === 0 && seat === 0;
      this.members.push({ id: this.members.length, team, seat, name: human ? player : BOT_NAMES[team][seat % BOT_NAMES[team].length]!, human, kills: 0, deaths: 0 });
    }
  }

  /** Só conta morte de adversário; cair sozinho ou pela própria granada não dá ponto a ninguém. */
  kill(by: number | null, victim: number): void {
    const v = this.members[victim], k = by === null ? undefined : this.members[by];
    if (this.over || !v) return;
    v.deaths++;
    if (!k || k.team === v.team) return;
    k.kills++;
    this.score[k.team]++;
  }

  /** Verdadeiro no instante em que o tempo acaba. */
  tick(dt: number): boolean {
    if (this.over) return false;
    this.left = Math.max(0, this.left - dt);
    this.over = this.left === 0;
    return this.over;
  }

  /** Time na frente, ou nulo no empate. */
  get winner(): Team | null { return this.score[0] === this.score[1] ? null : this.score[0] > this.score[1] ? 0 : 1; }
  /** Time ordenado por abates e, no empate, por menos quedas. */
  ranking(team: Team): Member[] { return this.members.filter((m) => m.team === team).sort((a, b) => b.kills - a.kills || a.deaths - b.deaths || a.id - b.id); }
}
