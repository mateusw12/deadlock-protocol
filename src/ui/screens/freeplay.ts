import { keyName } from '../../core/keys';
import type { Simulation } from '../../core/Simulation';
import { WEAPONS } from '../../data/weapons';
import { getLevel, LEVEL_COUNT } from '../../levels';
import { MAX_TEAM, MINUTES, SKILL_LABEL, SKILLS, type MatchConfig } from '../../match/config';
import { KILL_PRIZE } from '../../match/bomb/rules';
import { sidesOf, SQUAD_IDS, SQUADS, type SquadId } from '../../match/squads';
import { h } from '../dom';
import type { Host, ScreenDef } from '../host';
import { button, photo, segment, shot, sign, toggle } from '../parts';
import { scoreTable, tint } from '../scoreTable';
import { boarding, key, type LoadingScreen } from './session';

const versus = (c: MatchConfig): string => `${c.perTeam} contra ${c.perTeam}`;

/** Os dois times lado a lado; `look` é a linha abaixo do nome. */
export function squadPair(title: string, chosen: SquadId, look: (id: SquadId) => string, pick: (id: SquadId) => void): HTMLElement {
  const sides = SQUAD_IDS.map((id) => {
    const q = SQUADS[id];
    return h('button', { type: 'button', role: 'radio', class: 'squad', style: `--side:${q.color}`, 'aria-label': `${q.name}. ${look(id)}`, onclick: () => { mark(id); pick(id); } },
      h('img', { src: shot(`team_${id}`), alt: '' }), h('b', {}, q.name), h('small', {}, look(id)), h('em', {}));
  });
  const mark = (id: SquadId): void => sides.forEach((b, i) => b.setAttribute('aria-checked', String(SQUAD_IDS[i] === id)));
  mark(chosen);
  return h('section', { class: 'squads' }, h('h2', {}, title), h('div', { class: 'pair', role: 'radiogroup', 'aria-label': 'Seu time' }, ...sides));
}

/** Uma regra da partida, com o controle à direita. */
export const optionRow = (label: string, note: string, control: HTMLElement): HTMLElement => h('div', { class: 'opt' }, h('span', {}, label, h('small', {}, note)), control);

/** Linha de cenários, um por parada. `levels` são os índices oferecidos. */
export function mapRow(levels: readonly number[], chosen: number, pick: (level: number) => void): HTMLElement {
  const stops = levels.map((i) => {
    const l = getLevel(i);
    return h('button', { type: 'button', role: 'radio', class: 'halt', onclick: () => { mark(i); pick(i); } }, h('i', { 'aria-hidden': 'true' }), photo(l.id, 'halt-photo'), h('span', {}, l.name));
  });
  const mark = (level: number): void => stops.forEach((b, i) => b.setAttribute('aria-checked', String(levels[i] === level)));
  mark(chosen);
  return h('div', { class: 'halts', role: 'radiogroup', 'aria-label': 'Cenário' }, ...stops);
}

/** Monta a partida: cenário na linha de baixo, regras em cima. */
export function freeplayScreen(app: Host, start: MatchConfig, use: { label: string; run: (c: MatchConfig) => void; back: () => void } = { label: 'Começar partida', run: (c) => app.playMatch(c), back: () => app.menu() }): ScreenDef {
  const c = { ...start }, s = app.save;
  const back = h('div', { class: 'backdrop', 'aria-hidden': 'true' }), plate = h('div', { class: 'plate' });
  const rule = h('p', { class: 'brief' });
  const refresh = (): void => {
    const l = getLevel(c.level);
    back.replaceChildren(photo(l.id));
    plate.replaceChildren(sign(l, 'h2'));
    rule.textContent = `${versus(c)}. Quem cai volta em outro ponto, e em ${c.minutes} minutos vence o time com mais abates.`;
  };
  const people = Array.from({ length: MAX_TEAM }, (_, i) => [i + 1, String(i + 1)] as const);
  const gear = [s.shield ? null : WEAPONS[s.primary ?? 'smg'].name, WEAPONS[s.sidearm].name, WEAPONS[s.melee].name].filter((n) => n !== null).join(', ');
  refresh();
  const el = h('main', { class: 'screen setup' }, back,
    h('header', { class: 'bar-top' }, button('Voltar', use.back, { cls: 'btn quiet' }), h('h1', {}, 'Partida livre')),
    h('section', { class: 'rules' }, plate, rule,
      h('div', { class: 'opts' },
        optionRow('Personagens por time', 'Você conta como um', segment('Personagens por time', people, c.perTeam, (v) => { c.perTeam = v; refresh(); })),
        optionRow('Tempo', 'Minutos de partida', segment('Tempo, em minutos', MINUTES.map((m) => [m, String(m)] as const), c.minutes, (v) => { c.minutes = v; refresh(); })),
        optionRow('Bots', 'Vale para os dois times', segment('Dificuldade dos bots', SKILLS.map((k) => [k, SKILL_LABEL[k]] as const), c.skill, (v) => { c.skill = v; })),
        toggle('Fogo amigo', 'Aliado se fere, e abatê-lo tira um ponto', c.friendlyFire, (v) => { c.friendlyFire = v; })),
      h('p', { class: 'hint' }, `Você leva ${gear}.${s.primary || s.shield ? '' : ` A ${WEAPONS.smg.name} é emprestada só para este modo.`} Cada abate rende ${KILL_PRIZE} para gastar na loja, na tecla ${keyName(app.settings.keys, 'buy')}. Partida livre não rende créditos.`),
      button(use.label, () => use.run(c), { cls: 'btn primary go', first: true })),
    squadPair('Escolha seu time', c.squad, (id) => SQUADS[id].look, (id) => { c.squad = id; }),
    mapRow(Array.from({ length: LEVEL_COUNT }, (_, i) => i), c.level, (i) => { c.level = i; refresh(); }));
  return { el, back: use.back };
}

export const matchSummary = (c: MatchConfig): string => `${versus(c)}, ${c.minutes} minutos, bots no ${SKILL_LABEL[c.skill].toLowerCase()}. Fogo amigo ${c.friendlyFire ? 'ligado' : 'desligado'}.`;

export function matchLoading(app: Host, c: MatchConfig, back = (): void => app.freeplay()): LoadingScreen {
  const [ours, theirs] = sidesOf(c.squad);
  return boarding(app, getLevel(c.level), back, [
    h('p', { class: 'outcome versus-line', style: tint([ours, theirs]) }, h('span', { class: 'ours' }, ours.name), ' contra ', h('span', { class: 'theirs' }, theirs.name)),
    h('p', { class: 'brief' }, `${versus(c)}, ${c.minutes} minutos, bots no ${SKILL_LABEL[c.skill].toLowerCase()}. Você joga ${ours.by}: ${ours.look.toLowerCase()}. Aliados têm uma marca sobre a cabeça. Fogo amigo ${c.friendlyFire ? 'ligado' : 'desligado'}.`),
  ], [key(keyName(app.settings.keys, 'interact'), 'abrir porta'), key(keyName(app.settings.keys, 'buy'), 'loja'), key(keyName(app.settings.keys, 'scores'), 'placar')]);
}

export function matchResult(app: Host, sim: Simulation): ScreenDef {
  const { config } = sim.match!;
  return matchVerdict(sim, [button('Jogar de novo', () => app.playMatch(config), { cls: 'btn primary', first: true }), button('Mudar a partida', () => { app.game.unload(); app.freeplay(); }), button('Menu', () => app.quit())], () => app.quit());
}

/** Placar final com os botões de quem chama. */
export function matchVerdict(sim: Simulation, actions: HTMLElement[], back: () => void): ScreenDef {
  const { board } = sim.match!, w = board.winner, me = board.members.find((m) => m.human)!;
  const place = 1 + board.members.filter((m) => m.kills > me.kills).length;
  const el = h('main', { class: `screen result verdict ${w === 1 ? 'lose' : 'win'}` }, photo(sim.level.id),
    h('div', { class: 'sheet' }, sign(sim.level, 'h1'),
      h('p', { class: 'outcome' }, w === null ? 'Empate' : `Vitória ${board.sides[w].of}`),
      scoreTable(board),
      h('p', { class: 'hint' }, `Você ficou em ${place}º entre ${board.members.length}, com ${Math.round(sim.accuracy * 100)}% de precisão.`),
      h('div', { class: 'actions' }, ...actions)));
  return { el, back };
}
