import { GRENADE_LIST, GRENADES, type GrenadeId } from '../../data/grenades';
import { computeStats, upgradeValue } from '../../data/stats';
import { UPGRADE_LIST, UPGRADES, type UpgradeId } from '../../data/upgrades';
import { WEAPON_LIST, WEAPONS, WEIGHT_LABEL, type WeaponDef, type WeaponId } from '../../data/weapons';
import { buyGrenade, buyUpgrade, buyWeapon, equipWeapon, grenadeBlocker, nextUpgradeCost, upgradeBlocker, weaponBlocker, type ShopResult } from '../../persistence/economy';
import { fmt, h } from '../dom';
import type { Host, ScreenDef } from '../host';
import { button, coins } from '../parts';
import { grenadeStats, weaponStats } from '../weaponStats';

type Pick = { kind: 'weapon'; id: WeaponId } | { kind: 'grenade'; id: GrenadeId } | { kind: 'upgrade'; id: UpgradeId };
const GROUPS: readonly (readonly [string, (w: WeaponDef) => boolean])[] = [
  ['Armas leves', (w) => !w.melee && w.weight === 'light'], ['Armas médias', (w) => w.weight === 'medium'], ['Armas pesadas', (w) => w.weight === 'heavy'], ['Facas', (w) => w.melee !== undefined],
];
const show = (id: UpgradeId, lv: number): string => { const v = upgradeValue(id, lv); return UPGRADES[id].format === 'percent' ? `${Math.round(v * 100)}%` : fmt(v); };

export function shopScreen(app: Host, back: () => void): ScreenDef {
  let pick: Pick = { kind: 'weapon', id: app.save.primary ?? 'smg' };
  const list = h('div', { class: 'stock' }), info = h('section', { class: 'spec' }), foot = h('section', { class: 'offer', 'aria-live': 'polite' }), purse = h('div', { class: 'purse-top' });
  const rows = new Map<string, HTMLButtonElement>();
  const key = (p: Pick): string => `${p.kind}:${p.id}`;
  const primary = (): HTMLButtonElement | null => foot.querySelector<HTMLButtonElement>('.primary');

  const apply = (r: ShopResult, done: string, sound: 'uiBuy' | 'uiClick'): void => {
    if (!r.ok) { app.toast(r.reason, true); app.game.audio.play('uiDeny', { bus: 'ui' }); return; }
    app.commit(r.save);
    app.game.audio.play(sound, { bus: 'ui' });
    app.toast(done);
    refresh();
    (primary()?.disabled === false ? primary() : rows.get(key(pick)))?.focus();
  };

  const on = (id: WeaponId): boolean => app.save[WEAPONS[id].slot] === id;

  const refresh = (): void => {
    const s = app.save;
    purse.replaceChildren(coins(fmt(s.credits)));
    for (const w of WEAPON_LIST) {
      const own = s.weapons.includes(w.id), locked = s.completed < w.requiresLevel;
      const state = own ? (on(w.id) ? 'Equipada' : 'Comprada') : locked ? `Fase ${w.requiresLevel}` : fmt(w.cost);
      paint(`weapon:${w.id}`, w.name, w.kind, state, own ? 'own' : locked ? 'locked' : s.credits < w.cost ? 'poor' : '');
    }
    for (const g of GRENADE_LIST) {
      const n = s.grenades[g.id];
      paint(`grenade:${g.id}`, g.name, `${g.kind} · ${n} de ${g.max}`, n >= g.max ? 'Cheio' : fmt(g.cost), n >= g.max ? 'own' : s.credits < g.cost ? 'poor' : '');
    }
    for (const u of UPGRADE_LIST) {
      const lv = s.upgrades[u.id] ?? 0, cost = nextUpgradeCost(s, u.id);
      const blocked = u.requires && (s.upgrades[u.requires.upgrade] ?? 0) < u.requires.level;
      paint(`upgrade:${u.id}`, u.name, `Nível ${lv} de ${u.costs.length}`, cost === null ? 'Máximo' : fmt(cost), cost === null ? 'own' : blocked ? 'locked' : s.credits < cost ? 'poor' : '');
    }
    for (const [k, b] of rows) b.setAttribute('aria-pressed', String(k === key(pick)));
    if (pick.kind === 'weapon') weapon(pick.id); else if (pick.kind === 'grenade') grenade(pick.id); else upgrade(pick.id);
  };
  /** Só refaz o texto que mudou: trocar os filhos entre apertar e soltar o botão do mouse engole o clique. */
  const paint = (k: string, name: string, sub: string, state: string, cls: string): void => { const b = rows.get(k)!, now = `${sub}|${state}`; b.className = `row ${cls}`; if (b.dataset.now === now) return; b.dataset.now = now; b.replaceChildren(h('b', {}, name), h('small', {}, sub), h('span', {}, state)); };

  const weapon = (id: WeaponId): void => {
    const s = app.save, w = WEAPONS[id], st = computeStats(s.upgrades);
    const eq = s[w.slot];
    const ref = eq && eq !== id ? WEAPONS[eq] : null;
    const base = ref ? weaponStats(ref, st) : null;
    info.replaceChildren(h('h2', {}, ref ? `Comparada à ${ref.name}` : 'Atributos'), h('div', { class: 'stats' }, ...weaponStats(w, st).map((r, i) => {
      const b = base?.[i], d = b ? Math.sign(r.score - b.score) : 0;
      return h('div', { class: `stat ${d > 0 ? 'up' : d < 0 ? 'down' : ''}` }, h('span', {}, r.label), h('b', {}, b && d ? h('s', {}, b.text) : null, r.text), h('div', { class: 'meter' }, h('i', { style: `width:${r.ratio * 100}%` }), b ? h('u', { style: `left:${b.ratio * 100}%` }) : null));
    })));
    const own = s.weapons.includes(id), no = weaponBlocker(s, id);
    const act = own
      ? on(id) ? button('Equipada', () => undefined, { cls: 'btn primary', disabled: true })
        : button('Equipar', () => apply(equipWeapon(app.save, id), `${w.name} equipada`, 'uiClick'), { cls: 'btn primary' })
      : button(`Comprar por ${fmt(w.cost)}`, () => apply(buyWeapon(app.save, id), `${w.name} comprada e equipada`, 'uiBuy'), { cls: 'btn primary', disabled: no !== null });
    foot.replaceChildren(h('div', {}, h('h2', {}, w.name, h('span', { class: `weight ${w.weight}` }, WEIGHT_LABEL[w.weight])), h('p', {}, w.description)), h('div', { class: 'deal' }, act, !own && no ? h('small', {}, no) : null));
    void app.shopView.showWeapon(id);
  };

  const grenade = (id: GrenadeId): void => {
    const g = GRENADES[id], n = app.save.grenades[id], no = grenadeBlocker(app.save, id);
    info.replaceChildren(h('h2', {}, 'Atributos'), h('div', { class: 'stats' }, ...grenadeStats(g).map((r) => h('div', { class: 'stat' }, h('span', {}, r.label), h('b', {}, r.text), h('div', { class: 'meter' }, h('i', { style: `width:${r.ratio * 100}%` }))))),
      h('p', { class: 'hint' }, 'Na partida, 4 saca e troca o tipo; G arremessa direto. A que você usar sai do cinto quando a fase for concluída. Se cair ou desistir, ela volta.'));
    foot.replaceChildren(h('div', {}, h('h2', {}, g.name, h('span', { class: 'weight' }, `${n} de ${g.max}`)), h('p', {}, g.description)), h('div', { class: 'deal' }, button(n >= g.max ? 'Cinto cheio' : `Comprar por ${fmt(g.cost)}`, () => apply(buyGrenade(app.save, id), `${g.name} no cinto`, 'uiBuy'), { cls: 'btn primary', disabled: no !== null }), no ? h('small', {}, no) : null));
    void app.shopView.showGrenade(id);
  };

  const upgrade = (id: UpgradeId): void => {
    const s = app.save, u = UPGRADES[id], lv = s.upgrades[id] ?? 0, cost = nextUpgradeCost(s, id), no = upgradeBlocker(s, id);
    info.replaceChildren(h('h2', {}, u.statLabel), h('div', { class: 'change' }, h('b', {}, show(id, lv)), cost === null ? null : h('span', { 'aria-label': 'passa para' }, '→'), cost === null ? null : h('b', { class: 'next' }, show(id, lv + 1))),
      h('ol', { class: 'levels' }, ...u.costs.map((c, i) => h('li', { class: i < lv ? 'done' : i === lv ? 'now' : '' }, h('span', {}, `Nível ${i + 1}`), h('b', {}, show(id, i + 1)), h('small', {}, i < lv ? 'Instalado' : fmt(c))))),
      u.requires ? h('p', { class: 'hint' }, `Exige ${UPGRADES[u.requires.upgrade].name} nível ${u.requires.level}.`) : h('span'));
    foot.replaceChildren(h('div', {}, h('h2', {}, u.name), h('p', {}, u.description)), h('div', { class: 'deal' }, button(cost === null ? 'Nível máximo' : `Instalar nível ${lv + 1} por ${fmt(cost)}`, () => apply(buyUpgrade(app.save, id), `${u.name} nível ${lv + 1} instalado`, 'uiBuy'), { cls: 'btn primary', disabled: no !== null }), no && cost !== null ? h('small', {}, no) : null));
    void app.shopView.showUpgrade(id);
  };

  const add = (p: Pick): HTMLButtonElement => {
    const go = (): void => { if (key(pick) !== key(p)) { pick = p; refresh(); } };
    const b = h('button', { type: 'button', class: 'row', onfocus: go, onclick: () => { go(); const a = primary(); if (a && !a.disabled) a.focus(); } });
    rows.set(key(p), b);
    return b;
  };
  list.append(...GROUPS.flatMap(([title, has]) => [h('h2', {}, title), ...WEAPON_LIST.filter(has).map((w) => add({ kind: 'weapon', id: w.id }))]), h('h2', {}, 'Granadas'), ...GRENADE_LIST.map((g) => add({ kind: 'grenade', id: g.id })), h('h2', {}, 'Melhorias'), ...UPGRADE_LIST.map((u) => add({ kind: 'upgrade', id: u.id })));
  rows.get(key(pick))!.setAttribute('data-first', '');

  const mid = h('div', { class: 'plan', 'aria-hidden': 'true' });
  let held = false;
  mid.addEventListener('pointerdown', (e) => { held = true; mid.setPointerCapture(e.pointerId); });
  mid.addEventListener('pointermove', (e) => { if (held) app.shopView.rotate(e.movementX); });
  for (const t of ['pointerup', 'pointercancel']) mid.addEventListener(t, () => { held = false; });
  const el = h('main', { class: 'screen shop' }, h('header', { class: 'bar-top' }, button('Voltar', back, { cls: 'btn quiet' }), h('h1', {}, 'Loja'), purse), list, mid, info, foot);
  refresh();
  requestAnimationFrame(() => rows.get(key(pick))?.scrollIntoView({ block: 'center' }));
  app.shopView.reduce = app.settings.reduceEffects;
  app.game.stage = (dt) => app.shopView.render(dt, list.offsetWidth, info.offsetWidth, foot.offsetHeight);
  return { el, back, leave: () => { app.game.stage = null; } };
}
