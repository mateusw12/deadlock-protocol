import type { LevelDef } from '../levels/types';
import { h } from './dom';

export const shot = (id: string): string => `${import.meta.env.BASE_URL}assets/shots/${id}.webp`;
export const photo = (id: string, cls = 'photo'): HTMLElement => h('div', { class: cls, style: `background-image:url("${shot(id)}")`, 'aria-hidden': 'true' });
export const button = (label: string, run: () => void, o: { cls?: string; first?: boolean; disabled?: boolean; sub?: string } = {}): HTMLButtonElement =>
  h('button', { type: 'button', class: o.cls ?? 'btn', 'data-first': o.first, disabled: o.disabled, onclick: () => run() }, h('span', {}, label), o.sub ? h('small', {}, o.sub) : null);
/** Escolha única em fileira. */
export function segment<T extends string | number>(label: string, options: readonly (readonly [T, string])[], value: T, pick: (v: T) => void): HTMLElement {
  const el = h('div', { class: 'seg', role: 'radiogroup', 'aria-label': label });
  for (const [v, text] of options) el.append(h('button', { type: 'button', role: 'radio', 'aria-checked': String(v === value), onclick: (e) => { for (const c of el.children) c.setAttribute('aria-checked', String(c === e.currentTarget)); pick(v); } }, text));
  return el;
}
/** Liga e desliga, com explicação ao lado. */
export function toggle(label: string, note: string, value: boolean, pick: (v: boolean) => void): HTMLElement {
  const b = h('button', { type: 'button', role: 'switch', class: 'switch', 'aria-checked': String(value), 'aria-label': label, onclick: () => { const v = b.getAttribute('aria-checked') !== 'true'; b.setAttribute('aria-checked', String(v)); pick(v); } }, h('i'));
  return h('div', { class: 'opt' }, h('span', {}, label, h('small', {}, note)), b);
}
/** Placa de estação: nome da fase em esmalte. */
export const sign = (l: LevelDef, tag: 'h1' | 'h2' = 'h2'): HTMLElement => h('div', { class: 'sign' }, h(tag, {}, l.name), h('p', {}, l.place));
export const coins = (n: string): HTMLElement => h('span', { class: 'coins' }, h('i', { 'aria-hidden': 'true' }), h('b', {}, n), h('span', { class: 'sr' }, ' créditos'));
