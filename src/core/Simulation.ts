import { applyDamage, damageAtDistance } from '../combat/damage';
import { blastOn, facing, flashStrength, GrenadeSystem, launch, SELF_BLAST, stunSeconds, type GrenadeSignal } from '../combat/grenades';
import { isBehind, type Swing } from '../combat/melee';
import { GUARD_BLAST, ricochet, shieldHit } from '../combat/shield';
import type { GunId } from '../data/weapons';
import { Enemy, type AIContext } from '../enemies/Enemy';
import { NavGrid } from '../enemies/nav';
import { ObjectiveTracker } from '../levels/objectives';
import type { LevelDef } from '../levels/types';
import { Player, type Loadout } from '../player/Player';
import type { P3, PlayerInput, SimEvent } from './events';
import { newHit, PhysicsWorld, PLAYER_SHOT_MASK, SOLID_MASK } from './physics';
import { Rng } from './rng';

export const FIXED_DT = 1 / 60;
const MAX_SHOOTERS = 3;
const INTERACT_RANGE = 1.9;
const PICKUP_RANGE = 1.1;
/** Faca acertando corpo ou parede só chama quem está ao lado. */
const BLADE_NOISE = 3;
const STEALTH_BONUS = 10;
const RICOCHET_RANGE = 30;
/** Quique e chiado da fumaça chamam quem está perto; explosão e clarão, bem além da audição normal. */
const BOUNCE_NOISE = 9;
const SMOKE_NOISE = 12;
const BURST_LOUD = 1.6;
/** Linhas de um golpe, da mira para fora, em frações da abertura: vale o primeiro inimigo encontrado. */
const SWEEP: readonly (readonly [number, number])[] = [[0, 0], [0.5, 0], [-0.5, 0], [0, -0.4], [0, 0.4], [1, 0], [-1, 0], [0.8, -0.5], [-0.8, -0.5]];

export type SimStatus = 'running' | 'won' | 'lost';

/** Regras de uma partida, sem render, áudio ou DOM. Roda igual no navegador e nos testes em Node. */
export class Simulation {
  readonly phys: PhysicsWorld;
  readonly nav: NavGrid;
  readonly player: Player;
  readonly enemies: Enemy[] = [];
  readonly grenades: GrenadeSystem;
  readonly objectives: ObjectiveTracker;
  readonly rng: Rng;
  readonly pickupsTaken: boolean[];
  status: SimStatus = 'running';
  time = 0;
  bounty = 0;
  kills = 0;
  /** Terminal ao alcance e progresso (0–1) da interação. */
  nearTerminal: string | null = null;
  interact = 0;
  private events: SimEvent[] = [];
  private spare: SimEvent[] = [];
  private emptyFor = 0;
  private readonly shooters = new Map<number, number>();
  private readonly hit = newHit();
  private readonly ctx: AIContext;
  private readonly emit = (e: SimEvent): void => { this.events.push(e); };

  constructor(readonly level: LevelDef, loadout: Loadout, seed = 1) {
    this.rng = new Rng(seed);
    this.phys = new PhysicsWorld(level);
    this.nav = new NavGrid(this.phys, level);
    this.player = new Player(this.phys, level, loadout);
    this.grenades = new GrenadeSystem(this.phys, level);
    this.pickupsTaken = level.pickups.map(() => false);
    const p = this.player;
    this.ctx = {
      phys: this.phys, nav: this.nav, rng: this.rng, level, time: 0, others: this.enemies, grenades: this.grenades, emit: this.emit,
      target: { pos: p.pos, vel: p.vel, eyeY: p.eyeY, crouched: false, alive: true },
      hurtPlayer: (a, from, at) => this.hurtPlayer(a, from, at),
      deflect: (from, dir, max) => this.deflect(from, dir, max),
      requestToken: (id) => this.token(id),
    };
    this.objectives = new ObjectiveTracker(level, {
      aliveIn: (g) => this.enemies.reduce((n, e) => n + (e.alive && g.includes(e.spawn.group) ? 1 : 0), 0),
      totalIn: (g) => level.spawns.reduce((n, s) => n + (g.includes(s.group) ? 1 : 0), 0),
      spawnGroup: (g) => this.spawnGroup(g),
      playerIn: (z) => Math.hypot(p.pos.x - z.p[0], p.pos.z - z.p[2]) < z.r && Math.abs(p.pos.y - z.p[1]) < Math.max(3, z.r * 0.6),
      openGate: (i) => { this.phys.openGate(i); this.nav.openGate(i); this.emit({ type: 'gate', index: i }); },
      emit: this.emit,
    });
    this.objectives.start();
    this.phys.step();
  }

  private spawnGroup(group: string): void {
    for (const s of this.level.spawns) {
      if (s.group !== group) continue;
      const e = new Enemy(this.enemies.length, s, this.phys, this.nav, this.level, this.rng);
      this.enemies.push(e);
      if (s.alerted) e.onDamaged(this.ctx);
      this.emit({ type: 'enemySpawn', id: e.id });
    }
  }

  private token(id: number): boolean {
    for (const [k, until] of this.shooters) if (until < this.time) this.shooters.delete(k);
    if (!this.shooters.has(id) && this.shooters.size >= MAX_SHOOTERS) return false;
    this.shooters.set(id, this.time + 0.9);
    return true;
  }

  /** Avança um passo fixo. */
  step(input: PlayerInput): void {
    if (this.status !== 'running') return;
    const dt = FIXED_DT;
    this.time += dt;
    const p = this.player;
    p.update(dt, input, this.emit);
    this.attack(dt, input);
    for (const s of this.grenades.update(dt)) this.signal(s);
    this.pickups();
    this.terminals(dt, input);
    this.emergencyAmmo(dt);
    const t = this.ctx.target;
    t.eyeY = p.eyeY; t.crouched = p.crouched; t.alive = p.alive;
    this.ctx.time = this.time;
    for (const e of this.enemies) e.update(dt, this.ctx);
    this.phys.step();
    this.objectives.update(dt);
    if (!p.alive) { this.status = 'lost'; this.emit({ type: 'playerDeath' }); } else if (this.objectives.won) this.status = 'won';
  }

  /** Entrega os eventos acumulados e esvazia a fila. O array é reutilizado: consuma antes do próximo passo. */
  drain(): readonly SimEvent[] {
    const out = this.events;
    this.events = this.spare;
    this.events.length = 0;
    this.spare = out;
    return out;
  }

  private attack(dt: number, input: PlayerInput): void {
    const p = this.player;
    if (p.switching > 0 || !p.alive) return;
    if (p.holding) { this.toss(dt, input); return; }
    // Com escudo, o botão direito é dele; levantado, a outra mão espera.
    const pull = input.fire && !p.guarding;
    if (!p.weapon.def.melee) { this.fire(pull); return; }
    const { start, land } = p.melee.update(dt, pull, input.aim && !p.shield);
    if (start) { const a = p.melee.def[start.kind]; this.emit({ type: 'swing', kind: start.kind, side: start.side, seconds: a.interval, windup: a.windup }); }
    if (land) this.strike(land);
  }

  /** Puxa o pino, segura e solta a granada da mão. */
  private toss(dt: number, input: PlayerInput): void {
    const p = this.player, { pin, release, done } = p.hand.update(dt, input.fire, input.aim);
    if (pin) this.emit({ type: 'grenadePin', id: p.belt.selected });
    const id = release && p.belt.take();
    if (release && id) {
      const { p: at, v } = launch(p, release);
      const g = this.grenades.throw(id, { x: p.pos.x, y: p.eyeY, z: p.pos.z }, at, v);
      this.emit({ type: 'grenadeThrow', id, uid: g.uid, how: release });
    }
    if (done) p.stow(this.emit);
  }

  private signal(s: GrenadeSignal): void {
    this.emit(s);
    if (s.type === 'grenadeBounce') { this.noise(BOUNCE_NOISE, s.p); return; }
    if (s.id === 'frag') this.blast(s.p);
    else if (s.id === 'flash') this.flash(s.p);
    this.noise(s.id === 'smoke' ? SMOKE_NOISE : Infinity, s.p, s.id === 'smoke' ? 1 : BURST_LOUD);
  }

  private blast(at: P3): void {
    const p = this.player;
    for (const e of this.enemies) {
      const dmg = e.alive ? blastOn(this.phys, at, e.body3) : 0;
      if (dmg <= 0) continue;
      const c = { x: e.pos.x, y: e.pos.y + e.def.height * 0.55, z: e.pos.z };
      const dx = c.x - at.x, dy = c.y - at.y, dz = c.z - at.z, l = Math.hypot(dx, dy, dz) || 1;
      this.hurtEnemy(e.id, dmg, false, c, { x: dx / l, y: dy / l, z: dz / l });
    }
    const own = p.alive ? blastOn(this.phys, at, p) * SELF_BLAST : 0;
    const covered = p.guarding && facing(p.yaw, 0, p.pos, { x: at.x, y: p.pos.y, z: at.z }) > 0.35;
    if (own > 0) this.hurtPlayer(own * (covered ? GUARD_BLAST : 1), at);
  }

  /** Clarão: quem tem linha limpa e está olhando sofre mais; de costas quase não sente. */
  private flash(at: P3): void {
    const p = this.player, seen = (yaw: number, pitch: number, eye: P3): number => (this.grenades.sees(eye, at) ? flashStrength(Math.hypot(at.x - eye.x, at.y - eye.y, at.z - eye.z), facing(yaw, pitch, eye, at)) : 0);
    for (const e of this.enemies) {
      const seconds = e.alive ? stunSeconds(seen(e.yaw, 0, { x: e.pos.x, y: e.eyeY, z: e.pos.z })) : 0;
      if (seconds > 0) { e.stun(seconds); this.emit({ type: 'enemyStunned', id: e.id, seconds }); }
    }
    const strength = seen(p.yaw, p.pitch, { x: p.pos.x, y: p.eyeY, z: p.pos.z });
    if (strength > 0) this.emit({ type: 'flashed', strength });
  }

  /** Eixos da mira, já com o recuo: frente, direita e cima. */
  private axes(): { f: P3; r: P3; u: P3 } {
    const p = this.player, yaw = p.yaw + p.kickYaw, pitch = p.pitch + p.kickPitch;
    const cy = Math.cos(yaw), sy = Math.sin(yaw), cp = Math.cos(pitch), sp = Math.sin(pitch);
    return { f: { x: -sy * cp, y: sp, z: -cy * cp }, r: { x: cy, y: 0, z: -sy }, u: { x: sy * sp, y: cp, z: cy * sp } };
  }

  /** A lâmina chega: parede no caminho protege, e inimigo na mira tem prioridade sobre os lados. */
  private strike(s: Swing): void {
    const p = this.player, a = p.melee.def[s.kind], { f, r, u } = this.axes(), h = this.hit;
    const k = Math.tan((a.arc * Math.PI) / 180);
    let wall: Extract<SimEvent, { type: 'impact' }> | null = null;
    for (const [sx, sy] of SWEEP) {
      let dx = f.x + (r.x * sx + u.x * sy) * k, dy = f.y + u.y * sy * k, dz = f.z + (r.z * sx + u.z * sy) * k;
      const l = Math.hypot(dx, dy, dz);
      dx /= l; dy /= l; dz /= l;
      if (!this.phys.raycast(p.pos.x, p.eyeY, p.pos.z, dx, dy, dz, a.reach, PLAYER_SHOT_MASK, h)) continue;
      const at = { x: p.pos.x + dx * h.dist, y: p.eyeY + dy * h.dist, z: p.pos.z + dz * h.dist };
      const e = h.tag.kind === 'enemy' ? this.enemies[h.tag.enemyId] : undefined;
      if (e?.alive) {
        const back = isBehind(p.pos.x, p.pos.z, e.pos.x, e.pos.z, e.yaw);
        this.hurtEnemy(e.id, s.damage * (back ? a.back : 1), false, at, f, true);
        this.noise(BLADE_NOISE);
        return;
      }
      if (sx === 0 && sy === 0) wall = { type: 'impact', p: at, n: { x: h.nx, y: h.ny, z: h.nz }, surface: h.tag.surface, byPlayer: true, blade: true };
    }
    if (!wall) return;
    this.emit(wall);
    this.noise(BLADE_NOISE);
  }

  /** Avisa os inimigos próximos. Sem alcance, vale a audição de cada um. */
  private noise(range = Infinity, p: P3 = this.player.pos, loud = 1): void {
    for (const e of this.enemies) if (e.alive && Math.hypot(e.pos.x - p.x, e.pos.z - p.z) < Math.min(range, e.def.hearing * loud)) e.hear(p, this.ctx);
  }

  private fire(pull: boolean): void {
    const p = this.player;
    const w = p.weapon;
    const spread = (p.spread * Math.PI) / 180;
    const res = w.trigger(pull);
    if (res === 'dry' || res === 'spin') this.emit({ type: res });
    if (res !== 'fire') return;
    p.shots++;
    const { f, r, u } = this.axes();
    const dirs: P3[] = [];
    const total = new Map<number, { dmg: number; head: boolean; p: P3 }>();
    let landed = false;
    for (let i = 0; i < w.def.pellets; i++) {
      const a = this.rng.range(0, Math.PI * 2), k = Math.tan(spread) * Math.sqrt(this.rng.next());
      const rx = Math.cos(a) * k, ry = Math.sin(a) * k;
      let dx = f.x + r.x * rx + u.x * ry, dy = f.y + u.y * ry, dz = f.z + r.z * rx + u.z * ry;
      const l = Math.hypot(dx, dy, dz);
      dx /= l; dy /= l; dz /= l;
      dirs.push({ x: dx, y: dy, z: dz });
      if (!this.phys.raycast(p.pos.x, p.eyeY, p.pos.z, dx, dy, dz, w.def.rangeMax * 1.5, PLAYER_SHOT_MASK, this.hit)) continue;
      const h = this.hit;
      const at = { x: p.pos.x + dx * h.dist, y: p.eyeY + dy * h.dist, z: p.pos.z + dz * h.dist };
      if (h.tag.kind === 'enemy') {
        landed = true;
        const acc = total.get(h.tag.enemyId) ?? { dmg: 0, head: false, p: at };
        acc.dmg += damageAtDistance(w.def, h.dist) * (h.tag.head ? w.def.headshot : 1);
        acc.head ||= h.tag.head;
        total.set(h.tag.enemyId, acc);
      } else this.emit({ type: 'impact', p: at, n: { x: h.nx, y: h.ny, z: h.nz }, surface: h.tag.surface, byPlayer: true });
    }
    if (landed) p.hits++;
    this.emit({ type: 'playerShot', weapon: w.def.id as GunId, dirs });
    p.addKick(w.def.recoil * this.rng.range(0.85, 1.15), w.def.recoilSide * this.rng.range(-1, 1));
    for (const [id, d] of total) this.hurtEnemy(id, d.dmg, d.head, d.p, dirs[0]!);
    this.noise();
  }

  hurtEnemy(id: number, amount: number, head: boolean, at: P3, dir: P3, blade = false): void {
    const e = this.enemies[id];
    if (!e?.alive) return;
    const armored = e.armor > 0, stealth = blade && e.awareness < 1;
    const res = applyDamage(e, amount);
    this.emit({ type: 'enemyHit', id, p: at, head, killed: res.killed, armored, blade });
    if (!res.killed) { e.onDamaged(this.ctx); return; }
    e.die(this.phys);
    this.kills++;
    const bounty = e.def.bounty + (stealth ? STEALTH_BONUS : 0);
    this.bounty += bounty;
    // Munição recolhida do inimigo.
    for (const w of this.player.slots) w?.addReserve(0.08);
    this.emit({ type: 'enemyDeath', id, p: { ...e.pos }, dir, bounty, stealth });
  }

  /** `at` é o ponto do corpo atingido por tiro; explosão não tem. */
  private hurtPlayer(amount: number, from: P3, at?: P3): void {
    const p = this.player;
    if (!p.alive) return;
    this.emit({ type: 'playerHit', amount: p.damage(amount, at !== undefined && p.isHead(at)), from });
  }

  /** Tiro contra o escudo: devolve onde ele parou, ou nulo se passou por fora. */
  private deflect(from: P3, dir: P3, max: number): P3 | null {
    const p = this.player, s = p.shield && p.alive ? shieldHit(p, from, dir, max) : null;
    if (!s) return null;
    const j = (): number => this.rng.range(-1, 1), r = ricochet(dir, s.n, j(), j(), j()), h = this.hit;
    const hit = this.phys.raycast(s.p.x, s.p.y, s.p.z, r.x, r.y, r.z, RICOCHET_RANGE, SOLID_MASK, h), d = hit ? h.dist : RICOCHET_RANGE;
    const to = { x: s.p.x + r.x * d, y: s.p.y + r.y * d, z: s.p.z + r.z * d };
    this.emit({ type: 'shieldHit', p: s.p, to, from, u: s.u, v: s.v, raised: p.guarding });
    if (hit) this.emit({ type: 'impact', p: to, n: { x: h.nx, y: h.ny, z: h.nz }, surface: h.tag.surface, byPlayer: false });
    return s.p;
  }

  private pickups(): void {
    const p = this.player;
    this.level.pickups.forEach((k, i) => {
      if (this.pickupsTaken[i] || Math.hypot(k.p[0] - p.pos.x, k.p[2] - p.pos.z) > PICKUP_RANGE || Math.abs(k.p[1] - p.pos.y) > 1.2) return;
      let used = false;
      if (k.kind === 'ammo') for (const w of p.slots) used = (w?.addReserve(0.5) ?? false) || used;
      else if (k.kind === 'health' && p.health < p.loadout.stats.maxHealth) { p.health = Math.min(p.loadout.stats.maxHealth, p.health + 50); used = true; }
      else if (k.kind === 'armor' && p.armor < p.maxArmor) { p.armor = Math.min(p.maxArmor, p.armor + 50); used = true; }
      if (!used) return;
      this.pickupsTaken[i] = true;
      this.emit({ type: 'pickup', kind: k.kind, index: i });
    });
  }

  /** Sem nenhuma munição, a pistola recebe um pente de emergência: a fase nunca fica sem saída. */
  private emergencyAmmo(dt: number): void {
    const p = this.player;
    this.emptyFor = p.slots.every((w) => !w || w.ammo + w.reserve === 0) ? this.emptyFor + dt : 0;
    if (this.emptyFor < 3) return;
    this.emptyFor = 0;
    const w = p.slots[1]!;
    w.reserve = w.capacity;
    this.emit({ type: 'pickup', kind: 'ammo', index: -1 });
  }

  private terminals(dt: number, input: PlayerInput): void {
    const p = this.player.pos;
    this.nearTerminal = null;
    for (const id of this.objectives.activeTerminals()) {
      const t = this.level.terminals.find((q) => q.id === id);
      if (!t || Math.hypot(t.p[0] - p.x, t.p[2] - p.z) > INTERACT_RANGE || Math.abs(t.p[1] - p.y) > 1.5) continue;
      this.nearTerminal = id;
      if (input.interact) {
        this.interact = Math.min(1, this.interact + dt / t.holdSeconds);
        if (this.interact >= 1) { this.objectives.useTerminal(id); this.interact = 0; this.nearTerminal = null; }
      } else this.interact = Math.max(0, this.interact - dt * 2);
      return;
    }
    this.interact = 0;
  }

  get accuracy(): number { return this.player.shots ? this.player.hits / this.player.shots : 0; }
  dispose(): void { this.player.dispose(); this.phys.dispose(); }
}
