import { computeStats, upgradeValue } from '../../data/stats';
import { UPGRADE_LIST, UPGRADES, type UpgradeId } from '../../data/upgrades';
import { WEAPON_LIST, WEAPONS, type WeaponId } from '../../data/weapons';
import { buyUpgrade, buyWeapon, equipWeapon, nextUpgradeCost, upgradeBlocker, weaponBlocker, type ShopResult } from '../../persistence/economy';
import { fmt, h } from '../dom';
import type { Host, ScreenDef } from '../host';
import { button, coins } from '../parts';
import { weaponStats } from '../weaponStats';

type Pick = { kind: 'weapon'; id: WeaponId } | { kind: 'upgrade'; id: UpgradeId };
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

  const on = (id: WeaponId): boolean => app.save.primary === id || app.save.sidearm === id;

  const refresh = (): void => {
    const s = app.save;
    purse.replaceChildren(coins(fmt(s.credits)));
    for (const w of WEAPON_LIST) {
      const own = s.weapons.includes(w.id), locked = s.completed < w.requiresLevel;
      const state = own ? (on(w.id) ? 'Equipada' : 'Comprada') : locked ? `Fase ${w.requiresLevel}` : fmt(w.cost);
      paint(`weapon:${w.id}`, w.name, w.kind, state, own ? 'own' : locked ? 'locked' : s.credits < w.cost ? 'poor' : '');
    }
    for (const u of UPGRADE_LIST) {
      const lv = s.upgrades[u.id] ?? 0, cost = nextUpgradeCost(s, u.id);
      const blocked = u.requires && (s.upgrades[u.requires.upgrade] ?? 0) < u.requires.level;
      paint(`upgrade:${u.id}`, u.name, `Nível ${lv} de ${u.costs.length}`, cost === null ? 'Máximo' : fmt(cost), cost === null ? 'own' : blocked ? 'locked' : s.credits < cost ? 'poor' : '');
    }
    for (const [k, b] of rows) b.setAttribute('aria-pressed', String(k === key(pick)));
    if (pick.kind === 'weapon') weapon(pick.id); else upgrade(pick.id);
  };
  const paint = (k: string, name: string, sub: string, state: string, cls: string): void => { const b = rows.get(k)!; b.className = `row ${cls}`; b.replaceChildren(h('b', {}, name), h('small', {}, sub), h('span', {}, state)); };

  const weapon = (id: WeaponId): void => {
    const s = app.save, w = WEAPONS[id], st = computeStats(s.upgrades);
    const eq = w.slot === 'primary' ? s.primary : s.sidearm;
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
    foot.replaceChildren(h('div', {}, h('h2', {}, w.name), h('p', {}, w.description)), h('div', { class: 'deal' }, act, !own && no ? h('small', {}, no) : null));
    void app.shopView.showWeapon(id);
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
  list.append(h('h2', {}, 'Equipamentos'), ...WEAPON_LIST.map((w) => add({ kind: 'weapon', id: w.id })), h('h2', {}, 'Melhorias'), ...UPGRADE_LIST.map((u) => add({ kind: 'upgrade', id: u.id })));
  rows.get(key(pick))!.setAttribute('data-first', '');

  const mid = h('div', { class: 'plan', 'aria-hidden': 'true' });
  let held = false;
  mid.addEventListener('pointerdown', (e) => { held = true; mid.setPointerCapture(e.pointerId); });
  mid.addEventListener('pointermove', (e) => { if (held) app.shopView.rotate(e.movementX); });
  for (const t of ['pointerup', 'pointercancel']) mid.addEventListener(t, () => { held = false; });
  const el = h('main', { class: 'screen shop' }, h('header', { class: 'bar-top' }, button('Voltar', back, { cls: 'btn quiet' }), h('h1', {}, 'Loja'), purse), list, mid, info, foot);
  refresh();
  app.shopView.reduce = app.settings.reduceEffects;
  app.game.stage = (dt) => app.shopView.render(dt, list.offsetWidth, info.offsetWidth, foot.offsetHeight);
  return { el, back, leave: () => { app.game.stage = null; } };
}
