import { beforeAll, describe, expect, it } from 'vitest';
import { emptyInput } from '../src/core/events';
import { initPhysics } from '../src/core/physics';
import { FIXED_DT, Simulation } from '../src/core/Simulation';
import { computeStats } from '../src/data/stats';
import { getLevel } from '../src/levels';
import type { LevelBuilder } from '../src/levels/builder';
import type { Player } from '../src/player/Player';
import { Arena } from './helpers/arena';

beforeAll(initPhysics);

/** Altura do olho acima dos pés sem atraso nenhum: topo do corpo menos 14 cm. */
const lag = (p: Player): number => p.eyeY - (p.pos.y + p.height - 0.14);
const EDGE = -3;
const TREADS = 14, RISE = 0.19, RUN = 0.32;
const block = (h: number) => (b: LevelBuilder): void => { b.block(-3, 0, -14, 3, h, EDGE, 'concrete'); };
/** Escada de degraus de verdade, sem a rampa invisível das fases. */
const treads = (b: LevelBuilder): void => {
  for (let i = 0; i < TREADS; i++) b.block(-2, 0, EDGE - (i + 1) * RUN, 2, (i + 1) * RISE, EDGE - i * RUN, 'concrete');
  b.block(-2, 0, -14, 2, TREADS * RISE, EDGE - TREADS * RUN, 'concrete');
};
/** Jogador correndo: para -Z a partir do chão, ou para +Z a partir do alto. */
const runner = (build: (b: LevelBuilder) => void, top = 0): Arena => {
  const a = new Arena([], {}, build);
  if (top) { Object.assign(a.sim.player.pos, { x: 0, y: top + 0.02, z: -9 }); a.input.yaw = Math.PI; }
  a.run(0.3);
  a.input.forward = 1; a.input.sprint = true;
  return a;
};
interface Track { feet: number; eye: number; low: number; high: number }
/** Maior variação por passo dos pés e do olho, e os extremos do atraso. */
const track = (p: Player, step: () => void, seconds: number, each: () => void = () => undefined): Track => {
  const t: Track = { feet: 0, eye: 0, low: 0, high: 0 };
  for (let i = 0; i < Math.round(seconds / FIXED_DT); i++) {
    const y = p.pos.y, e = p.eyeY;
    step();
    t.feet = Math.max(t.feet, Math.abs(p.pos.y - y)); t.eye = Math.max(t.eye, Math.abs(p.eyeY - e));
    t.low = Math.min(t.low, lag(p)); t.high = Math.max(t.high, lag(p));
    each();
  }
  return t;
};
const follow = (a: Arena, seconds: number, each?: () => void): Track => track(a.sim.player, () => { a.run(FIXED_DT); }, seconds, each);

describe('câmera nos degraus', () => {
  it.each([['subir', 0], ['descer', 0.34]])('degrau único ao %s: os pés saltam, o olho desliza e o atraso some', (_, top) => {
    let feet = 0, eye = 0;
    // O tamanho do salto depende de onde o passo encontra a quina: várias partidas.
    for (let i = 0; i < 8; i++) {
      const a = runner(block(0.34), top), p = a.sim.player;
      p.pos.z += i * 0.02;
      const t = follow(a, 1.6);
      expect(Math.abs(p.pos.y - (top ? 0 : 0.34))).toBeLessThan(0.03);
      expect(Math.abs(lag(p))).toBeLessThan(0.005);
      feet = Math.max(feet, t.feet); eye = Math.max(eye, t.eye);
    }
    expect(feet).toBeGreaterThan(0.18);
    expect(eye).toBeLessThan(0.07);
  });

  it('o atraso some em até 0,2 s depois do degrau', () => {
    const a = runner(block(0.34), 0.34), p = a.sim.player;
    expect(a.run(2, () => lag(p) > 0.15)).toBe(true);
    a.run(0.2);
    expect(Math.abs(lag(p))).toBeLessThan(0.02);
  });

  it('escada acima correndo, o olho sobe em linha quase contínua e o atraso não acumula', () => {
    const a = runner(treads), p = a.sim.player, ups: number[] = [];
    let e = p.eyeY;
    const t = follow(a, 1.8, () => { if (p.pos.y > 0.6 && p.pos.y < 2.2) ups.push(p.eyeY - e); e = p.eyeY; });
    expect(p.pos.y).toBeGreaterThan(2.2);
    expect(t.feet).toBeGreaterThan(0.08);
    expect(Math.min(...ups)).toBeGreaterThan(0.01);
    expect(Math.max(...ups)).toBeLessThan(0.05);
    expect(t.low).toBeGreaterThan(-0.2);
  });

  it('escada abaixo correndo, o olho desce sem parar nem saltar', () => {
    const a = runner(treads, TREADS * RISE), p = a.sim.player, downs: number[] = [];
    let e = p.eyeY;
    const t = follow(a, 1.6, () => { if (p.pos.y > 0.4 && p.pos.y < 2.2) downs.push(e - p.eyeY); e = p.eyeY; });
    expect(p.pos.y).toBeLessThan(0.1);
    expect(t.feet).toBeGreaterThan(0.1);
    expect(Math.min(...downs)).toBeGreaterThan(0.03);
    expect(Math.max(...downs)).toBeLessThan(0.08);
    expect(t.high).toBeLessThan(0.3);
  });

  it('com viga baixa logo depois do degrau, o olho não entra nela', () => {
    const under = 1.82, a = runner((b) => { block(0.34)(b); b.block(-3, under, -2.3, 3, under + 0.4, 6, 'concrete'); }, 0.34), p = a.sim.player;
    let worst = 0;
    follow(a, 1.4, () => { if (p.pos.z > -2.3) worst = Math.max(worst, p.eyeY); });
    expect(worst).toBeGreaterThan(1.5);
    expect(worst).toBeLessThan(under - 0.1);
  });
});

describe('o que não é degrau não atrasa', () => {
  // As escadas das fases têm uma rampa invisível como colisão: já são contínuas.
  it.each([['sobe', 0.02, -19.6, 0], ['desce', 3.52, -28.4, Math.PI]])('escada do Galpão 12 (%s)', (_, y, z, yaw) => {
    const sim = new Simulation(getLevel(0), { primary: null, stats: computeStats({}) }, 7), input = emptyInput(), p = sim.player, y0 = y;
    sim.enemies.length = 0;
    Object.assign(p.pos, { x: -17, y, z }); input.yaw = yaw;
    for (let i = 0; i < 20; i++) sim.step(input);
    input.forward = 1; input.sprint = true;
    const t = track(p, () => { sim.step(input); sim.drain(); }, 4);
    expect(Math.abs(p.pos.y - y0)).toBeGreaterThan(3);
    expect(Math.max(-t.low, t.high)).toBeLessThan(0.03);
    expect(t.eye).toBeLessThan(t.feet + 0.005);
  });

  it('pulo e aterrissagem no plano', () => {
    const a = new Arena([]), p = a.sim.player;
    a.run(0.3);
    a.input.jump = true;
    let air = 0;
    const t = follow(a, 1.2, () => { a.input.jump = false; if (!p.grounded) air++; });
    expect(air).toBeGreaterThan(30);
    expect(Math.max(-t.low, t.high)).toBeLessThan(0.005);
  });

  it('queda: no ar o atraso só diminui, e o pouso chega sem nenhum', () => {
    const a = runner(block(2), 2), p = a.sim.player;
    expect(a.run(2, () => !p.grounded)).toBe(true);
    let was = Math.abs(lag(p));
    a.run(2, () => { const l = Math.abs(lag(p)), fell = l <= was + 1e-6; was = l; expect(fell).toBe(true); return p.grounded; });
    expect(p.pos.y).toBeLessThan(0.15);
    expect(was).toBeLessThan(0.005);
    expect(follow(a, 0.5).high).toBeLessThan(0.01);
  });

  it('renascer e o resgate de queda fora do mapa zeram o atraso', () => {
    // Logo depois da borda ainda resta atraso do último passo no chão.
    const mid = (): Arena => { const a = runner(block(2), 2); expect(a.run(2, () => !a.sim.player.grounded)).toBe(true); expect(lag(a.sim.player)).toBeGreaterThan(0.05); return a; };
    const a = mid(), b = mid();
    a.sim.player.respawn({ x: 0, y: 0, z: 5 }, 0);
    expect(lag(a.sim.player)).toBeCloseTo(0, 9);
    b.sim.player.pos.y = -20;
    b.run(FIXED_DT);
    expect(b.sim.player.pos.y).toBeGreaterThan(-1);
    expect(lag(b.sim.player)).toBeCloseTo(0, 9);
  });
});
