import { CREDITS } from '../../data/credits';
import { h } from '../dom';
import type { Host, ScreenDef } from '../host';
import { button } from '../parts';

export function creditsScreen(app: Host): ScreenDef {
  const el = h('main', { class: 'screen credits' }, h('header', { class: 'bar-top' }, button('Voltar', () => app.pop(), { cls: 'btn quiet', first: true }), h('h1', {}, 'Créditos')),
    h('div', { class: 'cols' }, ...CREDITS.map((g) => h('section', {}, h('h2', {}, g.title), h('ul', { class: 'lic' }, ...g.items.map((i) => h('li', {}, h('b', {}, i.name), h('span', {}, i.note), h('em', {}, i.licence))))))),
    h('p', { class: 'hint' }, 'Lugares, empresas, equipamentos e personagens são fictícios.'));
  return { el, back: () => app.pop() };
}
