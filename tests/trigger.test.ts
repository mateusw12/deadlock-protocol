import { beforeAll, describe, expect, it, vi } from 'vitest';
import { PIN_TIME, THROW_TIME } from '../src/combat/grenades';
import { WeaponState } from '../src/combat/weapon';
import { Input } from '../src/core/Input';
import { initPhysics } from '../src/core/physics';
import { FIXED_DT } from '../src/core/Simulation';
import { defaultKeys } from '../src/core/keys';
import type { Settings } from '../src/core/settings';
import { computeStats } from '../src/data/stats';
import { WEAPONS, type WeaponId } from '../src/data/weapons';
import { Arena } from './helpers/arena';

const base = computeStats({});
const gun = (id: WeaponId): WeaponState => new WeaponState(WEAPONS[id], base);
/** Avança `steps` passos e conta cada resposta da arma. */
const play = (w: WeaponState, steps: number, held = false): Record<string, number> => {
  const n: Record<string, number> = { fire: 0, dry: 0, spin: 0 };
  for (let i = 0; i < steps; i++) { w.update(FIXED_DT); const r = w.trigger(held); if (r !== 'none') n[r]!++; }
  return n;
};
/** Clique inteiro entre dois passos: nenhum passo vê o botão apertado. */
const click = (a: Arena): void => { a.input.fireTap = true; };
const shots = (a: Arena): number => a.of('playerShot').length;
/** Passos de espera entre dois tiros. */
const gap = (w: WeaponState): number => Math.round(60 / w.def.fireRate / FIXED_DT);

describe('gatilho', () => {
  it('clique mais curto que um passo dispara uma vez', () => {
    for (const id of ['pistol', 'smg', 'carbine', 'pump'] as const) { const w = gun(id); w.press(); expect(play(w, 120).fire, id).toBe(1); }
  });
  it('clique no fim da cadência sai assim que ela permite, uma vez só', () => {
    for (const id of ['pistol', 'pump'] as const) {
      const w = gun(id), wait = gap(w);
      expect(play(w, 1, true).fire).toBe(1);
      expect(play(w, wait - 5).fire).toBe(0);
      expect(play(w, 2, true).fire).toBe(0);
      expect(play(w, 4).fire, id).toBe(1);
      expect(play(w, 200).fire, id).toBe(0);
    }
  });
  it('clique velho vence, solto ou ainda segurado', () => {
    for (const held of [false, true]) {
      const w = gun('pump');
      play(w, 1, true); play(w, 5);
      expect(play(w, 1, true).fire).toBe(0);
      expect(play(w, 200, held).fire).toBe(0);
    }
  });
  it('segurar a semiautomática dá um tiro, mesmo apertada durante a cadência', () => {
    const w = gun('pistol');
    expect(play(w, 120, true).fire).toBe(1);
    play(w, 1); play(w, 1, true); play(w, gap(w) - 4);
    expect(play(w, 120, true).fire).toBe(1);
  });
  it('clicar rápido demais não passa da cadência', () => {
    const w = gun('pistol');
    let n = 0;
    for (let i = 0; i < 120; i++) { w.update(FIXED_DT); if (i % 2) w.press(); if (w.trigger(false) === 'fire') n++; }
    expect(n).toBeGreaterThanOrEqual(11);
    expect(n).toBeLessThanOrEqual(12);
  });
  it('automática mantém a cadência da ficha e não solta tiro extra', () => {
    for (const id of ['smg', 'carbine'] as const) {
      const w = gun(id);
      w.press();
      const n = play(w, 120, true).fire!, ideal = (WEAPONS[id].fireRate / 60) * 2;
      expect(Math.abs(n - ideal), id).toBeLessThanOrEqual(1);
      expect(play(w, 60).fire, id).toBe(0);
    }
  });
  it('guardar a arma, recarregar ou esquecer descarta o clique', () => {
    const drops: ((w: WeaponState) => void)[] = [(w) => w.holster(), (w) => w.forget(), (w) => { expect(w.startReload()).toBe(true); w.cancelReload(); }];
    for (const drop of drops) {
      const w = gun('pistol');
      play(w, 1, true); play(w, gap(w) - 3); w.press(); w.trigger(false); drop(w);
      expect(play(w, 60).fire).toBe(0);
    }
  });
  it('arma vazia acusa uma vez por clique', () => {
    const w = gun('smg');
    w.ammo = w.reserve = 0;
    w.press();
    expect(play(w, 30).dry).toBe(1);
    w.press();
    expect(play(w, 30, true).dry).toBe(1);
  });
  it('canos frios: o toque só gira; já girando, o clique na cadência sai', () => {
    const w = gun('minigun');
    w.press();
    expect(play(w, 60)).toEqual({ fire: 0, dry: 0, spin: 1 });
    while (play(w, 1, true).fire === 0);
    w.trigger(false); w.press();
    expect(play(w, 60)).toEqual({ fire: 1, dry: 0, spin: 0 });
  });
  it('clique curto interrompe a recarga por cartucho; antes do primeiro, vale se for no fim', () => {
    const w = gun('pump');
    w.ammo = 3; w.startReload(); play(w, 5); w.press();
    expect([play(w, 1).fire, w.reloading, w.ammo]).toEqual([1, 0, 2]);
    const v = gun('pump');
    v.ammo = 0; v.startReload();
    play(v, Math.round(WEAPONS.pump.reloadTime / FIXED_DT) - 3); v.press();
    expect([play(v, 6).fire, v.reloading, v.ammo]).toEqual([1, 0, 0]);
  });
});

describe('clique na simulação', () => {
  beforeAll(initPhysics);
  /** Pistola na mão, já fora do saque. */
  const armed = (): Arena => { const a = new Arena([]); a.run(0.5); return a; };
  it('dispara uma vez e é consumido', () => {
    const a = armed();
    click(a); a.run(1);
    expect([shots(a), a.input.fireTap]).toEqual([1, false]);
  });
  it('botão ainda apertado conta como o mesmo clique', () => {
    const a = armed();
    click(a); a.input.fire = true; a.run(1);
    expect(shots(a)).toBe(1);
  });
  it('trocar de arma e recarregar descartam o clique guardado', () => {
    for (const change of [(a: Arena) => { a.input.slot = 3; }, (a: Arena) => { a.input.slot = 4; }, (a: Arena) => { a.input.reload = true; }]) {
      const a = new Arena([], { grenades: { frag: 1, smoke: 0, flash: 0 } });
      a.run(0.5); click(a); a.run(FIXED_DT * 6); click(a); a.run(FIXED_DT); change(a); a.run(FIXED_DT);
      a.input.slot = 2; a.run(3);
      expect(shots(a)).toBe(1);
      expect(a.of('swing')).toHaveLength(0);
      expect(a.of('grenadePin')).toHaveLength(0);
    }
  });
  it('clique no fim do saque vale; no começo, vence', () => {
    for (const [early, n] of [[false, 1], [true, 0]] as const) {
      const a = armed();
      a.input.slot = 3; a.run(0.6); a.input.slot = 2; a.run(FIXED_DT);
      if (!early) a.run(2, () => a.sim.player.switching < 0.05);
      click(a); a.run(1);
      expect(shots(a)).toBe(n);
    }
  });
  it('escudo levantado descarta', () => {
    const a = new Arena([], { shield: true });
    a.input.aim = true; a.run(0.6); click(a); a.run(0.1); a.input.aim = false; a.run(1);
    expect(shots(a)).toBe(0);
  });
  it('caído, o clique não espera o renascimento', () => {
    const a = armed(), p = a.sim.player;
    click(a); a.run(FIXED_DT * 6); click(a); a.run(FIXED_DT);
    p.fall(); p.respawn({ x: 0, y: 0, z: 0 }, 0); a.run(1);
    expect(shots(a)).toBe(1);
  });
  it('faca: toque curto corta ou estoca uma vez', () => {
    for (const tap of ['fireTap', 'aimTap'] as const) {
      const a = armed().draw();
      a.input[tap] = true; a.run(1.5);
      expect(a.of('swing').map((e) => e.kind)).toEqual([tap === 'fireTap' ? 'slash' : 'stab']);
    }
  });
  it('granada: toque curto puxa o pino e arremessa', () => {
    for (const tap of ['fireTap', 'aimTap'] as const) {
      const a = new Arena([], { grenades: { frag: 2, smoke: 0, flash: 0 } });
      a.input.slot = 4; a.run(0.6);
      a.input[tap] = true; a.run(PIN_TIME + THROW_TIME + 0.2);
      expect(a.of('grenadeThrow').map((e) => e.how)).toEqual([tap === 'fireTap' ? 'long' : 'short']);
    }
  });
});

describe('clique no mouse', () => {
  it('apertar e soltar antes do passo deixa o toque marcado; perder o foco o apaga', () => {
    const doc = new EventTarget(), win = new EventTarget();
    vi.stubGlobal('document', doc); vi.stubGlobal('window', win);
    try {
      const input = new Input({} as HTMLElement, { keys: defaultKeys() } as Settings, true);
      input.active = true;
      const tap = (button: number): void => { for (const type of ['mousedown', 'mouseup']) doc.dispatchEvent(Object.assign(new Event(type), { button })); };
      tap(0); tap(2);
      expect(input.state).toMatchObject({ fire: false, fireTap: true, aim: false, aimTap: true });
      win.dispatchEvent(new Event('blur'));
      expect(input.state).toMatchObject({ fireTap: false, aimTap: false });
    } finally { vi.unstubAllGlobals(); }
  });
});
