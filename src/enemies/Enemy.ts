import type RapierNs from '@dimforge/rapier3d-compat';
import type { Vitals } from '../combat/damage';
import { RELEASE_TIME, type GrenadeSystem, type LiveGrenade } from '../combat/grenades';
import type { P3, SimEvent } from '../core/events';
import { HEAD_BONUS } from '../combat/shield';
import { ENEMY_SHOT_MASK, G, newHit, PLAYER_SHOT_MASK, SIGHT_MASK, SOLID_MASK, type PhysicsWorld, type RayHit } from '../core/physics';
import type { Rng } from '../core/rng';
import { ENEMIES, type EnemyDef } from '../data/enemies';
import { noGrenades, type GrenadeCounts, type GrenadeId } from '../data/grenades';
import type { GunId, WeaponId } from '../data/weapons';
import type { EnemySpawn, LevelDef } from '../levels/types';
import { arc, fightingSpot, flankSpot, frontLine, type Doctrine, type Lob } from './doctrine';
import type { NavGrid, Point } from './nav';

export type AIState = 'patrol' | 'alert' | 'chase' | 'attack' | 'search' | 'return' | 'dead';

/** 0 é o time do jogador; na campanha todos os inimigos são do 1. */
export type Team = 0 | 1;
export const PLAYER_ID = -1;

/** O que a IA precisa saber sobre um adversário: o jogador ou outro personagem. */
export interface TargetView {
  readonly id: number;
  readonly team: Team;
  readonly pos: P3;
  readonly eyeY: number;
  readonly vel: P3;
  readonly crouched: boolean;
  readonly alive: boolean;
  /** Acabou de nascer e ainda não leva dano. */
  readonly safe: boolean;
}

/** O que se sabe de um adversário. */
interface Contact {
  who: TargetView | null;
  /** 0–1: quanto falta para identificar. */
  awareness: number;
  lostFor: number;
  seen: boolean;
  /** Última posição conhecida. */
  at: P3;
}
const nobody = (at: P3 = { x: 0, y: 0, z: 0 }): Contact => ({ who: null, awareness: 0, lostFor: 99, seen: false, at: { ...at } });

/** Ordens do modo com bomba. Sem elas, o personagem circula por conta própria. */
export interface Orders {
  /** Corre até o destino em vez de andar. */
  run: boolean;
  /** Não sai do posto por barulho e desiste logo de quem perdeu de vista. */
  focus: boolean;
  /** Parado, plantando ou desarmando. */
  hold: boolean;
  /** Adversário além desta distância não desvia do objetivo, a não ser que tenha acabado de acertar. */
  far: number;
  /** Briga sem avançar nem perseguir. */
  stay: boolean;
  /** Para onde olhar enquanto espera. */
  look: P3 | null;
  /** Parado no posto, fica agachado: `peek` levanta de vez em quando para espiar, `low` só quando a briga começa por perto. */
  hide?: 'peek' | 'low' | null;
  /** Avança de arma apontada: reage como quem já esperava, mesmo andando. */
  assault?: boolean;
  /** Granadas que ajudam o plano, da mais útil à menos. */
  lobs?: readonly Lob[];
}

export interface AIContext {
  phys: PhysicsWorld;
  nav: NavGrid;
  rng: Rng;
  /** Todos os personagens que podem ser alvo de alguém. */
  targets: readonly TargetView[];
  others: readonly Enemy[];
  grenades: GrenadeSystem;
  level: LevelDef;
  time: number;
  emit: (e: SimEvent) => void;
  hurt: (id: number, amount: number, head: boolean, from: P3, at: P3, dir: P3, by: Enemy) => void;
  /** Barulho de tiro, ouvido só pelo outro time. */
  heard: (by: Enemy) => void;
  /** Próximo ponto da ronda de quem circula. */
  goal: (e: Enemy) => P3 | null;
  /** Raio do tiro; vidro quebra e objetos reagem no caminho. */
  shoot: (from: P3, dir: P3, max: number, filter: number, out: RayHit, by: Enemy) => boolean;
  /** Abre a porta à frente e diz se ainda é preciso esperar. */
  waits: (at: P3, dx: number, dz: number) => boolean;
  /** Escudo do jogador no caminho do tiro: onde ele parou, ou nulo. */
  deflect: (from: P3, dir: P3, max: number, by: Enemy) => P3 | null;
  /** Limita quantos atiram ao mesmo tempo. */
  requestToken: (id: number) => boolean;
  /** Fogo amigo ligado: aliado no caminho também se fere. */
  friendly: boolean;
  /** Explosiva à vista que pode ferir este personagem. */
  threat: (e: Enemy) => LiveGrenade | null;
  /** Solta a granada da mão. */
  toss: (by: Enemy, id: GrenadeId, from: P3, v: P3) => void;
}

const THINK_NEAR = 0.12;
const THINK_FAR = 0.35;
/** Distância em que percebe alguém fora do campo de visão: de pé e agachado. */
const SENSE = 2.2;
const SENSE_CROUCHED = 0.9;
const MAX_KNOCK = 8;
/** Granada: segundos até sair da mão, até a mão voltar à arma e entre duas ideias de arremesso. */
const WINDUP = 0.5;
const FOLLOW = 0.85;
const NADE_EVERY = 0.5;
/** Aliado mais perto que isto de onde a explosiva vai cair cancela o arremesso. */
const DANGER_CLOSE = 8.5;
/** Aliados até esta distância lutam como um grupo. */
const SQUAD = 30;
/** Até onde vale correr para se abrigar no meio da briga. */
const DASH = 5;
/** Quem espia do posto: a cada quantos segundos levanta, e por quantos fica olhando. */
const PEEK_EVERY = 4.5;
const PEEK = 2.8;
/** Tiroteio de aliado a esta distância tira os escondidos do lugar. */
const RALLY = 30;
/** Quem dá a volta só para por adversário mais perto que isto. */
const AMBUSH = 14;
const hit = newHit();
/** O jogador deste aparelho, do ponto de vista de uma cópia de rede. */
const VIEWER: TargetView = { id: PLAYER_ID, team: 0, pos: { x: 0, y: 0, z: 0 }, eyeY: 0, vel: { x: 0, y: 0, z: 0 }, crouched: false, alive: true, safe: false };

/** O que uma pessoa leva nas mãos além da arma, numa partida em rede. */
export interface Gear {
  /** Granada sacada, no lugar da arma. */
  readonly nade: GrenadeId | null;
  /** Braço armado, com o pino fora; deixa de estar `RELEASE_TIME` antes de soltar. `low`: arremesso curto, por baixo. */
  readonly armed: boolean;
  readonly low: boolean;
  /** Já saiu da mão. */
  readonly thrown: boolean;
  readonly shield: boolean;
  /** Escudo: 0 abaixado, 1 levantado. */
  readonly guard: number;
}
export const NO_GEAR: Gear = { nade: null, armed: false, low: false, thrown: false, shield: false, guard: 0 };

export class Enemy implements Vitals, TargetView {
  readonly def: EnemyDef;
  readonly team: Team;
  readonly pos: P3;
  readonly vel: P3 = { x: 0, y: 0, z: 0 };
  readonly home: P3;
  yaw: number;
  /** Direção do tronco em relação ao corpo e elevação da mira. */
  aimPitch = 0;
  speed = 0;
  health: number;
  armor: number;
  state: AIState = 'patrol';
  crouched = false;
  firing = 0;
  /** Arma na mão; só muda em pessoas numa partida em rede. */
  held: WeaponId;
  gear: Gear = NO_GEAR;
  safe = false;
  orders: Orders | null = null;
  /** Segundos restantes atordoado pelo clarão e fugindo de uma granada. */
  stunned = 0;
  fleeing = 0;
  /** 0–1: desequilíbrio depois de uma explosão. */
  reel = 0;
  private readonly knock = { x: 0, z: 0 };
  /** Adversário da vez e tudo o que se sabe dos outros. */
  private focus: Contact = nobody();
  private readonly contacts = new Map<number, Contact>();
  private coverIn = 0;
  private roamLeft = 0;
  private sinceHit = 99;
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
  /** Rumo atual da passada; vira aos poucos. */
  private dirX = 0;
  private dirZ = -1;
  private readonly hunter: boolean;
  readonly body: RapierNs.RigidBody;
  /** Estratégia em equipe; nula nas dificuldades baixas e na campanha. */
  doctrine: Doctrine | null;
  /** Granadas que leva. */
  readonly nades: GrenadeCounts;
  /** Arremesso em andamento. */
  private lobbing: (Lob & { t: number }) | null = null;
  private nadeIn = 0;
  /** Segundos que restam dando a volta no adversário, e até poder tentar de novo. */
  private flanking = 0;
  private flankIn = 0;
  /** Agachado aqui, some da vista do adversário: levanta só para atirar. */
  private dug = false;

  constructor(readonly id: number, readonly spawn: EnemySpawn, phys: PhysicsWorld, nav: NavGrid, private readonly level: LevelDef, rng: Rng, o: { team?: Team; def?: EnemyDef } = {}) {
    this.def = o.def ?? ENEMIES[spawn.kind];
    this.held = this.def.weapon;
    this.team = o.team ?? 1;
    const n = nav.nearest(spawn.p[0], spawn.p[1], spawn.p[2], 2.5);
    const p = n >= 0 ? nav.point(n) : spawn.p;
    this.pos = { x: p[0], y: p[1], z: p[2] };
    this.home = { ...this.pos };
    this.yaw = spawn.yaw;
    this.health = this.def.health * level.difficulty.health;
    this.armor = this.def.armor;
    this.hunter = spawn.alerted;
    this.doctrine = level.difficulty.doctrine ?? null;
    this.nades = { ...(this.doctrine?.nades ?? noGrenades()) };
    this.thinkIn = rng.range(0, THINK_FAR);
    this.body = phys.createEnemyColliders(id, this.def.height, this.def.headY, this.def.radius, this.team === 0 ? G.ALLY : G.ENEMY).body;
    this.sync();
  }

  get alive(): boolean { return this.state !== 'dead'; }
  /** Arma de fogo que se ouve quando ele atira. */
  get gun(): GunId { return this.held === 'knife' || this.held === 'karambit' ? this.def.weapon : this.held; }
  get eyeY(): number { return this.pos.y + this.def.headY - 0.06 - (this.crouched ? 0.45 : 0); }

  /** 0–1: quanto falta para identificar o adversário da vez (indicador na tela). */
  get awareness(): number { return this.focus.awareness; }
  set awareness(v: number) { this.focus.awareness = v; }
  get lastSeen(): P3 { return this.focus.at; }
  get seesTarget(): boolean { return this.focus.seen; }
  get seesPlayer(): boolean { return this.focus.seen && this.focus.who?.id === PLAYER_ID; }
  get target(): TargetView | null { return this.focus.who; }

  /** Ficha do adversário; a primeira herda o que já se suspeitava. */
  private contact(who: TargetView): Contact {
    let c = this.contacts.get(who.id);
    if (!c) {
      c = this.focus.who ? nobody() : this.focus;
      c.who = who;
      this.contacts.set(who.id, c);
    }
    return c;
  }
  /** Larga a ronda atual e pede outro destino. */
  reroute(): void { if (this.state === 'patrol') { this.path.length = 0; this.wait = 0; } }

  get body3(): { pos: P3; height: number } { return { pos: this.pos, height: this.def.height - (this.crouched ? 0.45 : 0) }; }

  /** Clarão nos olhos: larga o que fazia e depois procura. */
  stun(seconds: number): void {
    if (!this.alive) return;
    this.stunned = Math.max(this.stunned, seconds);
    this.fleeing = this.firing = this.burstLeft = this.flanking = 0;
    this.unhand();
    this.focus.seen = false;
    this.awareness = Math.max(this.awareness, 0.6);
    this.set('alert');
    this.path.length = 0;
  }

  /** Sopro de explosão: arrasta e tira o equilíbrio. Recupera-se sozinho. */
  shove(x: number, z: number, seconds: number): void {
    if (!this.alive) return;
    this.stun(seconds);
    this.speed = 0;
    this.reel = Math.min(1, seconds / 1.4);
    this.knock.x += x; this.knock.z += z;
    const k = Math.min(1, MAX_KNOCK / (Math.hypot(this.knock.x, this.knock.z) || 1));
    this.knock.x *= k; this.knock.z *= k;
  }
  /** Só avança para piso caminhável e sem nada no caminho; contra a parede, escorrega de lado. */
  private slide(dt: number, ctx: AIContext): void {
    const { pos: p, knock: v } = this;
    if (!v.x && !v.z) return;
    const open = (dx: number, dz: number): boolean => {
      const l = Math.hypot(dx, dz), k = l ? (l + this.def.radius) / l : 0;
      return l > 0 && ctx.nav.walkable(p.x + dx, p.y, p.z + dz) && ctx.phys.clear(p.x, p.y + 0.9, p.z, p.x + dx * k, p.y + 0.9, p.z + dz * k, SOLID_MASK);
    };
    const dx = v.x * dt, dz = v.z * dt;
    if (open(dx, dz)) { p.x += dx; p.z += dz; } else if (open(dx, 0)) { p.x += dx; v.z = 0; } else if (open(0, dz)) { p.z += dz; v.x = 0; } else v.x = v.z = 0;
    const k = Math.exp(-dt * 4.5);
    v.x *= k; v.z *= k;
    if (Math.hypot(v.x, v.z) < 0.15) v.x = v.z = 0;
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
    this.burstLeft = this.flanking = 0;
    this.unhand();
    this.crouched = false;
    if (this.awareness < 0.6) { this.awareness = 0.6; Object.assign(this.lastSeen, g.pos); }
    if (this.state !== 'attack' && this.state !== 'chase') this.set('alert');
    if (best >= 0) { const q = ctx.nav.point(best); this.go({ x: q[0], y: q[1], z: q[2] }, ctx); }
  }

  private set(state: AIState): void {
    // Quem circula não tem posto para onde voltar.
    if (state === 'return' && this.def.roams) state = 'patrol';
    if (this.state === state || this.state === 'dead') return;
    this.state = state;
    this.dug = false;
    this.stateTime = 0;
    this.path.length = 0;
    this.repath = 0;
    this.wait = 0;
  }

  /** Som ou aviso de aliado. */
  hear(p: P3, ctx: AIContext, from: TargetView): void {
    if (!this.alive || this.orders?.focus || this.state === 'attack' || this.state === 'chase') return;
    if (!this.focus.seen) this.focus = this.contact(from);
    else if (this.focus.who !== from) return;
    Object.assign(this.lastSeen, p);
    this.awareness = Math.max(this.awareness, 0.6);
    // Com estratégia, parte do grupo segura o ângulo por mais tempo, enquanto os outros vão conferir.
    if (this.state !== 'alert') { this.set('alert'); this.wait = this.doctrine && ctx.rng.next() < 0.5 ? ctx.rng.range(2.5, 5) : ctx.rng.range(0.25, 0.7); }
  }

  onDamaged(by: TargetView): void {
    const c = this.contact(by);
    if (this.state !== 'attack' || !this.focus.seen) this.focus = c;
    Object.assign(c.at, by.pos);
    c.awareness = 1;
    this.sinceHit = 0;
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
    this.sinceHit += dt;
    if (this.def.roams && this.sinceHit > 5 && this.health < this.def.health * 0.6) this.health += dt * 9;
    this.firing = Math.max(0, this.firing - dt);
    this.reel = Math.max(0, this.reel - dt * 0.75);
    if (this.stunned > 0) {
      this.slide(dt, ctx);
      this.stunned = Math.max(0, this.stunned - dt);
      this.path.length = 0;
      this.walk(dt, ctx);
      this.sync(dt);
      return;
    }
    this.fleeing = Math.max(0, this.fleeing - dt);
    if (this.lobbing) this.lob(dt, this.lobbing, ctx);
    this.thinkIn -= dt;
    if (this.thinkIn <= 0) {
      let near = Infinity;
      for (const t of ctx.targets) if (t.team !== this.team && t.alive) near = Math.min(near, Math.hypot(t.pos.x - this.pos.x, t.pos.z - this.pos.z));
      const step = near < 30 || this.state === 'attack' ? THINK_NEAR : THINK_FAR;
      this.thinkIn += step;
      if (this.thinkIn < 0) this.thinkIn = 0;
      this.perceive(step, ctx);
      const t = this.focus.who, d = t ? Math.hypot(t.pos.x - this.pos.x, t.pos.z - this.pos.z) : Infinity;
      const g = this.fleeing > 0 ? null : ctx.threat(this);
      if (g) this.flee(g, ctx);
      if (this.fleeing <= 0) this.decide(step, d, ctx);
    }
    if (this.state === 'attack' && this.fleeing <= 0 && !this.lobbing) this.shoot(dt, ctx);
    this.walk(dt, ctx);
    this.sync(dt);
  }

  private get engaged(): boolean { return this.state === 'attack' || this.state === 'chase'; }

  private perceive(dt: number, ctx: AIContext): void {
    for (const [id, c] of this.contacts) if (!c.who!.alive) this.contacts.delete(id);
    if (this.focus.who && !this.focus.who.alive) {
      this.focus = nobody(this.focus.at);
      this.burstLeft = 0;
      if (this.state !== 'patrol') this.set('return');
    }
    for (const t of ctx.targets) if (t.team !== this.team && t.alive) this.look(dt, t, ctx);
    this.choose(ctx);
    // Quem não vê o adversário sabe dele pelo rádio de quem vê.
    const { who, seen, awareness } = this.focus;
    if (this.doctrine && who && !seen && awareness >= 1 && this.squad(ctx).some((o) => o.focus.seen && o.focus.who === who)) Object.assign(this.focus.at, who.pos);
  }

  /** Fica com o adversário à vista mais próximo, sem trocar por diferença pequena. */
  private choose(ctx: AIContext): void {
    if (this.contacts.size < 2) return;
    const squad = this.doctrine ? this.squad(ctx) : [];
    let best: Contact | null = null, top = Infinity;
    for (const c of this.contacts.values()) {
      if (!c.seen || (c !== this.focus && this.engaged && c.awareness < 1)) continue;
      const s = Math.hypot(c.at.x - this.pos.x, c.at.z - this.pos.z) - (c === this.focus ? 6 : 0) + (c.awareness < 1 ? 10 : 0)
        // Fogo concentrado: dois atirando no mesmo derrubam mais rápido.
        - 4 * Math.min(2, squad.reduce((n, o) => n + (o.focus.who === c.who ? 1 : 0), 0));
      if (s < top) { top = s; best = c; }
    }
    if (!best || best === this.focus) return;
    this.focus = best;
    this.burstLeft = 0;
    this.reactIn = Math.max(this.reactIn, 0.25);
  }

  private look(dt: number, t: TargetView, ctx: AIContext): void {
    const c = this.contact(t), d = Math.hypot(t.pos.x - this.pos.x, t.pos.z - this.pos.z), engaged = this.engaged;
    c.seen = false;
    if (d < this.def.sightRange) {
      const half = ((engaged ? 100 : this.def.sightHalfAngle) * Math.PI) / 180;
      const to = Math.atan2(-(t.pos.x - this.pos.x), -(t.pos.z - this.pos.z));
      let a = to - this.yaw;
      a = Math.atan2(Math.sin(a), Math.cos(a));
      if (Math.abs(a) < half || d < (t.crouched ? SENSE_CROUCHED : SENSE)) {
        const e = this.eyeY;
        c.seen = (ctx.phys.clear(this.pos.x, e, this.pos.z, t.pos.x, t.eyeY, t.pos.z, SIGHT_MASK) || ctx.phys.clear(this.pos.x, e, this.pos.z, t.pos.x, t.pos.y + 0.75, t.pos.z, SIGHT_MASK))
          && !ctx.grenades.blocksSight({ x: this.pos.x, y: e, z: this.pos.z }, { x: t.pos.x, y: t.eyeY, z: t.pos.z });
      }
    }
    if (c.seen) {
      c.lostFor = 0;
      Object.assign(c.at, t.pos);
      const near = 1 - Math.min(1, d / this.def.sightRange);
      const rate = ((0.55 + near * 3.2) * (t.crouched ? 0.6 : 1)) / ctx.level.difficulty.reaction;
      if (c.awareness < 1) {
        c.awareness = Math.min(1, c.awareness + rate * dt);
        if (c.awareness >= 1 && (c === this.focus || !engaged)) { this.focus = c; this.spot(t, ctx); }
      }
    } else {
      c.lostFor += dt;
      if (this.state === 'patrol' || this.state === 'return' || c !== this.focus) c.awareness = Math.max(0, c.awareness - dt * 0.35);
    }
    // Reforços recebem a posição do jogador por rádio de tempos em tempos.
    if (this.hunter && c === this.focus && c.lostFor > 4) { c.lostFor = 0.5; Object.assign(c.at, t.pos); c.awareness = 1; if (this.state !== 'attack' && this.state !== 'chase') this.set('chase'); }
  }

  /** O objetivo vem antes deste adversário. */
  private ignores(d: number): boolean { return this.orders !== null && d > this.orders.far && this.sinceHit > 1.2; }

  private spot(t: TargetView, ctx: AIContext): void {
    if (this.ignores(Math.hypot(t.pos.x - this.pos.x, t.pos.z - this.pos.z))) return;
    // Quem esperava parado, de arma apontada, reage antes.
    const ready = (this.orders?.look && this.state === 'patrol' && this.speed < 0.3) || this.holdsAngle(t) ? 0.4 : 1;
    this.reactIn = this.def.reaction * ctx.level.difficulty.reaction * ctx.rng.range(0.8, 1.25) * ready;
    this.warmup = ready;
    this.set('attack');
    ctx.emit({ type: 'enemySpotted', id: this.id, p: { ...this.pos } });
    const radio = this.doctrine?.radio ?? 15;
    for (const o of ctx.others) if (o !== this && o.team === this.team && Math.hypot(o.pos.x - this.pos.x, o.pos.z - this.pos.z) < radio && Math.abs(o.pos.y - this.pos.y) < 5) o.hear(t.pos, ctx, t);
  }

  /** Com estratégia: já esperava alguém dali, parado e com a arma apontada para lá. */
  private holdsAngle(t: TargetView): boolean {
    const a = Math.atan2(-(t.pos.x - this.pos.x), -(t.pos.z - this.pos.z)) - this.yaw;
    return this.doctrine !== null && (this.speed < 0.6 || this.orders?.assault === true) && Math.abs(Math.atan2(Math.sin(a), Math.cos(a))) < 0.35;
  }

  private decide(dt: number, d: number, ctx: AIContext): void {
    const pass = this.ignores(d);
    if (this.doctrine && this.strategy(dt, d, this.doctrine, ctx)) return;
    if (pass && this.engaged) { this.burstLeft = 0; this.set('patrol'); }
    if (!pass && this.seesTarget && this.awareness >= 1 && this.state !== 'attack') {
      this.reactIn = Math.max(this.reactIn, 0.18);
      this.set('attack');
    }
    this.coverIn -= dt;
    if (this.def.roams && this.state === 'attack' && this.coverIn <= 0 && this.health < this.def.health * 0.4 && this.hide(ctx)) return;
    this.repath -= dt;
    if (this.orders?.focus && !this.seesTarget && (this.state === 'search' || (this.state === 'chase' && (this.orders.stay || this.stateTime > 1.5)))) this.set('return');
    switch (this.state) {
      case 'patrol': {
        if (this.def.roams) { this.roam(dt, ctx); break; }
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
        if (this.def.roams && this.arrived() && this.health < this.def.health * 0.5) this.crouched = true;
        if (this.wait <= 0) this.set(this.def.holdsPosition ? 'search' : 'chase');
        break;
      case 'chase':
        if (this.def.holdsPosition && !this.hunter) { if (this.focus.lostFor > 5) this.set('search'); break; }
        if (this.repath <= 0) { this.go(this.lastSeen, ctx); this.repath = 0.8; }
        if (this.stateTime > 0.4 && this.arrived() && !this.seesTarget) { this.set('search'); this.searchLeft = this.def.roams ? 1 : 3; }
        if (!this.path.length && this.stateTime > 3 && !this.hunter) this.set('return');
        break;
      case 'attack': {
        if (!this.seesTarget && this.focus.lostFor > (this.def.holdsPosition ? 3.5 : this.doctrine?.suppress ?? 1.3)) { this.set('chase'); break; }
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

  /** Vai de ponto em ponto; destino que demora demais é trocado. */
  private roam(dt: number, ctx: AIContext): void {
    this.crouched = this.hides(ctx);
    if (this.orders?.hold) { this.path.length = 0; return; }
    if (!this.arrived()) { this.roamLeft -= dt; if (this.roamLeft <= 0) this.path.length = 0; return; }
    this.wait -= dt;
    if (this.wait > 0) return;
    const p = ctx.goal(this), [a, b] = this.def.linger ?? [0.2, 1];
    if (p) this.go(p, ctx);
    this.wait = this.orders ? 0.3 : ctx.rng.range(a, b);
    this.roamLeft = 30;
  }

  /** Escondido no posto agora; cada um espia no seu tempo. */
  private hides(ctx: AIContext): boolean {
    const o = this.orders;
    if (!o?.hide || o.hold || !this.arrived() || this.speed > 0.3 || this.def.kind === 'heavy') return false;
    // Aliado ao lado trocando tiro: a emboscada acabou, todos levantam.
    if (this.squad(ctx).some((p) => p.state === 'attack' && Math.hypot(p.pos.x - this.pos.x, p.pos.z - this.pos.z) < RALLY)) return false;
    return o.hide === 'low' || (ctx.time + this.id * 1.7) % PEEK_EVERY > PEEK;
  }

  /** Ferido, corre para o ponto próximo que ninguém à vista enxerga e espera um pouco. */
  private hide(ctx: AIContext): boolean {
    this.coverIn = 3;
    const seen = [...this.contacts.values()].filter((c) => c.seen);
    let best: Point | null = null, top = Infinity;
    for (let i = 0; i < 12; i++) {
      const p = this.randomNear(this.pos, 11, ctx);
      if (!p || seen.some((c) => ctx.phys.clear(c.at.x, c.who!.eyeY, c.at.z, p.x, p.y + 1.2, p.z, SIGHT_MASK))) continue;
      const d = Math.hypot(p.x - this.pos.x, p.z - this.pos.z);
      if (d < top) { top = d; best = p; }
    }
    if (!best) return false;
    this.set('alert');
    this.go(best, ctx);
    const len = this.pathLength();
    // Com estratégia, abrigo longe não serve: atravessar o campo de costas é pior que seguir lutando.
    if (!len || len > (this.doctrine ? DASH : 16)) { this.path.length = 0; this.set('attack'); return false; }
    this.coverIn = 10;
    this.crouched = false;
    this.burstLeft = 0;
    this.fleeing = len / this.def.runSpeed + 0.4;
    this.wait = ctx.rng.range(2, 4.5);
    return true;
  }

  /** Aliados de pé por perto. */
  private squad(ctx: AIContext): Enemy[] {
    return ctx.others.filter((o) => o !== this && o.team === this.team && o.alive && Math.hypot(o.pos.x - this.pos.x, o.pos.z - this.pos.z) < SQUAD);
  }

  /** Decisões de quem luta em equipe; verdadeiro quando elas já ocuparam este instante. */
  private strategy(dt: number, d: number, k: Doctrine, ctx: AIContext): boolean {
    this.nadeIn -= dt;
    this.flankIn -= dt;
    if (this.flanking > 0) {
      this.flanking -= dt;
      const surprise = this.seesTarget && this.awareness >= 1 && d < AMBUSH;
      if (!surprise && this.sinceHit > 0.4 && !this.arrived() && this.flanking > 0) return true;
      this.flanking = 0;
      this.repath = 0;
    }
    if (!this.lobbing && this.nadeIn <= 0) {
      this.nadeIn = NADE_EVERY;
      const lob = this.orders?.hold ? undefined : [...(this.orders?.lobs ?? []), ...this.ideas(d, ctx)].find((l) => this.fits(l, ctx));
      if (lob) { this.lobbing = { ...lob, at: { ...lob.at }, t: 0 }; this.burstLeft = 0; }
    }
    if (!this.engaged) return false;
    const squad = this.squad(ctx).filter((o) => o.engaged);
    if (this.state === 'attack' && this.coverIn <= 0 && this.health < this.def.health * k.caution) {
      const facing = [...this.contacts.values()].filter((c) => c.seen && c.awareness >= 1).length;
      if (facing > 1 + squad.length && this.hide(ctx)) return true;
    }
    return this.outflank(k, squad, ctx);
  }

  /** Parte do grupo larga a frente e dá a volta, fora da linha de tiro de quem segura o adversário. */
  private outflank(k: Doctrine, squad: readonly Enemy[], ctx: AIContext): boolean {
    const t = this.focus.who, front = squad.filter((o) => o.focus.who === t && o.flanking <= 0);
    if (!t || this.orders || this.lobbing || this.flankIn > 0 || this.def.kind !== 'scout' || this.awareness < 1) return false;
    // Quem está na mira não vira as costas; e a volta só vale com alguém segurando o adversário.
    if (this.seesTarget || !front.some((o) => o.focus.seen)) return false;
    this.flankIn = ctx.rng.range(1, 2);
    if (squad.filter((o) => o.flanking > 0).length + 1 > (squad.length + 1) * k.flank) return false;
    const mid = { x: 0, y: this.pos.y, z: 0 }, at = this.lastSeen;
    for (const o of front) { mid.x += o.pos.x / front.length; mid.z += o.pos.z / front.length; }
    const p = flankSpot(ctx.nav, ctx.phys, ctx.rng, this.pos, { pos: at, eyeY: at.y + 1.55 }, mid, Math.max(6, Math.min(12, this.def.preferred[1] * 0.7)));
    if (!p) return false;
    this.set('chase');
    this.go(p, ctx, frontLine(ctx.nav, { ...at }, mid));
    const len = this.pathLength();
    this.flankIn = ctx.rng.range(8, 14);
    // Volta longa demais: quando chegasse, a briga já teria acabado.
    if (len < 4 || len > 45) { this.path.length = 0; return false; }
    this.crouched = this.dug = false;
    this.burstLeft = 0;
    this.flanking = len / this.def.runSpeed + 2;
    return true;
  }

  /** Vai para a melhor posição de tiro por perto e confere se ela serve de trincheira. */
  private takeCover(t: TargetView, ctx: AIContext): void {
    const others = [...this.contacts.values()].filter((c) => c !== this.focus && c.awareness >= 1 && c.lostFor < 4).map((c) => ({ pos: c.at, eyeY: c.at.y + 1.55 }));
    const p = fightingSpot(ctx.nav, ctx.phys, ctx.rng, { me: this.pos, target: { pos: t.pos, eyeY: t.eyeY }, others, mates: this.squad(ctx).filter((o) => o.focus.who === t).map((o) => o.pos), preferred: this.def.preferred, reach: this.orders?.stay ? 2.5 : 7 });
    this.crouched = false;
    if (p && Math.hypot(p.x - this.pos.x, p.z - this.pos.z) > 0.7) { this.dug = false; this.go(p, ctx); return; }
    this.dug = this.def.kind !== 'heavy' && !ctx.phys.clear(this.pos.x, this.eyeY - 0.45, this.pos.z, t.pos.x, t.eyeY, t.pos.z, SIGHT_MASK);
  }

  /** Vale atirar às cegas: ele acabou de sumir e nada barra a bala logo na saída. */
  private suppresses(ctx: AIContext): boolean {
    const { lostFor, awareness, at } = this.focus;
    if (!this.doctrine || awareness < 1 || lostFor > this.doctrine.suppress) return false;
    const m = this.muzzle(), k = 0.7;
    return ctx.phys.clear(m.x, m.y, m.z, m.x + (at.x - m.x) * k, m.y + (at.y + 1.18 - m.y) * k, m.z + (at.z - m.z) * k, SIGHT_MASK);
  }

  /** Granadas que esta briga pede, da mais útil à menos. */
  private ideas(d: number, ctx: AIContext): Lob[] {
    const { who, seen, lostFor, awareness, at } = this.focus, out: Lob[] = [];
    if (!who || awareness < 1 || who.safe) return out;
    const known = [...this.contacts.values()].filter((c) => c.awareness >= 1 && c.lostFor < 3);
    const pair = known.find((c) => c.who !== who && Math.hypot(c.at.x - at.x, c.at.z - at.z) < 5);
    if (pair) out.push({ id: 'frag', at: { x: (at.x + pair.at.x) / 2, y: at.y, z: (at.z + pair.at.z) / 2 } });
    // Com alguém na mira, trocar a arma pela granada é entregar a briga: só a fumaça, para sair dela.
    if (known.some((c) => c.seen)) out.length = 0;
    // Atrás da cobertura: a explosiva o tira de lá, a luz cobre a entrada.
    if (!seen && lostFor > 0.4 && lostFor < 5) out.push({ id: 'frag', at }, { id: 'flash', at });
    if (known.filter((c) => c.seen).length > 1 + this.squad(ctx).filter((o) => o.engaged).length && d > 9) out.push({ id: 'smoke', at: { x: this.pos.x + (at.x - this.pos.x) * 0.4, y: this.pos.y, z: this.pos.z + (at.z - this.pos.z) * 0.4 } });
    return out;
  }

  /** Tem a granada, alcança o lugar, ninguém já cuidou dele e nenhum aliado se machuca. */
  private fits({ id, at }: Lob, ctx: AIContext): boolean {
    if (this.nades[id] <= 0) return false;
    const near = (p: P3, r: number): boolean => Math.hypot(p.x - at.x, p.z - at.z) < r, squad = this.squad(ctx);
    if (near(this.pos, id === 'frag' ? DANGER_CLOSE : 4) || !near(this.pos, 22)) return false;
    if (id === 'frag' && ctx.targets.some((t) => t.team === this.team && t.alive && near(t.pos, DANGER_CLOSE))) return false;
    if (id === 'flash' && ctx.friendly) return false;
    if (ctx.grenades.live.some((g) => near(g.pos, 6)) || (id === 'smoke' && ctx.grenades.clouds.some((c) => near(c.at, 5))) || squad.some((o) => o.lobbing && near(o.lobbing.at, 6))) return false;
    return this.aimLob({ id, at }, ctx) !== null;
  }
  private hand(at: P3): P3 {
    const yaw = Math.atan2(-(at.x - this.pos.x), -(at.z - this.pos.z)), s = Math.sin(yaw), c = Math.cos(yaw);
    return { x: this.pos.x - s * 0.3 + c * 0.16, y: this.eyeY - 0.06, z: this.pos.z - c * 0.3 - s * 0.16 };
  }
  /** O arremesso cai um pouco antes do alvo: a granada ainda rola. */
  private aimLob({ id, at }: Lob, ctx: AIContext): P3 | null {
    const from = this.hand(at), d = Math.hypot(at.x - from.x, at.z - from.z) || 1, k = Math.max(0.5, 1 - 1.2 / d);
    return arc(ctx.phys, from, { x: from.x + (at.x - from.x) * k, y: at.y + 0.1, z: from.z + (at.z - from.z) * k }, id === 'smoke' ? 2.5 : 1.45);
  }
  /** Arma o braço, solta e volta à arma. */
  private lob(dt: number, l: Lob & { t: number }, ctx: AIContext): void {
    const was = l.t;
    l.t += dt;
    this.gear = { ...NO_GEAR, nade: l.id, armed: l.t < WINDUP - RELEASE_TIME, thrown: l.t >= WINDUP };
    if (was < WINDUP && l.t >= WINDUP) {
      // Andou enquanto armava o braço: confere o arco de novo.
      const v = this.aimLob(l, ctx);
      if (!v) { this.unhand(); return; }
      this.nades[l.id]--;
      this.nadeIn = ctx.rng.range(3, 6);
      ctx.toss(this, l.id, this.hand(l.at), v);
    }
    if (l.t >= FOLLOW) this.unhand();
  }
  private unhand(): void { if (this.lobbing) { this.lobbing = null; this.gear = NO_GEAR; } }

  /** Alguém do mesmo time entre a arma e o alvo. */
  private blocked(t: TargetView, ctx: AIContext): boolean {
    const dx = t.pos.x - this.pos.x, dz = t.pos.z - this.pos.z, l = Math.hypot(dx, dz) || 1;
    for (const o of ctx.targets) {
      if (o === this || o.team !== this.team || !o.alive) continue;
      const ox = o.pos.x - this.pos.x, oz = o.pos.z - this.pos.z, k = (ox * dx + oz * dz) / l;
      // Com fogo amigo a bala que erra também conta: a folga cresce com a distância e vai além do alvo.
      if (k > 0.3 && k < l + (ctx.friendly ? 6 : 0) && Math.abs(ox * dz - oz * dx) / l < (ctx.friendly ? 0.6 + k * 0.05 : 0.4) && Math.abs(o.pos.y - this.pos.y) < 1.2) return true;
    }
    return false;
  }

  /** Escolhe posição durante o tiroteio: avança, recua ou troca de lado. */
  private maneuver(dt: number, d: number, ctx: AIContext): void {
    const [near, far] = this.def.preferred, t = this.focus.who;
    if (!t) return;
    this.strafeIn -= dt;
    if (this.strafeIn > 0 || (this.def.holdsPosition && d > near * 0.5)) return;
    this.strafeIn = ctx.rng.range(1.1, 2.6);
    if (this.doctrine) { this.takeCover(t, ctx); return; }
    const dx = (this.lastSeen.x - this.pos.x) / (d || 1), dz = (this.lastSeen.z - this.pos.z) / (d || 1);
    let along = 0;
    if (d > far) along = Math.min(6, d - far + 2);
    else if (d < near) along = -3;
    else if (ctx.rng.next() < this.def.aggression * 0.5) along = 2.5;
    const stay = this.orders?.stay === true;
    if (stay) along = Math.min(0, along);
    const side = stay ? ctx.rng.range(-1.5, 1.5) : this.def.strafes || along === 0 ? ctx.rng.range(1.6, 4) * (ctx.rng.next() < 0.5 ? -1 : 1) : 0;
    this.crouched = this.def.kind !== 'heavy' && ctx.rng.next() < 0.22;
    const p = { x: this.pos.x + dx * along - dz * side, y: this.pos.y, z: this.pos.z + dz * along + dx * side };
    const n = ctx.nav.nearest(p.x, p.y, p.z, 1.5);
    if (n < 0) return;
    const q = ctx.nav.point(n);
    // Prefere pontos que mantenham linha de tiro.
    if (ctx.phys.clear(q[0], q[1] + this.def.headY, q[2], t.pos.x, t.eyeY, t.pos.z, SIGHT_MASK) || along > 0) this.go({ x: q[0], y: q[1], z: q[2] }, ctx);
  }

  private shoot(dt: number, ctx: AIContext): void {
    const t = this.focus.who;
    this.reactIn -= dt;
    if (this.seesTarget) this.warmup = Math.max(0, this.warmup - dt * 0.7);
    if (this.reactIn > 0 || !t?.alive || t.safe) return;
    this.nextShot -= dt;
    // Entrincheirado, abaixa entre as rajadas e levanta para a próxima.
    if (this.dug) this.crouched = this.burstLeft <= 0 && this.nextShot > 0.3;
    if (this.nextShot > 0) return;
    if (ctx.friendly && this.burstLeft > 0 && this.blocked(t, ctx)) this.burstLeft = 0;
    if (this.burstLeft <= 0) {
      if (!(this.seesTarget || this.suppresses(ctx)) || !ctx.requestToken(this.id)) { this.nextShot = 0.25; return; }
      if (this.def.roams && this.blocked(t, ctx)) { this.nextShot = 0.2; if (this.arrived()) this.strafeIn = 0; return; }
      this.burstLeft = ctx.rng.int(this.def.burst[0], this.def.burst[1]);
    }
    // Sem ver o adversário, atira onde ele sumiu.
    const blind = this.doctrine !== null && !this.seesTarget, spot = blind ? this.lastSeen : t.pos;
    const from = this.muzzle();
    const aimY = spot.y + (t.crouched && !blind ? 0.72 : 1.18);
    let dx = spot.x - from.x, dy = aimY - from.y, dz = spot.z - from.z;
    const d = Math.hypot(dx, dy, dz) || 1;
    dx /= d; dy /= d; dz /= d;
    const moving = blind ? 5 : Math.hypot(t.vel.x, t.vel.z);
    const err = ((this.def.aimError / ctx.level.difficulty.accuracy) * (1 + this.warmup * 1.6 + moving * 0.16 + (this.speed > 1 ? 0.5 : 0)) * Math.PI) / 180;
    // Desvio em dois eixos perpendiculares à linha de tiro.
    const h = Math.hypot(dx, dz) || 1;
    const rx = -dz / h, rz = dx / h;
    const ex = ctx.rng.gauss() * err * 0.62, ey = ctx.rng.gauss() * err * 0.62;
    dx += rx * ex - (dx / h) * dy * ey; dz += rz * ex - (dz / h) * dy * ey; dy += h * ey;
    const l = Math.hypot(dx, dy, dz);
    dx /= l; dy /= l; dz /= l;
    const max = this.def.sightRange * 1.6;
    const got = ctx.shoot(from, { x: dx, y: dy, z: dz }, max, this.team === 0 ? PLAYER_SHOT_MASK : ENEMY_SHOT_MASK, hit, this);
    const dist = got ? hit.dist : max;
    const to = { x: from.x + dx * dist, y: from.y + dy * dist, z: from.z + dz * dist };
    const { kind, enemyId, head } = hit.tag, struck = got && (kind === 'player' || kind === 'enemy'), n = { x: hit.nx, y: hit.ny, z: hit.nz }, surface = hit.tag.surface;
    const dir = { x: dx, y: dy, z: dz }, stop = ctx.deflect(from, dir, dist, this);
    ctx.emit({ type: 'enemyShot', id: this.id, from, to: stop ?? to, hit: struck || stop !== null });
    if (stop === null && struck) ctx.hurt(enemyId, this.def.damage * (d > 25 && this.def.kind !== 'marksman' ? 0.7 : 1) * (kind === 'enemy' && head ? HEAD_BONUS : 1), head, from, to, dir, this);
    else if (stop === null && got) ctx.emit({ type: 'impact', p: to, n, surface, byPlayer: false });
    ctx.heard(this);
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

  private go(p: P3, ctx: AIContext, avoid?: Pick<ReadonlySet<number>, 'has'>): void {
    this.path = ctx.nav.findPath(this.pos, p, avoid);
    this.pathI = 1;
  }
  private pathLength(): number {
    let len = 0;
    for (let i = 1; i < this.path.length; i++) len += Math.hypot(this.path[i]!.x - this.path[i - 1]!.x, this.path[i]!.z - this.path[i - 1]!.z);
    return len;
  }
  private arrived(): boolean { return this.pathI >= this.path.length; }

  private walk(dt: number, ctx: AIContext): void {
    const wp = this.path[this.pathI];
    const flee = this.fleeing > 0;
    const run = this.state === 'chase' || (this.state === 'attack' && !this.crouched) || (this.state === 'patrol' && this.orders?.run === true);
    const max = flee ? this.def.runSpeed * 1.1 : this.state === 'attack' ? this.def.runSpeed * 0.62 : run ? this.def.runSpeed : this.state === 'search' ? this.def.walkSpeed * 1.4 : this.def.walkSpeed;
    let dx = 0, dz = 0, want = 0;
    if (wp) {
      dx = wp.x - this.pos.x; dz = wp.z - this.pos.z;
      const d = Math.hypot(dx, dz);
      const next = this.path[this.pathI + 1];
      // Antes da quina já mira o próximo trecho, se der para cortar caminho em linha reta.
      if (d < 0.18 || (next && d < 0.8 && this.speed > 1 && ctx.nav.free(this.pos, next))) { this.pathI++; dx = this.dirX; dz = this.dirZ; want = max; } else { dx /= d; dz /= d; want = max; if (this.state !== 'attack') this.crouched = false; }
    }
    // Espera a porta abrir antes de passar.
    if (want > 0 && ctx.waits(this.pos, dx, dz)) want = 0;
    if (want > 0) {
      // Troca de rumo leva tempo e custa velocidade, tanto mais quanto mais rápido se corre.
      const along = this.speed > 0.4 ? dx * this.dirX + dz * this.dirZ : 1;
      want *= 0.4 + 0.6 * Math.max(0, along);
      const k = this.speed > 0.4 ? 1 - Math.exp(-dt * 11) : 1;
      this.dirX += (dx - this.dirX) * k; this.dirZ += (dz - this.dirZ) * k;
      const l = Math.hypot(this.dirX, this.dirZ) || 1;
      this.dirX /= l; this.dirZ /= l;
    }
    // Arranca em cerca de meio segundo e freia um pouco mais rápido.
    this.speed = want > this.speed ? Math.min(want, this.speed + dt * 9) : Math.max(want, this.speed - dt * 14);
    // Rotação: encara o jogador em combate, senão a direção do passo.
    let face = this.yaw;
    if (this.stunned > 0) face = this.yaw;
    else if (this.lobbing) face = Math.atan2(-(this.lobbing.at.x - this.pos.x), -(this.lobbing.at.z - this.pos.z));
    else if (flee && want > 0) face = Math.atan2(-dx, -dz);
    else if (this.state === 'attack' || this.state === 'alert' || (this.def.holdsPosition && this.state === 'chase')) face = Math.atan2(-(this.lastSeen.x - this.pos.x), -(this.lastSeen.z - this.pos.z));
    else if (want > 0) face = Math.atan2(-dx, -dz);
    else if (this.state === 'patrol' && this.orders?.look) face = Math.atan2(-(this.orders.look.x - this.pos.x), -(this.orders.look.z - this.pos.z));
    else if (this.state === 'search') face = this.yaw + Math.sin(this.stateTime * 1.4) * 0.03;
    let a = face - this.yaw;
    a = Math.atan2(Math.sin(a), Math.cos(a));
    // O giro acelera e freia: começa macio e assenta sem tranco.
    const spin = Math.max(-9, Math.min(9, a * (this.state === 'attack' ? 12 : 8))), jerk = dt * 70;
    this.turn += Math.max(-jerk, Math.min(jerk, spin - this.turn));
    this.yaw += this.turn * dt;
    const flat = Math.hypot(this.lastSeen.x - this.pos.x, this.lastSeen.z - this.pos.z);
    const pitch = this.stunned > 0 ? -0.55 : this.state === 'attack' && !flee ? Math.atan2(this.lastSeen.y + 1.2 - (this.eyeY - 0.17), Math.max(1, flat)) : 0;
    this.aimPitch += (pitch - this.aimPitch) * Math.min(1, dt * 8);

    if (want > 0 && wp) {
      const step = this.speed * dt;
      const d = Math.hypot(wp.x - this.pos.x, wp.z - this.pos.z);
      const sx = this.pos.x + this.dirX * step, sz = this.pos.z + this.dirZ * step;
      // Curva aberta onde há piso; no aperto, direto ao ponto.
      if (d > step + 0.3 && ctx.nav.walkable(sx, this.pos.y, sz)) { this.pos.x = sx; this.pos.z = sz; }
      else {
        const k = Math.min(1, step / d), t = Math.min(1, dt * 18);
        this.pos.x += (wp.x - this.pos.x) * k;
        this.pos.z += (wp.z - this.pos.z) * k;
        if (d > 0.05) { this.dirX += ((wp.x - this.pos.x) / d - this.dirX) * t; this.dirZ += ((wp.z - this.pos.z) / d - this.dirZ) * t; }
      }
      this.stepDist += step;
      if (this.stepDist > (this.speed > 3 ? 2.3 : 1.5)) { this.stepDist = 0; ctx.emit({ type: 'footstep', player: false, p: { ...this.pos }, surface: 'concrete', loud: this.def.kind === 'heavy' ? 1 : this.speed > 3 ? 0.7 : 0.35 }); }
      this.avoid(dt, ctx);
    } else if (this.speed > 0.05) {
      // Sem destino, ainda dá os últimos passos em vez de travar no lugar.
      const x = this.pos.x + this.dirX * this.speed * dt, z = this.pos.z + this.dirZ * this.speed * dt;
      if (ctx.nav.walkable(x, this.pos.y, z) && !ctx.waits(this.pos, this.dirX, this.dirZ)) { this.pos.x = x; this.pos.z = z; } else this.speed = 0;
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

  /** Cópia de rede: a IA roda no servidor e aqui só chega o resultado. `aware` é quanto ele percebeu deste jogador. */
  mirror(o: { x: number; y: number; z: number; yaw: number; pitch: number; vx: number; vz: number; state: AIState; crouched: boolean; reel: number; seen: boolean; aware: number; held: WeaponId; gear: Gear }): void {
    this.pos.x = o.x; this.pos.y = o.y; this.pos.z = o.z;
    this.yaw = o.yaw; this.aimPitch = o.pitch; this.state = o.state; this.crouched = o.crouched; this.reel = o.reel; this.held = o.held; this.gear = o.gear;
    this.focus.who = VIEWER; this.focus.seen = o.seen; this.focus.awareness = o.aware;
    this.sync();
    this.vel.x = o.vx; this.vel.z = o.vz;
  }
  /** Entre dois avisos do servidor, segue na última velocidade conhecida. */
  coast(dt: number): void {
    const { x, z } = this.vel;
    this.pos.x += x * dt; this.pos.z += z * dt;
    this.firing = Math.max(0, this.firing - dt);
    this.sync();
    this.vel.x = x; this.vel.z = z;
  }

  /** Velocidade do giro, em rad/s. */
  private turn = 0;
  private readonly t = { x: 0, y: 0, z: 0 };
  private readonly last = { x: 0, z: 0 };
  private sync(dt = 0): void {
    this.vel.x = dt ? (this.pos.x - this.last.x) / dt : 0; this.vel.z = dt ? (this.pos.z - this.last.z) / dt : 0;
    this.last.x = this.pos.x; this.last.z = this.pos.z;
    this.t.x = this.pos.x; this.t.y = this.pos.y - (this.crouched ? 0.45 : 0); this.t.z = this.pos.z;
    this.body.setTranslation(this.t, false);
  }

  get levelIndex(): number { return this.level.index; }
}
