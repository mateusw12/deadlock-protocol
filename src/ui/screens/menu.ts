import { getLevel, LEVEL_COUNT } from '../../levels';
import { BOMB_LEVEL } from '../../match/bomb/config';
import { loadMatch } from '../../match/config';
import { isUnlocked } from '../../persistence/economy';
import { clock, fmt, h } from '../dom';
import type { Host, ScreenDef } from '../host';
import { button, coins, photo, sign } from '../parts';

export function menuScreen(app: Host): ScreenDef {
  const s = app.save;
  const next = Math.min(s.completed, LEVEL_COUNT - 1);
  const level = getLevel(next);
  const done = s.completed >= LEVEL_COUNT;
  const stops = h('ol', { class: 'strip', 'aria-label': 'Progresso da campanha' });
  for (let i = 0; i < LEVEL_COUNT; i++) {
    const l = getLevel(i);
    const state = i < s.completed ? 'done' : isUnlocked(s, i) ? 'open' : 'locked';
    stops.append(h('li', { class: state }, h('button', { type: 'button', onclick: () => app.campaign(i), 'aria-label': `${l.name}, ${state === 'done' ? 'concluída' : state === 'open' ? 'disponível' : 'bloqueada'}` }, h('i'), h('span', {}, l.name))));
  }
  const m = loadMatch(LEVEL_COUNT);
  const coarse = window.matchMedia('(pointer: coarse)').matches && !window.matchMedia('(any-pointer: fine)').matches;
  const el = h('main', { class: 'screen menu' }, photo(level.id),
    h('div', { class: 'title' }, h('h1', {}, 'Linha Morta'), h('div', { class: 'title-line', 'aria-hidden': 'true' }), h('p', {}, 'A carga do Consórcio Hélix cruza cinco paradas até o mar. Siga a linha e feche cada uma.')),
    h('nav', { class: 'menu-list', 'aria-label': 'Menu principal' },
      button('Modo bomba', () => app.bomb(), { cls: 'item main', first: true, sub: `5 contra 5 com bots, ${getLevel(BOMB_LEVEL).name}` }),
      button('Partida livre', () => app.freeplay(), { cls: 'item', sub: `${m.perTeam} contra ${m.perTeam} com bots, ${getLevel(m.level).name}` }),
      button('Rede local', () => app.lan(), { cls: 'item', sub: 'Com um colega no mesmo Wi-Fi' }),
      button('Jogar', () => app.play(next), { cls: 'item', sub: done ? `Repetir ${level.name}` : level.name }),
      button('Campanha', () => app.campaign(), { cls: 'item' }),
      button('Loja', () => app.shop(() => app.menu()), { cls: 'item' }),
      button('Configurações', () => app.openSettings(), { cls: 'item' }),
      button('Créditos', () => app.openCredits(), { cls: 'item' })),
    h('div', { class: 'purse' }, coins(fmt(s.credits))),
    coarse ? h('p', { class: 'warn' }, 'Este jogo precisa de teclado e mouse.') : null,
    stops);
  return { el };
}

/** Posição de cada parada no desenho da linha (0–1000 × 0–620). */
const STOPS: readonly (readonly [number, number, 'n' | 's' | 'e'])[] = [[110, 150, 's'], [385, 240, 'n'], [625, 240, 's'], [790, 390, 'e'], [890, 545, 'n']];
const SEGMENTS = ['M110 150 H230 L320 240 H385', 'M385 240 H625', 'M625 240 H700 L790 330 V390', 'M790 390 V480 L855 545 H890'];
const GHOSTS = ['M40 420 H300 L520 200 V40', 'M180 600 V360 L420 120 H980', 'M480 600 V470 L620 330 H980'];

export function campaignScreen(app: Host, wanted?: number): ScreenDef {
  const s = app.save;
  const NS = 'http://www.w3.org/2000/svg';
  const svg = document.createElementNS(NS, 'svg');
  svg.setAttribute('viewBox', '0 0 1000 620');
  svg.setAttribute('aria-hidden', 'true');
  const path = (d: string, cls: string): void => { const p = document.createElementNS(NS, 'path'); p.setAttribute('d', d); p.setAttribute('class', cls); svg.append(p); };
  path('M1000 430 L930 470 L700 600 L690 620 H1000 Z', 'water');
  for (const g of GHOSTS) path(g, 'ghost');
  SEGMENTS.forEach((d) => path(d, 'bed'));
  SEGMENTS.forEach((d, i) => { if (i < s.completed) path(d, 'rail'); });
  const detail = h('section', { class: 'detail', 'aria-live': 'polite' });
  const map = h('div', { class: 'linemap' });
  map.append(svg as unknown as Node);
  const btns: HTMLButtonElement[] = [];
  const select = (i: number): void => {
    btns.forEach((b, k) => b.classList.toggle('sel', k === i));
    const l = getLevel(i), open = isUnlocked(s, i), rec = s.records[i];
    detail.replaceChildren(photo(l.id, 'photo-card'), sign(l),
      h('p', { class: 'brief' }, open ? l.briefing : `Bloqueada. Conclua ${getLevel(i - 1).name} para abrir esta parada.`),
      open ? h('ol', { class: 'steps' }, ...l.objectives.map((o) => h('li', {}, o.label))) : h('span'),
      h('dl', { class: 'facts' }, h('dt', {}, 'Recompensa'), h('dd', {}, coins(fmt((l.reward + l.objectives.reduce((n, o) => n + o.reward, 0)) * (i < s.completed ? 0.5 : 1)))),
        ...(rec ? [h('dt', {}, 'Melhor tempo'), h('dd', {}, clock(rec.bestTime)), h('dt', {}, 'Melhor precisão'), h('dd', {}, `${Math.round(rec.bestAccuracy * 100)}%`)] : [])),
      button(i < s.completed ? 'Jogar de novo' : 'Jogar fase', () => app.play(i), { cls: 'btn primary', disabled: !open }));
  };
  STOPS.forEach(([x, y, side], i) => {
    const l = getLevel(i), state = i < s.completed ? 'done' : isUnlocked(s, i) ? 'open' : 'locked';
    const b = h('button', { type: 'button', class: `stop ${state} ${side}`, style: `left:${x / 10}%;top:${(y / 620) * 100}%`, onclick: () => { select(i); if (isUnlocked(s, i)) detail.querySelector<HTMLElement>('.primary')?.focus(); }, onfocus: () => select(i) }, h('i'), h('span', {}, l.name));
    btns.push(b);
    map.append(b);
  });
  const start = wanted ?? Math.min(s.completed, LEVEL_COUNT - 1);
  btns[start]!.setAttribute('data-first', '');
  select(start);
  const el = h('main', { class: 'screen campaign' }, h('header', { class: 'bar-top' }, button('Voltar', () => app.menu(), { cls: 'btn quiet' }), h('h1', {}, 'Campanha'), button('Loja', () => app.shop(() => app.campaign(start)), { cls: 'btn quiet' }), coins(fmt(s.credits))), map, detail);
  return { el, back: () => app.menu() };
}
