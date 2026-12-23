import { beforeAll, describe, expect, it, vi } from 'vitest';
import { emptyInput } from '../src/core/events';
import { initPhysics } from '../src/core/physics';
import { Rng } from '../src/core/rng';
import { Simulation } from '../src/core/Simulation';
import { computeStats } from '../src/data/stats';
import { getLevel } from '../src/levels';
import { CATALOG } from '../src/match/bomb/arsenal';
import { BombMatch } from '../src/match/bomb/BombMatch';
import { bombLevel, defaultBomb, parseBomb } from '../src/match/bomb/config';
import { nameOf, Tally } from '../src/match/bomb/Tally';
import { BUY_TIME } from '../src/match/bomb/rules';
import { SHELVES } from '../src/ui/BuyMenu';

vi.setConfig({ testTimeout: 30_000 });
beforeAll(() => initPhysics());
const P = { x: 0, y: 0, z: 0 };

describe('configuração guardada', () => {
  it('volta igual ao que foi salvo', () => {
    const c = { ...defaultBomb(), skill: 'hard', side: 'defense', friendlyFire: true };
    expect(parseBomb(JSON.stringify(c))).toEqual(c);
  });
  it('troca o que não serve pelo padrão', () => {
    for (const raw of [null, '', '{', '7', 'null', '[]', '{"skill":"x","side":"meio","friendlyFire":1,"watch":true}']) expect(parseBomb(raw)).toEqual(defaultBomb());
  });
});

function match() {
  const m = new BombMatch(new Rng(3), 'attack'), t = new Tally();
  const go = (dt: number): void => { m.update(dt); for (const e of m.drain()) t.on(e, m); };
  const kill = (by: number | null, victim: number, head = false): void => { t.kill(by, victim, head, m); m.kill(by, victim, P); };
  go(BUY_TIME);
  return { m, t, go, kill };
}

describe('números da partida', () => {
  it('conta abate, queda, cabeça e o prêmio da rodada', () => {
    const { m, t, go, kill } = match();
    for (const v of [5, 6, 7, 8]) kill(0, v, v === 5);
    kill(9, 1);
    kill(0, 9);
    go(0.01);
    expect(t.marks[0]).toMatchObject({ kills: 5, deaths: 0, heads: 1, survived: 1 });
    expect(t.marks[1]).toMatchObject({ deaths: 1, survived: 0 });
    expect(t.gains(0)).toEqual([{ what: 'kill', times: 5, total: 1500 }]);
    expect(t.rounds).toEqual([{ winner: 0, side: 'attack', reason: 'elimination' }]);
    expect([m.prizes, m.money(0)]).toEqual([[3000, 1400], 800 + 1500 + 3000]);
    expect(t.ranking(0)[0]).toBe(0);
  });
  it('aliado tira ponto e dinheiro', () => {
    const { t, kill } = match();
    kill(0, 1);
    expect([t.marks[0]!.kills, t.gains(0)]).toEqual([-1, [{ what: 'ally', times: 1, total: -300 }]]);
  });
  it('depois do fim da rodada não paga, mas quem cai perde o que levava', () => {
    const { m, t, go, kill } = match();
    for (const v of [5, 6, 7, 8, 9]) kill(0, v);
    go(0.01);
    const money = m.money(1);
    (m.members[2] as unknown as { items: string[] }).items = ['smg'];
    kill(1, 2);
    expect([m.money(1), m.members[2]!.items, m.members[2]!.alive, t.gains(1)]).toEqual([money, [], false, []]);
  });
  it('nomes mudam com o lado e o do jogador não', () => {
    const { m } = match();
    expect([nameOf(0, m, 0), nameOf(1, m, 0), nameOf(5, m, 0)]).toEqual(['Você', 'Fagulha', 'Moura']);
  });
});

it('a loja mostra todos os itens à venda, uma vez só', () => {
  expect(SHELVES.flatMap(([, ids]) => ids).sort()).toEqual(CATALOG.map((p) => p.id).sort());
});

it('a explosão mata quem está no ponto, dos dois times, e poupa quem está longe', () => {
  const sim = new Simulation(bombLevel(getLevel(0), 'normal'), { primary: null, stats: { ...computeStats({}), startArmor: 0 } }, 6, { mode: 'bomb', level: 0, skill: 'normal', side: 'attack', friendlyFire: false, watch: false });
  const { rules, tally } = sim.bomb!, input = emptyInput(), step = (): void => { for (const e of sim.enemies) if (e.alive) e.stunned = 1; sim.step(input); };
  while (rules.phase === 'buy') step();
  const at = { x: sim.player.pos.x, y: sim.player.pos.y, z: sim.player.pos.z }, far = sim.enemies.filter((e) => e.team === 1);
  rules.bomb = { state: 'planted', site: 'B', at };
  (rules as unknown as { enter(p: string, s: number): void }).enter('planted', 0.1);
  for (let i = 0; i < 20; i++) step();
  expect([rules.phase, sim.player.alive, tally.marks[0]!.deaths]).toEqual(['ended', false, 1]);
  expect(far.every((e) => e.alive)).toBe(true);
  expect(sim.drain().filter((e) => e.type === 'kill').every((e) => e.type === 'kill' && e.by === null && e.weapon === 'bomb')).toBe(true);
});
