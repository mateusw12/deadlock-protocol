import { expect, it } from 'vitest';
import { emptyInput } from '../src/core/events';
import { initPhysics } from '../src/core/physics';
import { FIXED_DT, Simulation } from '../src/core/Simulation';
import { computeStats } from '../src/data/stats';
import { getLevel } from '../src/levels';
import { defaultMatch, freeLevel } from '../src/match/config';

/** Partidas inteiras só com bots lutando; o jogador fica parado. */
it.each([[0, 5], [1, 8], [2, 5], [3, 3], [4, 5]])('cenário %i, %i por time: a partida vai até o fim e ninguém fica preso', async (level, perTeam) => {
  await initPhysics();
  const sim = new Simulation(freeLevel(getLevel(level), 'normal'), { primary: 'smg', stats: computeStats({}) }, 21 + level, { level, perTeam, minutes: 3, skill: 'normal', squad: level % 2 ? 'rust' : 'police', friendlyFire: false });
  const input = emptyInput(), rest = new Map<number, { x: number; z: number; t: number }>(), dead = new Map<number, number>(), astray = new Set<number>();
  let still = 0, off = 0, kills = 0, botKills = 0, late = 0, alone = 0;
  for (let i = 0; sim.status === 'running'; i++) {
    sim.step(input);
    for (const e of sim.drain()) {
      if (e.type !== 'kill') continue;
      kills++;
      if (e.by !== null && e.by !== 0 && e.victim !== 0) botKills++;
      if (sim.match!.board.members[e.victim]!.team === (e.by === null ? -1 : sim.match!.board.members[e.by]!.team)) alone++;
      dead.set(e.victim, sim.time);
    }
    if (i % 30) continue;
    const up = new Set<number>();
    for (const e of sim.enemies) {
      if (!e.alive) continue;
      up.add(sim.match!.memberOf(e.id)!.id);
      // Subindo um degrau a altura atrasa um instante; fora da área por duas leituras seguidas é erro.
      if (sim.nav.nearest(e.pos.x, e.pos.y, e.pos.z, 0.5, 0.7) >= 0) astray.delete(e.id); else if (astray.has(e.id)) off++; else astray.add(e.id);
      const r = rest.get(e.id);
      // Trocar tiros parado é escolha; preso é não sair do lugar sem adversário à vista.
      if (!r || e.seesTarget || Math.hypot(r.x - e.pos.x, r.z - e.pos.z) > 1) rest.set(e.id, { x: e.pos.x, z: e.pos.z, t: sim.time }); else still = Math.max(still, sim.time - r.t);
    }
    for (const [id, t] of dead) if (id !== 0 && !up.has(id) && sim.time - t > 5) late++;
  }
  const { board } = sim.match!;
  expect(sim.time).toBeCloseTo(180, 0);
  expect(Math.abs(sim.time - 180)).toBeLessThan(FIXED_DT * 2);
  expect(board.score[0] + board.score[1]).toBe(kills);
  expect({ off, late, alone }).toEqual({ off: 0, late: 0, alone: 0 });
  expect(still).toBeLessThan(14);
  expect(botKills).toBeGreaterThan(perTeam * 2);
  expect(Math.min(...board.score)).toBeGreaterThan(0);
  sim.dispose();
}, 60_000);

it('com fogo amigo, os bots seguem lutando e quase nunca derrubam alguém do próprio time', async () => {
  await initPhysics();
  const sim = new Simulation(freeLevel(getLevel(1), 'normal'), { primary: 'smg', stats: computeStats({}) }, 5, { ...defaultMatch(), level: 1, perTeam: 8, minutes: 3, friendlyFire: true });
  const input = emptyInput(), { members, score } = sim.match!.board;
  let kills = 0, own = 0;
  while (sim.status === 'running') {
    sim.step(input);
    for (const e of sim.drain()) if (e.type === 'kill') { kills++; if (e.by !== null && members[e.by]!.team === members[e.victim]!.team) own++; }
    for (const e of sim.enemies) if (e.target) expect(e.target.team).not.toBe(e.team);
  }
  expect(kills).toBeGreaterThan(16);
  expect(own / kills).toBeLessThan(0.08);
  expect(score[0] + score[1]).toBe(kills - 2 * own);
  sim.dispose();
}, 60_000);
