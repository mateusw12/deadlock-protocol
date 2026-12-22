import { beforeAll, describe, expect, it } from 'vitest';
import { GUARD_TIME, HEAD_BONUS } from '../src/combat/shield';
import { initPhysics } from '../src/core/physics';
import { GEAR, GEAR_LIST } from '../src/data/gear';
import { computeStats } from '../src/data/stats';
import { buyGear, buyWeapon, equipWeapon, wear, type ShopResult } from '../src/persistence/economy';
import { newSave, parseSave, SAVE_VERSION, type SaveData } from '../src/persistence/save';
import { Arena, foe } from './helpers/arena';

const base = computeStats({}).startArmor;
const ok = (r: ShopResult): SaveData => { if (!r.ok) throw new Error(r.reason); return r.save; };
const rich = (o: Partial<SaveData> = {}): SaveData => ({ ...newSave(), credits: 99_999, completed: 4, ...o });
/** Inimigo parado a dez metros, já atirando no jogador, que tem vida de sobra. */
const duel = (loadout: ConstructorParameters<typeof Arena>[1] = {}, z = -10): Arena => {
  const a = new Arena([{ ...foe(0, z, z < 0 ? Math.PI : 0, 'marksman'), alerted: true }], { stats: { ...computeStats({}), maxHealth: 5000 }, ...loadout });
  return a;
};

beforeAll(initPhysics);

describe('coletes', () => {
  it('somam à proteção inicial, e o militar mais que o policial', () => {
    expect(new Arena([]).sim.player.armor).toBe(base);
    expect(new Arena([], { vest: 'vest' }).sim.player.armor).toBe(base + GEAR.vest.armor);
    expect(new Arena([], { vest: 'military' }).sim.player.armor).toBe(base + GEAR.military.armor);
    expect(GEAR.military.armor).toBeGreaterThan(GEAR.vest.armor);
  });
  it('reduzem o dano que chega na vida', () => {
    const lost = (vest: 'vest' | 'military' | null): number => { const p = new Arena([], { vest }).sim.player; p.damage(30); return 100 - p.health; };
    expect(lost('vest')).toBeLessThan(lost(null));
    expect(lost('military')).toBeLessThan(lost('vest'));
  });
  it('tiro na cabeça dói mais sem capacete e igual ao do corpo com ele', () => {
    const lost = (vest: 'vest' | 'military', head: boolean): number => { const p = new Arena([], { vest }).sim.player; p.damage(20, head); return 100 - p.health; };
    expect(lost('vest', true)).toBeCloseTo(lost('vest', false) * HEAD_BONUS, 5);
    expect(lost('military', true)).toBeCloseTo(lost('military', false), 5);
  });
  it('só o alto do corpo conta como cabeça, em pé ou agachado', () => {
    const { player: p } = new Arena([]).sim;
    expect(p.isHead({ x: 0, y: p.pos.y + 1.65, z: 0 })).toBe(true);
    expect(p.isHead({ x: 0, y: p.pos.y + 1.2, z: 0 })).toBe(false);
    p.crouched = true;
    expect(p.isHead({ x: 0, y: p.pos.y + 1.05, z: 0 })).toBe(true);
  });
  it('o militar deixa mais lento', () => {
    const walk = (vest: 'vest' | 'military'): number => { const a = new Arena([], { vest }); a.input.forward = 1; a.run(1); return -a.sim.player.pos.z; };
    expect(walk('military')).toBeLessThan(walk('vest'));
  });
});

describe('escudo na partida', () => {
  it('deixa a arma principal na base e começa com a pistola', () => {
    const { player: p } = new Arena([], { primary: 'carbine', shield: true }).sim;
    expect(p.slots[0]).toBeNull();
    expect(p.weapon.def.id).toBe('pistol');
  });
  it('a roda e a tecla 1 nunca trazem arma grande', () => {
    const a = new Arena([], { primary: 'carbine', shield: true });
    for (const s of [1, 'next', 'next', 'prev', 1] as const) { a.input.slot = s; a.run(0.5); expect(a.sim.player.weapon.def.slot).not.toBe('primary'); }
  });
  it('levantado, repele os tiros de frente; abaixado, eles voltam a machucar', () => {
    const a = duel({ shield: true });
    a.input.aim = true;
    // Agachado o escudo cobre o corpo todo.
    a.input.crouch = true;
    a.run(25, () => a.of('shieldHit').length >= 4);
    expect(a.of('shieldHit').length).toBeGreaterThanOrEqual(4);
    expect(a.of('playerHit')).toHaveLength(0);
    expect(a.of('shieldHit').every((e) => e.raised)).toBe(true);
    a.input.aim = false;
    expect(a.run(30, () => a.of('playerHit').length > 0)).toBe(true);
  });
  it('não protege as costas', () => {
    const a = duel({ shield: true }, 10);
    a.input.aim = true;
    expect(a.run(30, () => a.of('playerHit').length > 0)).toBe(true);
    expect(a.of('shieldHit')).toHaveLength(0);
  });
  it('levantado não atira; abaixado atira', () => {
    const a = new Arena([], { shield: true });
    a.input.aim = true; a.run(GUARD_TIME + 0.1);
    a.input.fire = true; a.run(0.5);
    expect(a.of('playerShot')).toHaveLength(0);
    a.input.aim = a.input.fire = false; a.run(GUARD_TIME + 0.1);
    a.input.fire = true; a.run(0.1);
    expect(a.of('playerShot')).toHaveLength(1);
  });
  it('anda mais devagar com ele, e mais ainda levantado, sem correr', () => {
    const walk = (shield: boolean, aim: boolean): number => { const a = new Arena([], { shield }); a.input.aim = aim; a.run(0.3); a.input.forward = 1; a.input.sprint = aim; a.run(1); return -a.sim.player.pos.z; };
    const free = walk(false, false), down = walk(true, false), up = walk(true, true);
    expect(down).toBeLessThan(free * 0.9);
    expect(up).toBeLessThan(down * 0.8);
    expect(up).toBeGreaterThan(1);
  });
  it('baixa sozinho para recarregar, e a recarga automática espera ele descer', () => {
    const a = new Arena([], { shield: true }), p = a.sim.player;
    a.input.aim = true; a.run(0.4);
    p.weapon.ammo = 0; a.run(0.5);
    expect(p.weapon.reloading).toBe(0);
    expect(p.guard).toBe(1);
    a.input.reload = true; a.run(0.4);
    expect(p.weapon.reloading).toBeGreaterThan(0);
    expect(p.guard).toBe(0);
  });
  it('com a faca, o botão direito levanta o escudo em vez de estocar', () => {
    const a = new Arena([], { shield: true }).draw();
    a.input.aim = true; a.run(0.5);
    expect(a.of('swing')).toHaveLength(0);
    expect(a.sim.player.guard).toBe(1);
  });
  it('segura a maior parte de uma explosão de frente', () => {
    const lost = (shield: boolean): number => {
      const a = new Arena([], { shield }); a.input.aim = true; a.run(0.4);
      a.sim.grenades.throw('frag', { x: 0, y: 1, z: -3 }, { x: 0, y: 1, z: -3 }, { x: 0, y: 0, z: 0 }); a.run(2);
      return 100 - a.sim.player.health;
    };
    expect(lost(true)).toBeLessThan(lost(false) * 0.5);
  });
});

describe('loja e save da proteção', () => {
  it('compra, veste e troca de colete sem perder o outro', () => {
    const s = ok(buyGear(ok(buyGear(rich(), 'vest')), 'military'));
    expect(s).toMatchObject({ gear: ['vest', 'military'], vest: 'military', credits: 99_999 - GEAR.vest.cost - GEAR.military.cost });
    expect(ok(wear(s, 'vest', true)).vest).toBe('vest');
    expect(ok(wear(s, 'military', false)).vest).toBeNull();
    expect(buyGear(s, 'vest').ok).toBe(false);
  });
  it('escudo e arma principal se revezam', () => {
    const s = ok(buyGear(ok(buyWeapon(rich(), 'carbine')), 'shield'));
    expect(s).toMatchObject({ shield: true, primary: null });
    expect(ok(equipWeapon(s, 'carbine'))).toMatchObject({ shield: false, primary: 'carbine' });
    expect(ok(equipWeapon(s, 'pistol')).shield).toBe(true);
  });
  it('respeita saldo e fase', () => {
    expect(buyGear(rich({ credits: 10 }), 'vest').ok).toBe(false);
    expect(buyGear(rich({ completed: 0 }), 'military').ok).toBe(false);
    expect(wear(rich(), 'shield', true).ok).toBe(false);
    expect(GEAR_LIST.every((g) => g.requiresLevel < 5)).toBe(true);
  });
  it('save: ida e volta, migração da v5 e valores adulterados', () => {
    const s = ok(buyGear(ok(buyGear(rich(), 'shield')), 'vest'));
    expect(parseSave(JSON.stringify(s), 5)).toMatchObject({ gear: ['vest', 'shield'], vest: 'vest', shield: true, primary: null });
    expect(parseSave(JSON.stringify({ version: 5, credits: 7, weapons: ['smg'], primary: 'smg', completed: 1 }), 5)).toMatchObject({ gear: [], vest: null, shield: false, primary: 'smg' });
    expect(parseSave(JSON.stringify({ version: SAVE_VERSION, gear: ['vest', 'tanque'], vest: 'military', shield: true, weapons: ['smg'], primary: 'smg' }), 5)).toMatchObject({ gear: ['vest'], vest: null, shield: false, primary: 'smg' });
  });
});
