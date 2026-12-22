import type { LevelDef } from '../levels/types';
import { h } from './dom';

export const shot = (id: string): string => `${import.meta.env.BASE_URL}assets/shots/${id}.webp`;
export const photo = (id: string, cls = 'photo'): HTMLElement => h('div', { class: cls, style: `background-image:url("${shot(id)}")`, 'aria-hidden': 'true' });
export const button = (label: string, run: () => void, o: { cls?: string; first?: boolean; disabled?: boolean; sub?: string } = {}): HTMLButtonElement =>
  h('button', { type: 'button', class: o.cls ?? 'btn', 'data-first': o.first, disabled: o.disabled, onclick: () => run() }, h('span', {}, label), o.sub ? h('small', {}, o.sub) : null);
/** Placa de estação: nome da fase em esmalte. */
export const sign = (l: LevelDef, tag: 'h1' | 'h2' = 'h2'): HTMLElement => h('div', { class: 'sign' }, h(tag, {}, l.name), h('p', {}, l.place));
export const coins = (n: string): HTMLElement => h('span', { class: 'coins' }, h('i', { 'aria-hidden': 'true' }), h('b', {}, n), h('span', { class: 'sr' }, ' créditos'));
