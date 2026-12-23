import { keyName, type Bindings } from '../core/keys';
import { GEAR, type VestId } from '../data/gear';
import { GRENADES, type GrenadeId } from '../data/grenades';
import { WEAPONS, type GunId } from '../data/weapons';
import { outfit, type Refusal } from '../match/bomb/arsenal';
import { HUMAN, type BombPlay } from '../match/bomb/BombPlay';
import { KIT, KIT_TIME, PER_TEAM } from '../match/bomb/rules';
import { nameOf } from '../match/bomb/Tally';
import { cash } from './bombMarks';
import { fmt, h } from './dom';

/** Colunas da loja: o primeiro número escolhe a coluna e o segundo, o item. */
export const SHELVES: readonly (readonly [string, readonly string[]])[] = [
  ['Pistolas', ['autopistol', 'revolver']],
  ['Curta distância', ['smg', 'shotgun', 'pdw', 'pump', 'drum']],
  ['Fuzis', ['lever', 'carbine', 'bullpup', 'battle', 'dmr']],
  ['Precisão', ['marksman', 'scout', 'precision', 'antimat']],
  ['Pesadas', ['lmg', 'rotary', 'minigun']],
  ['Equipamento', ['vest', 'military', KIT, 'frag', 'smoke', 'flash']],
];
/** Tipo em poucas letras, quando o da campanha não cabe na coluna. */
const SHORT: Readonly<Record<string, string>> = { autopistol: 'Automática', pump: 'De bombear', drum: 'Automática', dmr: 'Semiautomático', scout: 'Precisão curta', antimat: 'Antimaterial', rotary: 'Rotativa', minigun: 'Giratória', military: 'Colete e capacete', frag: 'Explosiva', smoke: 'Fumaça', flash: `Luz, até ${GRENADES.flash.max}` };
const describe = (id: string): { name: string; kind: string } => (id === KIT ? { name: 'Kit', kind: `Desarma em ${KIT_TIME} s` } : id in WEAPONS ? WEAPONS[id as GunId] : id in GRENADES ? GRENADES[id as GrenadeId] : GEAR[id as VestId]);
const digit = (code: string): number => Number(/^(?:Digit|Numpad)([1-9])$/.exec(code)?.[1] ?? 0);

/** Loja da rodada. Com o mouse preso pelo jogo, ela move um cursor próprio. */
export class BuyMenu {
  readonly el: HTMLElement;
  open = false;
  private readonly rows = new Map<string, { el: HTMLElement; side: HTMLElement; key: string }>();
  private readonly shelves: HTMLElement[] = [];
  private readonly money = h('div', { class: 'buy-money' });
  private readonly round = h('p', {});
  private readonly own = h('ul', {});
  private readonly team = h('ul', { class: 'buy-team' });
  private readonly tip = h('span', {});
  private readonly shut = h('kbd', {});
  private readonly cursor = h('i', { class: 'buy-cursor' });
  private shelf = -1;
  private over: string | null = null;
  private x = 0;
  private y = 0;
  private shown = '';

  constructor(private readonly bomb: BombPlay, private readonly play: (id: 'uiBuy' | 'uiDeny' | 'uiHover') => void) {
    const grid = SHELVES.map(([name, ids], i) => {
      const s = h('section', {}, h('h3', {}, h('kbd', {}, String(i + 1)), name), ...ids.map((id, k) => {
        const d = describe(id), side = h('span', { class: 'buy-price' }), el = h('div', { class: 'buy-item', 'data-id': id }, h('kbd', {}, String(k + 1)), h('span', { class: 'buy-name' }, h('b', {}, d.name), h('small', {}, SHORT[id] ?? d.kind)), side);
        this.rows.set(id, { el, side, key: '' });
        return el;
      }));
      this.shelves.push(s);
      return s;
    });
    this.el = h('div', { class: 'buy', hidden: true },
      h('header', {}, h('div', { class: 'sign' }, h('h2', {}, 'Compra'), this.round), this.money),
      h('div', { class: 'buy-grid' }, ...grid),
      h('footer', {}, h('div', {}, h('h3', {}, 'Você leva'), this.own), h('div', {}, h('h3', {}, 'Seu time comprou'), this.team), h('div', { class: 'buy-keys' }, this.tip, h('span', {}, this.shut, 'Fecha e volta ao jogo'))),
      this.cursor);
  }

  keys(k: Bindings): void { this.shut.textContent = keyName(k, 'buy'); }

  /** Abre só na fase de compra. */
  toggle(on = !this.open): void {
    on &&= this.bomb.rules.phase === 'buy' && !this.bomb.config.watch;
    if (on === this.open) return;
    this.open = on;
    this.el.hidden = !on;
    this.pick(-1);
    this.over = null;
    this.shown = '';
    this.x = window.innerWidth / 2; this.y = window.innerHeight * 0.8;
    this.cursor.hidden = true;
  }

  /** Verdadeiro quando a tecla era da loja. */
  key(code: string): boolean {
    if (code === 'Backspace') { this.pick(-1); return true; }
    const n = digit(code);
    if (!n) return false;
    if (this.shelf < 0) { if (n <= SHELVES.length) { this.pick(n - 1); this.play('uiHover'); } return true; }
    const id = SHELVES[this.shelf]![1][n - 1];
    if (id) this.buy(id); else this.play('uiDeny');
    return true;
  }
  move(dx: number, dy: number): void {
    this.x = Math.max(0, Math.min(window.innerWidth - 1, this.x + dx));
    this.y = Math.max(0, Math.min(window.innerHeight - 1, this.y + dy));
    this.cursor.hidden = false;
    this.cursor.style.transform = `translate(${this.x}px, ${this.y}px)`;
    const id = document.elementsFromPoint(this.x, this.y).map((e) => e.closest<HTMLElement>('.buy-item')?.dataset.id).find(Boolean) ?? null;
    if (id === this.over) return;
    this.over = id;
    if (id) this.play('uiHover');
  }
  click(): void { if (this.over) this.buy(this.over); }

  private pick(i: number): void { this.shelf = i; this.shelves.forEach((s, k) => s.classList.toggle('on', k === i)); }
  private buy(id: string): void {
    const ok = this.bomb.purchase(id);
    this.play(ok ? 'uiBuy' : 'uiDeny');
    if (ok) this.pick(-1);
  }

  update(): void {
    const { rules } = this.bomb;
    if (this.open && rules.phase !== 'buy') this.toggle(false);
    if (!this.open) return;
    const key = `${rules.round}|${rules.money(HUMAN)}|${rules.members.slice(0, PER_TEAM).map((m) => m.items.join()).join('|')}|${this.over}`;
    if (key === this.shown) return;
    this.shown = key;
    const money = rules.money(HUMAN), me = rules.members[HUMAN]!, side = rules.sideOf(me.team);
    this.round.textContent = `Rodada ${rules.round}, você ${side === 'defense' ? 'defende' : 'ataca'}`;
    this.money.replaceChildren(h('span', {}, 'Seu dinheiro'), cash(money));
    for (const o of this.bomb.offers) {
      const r = this.rows.get(o.id)!;
      const why: Record<Refusal, string> = { closed: 'Fechado', side: 'Só na defesa', owned: o.id in GRENADES && GRENADES[o.id as GrenadeId].max > 1 ? 'No limite' : 'Comprado', money: `Faltam ${fmt(o.price - money)}` };
      r.el.className = `buy-item${o.refused ? ` ${o.refused}` : ''}${o.id === this.over ? ' on' : ''}`;
      const text = `${o.refused}${o.price}${o.refused === 'money' ? money : ''}`;
      if (text !== r.key) { r.key = text; r.side.replaceChildren(...(o.refused === 'owned' || o.refused === 'side' ? [] : [cash(o.price)]), ...(o.refused ? [h('small', {}, why[o.refused])] : [])); }
    }
    const kit = outfit(me.items), arms = [kit.primary, kit.sidearm].flatMap((g) => (g ? [WEAPONS[g].name] : []));
    const nades = (Object.keys(kit.grenades) as GrenadeId[]).filter((g) => kit.grenades[g]).map((g) => `${GRENADES[g].name}${kit.grenades[g] > 1 ? ` (${kit.grenades[g]})` : ''}`);
    this.own.replaceChildren(h('li', {}, arms.join(' e ')), h('li', { class: kit.vest ? '' : 'none' }, kit.vest ? `${GEAR[kit.vest].name}, ${GEAR[kit.vest].armor} de proteção` : 'Sem colete'), h('li', { class: nades.length || me.items.includes(KIT) ? '' : 'none' }, [...nades, ...(me.items.includes(KIT) ? ['Kit'] : [])].join(', ') || 'Sem granadas'));
    this.team.replaceChildren(...rules.members.filter((m) => m.team === 0 && m.id !== HUMAN).map((m) => h('li', {}, h('b', {}, nameOf(m.id, rules, HUMAN)), h('span', {}, [...new Set(m.items)].map((i) => describe(i).name).join(', ') || WEAPONS.pistol.name))));
    const at = this.over ? SHELVES.findIndex(([, ids]) => ids.includes(this.over!)) : -1;
    this.tip.replaceChildren(...(at < 0 ? [h('kbd', {}, '1'), h('kbd', {}, '1'), 'Coluna e item, ou clique'] : [h('kbd', {}, String(at + 1)), h('kbd', {}, String(SHELVES[at]![1].indexOf(this.over!) + 1)), `Compra: ${describe(this.over!).name}`]));
  }
}
