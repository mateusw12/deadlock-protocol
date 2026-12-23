import { beforeAll, describe, expect, it } from 'vitest';
import { emptyInput, type SimEvent } from '../src/core/events';
import { initPhysics } from '../src/core/physics';
import { Simulation } from '../src/core/Simulation';
import { GEAR } from '../src/data/gear';
import { computeStats } from '../src/data/stats';
import { WEAPONS } from '../src/data/weapons';
import type { TargetView } from '../src/enemies/Enemy';
import { getLevel } from '../src/levels';
import { ALLY_FINE, KILL_PRIZE, KIT, MAX_MONEY, START_MONEY } from '../src/match/bomb/rules';
import { defaultMatch, freeLevel } from '../src/match/config';
import { STOCK } from '../src/match/FreeShop';
import type { Loadout } from '../src/player/Player';

beforeAll(() => initPhysics());

/** Partida livre com os bots parados. */
class Play {
  readonly sim: Simulation;
  readonly input = emptyInput();
  readonly events: SimEvent[] = [];
  constructor(gear: Partial<Loadout> = {}, friendlyFire = false) {
    this.sim = new Simulation(freeLevel(getLevel(0), 'normal'), { primary: 'smg', stats: computeStats({}), ...gear }, 9, { ...defaultMatch(), perTeam: 3, friendlyFire });
    for (const e of this.sim.enemies) e.update = () => undefined;
  }
  get shop() { return this.sim.humans[0]!.shop!; }
  get me() { return this.sim.player; }
  run(seconds = 0.1): void { for (let i = 0; i < Math.round(seconds * 60); i++) { this.sim.step(this.input); this.events.push(...this.sim.drain()); } }
  /** Compra pela mesma porta da tela. */
  buy(id: string): boolean { const ok = this.shop.purchase(id); this.run(); return ok; }
  refused(id: string) { return this.shop.offers.find((o) => o.id === id)!.refused; }
  private hurt(name: 'hurtEnemy' | 'hurtPlayer', ...a: unknown[]): void { (this.sim as unknown as Record<string, (...x: unknown[]) => void>)[name]!(...a); }
  kill(team: 0 | 1): void {
    const e = this.sim.enemies.find((q) => q.alive && q.team === team)!;
    e.safe = false;
    this.hurt('hurtEnemy', e.id, 9999, false, e.pos, { x: 0, y: 0, z: 1 }, false, { who: this.sim.humans[0]!.me, weapon: 'smg' });
    this.run();
  }
  fall(by: TargetView = this.sim.enemies.find((q) => q.alive && q.team === 1)!): void {
    const h = this.sim.humans[0]!;
    h.me.safe = false;
    this.hurt('hurtPlayer', h, 9999, by.pos, undefined, { x: 0, y: 0, z: 1 }, { who: by, weapon: 'smg' });
    this.run();
  }
}

describe('dinheiro', () => {
  it('começa no valor inicial, rende por adversário e desconta por aliado', () => {
    const p = new Play({}, true);
    expect(p.shop.money).toBe(START_MONEY);
    p.kill(1);
    expect(p.shop.money).toBe(START_MONEY + KILL_PRIZE);
    p.kill(0);
    expect(p.shop.money).toBe(START_MONEY + KILL_PRIZE - ALLY_FINE);
    p.sim.dispose();
  });
  it('fica entre zero e o teto, e cair sozinho não custa', () => {
    const p = new Play();
    p.fall(p.sim.humans[0]!.me);
    expect(p.me.alive).toBe(false);
    expect(p.shop.money).toBe(START_MONEY);
    for (let i = 0; i < 40; i++) p.shop.kill(false);
    expect(p.shop.money).toBe(MAX_MONEY);
    for (let i = 0; i < 40; i++) p.shop.kill(true);
    expect(p.shop.money).toBe(0);
    p.sim.dispose();
  });
  it('campanha não tem loja', () => {
    const sim = new Simulation(getLevel(0), { primary: 'smg', stats: computeStats({}) }, 1);
    expect(sim.humans[0]!.shop).toBeNull();
    sim.dispose();
  });
});

describe('compra', () => {
  it('a arma vem para a mão carregada e o dinheiro sai uma vez só', () => {
    const p = new Play();
    p.shop.money = 5000;
    expect(p.buy('carbine')).toBe(true);
    p.run(0.5);
    expect(p.me.weapon.def.id).toBe('carbine');
    expect(p.me.weapon.ammo).toBe(p.me.weapon.capacity);
    expect(p.shop.money).toBe(5000 - WEAPONS.carbine.cost);
    expect(p.events.filter((e) => e.type === 'switch')).toHaveLength(1);
    expect(p.refused('carbine')).toBe('owned');
    p.sim.dispose();
  });
  it('sem dinheiro não vende, e o kit não está à venda', () => {
    const p = new Play();
    expect(p.refused('minigun')).toBe('money');
    expect(p.buy('minigun')).toBe(false);
    expect(p.shop.money).toBe(START_MONEY);
    expect(STOCK.some((o) => o.id === KIT)).toBe(false);
    p.sim.dispose();
  });
  it('colete gasto volta à venda, e o simples não substitui o militar', () => {
    const p = new Play();
    p.shop.money = 9000;
    p.buy('military');
    expect(p.me.armor).toBe(computeStats({}).startArmor + GEAR.military.armor);
    expect([p.refused('military'), p.refused('vest')]).toEqual(['owned', 'owned']);
    p.me.armor = 10;
    expect(p.buy('military')).toBe(true);
    expect(p.me.armor).toBe(computeStats({}).startArmor + GEAR.military.armor);
    p.sim.dispose();
  });
  it('quem leva escudo não compra arma grande, mas compra pistola', () => {
    const p = new Play({ primary: null, shield: true });
    p.shop.money = 9000;
    expect(p.refused('carbine')).toBe('shield');
    expect(p.buy('revolver')).toBe(true);
    expect(p.me.weapon.def.id).toBe('revolver');
    p.sim.dispose();
  });
  it('compra feita no chão vale na volta, e arma, colete e granada não se perdem', () => {
    const p = new Play({ grenades: { frag: 1 } });
    p.shop.money = 9000;
    p.buy('vest');
    p.fall();
    expect([p.buy('carbine'), p.buy('smoke')]).toEqual([true, true]);
    p.run(4.2);
    expect(p.me.alive).toBe(true);
    expect(p.me.weapon.def.id).toBe('carbine');
    expect(p.me.armor).toBe(computeStats({}).startArmor + GEAR.vest.armor);
    expect(p.me.belt.count).toEqual({ frag: 1, smoke: 1, flash: 0 });
    // Só a granada do começo se repõe sozinha.
    p.me.belt.set({ frag: 0, smoke: 0, flash: 0 });
    p.fall();
    p.run(4.2);
    expect(p.me.belt.count).toEqual({ frag: 1, smoke: 0, flash: 0 });
    p.sim.dispose();
  });
});
