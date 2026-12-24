// Dados de exemplo do DemoHost e plantas das fases, tirados da versão web (só leitura).
// Uso: node --experimental-transform-types tools/unity/ui/demo.mjs && python tools/unity/ui/plans.py
import { register } from 'node:module';
import { mkdirSync, writeFileSync } from 'node:fs';
register('./ts-hook.mjs', import.meta.url);
const root = new URL('../../../', import.meta.url), src = new URL('src/', root), load = (p) => import(new URL(p, src));
const [{ getLevel, LEVEL_COUNT }, { WEAPON_LIST }, { GEAR_LIST }, { GRENADE_LIST }, { UPGRADE_LIST }, { ARENAS }, { CATALOG }] =
  await Promise.all(['levels/index.ts', 'data/weapons.ts', 'data/gear.ts', 'data/grenades.ts', 'data/upgrades.ts', 'match/bomb/arenas.ts', 'match/bomb/arsenal.ts'].map(load));
const levels = Array.from({ length: LEVEL_COUNT }, (_, i) => getLevel(i));
const mid = (a) => ({ x: -(a.x0 + a.x1) / 2, y: a.y, z: (a.z0 + a.z1) / 2 });
const demo = {
  levels: levels.map((l) => ({ id: l.id, name: l.name, place: l.place.replace(' · ', ', '), briefing: l.briefing, objectives: l.objectives.map((o) => o.label), reward: l.reward + l.objectives.reduce((n, o) => n + o.reward, 0), bomb: !!ARENAS[l.id],
    // Limites já no sistema do Unity (x invertido).
    min: { x: -l.bounds.max[0], y: l.bounds.min[2] }, size: { x: l.bounds.max[0] - l.bounds.min[0], y: l.bounds.max[2] - l.bounds.min[2] },
    ...(ARENAS[l.id] ? { siteA: mid(ARENAS[l.id].sites.A), siteB: mid(ARENAS[l.id].sites.B), attack: mid(ARENAS[l.id].bases.attack), defense: mid(ARENAS[l.id].bases.defense) } : {}) })),
  weapons: WEAPON_LIST.map((w) => ({ id: w.id, name: w.name, kind: w.kind, slot: w.slot, weight: w.weight, description: w.description, damage: w.damage, pellets: w.pellets, fireRate: w.fireRate, capacity: w.capacity, reserve: w.reserve, reloadTime: w.reloadTime, perShell: !!w.perShell, spread: w.spread, aimSpread: w.aimSpread, range: w.range, mobility: w.mobility, cost: w.cost, requiresLevel: w.requiresLevel, slash: w.melee?.slash, stab: w.melee?.stab })),
  grenades: GRENADE_LIST, gear: GEAR_LIST, upgrades: UPGRADE_LIST.map((u) => ({ ...u, requiresUpgrade: u.requires?.upgrade ?? '', requiresUpgradeLevel: u.requires?.level ?? 0, requires: undefined })), catalog: CATALOG,
};
const out = new URL('deadlock/Assets/Deadlock/UI/Dev/Resources/DeadlockUiDemo/', root), cache = new URL('tools/_cache/', root);
mkdirSync(out, { recursive: true }); mkdirSync(cache, { recursive: true });
writeFileSync(new URL('demo.json', out), JSON.stringify(demo, null, 1));
writeFileSync(new URL('ui-plans.json', cache), JSON.stringify(levels.map((l) => ({ id: l.id, bounds: l.bounds, solids: l.solids.filter((s) => s.collider === 'world' && s.visible).map((s) => [...s.p, ...s.s, s.ry]) }))));
