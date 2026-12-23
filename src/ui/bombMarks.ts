import type { EndReason } from '../match/bomb/BombMatch';
import type { RoundLog } from '../match/bomb/Tally';
import { SQUAD_OF, type BombMatch } from '../match/bomb/BombMatch';
import { nameOf, type Tally } from '../match/bomb/Tally';
import { HALF_ROUNDS } from '../match/bomb/rules';
import { SQUADS } from '../match/squads';
import { fmt, h } from './dom';

const NS = 'http://www.w3.org/2000/svg';
const PATHS = {
  bomb: 'M5.5 9h13A1.500 1.500 0 0 1 20 10.500v7a1.500 1.500 0 0 1-1.500 1.500h-13A1.500 1.500 0 0 1 4 17.500v-7A1.500 1.500 0 0 1 5.500 9zM8 9V6h8v3M8 14h3M14 14h2',
  elimination: 'M18 12a6 6 0 1 1-12 0a6 6 0 1 1 12 0zM12 3v5M12 16v5M3 12h5M16 12h5',
  explosion: 'M12 3l2.200 5.200L20 6l-2.600 5L22 14l-5.400.6L17 20l-5-3.400L7 20l.4-5.400L2 14l4.600-3L4 6l5.800 2.200z',
  defuse: 'M7 3v6a5 5 0 0 0 10 0V3M12 14v7M7 6h3M14 6h3',
  time: 'M19.500 13a7.500 7.500 0 1 1-15 0a7.500 7.500 0 1 1 15 0zM12 9v4l3 2M9.500 2.500h5',
} as const;
export type Icon = keyof typeof PATHS;
export function icon(id: Icon): SVGSVGElement {
  const s = document.createElementNS(NS, 'svg'), p = document.createElementNS(NS, 'path');
  s.setAttribute('viewBox', '0 0 24 24'); s.setAttribute('class', 'ico'); s.setAttribute('aria-hidden', 'true');
  p.setAttribute('d', PATHS[id]);
  s.append(p);
  return s;
}
/** Dinheiro da partida; não são os créditos da campanha. */
export const cash = (n: number): HTMLElement => h('span', { class: 'coins' }, h('i', { 'aria-hidden': 'true' }), h('b', {}, fmt(n)));

const HOW: Record<EndReason, string> = { elimination: 'Eliminação', explosion: 'Explosão', defuse: 'Desarme', time: 'Tempo esgotado' };
const ROUNDS = HALF_ROUNDS * 2 + 1;

/** Linha das rodadas: vitória do seu time acima do trilho, derrota abaixo, com a cor de quem venceu e o motivo. */
export function trail(rounds: readonly RoundLog[], now: number | null = null): HTMLElement {
  const line = h('ol', { class: 'trail-line' });
  for (let i = 0; i < ROUNDS; i++) {
    const r = rounds[i];
    line.append(h('li', { class: `${i + 1 === now ? 'now' : ''}${r ? ` done ${r.winner === 0 ? 'won' : 'lost'}` : ''}${i === HALF_ROUNDS || i === HALF_ROUNDS * 2 ? ' flip' : ''}` },
      h('b', {}, String(i + 1)), r ? h('i', { style: `background:${SQUADS[SQUAD_OF[r.side]].color}`, title: HOW[r.reason] }, icon(r.reason), h('span', { class: 'sr' }, `${r.winner === 0 ? 'Seu time' : 'Rivais'}: ${HOW[r.reason]}`)) : null));
  }
  return h('div', { class: 'trail' }, h('p', { 'aria-hidden': 'true' }, h('span', {}, 'Seu time'), h('span', {}, 'Rivais')), line);
}
export const legend = (): HTMLElement => h('ul', { class: 'legend' }, ...(Object.keys(HOW) as EndReason[]).map((k) => h('li', {}, icon(k), HOW[k])), h('li', { class: 'turned' }, 'Troca de lado'));

/** Quadro dos dois times. `live`: mostra quem caiu, quem leva a bomba e o dinheiro, que só o próprio time vê. */
export function bombTable(rules: BombMatch, tally: Tally, human: number | null, live: boolean): HTMLElement {
  const side = (team: 0 | 1): HTMLElement => {
    const squad = SQUADS[rules.squads[team]], money = live && team === 0;
    return h('table', { class: team === 0 ? 'ours' : 'theirs' },
      h('caption', {}, h('span', {}, team === 0 ? `${squad.name}, seu time` : squad.name), h('b', {}, String(rules.score[team]))),
      h('thead', {}, h('tr', {}, ...['Nome', ...(money ? ['Dinheiro'] : []), 'Abates', 'Mortes'].map((t) => h('th', { scope: 'col' }, t)))),
      h('tbody', {}, ...tally.ranking(team).map((id) => {
        const m = tally.marks[id]!, out = live && !rules.members[id]!.alive, bomb = money && rules.bomb.state === 'carried' && rules.bomb.by === id;
        return h('tr', { class: `${id === human ? 'me' : ''}${out ? ' out' : ''}` }, h('td', {}, nameOf(id, rules, human), bomb ? icon('bomb') : null, out ? h('small', {}, 'Caído') : null), ...(money ? [h('td', {}, fmt(rules.money(id)))] : []), h('td', {}, String(m.kills)), h('td', {}, String(m.deaths)));
      })));
  };
  return h('div', { class: 'score-table' }, side(0), side(1));
}
/** Cores atuais dos dois times. */
export const paintOf = (rules: BombMatch): readonly [string, string] => [SQUADS[rules.squads[0]].color, SQUADS[rules.squads[1]].color];
