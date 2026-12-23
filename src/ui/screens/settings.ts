import { ACTIONS, type Bindings } from '../../core/keys';
import type { QualityId, Settings } from '../../core/settings';
import { newSave } from '../../persistence/save';
import { h } from '../dom';
import type { Host, ScreenDef } from '../host';
import { button } from '../parts';
import { keysPanel } from './keys';

type Num = 'resolution' | 'fov' | 'sensitivity' | 'volMaster' | 'volSfx' | 'volAmbience' | 'volUi';
type Bool = 'autoResolution' | 'reduceEffects' | 'blood' | 'invertY' | 'minimap' | 'showFps';
const TABS = ['video', 'audio', 'hud', 'mouse', 'keys', 'progress'] as const;
type Tab = (typeof TABS)[number];
/** Reabre na parte em que o jogador estava. */
let last: Tab = 'video';
const pct = (v: number): string => `${Math.round(v * 100)}%`;

export function settingsScreen(app: Host): ScreenDef {
  const inGame = app.game.phase === 'paused';
  const range = (label: string, k: Num, min: number, max: number, step: number, show: (v: number) => string, live = true): HTMLElement => {
    const out = h('output', {}, show(app.settings[k]));
    const set = (e: Event): void => { const v = Number((e.target as HTMLInputElement).value); out.textContent = show(v); if (live || e.type === 'change') app.setSettings({ [k]: v } as Partial<Settings>); };
    return h('label', { class: 'opt' }, h('span', {}, label), h('input', { type: 'range', min, max, step, value: app.settings[k], oninput: set, onchange: set }), out);
  };
  const toggle = (label: string, k: Bool, note?: string): HTMLElement => {
    const b = h('button', { type: 'button', role: 'switch', class: 'switch', 'aria-checked': String(app.settings[k]), 'aria-label': label, onclick: () => { const v = !app.settings[k]; app.setSettings({ [k]: v } as Partial<Settings>); b.setAttribute('aria-checked', String(v)); } }, h('i'));
    return h('div', { class: 'opt' }, h('span', {}, label, note ? h('small', {}, note) : null), b);
  };
  const names: Record<QualityId, string> = { low: 'Baixo', medium: 'Médio', high: 'Alto' };
  const quality = h('div', { class: 'seg', role: 'radiogroup', 'aria-label': 'Qualidade gráfica' });
  for (const q of ['low', 'medium', 'high'] as const) {
    quality.append(h('button', { type: 'button', role: 'radio', 'aria-checked': String(app.settings.quality === q), onclick: (e) => { app.setSettings({ quality: q }); for (const c of quality.children) c.setAttribute('aria-checked', String(c === e.currentTarget)); } }, names[q]));
  }
  const full = h('button', { type: 'button', class: 'btn small', onclick: () => { void toggleFullscreen(app.settings.keys).then(label); } });
  const label = (): void => { full.textContent = document.fullscreenElement ? 'Sair da tela cheia' : 'Entrar em tela cheia'; };
  label();
  const keys = keysPanel(app);
  const tabs: Record<Tab, readonly [string, ...HTMLElement[]] | null> = {
    video: ['Vídeo', h('div', { class: 'opt' }, h('span', {}, 'Qualidade', inGame ? h('small', {}, 'Texturas e sombras mudam na próxima fase') : null), quality),
      range('Resolução', 'resolution', 0.5, 1, 0.05, pct, false), toggle('Ajuste automático', 'autoResolution', 'Reduz a nitidez e, se preciso, os efeitos para manter 60 FPS'), toggle('Reduzir efeitos', 'reduceEffects', 'Menos balanço, brilho, partículas e granulado'), toggle('Sangue', 'blood', 'Respingos e poças quando alguém é ferido'),
      range('Campo de visão', 'fov', 60, 100, 1, (v) => `${v}°`), h('div', { class: 'opt' }, h('span', {}, 'Tela cheia', h('small', {}, 'Também impede Ctrl+W de fechar a aba')), full)],
    audio: ['Áudio', range('Geral', 'volMaster', 0, 1, 0.05, pct), range('Efeitos', 'volSfx', 0, 1, 0.05, pct), range('Ambiente', 'volAmbience', 0, 1, 0.05, pct), range('Interface', 'volUi', 0, 1, 0.05, pct)],
    hud: ['Tela de jogo', toggle('Minimapa', 'minimap'), toggle('Mostrar FPS', 'showFps')],
    mouse: ['Mouse', range('Sensibilidade', 'sensitivity', 0.1, 4, 0.05, (v) => v.toFixed(2).replace('.', ',')), toggle('Inverter eixo vertical', 'invertY')],
    keys: ['Teclas', keys.el],
    // Apagar o progresso com uma fase aberta deixaria a partida sem save.
    progress: inGame ? null : ['Progresso', h('div', { class: 'opt' }, h('span', {}, 'Apagar campanha, créditos e equipamentos'), h('button', { type: 'button', class: 'btn small danger', onclick: () => app.confirm({ title: 'Apagar todo o progresso?', text: 'Fases, créditos, equipamentos e melhorias voltam ao início. Não dá para desfazer.', yes: 'Apagar progresso', run: () => { app.commit(newSave()); app.toast('Progresso apagado'); app.menu(); } }) }, 'Apagar progresso'))],
  };
  const nav = h('nav', { class: 'tabs', role: 'tablist', 'aria-label': 'Partes das configurações', 'aria-orientation': 'vertical' }), body = h('div', { class: 'tab-body' });
  const parts = TABS.flatMap((id) => {
    const t = tabs[id];
    if (!t) return [];
    const [name, ...rows] = t;
    const tab = h('button', { type: 'button', role: 'tab', id: `tab-${id}`, class: 'item', 'aria-controls': `panel-${id}`, onclick: () => open(id) }, name);
    const panel = h('section', { role: 'tabpanel', id: `panel-${id}`, class: id === 'keys' ? 'wide' : '', 'aria-labelledby': `tab-${id}` }, h('h2', {}, name), ...rows);
    nav.append(tab); body.append(panel);
    return [{ id, tab, panel }];
  });
  const open = (id: Tab): void => {
    keys.stop();
    last = parts.some((p) => p.id === id) ? id : 'video';
    for (const p of parts) { const on = p.id === last; p.panel.hidden = !on; p.tab.setAttribute('aria-selected', String(on)); p.tab.toggleAttribute('data-first', on); }
    body.scrollTop = 0;
  };
  open(last);
  const el = h('main', { class: 'screen settings' }, h('header', { class: 'bar-top' }, button('Voltar', () => app.pop(), { cls: 'btn quiet' }), h('h1', {}, 'Configurações')), h('div', { class: 'tabbed' }, nav, body));
  return { el, back: () => app.pop(), leave: () => { keys.stop(); void lockKeys(app.settings.keys); } };
}

interface KeyboardLock { lock?: (keys: string[]) => Promise<void>; unlock?: () => void }
/** Em tela cheia, entrega ao jogo as teclas dele, até as de atalho do navegador. */
async function lockKeys(b: Bindings): Promise<void> {
  if (!document.fullscreenElement) return;
  const codes = ACTIONS.flatMap((a) => b[a]).filter((c): c is string => c !== null && !c.startsWith('Mouse'));
  try { await (navigator as Navigator & { keyboard?: KeyboardLock }).keyboard?.lock?.(codes); } catch { /* o navegador recusou: segue sem */ }
}
async function toggleFullscreen(b: Bindings): Promise<void> {
  const kb = (navigator as Navigator & { keyboard?: KeyboardLock }).keyboard;
  try {
    if (document.fullscreenElement) { kb?.unlock?.(); await document.exitFullscreen(); return; }
    await document.documentElement.requestFullscreen();
    await lockKeys(b);
  } catch { /* o navegador recusou: segue em janela */ }
}
