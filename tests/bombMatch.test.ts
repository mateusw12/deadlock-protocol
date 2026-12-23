import { describe, expect, it } from 'vitest';
import type { P3 } from '../src/core/events';
import { Rng } from '../src/core/rng';
import type { Team } from '../src/enemies/Enemy';
import { BombMatch, type BombEvent, type Side } from '../src/match/bomb/BombMatch';
import { BUY_TIME, DEFUSE_RANGE, DEFUSE_TIME, END_TIME, FUSE_TIME, KIT, KIT_PRICE, LIVE_TIME, PICKUP_RANGE, PLANT_TIME, START_MONEY } from '../src/match/bomb/rules';
import { Wallet } from '../src/match/bomb/Wallet';

const AT: P3 = { x: 1, y: 0, z: 2 };
const STEP = 1 / 60;
const other = (t: Team): Team => (t === 0 ? 1 : 0);
type Advance = (m: BombMatch, seconds: number) => void;
const leap: Advance = (m, s) => m.update(s);
const steps: Advance = (m, s) => { for (let i = 0; i < Math.round(s / STEP); i++) m.update(STEP); };
const both: [string, Advance][] = [['um passo grande', leap], ['passos de 1/60', steps]];

const start = (side: Side = 'attack', seed = 1): BombMatch => new BombMatch(new Rng(seed), side);
/** Já com a rodada valendo e sem eventos antigos. */
const live = (side: Side = 'attack', seed = 1): BombMatch => { const m = start(side, seed); m.update(BUY_TIME); m.drain(); return m; };
const team = (m: BombMatch, side: Side): Team => (side === 'attack' ? m.attacker : other(m.attacker));
const ids = (m: BombMatch, side: Side): number[] => m.members.filter((f) => f.team === team(m, side)).map((f) => f.id);
const carrier = (m: BombMatch): number => { if (m.bomb.state !== 'carried') throw new Error('ninguém carrega a bomba'); return m.bomb.by; };
const wipe = (m: BombMatch, side: Side): void => { for (const id of ids(m, side)) m.kill(null, id, AT); };
const planted = (side: Side = 'attack'): BombMatch => { const m = live(side); m.plant(carrier(m), 'A', AT); m.update(PLANT_TIME); return m; };
const only = <T extends BombEvent['type']>(list: readonly BombEvent[], type: T): Extract<BombEvent, { type: T }>[] => list.filter((e): e is Extract<BombEvent, { type: T }> => e.type === type);
/** Fim da rodada que acabou de sair. */
const result = (m: BombMatch): [Team, Side, string] | null => { const e = only(m.drain(), 'roundEnd').at(-1); return e ? [e.winner, e.side, e.reason] : null; };
/** Joga a rodada atual até a compra seguinte (ou o fim), com vitória do time pedido. */
const win = (m: BombMatch, t: Team): void => {
  if (m.phase === 'buy') m.update(m.left);
  wipe(m, m.sideOf(other(t)));
  m.update(0);
  m.update(END_TIME);
};

describe('fases', () => {
  it('compra, rodada, pausa e nova compra', () => {
    const m = start();
    expect([m.phase, m.left, m.round, m.sideOf(0), m.sideOf(1)]).toEqual(['buy', 15, 1, 'attack', 'defense']);
    m.update(BUY_TIME);
    expect([m.phase, m.left]).toEqual(['live', 105]);
    m.update(LIVE_TIME);
    expect([m.phase, m.left]).toEqual(['ended', 5]);
    m.update(END_TIME);
    expect([m.phase, m.left, m.round]).toEqual(['buy', 15, 2]);
  });
  it('o lado inicial do time 0 é escolhido, e quem ataca é a Ferrugem', () => {
    const m = new BombMatch(new Rng(1), 'defense');
    expect([m.sideOf(0), m.attacker, m.squads]).toEqual(['defense', 1, ['police', 'rust']]);
    expect(ids(m, 'attack')).toContain(carrier(m));
  });
  it('um dt grande gasta a sobra nas fases seguintes, sem pular nenhuma', () => {
    const m = start();
    m.update(BUY_TIME + LIVE_TIME + END_TIME + 4);
    expect(only(m.drain(), 'phase').map((e) => e.phase)).toEqual(['buy', 'live', 'ended', 'buy']);
    expect([m.phase, m.round]).toEqual(['buy', 2]);
    expect(m.left).toBeCloseTo(BUY_TIME - 4, 6);
  });
  it('dt negativo ou inválido não mexe no relógio', () => {
    const m = start();
    m.update(-3); m.update(NaN);
    expect([m.phase, m.left]).toEqual(['buy', BUY_TIME]);
  });
});

describe('fim da rodada', () => {
  it('ataque elimina a defesa antes de plantar', () => {
    const m = live(); wipe(m, 'defense'); m.update(0);
    expect(result(m)).toEqual([0, 'attack', 'elimination']);
    expect(m.score).toEqual([1, 0]);
  });
  it('ataque elimina a defesa depois de plantar', () => {
    const m = planted(); wipe(m, 'defense'); m.update(0);
    expect(result(m)).toEqual([0, 'attack', 'elimination']);
  });
  it('bomba explode', () => {
    const m = planted(); m.update(FUSE_TIME);
    const events = m.drain();
    expect(only(events, 'exploded')).toEqual([{ type: 'exploded', site: 'A', at: AT }]);
    expect(only(events, 'roundEnd')[0]).toMatchObject({ winner: 0, side: 'attack', reason: 'explosion' });
  });
  it('defesa desarma', () => {
    const m = planted(), [d] = ids(m, 'defense');
    expect(m.defuse(d!, 1)).toBe(true);
    m.update(DEFUSE_TIME);
    const events = m.drain();
    expect(only(events, 'defused')).toEqual([{ type: 'defused', by: d }]);
    expect(only(events, 'roundEnd')[0]).toMatchObject({ winner: 1, side: 'defense', reason: 'defuse' });
  });
  it('defesa elimina o ataque antes de plantar', () => {
    const m = live(); wipe(m, 'attack'); m.update(0);
    expect(result(m)).toEqual([1, 'defense', 'elimination']);
  });
  it('tempo acaba sem bomba plantada', () => {
    const m = live(); m.update(LIVE_TIME - 0.1);
    expect(m.phase).toBe('live');
    m.update(0.1);
    expect(result(m)).toEqual([1, 'defense', 'time']);
  });
  it('depois de plantada, eliminar o ataque não encerra: explode ou é desarmada', () => {
    const m = planted(), n = planted();
    for (const x of [m, n]) { wipe(x, 'attack'); x.update(1); expect(x.phase).toBe('planted'); }
    m.update(FUSE_TIME);
    expect(result(m)).toEqual([0, 'attack', 'explosion']);
    n.defuse(ids(n, 'defense')[0]!, 0); n.update(DEFUSE_TIME);
    expect(result(n)).toEqual([1, 'defense', 'defuse']);
  });
  it.each([['attack', 'defense'], ['defense', 'attack']] as const)('eliminação dupla, caindo antes: %s', (first, second) => {
    const m = live(); wipe(m, first); wipe(m, second); m.update(0);
    expect(result(m)).toEqual([1, 'defense', 'elimination']);
    const p = planted(); wipe(p, first); wipe(p, second); p.update(FUSE_TIME - 1);
    expect(p.phase).toBe('planted');
    p.update(1);
    expect(result(p)).toEqual([0, 'attack', 'explosion']);
  });
});

describe('mortes', () => {
  it('na compra ou repetidas são ignoradas, e na pausa não rendem prêmio', () => {
    const m = start(), [a] = ids(m, 'attack'), [d] = ids(m, 'defense');
    m.kill(a!, d!, AT);
    expect([m.members[d!]!.alive, m.money(a!)]).toEqual([true, 800]);
    m.update(BUY_TIME);
    m.kill(a!, d!, AT); m.kill(a!, d!, AT);
    expect([m.members[d!]!.alive, m.money(a!)]).toEqual([false, 1100]);
    m.update(LIVE_TIME);
    const before = m.money(a!);
    m.kill(a!, ids(m, 'defense')[1]!, AT);
    // Cair na pausa não rende nada a ninguém, mas a pessoa sai de campo.
    expect([m.alive(1), m.money(a!)]).toEqual([3, before]);
  });
  it('quem morre só volta na rodada seguinte', () => {
    const m = live(), [d] = ids(m, 'defense');
    m.kill(null, d!, AT);
    m.update(LIVE_TIME);
    expect(m.members[d!]!.alive).toBe(false);
    m.update(END_TIME);
    expect(m.members.every((f) => f.alive)).toBe(true);
  });
});

describe('bomba', () => {
  it('cai onde o portador morreu e só atacante vivo e perto recolhe', () => {
    const m = live(), c = carrier(m), [mate, dead] = ids(m, 'attack').filter((id) => id !== c), at = { ...AT };
    m.kill(null, dead!, AT);
    expect(m.bomb.state).toBe('carried');
    m.kill(null, c, at);
    at.x = 99;
    expect(m.bomb).toEqual({ state: 'dropped', at: AT });
    expect([m.pickup(ids(m, 'defense')[0]!, 0), m.pickup(dead!, 0), m.pickup(c, 0), m.pickup(mate!, PICKUP_RANGE + 0.1), m.pickup(mate!, NaN)]).toEqual([false, false, false, false, false]);
    expect([m.pickup(mate!, PICKUP_RANGE), m.pickup(mate!, 0)]).toEqual([true, false]);
    expect(m.bomb).toEqual({ state: 'carried', by: mate });
    expect(m.drain()).toEqual([{ type: 'dropped', by: c, at: AT }, { type: 'picked', by: mate }]);
    expect(m.plant(mate!, 'B', AT)).toBe(true);
  });
  it('plantar exige portador vivo, rodada valendo, ponto e estar parado', () => {
    const m = start(), c = carrier(m), mate = ids(m, 'attack').find((id) => id !== c)!;
    expect(m.plant(c, 'A', AT)).toBe(false);
    m.update(BUY_TIME);
    expect([m.plant(mate, 'A', AT), m.plant(c, null, AT), m.plant(c, 'A', AT, false), m.action]).toEqual([false, false, false, null]);
    expect(m.plant(c, 'B', AT)).toBe(true);
    m.update(1.5);
    expect(m.plant(mate, 'A', AT)).toBe(false);
    expect(m.action).toMatchObject({ kind: 'plant', by: c });
    expect(m.action!.progress).toBeCloseTo(0.5, 6);
    m.update(1.5);
    expect([m.phase, m.left, m.action]).toEqual(['planted', FUSE_TIME, null]);
    expect(m.bomb).toEqual({ state: 'planted', site: 'B', at: AT });
    expect(m.plant(c, 'B', AT)).toBe(false);
  });
  it('soltar, mover, sair do ponto ou morrer zera o plantar', () => {
    const stops: ((m: BombMatch, c: number) => void)[] = [(m, c) => m.release(c), (m, c) => m.plant(c, 'A', AT, false), (m, c) => m.plant(c, null, AT), (m, c) => m.kill(null, c, AT)];
    for (const stop of stops) {
      const m = live(), c = carrier(m);
      m.plant(c, 'A', AT); m.update(2.9); stop(m, c);
      expect(m.action).toBeNull();
      m.update(1);
      expect(m.phase).toBe('live');
    }
    const m = live(), c = carrier(m);
    m.plant(c, 'A', AT); m.update(2.9); m.release(c); m.plant(c, 'A', AT);
    expect(m.action!.progress).toBe(0);
    m.update(2.9);
    expect(m.phase).toBe('live');
    m.update(0.1);
    expect(m.phase).toBe('planted');
  });
  it('insistir a cada quadro não reinicia', () => {
    const m = live(), c = carrier(m);
    for (let i = 0; i < 180; i++) { m.plant(c, 'A', AT); m.update(STEP); }
    expect(m.phase).toBe('planted');
    const [d] = ids(m, 'defense');
    for (let i = 0; i < DEFUSE_TIME * 60; i++) { m.defuse(d!, 1); m.update(STEP); }
    expect(result(m)).toEqual([1, 'defense', 'defuse']);
  });
  it('desarmar exige defensor vivo e perto, um por vez', () => {
    const early = live();
    expect(early.defuse(ids(early, 'defense')[0]!, 0)).toBe(false);
    const m = planted(), [a] = ids(m, 'attack'), [d, e, dead] = ids(m, 'defense');
    m.kill(null, dead!, AT);
    expect([m.defuse(a!, 0), m.defuse(dead!, 0), m.defuse(d!, DEFUSE_RANGE + 0.1), m.defuse(d!, 0, false)]).toEqual([false, false, false, false]);
    expect([m.defuse(d!, 0), m.defuse(e!, 0)]).toEqual([true, false]);
    m.update(DEFUSE_TIME / 2);
    m.release(e!);
    expect(m.action!.by).toBe(d);
    expect(m.action!.progress).toBeCloseTo(0.5, 6);
  });
  it('com kit leva 7 s, sem kit 15 s, e só a defesa compra kit', () => {
    const at = (kit: boolean): number => {
      const m = start(), d = ids(m, 'defense')[0]!;
      expect(m.buy(ids(m, 'attack')[0]!, KIT, KIT_PRICE)).toBe(false);
      if (kit) expect([m.buy(d, KIT, KIT_PRICE), m.money(d)]).toEqual([true, START_MONEY - KIT_PRICE]);
      m.update(BUY_TIME); m.plant(carrier(m), 'A', AT); m.update(PLANT_TIME); m.drain();
      let t = 0;
      while (m.phase === 'planted') { m.defuse(d, 0); m.update(STEP); t += STEP; if (t < 1.02 && t > 0.98) expect(m.action!.progress).toBeCloseTo(t / (kit ? 7 : 15), 1); }
      expect(result(m)).toEqual([1, 'defense', 'defuse']);
      return Math.round(t);
    };
    expect([at(true), at(false)]).toEqual([7, 15]);
  });
  it('soltar, mover, afastar ou morrer zera o desarmar, e outro pode começar', () => {
    const stops: ((m: BombMatch, d: number) => void)[] = [(m, d) => m.release(d), (m, d) => m.defuse(d, 0, false), (m, d) => m.defuse(d, 9), (m, d) => m.kill(null, d, AT)];
    for (const stop of stops) {
      const m = planted(), [d, e] = ids(m, 'defense');
      m.defuse(d!, 0); m.update(DEFUSE_TIME - 0.1); stop(m, d!);
      expect(m.action).toBeNull();
      expect(m.defuse(e!, 0)).toBe(true);
      m.update(DEFUSE_TIME - 0.1);
      expect(m.phase).toBe('planted');
      m.update(0.1);
      expect(result(m)).toEqual([1, 'defense', 'defuse']);
    }
  });
});

describe.each(both)('limite do tempo com %s', (_, go) => {
  it('plantar que termina junto com a rodada vale', () => {
    const m = live(); go(m, LIVE_TIME - PLANT_TIME);
    m.plant(carrier(m), 'A', AT); go(m, PLANT_TIME);
    expect(m.phase).toBe('planted');
    expect(m.left).toBeCloseTo(FUSE_TIME, 5);
  });
  it('plantar que passaria do tempo não vale', () => {
    const m = live(); go(m, LIVE_TIME - PLANT_TIME + STEP);
    m.plant(carrier(m), 'A', AT); go(m, PLANT_TIME);
    expect(result(m)).toEqual([1, 'defense', 'time']);
  });
  it('desarmar que termina junto com a explosão vale', () => {
    const m = planted(); go(m, FUSE_TIME - DEFUSE_TIME);
    m.defuse(ids(m, 'defense')[0]!, 0); go(m, DEFUSE_TIME);
    expect(result(m)).toEqual([1, 'defense', 'defuse']);
  });
  it('desarmar que passaria da explosão não vale', () => {
    const m = planted(); go(m, FUSE_TIME - DEFUSE_TIME + STEP);
    m.defuse(ids(m, 'defense')[0]!, 0); go(m, DEFUSE_TIME);
    expect(result(m)).toEqual([0, 'attack', 'explosion']);
  });
});

it('um único passo planta no limite, explode e segue para a rodada seguinte', () => {
  const m = live(); m.update(LIVE_TIME - PLANT_TIME);
  m.plant(carrier(m), 'A', AT);
  m.update(PLANT_TIME + FUSE_TIME + END_TIME + 1);
  expect(only(m.drain(), 'phase').map((e) => e.phase)).toEqual(['planted', 'ended', 'buy']);
  expect(m.left).toBeCloseTo(BUY_TIME - 1, 6);
});

describe('dinheiro', () => {
  it('abate de adversário, de aliado e queda sozinho', () => {
    const m = live(), [a, b] = ids(m, 'attack'), [d, e] = ids(m, 'defense');
    m.kill(a!, d!, AT); m.kill(e!, e!, AT); m.kill(e!, b!, AT);
    expect([m.money(a!), m.money(d!), m.money(e!)]).toEqual([1100, 800, 1100]);
    m.kill(a!, ids(m, 'attack')[2]!, AT);
    expect(m.money(a!)).toBe(800);
  });
  it('vitória, derrota, plantar e desarmar', () => {
    const m = planted(), c = (m.drain().find((e) => e.type === 'planted') as { by: number }).by, [d, e] = ids(m, 'defense');
    m.kill(null, e!, AT);
    m.defuse(d!, 0); m.update(DEFUSE_TIME);
    expect([m.money(d!), m.money(e!)]).toEqual([800 + 300 + 3000, 3800]);
    expect(m.money(c)).toBe(800 + 300 + 1400);
    expect(m.money(ids(m, 'attack').find((id) => id !== c)!)).toBe(2200);
  });
  it('derrotas seguidas rendem até 2900 e vencer zera a sequência', () => {
    const w = new Wallet([0, 1]), gains: number[] = [];
    for (let i = 0; i < 5; i++) { const was = w.of(1); w.round(0); gains.push(w.of(1) - was); w.spend(1, w.of(1)); }
    expect(gains).toEqual([1400, 1900, 2400, 2900, 2900]);
    w.round(1); w.spend(1, w.of(1)); w.round(0);
    expect(w.of(1)).toBe(1400);
  });
  it('teto de 9000 e nunca abaixo de zero', () => {
    const w = new Wallet([0, 0, 1]);
    for (let i = 0; i < 4; i++) w.round(0);
    expect(w.of(0)).toBe(9000);
    w.kill(0, 2);
    expect(w.of(0)).toBe(9000);
    w.spend(0, 8900); w.kill(0, 1);
    expect(w.of(0)).toBe(0);
  });
  it('gasta só na compra e só com saldo', () => {
    const m = start();
    expect([m.buy(0, 'smg', 801), m.buy(0, 'smg', -1), m.buy(0, 'smg', NaN), m.buy(99, 'smg', 0)]).toEqual([false, false, false, false]);
    expect([m.buy(0, 'smg', 500), m.money(0), m.members[0]!.items]).toEqual([true, 300, ['smg']]);
    m.update(BUY_TIME);
    expect([m.buy(0, 'frag', 100), m.money(0), m.members[0]!.items]).toEqual([false, 300, ['smg']]);
  });
});

describe('equipamento', () => {
  it('quem sobrevive mantém e quem morre perde', () => {
    const m = start();
    m.buy(0, 'smg', 100); m.buy(0, 'frag', 100); m.buy(1, 'smg', 100);
    m.update(BUY_TIME); m.kill(null, 1, AT); m.update(LIVE_TIME + END_TIME);
    expect([m.phase, m.members[0]!.items, m.members[1]!.items]).toEqual(['buy', ['smg', 'frag'], []]);
  });
});

describe('partida', () => {
  it('troca de lado depois da 6ª, com dinheiro, armas e sequência do zero', () => {
    const m = start();
    for (let i = 0; i < 5; i++) win(m, 0);
    expect([m.round, m.sideOf(0)]).toEqual([6, 'attack']);
    m.buy(0, 'smg', 500); m.drain();
    win(m, 0);
    expect(only(m.drain(), 'sides')).toEqual([{ type: 'sides', attacker: 1, decisive: false }]);
    expect([m.round, m.sideOf(0), m.score, m.members[0]!.items]).toEqual([7, 'defense', [6, 0], []]);
    expect(m.members.every((f) => m.money(f.id) === 800)).toBe(true);
    expect(ids(m, 'attack')).toContain(carrier(m));
    win(m, 1); win(m, 0);
    expect(m.money(9)).toBe(800 + 3000 + 1400);
  });
  it('acaba na 7ª vitória e não aceita mais nada', () => {
    const m = start('defense');
    for (let i = 0; i < 6; i++) win(m, 1);
    m.update(BUY_TIME); wipe(m, m.sideOf(0)); m.update(0);
    expect([m.phase, m.winner]).toEqual(['ended', 1]);
    m.drain(); m.update(1000);
    expect([m.phase, m.left, m.round, m.score]).toEqual(['over', 0, 7, [0, 7]]);
    expect(m.drain()).toEqual([{ type: 'phase', phase: 'over', round: 7 }, { type: 'matchEnd', winner: 1, score: [0, 7] }]);
    m.kill(0, 5, AT);
    expect([m.buy(0, 'smg', 0), m.pickup(0, 0), m.plant(0, 'A', AT), m.members[0]!.alive, m.drain()]).toEqual([false, false, false, false, []]);
    expect(m.members[5]!.alive).toBe(true);
  });
  it('6 a 6 leva à decisiva, com lado sorteado e tudo do zero', () => {
    const drawn = new Set<Team>();
    for (let seed = 1; seed <= 12; seed++) {
      const m = start('attack', seed);
      for (let i = 0; i < 12; i++) win(m, i % 2 ? 1 : 0);
      expect([m.score, m.round, m.phase, m.winner]).toEqual([[6, 6], 13, 'buy', null]);
      expect(only(m.drain(), 'sides').at(-1)).toEqual({ type: 'sides', attacker: m.attacker, decisive: true });
      expect(m.members.every((f) => m.money(f.id) === 800)).toBe(true);
      drawn.add(m.attacker);
      win(m, 1);
      expect([m.score, m.phase, m.winner]).toEqual([[6, 7], 'over', 1]);
    }
    expect(drawn.size).toBe(2);
  });
  it('sem ninguém agir, um passo enorme vai até o fim', () => {
    const m = start(); m.update(1e5);
    const events = m.drain();
    expect([m.phase, m.round, only(events, 'roundEnd').length, only(events, 'matchEnd').length]).toEqual(['over', 13, 13, 1]);
  });
});

describe('repetição', () => {
  /** Partida inteira com roteiro próprio, sorteado à parte e em instantes múltiplos de 1/60. */
  const play = (seed: number, go: Advance): unknown => {
    const m = start('attack', seed), script = new Rng(77), log: unknown[] = [];
    const note = (): void => { log.push(...m.drain(), m.members.map((f) => [m.money(f.id), f.alive, f.items.length])); };
    const over = (): boolean => m.phase === 'over';
    while (!over()) {
      m.buy(script.int(0, 9), 'smg', 300);
      go(m, BUY_TIME + script.int(0, 600) * STEP);
      m.kill(ids(m, 'attack')[0]!, ids(m, 'defense')[script.int(0, 4)]!, AT);
      const c = carrier(m);
      if (script.next() < 0.3) { m.kill(ids(m, 'defense')[0]!, c, AT); m.pickup(ids(m, 'attack').find((id) => id !== c)!, 1); }
      if (script.next() < 0.7) m.plant(carrier(m), script.pick(['A', 'B'] as const), AT);
      go(m, script.int(120, 600) * STEP);
      m.defuse(m.members.find((f) => f.alive && m.sideOf(f.team) === 'defense')!.id, 1);
      go(m, script.int(300, 480) * STEP);
      note();
      // Para no começo da compra seguinte, para o roteiro continuar alinhado.
      const round = m.round;
      while (m.round === round && !over()) go(m, STEP * Math.max(1, Math.round(m.left / STEP)));
      note();
    }
    return log;
  };
  it('mesma semente dá a mesma partida, e outra semente muda', () => {
    expect(play(5, leap)).toEqual(play(5, leap));
    expect(play(5, leap)).not.toEqual(play(6, leap));
  });
  it.each([1, 2, 3, 4])('passos de 1/60 e passos grandes dão o mesmo resultado (semente %i)', (seed) => { expect(play(seed, steps)).toEqual(play(seed, leap)); });
  it('uma partida parada dá os mesmos eventos em passos pequenos e em um só', () => {
    const a = start(), b = start(), total = 13 * (BUY_TIME + LIVE_TIME + END_TIME);
    steps(a, total - 1); leap(b, total - 1);
    expect(a.left).toBeCloseTo(b.left, 5);
    steps(a, 1); leap(b, 1);
    expect(a.phase).toBe('over');
    expect(a.drain()).toEqual(b.drain());
  });
});
