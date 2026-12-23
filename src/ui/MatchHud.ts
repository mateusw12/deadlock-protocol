import { Vector3, type PerspectiveCamera } from 'three';
import type { SimEvent } from '../core/events';
import type { Simulation } from '../core/Simulation';
import { GRENADES } from '../data/grenades';
import { WEAPONS } from '../data/weapons';
import type { MatchState } from '../match/TeamMatch';
import { clock, h } from './dom';
import { scoreTable } from './scoreTable';

type Weapon = Extract<SimEvent, { type: 'kill' }>['weapon'];
const v = new Vector3();
const armName = (w: Weapon): string => (w in GRENADES ? GRENADES[w as keyof typeof GRENADES] : WEAPONS[w as keyof typeof WEAPONS]).name;
const KEEP = 5;

/** Partida livre na tela: placar, relógio, abates, aliados e a espera de quem caiu. */
export class MatchHud {
  readonly parts: HTMLElement[];
  private readonly score = [h('b', {}, '0'), h('b', {}, '0')] as const;
  private readonly time = h('time', {}, '');
  private readonly bar: HTMLElement;
  private readonly kills = h('ul', { class: 'kills' });
  private readonly mates = h('div', { class: 'mates' });
  private readonly marks: { el: HTMLElement; name: HTMLElement; text: string }[] = [];
  private readonly by = h('p', {});
  private readonly count = h('b', {});
  private readonly downBox: HTMLElement;
  private readonly risk = h('p', { class: 'risk', hidden: true }, 'Fogo amigo ligado');
  private readonly table = h('div', { class: 'scores', hidden: true });
  private shown = '';

  constructor(private readonly match: MatchState) {
    const [ours, theirs] = match.board.sides;
    this.bar = h('div', { class: 'versus' }, h('div', { class: 'ours' }, h('span', {}, ours.name), this.score[0]), this.time, h('div', { class: 'theirs' }, this.score[1], h('span', {}, theirs.name)), this.risk);
    for (let i = 1; i < match.config.perTeam; i++) {
      const name = h('span'), el = h('i', {}, name);
      this.mates.append(el);
      this.marks.push({ el, name, text: '' });
    }
    this.downBox = h('div', { class: 'fallen', hidden: true }, h('strong', {}, 'Você caiu'), this.by, h('p', { class: 'back-in' }, 'Volta em ', this.count));
    this.parts = [this.mates, this.bar, this.kills, this.downBox, this.table];
  }

  kill(e: Extract<SimEvent, { type: 'kill' }>): void {
    const m = this.match.board.members, by = e.by === null ? undefined : m[e.by], victim = m[e.victim]!;
    const who = (x: typeof victim): HTMLElement => h('span', { class: x.team === 0 ? 'ours' : 'theirs' }, x.name);
    const mate = by?.team === victim.team;
    const el = h('li', { class: `${by?.human || victim.human ? 'me' : ''}${mate ? ' mate' : ''}` }, by ? who(by) : null, h('em', {}, mate ? 'fogo amigo' : `${by ? armName(e.weapon) : 'caiu sozinho'}${by && e.head ? ', na cabeça' : ''}`), who(victim));
    this.kills.prepend(el);
    while (this.kills.children.length > KEEP) this.kills.lastChild!.remove();
    setTimeout(() => el.remove(), 6000);
  }

  update(sim: Simulation, cam: PerspectiveCamera, scores: boolean): void {
    const { board } = this.match, left = clock(Math.ceil(board.left));
    for (const t of [0, 1] as const) { const s = String(board.score[t]); if (this.score[t].textContent !== s) this.score[t].textContent = s; }
    if (this.time.textContent !== left) { this.time.textContent = left; this.bar.classList.toggle('late', board.left <= 30); }
    if (this.risk.hidden === this.match.config.friendlyFire) this.risk.hidden = !this.match.config.friendlyFire;
    this.allies(sim, cam);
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

  /** Marca discreta acima de cada aliado; o nome aparece perto da mira. */
  private allies(sim: Simulation, cam: PerspectiveCamera): void {
    let i = 0;
    for (const e of sim.enemies) {
      const m = this.marks[i];
      if (!m) break;
      if (!e.alive || e.team !== 0) continue;
      const d = Math.hypot(e.pos.x - cam.position.x, e.pos.z - cam.position.z);
      v.set(e.pos.x, e.pos.y + e.def.height + 0.22 + d * 0.006, e.pos.z).project(cam);
      if (v.z > 1 || Math.abs(v.x) > 1 || Math.abs(v.y) > 1) continue;
      i++;
      m.el.style.display = 'block';
      m.el.style.opacity = String(Math.max(0.4, 1 - d / 60));
      m.el.style.transform = `translate(${((v.x + 1) / 2) * window.innerWidth}px, ${((1 - v.y) / 2) * window.innerHeight}px)`;
      const text = Math.hypot(v.x * cam.aspect, v.y) < 0.35 && d < 40 ? this.match.memberOf(e.id)?.name ?? '' : '';
      if (text !== m.text) { m.text = text; m.name.textContent = text; }
    }
    for (; i < this.marks.length; i++) if (this.marks[i]!.el.style.display !== 'none') this.marks[i]!.el.style.display = 'none';
  }
}
