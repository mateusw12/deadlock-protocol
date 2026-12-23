import { beforeAll, describe, expect, it } from 'vitest';
import { emptyInput, type SimEvent } from '../src/core/events';
import { initPhysics } from '../src/core/physics';
import { Rng } from '../src/core/rng';
import { Simulation } from '../src/core/Simulation';
import { GRENADES } from '../src/data/grenades';
import { computeStats } from '../src/data/stats';
import { angle, arc, fightingSpot, flankSpot } from '../src/enemies/doctrine';
import { getLevel } from '../src/levels';
import { shopping } from '../src/match/bomb/arsenal';
import { bombLevel } from '../src/match/bomb/config';
import { MAX_MONEY, START_MONEY } from '../src/match/bomb/rules';
import { defaultMatch, freeLevel, type BotSkill } from '../src/match/config';
import { Arena, foe } from './helpers/arena';

beforeAll(() => initPhysics());

const at = (x: number, z: number, y = 0): { x: number; y: number; z: number } => ({ x, y, z });
const play = (skill: BotSkill, seed: number, friendlyFire = false): Simulation => new Simulation(freeLevel(getLevel(1), skill), { primary: 'smg', stats: computeStats({}) }, seed, { ...defaultMatch(), level: 1, perTeam: 6, minutes: 3, skill, friendlyFire });
async function run(sim: Simulation, seconds: number, each: (e: SimEvent) => void = () => undefined, step: () => void = () => undefined): Promise<void> {
  const input = emptyInput();
  for (let i = 0; i < seconds * 60 && sim.status === 'running'; i++) {
    // Devolve a vez ao vitest: minutos de partida de uma vez travam a comunicação dele.
    if (i % 1200 === 0) await new Promise((r) => { setImmediate(r); });
    sim.step(input);
    sim.drain().forEach(each);
    step();
  }
}

describe('quem usa estratégia', () => {
  it('só os bots do difícil e do muito difícil; a campanha não', () => {
    const plans = (['easy', 'normal', 'hard', 'extreme'] as const).map((s) => freeLevel(getLevel(0), s).difficulty.doctrine !== undefined);
    expect(plans).toEqual([false, false, true, true]);
    for (let i = 0; i < 5; i++) expect(getLevel(i).difficulty.doctrine).toBeUndefined();
  });
  it('no modo com bomba, compram granadas só com o que sobra', () => {
    for (const side of ['attack', 'defense'] as const) for (let seat = 0; seat < 5; seat++) for (const money of [START_MONEY, 2500, MAX_MONEY]) {
      const plain = shopping(seat, money, [], side), smart = shopping(seat, money, [], side, true);
      expect(smart.slice(0, plain.length)).toEqual(plain);
      expect(smart.reduce((n, p) => n + p.price, 0)).toBeLessThanOrEqual(money);
      expect(plain.some((p) => p.id in GRENADES)).toBe(false);
    }
    expect(shopping(0, MAX_MONEY, [], 'attack', true).filter((p) => p.id in GRENADES)).toHaveLength(2);
  });
});

describe('posições', () => {
  // Mureta de 1,2 m em z = -4 e parede alta em x = 6.
  const field = (): Arena => new Arena([foe(0, -15)], {}, (b) => { b.box([0, 0.6, -4], [6, 1.2, 0.5], 'concrete'); b.box([6, 1.5, -10], [0.5, 3, 8], 'concrete'); });
  it('a posição de tiro vê o alvo e prefere ficar atrás da mureta', () => {
    const { sim } = field();
    let covered = 0;
    for (let i = 0; i < 20; i++) {
      const p = fightingSpot(sim.nav, sim.phys, new Rng(i + 1), { me: at(0, -1), target: { pos: at(0, -14), eyeY: 1.6 }, others: [], mates: [], preferred: [4, 20], reach: 6 })!;
      expect(p).not.toBeNull();
      if (p.z > -4 && Math.abs(p.x) < 3.2) covered++;
    }
    expect(covered).toBeGreaterThan(12);
    sim.dispose();
  });
  it('a volta termina de lado ou por trás do alvo', () => {
    const { sim } = field(), target = at(0, -8);
    for (let i = 0; i < 10; i++) expect(angle(flankSpot(sim.nav, sim.phys, new Rng(i + 1), at(0, 2), { pos: target, eyeY: 1.6 }, at(0, 3), 7)!, at(0, 3), target)).toBeGreaterThan(0.9);
    sim.dispose();
  });
  it('o arco cai onde se pediu, e parede até o teto o impede', () => {
    const { sim } = field(), from = at(0, 0, 1.6), v = arc(sim.phys, from, at(0, -12, 0.1), 1.45)!;
    const t = 12 / -v.z;
    expect(from.y + v.y * t - 5.5 * t * t).toBeCloseTo(0.1, 1);
    expect(arc(sim.phys, from, at(0, -60, 0.1), 1.45)).toBeNull();
    sim.dispose();
  });
});

describe('em campo', () => {
  it.each(['hard', 'extreme'] as const)('%s: lançam granadas, atacam em alas e dão a volta; o normal não', async (skill) => {
    const seen = { thrown: 0, wings: 0, flank: 0 };
    const sim = play(skill, 9), inner = sim.match as unknown as { push: ({ wings?: Map<number, object> } | null)[] };
    await run(sim, 120, (e) => { if (e.type === 'grenadeThrow') { seen.thrown++; expect(e.from).toBeDefined(); } }, () => {
      if (inner.push.some((p) => new Set(p?.wings?.values()).size === 2)) seen.wings++;
      if (sim.enemies.some((e) => e.alive && (e as unknown as { flanking: number }).flanking > 0)) seen.flank++;
    });
    expect(Math.min(seen.thrown, seen.wings, seen.flank)).toBeGreaterThan(0);
    sim.dispose();
    const plain = play('normal', 9);
    let thrown = 0;
    await run(plain, 60, (e) => { if (e.type === 'grenadeThrow') thrown++; });
    expect(thrown).toBe(0);
    plain.dispose();
  }, 60_000);

  it('com fogo amigo, granada e fogo de supressão quase nunca derrubam alguém do próprio time', async () => {
    const sim = play('extreme', 5, true), { members } = sim.match!.board;
    let kills = 0, own = 0;
    await run(sim, 180, (e) => { if (e.type === 'kill') { kills++; if (e.by !== null && members[e.by]!.team === members[e.victim]!.team) own++; } });
    expect(kills).toBeGreaterThan(12);
    expect(own / kills).toBeLessThan(0.12);
    sim.dispose();
  }, 60_000);
});

describe('cerco no modo com bomba', () => {
  /** Uma rodada só de bots: quem espera parado no posto e quantos deles agachados, antes e depois de plantar. */
  const siege = async (skill: BotSkill): Promise<{ waiting: number; low: number; after: number }> => {
    const sim = new Simulation(bombLevel(getLevel(0), skill), { primary: null, stats: computeStats({}) }, 3, { mode: 'bomb', level: 0, skill, side: 'attack', friendlyFire: false, watch: true });
    const out = { waiting: 0, low: 0, after: 0 };
    await run(sim, 420, () => undefined, () => {
      const { rules } = sim.bomb!;
      if (rules.phase !== 'live' && rules.phase !== 'planted') return;
      for (const e of sim.enemies) {
        if (!e.alive || e.state !== 'patrol' || e.speed > 0.1 || (e.team === rules.attacker) !== (rules.phase === 'planted')) continue;
        out.waiting++;
        if (e.crouched) { out.low++; if (rules.phase === 'planted') out.after++; }
      }
    });
    sim.dispose();
    return out;
  };
  it('no muito difícil, a defesa e quem plantou se escondem; no difícil, ninguém espera agachado', async () => {
    const [extreme, hard] = [await siege('extreme'), await siege('hard')];
    expect(extreme.low / extreme.waiting).toBeGreaterThan(0.25);
    expect(extreme.after).toBeGreaterThan(0);
    expect(hard.waiting).toBeGreaterThan(0);
    expect(hard.low).toBe(0);
  }, 60_000);
});
