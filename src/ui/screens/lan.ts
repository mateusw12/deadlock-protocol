import type { Simulation } from '../../core/Simulation';
import { getLevel } from '../../levels';
import { sidesOf } from '../../match/squads';
import { MAX_HUMANS, NAME_MAX, type Side } from '../../net/protocol';
import type { RoomState } from '../../net/Link';
import { h } from '../dom';
import type { Host, ScreenDef } from '../host';
import { button, photo, segment, sign } from '../parts';
import { matchSummary, matchVerdict } from './freeplay';

const KEY = 'linha-morta:nome';
const loadName = (): string => { try { return localStorage.getItem(KEY) ?? ''; } catch { return ''; } };
const storeName = (n: string): void => { try { localStorage.setItem(KEY, n); } catch { /* armazenamento bloqueado */ } };

/** Nome e entrada na sala do computador que serviu a página. */
export function lanScreen(app: Host): ScreenDef {
  const name = h('input', { type: 'text', class: 'field', maxlength: NAME_MAX, value: loadName(), autocomplete: 'off', spellcheck: 'false', 'data-first': true });
  const enter = (): void => { go.disabled = true; storeName(name.value.trim()); app.joinRoom(name.value.trim()); };
  const go = button('Entrar na sala', enter, { cls: 'btn primary' });
  name.addEventListener('keydown', (e) => { if (e.key === 'Enter' && !go.disabled) { e.preventDefault(); enter(); } });
  const el = h('main', { class: 'screen dialog solid' }, h('div', { class: 'box lan' }, h('h1', {}, 'Rede local'),
    h('p', {}, 'Dois jogadores no mesmo Wi-Fi, no mesmo time ou um contra o outro. Quem entra primeiro escolhe a partida.'),
    h('label', { class: 'named' }, h('span', {}, 'Seu nome'), name),
    h('div', { class: 'actions' }, button('Voltar', () => app.leaveRoom()), go)));
  return { el, back: () => app.leaveRoom() };
}

/** Sala: quem está, a partida escolhida e, para o convidado, de que lado joga. */
export function roomScreen(app: Host, r: RoomState): ScreenDef {
  const me = r.guests.find((g) => g.id === r.you)!, guest = r.guests.find((g) => !g.host), full = r.guests.length >= MAX_HUMANS;
  const [ours, theirs] = sidesOf(r.match.squad);
  const invite = !me.host || full ? null : r.urls.length
    ? h('div', { class: 'invite' }, h('p', {}, 'Peça para o colega abrir no navegador:'), ...r.urls.map((u) => h('code', {}, u)))
    : h('p', { class: 'warn' }, 'O jogo só está aberto neste computador. Feche-o e inicie com npm run lan para o colega conseguir entrar.');
  const el = h('main', { class: 'screen loading ready' }, photo(getLevel(r.match.level).id),
    h('div', { class: 'sheet' }, sign(getLevel(r.match.level), 'h1'),
      h('p', { class: 'brief' }, matchSummary(r.match)),
      h('ul', { class: 'crew' }, ...r.guests.map((g) => h('li', {}, h('b', {}, g.name), h('span', { style: `color:${(g.host || g.side === 'same' ? ours : theirs).color}` }, (g.host || g.side === 'same' ? ours : theirs).name), h('small', {}, [g.host ? 'criou a sala' : '', g.id === r.you ? 'você' : ''].filter(Boolean).join(', '))))),
      invite,
      me.host ? null : h('div', { class: 'opt' }, h('span', {}, 'Seu lado'), segment<Side>('Seu lado', [['same', `Com ${r.guests.find((g) => g.host)!.name}`], ['rival', 'Contra']], me.side, (side) => app.tellRoom({ t: 'side', side }))),
      h('p', { class: 'hint' }, me.host ? (full ? `${guest!.name} entrou. Pode começar.` : 'Esperando o colega entrar.') : 'Quem criou a sala começa a partida.'),
      h('div', { class: 'actions' },
        ...(me.host ? [button('Começar partida', () => app.tellRoom({ t: 'begin' }), { cls: 'btn primary', first: true, disabled: !full }), button('Mudar a partida', () => app.setupRoom(r.match))] : []),
        button('Sair da sala', () => app.leaveRoom()))));
  return { el, back: () => app.leaveRoom() };
}

export function lanResult(app: Host, sim: Simulation): ScreenDef {
  return matchVerdict(sim, [button('Voltar à sala', () => app.backToRoom(), { cls: 'btn primary', first: true }), button('Sair da sala', () => app.leaveRoom())], () => app.backToRoom());
}
