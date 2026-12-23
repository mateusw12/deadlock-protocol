import { applyDamage, damageAtDistance } from '../combat/damage';
import { blastDamage, exposure, facing, flashStrength, GrenadeSystem, launch, SELF_BLAST, stunSeconds, type GrenadeSignal } from '../combat/grenades';
import { isBehind, type Swing } from '../combat/melee';
import { GUARD_BLAST, ricochet, shieldHit } from '../combat/shield';
import { blastDir, dazeSeconds, shockStrength, shoveSpeed, staggerSeconds, throwSpeed } from '../combat/shock';
import type { GrenadeId } from '../data/grenades';
import type { GunId, WeaponId } from '../data/weapons';
import type { EnemyDef } from '../data/enemies';
import { Enemy, PLAYER_ID, type AIContext, type TargetView, type Team } from '../enemies/Enemy';
import { NavGrid } from '../enemies/nav';
import { ObjectiveTracker } from '../levels/objectives';
import type { EnemySpawn, LevelDef } from '../levels/types';
import type { MatchConfig } from '../match/config';
import { scatter } from '../match/spawns';
import { TeamMatch } from '../match/TeamMatch';
import { BombPlay } from '../match/bomb/BombPlay';
import type { BombConfig } from '../match/bomb/config';
import { Player, type Loadout } from '../player/Player';
import { Fixtures } from '../world/Fixtures';
import type { P3, PlayerInput, SimEvent } from './events';
import { G, newHit, PhysicsWorld, PLAYER_SHOT_MASK, SOLID_MASK } from './physics';
import { Rng } from './rng';

export const FIXED_DT = 1 / 60;
const MAX_SHOOTERS = 3;
const INTERACT_RANGE = 1.9;
const PICKUP_RANGE = 1.1;
/** Segundos até um item recolhido voltar, só na Partida Livre. */
export const RESTOCK = 30;
/** Faca acertando corpo ou parede só chama quem está ao lado. */
const BLADE_NOISE = 3;
const STEALTH_BONUS = 10;
const RICOCHET_RANGE = 30;
/** Quique e chiado da fumaça chamam quem está perto; explosão e clarão, bem além da audição normal. */
const BOUNCE_NOISE = 9;
const SMOKE_NOISE = 12;
const BURST_LOUD = 1.6;
/** Linhas de um golpe, da mira para fora, em frações da abertura: vale o primeiro inimigo encontrado. */
const SWEEP: readonly (readonly [number, number])[] = [[0, 0], [0.5, 0], [-0.5, 0], [0, -0.4], [0, 0.4], [1, 0], [-1, 0], [0.8, -0.5], [-0.8, -0.5], [0, -0.8]];

/** `over` é o fim de uma partida livre; quem venceu está em `match`. */
export type SimStatus = 'running' | 'won' | 'lost' | 'over';

/** Autor de um dano e com o quê. */
export interface Author { who: TargetView; weapon: WeaponId | GrenadeId }

/** Regras de uma partida, sem render, áudio ou DOM. Roda igual no navegador e nos testes em Node. */
export class Simulation {
  readonly phys: PhysicsWorld;
  readonly nav: NavGrid;
  readonly player: Player;
  readonly enemies: Enemy[] = [];
  readonly grenades: GrenadeSystem;
  readonly fixtures: Fixtures<Author>;
  readonly objectives: ObjectiveTracker;
  readonly rng: Rng;
  readonly pickupsTaken: boolean[];
  /** Instante em que cada item recolhido volta. */
  private readonly restockAt: number[];
  /** Só na Partida Livre. */
  readonly match: TeamMatch | null = null;
  /** Só no modo com bomba. */
  readonly bomb: BombPlay | null = null;
  status: SimStatus = 'running';
  time = 0;
  bounty = 0;
  kills = 0;
  /** Terminal ao alcance e progresso (0–1) da interação. */
  nearTerminal: string | null = null;
  /** Aviso da porta ou esteira ao alcance. */
  nearUse: string | null = null;
  interact = 0;
  private events: SimEvent[] = [];
  private spare: SimEvent[] = [];
  private emptyFor = 0;
  private readonly shooters = new Map<number, number>();
  private readonly hit = newHit();
  private readonly ctx: AIContext;
  /** O jogador como alvo e como autor. */
  private readonly me: TargetView & { eyeY: number; crouched: boolean; alive: boolean; safe: boolean };
  private readonly targets: TargetView[];
  private readonly emit = (e: SimEvent): void => { this.events.push(e); };

  constructor(readonly level: LevelDef, loadout: Loadout, seed = 1, mode?: MatchConfig | BombConfig) {
    this.rng = new Rng(seed);
    this.phys = new PhysicsWorld(level);
    this.nav = new NavGrid(this.phys, level);
    this.fixtures = new Fixtures(this.phys, level, this.rng, this.emit);
    this.player = new Player(this.phys, level, loadout);
    this.grenades = new GrenadeSystem(this.phys, level);
    this.pickupsTaken = level.pickups.map(() => false);
    this.restockAt = level.pickups.map(() => 0);
    const p = this.player;
    this.me = { id: PLAYER_ID, team: 0, pos: p.pos, vel: p.vel, eyeY: p.eyeY, crouched: false, alive: true, safe: false };
    this.targets = [this.me];
    this.ctx = {
      phys: this.phys, nav: this.nav, rng: this.rng, level, time: 0, others: this.enemies, grenades: this.grenades, emit: this.emit,
      targets: this.targets,
      hurt: (id, a, head, from, at, dir, by) => {
        const author = { who: by, weapon: by.def.weapon };
        if (id === PLAYER_ID) this.hurtPlayer(a, from, at, author); else this.hurtEnemy(id, a, head, at, dir, false, author);
      },
      heard: (by) => { by.safe = false; this.noise(Infinity, by.pos, 1, by); },
      goal: (e) => this.mode?.goal(e) ?? null,
      shoot: (from, dir, max, filter, out, by) => this.fixtures.shot(from, dir, max, this.friendly ? (filter | (by.team === 0 ? G.ALLY | G.PLAYER : G.ENEMY)) >>> 0 : filter, out, by.def.damage, { who: by, weapon: by.def.weapon }, by.body),
      waits: (at, dx, dz) => this.fixtures.waits(at, dx, dz),
      deflect: (from, dir, max, by) => (this.harms(by, this.me.team) ? this.deflect(from, dir, max) : null),
      requestToken: (id) => this.mode !== null || this.token(id),
      friendly: false,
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
    if (mode) {
      const world = {
        level, nav: this.nav, phys: this.phys, rng: this.rng, me: this.me, targets: this.targets, emit: this.emit,
        spawn: (s: EnemySpawn, team: Team, def: EnemyDef) => this.spawnBot(s, team, def),
        revive: (at: P3, yaw: number) => { p.respawn(at, yaw); this.syncMe(); },
        finish: () => { this.status = 'over'; },
        bench: () => { p.health = 0; p.fall(); this.targets.length = 0; this.syncMe(); },
      };
      if ('mode' in mode) this.bomb = new BombPlay(mode, world); else this.match = new TeamMatch(mode, world);
    }
    this.phys.step();
  }

  /** Partida em times, seja qual for a regra. */
  private get mode(): TeamMatch | BombPlay | null { return this.match ?? this.bomb; }
  private get friendly(): boolean { return this.mode?.config.friendlyFire ?? false; }
  /** Quem ataca pode ferir alguém deste time. */
  private harms(by: TargetView, team: Team): boolean { return by.team !== team || this.friendly; }
  /** O que barra o tiro e a faca do jogador. */
  private get aimMask(): number { return this.friendly ? (PLAYER_SHOT_MASK | G.ALLY) >>> 0 : PLAYER_SHOT_MASK; }

  private spawnGroup(group: string): void {
    const placed: P3[] = [], p = this.player, eye = { x: p.pos.x, y: p.eyeY, z: p.pos.z };
    for (const s of this.level.spawns) {
      if (s.group !== group) continue;
      const at = scatter(this.nav, this.phys, this.rng, s, eye, placed);
      placed.push({ x: at[0], y: at[1], z: at[2] });
      const e = new Enemy(this.enemies.length, { ...s, p: at }, this.phys, this.nav, this.level, this.rng);
      this.enemies.push(e);
      if (s.alerted) e.onDamaged(this.me);
      this.emit({ type: 'enemySpawn', id: e.id });
    }
  }

  private spawnBot(s: EnemySpawn, team: Team, def: EnemyDef): Enemy {
    const e = new Enemy(this.enemies.length, s, this.phys, this.nav, this.level, this.rng, { team, def });
    this.enemies.push(e);
    this.targets.push(e);
    this.emit({ type: 'enemySpawn', id: e.id });
    return e;
  }

  private syncMe(): void {
    const p = this.player, t = this.me;
    t.eyeY = p.eyeY; t.crouched = p.crouched; t.alive = p.alive;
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
    if (p.alive) { p.update(dt, input, this.emit); this.attack(dt, input); }
    for (const s of this.grenades.update(dt)) this.signal(s);
    for (const b of this.fixtures.update(dt, p, this.enemies, this.grenades.live)) {
      this.emit({ type: 'grenadeBurst', id: 'frag', uid: -1, p: b.p, n: { x: 0, y: 0, z: 0 } });
      this.blast(b.p, b.by);
      this.noise(Infinity, b.p, BURST_LOUD, b.by.who);
    }
    if (this.match) this.restock();
    if (p.alive) { this.pickups(); this.terminals(dt, input); this.fixtures.use(p.pos, p.yaw, input.interact && this.nearTerminal === null); this.emergencyAmmo(dt); }
    this.nearUse = p.alive && this.nearTerminal === null ? this.fixtures.prompt(p.pos, p.yaw) : null;
    this.syncMe();
    this.ctx.time = this.time;
    this.ctx.friendly = this.friendly;
    for (const e of this.enemies) e.update(dt, this.ctx);
    this.phys.step();
    this.objectives.update(dt);
    if (this.match) this.match.update(dt, input);
    else if (this.bomb) this.bomb.update(dt);
    else if (!p.alive) { this.status = 'lost'; this.emit({ type: 'playerDeath' }); } else if (this.objectives.won) this.status = 'won';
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
    const p = this.player, ready = p.switching <= 0;
    // Clique dado no fim do saque da faca fica guardado.
    if (!p.alive || (!ready && (p.holding || !p.weapon.def.melee))) return;
    if (p.holding) { this.toss(dt, input); return; }
    // Com escudo, o botão direito é dele; levantado, a outra mão espera.
    const pull = input.fire && !p.guarding;
    if (!p.weapon.def.melee) { this.fire(pull); return; }
    const { start, land } = p.melee.update(dt, pull, input.aim && !p.shield, ready);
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

  private blast(at: P3, by: Author = { who: this.me, weapon: 'frag' }): void {
    const p = this.player;
    this.fixtures.blast(at, by);
    for (const e of this.enemies) {
      // Sem fogo amigo, o time de quem detonou não se fere.
      if (!e.alive || e.safe || !this.harms(by.who, e.team)) continue;
      const { near, shown } = exposure(this.phys, at, e.body3), dmg = blastDamage(near) * shown;
      // Parede inteira na frente: nem estilhaço nem sopro.
      if (!shown) continue;
      const c = { x: e.pos.x, y: e.pos.y + e.def.height * 0.55, z: e.pos.z }, dir = blastDir(at, c), bulk = e.def.kind === 'heavy' ? 0.7 : 1;
      if (dmg > 0) this.hurtEnemy(e.id, dmg, false, c, dir, false, by, throwSpeed(near) * bulk);
      const s = e.alive ? shockStrength(near, shown) : 0, seconds = staggerSeconds(s), v = shoveSpeed(s) * bulk;
      if (seconds > 0) { e.shove(dir.x * v, dir.z * v, seconds); this.emit({ type: 'enemyStunned', id: e.id, seconds }); }
    }
    if (p.alive) this.blastPlayer(at, by);
  }

  /** Dano, empurrão e atordoamento. Atrás de parede sobra só o abalo. */
  private blastPlayer(at: P3, by: Author): void {
    const p = this.player, { near, shown } = exposure(this.phys, at, p), own = blastDamage(near) * shown * (by.who === this.me ? SELF_BLAST : 1);
    const covered = p.guarding && facing(p.yaw, 0, p.pos, { x: at.x, y: p.pos.y, z: at.z }) > 0.35;
    if (own > 0) this.hurtPlayer(own * (covered ? GUARD_BLAST : 1), at, undefined, by);
    if (!p.alive || this.me.safe || (by.who !== this.me && !this.harms(by.who, this.me.team))) return;
    const c = { x: p.pos.x, y: p.pos.y + p.height * 0.55, z: p.pos.z }, dist = shown ? near : Math.hypot(c.x - at.x, c.y - at.y, c.z - at.z);
    const strength = shockStrength(dist, shown) * (covered ? 0.6 : 1), dir = blastDir(at, c), v = shown ? shoveSpeed(strength) : 0;
    if (dazeSeconds(strength) <= 0) return;
    if (v > 0) p.shove(dir.x * v, dir.y * v, dir.z * v);
    this.emit({ type: 'shocked', strength, from: { ...at } });
  }

  /** Clarão: quem tem linha limpa e está olhando sofre mais; de costas quase não sente. */
  private flash(at: P3): void {
    const p = this.player, seen = (yaw: number, pitch: number, eye: P3): number => (this.grenades.sees(eye, at) ? flashStrength(Math.hypot(at.x - eye.x, at.y - eye.y, at.z - eye.z), facing(yaw, pitch, eye, at)) : 0);
    for (const e of this.enemies) {
      const seconds = e.alive && this.harms(this.me, e.team) ? stunSeconds(seen(e.yaw, 0, { x: e.pos.x, y: e.eyeY, z: e.pos.z })) : 0;
      if (seconds > 0) { e.stun(seconds); this.emit({ type: 'enemyStunned', id: e.id, seconds }); }
    }
    const strength = p.alive ? seen(p.yaw, p.pitch, { x: p.pos.x, y: p.eyeY, z: p.pos.z }) : 0;
    if (strength > 0) this.emit({ type: 'flashed', strength });
  }

  /** Eixos da mira, já com o recuo: frente, direita e cima. */
  private axes(): { f: P3; r: P3; u: P3 } {
    const p = this.player, yaw = p.yaw + p.kickYaw, pitch = p.pitch + p.kickPitch;
    const cy = Math.cos(yaw), sy = Math.sin(yaw), cp = Math.cos(pitch), sp = Math.sin(pitch);
    return { f: { x: -sy * cp, y: sp, z: -cy * cp }, r: { x: cy, y: 0, z: -sy }, u: { x: sy * sp, y: cp, z: cy * sp } };
  }

  /** A lâmina passa: parede no caminho protege, e inimigo na mira tem prioridade sobre os lados. Chamado até acertar algo ou o arco acabar. */
  private strike(s: Swing): void {
    const p = this.player, a = p.melee.def[s.kind], { f, r, u } = this.axes(), h = this.hit;
    const k = Math.tan((a.arc * Math.PI) / 180);
    let wall: Extract<SimEvent, { type: 'impact' }> | null = null;
    for (const [sx, sy] of SWEEP) {
      let dx = f.x + (r.x * sx + u.x * sy) * k, dy = f.y + u.y * sy * k, dz = f.z + (r.z * sx + u.z * sy) * k;
      const l = Math.hypot(dx, dy, dz);
      dx /= l; dy /= l; dz /= l;
      if (!this.phys.raycast(p.pos.x, p.eyeY, p.pos.z, dx, dy, dz, a.reach, this.aimMask, h)) continue;
      const at = { x: p.pos.x + dx * h.dist, y: p.eyeY + dy * h.dist, z: p.pos.z + dz * h.dist };
      const e = h.tag.kind === 'enemy' ? this.enemies[h.tag.enemyId] : undefined;
      if (e?.alive) {
        const back = isBehind(p.pos.x, p.pos.z, e.pos.x, e.pos.z, e.yaw);
        this.hurtEnemy(e.id, s.damage * (back ? a.back : 1), false, at, f, true);
        this.noise(BLADE_NOISE);
        p.melee.spend();
        return;
      }
      if (sx === 0 && sy === 0) this.fixtures.stab(at, f, h.tag, { who: this.me, weapon: p.weapon.def.id });
      if (sx === 0 && sy === 0) wall = { type: 'impact', p: at, n: { x: h.nx, y: h.ny, z: h.nz }, surface: h.tag.surface, byPlayer: true, blade: true };
    }
    if (!wall) return;
    p.melee.spend();
    this.emit(wall);
    this.noise(BLADE_NOISE);
  }

  /** Avisa os adversários próximos de quem fez o barulho. Sem alcance, vale a audição de cada um. */
  private noise(range = Infinity, p: P3 = this.player.pos, loud = 1, by: TargetView = this.me): void {
    for (const e of this.enemies) if (e.alive && e.team !== by.team && Math.hypot(e.pos.x - p.x, e.pos.z - p.z) < Math.min(range, e.def.hearing * loud)) e.hear(p, this.ctx, by);
  }

  private fire(pull: boolean): void {
    const p = this.player;
    const w = p.weapon;
    const spread = (p.spread * Math.PI) / 180;
    const loading = w.reloading > 0, res = w.trigger(pull);
    if (loading && w.reloading <= 0) this.emit({ type: 'reloadEnd', cut: true });
    if (res === 'dry' || res === 'spin') this.emit({ type: res });
    if (res !== 'fire') return;
    p.shots++;
    this.me.safe = false;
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
      if (!this.fixtures.shot({ x: p.pos.x, y: p.eyeY, z: p.pos.z }, { x: dx, y: dy, z: dz }, w.def.rangeMax * 1.5, this.aimMask, this.hit, w.def.damage, { who: this.me, weapon: w.def.id })) continue;
      const h = this.hit;
      const at = { x: p.pos.x + dx * h.dist, y: p.eyeY + dy * h.dist, z: p.pos.z + dz * h.dist };
      if (h.tag.kind === 'enemy') {
        if (this.enemies[h.tag.enemyId]?.team !== this.me.team) landed = true;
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

  /** `thrown`: velocidade do arremesso quando a causa é explosão. */
  hurtEnemy(id: number, amount: number, head: boolean, at: P3, dir: P3, blade = false, by: Author = { who: this.me, weapon: this.player.weapon.def.id }, thrown = 0): void {
    const e = this.enemies[id];
    if (!e?.alive || e.safe || !this.harms(by.who, e.team)) return;
    const armored = e.armor > 0, stealth = blade && e.awareness < 1;
    const res = applyDamage(e, amount);
    this.emit({ type: 'enemyHit', id, p: at, head, killed: res.killed, armored, blade, dir, dealt: res.dealt, by: by.who.id });
    // Bala de aliado dói, mas não vira briga.
    if (!res.killed) { if (e.team !== by.who.team) e.onDamaged(by.who); return; }
    e.die(this.phys);
    this.mode?.fell(e, by, head);
    const mine = by.who === this.me && e.team !== this.me.team;
    if (mine) {
      this.kills++;
      // Munição recolhida do inimigo.
      for (const w of this.player.slots) w?.addReserve(0.08);
    }
    const bounty = mine && !this.mode ? e.def.bounty + (stealth ? STEALTH_BONUS : 0) : 0;
    this.bounty += bounty;
    this.emit({ type: 'enemyDeath', id, p: { ...e.pos }, dir, bounty, stealth, head, by: by.who.id, power: thrown || (blade ? 1.2 : Math.min(4.5, Math.max(1.5, amount / 24))), blast: thrown > 0 });
  }

  /** `at` é o ponto do corpo atingido por tiro; explosão não tem. */
  private hurtPlayer(amount: number, from: P3, at: P3 | undefined, by: Author): void {
    const p = this.player;
    if (!p.alive || this.me.safe || (by.who !== this.me && !this.harms(by.who, this.me.team))) return;
    const head = at !== undefined && p.isHead(at);
    this.emit({ type: 'playerHit', amount: p.damage(amount, head), from });
    if (p.alive || !this.mode) return;
    p.fall();
    this.syncMe();
    this.emit({ type: 'playerDeath' });
    this.mode.fell(this.me, by, head);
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

  private restock(): void {
    this.pickupsTaken.forEach((taken, i) => {
      if (!taken || this.time < this.restockAt[i]!) return;
      this.pickupsTaken[i] = false;
      this.emit({ type: 'restock', index: i });
    });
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
      this.restockAt[i] = this.time + RESTOCK;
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
