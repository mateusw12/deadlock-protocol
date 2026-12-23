import { describe, expect, it } from 'vitest';
import { buyGrenade, buyUpgrade, buyWeapon, completeLevel, equipWeapon, isUnlocked, rewardFor, upgradeBlocker, type ShopResult } from '../src/persistence/economy';
import { newSave, parseSave, SAVE_VERSION, type SaveData } from '../src/persistence/save';
import { computeStats, upgradeValue } from '../src/data/stats';
import { GRENADE_LIST, GRENADES } from '../src/data/grenades';
import { UPGRADE_LIST } from '../src/data/upgrades';
import { WEAPON_LIST, WEAPONS } from '../src/data/weapons';

const rich = (o: Partial<SaveData> = {}): SaveData => ({ ...newSave(), credits: 100_000, completed: 5, ...o });
const ok = (r: ShopResult): SaveData => { if (!r.ok) throw new Error(r.reason); return r.save; };

describe('loja', () => {
  it('desconta o preço e equipa a arma comprada', () => {
    const s = ok(buyWeapon(rich(), 'carbine'));
    expect(s.credits).toBe(100_000 - WEAPONS.carbine.cost);
    expect(s.primary).toBe('carbine');
  });
  it('nunca deixa o saldo negativo', () => {
    const s = rich({ credits: WEAPONS.smg.cost - 1 });
    expect(buyWeapon(s, 'smg').ok).toBe(false);
    expect(s.credits).toBe(WEAPONS.smg.cost - 1);
    expect(ok(buyWeapon(rich({ credits: WEAPONS.smg.cost }), 'smg')).credits).toBe(0);
  });
  it('recusa compra duplicada', () => {
    expect(buyWeapon(ok(buyWeapon(rich(), 'smg')), 'smg').ok).toBe(false);
  });
  it('respeita a fase exigida', () => {
    expect(buyWeapon(rich({ completed: 0 }), 'marksman')).toEqual({ ok: false, reason: 'Conclua a fase 2' });
  });
  it('só equipa o que foi comprado', () => {
    expect(equipWeapon(rich(), 'shotgun').ok).toBe(false);
    const s = ok(buyWeapon({ ...rich(), completed: 1 }, 'revolver'));
    expect(s).toMatchObject({ sidearm: 'revolver', primary: null });
    expect(ok(equipWeapon(s, 'pistol')).sidearm).toBe('pistol');
  });
  it('faca comprada vai para o próprio espaço e dá para voltar à inicial', () => {
    const s = ok(buyWeapon(rich({ primary: 'smg', weapons: ['pistol', 'knife', 'smg'] }), 'karambit'));
    expect(s).toMatchObject({ primary: 'smg', sidearm: 'pistol', melee: 'karambit', credits: 100_000 - WEAPONS.karambit.cost });
    expect(ok(equipWeapon(s, 'knife')).melee).toBe('knife');
    expect(buyWeapon(newSave(), 'knife').ok).toBe(false);
  });
  it('as armas novas compram, equipam no espaço certo e respeitam a fase', () => {
    for (const id of ['autopistol', 'pdw', 'battle', 'scout', 'lever', 'rotary', 'minigun', 'pump', 'antimat', 'precision'] as const) {
      const w = WEAPONS[id];
      expect(buyWeapon(rich({ completed: w.requiresLevel - 1 }), id).ok, id).toBe(false);
      expect(ok(buyWeapon(rich({ completed: w.requiresLevel }), id))[w.slot], id).toBe(id);
    }
  });
  it('nenhuma arma de fogo é pior em tudo que outra do mesmo espaço e mais barata', () => {
    const guns = WEAPON_LIST.filter((w) => !w.melee);
    // Quanto maior, melhor.
    const score = (w: (typeof guns)[number]): number[] => [w.damage * w.pellets, (w.damage * w.pellets * w.fireRate) / 60, w.range, w.capacity, w.capacity * w.damage * w.pellets, -w.spread * w.aimSpread, -w.reloadTime, w.mobility, -w.recoil, -w.aimZoom];
    for (const w of guns) for (const o of guns) {
      if (o === w || o.slot !== w.slot || o.cost > w.cost) continue;
      expect(score(w).some((v, i) => v > score(o)[i]!), `${w.id} não supera ${o.id} em nada`).toBe(true);
    }
  });
  it('sobe cada upgrade até o máximo e para', () => {
    for (const u of UPGRADE_LIST) {
      let s = rich({ upgrades: u.requires ? { [u.requires.upgrade]: u.requires.level } : {} });
      for (let i = 0; i < u.costs.length; i++) s = ok(buyUpgrade(s, u.id));
      expect(s.upgrades[u.id]).toBe(u.costs.length);
      expect(s.credits).toBe(100_000 - u.costs.reduce((a, b) => a + b, 0));
      expect(upgradeBlocker(s, u.id)).toBe('Nível máximo');
      expect(buyUpgrade(s, u.id).ok).toBe(false);
    }
  });
  it('exige o pré-requisito', () => {
    expect(upgradeBlocker(rich(), 'vitality')).toContain('Placas compostas');
    expect(upgradeBlocker(rich({ upgrades: { armor: 1 } }), 'vitality')).toBeNull();
  });
  it('não acumula bônus ao recalcular e ignora níveis acima do máximo', () => {
    const lv = { reserve: 2, armor: 3 };
    expect(computeStats(lv)).toEqual(computeStats(lv));
    expect(computeStats(lv)).toMatchObject({ reserveMul: 1.5, startArmor: 125, maxHealth: 100 });
    expect(upgradeValue('armor', 99)).toBe(upgradeValue('armor', 3));
  });
});

describe('granadas', () => {
  it('compra desconta, soma no cinto e para no limite', () => {
    let s = rich();
    for (const g of GRENADE_LIST) for (let i = 0; i < g.max; i++) s = ok(buyGrenade(s, g.id));
    expect(s.grenades).toEqual({ frag: 1, smoke: 1, flash: 2 });
    expect(s.credits).toBe(100_000 - GRENADE_LIST.reduce((n, g) => n + g.cost * g.max, 0));
    for (const g of GRENADE_LIST) expect(buyGrenade(s, g.id).ok).toBe(false);
  });
  it('sem crédito não compra', () => { expect(buyGrenade(rich({ credits: GRENADES.flash.cost - 1 }), 'flash').ok).toBe(false); });
  it('concluir a fase gasta só as usadas', () => {
    const s = rich({ grenades: { frag: 1, smoke: 1, flash: 2 } });
    const o = { level: 0, objectives: 0, bounty: 0, levelReward: 0, time: 60, accuracy: 0.5 };
    expect(completeLevel(s, { ...o, grenades: { frag: 1, smoke: 0, flash: 1 } }, 5).grenades).toEqual({ frag: 0, smoke: 1, flash: 1 });
    expect(completeLevel(s, o, 5).grenades).toEqual(s.grenades);
  });
});

describe('progressão', () => {
  const out = (level: number) => ({ level, objectives: 300, bounty: 100, levelReward: 400, time: 90, accuracy: 0.5 });
  it('desbloqueia em sequência', () => {
    let s = newSave();
    expect([0, 1].map((l) => isUnlocked(s, l))).toEqual([true, false]);
    s = completeLevel(s, out(0), 5);
    expect([0, 1, 2].map((l) => isUnlocked(s, l))).toEqual([true, true, false]);
  });
  it('não aceita pular fase', () => {
    const s = newSave();
    expect(completeLevel(s, out(3), 5)).toEqual(s);
  });
  it('repetição rende metade e não regride progresso', () => {
    let s = completeLevel(completeLevel(newSave(), out(0), 5), out(1), 5);
    const before = s.credits;
    expect(rewardFor(s, out(0))).toMatchObject({ total: 400, firstTime: false });
    s = completeLevel(s, { ...out(0), time: 60, accuracy: 0.2 }, 5);
    expect(s).toMatchObject({ credits: before + 400, completed: 2, records: { 0: { bestTime: 60, bestAccuracy: 0.5 } } });
  });
  it('a última fase não passa do total', () => {
    expect(completeLevel(rich({ completed: 4 }), out(4), 5).completed).toBe(5);
  });
});

describe('save', () => {
  it('ida e volta preserva tudo', () => {
    const s = ok(buyUpgrade(ok(buyWeapon(rich(), 'carbine')), 'armor'));
    expect(parseSave(JSON.stringify(s), 5)).toEqual(s);
  });
  it('sobrevive a lixo e versões futuras', () => {
    for (const raw of [null, '', '{', '[]', '42', 'null', JSON.stringify({ version: SAVE_VERSION + 1, credits: 5 })]) expect(parseSave(raw, 5)).toEqual(newSave());
  });
  it('sanitiza valores adulterados', () => {
    const s = parseSave(JSON.stringify({ version: 2, credits: -50, weapons: ['bazuca', 'smg', 'smg'], primary: 'marksman', upgrades: { armor: 99, foo: 3 }, completed: 42, records: { 0: 'x' } }), 5);
    expect(s).toMatchObject({ credits: 0, weapons: ['pistol', 'knife', 'smg'], primary: null, upgrades: { armor: 3 }, completed: 5, records: {} });
  });
  it('migra a versão 1', () => {
    expect(parseSave(JSON.stringify({ version: 1, credits: 10, completed: [0, 1, 3] }), 5).completed).toBe(2);
  });
  it('migra a versão 2, que não tinha arma secundária, sem perder a compra', () => {
    const s = parseSave(JSON.stringify({ version: 2, credits: 10, weapons: ['pistol', 'smg'], primary: 'smg', completed: 1 }), 5);
    expect(s).toMatchObject({ primary: 'smg', sidearm: 'pistol', melee: 'knife', weapons: ['pistol', 'knife', 'smg'] });
  });
  it('migra a versão 3: mantém créditos e armas e ganha a faca', () => {
    const s = parseSave(JSON.stringify({ version: 3, credits: 777, weapons: ['pistol', 'revolver', 'lmg'], primary: 'lmg', sidearm: 'revolver', upgrades: { armor: 2 }, completed: 4, records: {} }), 5);
    expect(s).toEqual({ version: SAVE_VERSION, credits: 777, weapons: ['pistol', 'knife', 'revolver', 'lmg'], primary: 'lmg', sidearm: 'revolver', melee: 'knife', grenades: { frag: 0, smoke: 0, flash: 0 }, gear: [], vest: null, shield: false, upgrades: { armor: 2 }, completed: 4, records: {} });
  });
  it('migra a versão 4: nada se perde e o cinto começa vazio', () => {
    const old = { version: 4, credits: 321, weapons: ['pistol', 'knife', 'smg', 'karambit'], primary: 'smg', sidearm: 'pistol', melee: 'karambit', upgrades: { reload: 1 }, completed: 2, records: { 0: { bestTime: 90, bestAccuracy: 0.5 } } };
    expect(parseSave(JSON.stringify(old), 5)).toEqual({ ...old, version: SAVE_VERSION, grenades: { frag: 0, smoke: 0, flash: 0 }, gear: [], vest: null, shield: false });
  });
  it('granadas adulteradas voltam ao limite do cinto', () => {
    expect(parseSave(JSON.stringify({ version: SAVE_VERSION, grenades: { frag: 99, smoke: -1, flash: 'x', bomba: 3 } }), 5).grenades).toEqual({ frag: 1, smoke: 0, flash: 0 });
  });
  it('não aceita arma de fogo no espaço da faca', () => {
    expect(parseSave(JSON.stringify({ version: SAVE_VERSION, weapons: ['smg'], melee: 'smg' }), 5).melee).toBe('knife');
  });
  it('não aceita arma principal no espaço da secundária', () => {
    expect(parseSave(JSON.stringify({ version: 3, weapons: ['smg'], sidearm: 'smg' }), 5).sidearm).toBe('pistol');
  });
  it('todas as armas cabem no orçamento da campanha em algum momento', () => {
    expect(WEAPON_LIST.every((w) => w.requiresLevel < 5)).toBe(true);
  });
});
