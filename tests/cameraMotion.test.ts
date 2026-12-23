import { describe, expect, it } from 'vitest';
import { CameraMotion, STILL, type Walker } from '../src/player/CameraMotion';

const go = (x: number, z: number, more: Partial<Walker> = {}): Walker => ({ ...STILL, vel: { x, z }, ...more });
const WALK = go(0, -4.4), RUN = go(0, -6.5, { sprinting: true }), RIGHT = go(4.4, 0);
const DEG = 180 / Math.PI;
/** Roda `seconds` a `hz` e devolve os extremos do trecho. */
const run = (m: CameraMotion, seconds: number, p: Walker, reduce = false, hz = 60): { up: number; low: number; side: number; roll: number } => {
  const r = { up: -1, low: 1, side: 0, roll: 0 };
  for (let i = 0; i < Math.round(seconds * hz); i++) {
    m.update(1 / hz, p, reduce);
    r.up = Math.max(r.up, m.y); r.low = Math.min(r.low, m.y);
    r.side = Math.max(r.side, Math.hypot(m.x, m.z)); r.roll = Math.max(r.roll, Math.abs(m.roll) * DEG);
  }
  return r;
};
const after = (seconds: number, p: Walker, reduce = false): CameraMotion => { const m = new CameraMotion(); run(m, seconds, p, reduce); return m; };
const fall = (speed: number, aim = 0, reduce = false): number => { const m = new CameraMotion(); m.land(speed, aim); return -run(m, 1, STILL, reduce, 240).low; };
const still = (m: CameraMotion, tol: number): void => { for (const n of [m.x, m.y, m.z, m.roll]) expect(Math.abs(n)).toBeLessThan(tol); };

describe('balanço da câmera', () => {
  it('dá o mesmo a 30, 60 e 144 quadros por segundo', () => {
    const at = (hz: number): number[] => {
      const m = new CameraMotion(), out: number[] = [];
      // Diagonal, queda no meio e parada; amostras a cada 1/6 s, que cai em quadro inteiro nas três taxas.
      for (let i = 0; i < 18; i++) {
        if (i === 9) m.land(9, 0);
        run(m, 1 / 6, i < 12 ? go(3, -3.2) : STILL, false, hz);
        out.push(m.x, m.y, m.z, m.roll);
      }
      return out;
    };
    const ref = at(60);
    for (const hz of [30, 144]) at(hz).forEach((n, i) => expect(Math.abs(n - ref[i])).toBeLessThan(2e-4));
  });
  it('um passo por pisada, com o ponto baixo na pisada', () => {
    for (const [p, stride] of [[WALK, 1.9], [RUN, 2.5]] as const) {
      const m = after(1, p), speed = Math.hypot(p.vel.x, p.vel.z), hz = 240;
      let lows = 0, a = m.y, b = m.y;
      for (let i = 0; i < 10 * hz; i++) { m.update(1 / hz, p, false); if (b < a && b < m.y) lows++; a = b; b = m.y; }
      expect(Math.abs(lows - 10 * speed / stride)).toBeLessThanOrEqual(1);
      // Som de passo a contratempo: a câmera vai até ele sem voltar atrás nem saltar.
      for (let i = 0; i < 12; i++) { m.step(); const y = m.y; m.update(1 / hz, p, false); expect(Math.abs(m.y - y)).toBeLessThan(0.002); run(m, stride / speed - 1 / hz, p, false, hz); }
      const foot = m.y;
      expect(foot).toBeLessThan(run(m, stride / speed, p, false, hz).low + 0.001);
    }
  });
  it('correr balança mais que andar, dentro do limite', () => {
    const walk = run(after(2, WALK), 3, WALK), sprint = run(after(2, RUN), 3, RUN);
    expect(walk.up).toBeGreaterThan(0.005);
    expect(sprint.up).toBeGreaterThan(walk.up * 1.3);
    expect(sprint.side).toBeGreaterThan(walk.side * 1.3);
    // Arremessado por explosão ou com queda junto, nada passa do limite.
    const m = new CameraMotion(), shove = go(30, -30);
    for (let i = 0; i < 6; i++) {
      m.land(40, 0);
      const r = run(m, 0.15, shove);
      expect(r.up).toBeLessThan(0.0111); expect(r.low).toBeGreaterThan(-0.0761); expect(r.side).toBeLessThan(0.0081); expect(r.roll).toBeLessThan(0.8);
    }
  });
  it('mirando quase some', () => {
    const hip = run(after(2, WALK), 2, WALK), aim = { ...WALK, aim: 1 }, sight = run(after(2, aim), 2, aim);
    expect(sight.up).toBeLessThan(hip.up * 0.1);
    expect(run(after(2, RIGHT), 1, { ...RIGHT, aim: 1 }).roll).toBeLessThan(0.7);
    expect(Math.abs(after(2, { ...RIGHT, aim: 1 }).roll)).toBeLessThan(Math.abs(after(2, RIGHT).roll) * 0.35);
  });
  it('parado volta a zero, no ar o balanço some, e pausado nada anda', () => {
    const m = after(2, go(4, -4)); run(m, 1.5, STILL); still(m, 1e-5);
    const air = after(2, RUN); run(air, 1.5, { ...RUN, grounded: false }); still(air, 1e-5);
    const held = after(0.7, go(4, -4)); held.land(9, 0);
    const was = JSON.stringify(held);
    for (let i = 0; i < 50; i++) held.update(0, RUN, false);
    expect(JSON.stringify(held)).toBe(was);
  });
  it('com a simulação a 60 e a tela a 144, a inclinação anda em todo quadro', () => {
    const m = new CameraMotion();
    let last = 0, vx = 0, acc = 0;
    for (let i = 0; i < 40; i++) {
      for (acc += 1 / 144; acc >= 1 / 60; acc -= 1 / 60) vx += (4.4 - vx) * 0.2;
      m.update(1 / 144, go(vx, 0), false);
      if (i > 3) { expect(last - m.roll).toBeGreaterThan(0); expect((last - m.roll) * DEG).toBeLessThan(0.03); }
      last = m.roll;
    }
  });
  it('entra e sai sem salto', () => {
    const m = new CameraMotion();
    for (const p of [RUN, STILL, RIGHT, go(-4.4, 0), { ...RUN, grounded: false }, WALK]) for (let i = 0; i < 40; i++) {
      const { x, y, z, roll } = m; m.update(1 / 60, p, false);
      expect(Math.hypot(m.x - x, m.y - y, m.z - z)).toBeLessThan(0.004);
      expect(Math.abs(m.roll - roll) * DEG).toBeLessThan(0.15);
    }
  });
});

describe('inclinação', () => {
  it('vai para o lado do movimento em relação ao olhar', () => {
    expect(after(1, RIGHT).roll * DEG).toBeCloseTo(-0.6, 1);
    expect(after(1, go(-4.4, 0)).roll * DEG).toBeCloseTo(0.6, 1);
    expect(Math.abs(after(1, WALK).roll)).toBeLessThan(1e-6);
    // De costas para -Z, a direita do mundo é a esquerda do jogador; o desvio lateral gira junto.
    expect(after(1, { ...RIGHT, yaw: Math.PI }).roll).toBeGreaterThan(0.009);
    expect(Math.abs(after(1.1, go(-4.4, 0, { yaw: Math.PI / 2 })).x)).toBeLessThan(1e-9);
  });
});

describe('queda', () => {
  it('afunda conforme a velocidade: pouco no pulo, claro na queda alta, com teto', () => {
    expect(fall(5.5)).toBeCloseTo(0.0175, 3);
    expect(fall(11)).toBeCloseTo(0.056, 3);
    expect(fall(60)).toBeCloseTo(0.065, 3);
    expect(fall(11, 1)).toBeCloseTo(0.028, 3);
    const m = new CameraMotion(); m.land(11, 0); run(m, 0.5, STILL);
    expect(m.y).toBeGreaterThan(-0.003);
  });
});

describe('efeitos reduzidos e renascer', () => {
  it('reduzir corta tudo a menos de um quinto', () => {
    const full = run(after(2, go(4, -4)), 2, go(4, -4)), soft = run(after(2, go(4, -4), true), 2, go(4, -4), true);
    for (const k of ['up', 'side', 'roll'] as const) { expect(soft[k]).toBeLessThan(full[k] * 0.2); expect(soft[k]).toBeGreaterThan(0); }
    expect(fall(11, 0, true)).toBeLessThan(0.01);
  });
  it('renascer apaga tudo, sem resto da vida anterior', () => {
    const m = after(1.3, go(4, -4)); m.land(12, 0); m.step(); run(m, 0.05, RUN);
    m.clear();
    still(m, 1e-12);
    expect(JSON.stringify(m)).toBe(JSON.stringify(new CameraMotion()));
  });
});
