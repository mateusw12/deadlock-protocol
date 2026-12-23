import type { Simulation } from '../../core/Simulation';
import { GEAR_LIST } from '../../data/gear';
import { WEAPON_LIST } from '../../data/weapons';
import { getLevel, LEVEL_COUNT } from '../../levels';
import type { LevelDef } from '../../levels/types';
import { WIN_ROUNDS } from '../../match/bomb/rules';
import { storeMatch } from '../../match/config';
import { SQUADS } from '../../match/squads';
import type { RewardBreakdown } from '../../persistence/economy';
import type { SaveData } from '../../persistence/save';
import { paintOf } from '../bombMarks';
import { clock, fmt, h } from '../dom';
import type { Host, ScreenDef } from '../host';
import { button, coins, photo, sign, toggle } from '../parts';
import { tint } from '../scoreTable';
import { keyName, moveName, type Action } from '../../core/keys';

export const key = (k: string, what: string): HTMLElement => h('li', {}, h('kbd', {}, k), what);

export interface LoadingScreen extends ScreenDef { progress(r: number, what: string): void; ready(): void }

/** Instruções da missão enquanto o cenário carrega. */
export function loadingScreen(app: Host, index: number): LoadingScreen {
  const l = getLevel(index);
  return boarding(app, l, () => app.menu(), [h('p', { class: 'brief' }, l.briefing), h('ol', { class: 'steps' }, ...l.objectives.map((o) => h('li', {}, o.label)))], [key(keyName(app.settings.keys, 'interact'), 'interagir')]);
}

/** Placa, explicação, teclas e trilho de carregamento. */
export function boarding(app: Host, l: LevelDef, back: () => void, brief: HTMLElement[], extra: HTMLElement[]): LoadingScreen {
  const k = app.settings.keys, name = (a: Action): string => keyName(k, a);
  const fill = h('i'), what = h('span', {}, 'Preparando o mapa');
  const go = button('Começar', () => { void app.resume(); }, { cls: 'btn primary', disabled: true });
  const track = h('div', { class: 'track', role: 'progressbar', 'aria-valuemin': 0, 'aria-valuemax': 100, 'aria-label': 'Carregando fase' }, fill);
  const el = h('main', { class: 'screen loading' }, photo(l.id),
    h('div', { class: 'sheet' }, sign(l, 'h1'), ...brief,
      h('ul', { class: 'keys', 'aria-label': 'Controles' }, key(moveName(k), 'mover'), key(name('sprint'), 'correr'), key(name('crouch'), 'agachar'), key(name('jump'), 'pular'), key(name('reload'), 'recarregar'), key((['primary', 'secondary', 'knife'] as const).map(name).join(' '), 'trocar'), key(name('grenade'), 'granada'), key(name('quick'), 'arremesso direto'), key(name('last'), 'última arma'), ...(app.save.shield ? [key(name('aim'), 'levantar escudo')] : []), ...extra, key('Esc', 'pausar')),
      h('div', { class: 'boarding' }, track, what, go)));
  return {
    el, back: () => { app.game.unload(); back(); },
    progress(r, text) { fill.style.transform = `scaleX(${r})`; track.setAttribute('aria-valuenow', String(Math.round(r * 100))); what.textContent = text; },
    ready() { go.disabled = false; el.classList.add('ready'); what.textContent = 'Pronto. O jogo vai capturar o mouse; Esc devolve.'; go.focus(); },
  };
}

export function pauseScreen(app: Host): ScreenDef {
  const r = app.game.run!, m = r.sim.match, b = r.sim.bomb, net = r.net !== null, what = m || b ? 'partida' : 'fase', again = m ? () => app.playMatch(m.config) : b ? () => app.playBomb(b.config) : () => app.play(r.level.index);
  const el = h('div', { class: 'screen pause', role: 'dialog', 'aria-label': net ? 'Menu da partida' : 'Jogo pausado' }, h('div', { class: 'pause-box' }, sign(r.level, 'h1'), h('p', { class: 'brief' }, net ? 'A partida em rede continua enquanto este menu está aberto.' : m ? `Faltam ${clock(Math.ceil(m.board.left))}.` : b ? `Rodada ${b.rules.round}. Vence quem ganhar ${WIN_ROUNDS}.` : r.sim.objectives.current?.label ?? ''),
    b ? h('div', { class: 'pause-score', style: `--ours:${paintOf(b.rules)[0]};--theirs:${paintOf(b.rules)[1]}` }, ...([0, 1] as const).map((t) => h('p', { class: t === 0 ? 'ours' : 'theirs' }, h('span', {}, SQUADS[b.rules.squads[t]].name, t === 0 ? h('small', {}, 'Seu time') : null), h('b', {}, String(b.rules.score[t]))))) : null,
    m ? h('div', { class: 'pause-score', style: tint(m.board.sides) }, ...([0, 1] as const).map((t) => h('p', { class: t === 0 ? 'ours' : 'theirs' }, h('span', {}, m.board.sides[t].name, t === 0 ? h('small', {}, 'Seu time') : null), h('b', {}, String(m.board.score[t]))))) : null,
    h('nav', { class: 'menu-list' }, button('Continuar', () => { void app.resume(); }, { cls: 'item main', first: true }),
      button('Configurações', () => app.openSettings(), { cls: 'item' }),
      m && !net ? toggle('Fogo amigo', 'Vale na hora; abater aliado tira um ponto', m.config.friendlyFire, (v) => { m.config.friendlyFire = v; storeMatch(m.config); }) : null,
      net ? null : button(`Reiniciar ${what}`, () => app.confirm({ title: `Reiniciar a ${what}?`, text: m || b ? 'O placar volta a zero.' : 'O progresso desta tentativa será perdido.', yes: `Reiniciar ${what}`, run: again }), { cls: 'item' }),
      net ? button('Sair da sala', () => app.confirm({ title: 'Sair da sala?', text: 'Se você criou a sala, a partida acaba para os dois.', yes: 'Sair da sala', run: () => app.leaveRoom() }), { cls: 'item' }) : button('Sair para o menu', () => app.confirm({ title: 'Sair para o menu?', text: m || b ? 'A partida termina aqui, sem vencedor.' : 'O progresso desta tentativa será perdido. Créditos e melhorias continuam salvos.', yes: 'Sair para o menu', run: () => app.quit() }), { cls: 'item' }))));
  return { el, overlay: true, back: () => { void app.resume(); } };
}

export function winScreen(app: Host, sim: Simulation, reward: RewardBreakdown, before: SaveData): ScreenDef {
  const i = sim.level.index, last = i + 1 >= LEVEL_COUNT, after = app.save;
  const opened = [...WEAPON_LIST, ...GEAR_LIST].filter((d) => d.requiresLevel > before.completed && d.requiresLevel <= after.completed);
  const row = (k: string, v: number): HTMLElement[] => [h('dt', {}, k), h('dd', {}, `+${fmt(v)}`)];
  const rec = before.records[i];
  const el = h('main', { class: 'screen result win' }, photo(sim.level.id),
    h('div', { class: 'sheet' }, sign(sim.level, 'h1'), h('p', { class: 'outcome' }, last ? 'Fim da linha. O navio não saiu do cais.' : 'Fase concluída'),
      last ? h('p', { class: 'brief' }, 'Você fechou as cinco paradas e a Hélix perdeu a rota. As fases continuam abertas para melhorar tempo e precisão.') : null,
      h('dl', { class: 'receipt' }, ...row('Objetivos', reward.objectives), ...row(`Abates (${sim.kills})`, reward.bounty), ...row('Conclusão', reward.completion), h('dt', { class: 'sum' }, 'Saldo'), h('dd', { class: 'sum' }, coins(fmt(after.credits)))),
      reward.firstTime ? null : h('p', { class: 'hint' }, 'Fases repetidas rendem metade.'),
      h('dl', { class: 'facts' }, h('dt', {}, 'Tempo'), h('dd', {}, clock(sim.time), rec && sim.time < rec.bestTime ? h('em', {}, ' recorde') : null), h('dt', {}, 'Precisão'), h('dd', {}, `${Math.round(sim.accuracy * 100)}%`, rec && sim.accuracy > rec.bestAccuracy ? h('em', {}, ' recorde') : null)),
      opened.length ? h('p', { class: 'hint' }, `Liberado na loja: ${opened.map((d) => d.name).join(', ')}.`) : null,
      h('div', { class: 'actions' }, last ? button('Ver campanha', () => { app.game.unload(); app.campaign(); }, { cls: 'btn primary', first: true }) : button('Próxima fase', () => app.play(i + 1), { cls: 'btn primary', first: true, sub: getLevel(i + 1).name }),
        button('Loja', () => app.shop(() => app.show(winScreen(app, sim, reward, before)))), button('Repetir', () => app.play(i)), button('Menu', () => app.quit()))));
  return { el, back: () => app.quit() };
}

export function loseScreen(app: Host, sim: Simulation): ScreenDef {
  const i = sim.level.index, o = sim.objectives.current;
  const tip = sim.accuracy < 0.25 && sim.player.shots > 20 ? 'Tiros curtos e parado fecham a mira. Agachar ajuda mais ainda.' : sim.player.loadout.primary === null && !sim.player.shield ? 'Você está só com a pistola. A loja tem um equipamento principal ao seu alcance.' : 'Fique perto de uma cobertura: a vida volta aos poucos depois de alguns segundos sem levar tiro.';
  const el = h('main', { class: 'screen result lose' }, photo(sim.level.id),
    h('div', { class: 'sheet' }, sign(sim.level, 'h1'), h('p', { class: 'outcome' }, 'Você caiu'), o ? h('p', { class: 'brief' }, `Parou em: ${o.label}`) : null, h('p', { class: 'hint' }, tip),
      h('dl', { class: 'facts' }, h('dt', {}, 'Tempo'), h('dd', {}, clock(sim.time)), h('dt', {}, 'Abates'), h('dd', {}, String(sim.kills)), h('dt', {}, 'Precisão'), h('dd', {}, `${Math.round(sim.accuracy * 100)}%`)),
      h('div', { class: 'actions' }, button('Tentar de novo', () => app.play(i), { cls: 'btn primary', first: true }), button('Loja', () => app.shop(() => app.show(loseScreen(app, sim)))), button('Menu', () => app.quit()))));
  return { el, back: () => app.quit() };
}
