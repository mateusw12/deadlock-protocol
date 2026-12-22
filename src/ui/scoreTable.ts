import type { Scoreboard } from '../match/Scoreboard';
import type { Sides } from '../match/squads';
import { h } from './dom';

/** Cores dos dois times para tudo o que estiver dentro do elemento. */
export const tint = (s: Sides): string => `--ours:${s[0].color};--theirs:${s[1].color}`;

/** Placar por jogador, um quadro para cada time. */
export function scoreTable(board: Scoreboard): HTMLElement {
  const side = (team: 0 | 1): HTMLElement => h('table', { class: team === 0 ? 'ours' : 'theirs' },
    h('caption', {}, h('span', {}, board.sides[team].name), h('b', {}, String(board.score[team]))),
    h('thead', {}, h('tr', {}, h('th', { scope: 'col' }, 'Nome'), h('th', { scope: 'col' }, 'Abates'), h('th', { scope: 'col' }, 'Quedas'))),
    h('tbody', {}, ...board.ranking(team).map((m) => h('tr', { class: m.human ? 'me' : '' }, h('td', {}, m.name), h('td', {}, String(m.kills)), h('td', {}, String(m.deaths))))));
  return h('div', { class: 'score-table', style: tint(board.sides) }, side(0), side(1));
}
