import { existsSync } from 'node:fs';
import { beforeAll, describe, expect, it } from 'vitest';
import { emptyInput, type SimEvent } from '../src/core/events';
import { initPhysics } from '../src/core/physics';
import { Rng } from '../src/core/rng';
import { FIXED_DT, RESTOCK, Simulation } from '../src/core/Simulation';
import { computeStats } from '../src/data/stats';
import { PLAYER_ID, type Enemy } from '../src/enemies/Enemy';
import { getLevel } from '../src/levels';
import { LevelBuilder } from '../src/levels/builder';
import type { LevelDef, V3 } from '../src/levels/types';
import { defaultMatch, freeLevel, parseMatch, type MatchConfig } from '../src/match/config';
import { Scoreboard } from '../src/match/Scoreboard';
import { bodyOf } from '../src/match/squads';
import { exposed, FAR, pickSpawn } from '../src/match/spawns';
import { RESPAWN, SHIELDED } from '../src/match/TeamMatch';

beforeAll(() => initPhysics());

const field = (): LevelDef => {
  const b = new LevelBuilder();
  b.floor(-20, -20, 20, 20, 'concrete');
  return { ...freeLevel(getLevel(0), 'normal'), solids: b.solids, props: [], lights: [], shafts: [], pickups: [], bounds: { min: [-20, -2, -20] as V3, max: [20, 6, 20] as V3 }, start: { p: [0, 0, 0] as V3, yaw: 0 } };
};

/** Campo aberto com um aliado e dois adversários, todos parados até o teste mandar. */
class Field {
  readonly sim: Simulation;
  readonly input = emptyInput();
  readonly events: SimEvent[] = [];
  readonly ally: Enemy;
  readonly foes: Enemy[];
  constructor(mode: Partial<MatchConfig> = {}) {
    this.sim = new Simulation(field(), { primary: 'carbine', stats: computeStats({}), grenades: { frag: 1, flash: 1 } }, 9, { ...defaultMatch(), perTeam: 2, ...mode });
    [this.ally] = this.sim.enemies.filter((e) => e.team === 0) as [Enemy];
    this.foes = this.sim.enemies.filter((e) => e.team === 1);
    this.sim.drain();
    for (const e of this.sim.enemies) this.freeze(e);
    this.input.yaw = 0;
  }
  freeze(e: Enemy): void { e.update = () => undefined; }
  wake(e: Enemy): void { delete (e as { update?: unknown }).update; }
  place(e: Enemy, x: number, z: number, yaw = 0): void { Object.assign(e.pos, { x, y: 0, z }); e.yaw = yaw; e.safe = false; (e as unknown as { sync(): void }).sync(); }
  stand(x: number, z: number): void { Object.assign(this.sim.player.pos, { x, y: 0.02, z }); }
  run(seconds: number, until: () => boolean = () => false): boolean {
    for (let i = 0; i < Math.round(seconds / FIXED_DT); i++) { this.sim.step(this.input); this.events.push(...this.sim.drain()); if (until()) return true; }
    return false;
  }
  /** Tira a proteção de quem acabou de nascer. */
  open(): this { this.run(SHIELDED + 0.1); this.events.length = 0; return this; }
  get score(): readonly number[] { return this.sim.match!.board.score; }
  slay(e: Enemy): void { this.sim.hurtEnemy(e.id, 9999, false, e.pos, { x: 0, y: 0, z: -1 }); }
}

describe('placar', () => {
  it('vence quem fez mais mortes quando o tempo acaba', () => {
    const b = new Scoreboard(2, 10);
    b.kill(0, 2); b.kill(1, 3); b.kill(2, 0);
    expect(b.score).toEqual([2, 1]);
    expect([b.tick(9), b.over, b.tick(1), b.over, b.tick(1)]).toEqual([false, false, true, true, false]);
    expect(b.winner).toBe(0);
    b.kill(2, 0);
    expect(b.score).toEqual([2, 1]);
  });
  it('mesmo número de mortes é empate', () => {
    const b = new Scoreboard(1, 1);
    b.kill(0, 1); b.kill(1, 0);
    expect(b.winner).toBeNull();
  });
  it('queda sozinho não muda o placar; abater aliado tira um ponto do time', () => {
    const b = new Scoreboard(2, 1);
    b.kill(null, 0); b.kill(0, 0);
    expect([b.score, b.members[0]!.deaths, b.members[0]!.kills]).toEqual([[0, 0], 2, 0]);
    b.kill(1, 0); b.kill(2, 3); b.kill(2, 0);
    expect([b.score, b.members[1]!.kills, b.members[2]!.kills]).toEqual([[-1, 0], -1, 0]);
    expect(b.winner).toBe(1);
  });
  it('oito por time têm nomes diferentes', () => { expect(new Set(new Scoreboard(8, 1).members.map((m) => m.name)).size).toBe(16); });
});

describe('configuração guardada', () => {
  it('volta igual e conserta o que não serve', () => {
    const c: MatchConfig = { level: 3, perTeam: 8, minutes: 15, skill: 'hard', squad: 'rust', friendlyFire: true };
    expect(parseMatch(JSON.stringify(c), 5)).toEqual(c);
    for (const bad of [null, '', '{', '[]', '7', '{"level":9,"perTeam":0,"minutes":4,"skill":"x"}', '{"perTeam":2.5}']) expect(parseMatch(bad, 5)).toEqual(defaultMatch());
  });
  it('save antigo, sem time nem fogo amigo, abre como polícia e desligado', () => {
    expect(parseMatch('{"level":2,"perTeam":3,"minutes":10,"skill":"easy"}', 5)).toEqual({ level: 2, perTeam: 3, minutes: 10, skill: 'easy', squad: 'police', friendlyFire: false });
    expect(parseMatch('{"squad":"gang","friendlyFire":"sim"}', 5)).toEqual(defaultMatch());
  });
});

describe('escolha de time', () => {
  it.each([['police', 'rust'], ['rust', 'police']] as const)('jogando por %s, os aliados vestem o mesmo e os rivais, %s', (mine, other) => {
    const f = new Field({ perTeam: 8, squad: mine }), { board } = f.sim.match!, bodies = [new Set<string>(), new Set<string>()];
    for (const e of f.sim.enemies) {
      expect(e.def.body).toBe(bodyOf(e.team === 0 ? mine : other, e.def.kind));
      expect(existsSync(`public/assets/models/enemies/${e.def.body!}.glb`)).toBe(true);
      bodies[e.team]!.add(e.def.body!);
    }
    expect(bodies.map((b) => b.size)).toEqual([3, 3]);
    const armed = (team: 0 | 1): string[] => f.sim.enemies.filter((e) => e.team === team).map((e) => e.def.weapon), police = armed(mine === 'police' ? 0 : 1), rust = armed(mine === 'police' ? 1 : 0);
    expect([police.includes('minigun'), police.includes('pump'), rust.includes('minigun'), rust.includes('pump')]).toEqual([true, false, false, true]);
    expect(board.sides.map((s) => s.id)).toEqual([mine, other]);
    expect(board.members[0]).toMatchObject({ human: true, team: 0 });
    for (const m of board.members) if (!m.human) expect(board.sides[m.team].names).toContain(m.name);
  });
});

describe('fogo amigo', () => {
  type Inner = { blast(p: object, by?: object): void; ctx: { hurt(id: number, a: number, head: boolean, from: object, at: object, dir: object, by: Enemy): void } };
  const inner = (f: Field): Inner => f.sim as unknown as Inner;
  /** Um aliado a 4 m na mira e os adversários longe. */
  const facing = (on: boolean, d = 4): Field => {
    const f = new Field({ friendlyFire: on }).open(), [a, b] = f.foes as [Enemy, Enemy];
    f.stand(0, 10); f.place(f.ally, 0, 10 - d); f.place(a, 15, -15); f.place(b, -15, -15);
    return f;
  };
  it.each([[false, 0], [true, 1]])('ligado=%s: tiro, faca e granada do jogador', (on) => {
    const shot = facing(on), full = shot.ally.health;
    shot.input.fire = true; shot.run(0.3); shot.input.fire = false;
    expect(shot.ally.health < full).toBe(on);
    expect(shot.events.some((e) => e.type === 'enemyHit' && e.id === shot.ally.id)).toBe(on);
    expect([shot.sim.player.hits, shot.ally.target]).toEqual([0, null]);

    const blade = facing(on, 1.2);
    blade.input.slot = 3; blade.run(1); blade.input.fire = true; blade.run(0.6);
    expect(blade.sim.player.weapon.def.melee).toBeDefined();
    expect(blade.ally.health < full).toBe(on);

    const nade = facing(on);
    inner(nade).blast({ x: 1, y: 0.5, z: 6 });
    expect(nade.ally.health < full).toBe(on);
  });
  it('desligado, aliado não fere o jogador nem com explosão; ligado, fere', () => {
    for (const on of [false, true]) {
      const f = facing(on), p = f.sim.player, full = p.health + p.armor;
      inner(f).ctx.hurt(PLAYER_ID, 20, false, f.ally.pos, p.pos, { x: 0, y: 0, z: 1 }, f.ally);
      expect(p.health + p.armor < full).toBe(on);
      const mid = p.health + p.armor;
      inner(f).blast({ x: p.pos.x + 2.5, y: 0.5, z: p.pos.z }, { who: f.ally, weapon: 'frag' });
      expect(p.health + p.armor < mid).toBe(on);
    }
  });
  it('abater aliado tira um ponto, vai para o aviso e não vira abate do jogador', () => {
    const f = facing(true);
    f.slay(f.ally); f.run(0.1);
    expect([f.ally.alive, [...f.score], f.sim.kills, f.sim.match!.board.members[0]!.kills]).toEqual([false, [-1, 0], 0, -1]);
    expect(f.events.find((e) => e.type === 'kill')).toMatchObject({ by: 0, victim: 1 });
  });
  it('ligar e desligar no meio da partida vale na hora', () => {
    const f = facing(false), c = f.sim.match!.config, hurt = (): boolean => { const h = f.ally.health; inner(f).blast({ x: 2.5, y: 0.5, z: 6 }); return f.ally.health < h; };
    f.ally.health = 1000;
    expect(hurt()).toBe(false);
    c.friendlyFire = true; expect(hurt()).toBe(true);
    c.friendlyFire = false; expect(hurt()).toBe(false);
  });
  it('bot não atira com aliado na frente, nem acerta a si mesmo', () => {
    const f = facing(true), [a, b] = f.foes as [Enemy, Enemy];
    f.stand(0, 4); f.place(f.ally, 0, 8, 0); f.place(a, 0, -8, Math.PI); f.place(b, 18, 18);
    a.health = 1e6; f.sim.player.health = 1000;
    f.wake(f.ally);
    const full = f.ally.health;
    f.run(8);
    expect([f.sim.player.health, f.ally.health]).toEqual([1000, full]);
    expect(a.health, 'achou outro ângulo').toBeLessThan(1e6);
  });
});

describe('times', () => {
  it('cada bot só mira no outro time', () => {
    const f = new Field({ perTeam: 4 }).open(), seen = [new Set<number>(), new Set<number>()];
    for (const e of f.sim.enemies) f.wake(e);
    f.run(20, () => { for (const e of f.sim.enemies) if (e.alive && e.target) seen[e.team]!.add(e.target.team); return false; });
    expect(seen.map((s) => [...s])).toEqual([[1], [0]]);
  });
  it('tiro, faca, granada e clarão do jogador não atingem aliado', () => {
    const f = new Field().open(), [a, b] = f.foes as [Enemy, Enemy];
    f.stand(0, 10); f.place(f.ally, 0, 6); f.place(a, 0, 0); f.place(b, 15, -15);
    const full = f.ally.health;
    a.health = 1000;
    f.input.fire = true; f.run(0.5); f.input.fire = false;
    expect(f.ally.health).toBe(full);
    expect(a.health, 'a bala segue até o adversário atrás').toBeLessThan(1000);
    f.place(a, 1, 6);
    const hurt = a.health + a.armor;
    const s = f.sim as unknown as { blast(p: object): void; flash(p: object): void };
    s.blast({ x: 0.5, y: 0.5, z: 5 });
    expect([f.ally.health, a.health + a.armor < hurt]).toEqual([full, true]);
    a.yaw = f.ally.yaw = 0;
    f.place(a, 1, 12);
    s.flash({ x: 0.5, y: 1.5, z: 3 });
    expect([f.ally.stunned, a.stunned > 0]).toEqual([0, true]);
  });
  it('o jogador ainda se fere com a própria granada, e isso não dá ponto', () => {
    const f = new Field().open();
    (f.sim as unknown as { blast(p: object): void }).blast({ x: f.sim.player.pos.x + 0.3, y: 0.4, z: f.sim.player.pos.z });
    expect(f.sim.player.alive).toBe(false);
    expect(f.score).toEqual([0, 0]);
    expect(f.sim.status).toBe('running');
  });
  it('com o jogador na linha de tiro, o aliado sai de lado, derruba alguém e nunca fere o jogador', () => {
    const f = new Field().open(), [a, b] = f.foes as [Enemy, Enemy];
    f.stand(0, 4); f.place(f.ally, 0, 8, 0); f.place(a, 0, -4, Math.PI); f.place(b, 0, 0, Math.PI);
    f.wake(f.ally);
    (f.ally as { health: number }).health = 1e6; f.sim.player.health = 1000;
    expect(f.run(12, () => !a.alive || !b.alive)).toBe(true);
    expect(f.sim.player.health).toBe(1000);
  });
  it('bot mata bot, e o ponto vai para o time e para quem atirou', () => {
    const f = new Field().open(), [a, b] = f.foes as [Enemy, Enemy];
    f.stand(-18, 18); f.place(f.ally, 0, 5, 0); f.place(a, 0, -5, Math.PI); f.place(b, 18, -18);
    f.wake(f.ally); f.wake(a);
    expect(f.run(30, () => !f.ally.alive || !a.alive)).toBe(true);
    const k = f.events.find((e) => e.type === 'kill');
    const win = a.alive ? 1 : 0;
    expect(f.score[win]).toBe(1);
    expect(f.sim.match!.board.members.find((m) => m.id === (k?.type === 'kill' ? k.by : -1))).toMatchObject({ team: win, kills: 1, human: false });
    expect([f.sim.kills, f.sim.bounty]).toEqual([0, 0]);
  });
});

describe('itens do cenário', () => {
  const stage = (mode?: MatchConfig): { sim: Simulation; seen: string[]; run(seconds: number): void } => {
    const level: LevelDef = { ...field(), pickups: [{ kind: 'health', p: [5, 0, 5] }] };
    const sim = new Simulation(level, { primary: 'carbine', stats: computeStats({}) }, 9, mode), seen: string[] = [];
    for (const e of sim.enemies) e.update = () => undefined;
    const run = (seconds: number): void => { for (let t = 0; t < seconds; t += FIXED_DT) { sim.step(emptyInput()); for (const e of sim.drain()) if (e.type === 'pickup' || e.type === 'restock') seen.push(e.type); } };
    return { sim, seen, run };
  };
  const take = (sim: Simulation): void => { sim.player.health = 40; Object.assign(sim.player.pos, { x: 5, y: 0.02, z: 5 }); };

  it('na Partida Livre o item volta depois da espera e serve de novo', () => {
    const { sim, seen, run } = stage({ ...defaultMatch(), perTeam: 2 });
    take(sim); run(0.1);
    expect(sim.player.health).toBe(90);
    sim.player.health = 40;
    run(RESTOCK - 1);
    expect(seen).toEqual(['pickup']);
    expect(sim.player.health).toBe(40);
    run(1.2);
    expect(seen).toEqual(['pickup', 'restock', 'pickup']);
    expect(sim.player.health).toBe(90);
    sim.dispose();
  });

  it('na campanha o item recolhido não volta', () => {
    const { sim, seen, run } = stage();
    take(sim); run(RESTOCK + 2);
    expect(seen).toEqual(['pickup']);
    sim.dispose();
  });
});

describe('renascimento', () => {
  it('o bot volta depois da espera, em outro ponto, com a mesma identidade e protegido', () => {
    const f = new Field().open(), a = f.foes[0]!, who = f.sim.match!.memberOf(a.id)!;
    f.slay(a);
    expect([a.alive, f.score[0], who.deaths]).toEqual([false, 1, 1]);
    f.run(RESPAWN - 0.1);
    expect(f.sim.enemies.length).toBe(3);
    f.run(0.2);
    const n = f.sim.enemies[3]!;
    f.freeze(n);
    expect(f.sim.match!.memberOf(n.id)).toBe(who);
    expect([n.alive, n.team, n.def.weapon]).toEqual([true, 1, a.def.weapon]);
    expect(Math.hypot(n.pos.x - a.pos.x, n.pos.z - a.pos.z)).toBeGreaterThan(5);
    f.slay(n);
    expect(n.alive, 'protegido ao nascer').toBe(true);
    f.run(SHIELDED + 0.1);
    f.slay(n);
    expect(n.alive).toBe(false);
  });
  it('o jogador volta inteiro, com munição e granadas, e a partida não acaba', () => {
    const f = new Field().open(), p = f.sim.player;
    f.input.fire = true; f.run(1); f.input.fire = false;
    f.input.quick = true; f.run(1.2);
    expect(p.belt.total).toBe(1);
    const s = f.sim as unknown as { ctx: { hurt(id: number, a: number, head: boolean, from: object, at: object, dir: object, by: Enemy): void } };
    s.ctx.hurt(PLAYER_ID, 9999, false, f.foes[0]!.pos, p.pos, { x: 0, y: 0, z: 1 }, f.foes[0]!);
    expect([p.alive, f.score[1], f.sim.match!.killer?.name]).toEqual([false, 1, 'Lastro']);
    f.run(RESPAWN + 0.05);
    expect([p.alive, p.health, p.belt.total, p.weapon.def.id, p.weapon.ammo, f.sim.status]).toEqual([true, p.loadout.stats.maxHealth, 2, 'carbine', 30, 'running']);
    s.ctx.hurt(PLAYER_ID, 50, false, f.foes[0]!.pos, p.pos, { x: 0, y: 0, z: 1 }, f.foes[0]!);
    expect(p.health, 'protegido ao nascer').toBe(p.loadout.stats.maxHealth);
    expect(f.events.some((e) => e.type === 'playerSpawn')).toBe(true);
  });
  it('acaba quando o relógio zera', () => {
    const f = new Field({ minutes: 3 });
    expect(f.run(179.9)).toBe(false);
    f.run(0.3);
    expect(f.sim.status).toBe('over');
    expect(f.events.filter((e) => e.type === 'matchOver' || e.type === 'lastMinute').map((e) => e.type)).toEqual(['lastMinute', 'matchOver']);
  });
});

describe.each([0, 1, 2, 3, 4])('nascimento no cenário %i', (i) => {
  it('partida livre: longe, fora da vista, alcançável e sem repetir', () => {
    const level = freeLevel(getLevel(i), 'normal'), sim = new Simulation(level, { primary: null, stats: computeStats({}) }, 5, { ...defaultMatch(), level: i });
    const foes = sim.enemies.filter((e) => e.team === 1), eyes = [{ pos: sim.player.pos, eyeY: sim.player.eyeY }];
    // No começo os dois lados não se veem.
    for (const e of foes) expect(exposed(sim.phys, e.pos, eyes)).toBe(false);
    const rng = new Rng(77 + i);
    let last = null, bad = 0;
    const cells = new Set<string>();
    for (let k = 0; k < 40; k++) {
      const p = pickSpawn(sim.nav, sim.phys, rng, foes, foes.map((e) => e.pos), last);
      const near = Math.min(...foes.map((e) => Math.hypot(e.pos.x - p.x, e.pos.z - p.z)));
      if (near < FAR || exposed(sim.phys, p, foes) || (last && Math.hypot(last.x - p.x, last.z - p.z) < 8)) bad++;
      expect(sim.nav.findPath(p, sim.player.pos).length).toBeGreaterThan(0);
      cells.add(`${Math.round(p.x / 6)},${Math.round(p.z / 6)}`);
      last = p;
    }
    expect(bad).toBe(0);
    expect(cells.size).toBeGreaterThan(12);
    sim.dispose();
  }, 40_000);
  it('campanha: cada partida sorteia em volta do ponto original, sem aparecer na frente do jogador', () => {
    const level = getLevel(i);
    const runs = [1, 2, 3].map((seed) => {
      const sim = new Simulation(level, { primary: null, stats: computeStats({}) }, seed), s = level.start.p;
      const at = sim.enemies.map((e) => {
        const m = level.spawns.find((q) => q.patrol === e.spawn.patrol)!, moved = Math.hypot(e.pos.x - m.p[0], e.pos.z - m.p[2]);
        expect(moved).toBeLessThan(8);
        expect(sim.nav.findPath(e.pos, { x: m.p[0], y: m.p[1], z: m.p[2] }).length).toBeGreaterThan(0);
        if (moved > 1) expect(exposed(sim.phys, e.pos, [{ pos: { x: s[0], y: s[1], z: s[2] }, eyeY: s[1] + 1.6 }])).toBe(false);
        return { ...e.pos };
      });
      sim.dispose();
      return at;
    });
    const varied = runs[0]!.filter((p, k) => Math.hypot(p.x - runs[1]![k]!.x, p.z - runs[1]![k]!.z) > 1).length;
    expect(varied / runs[0]!.length).toBeGreaterThan(0.6);
  }, 40_000);
});
