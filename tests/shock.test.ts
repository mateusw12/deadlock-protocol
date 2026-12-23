import { beforeAll, describe, expect, it } from 'vitest';
import { blastDir, dazeLevel, dazeSeconds, FRAG_BLAST, shockStrength, throwSpeed } from '../src/combat/shock';
import { FIXED_DT } from '../src/core/Simulation';
import { initPhysics } from '../src/core/physics';
import { JOINTS, Ragdoll } from '../src/enemies/Ragdoll';
import { Daze } from '../src/player/Daze';
import { Arena, foe } from './helpers/arena';

beforeAll(initPhysics);
const ZERO = { x: 0, y: 0, z: 0 };
/** Estoura já: sem pavio, ninguém tem tempo de fugir. */
const boom = (a: Arena, x: number, z: number, y = 0.2): void => { a.sim.grenades.throw('frag', { x, y: 1, z }, { x, y, z }, ZERO).fuse = 0; a.run(FIXED_DT); };
const tough = (a: Arena): void => { for (const e of a.sim.enemies) e.health = 1e6; a.sim.player.health = 1e6; };

describe('força do choque', () => {
  it('cai com a distância, some no alcance e quase some atrás de parede', () => {
    let last = 2;
    for (let d = 1.4; d <= 14; d += 0.3) { const s = shockStrength(d); expect(s).toBeLessThan(last); expect(s).toBeLessThanOrEqual(1); last = s; }
    expect(shockStrength(0)).toBe(1);
    expect(shockStrength(14)).toBe(0);
    expect(shockStrength(3, 0)).toBeLessThan(shockStrength(3) * 0.3);
  });
  it('raio e força maiores alcançam mais longe', () => {
    const bomb = { radius: FRAG_BLAST.radius * 2.5, power: 2 };
    expect(shockStrength(16)).toBe(0);
    expect(shockStrength(16, 1, bomb)).toBeGreaterThan(0.4);
    expect(throwSpeed(6, bomb)).toBeGreaterThan(throwSpeed(6));
  });
  it('atordoa de meio segundo a quatro, e acaba', () => {
    expect(dazeSeconds(1)).toBeCloseTo(4);
    expect(dazeSeconds(shockStrength(10))).toBeLessThan(1.2);
    expect(dazeSeconds(0.03)).toBe(0);
    let last = 2;
    for (let t = 0; t < 4; t += 0.1) { const k = dazeLevel(t, 1); expect(k).toBeLessThanOrEqual(last); last = k; }
    expect(dazeLevel(4, 1)).toBe(0);
  });
  it('o sopro aponta para fora e para cima', () => {
    for (const p of [{ x: 3, y: 1, z: 0 }, { x: -2, y: 0.9, z: -2 }, { x: 0, y: -1, z: 4 }]) {
      const d = blastDir({ x: 0, y: 0.2, z: 0 }, p);
      expect(d.x * p.x + d.z * p.z).toBeGreaterThan(0);
      expect(d.y).toBeGreaterThan(0.2);
      expect(Math.hypot(d.x, d.y, d.z)).toBeCloseTo(1);
    }
    expect(Number.isFinite(blastDir(ZERO, ZERO).y)).toBe(true);
  });
});

describe('inimigos na explosão', () => {
  it('quem morre é arremessado para longe do centro, mais forte de perto', () => {
    const a = new Arena([foe(1.5, -10), foe(-3.6, -10), foe(0, -7)]);
    for (const e of a.sim.enemies) e.health = 1;
    boom(a, 0, -10);
    const dead = a.of('enemyDeath');
    expect(dead).toHaveLength(3);
    for (const d of dead) { expect(d.blast).toBe(true); expect(d.dir.x * d.p.x + d.dir.z * (d.p.z + 10)).toBeGreaterThan(0.5); expect(d.dir.y).toBeGreaterThan(0.2); }
    expect(dead[0]!.power).toBeGreaterThan(dead[1]!.power);
    expect(dead[1]!.power).toBeGreaterThan(4.5);
  });
  it('o corpo voa metros, pousa e sacode de novo na explosão seguinte', () => {
    const a = new Arena([]), up = JOINTS.map((n, i) => ({ x: (i % 3) * 0.12, y: n.startsWith('foot') ? 0.1 : 0.4 + i * 0.06, z: 0 }));
    const r = new Ragdoll(up, ZERO, { dir: blastDir(ZERO, { x: 3, y: 1, z: 0 }), head: false, power: throwSpeed(3), blast: true }, a.sim.phys, 1), hips = (): number => r.at('hips', { x: 0, y: 0, z: 0 }).x;
    let top = 0;
    for (let i = 0; i < 400 && !r.settled; i++) { r.update(1 / 60); top = Math.max(top, r.at('hips', { x: 0, y: 0, z: 0 }).y); }
    expect(r.settled).toBe(true);
    // O quadril desta pose começa a 0,4 m.
    expect(top).toBeGreaterThan(0.75);
    expect(hips()).toBeGreaterThan(3);
    expect(hips()).toBeLessThan(12);
    const was = hips();
    expect(r.blow({ x: was - 1.5, y: 0.2, z: 0 }, { x: 0.8, y: 0.6, z: 0 }, 4)).toBe(true);
    expect(r.settled).toBe(false);
    for (let i = 0; i < 400 && !r.settled; i++) r.update(1 / 60);
    expect(hips()).toBeGreaterThan(was + 0.4);
  });
  it('quem sobrevive é empurrado, para de atirar e volta a lutar', () => {
    const a = new Arena([foe(0, -10, Math.PI)]), e = a.sim.enemies[0]!;
    expect(a.run(4, () => e.state === 'attack')).toBe(true);
    tough(a);
    const x = e.pos.x, z = e.pos.z;
    boom(a, x, z + 2.5);
    const { seconds } = a.of('enemyStunned')[0]!;
    expect(seconds).toBeGreaterThan(0.8);
    expect(e.reel).toBeGreaterThan(0.5);
    a.events.length = 0;
    a.run(seconds - 0.1);
    expect(a.of('enemyShot')).toHaveLength(0);
    expect(z - e.pos.z).toBeGreaterThan(0.6);
    expect(z - e.pos.z).toBeLessThan(3);
    expect(a.run(4, () => e.state === 'attack')).toBe(true);
    expect(a.run(4, () => a.of('enemyShot').length > 0)).toBe(true);
    expect(e.reel).toBe(0);
  });
  it('não sai do piso caminhável nem fica preso, de qualquer lado', () => {
    // Quarto apertado: paredes finas, uma caixa no meio e o vazio do outro lado.
    const a = new Arena([foe(0, -10)], {}, (b) => { b.wall(-2, -12, 2, -12, 0, 3, 'concrete').wall(2, -12, 2, -8, 0, 3, 'concrete').wall(-2, -12, -2, -8, 0, 3, 'concrete').block(0.5, 0, -11, 1.1, 1, -10.4, 'concrete'); });
    const e = a.sim.enemies[0]!, { nav } = a.sim;
    tough(a);
    for (let k = 0; k < 24; k++) {
      const t = k * 2.4;
      boom(a, e.pos.x + Math.cos(t) * 0.6, e.pos.z + Math.sin(t) * 0.6);
      for (let i = 0; i < 40; i++) {
        a.run(FIXED_DT);
        expect(nav.walkable(e.pos.x, e.pos.y, e.pos.z), `estouro ${k}`).toBe(true);
        if (e.pos.z < -8.3) expect(Math.abs(e.pos.x)).toBeLessThan(1.8);
        expect(e.pos.z).toBeGreaterThan(-11.8);
      }
      expect(nav.findPath(e.pos, { x: 0, y: 0, z: -3 }).length, `saída ${k}`).toBeGreaterThan(1);
    }
    a.run(3);
    expect(e.stunned).toBe(0);
  });
  it('parede protege do empurrão', () => {
    const a = new Arena([foe(0, -10)], {}, (b) => { b.wall(-4, -9, 4, -9, 0, 3, 'concrete'); }), e = a.sim.enemies[0]!, z = e.pos.z;
    boom(a, 0, -8);
    expect(e.reel).toBe(0);
    expect(a.of('enemyStunned')).toHaveLength(0);
    expect(e.pos.z).toBeCloseTo(z, 1);
  });
  it('sem fogo amigo, aliado não sente nada; com ele, sente', () => {
    for (const friendly of [false, true]) {
      const a = new Arena([foe(0, -10)]), e = a.sim.enemies[0]!, z = e.pos.z;
      Object.assign(e, { team: 0 });
      Object.defineProperty(a.sim, 'friendly', { get: () => friendly });
      tough(a);
      boom(a, 0, -8); a.run(0.4);
      expect(e.health < 1e6).toBe(friendly);
      expect(a.of('enemyStunned').length > 0).toBe(friendly);
      expect(z - e.pos.z > 0.3).toBe(friendly);
    }
  });
  it('barril também arremessa', () => {
    const a = new Arena([foe(0, -10)], {}, (b) => { b.prop('barrel_01', 0, 0, -8); });
    a.sim.enemies[0]!.health = 1;
    boom(a, 0, -4.6); a.run(0.6);
    expect(a.of('grenadeBurst').length).toBeGreaterThan(1);
    expect(a.of('enemyDeath')[0]?.blast).toBe(true);
  });
});

describe('jogador na explosão', () => {
  it('é empurrado para longe e pousa', () => {
    const a = new Arena([]), p = a.sim.player;
    tough(a); a.run(0.2);
    boom(a, 0, -3); a.run(0.1);
    expect(p.pos.y).toBeGreaterThan(0.1);
    a.run(1.5);
    expect(p.pos.z).toBeGreaterThan(0.8);
    expect(p.pos.z).toBeLessThan(5);
    expect(p.grounded).toBe(true);
    expect(Math.hypot(p.vel.x, p.vel.z)).toBeLessThan(0.1);
  });
  it('não atravessa parede fina nem com várias explosões seguidas', () => {
    const a = new Arena([], {}, (b) => { b.wall(-4, 0.8, 4, 0.8, 0, 4, 'concrete'); });
    tough(a);
    for (let i = 0; i < 6; i++) { boom(a, 0, a.sim.player.pos.z - 0.8); a.run(0.05); expect(a.sim.player.pos.z).toBeLessThan(0.8); }
    a.run(1);
    expect(a.sim.player.pos.z).toBeLessThan(0.8);
  });
  it('avisa a intensidade: forte de perto, fraca de longe e atrás de parede, sem empurrão', () => {
    const felt = (d: number, wall = false): number => { const a = new Arena([], {}, (b) => { if (wall) b.wall(-4, -1, 4, -1, 0, 4, 'concrete'); }); tough(a); boom(a, 0, -d); a.run(0.3); if (wall) expect(Math.abs(a.sim.player.pos.z)).toBeLessThan(0.02); return a.of('shocked')[0]?.strength ?? 0; };
    expect(felt(1.5)).toBeGreaterThan(0.9);
    expect(felt(9)).toBeLessThan(0.3);
    expect(felt(9)).toBeGreaterThan(0);
    expect(felt(16)).toBe(0);
    expect(felt(2.5, true)).toBeLessThan(felt(2.5) * 0.35);
  });
  it('mesma entrada, mesmo resultado', () => {
    const go = (): string => { const a = new Arena([foe(1, -9), foe(-2, -11)]); tough(a); boom(a, 0, -4); a.run(2); return JSON.stringify([a.sim.player.pos, a.sim.enemies.map((e) => e.pos)]); };
    expect(go()).toBe(go());
  });
});

describe('atordoamento', () => {
  const run = (d: Daze, seconds: number, reduce = false): number => { let top = 0; for (let i = 0; i < seconds * 60; i++) { d.update(1 / 60, reduce); top = Math.max(top, Math.abs(d.pitch) + Math.abs(d.yaw) + Math.abs(d.roll)); } return top; };
  it('joga a cabeça para o lado oposto e a mira volta a zero sozinha', () => {
    const front = new Daze(), right = new Daze();
    front.hit(1, { x: 0, y: 0, z: -2 }, ZERO, 0); right.hit(1, { x: 2, y: 0, z: 0 }, ZERO, 0);
    run(front, 0.1); run(right, 0.1);
    expect(front.pitch).toBeGreaterThan(0.05);
    expect(right.roll).toBeGreaterThan(0.05);
    expect(right.yaw).toBeGreaterThan(0.03);
    expect(front.haze).toBeGreaterThan(0.8);
    run(front, 6);
    expect([front.pitch, front.yaw, front.roll, front.haze, front.blur, front.muffle, front.active]).toEqual([0, 0, 0, 0, 0, 0, false]);
  });
  it('explosão fraca não encurta a forte; reduzir efeitos corta balanço, tranco e embaçado', () => {
    const d = new Daze();
    d.hit(1, { x: 0, y: 0, z: -2 }, ZERO, 0); run(d, 1);
    const was = d.haze;
    d.hit(0.1, { x: 0, y: 0, z: -9 }, ZERO, 0); d.update(1 / 60, false);
    expect(d.haze).toBeGreaterThan(was * 0.9);
    const full = new Daze(), soft = new Daze();
    for (const x of [full, soft]) x.hit(1, { x: 1, y: 0, z: -2 }, ZERO, 0);
    expect(run(soft, 0.8, true)).toBeLessThan(run(full, 0.8) * 0.25);
    expect(soft.blur).toBe(0);
  });
  it('o balanço só entra na mira durante o passo, e quem renasce fica com a mira nova', () => {
    const d = new Daze(), aim = { yaw: 1, pitch: 0.2 };
    d.through(aim, () => { aim.yaw = 3; aim.pitch = 0; });
    expect(aim).toEqual({ yaw: 3, pitch: 0 });
    d.hit(1, { x: 2, y: 0, z: -2 }, ZERO, 0); run(d, 0.1);
    let seen = 0;
    d.through(aim, () => { seen = aim.yaw; });
    expect(seen).not.toBe(3);
    expect(aim).toEqual({ yaw: 3, pitch: 0 });
    d.through(aim, () => { aim.yaw = -1; });
    expect(aim).toEqual({ yaw: -1, pitch: 0 });
  });
});
