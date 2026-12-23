import type { PerspectiveCamera } from 'three';
import type { SimEvent } from '../core/events';
import type { Simulation } from '../core/Simulation';
import type { MatchState } from '../match/TeamMatch';
import { Allies } from './Allies';
import type { FreeShop } from '../match/FreeShop';
import { keyName, type Bindings } from '../core/keys';
import { ALLY_FINE, KILL_PRIZE } from '../match/bomb/rules';
import { cash } from './bombMarks';
import { BuyMenu } from './BuyMenu';
import { clock, fmt, h } from './dom';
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

  readonly shop: BuyMenu | null;
  private readonly purse = h('div', { class: 'bomb-cash' });
  private readonly key = h('kbd', {});
  private money = -1;

  constructor(private readonly match: MatchState, private readonly store: FreeShop | null, play: (id: 'uiBuy' | 'uiDeny' | 'uiHover') => void) {
    this.shop = store && new BuyMenu({
      allowed: true, title: 'Partida livre', note: `Cada abate rende ${KILL_PRIZE}, e abater aliado custa ${ALLY_FINE}. Armas e coletes ficam com você até o fim da partida.`,
      get money() { return store.money; }, get items() { return store.items; }, get offers() { return store.offers; }, purchase: (id) => store.purchase(id),
    }, play);
    const [ours, theirs] = match.board.sides;
    this.bar = h('div', { class: 'versus' }, h('div', { class: 'ours' }, h('span', {}, ours.name), this.score[0]), this.time, h('div', { class: 'theirs' }, this.score[1], h('span', {}, theirs.name)), this.risk);
    this.mates = new Allies(match.config.perTeam - 1);
    this.downBox = h('div', { class: 'fallen', hidden: true }, h('strong', {}, 'Você caiu'), this.by, h('p', { class: 'back-in' }, 'Volta em ', this.count));
    this.parts = [this.mates.el, this.bar, this.kills.el, this.downBox, this.purse, ...(this.shop ? [this.shop.el] : []), this.table];
  }

  keys(k: Bindings): void { this.shop?.keys(k); this.key.textContent = keyName(k, 'buy'); }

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
    if (this.store && this.shop) {
      const { money } = this.store, won = money - this.money;
      this.purse.hidden = this.shop.open;
      if (won) {
        this.purse.replaceChildren(cash(money), h('span', { class: 'shop-key' }, this.key, 'Loja'), ...(this.money >= 0 && won > 0 ? [h('b', { class: 'earned' }, `+${fmt(won)}`)] : []));
        this.money = money;
      }
      this.shop.update();
      this.shop.el.classList.toggle('away', scores);
      this.bar.parentElement!.classList.toggle('shopping', this.shop.open);
    }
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
