import { keyName } from '../../core/keys';
import type { Simulation } from '../../core/Simulation';
import { getLevel } from '../../levels';
import { SQUAD_OF } from '../../match/bomb/BombMatch';
import { HUMAN } from '../../match/bomb/BombPlay';
import { BOMB_LEVELS, type BombConfig } from '../../match/bomb/config';
import { BUY_TIME, DEFUSE_TIME, HALF_ROUNDS, KIT_TIME, WIN_ROUNDS } from '../../match/bomb/rules';
import { SKILL_LABEL, SKILLS } from '../../match/config';
import { sidesOf } from '../../match/squads';
import { bombTable, paintOf, trail } from '../bombMarks';
import { h } from '../dom';
import type { Host, ScreenDef } from '../host';
import { button, photo, segment, sign, toggle } from '../parts';
import { tint } from '../scoreTable';
import { mapRow, optionRow, squadPair } from './freeplay';
import { boarding, key, type LoadingScreen } from './session';

/** Monta a partida com bomba: cenário, lado em que começa, bots e fogo amigo. */
export function bombSetup(app: Host, start: BombConfig): ScreenDef {
  const c = { ...start }, back = (): void => app.menu();
  const view = h('div', { class: 'backdrop', 'aria-hidden': 'true' }), plate = h('div', { class: 'plate' });
  const place = (level: number): void => { const l = getLevel(level); c.level = level; view.replaceChildren(photo(l.id)); plate.replaceChildren(sign(l, 'h2')); };
  place(c.level);
  const el = h('main', { class: 'screen setup' }, view,
    h('header', { class: 'bar-top' }, button('Voltar', back, { cls: 'btn quiet' }), h('h1', {}, 'Modo bomba')),
    h('section', { class: 'rules' }, plate,
      h('p', { class: 'brief' }, `5 contra 5. O ataque planta a bomba em A ou B; a defesa impede ou desarma. Quem cai só volta na rodada seguinte. Vence quem ganhar ${WIN_ROUNDS} rodadas, e os lados trocam depois da ${HALF_ROUNDS}ª.`),
      h('div', { class: 'opts' },
        optionRow('Bots', 'Vale para os dois times', segment('Dificuldade dos bots', SKILLS.map((k) => [k, SKILL_LABEL[k]] as const), c.skill, (v) => { c.skill = v; })),
        toggle('Fogo amigo', 'Tiro, faca e granada ferem aliados', c.friendlyFire, (v) => { c.friendlyFire = v; })),
      h('p', { class: 'hint' }, `Todos começam só com a pistola e têm ${BUY_TIME} s para comprar em cada rodada. O dinheiro é só da partida.`),
      button('Começar partida', () => app.playBomb(c), { cls: 'btn primary go', first: true })),
    squadPair('Escolha onde começa', SQUAD_OF[c.side], (id) => (id === SQUAD_OF.attack ? 'Ataca: planta a bomba' : 'Defende: impede e desarma'), (id) => { c.side = id === SQUAD_OF.attack ? 'attack' : 'defense'; }),
    mapRow(BOMB_LEVELS, c.level, place));
  return { el, back };
}

export function bombLoading(app: Host, c: BombConfig): LoadingScreen {
  const [ours, theirs] = sidesOf(SQUAD_OF[c.side]), k = app.settings.keys;
  return boarding(app, getLevel(c.level), () => app.bomb(), [
    h('p', { class: 'outcome versus-line', style: tint([ours, theirs]) }, h('span', { class: 'ours' }, ours.name), ' contra ', h('span', { class: 'theirs' }, theirs.name)),
    h('p', { class: 'brief' }, `${c.side === 'attack' ? 'Você começa atacando: leve a bomba até A ou B e plante.' : `Você começa defendendo: impeça a bomba ou desarme em ${DEFUSE_TIME} s, ${KIT_TIME} s com o kit.`} Vence quem ganhar ${WIN_ROUNDS} rodadas, e os lados trocam depois da ${HALF_ROUNDS}ª. Bots no ${SKILL_LABEL[c.skill].toLowerCase()}.`),
  ], [key(keyName(k, 'interact'), 'plantar e desarmar'), key(keyName(k, 'buy'), 'loja'), key(keyName(k, 'scores'), 'placar')]);
}

export function bombResult(app: Host, sim: Simulation): ScreenDef {
  const { rules, tally, config } = sim.bomb!, won = rules.winner === 0, [ours, theirs] = paintOf(rules), me = tally.marks[HUMAN]!, minutes = Math.max(1, Math.round(sim.time / 60));
  const fact = (name: string, n: number): HTMLElement => h('li', {}, h('span', {}, name), h('b', {}, String(n)));
  const el = h('main', { class: `screen bomb-result ${won ? 'win' : 'lose'}`, style: `--ours:${ours};--theirs:${theirs}` }, photo(sim.level.id),
    h('div', { class: 'bomb-sheet' },
      h('header', {}, h('div', { class: `sign ${won ? 'ours' : 'theirs'}` }, h('h1', {}, won ? 'Vitória do seu time' : 'Vitória dos rivais'), h('p', {}, `${sim.level.name}, ${tally.rounds.length} rodadas em ${minutes} ${minutes === 1 ? 'minuto' : 'minutos'}`)),
        h('p', { class: 'big-score' }, h('b', { class: 'ours' }, String(rules.score[0])), h('i'), h('b', { class: 'theirs' }, String(rules.score[1])))),
      h('div', { class: 'bomb-tables' }, bombTable(rules, tally, config.watch ? null : HUMAN, false),
        config.watch ? null : h('section', { class: 'mine' }, h('h2', {}, 'Sua partida'), h('ul', {}, fact('Bombas plantadas', me.plants), fact('Bombas desarmadas', me.defuses), fact('Tiros na cabeça', me.heads), fact('Rodadas de pé', me.survived)))),
      h('div', { class: 'plate' }, trail(tally.rounds)),
      h('div', { class: 'actions' }, button('Jogar de novo', () => app.playBomb(config), { cls: 'btn primary', first: true }), button('Mudar a partida', () => { app.game.unload(); app.bomb(); }), button('Menu', () => app.quit()))));
  return { el, back: () => app.quit() };
}
