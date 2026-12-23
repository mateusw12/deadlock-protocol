import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import { Input } from '../src/core/Input';
import { defaultSettings } from '../src/core/settings';

type Ask = (options?: PointerLockOptions) => Promise<void> | undefined;
let doc: EventTarget & { pointerLockElement: unknown; hidden: boolean };
let asks: (PointerLockOptions | undefined)[];
beforeEach(() => {
  doc = Object.assign(new EventTarget(), { pointerLockElement: null, hidden: false });
  asks = [];
  vi.stubGlobal('document', doc);
  vi.stubGlobal('window', new EventTarget());
});
afterEach(() => { vi.useRealTimers(); vi.unstubAllGlobals(); });

/** Entrada sobre um navegador de mentira; `ask` responde a cada pedido de captura. */
const setup = (ask: Ask = () => { grab(); return Promise.resolve(); }): Input => {
  canvas.requestPointerLock = (o) => { asks.push(o); return ask(o); };
  return new Input(canvas as unknown as HTMLElement, defaultSettings(), false);
};
const canvas: { requestPointerLock: Ask } = { requestPointerLock: () => undefined };
const later = (type: string): void => { queueMicrotask(() => doc.dispatchEvent(new Event(type))); };
const grab = (): void => { doc.pointerLockElement = canvas; later('pointerlockchange'); };
const refuse = (name: string): Promise<void> => { later('pointerlockerror'); return Promise.reject(new DOMException('', name)); };

const move = (t: number, x: number, y = 0): void => {
  const e = new Event('mousemove');
  Object.defineProperties(e, { timeStamp: { value: t }, movementX: { value: x }, movementY: { value: y } });
  doc.dispatchEvent(e);
};
/** Movimento horizontal somado na câmera, em pixels. */
const turned = (i: Input): number => -i.state.yaw / (0.0021 * defaultSettings().sensitivity);
const playing = async (): Promise<Input> => { const i = setup(); await i.lock(); i.enable(true); return i; };

it.each([30, 60, 144])('giro forte a %i quadros por segundo passa inteiro', async (fps) => {
  const i = await playing();
  move(1000, 1);
  // 40 px por ms durante 0,2 s, saindo do mouse parado.
  const n = Math.round(fps * 0.2), step = Math.round(40000 / fps);
  for (let k = 0; k < n; k++) move(2000 + k * 1000 / fps, step);
  expect(turned(i)).toBeCloseTo(1 + n * step, 6);
});

it('salto falso após a captura é barrado, mesmo que o mouse demore a mexer', async () => {
  const i = await playing();
  move(5000, 960); move(5016, 3, -700); move(5032, 5);
  expect(turned(i)).toBeCloseTo(5, 6);
  expect(i.state.pitch).toBe(0);
});

it('cada captura nova volta a filtrar', async () => {
  const i = await playing();
  move(1000, 1); move(3000, 900);
  doc.pointerLockElement = null;
  await i.lock();
  move(9000, -960); move(9200, 900);
  expect(turned(i)).toBeCloseTo(1801, 6);
});

it('movimento lento passa intacto desde o primeiro evento', async () => {
  const i = await playing();
  for (let k = 0; k < 50; k++) move(1000 + k * 7, 3);
  expect(turned(i)).toBeCloseTo(150, 6);
});

it('pede a entrada direta', async () => {
  await setup().lock();
  expect(asks).toEqual([{ unadjustedMovement: true }]);
});

it('sem suporte, cai para o pedido comum', async () => {
  await setup((o) => { if (o) return refuse('NotSupportedError'); grab(); return Promise.resolve(); }).lock();
  expect(asks).toEqual([{ unadjustedMovement: true }, undefined]);
});

it('recusa por outro motivo rejeita na hora, sem insistir', async () => {
  vi.useFakeTimers();
  await expect(setup(() => refuse('SecurityError')).lock()).rejects.toThrow();
  expect(asks).toHaveLength(1);
});

it('a recusa do segundo pedido também rejeita na hora', async () => {
  vi.useFakeTimers();
  await expect(setup((o) => refuse(o ? 'NotSupportedError' : 'NotAllowedError')).lock()).rejects.toThrow();
  expect(asks).toHaveLength(2);
});

it('navegador antigo, sem promessa, responde pelos eventos', async () => {
  vi.useFakeTimers();
  await setup(() => { grab(); return undefined; }).lock();
  doc.pointerLockElement = null;
  await expect(setup(() => { later('pointerlockerror'); return undefined; }).lock()).rejects.toThrow();
});
