import { describe, expect, it } from 'vitest';
import { applyDamage, damageAtDistance } from '../src/combat/damage';
import { WeaponState } from '../src/combat/weapon';
import { computeStats } from '../src/data/stats';
import { GEAR } from '../src/data/gear';
import { WEAPON_LIST, WEAPONS } from '../src/data/weapons';

const base = computeStats({});
const run = (w: WeaponState, seconds: number, held = false): number => { let n = 0; for (let i = 0; i < seconds * 60; i++) { w.update(1 / 60); if (w.trigger(held) === 'fire') n++; } return n; };

describe('dano', () => {
  it('cai com a distância sem passar dos limites', () => {
    for (const w of WEAPON_LIST.filter((g) => !g.melee)) {
      expect(damageAtDistance(w, 0)).toBe(w.damage);
      expect(damageAtDistance(w, w.rangeMax + 50)).toBe(w.minDamage);
      const mid = damageAtDistance(w, (w.range + w.rangeMax) / 2);
      expect(mid).toBeLessThan(w.damage);
      expect(mid).toBeGreaterThan(w.minDamage);
    }
  });
  it('proteção absorve 60% até acabar', () => {
    const v = { health: 100, armor: 30 };
    expect(applyDamage(v, 40)).toMatchObject({ dealt: 16, absorbed: 24, killed: false });
    expect(applyDamage(v, 40)).toMatchObject({ dealt: 34, absorbed: 6 });
    expect(v).toEqual({ health: 50, armor: 0 });
  });
  it('a Harpia derruba com um tiro quem usa colete leve, e só o militar segura', () => {
    const hit = (armor: number, absorb?: number): boolean => applyDamage({ health: 100, armor }, WEAPONS.antimat.minDamage, absorb).killed;
    expect([hit(0), hit(GEAR.vest.armor, GEAR.vest.absorb), hit(GEAR.military.armor, GEAR.military.absorb)]).toEqual([true, true, false]);
  });
  it('mata uma única vez e ignora dano inválido', () => {
    const v = { health: 10, armor: 0 };
    expect(applyDamage(v, 50).killed).toBe(true);
    expect(applyDamage(v, 50)).toEqual({ dealt: 0, absorbed: 0, killed: false });
    const u = { health: 10, armor: 0 };
    for (const bad of [0, -5, NaN]) applyDamage(u, bad);
    expect(u.health).toBe(10);
  });
});

describe('armas', () => {
  it('respeita a cadência', () => {
    const w = new WeaponState(WEAPONS.carbine, base);
    expect(run(w, 1, true)).toBeGreaterThanOrEqual(10);
    expect(run(new WeaponState(WEAPONS.carbine, base), 1, true)).toBeLessThanOrEqual(11);
  });
  it('semiautomática exige soltar o gatilho', () => {
    expect(run(new WeaponState(WEAPONS.pistol, base), 1, true)).toBe(1);
  });
  it('pente vazio não dispara e acusa uma vez por toque', () => {
    const w = new WeaponState(WEAPONS.pistol, base);
    w.ammo = 0;
    expect([w.trigger(true), w.trigger(true), w.trigger(false), w.trigger(true)]).toEqual(['dry', 'none', 'none', 'dry']);
  });
  it('recarga conserva o total de munição', () => {
    const w = new WeaponState(WEAPONS.smg, base);
    w.ammo = 5; w.reserve = 20;
    expect(w.startReload()).toBe(true);
    expect(w.trigger(true)).toBe('none');
    run(w, WEAPONS.smg.reloadTime + 0.1);
    expect([w.ammo, w.reserve]).toEqual([25, 0]);
    expect(w.startReload()).toBe(false);
  });
  it('cancelar a recarga não cria munição', () => {
    const w = new WeaponState(WEAPONS.smg, base);
    w.ammo = 5; w.startReload(); w.update(0.5); w.cancelReload(); run(w, 3);
    expect(w.ammo).toBe(5);
  });
  it('escopeta de bombear recarrega um cartucho por vez', () => {
    const w = new WeaponState(WEAPONS.pump, base), seen: string[] = [];
    w.ammo = 5; w.reserve = 9;
    expect(w.startReload()).toBe(true);
    for (let i = 0; i < 60 * (WEAPONS.pump.reloadTime * 3 + 0.2); i++) { const s = w.update(1 / 60); if (s) seen.push(`${s} ${w.ammo}`); }
    expect(seen).toEqual(['next 6', 'next 7', 'end 8']);
    expect([w.reserve, w.reloading]).toEqual([6, 0]);
  });
  it('atirar no meio da recarga por cartucho interrompe e conserva o que entrou', () => {
    const w = new WeaponState(WEAPONS.pump, base);
    w.ammo = 0; w.reserve = 9; w.startReload();
    expect(w.trigger(true)).toBe('none');
    w.trigger(false); run(w, WEAPONS.pump.reloadTime * 1.5);
    expect([w.ammo, w.reloading > 0]).toEqual([1, true]);
    expect([w.trigger(true), w.ammo, w.reserve, w.reloading]).toEqual(['fire', 0, 8, 0]);
  });
  it('upgrades alteram reserva e recarga', () => {
    const w = new WeaponState(WEAPONS.carbine, computeStats({ reserve: 2, reload: 3 }));
    expect(w.maxReserve).toBe(180);
    expect(w.reloadTime).toBeCloseTo(2.2 * 0.7);
  });
  it('dispersão cresce atirando e volta ao normal', () => {
    const w = new WeaponState(WEAPONS.carbine, base);
    run(w, 0.8, true);
    expect(w.spread).toBeGreaterThan(WEAPONS.carbine.spread + 0.5);
    run(w, 2);
    expect(w.spread).toBeCloseTo(WEAPONS.carbine.spread);
  });
});
