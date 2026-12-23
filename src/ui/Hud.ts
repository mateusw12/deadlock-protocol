import { keyName, type Bindings } from '../core/keys';
import { Vector3, type PerspectiveCamera } from 'three';
import type { SimEvent } from '../core/events';
import type { Simulation } from '../core/Simulation';
import { GEAR } from '../data/gear';
import { GRENADE_LIST, GRENADES } from '../data/grenades';
import type { LevelDef } from '../levels/types';
import type { MatchState } from '../match/TeamMatch';
import type { BombPlay } from '../match/bomb/BombPlay';
import type { FreeShop } from '../match/FreeShop';
import { BombHud } from './BombHud';
import type { BuyMenu } from './BuyMenu';
import { clock, h } from './dom';
import { MatchHud } from './MatchHud';
import { Minimap } from './Minimap';
import { tint } from './scoreTable';

const v = new Vector3();

/** Informações durante a partida. Só toca no DOM quando o valor muda. */
export class Hud {
  readonly el: HTMLElement;
  private readonly t: Record<string, HTMLElement> = {};
  private readonly cache = new Map<string, string>();
  private readonly dirs: { el: HTMLElement; t: number; x: number; z: number }[] = [];
  private readonly eyes: HTMLElement[] = [];
  private readonly feed: HTMLElement;
  private readonly slots: HTMLElement[] = [];
  private readonly nades: HTMLElement;
  private readonly banner: HTMLElement;
  private bannerT = 0;
  private hitT = 0;
  private readonly waypoint: HTMLElement;
  private readonly map: Minimap;
  private fpsT = 0;
  private fpsN = 0;
  private fpsMax = 0;

  /** Placar, abates e aliados; só na partida livre. */
  private readonly versus: MatchHud | null;

  /** Tudo o que é só do modo com bomba. */
  readonly rounds: BombHud | null;
  readonly shop: BuyMenu | null;

  constructor(level: LevelDef, match: MatchState | null = null, bomb: BombPlay | null = null, play: (id: 'uiBuy' | 'uiDeny' | 'uiHover') => void = () => {}, store: FreeShop | null = null) {
    this.versus = match ? new MatchHud(match, store, play) : null;
    const mk = (k: string, tag: 'div' | 'span' | 'b' | 'kbd' = 'div', cls = k): HTMLElement => (this.t[k] = h(tag, { class: cls }));
    this.map = new Minimap(level);
    const dirs = h('div', { class: 'hurt-dirs' });
    for (let i = 0; i < 4; i++) { const el = h('i'); dirs.append(el); this.dirs.push({ el, t: 0, x: 0, z: 0 }); }
    const eyes = h('div', { class: 'eyes' });
    for (let i = 0; i < 8; i++) { const el = h('i'); eyes.append(el); this.eyes.push(el); }
    for (let i = 0; i < 3; i++) this.slots.push(h('li', {}, mk(`key${i}`, 'b', ''), mk(`slot${i}`, 'span', '')));
    this.nades = h('li', { class: 'none' }, mk('key3', 'b', ''), ...GRENADE_LIST.map((g) => h('i', { class: g.id }, mk(`nade${g.id}`, 'span', ''))));
    this.feed = h('div', { class: 'feed' });
    this.banner = h('div', { class: 'banner', role: 'status' });
    this.waypoint = h('div', { class: 'waypoint' }, h('i'), h('span'));
    this.el = h('div', { class: 'hud' },
      h('div', { class: 'scope' }, h('i'), h('i')), h('div', { class: 'cross' }, h('i'), h('i'), h('i'), h('i'), h('b')), mk('hitmark', 'div', 'hitmark'), dirs, eyes, this.waypoint,
      h('div', { class: 'goal' }, mk('goalText'), h('div', { class: 'goal-row' }, mk('goalProg', 'b'), mk('time', 'span'))), this.map.el,
      h('div', { class: 'vitals' }, h('div', { class: 'vital hp' }, mk('hp', 'b'), h('span', {}, 'Vida'), h('div', { class: 'bar' }, mk('hpBar', 'div', 'fill'))), h('div', { class: 'vital ar' }, mk('ar', 'b'), h('span', {}, 'Proteção'), h('div', { class: 'bar' }, mk('arBar', 'div', 'fill')))),
      h('div', { class: 'gun' }, mk('gunName', 'span', 'gun-name'), h('div', { class: 'ammo' }, mk('ammo', 'b'), mk('reserve', 'span')), h('div', { class: 'bar' }, mk('reload', 'div', 'fill')), h('ol', { class: 'slots' }, ...this.slots, this.nades), h('div', { class: 'nade-tip' }, mk('far', 'span', ''), mk('near', 'span', ''))),
      h('div', { class: 'prompt' }, mk('use', 'kbd', ''), mk('promptText', 'span', 'prompt-text'), h('div', { class: 'bar' }, mk('promptBar', 'div', 'fill'))), this.feed, this.banner, mk('fps'));
    if (this.versus) { this.el.classList.add('match'); this.el.style.cssText = tint(match!.board.sides); this.el.append(...this.versus.parts); }
    this.rounds = bomb ? new BombHud(bomb, (title, sub, seconds) => this.message(title, sub, seconds), play) : null;
    if (this.rounds) { this.el.classList.add('match', 'bomb'); this.el.append(...this.rounds.parts); }
    this.shop = this.rounds?.shop ?? this.versus?.shop ?? null;
  }

  private text(k: string, s: string): void { if (this.cache.get(k) !== s) { this.cache.set(k, s); this.t[k]!.textContent = s; } }
  private style(k: string, prop: string, s: string, el: HTMLElement = this.t[k]!): void { const c = `${k}:${prop}`; if (this.cache.get(c) !== s) { this.cache.set(c, s); el.style.setProperty(prop, s); } }
  private flag(name: string, on: boolean): void { if (this.cache.get(name) !== String(on)) { this.cache.set(name, String(on)); this.el.classList.toggle(name, on); } }

  options(o: { minimap: boolean; fps: boolean; keys: Bindings }): void {
    this.map.el.hidden = !o.minimap; this.t.fps!.hidden = !o.fps;
    (['primary', 'secondary', 'knife', 'grenade'] as const).forEach((a, i) => { this.t[`key${i}`]!.textContent = keyName(o.keys, a); });
    this.rounds?.keys(o.keys); this.versus?.keys(o.keys);
    this.t.use!.textContent = keyName(o.keys, 'interact');
    this.t.far!.textContent = `${keyName(o.keys, 'fire')}: longe`; this.t.near!.textContent = `${keyName(o.keys, 'aim')}: perto`;
  }

  hit(kill: boolean, head: boolean, mate = false): void {
    this.hitT = kill ? 0.32 : 0.14;
    this.t.hitmark!.className = `hitmark on${mate ? ' mate' : `${kill ? ' kill' : ''}${head ? ' head' : ''}`}`;
  }
  hurt(x: number, z: number): void {
    const d = this.dirs.reduce((a, b) => (b.t < a.t ? b : a));
    d.t = 1; d.x = x; d.z = z;
  }
  message(s: string, sub = '', seconds = 3.2): void { this.banner.replaceChildren(h('b', {}, s), sub ? h('span', {}, sub) : null as never); this.banner.classList.add('on'); this.bannerT = seconds; }
  note(s: string): void {
    const n = h('div', {}, s);
    this.feed.prepend(n);
    while (this.feed.children.length > 4) this.feed.lastChild!.remove();
    setTimeout(() => n.remove(), 2600);
  }

  kill(e: Extract<SimEvent, { type: 'kill' }>): void { this.versus?.kill(e); this.rounds?.kill(e); }

  update(dt: number, sim: Simulation, cam: PerspectiveCamera, scores = false): void {
    this.versus?.update(sim, cam, scores);
    this.rounds?.update(sim, cam, scores);
    this.flag('down', sim.teams && !sim.player.alive);
    const p = sim.player, w = p.weapon;
    this.text('hp', String(Math.ceil(p.health)));
    this.text('ar', String(Math.ceil(p.armor)));
    this.style('hpBar', 'transform', `scaleX(${(p.health / p.loadout.stats.maxHealth).toFixed(3)})`);
    this.style('arBar', 'transform', `scaleX(${(p.armor / p.maxArmor).toFixed(3)})`);
    this.flag('low', p.health < p.loadout.stats.maxHealth * 0.3);
    this.text('ammo', String(w.ammo));
    this.text('reserve', `/ ${w.reserve}`);
    const { belt, holding } = p;
    // Durante o arremesso o cinto já aponta para a próxima.
    if (p.hand.phase !== 'throw') this.text('gunName', holding ? GRENADES[belt.selected].name : w.def.name);
    const blade = holding || w.def.melee !== undefined;
    this.flag('nade', holding);
    this.flag('blade', blade);
    this.flag('dry', !blade && w.ammo <= w.capacity * 0.25);
    this.slots.forEach((el, i) => {
      const guard = i === 0 && p.shield;
      this.text(`slot${i}`, guard ? GEAR.shield.name : (p.slots[i]?.def.name ?? 'Vazio'));
      const cls = guard ? (p.guarding ? 'on' : '') : i === p.active && !holding && !p.guarding ? 'on' : p.slots[i] ? '' : 'none';
      if (el.className !== cls) el.className = cls;
    });
    for (const { id } of GRENADE_LIST) {
      this.text(`nade${id}`, belt.count[id] ? String(belt.count[id]) : '');
      const el = this.t[`nade${id}`]!.parentElement!, cls = `${id}${belt.count[id] ? '' : ' out'}${id === belt.selected && belt.count[id] ? ' pick' : ''}`;
      if (el.className !== cls) el.className = cls;
    }
    const cls = holding ? 'on' : belt.empty ? 'none' : '';
    if (this.nades.className !== cls) this.nades.className = cls;
    this.style('reload', 'transform', `scaleX(${w.reloading > 0 ? (1 - w.reloading / w.reloadTime).toFixed(3) : 0})`);
    const ob = sim.objectives.current;
    this.text('goalText', ob?.label ?? '');
    this.text('goalProg', sim.objectives.progress());
    this.text('time', clock(sim.time));
    // Retículo: abertura proporcional à dispersão real.
    const px = (Math.tan((p.spread * Math.PI) / 180) / Math.tan((cam.fov * Math.PI) / 360)) * (window.innerHeight / 2);
    this.style('cross', '--gap', `${blade ? 7 : Math.round(Math.max(3, px))}px`, this.el);
    this.flag('aiming', p.aim > 0.6 || p.guarding);
    this.flag('scoped', w.def.scope && p.aim > 0.8);
    this.flag('running', p.sprinting && (holding || !w.def.melee));
    // Interação.
    const near = sim.nearTerminal, bomb = sim.bomb?.chance ?? null;
    this.flag('can-use', near !== null || sim.nearUse !== null || bomb !== null);
    this.flag('tap', near === null && bomb === null);
    if (bomb) { this.text('promptText', bomb === 'plant' ? 'Segure para plantar a bomba' : 'Segure para desarmar a bomba'); this.style('promptBar', 'transform', `scaleX(${(sim.bomb!.rules.action?.progress ?? 0).toFixed(3)})`); } else if (!near && sim.nearUse) this.text('promptText', sim.nearUse);
    if (near) { const t = sim.level.terminals.find((q) => q.id === near); this.text('promptText', `Segure para usar: ${t?.label ?? ''}`); this.style('promptBar', 'transform', `scaleX(${sim.interact.toFixed(3)})`); }

    this.hitT -= dt;
    if (this.hitT <= 0 && this.t.hitmark!.classList.contains('on')) this.t.hitmark!.className = 'hitmark';
    this.bannerT -= dt;
    if (this.bannerT <= 0) this.banner.classList.remove('on');
    for (const d of this.dirs) {
      if (d.t <= 0) { if (d.el.style.opacity !== '0') d.el.style.opacity = '0'; continue; }
      d.t -= dt * 0.8;
      const a = Math.atan2(d.x - p.pos.x, -(d.z - p.pos.z)) + p.yaw;
      d.el.style.opacity = String(Math.max(0, Math.min(1, d.t * 1.4)));
      d.el.style.transform = `rotate(${a}rad)`;
    }
    this.eyesUpdate(sim, cam);
    this.waypointUpdate(sim, cam);
    this.map.update(dt, sim);
  }

  /** Quanto cada inimigo visível já percebeu do jogador. */
  private eyesUpdate(sim: Simulation, cam: PerspectiveCamera): void {
    let i = 0;
    for (const e of sim.enemies) {
      if (i >= this.eyes.length) break;
      if (!e.alive || e.awareness <= 0.05 || (e.state === 'attack' && e.awareness >= 1) || !e.seesPlayer) continue;
      v.set(e.pos.x, e.pos.y + e.def.height + 0.28, e.pos.z).project(cam);
      if (v.z > 1 || Math.abs(v.x) > 1 || Math.abs(v.y) > 1) continue;
      const el = this.eyes[i++]!;
      el.style.display = 'block';
      el.style.transform = `translate(${((v.x + 1) / 2) * window.innerWidth}px, ${((1 - v.y) / 2) * window.innerHeight}px)`;
      el.style.setProperty('--k', e.awareness.toFixed(2));
    }
    for (; i < this.eyes.length; i++) if (this.eyes[i]!.style.display !== 'none') this.eyes[i]!.style.display = 'none';
  }

  static goalPoint(sim: Simulation): readonly [number, number, number] | null {
    const o = sim.objectives.current;
    if (!o) return null;
    if (o.type === 'reach' || o.type === 'defend') return o.zone.p;
    if (o.type === 'activate') {
      const left = sim.objectives.activeTerminals().map((id) => sim.level.terminals.find((t) => t.id === id)!);
      const p = sim.player.pos;
      left.sort((a, b) => Math.hypot(a.p[0] - p.x, a.p[2] - p.z) - Math.hypot(b.p[0] - p.x, b.p[2] - p.z));
      const t = left[0];
      return t ? [t.p[0], t.p[1] + 1.4, t.p[2]] : null;
    }
    // Poucos inimigos restantes: indica o último para não virar caça ao tesouro.
    const alive = sim.enemies.filter((e) => e.alive && o.groups.includes(e.spawn.group));
    const e = alive.length <= 2 ? alive[0] : undefined;
    return e ? [e.pos.x, e.pos.y + 2.2, e.pos.z] : null;
  }

  private waypointUpdate(sim: Simulation, cam: PerspectiveCamera): void {
    const g = Hud.goalPoint(sim);
    if (!g) { this.style('wp', 'display', 'none', this.waypoint); return; }
    this.style('wp', 'display', 'block', this.waypoint);
    v.set(g[0], g[1] + 0.4, g[2]);
    const d = v.distanceTo(cam.position);
    v.project(cam);
    let x = v.x, y = v.y;
    if (v.z > 1) { x = -x; y = -Math.abs(y) - 0.4; }
    const k = Math.max(Math.abs(x) / 0.92, Math.abs(y) / 0.84, 1);
    this.waypoint.style.transform = `translate(${((x / k + 1) / 2) * window.innerWidth}px, ${((1 - y / k) / 2) * window.innerHeight}px)`;
    const s = `${Math.round(d)} m`;
    if (this.cache.get('wpt') !== s) { this.cache.set('wpt', s); this.waypoint.lastElementChild!.textContent = s; }
  }

  diagnostics(dt: number, info: () => string): void {
    this.fpsT += dt; this.fpsN++; this.fpsMax = Math.max(this.fpsMax, dt);
    if (this.fpsT < 0.5) return;
    this.text('fps', `${Math.round(this.fpsN / this.fpsT)} FPS · ${((this.fpsT / this.fpsN) * 1000).toFixed(1)} ms · pico ${(this.fpsMax * 1000).toFixed(0)} ms · ${info()}`);
    this.fpsT = this.fpsN = this.fpsMax = 0;
  }
}
