import { beforeAll, describe, expect, it } from 'vitest';
import { PIN_TIME, THROW_TIME } from '../src/combat/grenades';
import { initPhysics } from '../src/core/physics';
import { GRENADES, type GrenadeCounts } from '../src/data/grenades';
import { Arena, foe } from './helpers/arena';

const ALL: GrenadeCounts = { frag: 1, smoke: 1, flash: 2 };
beforeAll(initPhysics);

/** Segura e solta: `short` é o botão direito. */
const toss = (a: Arena, short = false): void => {
  a.input[short ? 'aim' : 'fire'] = true; a.run(PIN_TIME + 0.1);
  a.input.fire = a.input.aim = false; a.run(THROW_TIME + 0.05);
};
const pull = (a: Arena, seconds = 0.5): void => { a.input.slot = 4; a.run(seconds); };
/** Estoura uma granada já solta num ponto, sem depender da mira. */
const drop = (a: Arena, id: 'frag' | 'smoke' | 'flash', x: number, z: number): void => { a.sim.grenades.throw(id, { x, y: 1, z }, { x, y: 0.1, z }, { x: 0, y: 0, z: 0 }); };

describe('granada na mão', () => {
  it('a tecla 4 saca, troca o tipo e pula o que acabou', () => {
    const a = new Arena([], { grenades: { frag: 1, flash: 1 } });
    pull(a);
    expect(a.sim.player.holding).toBe(true);
    expect(a.sim.player.belt.selected).toBe('frag');
    pull(a);
    expect(a.sim.player.belt.selected).toBe('flash');
    pull(a);
    expect(a.of('grenadeDraw').map((e) => e.id)).toEqual(['frag', 'flash', 'frag']);
  });
  it('sem granada, a tecla 4, o G e a roda não mudam nada', () => {
    const a = new Arena([]);
    pull(a);
    a.input.quick = true; a.run(1);
    expect(a.sim.player.holding).toBe(false);
    a.input.slot = 'next'; a.run(0.5);
    a.input.slot = 'next'; a.run(0.5);
    expect(a.sim.player.active).toBe(1);
  });
  it('a roda passa pela granada depois da faca', () => {
    const a = new Arena([], { primary: 'smg', grenades: ALL });
    const seen: string[] = [];
    for (let i = 0; i < 4; i++) { a.input.slot = 'next'; a.run(0.5); seen.push(a.sim.player.holding ? 'granada' : a.sim.player.weapon.def.id); }
    expect(seen).toEqual(['pistol', 'knife', 'granada', 'smg']);
    a.input.slot = 'prev'; a.run(0.5);
    expect(a.sim.player.holding).toBe(true);
  });
  it('segurar não solta; soltar arremessa, gasta uma e devolve a arma anterior', () => {
    const a = new Arena([], { primary: 'smg', grenades: ALL });
    const ammo = a.sim.player.weapon.ammo;
    pull(a);
    a.input.fire = true; a.run(3);
    expect(a.of('grenadePin')).toHaveLength(1);
    expect(a.of('grenadeThrow')).toHaveLength(0);
    a.input.fire = false; a.run(THROW_TIME + 0.05);
    expect(a.of('grenadeThrow')).toMatchObject([{ id: 'frag', how: 'long' }]);
    const p = a.sim.player;
    expect([p.holding, p.weapon.def.id, p.weapon.ammo, p.belt.count.frag, p.belt.used.frag]).toEqual([false, 'smg', ammo, 0, 1]);
  });
  it('o botão direito joga mais perto', () => {
    const land = (short: boolean): number => { const a = new Arena([], { grenades: { smoke: 1 } }); pull(a); toss(a, short); a.run(6); return Math.abs(a.of('grenadeBurst')[0]!.p.z); };
    const far = land(false), near = land(true);
    expect(near).toBeGreaterThan(2);
    expect(near).toBeLessThan(9);
    expect(far).toBeGreaterThan(near + 4);
  });
  it('trocar de arma com o pino puxado guarda a granada sem gastar', () => {
    const a = new Arena([], { grenades: ALL });
    pull(a);
    a.input.fire = true; a.run(1);
    a.input.slot = 2; a.run(0.1);
    a.input.fire = false; a.run(1);
    expect(a.sim.player.holding).toBe(false);
    expect(a.sim.player.belt.count.frag).toBe(1);
    expect(a.of('grenadeThrow')).toHaveLength(0);
  });
  it('G arremessa direto, mesmo mirando ou com a faca na mão', () => {
    const a = new Arena([], { primary: 'smg', grenades: ALL });
    a.input.aim = true; a.run(0.5);
    a.input.quick = true; a.run(1.2);
    expect(a.of('grenadeThrow')).toMatchObject([{ id: 'frag', how: 'long' }]);
    expect(a.sim.player.weapon.def.id).toBe('smg');
    a.input.aim = false; a.input.slot = 3; a.run(0.6);
    a.input.quick = true; a.run(1.2);
    expect(a.of('grenadeThrow')).toHaveLength(2);
    expect(a.sim.player.weapon.def.id).toBe('knife');
  });
  it('com a granada na mão não há tiro, recarga nem mira', () => {
    const a = new Arena([], { primary: 'smg', grenades: ALL });
    a.sim.player.weapon.ammo = 3;
    pull(a);
    a.input.aim = a.input.reload = true; a.run(0.5);
    expect([a.sim.player.aim, a.sim.player.weapon.reloading]).toEqual([0, 0]);
    expect(a.of('playerShot')).toHaveLength(0);
  });
});

describe('explosiva na partida', () => {
  it('mata de perto, fere de longe e poupa quem está fora do alcance', () => {
    const a = new Arena([foe(0, -10), foe(4.6, -10), foe(0, 5)]);
    for (const e of a.sim.enemies) e.stun(5);
    drop(a, 'frag', 0.8, -10); a.run(GRENADES.frag.fuse + 0.1);
    const [near, mid, far] = a.sim.enemies;
    expect(near!.alive).toBe(false);
    expect(mid!.alive).toBe(true);
    expect(mid!.health).toBeLessThan(80);
    expect(far!.health).toBe(80);
    expect(a.sim.kills).toBe(1);
    expect(a.of('enemyDeath')[0]!.stealth).toBe(false);
  });
  it('parede segura a explosão', () => {
    const a = new Arena([foe(0, -10)], {}, (b) => { b.wall(-4, -9, 4, -9, 0, 3, 'concrete'); });
    a.sim.enemies[0]!.stun(5);
    drop(a, 'frag', 0, -8); a.run(GRENADES.frag.fuse + 0.1);
    expect(a.sim.enemies[0]!.health).toBe(80);
  });
  it('machuca quem jogou, mas menos', () => {
    const a = new Arena([]);
    drop(a, 'frag', 0, -3); a.run(GRENADES.frag.fuse + 0.1);
    const lost = 100 - a.sim.player.health;
    expect(a.of('playerHit')).toHaveLength(1);
    expect(a.sim.player.alive).toBe(true);
    expect(lost).toBeGreaterThan(20);
    const b = new Arena([]);
    drop(b, 'frag', 0, -0.5); b.run(GRENADES.frag.fuse + 0.1);
    expect(b.sim.status).toBe('lost');
  });
  it('quem vê a granada corre para longe dela', () => {
    const a = new Arena([foe(0, -10, Math.PI)]);
    const e = a.sim.enemies[0]!;
    drop(a, 'frag', 0, -9);
    a.run(1.4);
    expect(e.fleeing).toBeGreaterThan(0);
    expect(Math.hypot(e.pos.x, e.pos.z + 9)).toBeGreaterThan(3);
    expect(a.of('enemyShot')).toHaveLength(0);
  });
  it('a explosão alerta quem ouve, na direção dela', () => {
    const a = new Arena([foe(0, -14)]);
    drop(a, 'frag', 10, 0); a.run(GRENADES.frag.fuse + 0.2);
    const e = a.sim.enemies[0]!;
    expect(e.state).not.toBe('patrol');
    expect(e.lastSeen.x).toBeGreaterThan(8);
  });
});

describe('luz na partida', () => {
  it('atordoa quem olha: não atira nem anda, e depois volta', () => {
    const a = new Arena([foe(0, -10, Math.PI)]);
    const e = a.sim.enemies[0]!;
    expect(a.run(4, () => e.state === 'attack')).toBe(true);
    a.sim.player.yaw = a.input.yaw = Math.PI;
    drop(a, 'flash', 0, -4);
    expect(a.run(3, () => a.of('enemyStunned').length > 0)).toBe(true);
    const { seconds } = a.of('enemyStunned')[0]!;
    expect(seconds).toBeGreaterThanOrEqual(2);
    expect(seconds).toBeLessThanOrEqual(4);
    a.events.length = 0;
    const from = { ...e.pos };
    a.run(seconds - 0.1);
    expect(a.of('enemyShot')).toHaveLength(0);
    expect(Math.hypot(e.pos.x - from.x, e.pos.z - from.z)).toBeLessThan(0.05);
    expect(a.run(4, () => e.state === 'attack')).toBe(true);
  });
  it('não pega quem está de costas ou atrás da parede', () => {
    const a = new Arena([foe(0, -10), foe(8, -10, Math.PI)], {}, (b) => { b.wall(6, -9, 10, -9, 0, 3, 'concrete'); });
    drop(a, 'flash', 0, -4);
    // Pavio curto: com tempo, o quique chamaria a atenção dos dois.
    a.sim.grenades.live[0]!.fuse = 0.05; a.run(0.2);
    expect(a.of('grenadeBurst')).toHaveLength(1);
    expect(a.of('enemyStunned')).toHaveLength(0);
  });
  it('cega o jogador pelo ângulo', () => {
    const seen = (yaw: number): number => { const a = new Arena([]); a.input.yaw = yaw; drop(a, 'flash', 0, -4); a.run(GRENADES.flash.fuse + 0.1); return a.of('flashed')[0]?.strength ?? 0; };
    expect(seen(0)).toBeGreaterThan(0.9);
    expect(seen(Math.PI)).toBeLessThan(0.2);
  });
});

describe('fumaça na partida', () => {
  it('faz o inimigo perder o jogador, procurar e parar de atirar', () => {
    const a = new Arena([foe(0, -14, Math.PI)]);
    const e = a.sim.enemies[0]!;
    expect(a.run(4, () => e.state === 'attack')).toBe(true);
    a.sim.player.health = 1e6;
    drop(a, 'smoke', 0, -6);
    expect(a.run(5, () => !e.seesPlayer && e.state === 'chase')).toBe(true);
    // Quem entra na nuvem pode achar o jogador do outro lado; até lá, nenhum tiro.
    a.events.length = 0;
    a.run(1);
    expect(a.of('enemyShot')).toHaveLength(0);
  });
  it('tiros do jogador atravessam', () => {
    const a = new Arena([foe(0, -10)], { primary: 'smg' });
    a.sim.enemies[0]!.stun(20);
    drop(a, 'smoke', 0, -5); a.run(3);
    expect(a.sim.grenades.clouds).toHaveLength(1);
    const e = a.sim.enemies[0]!;
    a.input.yaw = Math.atan2(-e.pos.x, -e.pos.z); a.input.pitch = -0.05;
    a.input.aim = true; a.run(0.5);
    a.input.fire = true; a.run(0.6);
    expect(a.of('enemyHit').length).toBeGreaterThan(0);
  });
});
