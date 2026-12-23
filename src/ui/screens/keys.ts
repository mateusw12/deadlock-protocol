import { ACTIONS, allowed, bind, codeName, defaultKeys, readLayout, type Action } from '../../core/keys';
import { h } from '../dom';
import type { Host, ScreenDef } from '../host';
import { button } from '../parts';

/** Nome de cada ação na tela, com explicação quando o nome não basta. */
const LABEL: Record<Action, readonly [string, string?]> = {
  forward: ['Andar para a frente'], back: ['Andar para trás'], left: ['Andar para a esquerda'], right: ['Andar para a direita'],
  sprint: ['Correr'], crouch: ['Agachar', 'Enquanto segura'], crouchToggle: ['Agachar fixo', 'Um toque liga, outro desliga'], jump: ['Pular'],
  fire: ['Disparar', 'Com a faca, corta; com a granada, arremessa longe'], aim: ['Mirar', 'Com a faca, estoca; com a granada, arremessa perto'], reload: ['Recarregar'], inspect: ['Examinar a faca'], interact: ['Interagir'],
  primary: ['Arma principal'], secondary: ['Arma secundária'], knife: ['Faca'], grenade: ['Granada', 'De novo, troca o tipo'], quick: ['Arremesso direto', 'Sem sacar a granada'], last: ['Último equipamento'], scores: ['Placar', 'Só na Partida Livre'],
};
const GROUPS: readonly (readonly [string, readonly Action[]])[] = [
  ['Movimento', ACTIONS.slice(0, ACTIONS.indexOf('fire'))],
  ['Combate', ACTIONS.slice(ACTIONS.indexOf('fire'), ACTIONS.indexOf('primary'))],
  ['Equipamento', ACTIONS.slice(ACTIONS.indexOf('primary'))],
];
const SLOTS = [0, 1] as const;

/** Escolha das teclas. `changed` avisa a tela de baixo. */
export function keysScreen(app: Host, changed: () => void): ScreenDef {
  const caps = new Map<string, HTMLButtonElement>();
  const say = h('p', { class: 'keys-say', role: 'status' });
  /** Encerra a captura em andamento. */
  let stop: (() => void) | null = null;
  const HINT = 'Escolha um campo e aperte a tecla nova. A roda do mouse sempre troca de arma e Esc sempre pausa.';

  const paint = (): void => {
    for (const a of ACTIONS) {
      const pair = app.settings.keys[a], none = !pair[0] && !pair[1];
      for (const s of SLOTS) {
        const b = caps.get(a + s)!, code = pair[s], name = code ? codeName(code) : none && s === 0 ? 'Sem tecla' : '–';
        b.textContent = name;
        b.className = `cap${code ? '' : none && s === 0 ? ' none' : ' empty'}`;
        b.setAttribute('aria-label', `${LABEL[a][0]}, ${s ? 'alternativa' : 'principal'}: ${code ? name : 'sem tecla'}`);
      }
    }
  };
  const put = (a: Action, s: 0 | 1, code: string | null): void => {
    const { keys, from } = bind(app.settings.keys, a, s, code);
    app.setSettings({ keys });
    paint();
    say.textContent = from ? `${codeName(code!)} saiu de "${LABEL[from][0]}" e agora é "${LABEL[a][0]}".` : code ? `"${LABEL[a][0]}" agora usa ${codeName(code)}.` : `"${LABEL[a][0]}" ficou sem essa tecla.`;
  };

  const listen = (a: Action, s: 0 | 1): void => {
    stop?.();
    const b = caps.get(a + s)!, off = new AbortController(), on = { capture: true, signal: off.signal } as const;
    b.textContent = 'Aperte a tecla';
    b.className = 'cap wait';
    say.textContent = `Tecla para "${LABEL[a][0]}". Esc cancela, Delete limpa.`;
    const end = (): void => { off.abort(); stop = null; paint(); };
    stop = end;
    const eat = (e: Event): void => { e.preventDefault(); e.stopImmediatePropagation(); };
    // O soltar da tecla ou do botão escolhido não pode clicar no campo de novo.
    const eatRelease = (up: 'keyup' | 'mouseup', ...after: string[]): void => {
      const once = new AbortController(), o = { capture: true, signal: once.signal };
      for (const t of after) window.addEventListener(t, eat, o);
      window.addEventListener(up, (e) => { eat(e); setTimeout(() => once.abort(), 20); }, o);
    };
    window.addEventListener('keydown', (e) => {
      eat(e);
      if (e.repeat) return;
      if (e.code === 'Escape') { end(); say.textContent = HINT; return; }
      if (e.code !== 'Delete' && !allowed(e.code)) { say.textContent = `${e.key} é do navegador ou do sistema. Escolha outra.`; return; }
      eatRelease('keyup');
      end();
      put(a, s, e.code === 'Delete' ? null : e.code);
    }, on);
    window.addEventListener('mousedown', (e) => {
      // O botão esquerdo só vale para disparar; nas outras ações, clicar fora cancela.
      if (e.button === 0 && a !== 'fire') { end(); say.textContent = HINT; return; }
      eat(e);
      if (!allowed(`Mouse${e.button}`)) return;
      eatRelease('mouseup', 'click', 'auxclick', 'contextmenu');
      end();
      put(a, s, `Mouse${e.button}`);
    }, on);
    window.addEventListener('blur', end, on);
  };

  const row = (a: Action): HTMLElement => {
    const [name, note] = LABEL[a];
    return h('div', { class: 'opt key-row' }, h('span', {}, name, note ? h('small', {}, note) : null),
      ...SLOTS.map((s) => { const b = h('button', { type: 'button', class: 'cap', onclick: () => listen(a, s) }); caps.set(a + s, b); return b; }));
  };
  const reset = (): void => app.confirm({ title: 'Voltar às teclas padrão?', text: 'As suas escolhas de teclado e mouse serão trocadas pelas originais.', yes: 'Restaurar', run: () => { app.setSettings({ keys: defaultKeys() }); paint(); say.textContent = 'Teclas padrão restauradas.'; } });
  const el = h('main', { class: 'screen settings keys-screen' },
    h('header', { class: 'bar-top' }, button('Voltar', () => app.pop(), { cls: 'btn quiet', first: true }), h('h1', {}, 'Teclas'), button('Restaurar padrão', reset, { cls: 'btn small' })),
    say, h('div', { class: 'cols' }, ...GROUPS.map(([title, actions]) => h('section', {}, h('h2', {}, title), ...actions.map(row)))));
  say.textContent = HINT;
  paint();
  void readLayout().then(() => { if (!stop) paint(); });
  return { el, back: () => app.pop(), leave: () => { stop?.(); changed(); } };
}
