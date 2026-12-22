import type { QualityId, Settings } from '../../core/settings';
import { newSave } from '../../persistence/save';
import { h } from '../dom';
import type { Host, ScreenDef } from '../host';
import { button } from '../parts';

type Num = 'resolution' | 'fov' | 'sensitivity' | 'volMaster' | 'volSfx' | 'volAmbience' | 'volUi';
type Bool = 'autoResolution' | 'reduceEffects' | 'invertY' | 'minimap' | 'showFps';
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
  const full = h('button', { type: 'button', class: 'btn small', onclick: () => { void toggleFullscreen().then(label); } });
  const label = (): void => { full.textContent = document.fullscreenElement ? 'Sair da tela cheia' : 'Entrar em tela cheia'; };
  label();
  const keys: [string, string][] = [['W A S D', 'Mover'], ['Mouse', 'Olhar'], ['Botão esquerdo', 'Disparar, cortar ou, com a granada, arremessar longe'], ['Botão direito', 'Mirar, estocar ou, com a granada, arremessar perto'], ['Shift', 'Correr'], ['Ctrl ou C', 'Agachar'], ['Espaço', 'Pular'], ['R', 'Recarregar'], ['1 2 3 ou roda', 'Principal, secundária e faca'], ['4', 'Granada; de novo, troca o tipo'], ['G', 'Arremessar a granada sem sacar'], ['Q', 'Voltar ao último equipamento'], ['F', 'Examinar a faca'], ['E', 'Interagir'], ['Esc', 'Pausar']];
  const el = h('main', { class: 'screen settings' }, h('header', { class: 'bar-top' }, button('Voltar', () => app.pop(), { cls: 'btn quiet', first: true }), h('h1', {}, 'Configurações')),
    h('div', { class: 'cols' },
      h('section', {}, h('h2', {}, 'Vídeo'), h('div', { class: 'opt' }, h('span', {}, 'Qualidade', inGame ? h('small', {}, 'Texturas e sombras mudam na próxima fase') : null), quality),
        range('Resolução', 'resolution', 0.5, 1, 0.05, pct, false), toggle('Resolução automática', 'autoResolution', 'Reduz a nitidez para manter 60 FPS'), toggle('Reduzir efeitos', 'reduceEffects', 'Menos balanço, brilho, partículas e granulado'),
        range('Campo de visão', 'fov', 60, 100, 1, (v) => `${v}°`), h('div', { class: 'opt' }, h('span', {}, 'Tela cheia', h('small', {}, 'Também impede Ctrl+W de fechar a aba')), full)),
      h('section', {}, h('h2', {}, 'Áudio'), range('Geral', 'volMaster', 0, 1, 0.05, pct), range('Efeitos', 'volSfx', 0, 1, 0.05, pct), range('Ambiente', 'volAmbience', 0, 1, 0.05, pct), range('Interface', 'volUi', 0, 1, 0.05, pct),
        h('h2', {}, 'Tela de jogo'), toggle('Minimapa', 'minimap'), toggle('Mostrar FPS', 'showFps'),
        inGame ? null : h('h2', {}, 'Progresso'), inGame ? null : h('div', { class: 'opt' }, h('span', {}, 'Apagar campanha, créditos e equipamentos'), h('button', { type: 'button', class: 'btn small danger', onclick: () => app.confirm({ title: 'Apagar todo o progresso?', text: 'Fases, créditos, equipamentos e melhorias voltam ao início. Não dá para desfazer.', yes: 'Apagar progresso', run: () => { app.commit(newSave()); app.toast('Progresso apagado'); app.menu(); } }) }, 'Apagar progresso'))),
      h('section', {}, h('h2', {}, 'Controles'), range('Sensibilidade', 'sensitivity', 0.1, 4, 0.05, (v) => v.toFixed(2).replace('.', ',')), toggle('Inverter eixo vertical', 'invertY'), h('dl', { class: 'keylist' }, ...keys.flatMap(([k, d]) => [h('dt', {}, k), h('dd', {}, d)])))));
  return { el, back: () => app.pop() };
}

interface KeyboardLock { lock?: (keys: string[]) => Promise<void>; unlock?: () => void }
async function toggleFullscreen(): Promise<void> {
  const kb = (navigator as Navigator & { keyboard?: KeyboardLock }).keyboard;
  try {
    if (document.fullscreenElement) { kb?.unlock?.(); await document.exitFullscreen(); return; }
    await document.documentElement.requestFullscreen();
    await kb?.lock?.(['KeyW', 'KeyR', 'KeyS', 'KeyD', 'KeyE', 'KeyQ', 'KeyF', 'Digit1', 'Digit2', 'Digit3', 'Digit4', 'KeyG']);
  } catch { /* o navegador recusou: segue em janela */ }
}
