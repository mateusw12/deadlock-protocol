import type { PerspectiveCamera } from 'three';
import type { SimEvent } from '../core/events';
import type { Simulation } from '../core/Simulation';
import type { MatchState } from '../match/TeamMatch';
import { Allies } from './Allies';
import { clock, h } from './dom';
import { armName, KillFeed } from './KillFeed';
import { scoreTable } from './scoreTable';

/** Partida livre na tela: placar, relógio, abates, aliados e a espera de quem caiu. */
export class MatchHud {
  readonly parts: HTMLElement[];
  private readonly score = [h('b', {}, '0'), h('b', {}, '0')] as const;
  private readonly time = h('time', {}, '');
  private readonly bar: HTMLElement;
  private readonly kills = new KillFeed();
  private readonly mates: Allies;
  private readonly by = h('p', {});
  private readonly count = h('b', {});
  private readonly downBox: HTMLElement;
  private readonly risk = h('p', { class: 'risk', hidden: true }, 'Fogo amigo ligado');
  private readonly table = h('div', { class: 'scores', hidden: true });
  private shown = '';

  constructor(private readonly match: MatchState) {
    const [ours, theirs] = match.board.sides;
    this.bar = h('div', { class: 'versus' }, h('div', { class: 'ours' }, h('span', {}, ours.name), this.score[0]), this.time, h('div', { class: 'theirs' }, this.score[1], h('span', {}, theirs.name)), this.risk);
    this.mates = new Allies(match.config.perTeam - 1);
    this.downBox = h('div', { class: 'fallen', hidden: true }, h('strong', {}, 'Você caiu'), this.by, h('p', { class: 'back-in' }, 'Volta em ', this.count));
    this.parts = [this.mates.el, this.bar, this.kills.el, this.downBox, this.table];
  }

  kill(e: Extract<SimEvent, { type: 'kill' }>): void {
    const m = this.match.board.members;
    this.kills.add(e, e.by === null ? null : m[e.by]!, m[e.victim]!);
  }

  update(sim: Simulation, cam: PerspectiveCamera, scores: boolean): void {
    const { board } = this.match, left = clock(Math.ceil(board.left));
    for (const t of [0, 1] as const) { const s = String(board.score[t]); if (this.score[t].textContent !== s) this.score[t].textContent = s; }
    if (this.time.textContent !== left) { this.time.textContent = left; this.bar.classList.toggle('late', board.left <= 30); }
    if (this.risk.hidden === this.match.config.friendlyFire) this.risk.hidden = !this.match.config.friendlyFire;
    this.mates.update(sim, cam, (id) => this.match.memberOf(id)?.name ?? '');
    const down = !sim.player.alive && !board.over;
    if (this.downBox.hidden === down) {
      this.downBox.hidden = !down;
      const k = this.match.killer;
      this.by.textContent = k ? `${k.name}${k.team === 0 ? ', do seu time,' : ''} acertou você com ${armName(k.weapon)}` : 'Foi a sua própria granada';
    }
    if (down) { const s = `${Math.max(1, Math.ceil(this.match.wait))} s`; if (this.count.textContent !== s) this.count.textContent = s; }
    // A tabela só é refeita quando algum número muda.
    const key = scores ? board.members.map((m) => `${m.kills}.${m.deaths}`).join() : '';
    if (key !== this.shown) { this.shown = key; this.table.hidden = !scores; if (scores) this.table.replaceChildren(scoreTable(board)); }
  }
}
