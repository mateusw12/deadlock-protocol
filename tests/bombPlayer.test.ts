import { beforeAll, describe, expect, it, vi } from 'vitest';
import { emptyInput, type PlayerInput, type SimEvent } from '../src/core/events';
import { initPhysics } from '../src/core/physics';
import { Simulation } from '../src/core/Simulation';
import { GEAR } from '../src/data/gear';
import { GRENADES } from '../src/data/grenades';
import { computeStats } from '../src/data/stats';
import { WEAPONS } from '../src/data/weapons';
import type { Enemy } from '../src/enemies/Enemy';
import { getLevel } from '../src/levels';
import { ARENAS, inside, middle } from '../src/match/bomb/arenas';
import { CATALOG, outfit, unfit } from '../src/match/bomb/arsenal';
import type { Bomb, Side, Site } from '../src/match/bomb/BombMatch';
import { bombLevel } from '../src/match/bomb/config';
import type { Wallet } from '../src/match/bomb/Wallet';
import { DEFUSE_TIME, KIT, KIT_PRICE, KIT_TIME, PLANT_TIME, START_MONEY } from '../src/match/bomb/rules';

// Cada cena monta o cenário inteiro; com a máquina ocupada, o limite padrão é curto.
vi.setConfig({ testTimeout: 30_000 });
beforeAll(() => initPhysics());

const arena = ARENAS.warehouse!;
const ZERO = { x: 0, y: 0, z: 0 };

/** Partida com o jogador no lugar 0 e os bots só quando o teste deixa. */
class Play {
  readonly sim: Simulation;
  readonly input: PlayerInput = emptyInput();
  readonly events: SimEvent[] = [];
  /** Bots parados e sem reação. */
  frozen = true;

  constructor(side: Side, seed = 6) {
    this.sim = new Simulation(bombLevel(getLevel(0), 'normal'), { primary: null, stats: { ...computeStats({}), startArmor: 0 } }, seed, { mode: 'bomb', level: 0, skill: 'normal', side, friendlyFire: false, watch: false });
  }
  get bomb() { return this.sim.bomb!; }
  get rules() { return this.bomb.rules; }
  get me() { return this.sim.player; }
  bots(mates: boolean): Enemy[] { return this.sim.enemies.filter((e) => e.alive && (e.team === 0) === mates); }
  run(seconds: number, until: () => boolean = () => false): boolean {
    for (let i = 0; i < Math.round(seconds * 60); i++) {
      if (this.frozen) for (const e of this.sim.enemies) if (e.alive) e.stunned = 1;
      this.sim.step(this.input);
      this.events.push(...this.sim.drain());
      if (until()) return true;
    }
    return false;
  }
  live(): this { this.run(20, () => this.rules.phase === 'live'); return this; }
  /** Põe a bomba onde o teste precisa. */
  give(b: Bomb): void { this.rules.bomb = b; }
  stand(at: { x: number; y: number; z: number }): void { Object.assign(this.me.pos, { x: at.x, y: at.y + 0.02, z: at.z }); this.run(0.2); }
  drop(list: readonly Enemy[], by: Enemy | null = null): void { for (const e of list) this.sim.hurtEnemy(e.id, 9999, false, e.pos, ZERO, false, by ? { who: by, weapon: by.def.weapon } : undefined); }
  die(): void {
    const by = this.bots(false)[0]!;
    (this.sim as unknown as { me: { safe: boolean } }).me.safe = false;
    (this.sim as unknown as { hurtPlayer(h: object, n: number, from: object, at: undefined, dir: object, by: object): void }).hurtPlayer(this.sim.humans[0]!, 9999, by.pos, undefined, { x: 0, y: 0, z: 1 }, { who: by, weapon: by.def.weapon });
  }
  /** Bomba plantada pela regra, no meio do ponto. */
  planted(site: Site): void {
    const at = middle(this.sim.nav, arena.sites[site]), by = this.rules.members.find((m) => this.rules.sideOf(m.team) === 'attack')!.id;
    this.give({ state: 'carried', by });
    this.rules.plant(by, site, at);
    this.rules.update(PLANT_TIME);
    this.run(1 / 60);
    expect(this.rules.phase).toBe('planted');
  }
  refused(id: string) { return this.bomb.offers.find((o) => o.id === id)!.refused; }
}
const mid = (p: Play, s: Site) => middle(p.sim.nav, arena.sites[s]);

describe('equipamento', () => {
  it('de cada tipo vale o último comprado, e o colete melhor cobre o outro', () => {
    expect(outfit([])).toEqual({ primary: null, sidearm: 'pistol', vest: null, grenades: { frag: 0, smoke: 0, flash: 0 } });
    expect(outfit(['smg', 'revolver', 'vest', 'flash', 'carbine', 'flash', KIT, 'military'])).toEqual({ primary: 'carbine', sidearm: 'revolver', vest: 'military', grenades: { frag: 0, smoke: 0, flash: 2 } });
  });
  it('recusa o que já tem, o que não cabe e kit para o ataque', () => {
    expect([unfit(KIT, [], 'attack'), unfit(KIT, [], 'defense'), unfit(KIT, [KIT], 'defense')]).toEqual(['side', null, 'owned']);
    expect([unfit('vest', ['military'], 'attack'), unfit('military', ['vest'], 'attack'), unfit('pistol', [], 'attack')]).toEqual(['owned', null, 'owned']);
    expect([unfit('flash', ['flash'], 'attack'), unfit('flash', ['flash', 'flash'], 'attack')]).toEqual([null, 'owned']);
    // Trocar de arma e voltar atrás é outra compra.
    expect([unfit('smg', ['smg', 'carbine'], 'attack'), unfit('carbine', ['smg', 'carbine'], 'attack')]).toEqual([null, 'owned']);
  });
  it('a vitrine tem armas de fogo, coletes, granadas e kit, sem item repetido nem de graça', () => {
    const ids = CATALOG.map((c) => c.id);
    expect(new Set(ids).size).toBe(ids.length);
    expect(CATALOG.every((c) => c.price > 0)).toBe(true);
    for (const id of ['carbine', 'minigun', 'revolver', 'vest', 'military', 'frag', KIT]) expect(ids).toContain(id);
    for (const id of ['pistol', 'knife', 'karambit', 'shield']) expect(ids).not.toContain(id);
  });
});

describe('fase de compra', () => {
  it('o jogador olha em volta, mas não anda, não pula e não atira', () => {
    const p = new Play('attack');
    p.run(0.2);
    const from = { ...p.me.pos };
    Object.assign(p.input, { forward: 1, right: 1, sprint: true, jump: true, fire: true, quick: true, yaw: 1.2 });
    p.run(2);
    expect(Math.hypot(p.me.pos.x - from.x, p.me.pos.y - from.y, p.me.pos.z - from.z)).toBeLessThan(0.05);
    expect([p.me.shots, p.me.yaw, p.input.quick]).toEqual([0, 1.2, false]);
    p.live();
    p.run(1);
    expect(Math.hypot(p.me.pos.x - from.x, p.me.pos.z - from.z)).toBeGreaterThan(1);
    expect(p.me.shots).toBeGreaterThan(0);
    p.sim.dispose();
  });

  it('compra veste na hora, desconta o dinheiro e avisa por que recusou', () => {
    const p = new Play('defense');
    p.run(0.1);
    expect([p.me.armor, p.me.weapon.def.id]).toEqual([0, 'pistol']);
    expect([p.refused('carbine'), p.refused(KIT), p.refused('vest')]).toEqual(['money', null, null]);
    expect(p.bomb.purchase('carbine')).toBe(false);
    expect(p.bomb.purchase(KIT)).toBe(true);
    expect([p.rules.money(0), p.refused(KIT), p.refused('vest')]).toEqual([START_MONEY - KIT_PRICE, 'owned', 'money']);
    (p.rules as unknown as { wallet: Wallet }).wallet.earn(0, 8000);
    for (const id of ['smg', 'vest', 'frag', 'carbine', 'military', 'revolver']) expect(p.bomb.purchase(id)).toBe(true);
    expect(p.me.slots.map((s) => s?.def.id)).toEqual(['carbine', 'revolver', 'knife']);
    expect([p.me.weapon.def.id, p.me.armor, p.me.belt.count.frag]).toEqual(['revolver', GEAR.military.armor, 1]);
    expect(p.rules.money(0)).toBe(START_MONEY - KIT_PRICE + 8000 - [WEAPONS.smg, GEAR.vest, GRENADES.frag, WEAPONS.carbine, GEAR.military, WEAPONS.revolver].reduce((n, i) => n + i.cost, 0));
    // Granada não mexe na arma da mão nem recarrega as outras.
    p.me.weapon.ammo = 1;
    expect(p.bomb.purchase('flash')).toBe(true);
    expect([p.me.weapon.def.id, p.me.weapon.ammo]).toEqual(['revolver', 1]);
    p.live();
    expect([p.refused('smoke'), p.bomb.purchase('smoke')]).toEqual(['closed', false]);
    p.sim.dispose();
  });
});

describe('plantar', () => {
  it('segurar por três segundos dentro do ponto planta; andar não interrompe, soltar recomeça', () => {
    const p = new Play('attack').live();
    p.give({ state: 'carried', by: 0 });
    p.input.interact = true;
    p.run(1);
    expect([p.bomb.chance, p.rules.action]).toEqual([null, null]);
    p.input.interact = false;
    p.stand(mid(p, 'A'));
    expect(p.bomb.chance).toBe('plant');
    const from = { ...p.me.pos };
    Object.assign(p.input, { interact: true, forward: 1, fire: true });
    p.run(PLANT_TIME - 0.5);
    expect(p.rules.action).toMatchObject({ kind: 'plant', by: 0 });
    expect(p.me.shots).toBe(0);
    expect(Math.hypot(p.me.pos.x - from.x, p.me.pos.z - from.z)).toBeLessThan(0.05);
    Object.assign(p.input, { interact: false, forward: 0, fire: false });
    p.run(0.1);
    expect(p.rules.action).toBeNull();
    const cash = p.rules.money(0);
    p.input.interact = true;
    p.run(PLANT_TIME - 0.5);
    expect(p.rules.phase).toBe('live');
    p.run(0.7);
    expect([p.rules.phase, p.rules.bomb]).toMatchObject(['planted', { site: 'A' }]);
    expect(p.rules.money(0)).toBeGreaterThan(cash);
    p.sim.dispose();
  });

  it('empurrado por uma explosão, o plantio recomeça', () => {
    const p = new Play('attack').live();
    p.give({ state: 'carried', by: 0 });
    p.stand(mid(p, 'B'));
    p.input.interact = true;
    p.run(2);
    expect(p.rules.action!.progress).toBeGreaterThan(0.6);
    p.me.shove(3, 1, 0);
    p.run(0.1);
    expect(p.rules.action).toBeNull();
    p.sim.dispose();
  });

  it('a bomba caída é recolhida ao passar por cima, só pelo ataque', () => {
    for (const side of ['attack', 'defense'] as const) {
      const p = new Play(side).live(), at = mid(p, 'A');
      p.give({ state: 'dropped', at });
      p.stand({ ...at, x: at.x + 0.6 });
      expect(p.rules.bomb).toEqual(side === 'attack' ? { state: 'carried', by: 0 } : { state: 'dropped', at });
      p.sim.dispose();
    }
  });
});

describe('desarmar', () => {
  it.each([[false, DEFUSE_TIME], [true, KIT_TIME]])('com kit: %s, leva %i segundos', (kit, seconds) => {
    const p = new Play('defense');
    p.run(0.1);
    if (kit) expect(p.bomb.purchase(KIT)).toBe(true);
    p.live();
    p.drop(p.bots(true), p.bots(false)[0]!);
    p.planted('A');
    p.drop(p.bots(false));
    const at = mid(p, 'A');
    p.stand({ ...at, x: at.x + 3 });
    expect(p.bomb.chance).toBeNull();
    p.stand({ ...at, x: at.x + 1 });
    expect(p.bomb.chance).toBe('defuse');
    p.input.interact = true;
    p.run(seconds - 0.3);
    expect(p.rules.phase).toBe('planted');
    p.run(0.5);
    expect(p.rules.phase).toBe('ended');
    expect(p.events.filter((e) => e.type === 'bomb').map((e) => e.event)).toContainEqual({ type: 'defused', by: 0 });
    p.sim.dispose();
  });

  it('com o jogador desarmando, nenhum bot toma o lugar e o ataque corre até ele', () => {
    const p = new Play('defense', 8);
    p.live();
    p.planted('B');
    const at = mid(p, 'B'), [foe] = p.bots(false);
    p.stand({ ...at, x: at.x + 1 });
    p.input.interact = true;
    p.run(0.5);
    // Só um atacante, sem ver ninguém: o que importa é a ordem que ele recebe.
    p.drop(p.bots(false).slice(1));
    p.drop(p.bots(true).slice(1), foe!);
    p.run(1);
    expect(p.rules.action).toMatchObject({ kind: 'defuse', by: 0 });
    const goal = p.bomb.goal(foe!);
    if (goal) expect(Math.hypot(goal.x - at.x, goal.z - at.z)).toBeLessThan(0.1);
    expect(foe!.orders).toMatchObject({ stay: false, look: at });
    p.sim.dispose();
  });
});

describe('time e jogador', () => {
  it.each(['A', 'B'] as const)('com a bomba na mão do jogador, os bots entram no ponto %s junto com ele', (site) => {
    const p = new Play('attack', 9).live();
    p.give({ state: 'carried', by: 0 });
    p.run(1);
    p.stand(mid(p, site));
    p.run(1);
    for (const b of p.bots(true)) { const g = p.bomb.goal(b)!; expect(Math.hypot(g.x - mid(p, site).x, g.z - mid(p, site).z)).toBeLessThan(16); }
    p.sim.dispose();
  });
});

describe('de uma rodada para outra', () => {
  /** Encerra a rodada com vitória do time do jogador. */
  const next = (p: Play, how: () => void): void => { const r = p.rules.round; how(); p.run(30, () => p.rules.round > r); };

  it('quem sobrevive mantém o que tem, menos a granada gasta', () => {
    const p = new Play('attack');
    p.run(0.1);
    expect([p.bomb.purchase('flash'), p.bomb.purchase('flash'), p.bomb.purchase('smoke')]).toEqual([true, true, true]);
    p.live();
    p.input.pitch = -1;
    p.input.quick = true;
    p.run(1.2);
    expect(p.me.belt.total).toBe(2);
    next(p, () => p.drop(p.bots(false)));
    expect(p.rules.members[0]!.items).toHaveLength(2);
    expect(p.me.belt.total).toBe(2);
    expect(p.bomb.purchase('smg')).toBe(true);
    next(p, () => { p.live(); p.drop(p.bots(false)); });
    expect(p.me.weapon.def.id).toBe('smg');
    p.sim.dispose();
  });

  it('quem morre volta só com a pistola, na base e olhando para o mapa', () => {
    const p = new Play('attack');
    p.run(0.1);
    p.bomb.purchase('vest');
    p.live();
    p.die();
    expect(p.me.alive).toBe(false);
    p.input.yaw = 99;
    next(p, () => p.drop(p.bots(false)));
    p.run(1 / 60);
    expect([p.me.alive, p.me.armor, p.me.weapon.def.id, inside(arena.bases.attack, p.me.pos)]).toEqual([true, 0, 'pistol', true]);
    expect(p.input.yaw).toBeCloseTo(p.me.yaw);
    expect(p.input.yaw).not.toBe(99);
    expect(p.bomb.watching).toBeNull();
    p.sim.dispose();
  });
});

describe('assistir', () => {
  it('caído, vê um aliado depois de dois segundos; atirar passa ao próximo e mirar volta', () => {
    const p = new Play('attack').live();
    p.input.fire = true;
    p.run(0.1);
    p.die();
    p.run(1.8);
    expect(p.bomb.watching).toBeNull();
    p.run(0.4);
    const first = p.bomb.watching!;
    expect([first.team, first.alive]).toEqual([0, true]);
    expect(p.input.yaw).toBe(first.yaw);
    p.input.fire = false; p.run(0.1);
    const seen = new Set([first.id]);
    for (let i = 0; i < 3; i++) { p.input.fire = true; p.run(0.3); p.input.fire = false; p.run(0.1); seen.add(p.bomb.watching!.id); }
    expect(seen.size).toBe(4);
    const last = p.bomb.watching!;
    p.input.fire = true; p.run(0.1); p.input.fire = false; p.run(0.1);
    expect(p.bomb.watching).toBe(first);
    p.input.aim = true; p.run(0.1); p.input.aim = false; p.run(0.1);
    expect(p.bomb.watching).toBe(last);
    // O assistido cai: a câmera fica nele um instante e passa a outro.
    p.drop([last], p.bots(false)[0]!);
    p.run(1);
    expect(p.bomb.watching).toBe(last);
    p.run(1);
    expect(p.bomb.watching).not.toBe(last);
    expect(p.bomb.watching!.alive).toBe(true);
    p.sim.dispose();
  });

  it('sem aliado de pé, a câmera fica onde está', () => {
    const p = new Play('attack').live();
    p.die();
    p.planted('A');
    p.drop(p.bots(true), p.bots(false)[0]!);
    p.run(4);
    expect(p.bomb.watching?.alive ?? false).toBe(false);
    expect(p.me.alive).toBe(false);
    p.sim.dispose();
  });
});
