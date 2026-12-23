import { describe, expect, it } from 'vitest';
import { RecoilSpring, TurnSway } from '../src/player/gunMotion';

const RATES = [30, 60, 144, 240];
/** Giro em rad ao longo do tempo: puxada rápida, parada e volta mais lenta, passando de π. */
const yawAt = (t: number): number => 3 + (t < 0.3 ? 1.2 * (1 - Math.cos((t / 0.3) * Math.PI)) / 2 : t < 0.6 ? 1.2 : 1.2 - 1.5 * (1 - Math.cos((Math.min(0.5, t - 0.6) / 0.5) * Math.PI)) / 2);
const wrap = (a: number): number => Math.atan2(Math.sin(a), Math.cos(a));

/** Valor em cada 1/30 s, instante comum a todas as taxas (interpolado quando o quadro não cai nele). */
function sample(hz: number, seconds: number, step: (dt: number, t: number) => number): number[] {
  const all = [0];
  for (let i = 1; i <= seconds * hz; i++) all.push(step(1 / hz, i / hz));
  return Array.from({ length: Math.floor(seconds * 30) }, (_, i) => { const f = (i * hz) / 30, n = Math.floor(f + 1e-9), u = f - n; return all[n]! + ((all[n + 1] ?? all[n]!) - all[n]!) * u; });
}
const peak = (a: number[]): number => Math.max(...a.map(Math.abs));
const gap = (a: number[], b: number[]): number => Math.max(...a.map((x, i) => Math.abs(x - b[i]!)));

describe('balanço do giro', () => {
  const run = (hz: number): number[] => { const s = new TurnSway(); s.update(0, yawAt(0), 0); return sample(hz, 1.4, (dt, t) => { s.update(dt, wrap(yawAt(t)), 0); return s.x; }); };
  it('é o mesmo em qualquer taxa', () => {
    const ref = run(60);
    expect(peak(ref)).toBeGreaterThan(2);
    for (const hz of RATES) expect(gap(run(hz), ref), `${hz} Hz`).toBeLessThan(peak(ref) * 0.1);
  });
  it('giro constante a 144 Hz sobe sem dente, mesmo com o mouse a 125 Hz', () => {
    for (const [mouse, slack] of [[1e6, 0], [125, 0.08]] as const) {
      const s = new TurnSway();
      let last = 0;
      s.update(0, 0, 0);
      for (let i = 1; i <= 144; i++) { s.update(1 / 144, 3 * Math.floor((i / 144) * mouse) / mouse, 0); expect(s.x).toBeGreaterThanOrEqual(last - slack); last = s.x; }
      expect(last).toBeCloseTo(3, 0);
    }
  });
  it('a 60 Hz continua a conta de antes', () => {
    const s = new TurnSway();
    let old = 0;
    s.update(0, 0, 0);
    for (let i = 1; i < 60; i++) { s.update(1 / 60, yawAt(i / 60) - 3, 0); const v = (yawAt(i / 60) - yawAt((i - 1) / 60)) * 60; old += (Math.max(-6, Math.min(6, v)) - old) * (1 - Math.exp(-10 / 60)); expect(s.x).toBeCloseTo(old, 6); }
  });
  it('renascer não conta como giro, e pausado nada anda', () => {
    const s = new TurnSway();
    s.update(1 / 60, 2.5, 0.1);
    s.rebase();
    s.update(1 / 60, -1, 0); s.update(1 / 60, -1, 0);
    expect([s.x, s.y]).toEqual([0, 0]);
    s.update(0, 1, 1); s.update(1 / 60, 1, 1);
    expect([s.x, s.y]).toEqual([0, 0]);
  });
});

describe('mola do recuo', () => {
  /** Rajada a 10 tiros por segundo durante meio segundo. */
  const run = (hz: number): number[] => { const s = new RecoilSpring(); s.v = 3; return sample(hz, 1.2, (dt, t) => { s.update(dt); const shots = Math.floor(t * 10 + 1e-6) - Math.floor((t - dt) * 10 + 1e-6); if (t < 0.55) s.v += 3 * shots; return s.x; }); };
  it('a 60 Hz é o passo de antes', () => {
    const s = new RecoilSpring();
    let x = 0, v = 3;
    s.v = 3;
    for (let i = 0; i < 60; i++) { s.update(1 / 60); v += (-190 * x - 19 * v) / 60; x += v / 60; expect(s.x).toBeCloseTo(x, 9); expect(s.v).toBeCloseTo(v, 9); }
  });
  it('é a mesma em qualquer taxa e não diverge num quadro longo', () => {
    const one = (hz: number): number[] => { const s = new RecoilSpring(); s.v = 3; return sample(hz, 0.8, (dt) => { s.update(dt); return s.x; }); };
    const ref = one(60);
    for (const hz of [30, 120, 240]) expect(gap(one(hz), ref), `${hz} Hz`).toBeLessThan(1e-9);
    for (const hz of RATES) expect(gap(run(hz), run(60)), `rajada a ${hz} Hz`).toBeLessThan(peak(run(60)) * 0.12);
    const s = new RecoilSpring();
    s.v = 3; s.update(0.25);
    expect(Math.abs(s.x)).toBeLessThan(0.05);
    const held = s.x; s.update(0);
    expect(s.x).toBeCloseTo(held, 12);
  });
});
