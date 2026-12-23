import { Euler, Quaternion } from 'three';
import type { P3 } from '../core/events';
import { collisionGroups, G, mask, newHit, RAPIER, SIGHT_MASK, surfaceOf, type PhysicsWorld, type SurfaceKind } from '../core/physics';
import { GRENADE_LIST, GRENADES, noGrenades, type GrenadeCounts, type GrenadeId } from '../data/grenades';
import type { LevelDef } from '../levels/types';

export type ThrowKind = 'long' | 'short';

/** Parte dos avisos da simulação que nasce aqui. */
export type GrenadeEvent =
  | { type: 'grenadePin'; id: GrenadeId }
  | { type: 'grenadeThrow'; id: GrenadeId; uid: number; how: ThrowKind; /** De onde saiu, quando foi outra pessoa. */ from?: P3 }
  | { type: 'grenadeBounce'; id: GrenadeId; uid: number; p: P3; speed: number; surface: SurfaceKind }
  /** `n` é a superfície onde ela estava encostada, ou zero se estourou no ar. */
  | { type: 'grenadeBurst'; id: GrenadeId; uid: number; p: P3; n: P3 };
export type GrenadeSignal = Extract<GrenadeEvent, { type: 'grenadeBounce' | 'grenadeBurst' }>;

// ---------------------------------------------------------------- cinto e mão

/** Quantas de cada tipo o jogador leva e qual está escolhida. */
export class GrenadeBelt {
  readonly count: GrenadeCounts = noGrenades();
  readonly used: GrenadeCounts = noGrenades();
  selected: GrenadeId = 'frag';

  constructor(start: Partial<GrenadeCounts> = {}) {
    for (const { id } of GRENADE_LIST) this.add(id, start[id] ?? 0);
    this.settle();
  }
  get total(): number { return GRENADE_LIST.reduce((n, g) => n + this.count[g.id], 0); }
  get empty(): boolean { return this.total === 0; }

  /** Guarda até o limite e devolve quantas couberam. */
  add(id: GrenadeId, n: number): number {
    const fit = Math.max(0, Math.min(GRENADES[id].max - this.count[id], Math.floor(n)));
    this.count[id] += fit;
    return fit;
  }
  /** Troca o que há no cinto. */
  set(n: GrenadeCounts): void { Object.assign(this.count, n); this.settle(); }
  /** Próximo tipo que ainda existe no cinto. */
  cycle(): void {
    const at = GRENADE_LIST.findIndex((g) => g.id === this.selected);
    for (let i = 1; i <= GRENADE_LIST.length; i++) {
      const { id } = GRENADE_LIST[(at + i) % GRENADE_LIST.length]!;
      if (this.count[id] > 0) { this.selected = id; return; }
    }
  }
  /** Gasta a escolhida; a escolha só muda quando o tipo acaba. */
  take(): GrenadeId | null {
    const id = this.selected;
    if (this.count[id] <= 0) return null;
    this.count[id]--; this.used[id]++;
    this.settle();
    return id;
  }
  private settle(): void { if (this.count[this.selected] <= 0) this.cycle(); }
}

export const PIN_TIME = 0.32;
/** Do soltar do botão até a granada sair da mão, e até a mão voltar. */
export const RELEASE_TIME = 0.12;
export const THROW_TIME = 0.46;

/** Puxar o pino, segurar e arremessar. Lógica pura. */
export class GrenadeHand {
  phase: 'idle' | 'pin' | 'ready' | 'throw' = 'idle';
  how: ThrowKind = 'long';
  /** Segundos na etapa atual. */
  t = 0;
  private quick = false;
  private gone = false;

  get busy(): boolean { return this.phase !== 'idle'; }
  /** Arremesso direto, sem esperar botão. */
  hurry(): void { if (this.phase === 'idle') this.quick = true; }

  update(dt: number, long: boolean, short: boolean): { pin: boolean; release: ThrowKind | null; done: boolean } {
    const out = { pin: false, release: null as ThrowKind | null, done: false };
    this.t += dt;
    if (this.quick) long = short = false;
    if (long) this.how = 'long'; else if (short) this.how = 'short';
    if (this.phase === 'idle') {
      if (!long && !short && !this.quick) return out;
      if (this.quick) this.how = 'long';
      this.go('pin');
      out.pin = true;
    } else if (this.phase === 'pin') { if (this.t >= PIN_TIME) this.go('ready'); }
    if (this.phase === 'ready' && (this.quick || (!long && !short))) { this.gone = false; this.go('throw'); }
    else if (this.phase === 'throw') {
      if (!this.gone && this.t >= RELEASE_TIME) { this.gone = true; out.release = this.how; }
      if (this.t >= THROW_TIME) { this.cancel(); out.done = true; }
    }
    return out;
  }
  /** Trocar de arma recoloca o pino. */
  cancel(): void { this.quick = false; this.go('idle'); }
  private go(p: GrenadeHand['phase']): void { this.phase = p; this.t = 0; }
}

// ---------------------------------------------------------------- arremesso e voo

export const GRENADE_R = 0.034;
export const THROW_GRAVITY = 11;
const THROW: Record<ThrowKind, { speed: number; lift: number; drop: number }> = { long: { speed: 16.5, lift: 0.13, drop: 0.06 }, short: { speed: 6.8, lift: 0.24, drop: 0.45 } };
/** Parte da velocidade do jogador que vai junto. */
const INHERIT = 0.6;
const BOUNCE = 0.42;
const GRIP = 0.76;
const FLESH = 0.12;
const ROLL = 5.5;
/** Telhados e vigas só decorativos para o resto do jogo: seguram granada e fumaça. */
export const SHELL = 32;
const FLY_MASK = mask(G.WORLD, G.CLIP, G.GATE, G.DOOR, SHELL, G.ENEMY);
export const REST_MASK = mask(G.WORLD, G.CLIP, G.GATE, G.DOOR, SHELL);
const PUFF_MASK = mask(G.WORLD, G.GATE, G.DOOR, SHELL);
const SKIN = 0.002;
const IDENT = { x: 0, y: 0, z: 0, w: 1 };
const ray = newHit();

export interface Thrower { pos: P3; eyeY: number; yaw: number; pitch: number; vel: P3 }

/** De onde e com que velocidade a granada sai da mão. */
export function launch(who: Thrower, how: ThrowKind): { p: P3; v: P3 } {
  const t = THROW[how];
  // Mirar reto ainda faz um arco; mirando para cima ou para baixo o ajuste some.
  const pitch = Math.min(1.5, who.pitch + t.lift * Math.cos(who.pitch));
  const cp = Math.cos(pitch), sy = Math.sin(who.yaw), cy = Math.cos(who.yaw);
  return {
    p: { x: who.pos.x - sy * 0.3 + cy * 0.16, y: who.eyeY - t.drop, z: who.pos.z - cy * 0.3 - sy * 0.16 },
    v: { x: -sy * cp * t.speed + who.vel.x * INHERIT, y: Math.sin(pitch) * t.speed + who.vel.y * INHERIT, z: -cy * cp * t.speed + who.vel.z * INHERIT },
  };
}

export interface LiveGrenade {
  readonly uid: number;
  readonly id: GrenadeId;
  readonly pos: P3;
  /** Posição no passo anterior, para o desenho interpolar. */
  readonly prev: P3;
  readonly vel: P3;
  /** Normal do último apoio; zero enquanto voa. */
  readonly floor: P3;
  /** Último ponto em que tocou algo dentro da fase. */
  readonly safe: P3;
  fuse: number;
  age: number;
  resting: boolean;
}

// ---------------------------------------------------------------- explosão e clarão

const LETHAL = 1.3;
const BLAST = 280;
/** O jogador sente menos a própria granada: a três metros, sobrevive ferido. */
export const SELF_BLAST = 0.55;

export function blastDamage(dist: number, { radius: r, power }: { radius: number; power: number } = { radius: GRENADES.frag.radius, power: 1 }): number {
  if (dist >= r) return 0;
  const k = Math.min(1, (r - dist) / (r - LETHAL));
  return BLAST * power * k * k;
}

/** Alvo em pé: pés e altura. */
export interface Body { pos: P3; height: number }
const PARTS = [0.15, 0.55, 0.92] as const;
const SHOWN = [0, 0.55, 0.85, 1] as const;

/** Quanto do corpo a explosão enxerga, 0–1, e a distância até a parte exposta mais próxima. */
export function exposure(phys: PhysicsWorld, at: P3, b: Body): { near: number; shown: number } {
  let near = Infinity, shown = 0;
  for (const k of PARTS) {
    const y = b.pos.y + b.height * k;
    if (!phys.clear(at.x, at.y, at.z, b.pos.x, y, b.pos.z, SIGHT_MASK)) continue;
    shown++;
    near = Math.min(near, Math.hypot(b.pos.x - at.x, y - at.y, b.pos.z - at.z));
  }
  return { near, shown: SHOWN[shown]! };
}
/** Dano da explosão em um corpo: vale a parte exposta mais próxima, e cobertura parcial reduz. */
export function blastOn(phys: PhysicsWorld, at: P3, b: Body): number {
  const { near, shown } = exposure(phys, at, b);
  return blastDamage(near) * shown;
}

/** 0–1. `facing` é o cosseno entre o olhar e a direção do clarão. */
export function flashStrength(dist: number, facing: number): number {
  const r = GRENADES.flash.radius;
  if (dist >= r) return 0;
  const far = Math.min(1, (r - dist) / (r - 5));
  // Cheio até uns 50° do centro da visão; de costas sobra só o reflexo.
  const k = Math.max(0, Math.min(1, (facing + 0.15) / 0.8));
  return far * (0.12 + 0.88 * k * k * (3 - 2 * k));
}
export const facing = (yaw: number, pitch: number, eye: P3, at: P3): number => {
  const dx = at.x - eye.x, dy = at.y - eye.y, dz = at.z - eye.z, d = Math.hypot(dx, dy, dz) || 1, cp = Math.cos(pitch);
  return (-Math.sin(yaw) * cp * dx + Math.sin(pitch) * dy - Math.cos(yaw) * cp * dz) / d;
};
/** Segundos que um inimigo fica sem atirar nem mirar. */
export const stunSeconds = (strength: number): number => (strength < 0.2 ? 0 : 2 + 2 * strength);
/** Segundos até a visão do jogador voltar por completo. */
export const blindSeconds = (strength: number): number => (strength < 0.04 ? 0 : 0.5 + (GRENADES.flash.duration - 0.5) * strength);
/** Cobertura da tela, 0–1, `t` segundos após o clarão. Só desce: nunca pisca. */
export function blindness(t: number, strength: number): number {
  const total = blindSeconds(strength);
  if (t < 0 || t >= total) return 0;
  const hold = total * 0.35 * strength, k = Math.max(0, (t - hold) / (total - hold));
  return Math.min(1, 0.35 + strength) * (1 - k) ** 1.6;
}

// ---------------------------------------------------------------- fumaça

/** Grade que a fumaça preenche: células em x e z, e em y. */
export const SMOKE_N = 13;
export const SMOKE_NY = 7;
const R = GRENADES.smoke.radius;
export const SMOKE_CELL = (2 * R) / (SMOKE_N - 1);
/** A nuvem é mais baixa que larga. */
export const SMOKE_SQUASH = 1.35;
/** Altura do centro e da primeira camada acima do piso. */
const RISE = 1;
export const SMOKE_BASE = 0.12;
/** Quanto a fumaça anda dobrando esquinas, em células. */
const REACH = Math.floor((1.75 * R) / SMOKE_CELL);
/** Metros de fumaça cheia que bastam para esconder alguém. */
const OPAQUE = 1.3;
const STEP = 0.3;
const FADE = 2.5;
const NEXT = [[1, 0, 0], [-1, 0, 0], [0, 1, 0], [0, -1, 0], [0, 0, 1], [0, 0, -1]] as const;

export class SmokeCloud {
  age = 0;
  /** 255 onde a fumaça chega: ela contorna caixas e passa por portas, mas não atravessa parede. */
  readonly cells = new Uint8Array(SMOKE_N * SMOKE_NY * SMOKE_N);
  readonly c: P3;
  /** Piso em volta: em cima de uma caixa, a fumaça também desce. */
  readonly at: P3;
  readonly life = GRENADES.smoke.duration;

  constructor(readonly uid: number, from: P3, phys: PhysicsWorld) {
    let low = from.y;
    for (let i = 0; i < 4; i++) {
      const x = from.x + (i % 2 ? 0 : 1.2 * (i - 1)), z = from.z + (i % 2 ? 1.2 * (i - 2) : 0);
      if (phys.clear(from.x, from.y + 0.1, from.z, x, from.y + 0.1, z, PUFF_MASK) && phys.raycast(x, from.y + 0.1, z, 0, -1, 0, 1.9, PUFF_MASK, ray)) low = Math.min(low, from.y + 0.13 - ray.dist);
    }
    const at = this.at = { x: from.x, y: low, z: from.z };
    this.c = { x: at.x, y: at.y + RISE, z: at.z };
    const mid = (SMOKE_N - 1) / 2, far = new Uint8Array(this.cells.length).fill(255);
    const px = (i: number): number => at.x + (i - mid) * SMOKE_CELL, py = (j: number): number => at.y + SMOKE_BASE + j * SMOKE_CELL, pz = (k: number): number => at.z + (k - mid) * SMOKE_CELL;
    // Encostada num degrau, a primeira camada pode cair dentro do sólido.
    let start = Math.max(0, Math.ceil((from.y - at.y - SMOKE_BASE) / SMOKE_CELL));
    for (let i = 0; i < 2 && !phys.clear(at.x, py(start), at.z, at.x, py(start) + 0.05, at.z, PUFF_MASK); i++) start++;
    const queue = [mid + SMOKE_N * (start + SMOKE_NY * mid)];
    far[queue[0]!] = 0;
    for (let head = 0; head < queue.length; head++) {
      const o = queue[head]!, i = o % SMOKE_N, j = Math.floor(o / SMOKE_N) % SMOKE_NY, k = Math.floor(o / (SMOKE_N * SMOKE_NY)), d = far[o]!;
      this.cells[o] = 255;
      if (d >= REACH) continue;
      for (const [x, y, z] of NEXT) {
        const a = i + x, b = j + y, c = k + z, t = a + SMOKE_N * (b + SMOKE_NY * c);
        if (a < 0 || b < 0 || c < 0 || a >= SMOKE_N || b >= SMOKE_NY || c >= SMOKE_N || far[t]! < 255 || this.from(px(a), py(b), pz(c)) > R + SMOKE_CELL) continue;
        if (!phys.clear(px(i), py(j), pz(k), px(a), py(b), pz(c), PUFF_MASK)) continue;
        far[t] = d + 1;
        queue.push(t);
      }
    }
  }
  get done(): boolean { return this.age >= this.life; }
  /** Abre rápido e continua inchando devagar. */
  get radius(): number { return R * (1 - 0.88 * Math.exp(-this.age * 2.6)); }
  get density(): number { return Math.min(1, this.age * 4) * Math.min(1, Math.max(0, (this.life - this.age) / FADE)); }
  private from(x: number, y: number, z: number): number { return Math.hypot(x - this.c.x, (y - this.c.y) * SMOKE_SQUASH, z - this.c.z); }

  /** 0–1 em um ponto, com a borda macia. */
  sample(x: number, y: number, z: number): number {
    const r = this.radius, d = this.from(x, y, z);
    if (d >= r) return 0;
    const i = Math.round((x - this.at.x) / SMOKE_CELL) + (SMOKE_N - 1) / 2, j = Math.max(0, Math.round((y - this.at.y - SMOKE_BASE) / SMOKE_CELL)), k = Math.round((z - this.at.z) / SMOKE_CELL) + (SMOKE_N - 1) / 2;
    if (y < this.at.y - 0.3 || j >= SMOKE_NY || !this.cells[i + SMOKE_N * (j + SMOKE_NY * k)]) return 0;
    return Math.min(1, (r - d) / (r * 0.3)) * this.density;
  }
  /** Metros equivalentes de fumaça cheia entre dois pontos. */
  thickness(a: P3, b: P3): number {
    const dx = b.x - a.x, dy = b.y - a.y, dz = b.z - a.z, len = Math.hypot(dx, dy, dz), r = this.radius;
    if (len < 1e-4) return 0;
    const ux = dx / len, uy = dy / len, uz = dz / len, ox = a.x - this.c.x, oy = a.y - this.c.y, oz = a.z - this.c.z;
    const m = ox * ux + oy * uy + oz * uz, q = m * m - (ox * ox + oy * oy + oz * oz - r * r);
    if (q <= 0) return 0;
    const s = Math.sqrt(q), t0 = Math.max(0, -m - s), t1 = Math.min(len, -m + s);
    if (t1 <= t0) return 0;
    const n = Math.ceil((t1 - t0) / STEP), w = (t1 - t0) / n;
    let sum = 0;
    for (let i = 0; i < n; i++) { const t = t0 + (i + 0.5) * w; sum += this.sample(a.x + ux * t, a.y + uy * t, a.z + uz * t) * w; }
    return sum;
  }
}

// ---------------------------------------------------------------- granadas da fase

const DANGER = 7.5;
/** Tempo até alguém entender o que caiu ao lado. */
const NOTICE = 0.3;

/** Granadas em voo e nuvens de fumaça. Passo fixo, sem sorteio: a mesma entrada dá sempre o mesmo resultado. */
export class GrenadeSystem {
  readonly live: LiveGrenade[] = [];
  readonly clouds: SmokeCloud[] = [];
  private readonly ball = new RAPIER.Ball(GRENADE_R);
  private readonly out: GrenadeSignal[] = [];
  private next = 1;

  constructor(private readonly phys: PhysicsWorld, private readonly level: Pick<LevelDef, 'solids' | 'bounds'>) {
    const e = new Euler(0, 0, 0, 'YXZ'), q = new Quaternion();
    for (const s of level.solids) {
      if (s.collider !== 'none' || !s.visible || s.p[1] < 2.5 || s.s[0] * s.s[2] < 6) continue;
      const d = RAPIER.ColliderDesc.cuboid(s.s[0] / 2, s.s[1] / 2, s.s[2] / 2).setTranslation(s.p[0], s.p[1], s.p[2]).setRotation(q.setFromEuler(e.set(s.rx, s.ry, s.rz))).setCollisionGroups(collisionGroups(SHELL, 0xffff));
      phys.tag(phys.world.createCollider(d), { kind: 'world', surface: surfaceOf(s.mat), enemyId: -1, head: false });
    }
  }

  /** `eye` é o centro de quem arremessa: a mão nunca começa do outro lado de uma parede. */
  throw(id: GrenadeId, eye: P3, p: P3, v: P3): LiveGrenade {
    const dx = p.x - eye.x, dy = p.y - eye.y, dz = p.z - eye.z, d = Math.hypot(dx, dy, dz);
    let k = 1;
    if (d > 1e-4 && this.phys.raycast(eye.x, eye.y, eye.z, dx / d, dy / d, dz / d, d + GRENADE_R * 2, REST_MASK, ray)) k = Math.max(0, ray.dist - GRENADE_R * 2) / d;
    const pos = { x: eye.x + dx * k, y: eye.y + dy * k, z: eye.z + dz * k };
    const g: LiveGrenade = { uid: this.next++, id, pos, prev: { ...pos }, vel: { ...v }, floor: { x: 0, y: 0, z: 0 }, safe: { ...eye }, fuse: GRENADES[id].fuse, age: 0, resting: false };
    this.live.push(g);
    return g;
  }

  /** Avança um passo. O array devolvido é reaproveitado no seguinte. */
  update(dt: number): readonly GrenadeSignal[] {
    this.out.length = 0;
    for (const c of this.clouds) c.age += dt;
    for (let i = this.clouds.length - 1; i >= 0; i--) if (this.clouds[i]!.done) this.clouds.splice(i, 1);
    for (let i = this.live.length - 1; i >= 0; i--) {
      const g = this.live[i]!;
      Object.assign(g.prev, g.pos);
      g.age += dt; g.fuse -= dt;
      if (!g.resting) this.fly(g, dt);
      if (g.fuse > 0 && !(g.id === 'smoke' && g.resting)) continue;
      this.live.splice(i, 1);
      if (g.id === 'smoke') this.clouds.push(new SmokeCloud(g.uid, g.pos, this.phys));
      this.out.push({ type: 'grenadeBurst', id: g.id, uid: g.uid, p: this.lifted(g), n: { ...g.floor } });
    }
    return this.out;
  }

  /** Ponto do estouro um pouco acima do apoio, para o piso não fazer sombra sobre os alvos. */
  private lifted(g: LiveGrenade): P3 {
    const { pos: p, floor: n } = g;
    if (!n.x && !n.y && !n.z) return { ...p };
    const up = this.phys.raycast(p.x, p.y, p.z, n.x, n.y, n.z, 0.3, SIGHT_MASK, ray) ? ray.dist * 0.5 : 0.2;
    return { x: p.x + n.x * up, y: p.y + n.y * up, z: p.z + n.z * up };
  }

  /** Varre a esfera pelo passo inteiro: não atravessa parede fina em velocidade nenhuma. */
  private fly(g: LiveGrenade, dt: number): void {
    const { pos: p, vel: v, floor } = g;
    v.y -= THROW_GRAVITY * dt;
    let left = dt, touched = false;
    for (let i = 0; i < 4 && left > 1e-6; i++) {
      const sp = Math.hypot(v.x, v.y, v.z);
      if (sp < 1e-5) break;
      const hit = this.phys.world.castShape(p, IDENT, v, this.ball, 0, left, false, undefined, FLY_MASK);
      const t = hit ? Math.max(0, hit.time_of_impact - SKIN / sp) : left;
      p.x += v.x * t; p.y += v.y * t; p.z += v.z * t;
      if (!hit) break;
      left -= Math.max(hit.time_of_impact, 1e-5);
      const n = hit.normal1;
      const vn = v.x * n.x + v.y * n.y + v.z * n.z;
      if (vn >= 0) continue;
      const tag = this.phys.raycast(p.x, p.y, p.z, -n.x, -n.y, -n.z, GRENADE_R + 0.05, FLY_MASK, ray) ? ray.tag : null;
      const flesh = tag?.kind === 'enemy', rolling = -vn < 0.9 && n.y > 0.5;
      const e = rolling ? 0 : flesh ? FLESH : BOUNCE, k = rolling ? 1 : flesh ? 0.35 : GRIP;
      v.x = (v.x - n.x * vn) * k - n.x * vn * e; v.y = (v.y - n.y * vn) * k - n.y * vn * e; v.z = (v.z - n.z * vn) * k - n.z * vn * e;
      touched = true;
      if (!flesh) { floor.x = n.x; floor.y = n.y; floor.z = n.z; Object.assign(g.safe, p); }
      if (-vn > 0.9) this.out.push({ type: 'grenadeBounce', id: g.id, uid: g.uid, p: { ...p }, speed: -vn, surface: tag?.surface ?? 'concrete' });
    }
    if (!touched) floor.x = floor.y = floor.z = 0;
    else if (floor.y > 0.5) {
      const sp = Math.hypot(v.x, v.y, v.z), k = Math.max(0, sp - ROLL * dt) / (sp || 1);
      v.x *= k; v.y *= k; v.z *= k;
      if (sp < 0.3) { v.x = v.y = v.z = 0; g.resting = true; }
    }
    this.contain(g);
  }

  /** O fim do piso funciona como parede invisível; se ainda assim cair no vazio, para no último apoio. */
  private contain(g: LiveGrenade): void {
    const { min, max } = this.level.bounds, { pos: p, prev: q, vel: v } = g;
    if (!this.ground(p)) {
      if (this.ground(q)) { p.x = q.x; p.z = q.z; v.x *= -0.3; v.z *= -0.3; } else if (p.y < min[1] - 1) {
        Object.assign(p, g.safe);
        if (this.ground(p)) p.y -= ray.dist - GRENADE_R;
        Object.assign(q, p);
        v.x = v.y = v.z = g.floor.x = g.floor.z = 0; g.floor.y = 1;
        g.resting = true;
        return;
      }
    }
    if (p.x < min[0] || p.x > max[0]) { p.x = Math.min(max[0], Math.max(min[0], p.x)); v.x *= -BOUNCE; }
    if (p.z < min[2] || p.z > max[2]) { p.z = Math.min(max[2], Math.max(min[2], p.z)); v.z *= -BOUNCE; }
  }
  private ground(p: P3): boolean { return this.phys.raycast(p.x, p.y, p.z, 0, -1, 0, 60, REST_MASK, ray); }

  /** Fumaça bastante para esconder um do outro; vale igual nos dois sentidos. */
  blocksSight(a: P3, b: P3): boolean {
    if (!this.clouds.length) return false;
    let sum = 0;
    for (const c of this.clouds) { sum += c.thickness(a, b); if (sum >= OPAQUE) return true; }
    return false;
  }
  /** Há linha limpa, sem parede nem fumaça. */
  sees(a: P3, b: P3): boolean { return this.phys.clear(a.x, a.y, a.z, b.x, b.y, b.z, SIGHT_MASK) && !this.blocksSight(a, b); }

  /** Explosiva por perto que estes olhos enxergam; `harms` diz se ela fere quem olha. */
  threat(eye: P3, harms: (g: LiveGrenade) => boolean = () => true): LiveGrenade | null {
    for (const g of this.live) if (g.id === 'frag' && harms(g) && g.age > NOTICE && Math.hypot(g.pos.x - eye.x, g.pos.y - eye.y, g.pos.z - eye.z) < DANGER && this.sees(eye, g.pos)) return g;
    return null;
  }
}
