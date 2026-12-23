import type { SimEvent } from '../core/events';
import { GRENADES } from '../data/grenades';
import { WEAPONS } from '../data/weapons';
import type { Team } from '../enemies/Enemy';
import { h } from './dom';

type Kill = Extract<SimEvent, { type: 'kill' }>;
interface Who { readonly name: string; readonly team: Team; readonly human: boolean }
const KEEP = 5;

export const armName = (w: Kill['weapon']): string => (w === 'bomb' ? 'bomba' : w in GRENADES ? GRENADES[w as keyof typeof GRENADES].name : WEAPONS[w as keyof typeof WEAPONS].name);

/** Últimos abates, abaixo do minimapa. */
export class KillFeed {
  readonly el = h('ul', { class: 'kills' });

  add(e: Kill, by: Who | null, victim: Who): void {
    const who = (x: Who): HTMLElement => h('span', { class: x.team === 0 ? 'ours' : 'theirs' }, x.name), mate = by?.team === victim.team;
    const how = mate ? 'fogo amigo' : by ? `${armName(e.weapon)}${e.head ? ', na cabeça' : ''}` : e.weapon === 'bomb' ? 'explosão da bomba' : 'caiu sozinho';
    const el = h('li', { class: `${by?.human || victim.human ? 'me' : ''}${mate ? ' mate' : ''}` }, by ? who(by) : null, h('em', {}, how), who(victim));
    this.el.prepend(el);
    while (this.el.children.length > KEEP) this.el.lastChild!.remove();
    setTimeout(() => el.remove(), 6000);
  }
}
