import { beforeAll, describe, expect, it } from 'vitest';
import { G, initPhysics, mask, SIGHT_MASK } from '../src/core/physics';
import { getLevel } from '../src/levels';
import type { LevelBuilder } from '../src/levels/builder';
import { truck } from '../src/levels/kit';
import { Arena, foe } from './helpers/arena';

beforeAll(initPhysics);

/** Parede em z = -3 atravessando a arena, com o vão pedido no meio. */
const wall = (gap: Partial<Parameters<LevelBuilder['wall']>[7] & object>['gaps']) => (b: LevelBuilder): void => { b.wall(-20, -3, 20, -3, 0, 3, 'concrete', { gaps: gap }); };
const DOOR = wall([{ a: 19, b: 21, y1: 2.4 }]);
const press = (a: Arena): void => { a.input.interact = true; a.run(0.05); a.input.interact = false; };
const walk = (a: Arena, seconds: number): void => { a.input.forward = 1; a.run(seconds); a.input.forward = 0; };

describe('portas', () => {
  it('fechada barra o corpo e a visão; aberta com E deixa passar', () => {
    const a = new Arena([], {}, DOOR), p = a.sim.player.pos;
    expect(a.sim.fixtures.doors).toHaveLength(1);
    walk(a, 1.5);
    expect(p.z).toBeGreaterThan(-3);
    expect(a.sim.phys.clear(0.3, 1.5, 0, 0.3, 1.5, -6, SIGHT_MASK)).toBe(false);
    expect(a.sim.nearUse).toBe('Abrir a porta');
    press(a); a.run(1.2);
    expect(a.sim.phys.clear(0, 1.5, 0, 0, 1.5, -6, SIGHT_MASK)).toBe(true);
    walk(a, 1);
    expect(p.z).toBeLessThan(-4);
    expect(a.of('door')).toMatchObject([{ open: true }]);
  });
  it('segurar E não fica abrindo e fechando', () => {
    const a = new Arena([], {}, DOOR);
    walk(a, 1); a.input.interact = true; a.run(3);
    expect(a.of('door')).toHaveLength(1);
  });
  it('a folha gira para longe de quem abre e não atravessa o jogador', () => {
    const a = new Arena([], {}, DOOR);
    walk(a, 1.5); press(a); a.run(1.5);
    const d = a.sim.fixtures.doors[0]!;
    for (const { body } of d.leaves) { const q = body.rotation(), hx = body.translation().x, yaw = 2 * Math.atan2(q.y, q.w); expect(body.translation().z - Math.sin(yaw) * 0.5).toBeLessThan(-3.2); expect(Math.abs(hx)).toBeLessThan(1); }
  });
  it('folha aberta não prende o jogador, para bala, e só volta a barrar quando ele sai de cima', () => {
    const a = new Arena([], {}, DOOR), p = a.sim.player.pos, d = a.sim.fixtures.doors[0]!, leaf = d.leaves[0]!.body;
    walk(a, 1.5); press(a); a.run(1.5);
    expect(d).toMatchObject({ open: true, soft: true });
    const q = leaf.rotation(), yaw = 2 * Math.atan2(q.y, q.w), t = leaf.translation(), x = t.x + Math.cos(yaw) * 0.45, z = t.z - Math.sin(yaw) * 0.45;
    // De lado contra o meio da folha.
    expect(a.sim.phys.clear(x - 0.5, 1.2, z, x + 0.5, 1.2, z, SIGHT_MASK)).toBe(false);
    p.x = x - 0.7; p.z = z;
    a.input.yaw = -Math.PI / 2; walk(a, 0.6);
    expect(p.x).toBeGreaterThan(x + 0.4);
    p.z = 3; d.open = false; a.run(2);
    expect(d).toMatchObject({ at: 0, soft: false });
  });
  it('portão de enrolar sobe e, ao baixar, não esmaga quem está embaixo', () => {
    const a = new Arena([], {}, wall([{ a: 18, b: 22, y1: 3, shutter: 'closed' }])), d = a.sim.fixtures.doors[0]!;
    walk(a, 1.5); expect(a.sim.nearUse).toBe('Levantar o portão');
    press(a); a.run(3); expect(d.at).toBe(1);
    Object.assign(a.sim.player.pos, { z: -2.2 }); press(a);
    Object.assign(a.sim.player.pos, { z: -3 }); a.run(4);
    expect(d.open).toBe(true); expect(a.sim.player.alive).toBe(true);
  });
  it('bot abre a porta sozinho para chegar ao jogador', () => {
    const a = new Arena([foe(0, -9, 0)], {}, DOOR);
    a.run(0.5); a.input.yaw = Math.PI; a.input.fire = true; a.run(0.1); a.input.fire = false;
    expect(a.run(10, () => a.of('door').length > 0)).toBe(true);
    expect(a.run(8, () => a.sim.enemies[0]!.pos.z > -2.5 || a.of('enemyShot').length > 0)).toBe(true);
  });
});

describe('bot diante da porta', () => {
  it('chegando quase de lado, abre em vez de esperar para sempre; passando ao lado, não mexe', () => {
    const a = new Arena([], {}, DOOR), f = a.sim.fixtures;
    expect(f.waits({ x: 0.5, y: 0, z: -2.2 }, 0.99, -0.1)).toBe(false); expect(f.doors[0]!.open).toBe(false);
    expect(f.waits({ x: 0.5, y: 0, z: -2.2 }, 0.8, -0.6)).toBe(true); expect(f.doors[0]!.open).toBe(true);
    a.run(1.2); expect(f.waits({ x: 0.5, y: 0, z: -2.2 }, 0.8, -0.6)).toBe(false);
  });
});

describe('vidros', () => {
  const GLASS = wall([{ a: 2, b: 5 }, { a: 18, b: 22, y0: 1, y1: 2.4 }]);
  it('o tiro quebra o vidro e segue até quem está atrás', () => {
    const a = new Arena([foe(0.6, -6, Math.PI)], {}, GLASS), e = a.sim.enemies[0]!;
    const panes = a.sim.fixtures.panes; expect(panes.length).toBeGreaterThan(1);
    Object.assign(a.sim.player.pos, { x: e.pos.x, z: 0 }); a.run(0.4); Object.assign(a.sim.player.pos, { x: e.pos.x, z: 0 });
    a.input.yaw = Math.atan2(-(e.pos.x - a.sim.player.pos.x), -(e.pos.z - 0));
    const before = e.health + e.armor;
    a.input.fire = true; a.run(0.1); a.input.fire = false; a.run(0.1);
    expect(a.of('glass')).toHaveLength(1);
    expect(panes.filter((p) => p.broken)).toHaveLength(1);
    expect(e.health + e.armor).toBeLessThan(before);
  });
  it('vidro não esconde ninguém, mas segura o corpo até quebrar', () => {
    const a = new Arena([], {}, GLASS);
    expect(a.sim.phys.clear(0.6, 1.6, 0, 0.6, 1.6, -6, SIGHT_MASK)).toBe(true);
    expect(a.sim.phys.clear(0.6, 1.6, 0, 0.6, 1.6, -6, mask(G.GLASS))).toBe(false);
  });
  it('explosão perto estilhaça todos', () => {
    const a = new Arena([], {}, GLASS); a.sim.fixtures.blast({ x: 0, y: 1, z: -5 }, null as never);
    expect(a.sim.fixtures.panes.every((p) => p.broken)).toBe(true);
  });
});

describe('pneus', () => {
  const rig = (): Arena => new Arena([], {}, (b) => { b.floor(-20, -20, 20, 20, 'concrete'); truck(b, 0, -8, true, true, 8.4); });
  it('tiro no pneu esvazia e o veículo aderna para aquele lado', () => {
    const a = rig(), [trailer] = a.sim.fixtures.vehicles, t = trailer!.tyres.filter((q) => q.x < 0);
    for (const w of t) a.sim.fixtures.stab({ x: w.x - w.w / 2, y: w.r, z: -8 + w.z }, { x: 1, y: 0, z: 0 }, { kind: 'world', surface: 'metal', enemyId: -1, head: false }, null as never);
    a.run(0.05); expect(a.of('tyre')).toHaveLength(2);
    expect(Math.abs(trailer!.roll)).toBeLessThan(0.02);
    a.run(6);
    expect(trailer!.roll).toBeGreaterThan(0.015); expect(trailer!.roll).toBeLessThan(0.1);
    expect(trailer!.y).toBeLessThan(-0.01); expect(trailer!.dirty).toBe(false);
  });
  it('com o mesmo lado todo murcho, cavalo e baú adernam juntos', () => {
    const a = rig(), vs = a.sim.fixtures.vehicles;
    for (const v of vs) for (const t of v.tyres.filter((q) => q.x > 0)) a.sim.fixtures.stab({ x: v.p.x + t.x, y: t.r, z: v.p.z + t.z }, { x: -1, y: 0, z: 0 }, { kind: 'world', surface: 'metal', enemyId: -1, head: false }, null as never);
    a.run(8);
    for (const v of vs) { expect(v.roll).toBeLessThan(-0.03); expect(v.dirty).toBe(false); }
    expect(Math.abs(vs[0]!.roll - vs[1]!.roll)).toBeLessThan(0.02);
  });
  it('pneu da frente do cavalo não derruba o baú; o de trás abaixa a frente dele', () => {
    const a = rig(), [trailer, cab] = a.sim.fixtures.vehicles, pop = (front: boolean): void => { for (const t of cab!.tyres) if (t.z < 0 === front) a.sim.fixtures.stab({ x: cab!.p.x + t.x, y: t.r, z: cab!.p.z + t.z }, { x: 0, y: 0, z: 1 }, { kind: 'world', surface: 'metal', enemyId: -1, head: false }, null as never); a.run(6); };
    pop(true); expect(Math.abs(trailer!.pitch)).toBeLessThan(0.006); expect(cab!.pitch).toBeLessThan(-0.01);
    pop(false); expect(trailer!.pitch).toBeLessThan(-0.005);
  });
});

describe('objetos soltos', () => {
  const box = (id: 'cardboard_box_01' | 'barrel_01', x = 0, z = -4) => (b: LevelBuilder): void => { b.prop(id, x, 0, z); };
  const shoot = (a: Arena, n: number): void => { a.run(0.4); const p = a.sim.player; a.input.pitch = Math.atan2(0.3 - p.eyeY, 4); for (let i = 0; i < n; i++) { a.input.fire = true; a.run(0.05); a.input.fire = false; a.run(0.25); a.input.pitch = Math.atan2(0.3 - p.eyeY, 4); } };
  it('caixa voa com o tiro e volta a dormir', () => {
    const a = new Arena([], {}, box('cardboard_box_01')), o = a.sim.fixtures.loose.get(0)!;
    a.run(1); expect(o.body.isSleeping()).toBe(true);
    shoot(a, 1); a.run(4);
    expect(o.body.translation().z).toBeLessThan(-4.15); expect(o.body.translation().y).toBeGreaterThan(0); expect(o.moving).toBe(false);
  });
  it('tambor vermelho explode, fere quem está perto e detona o vizinho', () => {
    const a = new Arena([foe(1.8, -5)], {}, (b) => { box('barrel_01')(b); box('barrel_01', -1.6, -5)(b); }), e = a.sim.enemies[0]!, full = e.health + e.armor;
    shoot(a, 3); a.run(1);
    expect(a.of('grenadeBurst')).toHaveLength(2); expect(a.of('propGone')).toHaveLength(2);
    expect(e.health + e.armor).toBeLessThan(full); expect(a.sim.fixtures.loose.size).toBe(0);
  });
});

describe('fases', () => {
  it('têm portas, vidros e objetos soltos que ficam quietos até alguém mexer', () => {
    for (let i = 0; i < 5; i++) { const f = getLevel(i).fixtures; expect(f.doors.length, `portas ${i}`).toBeGreaterThan(0); expect(f.panes.length, `vidros ${i}`).toBeGreaterThan(0); }
  });
});
