import { beforeAll, describe, expect, it } from 'vitest';
import { emptyInput, type SimEvent } from '../src/core/events';
import { initPhysics } from '../src/core/physics';
import { Simulation } from '../src/core/Simulation';
import { GEAR } from '../src/data/gear';
import { computeStats } from '../src/data/stats';
import { WEAPONS } from '../src/data/weapons';
import type { Enemy } from '../src/enemies/Enemy';
import { getLevel } from '../src/levels';
import { ARENAS, inside, siteAt } from '../src/match/bomb/arenas';
import { fighterDef, shopping } from '../src/match/bomb/arsenal';
import type { BombEvent } from '../src/match/bomb/BombMatch';
import { bombLevel, type BombConfig } from '../src/match/bomb/config';
import { BUY_TIME, KIT, KIT_TIME, MAX_MONEY, START_MONEY, WIN_ROUNDS } from '../src/match/bomb/rules';

beforeAll(() => initPhysics());

const arena = ARENAS.warehouse!;
const open = (seed: number, o: Partial<BombConfig> = {}): Simulation => new Simulation(bombLevel(getLevel(o.level ?? 0), 'normal'), { primary: null, stats: computeStats({}) }, seed, { mode: 'bomb', level: 0, skill: 'normal', side: 'attack', friendlyFire: false, watch: true, ...o });
const bombs = (list: readonly SimEvent[]): BombEvent[] => list.flatMap((e) => (e.type === 'bomb' ? [e.event] : []));
const FAR = { x: 0, y: 0, z: 0 };
/** Quem está em campo por um dos lados. */
const side = (sim: Simulation, attack: boolean): Enemy[] => sim.enemies.filter((e) => e.alive && (e.team === sim.bomb!.rules.attacker) === attack);
const fell = (sim: Simulation, list: readonly Enemy[], by: Enemy): void => { for (const e of list) sim.hurtEnemy(e.id, 9999, false, e.pos, FAR, false, { who: by, weapon: by.def.weapon }); };
/** Avança até o evento pedido ou até o limite de segundos. */
function until<T extends BombEvent['type']>(sim: Simulation, type: T, seconds: number, each?: () => void): Extract<BombEvent, { type: T }> | null {
  const input = emptyInput();
  for (let i = 0; i < seconds * 60; i++) {
    sim.step(input);
    each?.();
    const hit = bombs(sim.drain()).find((e): e is Extract<BombEvent, { type: T }> => e.type === type);
    if (hit) return hit;
  }
  return null;
}
/** Passa da compra para a rodada valendo. */
function start(sim: Simulation): void {
  const input = emptyInput();
  while (sim.bomb!.rules.phase === 'buy') sim.step(input);
  sim.drain();
}

describe('compras dos bots', () => {
  it('sem dinheiro para arma, a primeira rodada é de pistola e colete', () => {
    for (let seat = 0; seat < 5; seat++) expect(shopping(seat, START_MONEY, [], 'attack')).toEqual([{ id: 'vest', price: GEAR.vest.cost }]);
    expect(fighterDef(['vest'], 'rust')).toMatchObject({ weapon: 'pistol', health: 100, armor: GEAR.vest.armor, body: 'rust_scout' });
  });
  it('nunca gasta mais do que tem e não recompra o que carrega', () => {
    for (const side of ['attack', 'defense'] as const) for (let seat = 0; seat < 5; seat++) for (let money = 0; money <= MAX_MONEY; money += 150) {
      const first = shopping(seat, money, [], side), spent = first.reduce((n, p) => n + p.price, 0), items = first.map((p) => p.id);
      expect(spent).toBeLessThanOrEqual(money);
      expect(new Set(items).size).toBe(items.length);
      for (const p of shopping(seat, MAX_MONEY, items, side)) expect(items).not.toContain(p.id);
    }
  });
  it('só a defesa compra kit, e dois garantem o deles já na primeira rodada', () => {
    const has = (seat: number, money: number, side: 'attack' | 'defense'): boolean => shopping(seat, money, [], side).some((p) => p.id === KIT);
    expect([0, 1, 2, 3, 4].map((s) => has(s, START_MONEY, 'defense'))).toEqual([true, false, false, true, false]);
    expect([0, 1, 2, 3, 4].every((s) => has(s, MAX_MONEY, 'defense') && !has(s, MAX_MONEY, 'attack'))).toBe(true);
  });
  it('com dinheiro sobrando compram a giratória, e a escopeta de bombear só defendendo', () => {
    const gun = (seat: number, side: 'attack' | 'defense'): string => shopping(seat, MAX_MONEY, [], side)[0]!.id;
    expect([gun(4, 'attack'), gun(4, 'defense'), gun(3, 'attack'), gun(3, 'defense')]).toEqual(['minigun', 'minigun', 'pdw', 'pump']);
    expect(shopping(4, WEAPONS.minigun.cost, ['lmg', 'vest'], 'attack').map((p) => p.id)).toEqual(['minigun']);
    expect([fighterDef(['minigun'], 'police'), fighterDef(['pump'], 'rust')]).toMatchObject([{ weapon: 'minigun', body: 'police_heavy' }, { weapon: 'pump', body: 'rust_scout' }]);
  });
  it('quem guardou arma fraca troca pela melhor quando pode', () => {
    expect(shopping(0, WEAPONS.carbine.cost, ['smg', 'vest'], 'defense').map((p) => p.id)).toEqual(['carbine']);
    expect(fighterDef(['smg', 'vest', 'carbine'], 'police')).toMatchObject({ weapon: 'carbine', armor: GEAR.vest.armor });
  });
});

describe('rodada', () => {
  it('na compra, cada time fica parado e protegido na própria base', () => {
    const sim = open(3), input = emptyInput(), from = new Map(sim.enemies.map((e) => [e.id, { ...e.pos }]));
    expect(sim.enemies).toHaveLength(10);
    for (let i = 0; i < (BUY_TIME - 0.5) * 60; i++) sim.step(input);
    for (const e of sim.enemies) {
      expect(inside(arena.bases[e.team === 0 ? 'attack' : 'defense'], e.pos)).toBe(true);
      expect(Math.hypot(e.pos.x - from.get(e.id)!.x, e.pos.z - from.get(e.id)!.z)).toBeLessThan(0.6);
    }
    const [a] = side(sim, true), [d] = side(sim, false);
    fell(sim, [d!], a!);
    expect(d!.alive).toBe(true);
    sim.dispose();
  });

  it.each([4, 21, 22, 23, 24, 25])('sem defesa no caminho, o ataque leva a bomba a um ponto e planta (semente %i)', (seed) => {
    const sim = open(seed);
    start(sim);
    // Um defensor fica vivo e fora do jogo, para a rodada não acabar por eliminação.
    const [last, ...rest] = side(sim, false);
    fell(sim, rest, side(sim, true)[0]!);
    const e = until(sim, 'planted', 70, () => { last!.stun(5); });
    expect(e).not.toBeNull();
    expect(siteAt(arena, e!.at)).toBe(e!.site);
    sim.dispose();
  }, 30_000);

  it('quem carrega cai: a bomba fica no chão e outro atacante a recolhe', () => {
    const sim = open(5), { rules } = sim.bomb!;
    start(sim);
    const [d, ...rest] = side(sim, false);
    fell(sim, rest, side(sim, true)[0]!);
    const holder = rules.bomb.state === 'carried' ? rules.bomb.by : -1;
    fell(sim, [sim.bomb!.bodyOf(holder) as Enemy], d!);
    expect(rules.bomb.state).toBe('dropped');
    const e = until(sim, 'picked', 20, () => { d!.stun(5); });
    expect(e).not.toBeNull();
    expect(e!.by).not.toBe(holder);
    sim.dispose();
  }, 30_000);

  it('plantada e sem atacantes, a defesa que sobrou desarma', () => {
    const sim = open(4), { rules } = sim.bomb!;
    start(sim);
    const [d, ...rest] = side(sim, false);
    fell(sim, rest, side(sim, true)[0]!);
    expect(until(sim, 'planted', 70, () => { d!.stun(5); })).not.toBeNull();
    d!.stunned = 0;
    const t = sim.time;
    fell(sim, side(sim, true), d!);
    const e = until(sim, 'roundEnd', 41);
    expect(e).toMatchObject({ side: 'defense', reason: 'defuse' });
    expect(sim.time - t).toBeGreaterThan(KIT_TIME);
    expect(rules.score[1]).toBe(1);
    sim.dispose();
  }, 30_000);

  it('o jogador ocupa um lugar no time, cai de vez na rodada e volta na seguinte', () => {
    const sim = open(6, { watch: false }), { rules } = sim.bomb!;
    expect([sim.enemies.length, sim.player.alive, inside(arena.bases.attack, sim.player.pos)]).toEqual([9, true, true]);
    start(sim);
    const foe = side(sim, false)[0]!;
    (sim as unknown as { hurtPlayer(h: object, n: number, from: object, at: undefined, dir: object, by: object): void }).hurtPlayer(sim.humans[0]!, 9999, foe.pos, undefined, { x: 0, y: 0, z: 1 }, { who: foe, weapon: foe.def.weapon });
    expect([sim.player.alive, rules.members[0]!.alive]).toEqual([false, false]);
    expect(sim.drain().filter((e) => e.type === 'kill')).toMatchObject([{ victim: 0 }]);
    expect(until(sim, 'round', 160)).toMatchObject({ round: 2 });
    expect([sim.player.alive, rules.members[0]!.alive, inside(arena.bases.attack, sim.player.pos)]).toEqual([true, true, true]);
    sim.dispose();
  }, 40_000);
});

/** Partidas inteiras só de bots. O equilíbrio fino foi medido em centenas de rodadas; aqui só se pega o que quebrar feio. */
it.each([[0, 11], [0, 14], [2, 11], [2, 14]])('partida só de bots, cenário %i, semente %i: vai até o fim, com vitórias dos dois lados', async (level, seed) => {
  const arena = ARENAS[getLevel(level).id]!, sim = open(seed, { level, side: seed % 2 ? 'attack' : 'defense' }), { rules } = sim.bomb!, input = emptyInput();
  const wins = { attack: 0, defense: 0 }, rest = new Map<number, { x: number; z: number; t: number }>(), astray = new Set<number>();
  let planted = 0, off = 0, alone = 0, still = 0, over: BombEvent | null = null;
  for (let i = 0; sim.status === 'running' && sim.time < 2400; i++) {
    // Devolve a vez ao vitest: a partida inteira de uma vez trava a comunicação dele.
    if (i % 1200 === 0) await new Promise((r) => { setImmediate(r); });
    sim.step(input);
    for (const e of sim.drain()) {
      if (e.type === 'kill' && e.by !== null && rules.members[e.by]!.team === rules.members[e.victim]!.team) alone++;
      if (e.type !== 'bomb') continue;
      if (e.event.type === 'planted') { planted++; expect(siteAt(arena, e.event.at)).toBe(e.event.site); }
      if (e.event.type === 'roundEnd') { wins[e.event.side]++; }
      if (e.event.type === 'matchEnd') over = e.event;
    }
    if (i % 30) continue;
    for (const e of sim.enemies) {
      if (!e.alive) continue;
      if (sim.nav.nearest(e.pos.x, e.pos.y, e.pos.z, 0.5, 0.7) >= 0) astray.delete(e.id); else if (astray.has(e.id)) off++; else astray.add(e.id);
      // Preso é ter para onde ir e não sair do lugar, sem adversário à vista.
      const r = rest.get(e.id), goal = rules.phase === 'live' || rules.phase === 'planted' ? sim.bomb!.goal(e) : null;
      if (!r || !goal || e.seesTarget || Math.hypot(r.x - e.pos.x, r.z - e.pos.z) > 1) rest.set(e.id, { x: e.pos.x, z: e.pos.z, t: sim.time }); else still = Math.max(still, sim.time - r.t);
    }
  }
  expect(over).toMatchObject({ type: 'matchEnd' });
  expect(Math.max(...rules.score)).toBe(WIN_ROUNDS);
  expect({ off, alone }).toEqual({ off: 0, alone: 0 });
  expect(still).toBeLessThan(8);
  expect(planted).toBeGreaterThan(1);
  expect(Math.min(wins.attack, wins.defense)).toBeGreaterThan(0);
  sim.dispose();
}, 180_000);
