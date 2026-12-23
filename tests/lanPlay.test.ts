import { beforeAll, describe, expect, it } from 'vitest';
import { emptyInput, type PlayerInput, type SimEvent } from '../src/core/events';
import { initPhysics, SIGHT_MASK } from '../src/core/physics';
import { NO_GEAR } from '../src/enemies/Enemy';
import { WEAPONS } from '../src/data/weapons';
import { getLevel } from '../src/levels';
import { defaultMatch, type MatchConfig } from '../src/match/config';
import { MAX_HUMANS, pack, parseClient, type Guest, type ServerMsg, type Side } from '../src/net/protocol';
import { Replica } from '../src/net/Replica';
import type { Seat } from '../src/net/Room';
import { ServerMatch } from '../src/net/ServerMatch';
import { newSave, type SaveData } from '../src/persistence/save';

const LEVELS = 5;

interface Client { sim: Replica; input: PlayerInput; events: SimEvent[] }

/** Servidor e dois aparelhos no mesmo processo, com atraso fixo em cada sentido e tudo passando por texto. */
class Lan {
  readonly server: ServerMatch;
  readonly clients: Client[] = [];
  over = false;
  private now = 0;
  private tick: (() => void) | null = null;
  private wire: { at: number; run: () => void }[] = [];

  constructor(side: Side, private readonly lag = 3, patch: Partial<MatchConfig> = {}, saves: Partial<SaveData>[] = []) {
    const save = (i: number): SaveData => ({ ...newSave(), ...saves[i] });
    const match: MatchConfig = { ...defaultMatch(), level: 0, perTeam: 2, ...patch }, seed = 77;
    const guests: Guest[] = Array.from({ length: MAX_HUMANS }, (_, id) => ({ id, name: `P${id}`, side: id ? side : 'same', host: id === 0 }));
    const seats: Seat[] = guests.map((g) => ({ ...g, save: save(g.id), peer: { close: () => undefined, send: (m: ServerMsg) => { const raw = pack(m); this.post(() => { const got = JSON.parse(raw) as ServerMsg; if (got.t === 'snap') this.clients[g.id]!.sim.receive(got); }); } } }));
    this.server = new ServerMatch(match, seed, seats, () => { this.over = true; }, (step) => { this.tick = step; return () => { this.tick = null; }; });
    for (const g of guests) {
      const sim = new Replica({ t: 'load', you: g.id, guests, match, seed }, save(g.id), (m) => {
        const got = parseClient(pack(m), LEVELS)!;
        this.post(() => { if (got.t === 'input') this.server.input(g.id, got.ticks); else if (got.t === 'ready') this.server.ready(g.id); });
      });
      this.clients.push({ sim, input: emptyInput(), events: [] });
      sim.ready();
    }
  }
  private post(run: () => void): void { this.wire.push({ at: this.now + this.lag, run }); }

  run(seconds: number, each: () => void = () => undefined): void {
    for (let i = 0; i < Math.round(seconds * 60); i++) {
      this.now++;
      const due = this.wire.filter((m) => m.at <= this.now);
      this.wire = this.wire.filter((m) => m.at > this.now);
      for (const m of due) m.run();
      each();
      this.tick?.();
      for (const c of this.clients) { c.sim.step(c.input); c.events.push(...c.sim.drain()); }
    }
  }
  /** Distância entre onde o aparelho `i` se vê e onde o servidor o tem. */
  gap(i: number): number { const a = this.clients[i]!.sim.player.pos, b = this.server.sim.humans[i]!.player.pos; return Math.hypot(a.x - b.x, a.y - b.y, a.z - b.z); }
  /** Sem bots em campo, só as pessoas. */
  quiet(): this { this.run(0.3); this.server.sim.enemies.forEach((e) => { e.update = () => undefined; }); return this; }
  /** Põe as pessoas frente a frente, a `d` metros, num lugar com visão livre. */
  face(d: number): void {
    const { sim } = this.server, [a, b] = sim.humans.map((h) => h.player) as [typeof sim.player, typeof sim.player];
    for (const from of getLevel(0).spawns) for (let yaw = 0; yaw < 6.3; yaw += 0.2) {
      const [ax, ay, az] = sim.nav.point(sim.nav.nearest(...from.p, 2.5)), n = sim.nav.nearest(ax - Math.sin(yaw) * d, ay, az - Math.cos(yaw) * d, 0.5);
      if (n < 0) continue;
      const [bx, by, bz] = sim.nav.point(n);
      if (Math.abs(by - ay) > 0.05 || [0.5, 1, 1.6].some((h) => !sim.phys.clear(ax, ay + h, az, bx, by + h, bz, SIGHT_MASK))) continue;
      Object.assign(a.pos, { x: ax, y: ay + 0.05, z: az });
      Object.assign(b.pos, { x: bx, y: by + 0.05, z: bz });
      this.clients[0]!.input.yaw = Math.atan2(ax - bx, az - bz);
      this.clients[1]!.input.yaw = Math.atan2(bx - ax, bz - az);
      this.run(0.6);
      return;
    }
    throw new Error('sem lugar livre');
  }
}

beforeAll(initPhysics);

// Três simulações por teste: com a suíte inteira rodando junto, 5 s não bastam.
describe('partida em rede', { timeout: 40_000 }, () => {
  it('as duas pessoas e os bots aparecem em cada aparelho, cada um no seu time', () => {
    for (const side of ['same', 'rival'] as const) {
      const lan = new Lan(side).quiet();
      lan.clients.forEach((c, i) => {
        expect(c.sim.live).toBe(true);
        expect(c.sim.enemies.filter((e) => e.alive)).toHaveLength(3);
        expect(c.sim.match.board.members.filter((m) => m.human).map((m) => m.name)).toEqual([`P${i}`]);
        const other = c.sim.enemies.find((e) => c.sim.match.memberOf(e.id)?.name === `P${1 - i}`)!;
        expect(other.team).toBe(side === 'same' ? 0 : 1);
        const real = lan.server.sim.humans[1 - i]!.player.pos;
        expect(Math.hypot(other.pos.x - real.x, other.pos.z - real.z)).toBeLessThan(0.3);
      });
    }
  });

  it('o aparelho sabe que está numa partida em times', () => {
    // A câmera de quem cai, os sons e a troca de arma dependem disto.
    for (const c of new Lan('rival').clients) expect(c.sim.teams).toBe(true);
  });

  it('andar responde no mesmo passo e a posição acaba igual à do servidor', () => {
    const lan = new Lan('rival', 6).quiet(), c = lan.clients[0]!, x = { ...c.sim.player.pos };
    lan.run(0.5);
    c.input.forward = 1;
    lan.run(3 / 60);
    expect(Math.hypot(c.sim.player.pos.x - x.x, c.sim.player.pos.z - x.z)).toBeGreaterThan(0.005);
    let worst = 0;
    lan.run(3, () => { c.input.yaw += 0.02; worst = Math.max(worst, lan.gap(0)); });
    c.input.forward = 0;
    lan.run(1);
    expect(lan.gap(0)).toBeLessThan(0.03);
    // Correndo, o servidor está sempre alguns passos atrás, mas nunca longe.
    expect(worst).toBeLessThan(1.5);
  });

  it('um rival fere e derruba o outro, e os dois aparelhos contam o mesmo placar', () => {
    const lan = new Lan('rival').quiet();
    lan.face(6);
    const [a, b] = lan.clients as [Client, Client];
    a.input.fire = true;
    lan.run(4, () => { if (lan.server.sim.humans[1]!.player.alive === false) a.input.fire = false; });
    a.input.fire = false;
    lan.run(0.3);
    expect(a.events.some((e) => e.type === 'enemyHit')).toBe(true);
    expect(b.events.some((e) => e.type === 'playerHit')).toBe(true);
    expect(b.events.some((e) => e.type === 'playerDeath')).toBe(true);
    expect(a.events.some((e) => e.type === 'enemyDeath')).toBe(true);
    expect(a.sim.match.board.score).toEqual([1, 0]);
    expect(b.sim.match.board.score).toEqual([0, 1]);
    expect(b.sim.match.killer?.name).toBe('P0');
    // Volta ao campo nos dois aparelhos.
    lan.run(6);
    expect(b.sim.player.alive).toBe(true);
    expect(b.events.some((e) => e.type === 'playerSpawn')).toBe(true);
    expect(lan.gap(1)).toBeLessThan(0.05);
    expect(a.sim.enemies.filter((e) => e.alive && a.sim.match.memberOf(e.id)?.name === 'P1')).toHaveLength(1);
  });

  it('no mesmo time, sem fogo amigo ninguém se fere', () => {
    const lan = new Lan('same', 3, { friendlyFire: false }).quiet();
    lan.face(6);
    lan.clients[0]!.input.fire = true;
    lan.run(1.5);
    const q = lan.server.sim.humans[1]!.player;
    expect(q.health).toBe(q.loadout.stats.maxHealth);
  });

  it('munição prevista e do servidor terminam iguais depois de atirar e recarregar', () => {
    const lan = new Lan('rival', 5).quiet(), c = lan.clients[1]!;
    c.input.fire = true;
    lan.run(1);
    c.input.fire = false;
    c.input.reload = true;
    lan.run(4);
    const mine = c.sim.player.weapon, real = lan.server.sim.humans[1]!.player.weapon;
    expect([mine.ammo, mine.reserve]).toEqual([real.ammo, real.reserve]);
    expect(mine.reserve).toBeLessThan(mine.maxReserve + 1);
    expect(c.sim.player.shots).toBeGreaterThan(3);
    expect(c.sim.player.shots).toBe(lan.server.sim.humans[1]!.player.shots);
  });

  it('a arma na mão do outro acompanha a troca', () => {
    const lan = new Lan('rival').quiet(), [a, b] = lan.clients as [Client, Client];
    const held = (): string => b.sim.enemies.find((e) => e.alive && b.sim.match.memberOf(e.id)?.name === 'P0')!.held;
    for (const slot of [1, 2, 3, 1] as const) {
      a.input.slot = slot;
      lan.run(1.2);
      expect(held()).toBe(lan.server.sim.humans[0]!.player.slots[slot - 1]!.def.id);
    }
    // Bots continuam com a deles.
    for (const e of b.sim.enemies) if (b.sim.match.memberOf(e.id)?.name !== 'P0') expect(e.held).toBe(e.def.weapon);
  });

  it('escudo e granada na mão do outro chegam, e o tiro para no escudo', () => {
    const lan = new Lan('rival', 3, {}, [{}, { shield: true, primary: null, grenades: { frag: 2, smoke: 0, flash: 0 } }]).quiet(), [a, b] = lan.clients as [Client, Client];
    lan.face(5);
    const gear = () => a.sim.enemies.find((e) => e.alive && a.sim.match.memberOf(e.id)?.name === 'P1')!.gear;
    expect(gear()).toMatchObject({ shield: true, guard: 0, nade: null });
    b.input.aim = true;
    lan.run(0.6);
    expect(gear().guard).toBe(1);
    a.events.length = 0;
    a.input.fire = true;
    lan.run(0.4);
    a.input.fire = false;
    lan.run(0.3);
    const q = lan.server.sim.humans[1]!.player;
    expect(q.health).toBe(q.loadout.stats.maxHealth);
    expect(a.events.some((e) => e.type === 'impact' && e.surface === 'metal')).toBe(true);
    b.input.aim = false;
    b.input.slot = 4;
    lan.run(0.8);
    expect(gear()).toMatchObject({ nade: 'frag', armed: false });
    b.input.fire = true;
    lan.run(0.6);
    expect(gear().armed).toBe(true);
    b.input.fire = false;
    let thrown = false;
    lan.run(1.5, () => { thrown ||= gear().thrown; });
    expect(thrown).toBe(true);
    // Os bots não levam nada disso.
    for (const e of a.sim.enemies) if (a.sim.match.memberOf(e.id)?.name !== 'P1') expect(e.gear).toBe(NO_GEAR);
  });

  it('a granada lançada voa e estoura nos dois aparelhos', () => {
    const lan = new Lan('rival').quiet(), c = lan.clients[0]!;
    lan.server.sim.humans[0]!.player.belt.count.frag = 2;
    lan.run(0.3);
    c.input.slot = 4;
    lan.run(1);
    c.input.fire = true;
    lan.run(0.5);
    c.input.fire = false;
    lan.run(6);
    for (const q of lan.clients) {
      expect(q.events.filter((e) => e.type === 'grenadeThrow')).toHaveLength(1);
      expect(q.events.filter((e) => e.type === 'grenadeBurst')).toHaveLength(1);
    }
  });

  it('a compra vale na hora no aparelho e o servidor desconta uma vez só', () => {
    const lan = new Lan('rival').quiet(), [a, b] = lan.clients as [Client, Client], real = lan.server.sim.humans[0]!;
    real.shop!.money = 5000;
    lan.run(0.3);
    const shop = a.sim.humans[0]!.shop!;
    expect(shop.money).toBe(5000);
    expect(shop.purchase('carbine')).toBe(true);
    const seen: number[] = [];
    lan.run(1, () => seen.push(shop.money));
    const left = 5000 - WEAPONS.carbine.cost;
    expect([...new Set(seen)]).toEqual([5000, left]);
    expect([real.shop!.money, real.player.weapon.def.id, a.sim.player.weapon.def.id]).toEqual([left, 'carbine', 'carbine']);
    expect(b.sim.enemies.some((e) => e.alive && e.held === 'carbine')).toBe(true);
    a.input.fire = true;
    lan.run(1);
    a.input.fire = false;
    lan.run(1);
    expect(a.sim.player.weapon.ammo).toBe(real.player.weapon.ammo);
    expect(real.player.weapon.ammo).toBeLessThan(real.player.weapon.capacity);
  });

  it('compra que o servidor recusa volta atrás no aparelho', () => {
    const lan = new Lan('rival').quiet(), a = lan.clients[0]!, real = lan.server.sim.humans[0]!, shop = a.sim.humans[0]!.shop!;
    shop.money = 5000;
    a.sim.receive = () => undefined;
    expect(shop.purchase('carbine')).toBe(true);
    delete (a.sim as { receive?: unknown }).receive;
    lan.run(0.02);
    lan.run(1);
    expect([real.player.slots[0]!.def.id, a.sim.player.slots[0]!.def.id]).toEqual(['smg', 'smg']);
    expect(shop.money).toBe(real.shop!.money);
  });

  it('quem sai deixa a partida seguir; sem ninguém ela acaba', () => {
    const lan = new Lan('rival').quiet();
    lan.server.leave(1);
    lan.run(1);
    expect(lan.over).toBe(false);
    expect(lan.clients[0]!.sim.enemies.some((e) => e.alive && lan.clients[0]!.sim.match.memberOf(e.id)?.name === 'P1')).toBe(false);
    lan.server.leave(0);
    expect(lan.over).toBe(true);
  });

  it('com bots lutando, chega ao fim com o mesmo placar em todos', () => {
    const lan = new Lan('rival', 4, { perTeam: 4 });
    lan.run(40);
    lan.server.sim.match!.board.left = 0.2;
    lan.run(1);
    expect(lan.over).toBe(true);
    const s = lan.server.sim.match!.board;
    const [a, b] = lan.clients as [Client, Client];
    expect(s.score[0] + s.score[1]).toBeGreaterThan(0);
    expect(a.sim.status).toBe('over');
    expect(b.sim.status).toBe('over');
    expect(a.sim.match.board.score).toEqual(s.score);
    expect(b.sim.match.board.score).toEqual([s.score[1], s.score[0]]);
    // Os corpos em pé são os mesmos.
    const up = lan.server.sim.enemies.filter((e) => e.alive).length;
    expect(Math.abs(a.sim.enemies.filter((e) => e.alive).length - up)).toBeLessThanOrEqual(1);
  });
});
