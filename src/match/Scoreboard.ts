import type { Team } from '../enemies/Enemy';
import { sidesOf, type Sides } from './squads';

/** Uma pessoa na partida. */
export interface Crew { name: string; team: Team }
export const SOLO: readonly Crew[] = [{ name: 'Você', team: 0 }];

export interface Member {
  /** Posição na lista de participantes. */
  readonly id: number;
  readonly team: Team;
  /** Lugar dentro do time. */
  readonly seat: number;
  readonly name: string;
  /** Pessoa; em rede, no aparelho de cada um, só ela mesma. */
  readonly human: boolean;
  /** Qual das pessoas, ou -1 para bot. */
  readonly crew: number;
  kills: number;
  deaths: number;
}

/** Placar e relógio do mata-mata em times. Lógica pura. */
export class Scoreboard {
  readonly members: Member[] = [];
  /** Abates de cada time, menos os de fogo amigo. */
  readonly score: [number, number] = [0, 0];
  over = false;

  constructor(perTeam: number, public left: number, readonly sides: Sides = sidesOf('police'), crew: readonly Crew[] = SOLO, mine?: Crew) {
    for (const team of [0, 1] as const) for (let seat = 0; seat < perTeam; seat++) {
      // As pessoas ocupam os primeiros lugares do time delas.
      const who = crew.filter((c) => c.team === team)[seat];
      this.members.push({ id: this.members.length, team, seat, name: who ? who.name : sides[team].names[seat % sides[team].names.length]!, human: who !== undefined && (!mine || who === mine), crew: who ? crew.indexOf(who) : -1, kills: 0, deaths: 0 });
    }
  }

  /** Adversário vale um ponto, aliado tira um; cair sozinho ou pela própria granada não muda o placar. */
  kill(by: number | null, victim: number): void {
    const v = this.members[victim], k = by === null ? undefined : this.members[by];
    if (this.over || !v) return;
    v.deaths++;
    if (!k || k === v) return;
    const n = k.team === v.team ? -1 : 1;
    k.kills += n;
    this.score[k.team] += n;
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
