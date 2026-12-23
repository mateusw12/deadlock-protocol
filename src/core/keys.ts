/** Ações que o jogador pode ligar a qualquer tecla ou botão do mouse. */
export const ACTIONS = [
  'forward', 'back', 'left', 'right', 'sprint', 'crouch', 'crouchToggle', 'jump',
  'fire', 'aim', 'reload', 'inspect', 'interact',
  'primary', 'secondary', 'knife', 'grenade', 'quick', 'last', 'buy', 'scores',
] as const;
export type Action = (typeof ACTIONS)[number];
/** Tecla principal e alternativa: `KeyboardEvent.code`, ou `Mouse0` a `Mouse4`. */
export type Pair = readonly [string | null, string | null];
export type Bindings = Readonly<Record<Action, Pair>>;

const DEFAULTS: Bindings = {
  forward: ['KeyW', 'ArrowUp'], back: ['KeyS', 'ArrowDown'], left: ['KeyA', 'ArrowLeft'], right: ['KeyD', 'ArrowRight'],
  sprint: ['ShiftLeft', 'ShiftRight'], crouch: ['ControlLeft', 'ControlRight'], crouchToggle: ['KeyC', null], jump: ['Space', null],
  fire: ['Mouse0', null], aim: ['Mouse2', null], reload: ['KeyR', null], inspect: ['KeyF', null], interact: ['KeyE', null],
  primary: ['Digit1', null], secondary: ['Digit2', null], knife: ['Digit3', null], grenade: ['Digit4', null], quick: ['KeyG', null], last: ['KeyQ', null], buy: ['KeyB', null], scores: ['Tab', null],
};
export const defaultKeys = (): Bindings => ({ ...DEFAULTS });

/** Teclas do jogo ou do navegador, que não podem mudar de função. */
const RESERVED = new Set(['Escape', 'F5', 'F11', 'F12', 'MetaLeft', 'MetaRight', 'ContextMenu', 'Unidentified', '']);
export const allowed = (code: string): boolean => !RESERVED.has(code) && (!code.startsWith('Mouse') || /^Mouse[0-4]$/.test(code));

export const actionOf = (b: Bindings, code: string): Action | null => ACTIONS.find((a) => b[a].includes(code)) ?? null;

/** Liga `code` à ação (nulo limpa). Cada tecla tem uma função só: `from` é a ação que a perdeu. */
export function bind(b: Bindings, action: Action, slot: 0 | 1, code: string | null): { keys: Bindings; from: Action | null } {
  if (code !== null && !allowed(code)) return { keys: b, from: null };
  const from = code === null ? null : actionOf(b, code), keys: Record<Action, Pair> = { ...b };
  if (from) keys[from] = [keys[from][0] === code ? null : keys[from][0], keys[from][1] === code ? null : keys[from][1]];
  keys[action] = slot === 0 ? [code, keys[action][1]] : [keys[action][0], code];
  return { keys, from: from === action ? null : from };
}

/** Aceita qualquer coisa guardada: ação ausente ou inválida volta ao padrão, e tecla repetida fica só na primeira. */
export function parseKeys(raw: unknown): Bindings {
  const d = (typeof raw === 'object' && raw !== null ? raw : {}) as Record<string, unknown>, out = {} as Record<Action, Pair>, used = new Set<string>();
  const saved = (a: Action): unknown[] | null => { const p = d[a]; return Array.isArray(p) && p.length === 2 && p.every((c) => c === null || (typeof c === 'string' && allowed(c))) ? p : null; };
  const take = (c: unknown): string | null => { if (typeof c !== 'string' || used.has(c)) return null; used.add(c); return c; };
  // As escolhas do jogador têm prioridade sobre os padrões que completam o que falta.
  for (const a of ACTIONS) { const p = saved(a); if (p) out[a] = [take(p[0]), take(p[1])]; }
  for (const a of ACTIONS) out[a] ??= [take(DEFAULTS[a][0]), take(DEFAULTS[a][1])];
  return out;
}

const NAMES: Record<string, string> = {
  Space: 'Espaço', ShiftLeft: 'Shift', ShiftRight: 'Shift direito', ControlLeft: 'Ctrl', ControlRight: 'Ctrl direito', AltLeft: 'Alt', AltRight: 'Alt Gr', Tab: 'Tab', CapsLock: 'Caps Lock',
  Enter: 'Enter', Backspace: 'Backspace', Delete: 'Delete', Insert: 'Insert', Home: 'Home', End: 'End', PageUp: 'Page Up', PageDown: 'Page Down', ArrowUp: '↑', ArrowDown: '↓', ArrowLeft: '←', ArrowRight: '→',
  NumpadAdd: 'Num +', NumpadSubtract: 'Num -', NumpadMultiply: 'Num *', NumpadDivide: 'Num /', NumpadDecimal: 'Num ,', NumpadComma: 'Num .', NumpadEnter: 'Num Enter',
  Minus: '-', Equal: '=', BracketLeft: '[', BracketRight: ']', Backslash: '\\', IntlBackslash: '\\', IntlRo: '/', Semicolon: ';', Quote: "'", Backquote: '`', Comma: ',', Period: '.', Slash: '/',
  Mouse0: 'Botão esquerdo', Mouse1: 'Botão do meio', Mouse2: 'Botão direito', Mouse3: 'Mouse 4', Mouse4: 'Mouse 5',
};
/** Letras do teclado de verdade (ABNT, AZERTY), quando o navegador informa. */
let layout: ReadonlyMap<string, string> | null = null;
interface LayoutApi { getLayoutMap?: () => Promise<ReadonlyMap<string, string>> }
export async function readLayout(): Promise<void> {
  try { layout = (await (navigator as Navigator & { keyboard?: LayoutApi }).keyboard?.getLayoutMap?.()) ?? null; } catch { /* sem permissão: valem os nomes padrão */ }
}

export function codeName(code: string): string {
  const real = layout?.get(code)?.trim();
  if (real) return real.toUpperCase();
  return NAMES[code] ?? code.replace(/^(Key|Digit)/, '').replace(/^Numpad/, 'Num ');
}
/** Primeira tecla da ação, para os avisos na tela. */
export const keyName = (b: Bindings, a: Action): string => { const c = b[a][0] ?? b[a][1]; return c ? codeName(c) : 'sem tecla'; };
/** As quatro direções: "WASD" ou "↑ ← ↓ →". */
export function moveName(b: Bindings): string {
  const all = (['forward', 'left', 'back', 'right'] as const).map((a) => keyName(b, a));
  return all.join(all.every((n) => /^[A-Z]$/.test(n)) ? '' : ' ');
}
