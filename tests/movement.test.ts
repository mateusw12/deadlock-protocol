import { beforeAll, describe, expect, it } from 'vitest';
import { initPhysics } from '../src/core/physics';
import { FIXED_DT } from '../src/core/Simulation';
import type { LevelBuilder } from '../src/levels/builder';
import type { Player } from '../src/player/Player';
import { Arena } from './helpers/arena';

beforeAll(initPhysics);

const speed = (p: Player): number => Math.hypot(p.vel.x, p.vel.z);
const jumps = (a: Arena): number => a.of('jump').length;
/** Arena sem inimigos, com o jogador assentado em `z` e olhando para -Z. */
const stage = (z = 15, build?: (b: LevelBuilder) => void, y = 0): Arena => {
  const a = new Arena([], {}, build);
  Object.assign(a.sim.player.pos, { y: y + 0.02, z });
  a.run(0.2);
  a.events.length = 0;
  return a;
};
/** Segundos até a condição valer. */
const time = (a: Arena, until: () => boolean): number => {
  let n = 0;
  while (!until()) { if (n++ > 600) throw new Error('nunca aconteceu'); a.run(FIXED_DT); }
  return n * FIXED_DT;
};
const tap = (a: Arena): void => { a.input.jump = true; a.run(FIXED_DT); a.input.jump = false; };
/** Bloco de 2 m de altura que termina em z = 0. */
const ledge = (b: LevelBuilder): void => { b.block(-3, 0, 0, 3, 2, 18, 'concrete'); };
/** Anda até sair da borda e para no primeiro passo no ar. */
const offLedge = (): Arena => { const a = stage(3, ledge, 2); a.input.forward = 1; time(a, () => !a.sim.player.grounded); return a; };
/** Maior altura dos pés até tocar o chão de novo. */
const apex = (a: Arena): number => { let top = a.sim.player.pos.y; time(a, () => { top = Math.max(top, a.sim.player.pos.y); return a.sim.player.grounded; }); return top; };
/** Passos no ar de um pulo parado. */
const airSteps = (): number => { const a = stage(); tap(a); return Math.round(time(a, () => a.sim.player.grounded) / FIXED_DT); };

describe('pulo com tolerância', () => {
  it('apertado um instante antes do chão, sai ao tocar', () => {
    const n = airSteps();
    for (const early of [1, 3, 6]) {
      const a = stage();
      tap(a);
      a.run((n - early) * FIXED_DT);
      expect(a.sim.player.grounded).toBe(false);
      tap(a);
      a.run(0.15);
      expect(jumps(a)).toBe(2);
      expect(a.sim.player.vel.y).toBeGreaterThan(0);
    }
  });
  it('pedido velho demais vence', () => {
    const a = stage(), n = airSteps();
    tap(a);
    a.run((n - 10) * FIXED_DT);
    tap(a);
    a.run(0.6);
    expect(jumps(a)).toBe(1);
  });
  it('segurar a tecla não repete', () => {
    const a = stage();
    a.input.jump = true;
    a.run(2);
    expect(jumps(a)).toBe(1);
  });
  it('logo depois da borda ainda pula, com a altura de sempre', () => {
    const flat = stage(), y = flat.sim.player.pos.y;
    tap(flat);
    const height = apex(flat) - y;
    for (const late of [0, 3, 5]) {
      const a = offLedge();
      a.run(late * FIXED_DT);
      const from = a.sim.player.pos.y;
      expect(a.sim.player.grounded).toBe(false);
      tap(a);
      expect(jumps(a)).toBe(1);
      expect(apex(a) - from).toBeCloseTo(height, 2);
    }
  });
  it('passada a margem da borda, não pula', () => {
    const a = offLedge();
    a.run(0.12);
    tap(a);
    a.run(0.1);
    expect(jumps(a)).toBe(0);
  });
  it('nunca pulo duplo: nem no ar, nem pulando na borda', () => {
    const a = stage();
    for (let i = 0; i < 12; i++) { tap(a); a.run(FIXED_DT); }
    expect(jumps(a)).toBe(1);
    const b = offLedge();
    for (let i = 0; i < 10; i++) { tap(b); b.run(FIXED_DT); }
    expect(jumps(b)).toBe(1);
  });
  it('lançado por explosão não ganha a margem', () => {
    const a = stage();
    a.sim.player.shove(0, 3, 0);
    a.run(FIXED_DT);
    tap(a);
    expect(jumps(a)).toBe(0);
  });
  it('agachado não pula, nem depois ao levantar', () => {
    const a = stage();
    a.input.crouch = true;
    a.run(0.3);
    tap(a);
    a.input.crouch = false;
    a.run(0.5);
    expect(jumps(a)).toBe(0);
    // Pedido feito em pé, no ar, e perdido ao agachar antes do chão.
    const b = stage(), n = airSteps();
    tap(b);
    b.run((n - 5) * FIXED_DT);
    tap(b);
    b.input.crouch = true;
    b.run(FIXED_DT);
    b.input.crouch = false;
    b.run(0.4);
    expect(jumps(b)).toBe(1);
  });
  it('renascer e o resgate de queda esquecem o pedido e a margem', () => {
    const a = stage(), n = airSteps();
    tap(a);
    a.run((n - 5) * FIXED_DT);
    tap(a);
    a.sim.player.respawn({ x: 0, y: 0, z: 10 }, 0);
    a.run(0.3);
    expect(jumps(a)).toBe(1);

    // Sai pela beira do mapa e aperta pulo pouco antes de ser trazido de volta.
    const b = stage(-18), p = b.sim.player;
    b.input.forward = 1;
    time(b, () => p.pos.y < -5.4);
    b.input.forward = 0;
    b.input.jump = true;
    expect(time(b, () => p.pos.y > -1)).toBeLessThan(0.1);
    b.run(0.3);
    expect(jumps(b)).toBe(0);
  });
});

describe('resposta do movimento', () => {
  /** Corre ou anda reto por tempo bastante para chegar à velocidade máxima. */
  const moving = (sprint: boolean): Arena => { const a = stage(); a.input.forward = 1; a.input.sprint = sprint; a.run(1.2); return a; };

  it('velocidade máxima igual reto e na diagonal', () => {
    for (const [sprint, want] of [[false, 4.4], [true, 6.5]] as const) {
      const a = stage(), { stats } = a.sim.player.loadout, top = want * stats.speedMul * a.sim.player.weapon.def.mobility;
      a.input.forward = 1;
      a.input.sprint = sprint;
      a.run(1.2);
      expect(speed(a.sim.player)).toBeCloseTo(top, 1);
      a.input.right = 1;
      for (let i = 0; i < 60; i++) { a.run(FIXED_DT); expect(speed(a.sim.player)).toBeLessThan(top + 0.01); }
      expect(speed(a.sim.player)).toBeCloseTo(top, 1);
    }
  });
  it('arranca em até 0,16 s, sem salto de velocidade', () => {
    const top = speed(moving(true).sim.player), a = stage();
    a.input.forward = 1;
    a.input.sprint = true;
    a.run(FIXED_DT);
    expect(speed(a.sim.player)).toBeLessThan(top * 0.3);
    expect(time(a, () => speed(a.sim.player) > top * 0.9) + FIXED_DT).toBeLessThan(0.16);
  });
  it('para em menos de 0,2 s e 0,35 m, sem travar num passo', () => {
    const a = moving(true), p = a.sim.player, z = p.pos.z, v = speed(p);
    a.input.forward = 0;
    a.run(FIXED_DT);
    expect(speed(p)).toBeGreaterThan(v * 0.65);
    expect(time(a, () => speed(p) === 0)).toBeLessThan(0.2);
    expect(z - p.pos.z).toBeGreaterThan(0.15);
    expect(z - p.pos.z).toBeLessThan(0.35);
  });
  it('inverte de um lado para o outro em até 0,2 s', () => {
    const a = stage(0), p = a.sim.player;
    a.input.right = 1;
    a.run(1);
    const v = p.vel.x;
    a.input.right = -1;
    a.run(FIXED_DT);
    expect(p.vel.x).toBeGreaterThan(0);
    expect(time(a, () => p.vel.x < -v * 0.9)).toBeLessThan(0.2);
  });
  it('de correr para andar e ao mirar, a velocidade muda aos poucos', () => {
    // O controlador do Rapier perde um pouco da velocidade em passos isolados; a folga é para isso.
    for (const change of [(a: Arena) => { a.input.sprint = false; }, (a: Arena) => { a.input.sprint = false; a.input.aim = true; }]) {
      const a = moving(true), p = a.sim.player;
      change(a);
      let last = speed(p);
      for (let i = 0; i < 40; i++) { a.run(FIXED_DT); expect(speed(p)).toBeLessThan(last + 0.1); expect(last - speed(p)).toBeLessThan(0.7); last = speed(p); }
    }
  });
  it('no ar, inverter não vira o rumo como no chão', () => {
    const a = moving(true), p = a.sim.player, z = p.pos.z;
    tap(a);
    a.input.forward = -1;
    a.run(0.25);
    expect(p.vel.z).toBeLessThan(0);
    time(a, () => p.grounded);
    expect(z - p.pos.z).toBeGreaterThan(0.8);
  });
  it('altura e alcance do pulo iguais aos de antes', () => {
    for (const [sprint, reach] of [[false, 2.97], [true, 4.37]] as const) {
      const a = moving(sprint), p = a.sim.player, { y, z } = p.pos;
      tap(a);
      expect(apex(a) - y).toBeCloseTo(0.867, 2);
      expect(Math.abs(z - p.pos.z - reach)).toBeLessThan(0.06);
    }
  });
  it('desliza na parede sem acumular velocidade contra ela', () => {
    const a = stage(15, (b) => { b.block(1, 0, -19, 1.4, 3, 19, 'concrete'); }), p = a.sim.player;
    a.input.forward = a.input.right = 1;
    a.run(1.5);
    expect(p.vel.x).toBeLessThan(0.1);
    expect(-p.vel.z).toBeGreaterThan(3);
    a.input.forward = 0;
    a.input.right = -1;
    a.run(0.1);
    expect(p.vel.x).toBeLessThan(-3);
  });
  it('sobe e desce escada correndo e andando', () => {
    for (const sprint of [false, true]) {
      const a = stage(15, (b) => { b.stairs(0, 5, '-z', 3, 0, 2, 4, 'concrete'); b.block(-3, 0, -6, 3, 2, 1, 'concrete'); }), p = a.sim.player;
      a.input.forward = 1;
      a.input.sprint = sprint;
      time(a, () => p.pos.z < -1);
      expect(p.pos.y).toBeCloseTo(2, 1);
      a.input.forward = -1;
      time(a, () => p.pos.z > 8);
      expect(p.pos.y).toBeCloseTo(0, 1);
    }
  });
});
