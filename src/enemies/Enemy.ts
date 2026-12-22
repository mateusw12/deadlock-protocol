import type RapierNs from '@dimforge/rapier3d-compat';
import type { Vitals } from '../combat/damage';
import type { GrenadeSystem, LiveGrenade } from '../combat/grenades';
import type { P3, SimEvent } from '../core/events';
import { ENEMY_SHOT_MASK, newHit, SIGHT_MASK, SOLID_MASK, type PhysicsWorld } from '../core/physics';
import type { Rng } from '../core/rng';
import { ENEMIES, type EnemyDef } from '../data/enemies';
import type { EnemySpawn, LevelDef } from '../levels/types';
import type { NavGrid, Point } from './nav';

export type AIState = 'patrol' | 'alert' | 'chase' | 'attack' | 'search' | 'return' | 'dead';

/** O que a IA precisa saber sobre o jogador. */
export interface TargetView { pos: P3; eyeY: number; vel: P3; crouched: boolean; alive: boolean }

export interface AIContext {
  phys: PhysicsWorld;
  nav: NavGrid;
  rng: Rng;
  target: TargetView;
  others: readonly Enemy[];
  grenades: GrenadeSystem;
  level: LevelDef;
  time: number;
  emit: (e: SimEvent) => void;
  hurtPlayer: (amount: number, from: P3, at: P3) => void;
  /** Escudo do jogador no caminho do tiro: onde ele parou, ou nulo. */
  deflect: (from: P3, dir: P3, max: number) => P3 | null;
  /** Limita quantos atiram ao mesmo tempo. */
  requestToken: (id: number) => boolean;
}

const THINK_NEAR = 0.12;
const THINK_FAR = 0.35;
/** Distância em que percebe alguém fora do campo de visão: de pé e agachado. */
const SENSE = 2.2;
const SENSE_CROUCHED = 0.9;
const hit = newHit();

export class Enemy implements Vitals {
  readonly def: EnemyDef;
  readonly pos: P3;
  readonly home: P3;
  yaw: number;
  /** Direção do tronco em relação ao corpo e elevação da mira. */
  aimPitch = 0;
  speed = 0;
  health: number;
  armor: number;
  state: AIState = 'patrol';
  /** 0–1: quanto falta para identificar o jogador (indicador na tela). */
  awareness = 0;
  crouched = false;
  firing = 0;
  readonly lastSeen: P3 = { x: 0, y: 0, z: 0 };
  seesPlayer = false;
  /** Segundos restantes atordoado pelo clarão e fugindo de uma granada. */
  stunned = 0;
  fleeing = 0;
  private lostFor = 99;
  private reactIn = 0;
  private stateTime = 0;
  private thinkIn: number;
  private path: Point[] = [];
  private pathI = 0;
  private repath = 0;
  private patrolI = 0;
  private wait = 0;
  private burstLeft = 0;
  private nextShot = 0;
  private warmup = 1;
  private strafeIn = 0;
  private searchLeft = 0;
  private stuck = 0;
  private stepDist = 0;
  private readonly hunter: boolean;
  private readonly body: RapierNs.RigidBody;

  constructor(readonly id: number, readonly spawn: EnemySpawn, phys: PhysicsWorld, nav: NavGrid, private readonly level: LevelDef, rng: Rng) {
    this.def = ENEMIES[spawn.kind];
    const n = nav.nearest(spawn.p[0], spawn.p[1], spawn.p[2], 2.5);
    const p = n >= 0 ? nav.point(n) : spawn.p;
    this.pos = { x: p[0], y: p[1], z: p[2] };
    this.home = { ...this.pos };
    this.yaw = spawn.yaw;
    this.health = this.def.health * level.difficulty.health;
    this.armor = this.def.armor;
    this.hunter = spawn.alerted;
    this.thinkIn = rng.range(0, THINK_FAR);
    this.body = phys.createEnemyColliders(id, this.def.height, this.def.headY, this.def.radius).body;
    this.sync();
  }

  get alive(): boolean { return this.state !== 'dead'; }
  get eyeY(): number { return this.pos.y + this.def.headY - 0.06 - (this.crouched ? 0.45 : 0); }

  get body3(): { pos: P3; height: number } { return { pos: this.pos, height: this.def.height - (this.crouched ? 0.45 : 0) }; }

  /** Clarão nos olhos: larga o que fazia e depois procura. */
  stun(seconds: number): void {
    if (!this.alive) return;
    this.stunned = Math.max(this.stunned, seconds);
    this.fleeing = this.firing = this.burstLeft = 0;
    this.seesPlayer = false;
    this.awareness = Math.max(this.awareness, 0.6);
    this.set('alert');
    this.path.length = 0;
  }

  /** Corre para o ponto mais longe da granada, de preferência atrás de algo. */
  private flee(g: LiveGrenade, ctx: AIContext): void {
    const away = Math.atan2(this.pos.z - g.pos.z, this.pos.x - g.pos.x);
    let best = -1, top = 0;
    for (const turn of [0, 0.7, -0.7, 1.4, -1.4]) {
      const n = ctx.nav.nearest(this.pos.x + Math.cos(away + turn) * 6, this.pos.y, this.pos.z + Math.sin(away + turn) * 6, 2);
      if (n < 0) continue;
      const q = ctx.nav.point(n), hidden = !ctx.phys.clear(g.pos.x, g.pos.y + 0.1, g.pos.z, q[0], q[1] + 1, q[2], SIGHT_MASK);
      const score = Math.hypot(q[0] - g.pos.x, q[2] - g.pos.z) + (hidden ? 3 : 0);
      if (score > top) { top = score; best = n; }
    }
    this.fleeing = g.fuse + 0.5;
    this.burstLeft = 0;
    this.crouched = false;
    if (this.awareness < 0.6) { this.awareness = 0.6; Object.assign(this.lastSeen, g.pos); }
    if (this.state !== 'attack' && this.state !== 'chase') this.set('alert');
    if (best >= 0) { const q = ctx.nav.point(best); this.go({ x: q[0], y: q[1], z: q[2] }, ctx); }
  }

  private set(state: AIState): void {
    if (this.state === state || this.state === 'dead') return;
    this.state = state;
    this.stateTime = 0;
    this.path.length = 0;
    this.repath = 0;
    this.wait = 0;
  }

  /** Som ou aviso de aliado. */
  hear(p: P3, ctx: AIContext): void {
    if (!this.alive || this.state === 'attack' || this.state === 'chase') return;
    Object.assign(this.lastSeen, p);
    this.awareness = Math.max(this.awareness, 0.6);
    if (this.state !== 'alert') { this.set('alert'); this.wait = ctx.rng.range(0.25, 0.7); }
  }

  onDamaged(ctx: AIContext): void {
    Object.assign(this.lastSeen, ctx.target.pos);
    this.awareness = 1;
    this.warmup = Math.max(this.warmup, 0.5);
    if (this.state !== 'attack') this.set('chase');
  }

  die(phys: PhysicsWorld): void {
    this.state = 'dead';
    phys.removeBody(this.body);
  }

  update(dt: number, ctx: AIContext): void {
    if (!this.alive) return;
    this.stateTime += dt;
    this.firing = Math.max(0, this.firing - dt);
    if (this.stunned > 0) {
      this.stunned = Math.max(0, this.stunned - dt);
      this.path.length = 0;
      this.walk(dt, ctx);
      this.sync();
      return;
    }
    this.fleeing = Math.max(0, this.fleeing - dt);
    this.thinkIn -= dt;
    if (this.thinkIn <= 0) {
      const d = Math.hypot(ctx.target.pos.x - this.pos.x, ctx.target.pos.z - this.pos.z);
      const step = d < 30 || this.state === 'attack' ? THINK_NEAR : THINK_FAR;
      this.thinkIn += step;
      if (this.thinkIn < 0) this.thinkIn = 0;
      this.perceive(step, d, ctx);
      const g = this.fleeing > 0 ? null : ctx.grenades.threat({ x: this.pos.x, y: this.eyeY, z: this.pos.z });
      if (g) this.flee(g, ctx);
      if (this.fleeing <= 0) this.decide(step, d, ctx);
    }
    if (this.state === 'attack' && this.fleeing <= 0) this.shoot(dt, ctx);
    this.walk(dt, ctx);
    this.sync();
  }

  private perceive(dt: number, d: number, ctx: AIContext): void {
    const t = ctx.target;
    this.seesPlayer = false;
    if (t.alive && d < this.def.sightRange) {
      const engaged = this.state === 'attack' || this.state === 'chase';
      const half = ((engaged ? 100 : this.def.sightHalfAngle) * Math.PI) / 180;
      const to = Math.atan2(-(t.pos.x - this.pos.x), -(t.pos.z - this.pos.z));
      let a = to - this.yaw;
      a = Math.atan2(Math.sin(a), Math.cos(a));
      if (Math.abs(a) < half || d < (t.crouched ? SENSE_CROUCHED : SENSE)) {
        const e = this.eyeY;
        this.seesPlayer = (ctx.phys.clear(this.pos.x, e, this.pos.z, t.pos.x, t.eyeY, t.pos.z, SIGHT_MASK) || ctx.phys.clear(this.pos.x, e, this.pos.z, t.pos.x, t.pos.y + 0.75, t.pos.z, SIGHT_MASK))
          && !ctx.grenades.blocksSight({ x: this.pos.x, y: e, z: this.pos.z }, { x: t.pos.x, y: t.eyeY, z: t.pos.z });
      }
    }
    if (this.seesPlayer) {
      this.lostFor = 0;
      Object.assign(this.lastSeen, t.pos);
      const near = 1 - Math.min(1, d / this.def.sightRange);
      const rate = ((0.55 + near * 3.2) * (t.crouched ? 0.6 : 1)) / ctx.level.difficulty.reaction;
      if (this.awareness < 1) {
        this.awareness = Math.min(1, this.awareness + rate * dt);
        if (this.awareness >= 1) this.spot(ctx);
      }
    } else {
      this.lostFor += dt;
      if (this.state === 'patrol' || this.state === 'return') this.awareness = Math.max(0, this.awareness - dt * 0.35);
    }
    // Reforços recebem a posição do jogador por rádio de tempos em tempos.
    if (this.hunter && this.lostFor > 4) { this.lostFor = 0.5; Object.assign(this.lastSeen, t.pos); this.awareness = 1; if (this.state !== 'attack' && this.state !== 'chase') this.set('chase'); }
  }

  private spot(ctx: AIContext): void {
    this.reactIn = this.def.reaction * ctx.level.difficulty.reaction * ctx.rng.range(0.8, 1.25);
    this.warmup = 1;
    this.set('attack');
    ctx.emit({ type: 'enemySpotted', id: this.id, p: { ...this.pos } });
    for (const o of ctx.others) if (o !== this && Math.hypot(o.pos.x - this.pos.x, o.pos.z - this.pos.z) < 15 && Math.abs(o.pos.y - this.pos.y) < 5) o.hear(ctx.target.pos, ctx);
  }

  private decide(dt: number, d: number, ctx: AIContext): void {
    if (this.seesPlayer && this.awareness >= 1 && this.state !== 'attack') {
      this.reactIn = Math.max(this.reactIn, 0.18);
      this.set('attack');
    }
    this.repath -= dt;
    switch (this.state) {
      case 'patrol': {
        const pts = this.spawn.patrol;
        if (!pts.length) break;
        if (this.arrived()) {
          this.wait -= dt;
          if (this.wait <= 0) {
            const p = pts[this.patrolI++ % pts.length]!;
            this.go({ x: p[0], y: p[1], z: p[2] }, ctx);
            this.wait = ctx.rng.range(1.2, 3.5);
          }
        }
        break;
      }
      case 'alert':
        // Olha para o som, depois vai conferir.
        this.wait -= dt;
        if (this.wait <= 0) this.set(this.def.holdsPosition ? 'search' : 'chase');
        break;
      case 'chase':
        if (this.def.holdsPosition && !this.hunter) { if (this.lostFor > 5) this.set('search'); break; }
        if (this.repath <= 0) { this.go(this.lastSeen, ctx); this.repath = 0.8; }
        if (this.stateTime > 0.4 && this.arrived() && !this.seesPlayer) { this.set('search'); this.searchLeft = 3; }
        if (!this.path.length && this.stateTime > 3 && !this.hunter) this.set('return');
        break;
      case 'attack': {
        if (!this.seesPlayer && this.lostFor > (this.def.holdsPosition ? 3.5 : 1.3)) { this.set('chase'); break; }
        this.maneuver(dt, d, ctx);
        break;
      }
      case 'search':
        if (this.def.holdsPosition) { if (this.stateTime > 7) this.set('return'); break; }
        if (this.arrived()) {
          this.wait -= dt;
          if (this.wait <= 0) {
            if (this.searchLeft-- <= 0) { this.set('return'); break; }
            const p = this.randomNear(this.lastSeen, 7, ctx);
            if (p) this.go(p, ctx);
            this.wait = ctx.rng.range(0.6, 1.4);
          }
        }
        break;
      case 'return':
        if (!this.path.length && this.stateTime < 0.6) this.go(this.home, ctx);
        this.awareness = Math.max(0, this.awareness - dt * 0.25);
        if (this.arrived() && this.stateTime > 0.6) { this.yaw = this.spawn.yaw; this.set('patrol'); }
        break;
      case 'dead':
        break;
    }
  }

  /** Escolhe posição durante o tiroteio: avança, recua ou troca de lado. */
  private maneuver(dt: number, d: number, ctx: AIContext): void {
    const [near, far] = this.def.preferred;
    this.strafeIn -= dt;
    if (this.strafeIn > 0 || (this.def.holdsPosition && d > near * 0.5)) return;
    this.strafeIn = ctx.rng.range(1.1, 2.6);
    const dx = (this.lastSeen.x - this.pos.x) / (d || 1), dz = (this.lastSeen.z - this.pos.z) / (d || 1);
    let along = 0;
    if (d > far) along = Math.min(6, d - far + 2);
    else if (d < near) along = -3;
    else if (ctx.rng.next() < this.def.aggression * 0.5) along = 2.5;
    const side = this.def.strafes || along === 0 ? ctx.rng.range(1.6, 4) * (ctx.rng.next() < 0.5 ? -1 : 1) : 0;
    this.crouched = this.def.kind !== 'heavy' && ctx.rng.next() < 0.22;
    const p = { x: this.pos.x + dx * along - dz * side, y: this.pos.y, z: this.pos.z + dz * along + dx * side };
    const n = ctx.nav.nearest(p.x, p.y, p.z, 1.5);
    if (n < 0) return;
    const q = ctx.nav.point(n);
    // Prefere pontos que mantenham linha de tiro.
    if (ctx.phys.clear(q[0], q[1] + this.def.headY, q[2], ctx.target.pos.x, ctx.target.eyeY, ctx.target.pos.z, SIGHT_MASK) || along > 0) this.go({ x: q[0], y: q[1], z: q[2] }, ctx);
  }

  private shoot(dt: number, ctx: AIContext): void {
    const t = ctx.target;
    this.reactIn -= dt;
    if (this.seesPlayer) this.warmup = Math.max(0, this.warmup - dt * 0.7);
    if (this.reactIn > 0 || !t.alive) return;
    this.nextShot -= dt;
    if (this.nextShot > 0) return;
    if (this.burstLeft <= 0) {
      if (!this.seesPlayer || !ctx.requestToken(this.id)) { this.nextShot = 0.25; return; }
      this.burstLeft = ctx.rng.int(this.def.burst[0], this.def.burst[1]);
    }
    const from = this.muzzle();
    const aimY = t.pos.y + (t.crouched ? 0.72 : 1.18);
    let dx = t.pos.x - from.x, dy = aimY - from.y, dz = t.pos.z - from.z;
    const d = Math.hypot(dx, dy, dz) || 1;
    dx /= d; dy /= d; dz /= d;
    const moving = Math.hypot(t.vel.x, t.vel.z);
    const err = ((this.def.aimError / ctx.level.difficulty.accuracy) * (1 + this.warmup * 1.6 + moving * 0.16 + (this.speed > 1 ? 0.5 : 0)) * Math.PI) / 180;
    // Desvio em dois eixos perpendiculares à linha de tiro.
    const h = Math.hypot(dx, dz) || 1;
    const rx = -dz / h, rz = dx / h;
    const ex = ctx.rng.gauss() * err * 0.62, ey = ctx.rng.gauss() * err * 0.62;
    dx += rx * ex - (dx / h) * dy * ey; dz += rz * ex - (dz / h) * dy * ey; dy += h * ey;
    const l = Math.hypot(dx, dy, dz);
    dx /= l; dy /= l; dz /= l;
    const max = this.def.sightRange * 1.6;
    const got = ctx.phys.raycast(from.x, from.y, from.z, dx, dy, dz, max, ENEMY_SHOT_MASK, hit);
    const dist = got ? hit.dist : max;
    const to = { x: from.x + dx * dist, y: from.y + dy * dist, z: from.z + dz * dist };
    const struck = got && hit.tag.kind === 'player', n = { x: hit.nx, y: hit.ny, z: hit.nz }, surface = hit.tag.surface;
    const stop = ctx.deflect(from, { x: dx, y: dy, z: dz }, dist);
    ctx.emit({ type: 'enemyShot', id: this.id, from, to: stop ?? to, hit: struck || stop !== null });
    if (stop === null && struck) ctx.hurtPlayer(this.def.damage * (d > 25 && this.def.kind !== 'marksman' ? 0.7 : 1), from, to);
    else if (stop === null && got) ctx.emit({ type: 'impact', p: to, n, surface, byPlayer: false });
    this.firing = 0.12;
    this.burstLeft--;
    this.nextShot = this.burstLeft > 0 ? this.def.shotInterval : ctx.rng.range(this.def.burstPause[0], this.def.burstPause[1]);
  }

  muzzle(): P3 {
    const s = Math.sin(this.yaw), c = Math.cos(this.yaw);
    // Perto do ombro direito, um pouco à frente do corpo.
    return { x: this.pos.x - s * 0.35 + c * 0.14, y: this.eyeY - 0.17, z: this.pos.z - c * 0.35 - s * 0.14 };
  }

  private randomNear(p: P3, r: number, ctx: AIContext): Point | null {
    for (let i = 0; i < 6; i++) {
      const a = ctx.rng.range(0, Math.PI * 2), k = ctx.rng.range(2, r);
      const n = ctx.nav.nearest(p.x + Math.cos(a) * k, p.y, p.z + Math.sin(a) * k, 1);
      if (n >= 0) { const q = ctx.nav.point(n); return { x: q[0], y: q[1], z: q[2] }; }
    }
    return null;
  }

  private go(p: P3, ctx: AIContext): void {
    this.path = ctx.nav.findPath(this.pos, p);
    this.pathI = 1;
  }
  private arrived(): boolean { return this.pathI >= this.path.length; }

  private walk(dt: number, ctx: AIContext): void {
    const wp = this.path[this.pathI];
    const flee = this.fleeing > 0;
    const run = this.state === 'chase' || (this.state === 'attack' && !this.crouched);
    const max = flee ? this.def.runSpeed * 1.1 : this.state === 'attack' ? this.def.runSpeed * 0.62 : run ? this.def.runSpeed : this.state === 'search' ? this.def.walkSpeed * 1.4 : this.def.walkSpeed;
    let dx = 0, dz = 0, want = 0;
    if (wp) {
      dx = wp.x - this.pos.x; dz = wp.z - this.pos.z;
      const d = Math.hypot(dx, dz);
      if (d < 0.18) { this.pathI++; } else { dx /= d; dz /= d; want = max; if (this.state !== 'attack') this.crouched = false; }
    }
    this.speed += (want - this.speed) * Math.min(1, dt * 8);
    // Rotação: encara o jogador em combate, senão a direção do passo.
    let face = this.yaw;
    if (this.stunned > 0) face = this.yaw;
    else if (flee && want > 0) face = Math.atan2(-dx, -dz);
    else if (this.state === 'attack' || this.state === 'alert' || (this.def.holdsPosition && this.state === 'chase')) face = Math.atan2(-(this.lastSeen.x - this.pos.x), -(this.lastSeen.z - this.pos.z));
    else if (want > 0) face = Math.atan2(-dx, -dz);
    else if (this.state === 'search') face = this.yaw + Math.sin(this.stateTime * 1.4) * 0.03;
    let a = face - this.yaw;
    a = Math.atan2(Math.sin(a), Math.cos(a));
    this.yaw += a * Math.min(1, dt * (this.state === 'attack' ? 9 : 6));
    const flat = Math.hypot(this.lastSeen.x - this.pos.x, this.lastSeen.z - this.pos.z);
    const pitch = this.stunned > 0 ? -0.55 : this.state === 'attack' && !flee ? Math.atan2(this.lastSeen.y + 1.2 - (this.eyeY - 0.17), Math.max(1, flat)) : 0;
    this.aimPitch += (pitch - this.aimPitch) * Math.min(1, dt * 8);

    if (want > 0 && wp) {
      const step = this.speed * dt;
      const d = Math.hypot(wp.x - this.pos.x, wp.z - this.pos.z);
      const k = Math.min(1, step / d);
      this.pos.x += (wp.x - this.pos.x) * k;
      this.pos.z += (wp.z - this.pos.z) * k;
      this.stepDist += step;
      if (this.stepDist > (this.speed > 3 ? 2.3 : 1.5)) { this.stepDist = 0; ctx.emit({ type: 'footstep', player: false, p: { ...this.pos }, surface: 'concrete', loud: this.def.kind === 'heavy' ? 1 : this.speed > 3 ? 0.7 : 0.35 }); }
      this.avoid(dt, ctx);
    }
    if (ctx.phys.raycast(this.pos.x, this.pos.y + 0.6, this.pos.z, 0, -1, 0, 1.6, SOLID_MASK, hit)) {
      const y = this.pos.y + 0.6 - hit.dist;
      this.pos.y += (y - this.pos.y) * Math.min(1, dt * 14);
    }
  }

  /** Afasta de aliados, mas só para pontos caminháveis. */
  private avoid(dt: number, ctx: AIContext): void {
    for (const o of ctx.others) {
      if (o === this || !o.alive) continue;
      const dx = this.pos.x - o.pos.x, dz = this.pos.z - o.pos.z;
      const d = Math.hypot(dx, dz);
      if (d > 0.9 || d < 1e-3 || Math.abs(this.pos.y - o.pos.y) > 1) continue;
      const push = ((0.9 - d) / d) * Math.min(1, dt * 6);
      // Lado fixo por id evita empate de frente em corredor.
      const side = this.id > o.id ? 0.6 : -0.6;
      const nx = this.pos.x + (dx - dz * side) * push, nz = this.pos.z + (dz + dx * side) * push;
      const n = ctx.nav.nearest(nx, this.pos.y, nz, 0.5, 0.6);
      if (n < 0 || Math.max(Math.abs(ctx.nav.px[n]! - nx), Math.abs(ctx.nav.pz[n]! - nz)) > 0.26) { this.stuck += dt; continue; }
      this.pos.x = nx; this.pos.z = nz;
    }
    if (this.stuck > 1.5) { this.stuck = 0; this.repath = 0; }
  }

  private readonly t = { x: 0, y: 0, z: 0 };
  private sync(): void {
    this.t.x = this.pos.x; this.t.y = this.pos.y - (this.crouched ? 0.45 : 0); this.t.z = this.pos.z;
    this.body.setTranslation(this.t, false);
  }

  get levelIndex(): number { return this.level.index; }
}
