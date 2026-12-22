import { TEAM_NAMES } from '../match/roster';
import type { Scoreboard } from '../match/Scoreboard';
import { h } from './dom';

/** Placar por jogador, um quadro para cada time. */
export function scoreTable(board: Scoreboard): HTMLElement {
  const side = (team: 0 | 1): HTMLElement => h('table', { class: team === 0 ? 'ours' : 'theirs' },
    h('caption', {}, h('span', {}, TEAM_NAMES[team]), h('b', {}, String(board.score[team]))),
    h('thead', {}, h('tr', {}, h('th', { scope: 'col' }, 'Nome'), h('th', { scope: 'col' }, 'Abates'), h('th', { scope: 'col' }, 'Quedas'))),
    h('tbody', {}, ...board.ranking(team).map((m) => h('tr', { class: m.human ? 'me' : '' }, h('td', {}, m.name), h('td', {}, String(m.kills)), h('td', {}, String(m.deaths))))));
  return h('div', { class: 'score-table' }, side(0), side(1));
}
