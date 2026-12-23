import { Matrix4, PerspectiveCamera, Scene, Texture, Vector3 } from 'three';
import { beforeAll, describe, expect, it } from 'vitest';
import { bleed, Blood, bloodLimits, fitStain, splatsOf, type Wound } from '../src/combat/Blood';
import type { P3 } from '../src/core/events';
import { initPhysics, type PhysicsWorld } from '../src/core/physics';
import { defaultSettings, parseSettings, QUALITY } from '../src/core/settings';
import type { LevelBuilder } from '../src/levels/builder';
import { Arena, foe } from './helpers/arena';

const wound = (o: Partial<Wound> = {}): Wound => ({ dealt: 25, head: false, killed: false, armored: false, ...o });
const place = (build?: (b: LevelBuilder) => void): PhysicsWorld => new Arena([], {}, build).sim.phys;
const blood = (phys: PhysicsWorld, on = true, reduce = false): Blood => new Blood({ scene: new Scene(), phys, probes: { sample: (_x, _y, _z, out) => out.forEach((v) => v.setScalar(1)) }, tex: { blob: new Texture(), puff: new Texture(), blood: new Texture() } }, QUALITY.low, reduce, on);
const cam = new PerspectiveCamera();
/** Manchas à vista: centro, normal e tamanho. */
const stains = (b: Blood, from = 0): { p: Vector3; n: Vector3; size: number }[] => Array.from({ length: b.stains.count - from }, (_, i) => { const m = new Matrix4(); b.stains.getMatrixAt(i + from, m); return { p: new Vector3().setFromMatrixPosition(m), n: new Vector3().setFromMatrixColumn(m, 2), size: new Vector3().setFromMatrixColumn(m, 0).length() }; }).filter((s) => s.size > 0);
const Z = { x: 0, y: 0, z: 1 };

describe('quantidade', () => {
  it('cresce com o dano, na cabeça e no abate; proteção segura quase tudo', () => {
    expect(bleed(wound({ dealt: 50 }))).toBeGreaterThan(bleed(wound()));
    expect(bleed(wound({ head: true }))).toBeGreaterThan(bleed(wound()));
    expect(bleed(wound({ killed: true }))).toBeGreaterThan(bleed(wound()));
    expect(bleed(wound({ armored: true }))).toBeLessThan(bleed(wound()) / 2);
    expect(splatsOf(bleed(wound({ armored: true, dealt: 12 })))).toBe(0);
    expect(splatsOf(bleed(wound({ dealt: 90, head: true, killed: true })))).toBe(3);
  });
  it('sem vida perdida não sangra, e há um teto', () => {
    for (const dealt of [0, -5, NaN]) expect(bleed(wound({ dealt, head: true }))).toBe(0);
    expect(bleed(wound({ dealt: 9999, head: true, killed: true }))).toBeLessThanOrEqual(2);
  });
  it('acompanha a qualidade e cai com efeitos reduzidos', () => {
    const [low, high, less] = [bloodLimits(QUALITY.low, false), bloodLimits(QUALITY.high, false), bloodLimits(QUALITY.high, true)];
    for (const k of ['drops', 'mist', 'splats', 'pools'] as const) { expect(low[k]).toBeLessThan(high[k]); expect(less[k]).toBeLessThan(high[k]); expect(low[k]).toBeGreaterThan(0); }
  });
});

describe('configuração', () => {
  it('vem ligada, guarda a escolha e aceita configuração antiga ou inválida', () => {
    expect(defaultSettings().blood).toBe(true);
    expect(parseSettings(JSON.stringify({ ...defaultSettings(), blood: false })).blood).toBe(false);
    const { blood: _, ...old } = defaultSettings();
    expect(parseSettings(JSON.stringify(old)).blood).toBe(true);
    expect(parseSettings(JSON.stringify({ ...old, blood: 'não' })).blood).toBe(true);
  });
});

describe('manchas', () => {
  beforeAll(initPhysics);
  const wall = (b: LevelBuilder): unknown => b.block(-3, 0, 2, 3, 3, 2.3, 'concrete');

  it('respingam na parede logo atrás e, sem parede, no chão', () => {
    const near = blood(place(wall)), open = blood(place());
    near.hit({ x: 0, y: 1.3, z: 1 }, Z, wound()); open.hit({ x: 0, y: 1.3, z: 1 }, Z, wound());
    const [a] = stains(near), [b] = stains(open);
    expect(a!.p.z).toBeCloseTo(2, 1); expect(a!.n.z).toBeCloseTo(-1);
    expect(b!.p.y).toBeCloseTo(0, 1); expect(b!.n.y).toBeCloseTo(1); expect(b!.p.z).toBeGreaterThan(1.3);
  });
  it('nunca passam do limite', () => {
    const b = blood(place(wall));
    for (let i = 0; i < 300; i++) b.hit({ x: 0, y: 1.3, z: 1 }, Z, wound({ dealt: 90, head: true, killed: true }));
    for (let i = 0; i < 30; i++) { b.body({ lying: (o) => { Object.assign(o, { x: i % 6, y: 0.2, z: -i % 7 }); return true; } }); b.update(1, cam); }
    expect(b.stains.count).toBe(b.limits.splats + b.limits.pools);
    expect(stains(b, b.limits.pools)).toHaveLength(b.limits.splats);
    expect(stains(b)).toHaveLength(b.stains.count);
  });
  it('não passam da borda nem atravessam a quina', () => {
    // Mureta de 40 cm: a mancha tem de caber na face ou não existir.
    const phys = place((b) => { b.block(-3, 0, 2, 3, 0.4, 2.2, 'concrete').block(1, 0, -3, 1.2, 3, 2, 'concrete'); });
    for (let i = 0; i < 40; i++) {
      const at = new Vector3(-0.9 + i * 0.048, 0.02 + (i % 8) * 0.05, 2), r = fitStain(phys, at, new Vector3(0, 0, -1), 0.3, 0.05);
      if (r) { expect(at.y + r).toBeLessThan(0.43); expect(at.y - r).toBeGreaterThan(-0.03); expect(at.x + r).toBeLessThan(1.03); }
    }
    const floor = new Vector3(0.9, 0, 0), r = fitStain(phys, floor, new Vector3(0, 1, 0), 0.6, 0.16);
    expect(r).toBeGreaterThan(0.3); expect(floor.x + r).toBeLessThan(1.03);
  });
  it('não grudam em vidro, porta nem objeto solto', () => {
    const phys = place((b) => { b.box([0, 1.5, 1.8], [4, 3, 0.02], 'glass'); wall(b); }), b = blood(phys);
    for (let i = 0; i < 30; i++) b.hit({ x: 0, y: 1.3, z: 1 }, Z, wound());
    for (const s of stains(b)) expect(s.p.z).toBeLessThan(1.8);
  });
  it('poça espera o corpo parar e cresce devagar', () => {
    const b = blood(place());
    let still = false;
    b.body({ lying: (o) => { Object.assign(o, { x: 2, y: 0.2, z: 3 }); return still; } });
    b.update(1, cam); expect(stains(b)).toHaveLength(0);
    still = true; b.update(0.1, cam);
    const [a] = stains(b); expect(a!.p.x).toBeCloseTo(2, 1); expect(a!.p.y).toBeCloseTo(0, 1);
    for (let i = 0; i < 40; i++) b.update(0.1, cam);
    const mid = stains(b)[0]!.size; expect(mid).toBeGreaterThan(a!.size * 1.5);
    for (let i = 0; i < 100; i++) b.update(0.1, cam);
    expect(stains(b)[0]!.size).toBeGreaterThan(mid); expect(stains(b)[0]!.size).toBeLessThan(1.6);
  });
  it('desligar limpa na hora e não deixa nada novo aparecer', () => {
    const b = blood(place()), all = (): void => { b.hit({ x: 0, y: 1.3, z: 1 }, Z, wound()); b.self({ x: 3, y: 1.3, z: 1 }, { x: 0, y: 1, z: 0 }); b.body({ lying: () => true }); b.update(0.02, cam); };
    all(); expect(stains(b).length).toBeGreaterThan(1);
    b.enable(false); expect(stains(b)).toHaveLength(0); expect(b.stains.visible).toBe(false);
    all(); expect(stains(b)).toHaveLength(0);
    b.enable(true); b.update(0.02, cam); expect(stains(b)).toHaveLength(0);
    all(); expect(stains(b).length).toBeGreaterThan(0);
  });
});

describe('na partida', () => {
  beforeAll(initPhysics);
  it('o acerto informa rumo e vida perdida; quem está protegido não gera acerto', () => {
    const a = new Arena([foe(0, -5)]), e = a.sim.enemies[0]!, at: P3 = { ...e.pos }, life = e.health;
    e.safe = true; a.sim.hurtEnemy(0, 20, false, at, Z);
    expect(a.sim.drain().some((x) => x.type === 'enemyHit')).toBe(false);
    e.safe = false; a.sim.hurtEnemy(0, 20, false, at, Z);
    expect(a.sim.drain().find((x) => x.type === 'enemyHit')).toMatchObject({ dir: Z, dealt: life - e.health });
    expect(e.health).toBeLessThan(life);
  });
  it('faca e explosão também sangram, no rumo do golpe', () => {
    const a = new Arena([foe(0, -5)], {}, undefined, 4).draw().face(1.2, 0), e = a.sim.enemies[0]!;
    a.slash();
    const cut = a.of('enemyHit')[0]!;
    expect(cut.dealt).toBeGreaterThan(0); expect(cut.dir.z).toBeLessThan(-0.9);
    a.sim['blast']({ x: e.pos.x - 2, y: 0.3, z: e.pos.z });
    const boom = a.sim.drain().find((x) => x.type === 'enemyHit');
    expect(boom?.dealt).toBeGreaterThan(0); expect(boom?.dir.x).toBeGreaterThan(0.8);
  });
});
