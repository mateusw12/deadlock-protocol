import { beforeAll, describe, expect, it } from 'vitest';
import { blastDamage, blastOn, blindness, blindSeconds, facing, flashStrength, GRENADE_R, GrenadeBelt, GrenadeHand, GrenadeSystem, launch, PIN_TIME, SHELL, stunSeconds, THROW_TIME, type GrenadeSignal, type LiveGrenade } from '../src/combat/grenades';
import type { P3 } from '../src/core/events';
import { G, initPhysics, mask, newHit, PhysicsWorld, SIGHT_MASK } from '../src/core/physics';
import { GRENADE_LIST, GRENADES, type GrenadeId } from '../src/data/grenades';
import { allLevels, getLevel } from '../src/levels';
import { LevelBuilder } from '../src/levels/builder';
import type { V3 } from '../src/levels/types';

const DT = 1 / 60;
const at = (x: number, y: number, z: number): P3 => ({ x, y, z });
const BOUNDS = { min: [-20, -2, -20] as V3, max: [20, 8, 20] as V3 };

/** Piso de 40 × 40 m com o que o teste construir em cima. */
class Range {
  readonly phys: PhysicsWorld;
  readonly sys: GrenadeSystem;
  readonly log: GrenadeSignal[] = [];
  constructor(build: (b: LevelBuilder) => void = () => undefined, floor = true) {
    const b = new LevelBuilder();
    if (floor) b.floor(-20, -20, 20, 20, 'concrete');
    build(b);
    const level = { ...getLevel(0), solids: b.solids, props: [], terminals: [], gates: [], bounds: BOUNDS };
    this.phys = new PhysicsWorld(level);
    this.sys = new GrenadeSystem(this.phys, level);
    this.phys.step();
  }
  run(seconds: number, each: () => void = () => undefined): this {
    for (let i = 0; i < Math.round(seconds / DT); i++) { this.log.push(...this.sys.update(DT)); each(); }
    return this;
  }
  toss(id: GrenadeId, p: P3, v: P3): LiveGrenade { return this.sys.throw(id, p, p, v); }
  of<T extends GrenadeSignal['type']>(t: T): Extract<GrenadeSignal, { type: T }>[] { return this.log.filter((e): e is Extract<GrenadeSignal, { type: T }> => e.type === t); }
}
const hero = (o: Partial<{ yaw: number; pitch: number; vel: P3 }> = {}) => ({ pos: at(0, 0, 0), eyeY: 1.64, yaw: 0, pitch: 0, vel: at(0, 0, 0), ...o });

beforeAll(initPhysics);

describe('voo e quique', () => {
  it('arremesso longo vai bem mais longe que o curto, na direção da mira', () => {
    const far = (how: 'long' | 'short', yaw = 0): P3 => {
      const r = new Range(), { p, v } = launch(hero({ yaw }), how);
      const g = r.sys.throw('smoke', at(0, 1.64, 0), p, v);
      r.run(0.2);
      for (let i = 0; i < 200 && !r.of('grenadeBounce').length; i++) r.run(DT);
      return g.pos;
    };
    const long = far('long'), short = far('short');
    expect(-long.z).toBeGreaterThan(9);
    expect(-short.z).toBeGreaterThan(2);
    expect(-short.z).toBeLessThan(6);
    expect(far('long', Math.PI / 2).x).toBeLessThan(-9);
  });
  it('leva parte da velocidade de quem corre', () => {
    const still = launch(hero(), 'long').v, run = launch(hero({ vel: at(0, 0, -6) }), 'long').v;
    expect(still.z - run.z).toBeGreaterThan(2);
    expect(still.z - run.z).toBeLessThan(6);
  });
  it('quica no piso, perde força e para encostada', () => {
    const r = new Range(), g = r.toss('smoke', at(0, 2, 0), at(3, 0, 0));
    r.run(3.5);
    const speeds = r.of('grenadeBounce').map((e) => e.speed);
    expect(speeds.length).toBeGreaterThanOrEqual(2);
    expect(speeds).toEqual([...speeds].sort((a, b) => b - a));
    expect(g.resting).toBe(true);
    expect(g.pos.y).toBeCloseTo(GRENADE_R, 1);
    expect(r.of('grenadeBounce')[0]!.surface).toBe('concrete');
  });
  it('volta da parede', () => {
    const r = new Range((b) => b.clip(5, 0, -5, 5.2, 4, 5, 'world')), g = r.toss('frag', at(0, 1.5, 0), at(16, 2, 0));
    r.run(0.6);
    expect(g.vel.x).toBeLessThan(0);
    expect(g.pos.x).toBeLessThan(5);
  });
  it('não atravessa chapa de dois centímetros nem em velocidade absurda', () => {
    for (const speed of [17, 60, 240, 900]) for (const tilt of [0, 0.6]) {
      const r = new Range((b) => b.clip(3, 0, -20, 3.02, 8, 20, 'world')), g = r.toss('smoke', at(0, 1.5, 0), at(speed, 0, speed * tilt));
      r.run(1, () => expect(g.pos.x).toBeLessThan(3));
    }
  });
  it('encostado na parede, a granada sai do lado de cá', () => {
    const r = new Range((b) => b.clip(-5, 0, -0.45, 5, 4, -0.35, 'world')), { p, v } = launch(hero(), 'long');
    const g = r.sys.throw('smoke', at(0, 1.64, 0), p, v);
    r.run(1.2, () => expect(g.pos.z).toBeGreaterThan(-0.35));
  });
  it('a mesma entrada dá sempre o mesmo voo', () => {
    const fly = (): string => { const r = new Range((b) => b.clip(4, 0, -9, 5, 1.2, 9, 'world')), g = r.toss('smoke', at(0, 1.6, 0), at(11, 4, 5.5)); r.run(2); return JSON.stringify([g, r.log]); };
    expect(fly()).toBe(fly());
  });
  it('onde o piso acaba, volta para dentro da fase', () => {
    const r = new Range((b) => b.floor(-20, -20, 0, 20, 'concrete'), false), g = r.toss('smoke', at(-3, 1, 0), at(9, 0, 0));
    r.run(4);
    expect(g.resting).toBe(true);
    expect(g.pos.x).toBeLessThan(0.05);
    expect(g.pos.y).toBeGreaterThan(-0.1);
    expect(r.of('grenadeBurst')).toHaveLength(1);
  });
  it('telhado só decorativo também segura a granada, mas não tiros nem visão', () => {
    const r = new Range((b) => b.deco([0, 4, 0], [20, 0.2, 20], 'corrugated')), g = r.toss('smoke', at(0, 1.6, 0), at(0, 14, 0));
    r.run(2, () => expect(g.pos.y).toBeLessThan(4));
    expect(r.of('grenadeBounce')[0]!.surface).toBe('metal');
    expect(r.phys.clear(0, 1, 0, 0, 7, 0, SIGHT_MASK)).toBe(true);
  });
  it('em todas as fases, nenhum arremesso termina fora do cenário nem sem piso', () => {
    const solid = mask(G.WORLD, G.CLIP, G.GATE, SHELL);
    for (const level of allLevels()) {
      const phys = new PhysicsWorld(level), sys = new GrenadeSystem(phys, level), { min, max } = level.bounds, hit = newHit();
      phys.step();
      const spots = [level.start.p, ...level.spawns.filter((_, i) => i % 2 === 0).map((s) => s.p)];
      const bursts: P3[] = [];
      for (const [x, y, z] of spots) {
        for (let a = 0; a < 6; a++) for (const pitch of [-0.4, 0.2, 0.9]) {
          const { p, v } = launch({ ...hero({ yaw: (a / 6) * Math.PI * 2, pitch }), pos: at(x, y, z), eyeY: y + 1.64 }, 'long');
          sys.throw('frag', at(x, y + 1.64, z), p, v).fuse = 6;
        }
        for (let k = 0; k < 361; k++) for (const e of sys.update(DT)) if (e.type === 'grenadeBurst') bursts.push(e.p);
      }
      expect(bursts).toHaveLength(spots.length * 18);
      const lost = bursts.filter((b) => b.x < min[0] || b.x > max[0] || b.z < min[2] || b.z > max[2] || !phys.raycast(b.x, b.y + 0.02, b.z, 0, -1, 0, 1.5, solid, hit));
      expect(lost, level.id).toEqual([]);
      phys.dispose();
    }
  }, 60_000);
});

describe('estouro', () => {
  it('explosiva e de luz estouram no pavio; a de fumaça, quando para', () => {
    const when = (id: GrenadeId): number => { const r = new Range(); r.toss(id, at(0, 1, 0), at(1, 0, 0)); let t = 0; while (!r.of('grenadeBurst').length && t < 9) { r.run(DT); t += DT; } return t; };
    expect(when('frag')).toBeCloseTo(1.6, 1);
    expect(when('flash')).toBeCloseTo(1.5, 1);
    expect(when('smoke')).toBeLessThan(GRENADES.smoke.fuse);
  });
  it('dano cai com a distância: letal perto, nada a sete metros', () => {
    const d = Array.from({ length: 15 }, (_, i) => blastDamage(i * 0.5));
    expect(d).toEqual([...d].sort((a, b) => b - a));
    expect(blastDamage(1)).toBeGreaterThan(260);
    expect(blastDamage(3)).toBeGreaterThan(100);
    expect(blastDamage(5)).toBeLessThan(50);
    expect(blastDamage(7)).toBe(0);
  });
  it('cobertura protege: inteira anula, meia parede reduz, e passar por cima dela fere', () => {
    const hurt = (h: number): number => blastOn(new Range((b) => { if (h) b.clip(-3, 0, -1.6, 3, h, -1.4, 'world'); }).phys, at(0, 0.2, 0), { pos: at(0, 0, -3), height: 1.76 });
    expect(hurt(0)).toBeGreaterThan(100);
    expect(hurt(3)).toBe(0);
    expect(hurt(0.7)).toBeGreaterThan(0);
    expect(hurt(0.7)).toBeLessThan(hurt(0));
  });
  it('encostada no piso ainda fere quem está de pé ao lado', () => {
    const r = new Range();
    r.toss('frag', at(0, 0.5, 0), at(0, 0, 0)); r.run(1.7);
    expect(blastOn(r.phys, r.of('grenadeBurst')[0]!.p, { pos: at(2.5, 0, 0), height: 1.76 })).toBeGreaterThan(120);
  });
  it('quem vê a explosiva perto percebe o perigo; atrás de parede ou longe, não', () => {
    const r = new Range((b) => b.clip(1, 0, -4, 1.2, 4, 4, 'world'));
    r.toss('frag', at(0, 0.3, 0), at(0, 0, 0)); r.run(0.2);
    expect(r.sys.threat(at(-3, 1.6, 0))).toBeNull();
    r.run(0.3);
    expect(r.sys.threat(at(-3, 1.6, 0))).not.toBeNull();
    expect(r.sys.threat(at(3, 1.6, 0))).toBeNull();
    expect(r.sys.threat(at(-12, 1.6, 0))).toBeNull();
  });
});

describe('clarão', () => {
  const eye = at(0, 1.6, 0);
  it('cega pela distância e pelo ângulo do olhar', () => {
    const look = (yaw: number, d = 4): number => flashStrength(d, facing(yaw, 0, eye, at(0, 1.6, -d)));
    expect(look(0)).toBeCloseTo(1, 2);
    expect(look(0.7)).toBeGreaterThan(0.8);
    expect(look(Math.PI / 2)).toBeLessThan(0.3);
    expect(look(Math.PI)).toBeLessThan(0.15);
    expect(look(0, 12)).toBeLessThan(look(0, 6));
    expect(look(0, 20)).toBe(0);
  });
  it('atordoa de dois a quatro segundos, ou nada', () => {
    expect(stunSeconds(1)).toBe(4);
    expect(stunSeconds(0.2)).toBeGreaterThan(2);
    expect(stunSeconds(0.1)).toBe(0);
  });
  it('a visão volta sem piscar', () => {
    for (const k of [0.2, 0.6, 1]) {
      const curve = Array.from({ length: 300 }, (_, i) => blindness(i / 60, k));
      expect(curve).toEqual([...curve].sort((a, b) => b - a));
      expect(blindness(blindSeconds(k), k)).toBe(0);
    }
    expect(blindness(0, 1)).toBe(1);
  });
});

describe('fumaça', () => {
  const cloud = (build?: (b: LevelBuilder) => void): Range => { const r = new Range(build); r.toss('smoke', at(0, 0.3, 0), at(0, 0, 0)); return r.run(3); };
  it('esconde nos dois sentidos e só pelo tempo previsto', () => {
    const r = cloud(), a = at(-8, 1.6, 0), b = at(8, 1.6, 0);
    expect(r.sys.blocksSight(a, b)).toBe(true);
    expect(r.sys.blocksSight(b, a)).toBe(true);
    expect(r.sys.blocksSight(at(-8, 1.6, 5), at(8, 1.6, 5))).toBe(false);
    r.run(GRENADES.smoke.duration);
    expect(r.sys.clouds).toHaveLength(0);
    expect(r.sys.blocksSight(a, b)).toBe(false);
  });
  it('dentro dela, só se enxerga quem está colado', () => {
    const r = cloud();
    expect(r.sys.blocksSight(at(0, 1.6, 0), at(0, 1.6, -1))).toBe(false);
    expect(r.sys.blocksSight(at(0, 1.6, 0), at(0, 1.6, -2.5))).toBe(true);
    expect(r.sys.blocksSight(at(0, 1.6, 0), at(0, 1.6, -9))).toBe(true);
  });
  it('parede segura a nuvem: a sala ao lado continua limpa', () => {
    const wall = (b: LevelBuilder): void => { b.clip(1, 0, -20, 1.2, 6, 20, 'world'); };
    const a = at(2.2, 1.6, -7), b = at(2.2, 1.6, 7);
    expect(cloud(wall).sys.blocksSight(a, b)).toBe(false);
    expect(cloud().sys.blocksSight(a, b)).toBe(true);
  });
  it('contorna caixa e passa por porta', () => {
    const box = cloud((b) => b.clip(1, 0, -0.6, 2, 1.3, 0.6, 'world')).sys.clouds[0]!, door = cloud((b) => { b.clip(1, 0, -20, 1.2, 6, -0.6, 'world'); b.clip(1, 0, 0.6, 1.2, 6, 20, 'world'); }).sys.clouds[0]!;
    expect(box.sample(2.6, 0.6, 0)).toBeGreaterThan(0.5);
    expect(door.sample(2, 1, 0)).toBeGreaterThan(0.5);
  });
});

describe('cinto e mão', () => {
  it('respeita o limite de cada tipo', () => {
    const b = new GrenadeBelt({ frag: 5, smoke: 1, flash: 9 });
    expect(b.count).toEqual({ frag: 1, smoke: 1, flash: 2 });
    expect(b.add('flash', 1)).toBe(0);
    expect(new GrenadeBelt({ flash: -3 }).empty).toBe(true);
  });
  it('a tecla passa só pelas que existem, e a escolha muda quando o tipo acaba', () => {
    const b = new GrenadeBelt({ smoke: 1, flash: 2 });
    expect(b.selected).toBe('smoke');
    b.cycle(); expect(b.selected).toBe('flash');
    b.cycle(); expect(b.selected).toBe('smoke');
    expect(b.take()).toBe('smoke');
    expect(b.selected).toBe('flash');
    expect([b.take(), b.take(), b.take()]).toEqual(['flash', 'flash', null]);
    expect(b.used).toEqual({ frag: 0, smoke: 1, flash: 2 });
  });
  const play = (h: GrenadeHand, seconds: number, long: boolean, short: boolean): string[] => {
    const out: string[] = [];
    for (let i = 0; i < Math.round(seconds / DT); i++) { const e = h.update(DT, long, short); if (e.pin) out.push('pin'); if (e.release) out.push(e.release); if (e.done) out.push('done'); }
    return out;
  };
  it('segurar guarda a granada; soltar arremessa uma vez', () => {
    const h = new GrenadeHand();
    expect(play(h, 2, true, false)).toEqual(['pin']);
    expect(play(h, 1, false, false)).toEqual(['long', 'done']);
    expect([...play(h, 0.5, false, true), ...play(h, 1, false, false)]).toEqual(['pin', 'short', 'done']);
  });
  it('toque rápido espera o pino sair', () => {
    const h = new GrenadeHand();
    expect(play(h, DT, true, false)).toEqual(['pin']);
    expect(play(h, PIN_TIME - 0.05, false, false)).toEqual([]);
    expect(play(h, 1, false, false)).toEqual(['long', 'done']);
  });
  it('arremesso direto dispensa o botão, e guardar cancela', () => {
    const h = new GrenadeHand();
    h.hurry();
    expect(play(h, PIN_TIME + THROW_TIME + 0.1, false, false)).toEqual(['pin', 'long', 'done']);
    play(h, 0.5, true, false); h.cancel();
    expect(play(h, 1, false, false)).toEqual([]);
  });
  it('preços: um cinto cheio cabe no que uma fase rende', () => {
    const full = GRENADE_LIST.reduce((n, g) => n + g.cost * g.max, 0);
    // Repetir a primeira fase paga metade dos objetivos e da conclusão.
    const l = getLevel(0), repeat = (l.objectives.reduce((n, o) => n + o.reward, 0) + l.reward) / 2;
    expect(full).toBeLessThan(repeat);
    expect(GRENADE_LIST.every((g) => g.requiresLevel === 0 && g.cost > 0)).toBe(true);
  });
});
