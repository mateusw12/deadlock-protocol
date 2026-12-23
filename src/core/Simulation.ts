import { applyDamage, damageAtDistance } from '../combat/damage';
import { blastDamage, exposure, facing, flashStrength, GrenadeSystem, launch, SELF_BLAST, stunSeconds, type GrenadeSignal, type ThrowKind } from '../combat/grenades';
import { isBehind, type Swing } from '../combat/melee';
import { GUARD_BLAST, ricochet, shieldHit } from '../combat/shield';
import { blastDir, BOMB_BLAST, dazeSeconds, FRAG_BLAST, shockStrength, shoveSpeed, staggerSeconds, throwSpeed, type Blast } from '../combat/shock';
import type { GrenadeId } from '../data/grenades';
import type { GunId, WeaponId } from '../data/weapons';
import type { EnemyDef } from '../data/enemies';
import { Enemy, PLAYER_ID, type AIContext, type TargetView, type Team } from '../enemies/Enemy';
import { NavGrid } from '../enemies/nav';
import { ObjectiveTracker } from '../levels/objectives';
import type { EnemySpawn, LevelDef } from '../levels/types';
import type { MatchConfig } from '../match/config';
import { FreeShop } from '../match/FreeShop';
import { SOLO, type Crew } from '../match/Scoreboard';
import { scatter } from '../match/spawns';
import { TeamMatch, type MatchState } from '../match/TeamMatch';
import type { Outfit } from '../match/bomb/arsenal';
import { BombPlay } from '../match/bomb/BombPlay';
import type { BombConfig } from '../match/bomb/config';
import { Player, type Loadout } from '../player/Player';
import { Fixtures } from '../world/Fixtures';
import type { P3, PlayerInput, SimEvent } from './events';
import { ENEMY_SHOT_MASK, G, newHit, PhysicsWorld, PLAYER_SHOT_MASK, SOLID_MASK } from './physics';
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
export interface Author { who: TargetView; weapon: WeaponId | GrenadeId | 'bomb' }
/** A bomba do ponto não é de ninguém e fere os dois times. */
const BOMB_ID = -100;
const BOMB: Author = { who: { id: BOMB_ID, team: 1, pos: { x: 0, y: 0, z: 0 }, vel: { x: 0, y: 0, z: 0 }, eyeY: 0, crouched: false, alive: false, safe: false }, weapon: 'bomb' };

type Me = TargetView & { eyeY: number; crouched: boolean; alive: boolean; safe: boolean };
/** Uma pessoa na partida e o que só interessa a ela. */
export interface Human {
  readonly crew: number;
  readonly player: Player;
  /** Ela como alvo e como autora. */
  readonly me: Me;
  kills: number;
  /** Terminal ao alcance e progresso (0–1) da interação. */
  nearTerminal: string | null;
  /** Aviso da porta ou esteira ao alcance. */
  nearUse: string | null;
  interact: number;
  emptyFor: number;
  /** Só na partida livre. */
  readonly shop: FreeShop | null;
  readonly emit: (e: SimEvent) => void;
}
/** Partida em rede: quem joga além do primeiro e com o quê. */
export interface NetCrew { crew: readonly Crew[]; loadouts: readonly Loadout[]; /** No aparelho de quem joga: a posição dela na lista do servidor. */ index?: number }

/** Regras de uma partida, sem render, áudio ou DOM. Roda igual no navegador e nos testes em Node. */
export class Simulation {
  readonly phys: PhysicsWorld;
  readonly nav: NavGrid;
  /** Sozinho, só a primeira posição existe. */
  readonly humans: Human[] = [];
  readonly enemies: Enemy[] = [];
  readonly grenades: GrenadeSystem;
  readonly fixtures: Fixtures<Author>;
  readonly objectives: ObjectiveTracker;
  readonly rng: Rng;
  readonly pickupsTaken: boolean[];
  /** Instante em que cada item recolhido volta. */
  private readonly restockAt: number[];
  /** Só na Partida Livre. */
  match: MatchState | null = null;
  private readonly rules: TeamMatch | null = null;
  /** Só no modo com bomba. */
  readonly bomb: BombPlay | null = null;
  status: SimStatus = 'running';
  time = 0;
  bounty = 0;
  private events: SimEvent[] = [];
  private spare: SimEvent[] = [];
  /** De quem é cada evento da fila; -1 é de todos, e -2 para baixo, de todos menos aquela pessoa, que já o viu. */
  private owners: number[] = [];
  private spareOwners: number[] = [];
  /** Quem lançou cada granada no ar. */
  private readonly throwers = new Map<number, TargetView>();
  private readonly shooters = new Map<number, number>();
  private readonly hit = newHit();
  private readonly ctx: AIContext;
  private readonly targets: TargetView[];
  private readonly walkers: Player[];
  protected readonly emit = (e: SimEvent, crew = -1): void => { this.events.push(e); this.owners.push(crew); };

  constructor(readonly level: LevelDef, loadout: Loadout, private readonly seed = 1, mode?: MatchConfig | BombConfig, private readonly net?: NetCrew) {
    this.rng = new Rng(seed);
    this.phys = new PhysicsWorld(level);
    this.nav = new NavGrid(this.phys, level);
    this.fixtures = new Fixtures(this.phys, level, this.rng, this.emit);
    const crew = net?.crew ?? SOLO;
    crew.forEach((c, i) => {
      const id = PLAYER_ID - i, p = new Player(this.phys, level, net?.loadouts[i] ?? loadout, c.team, id);
      const me: Me = { id, team: c.team, pos: p.pos, vel: p.vel, eyeY: p.eyeY, crouched: false, alive: true, safe: false };
      this.humans.push({ crew: i, player: p, me, kills: 0, nearTerminal: null, nearUse: null, interact: 0, emptyFor: 0, shop: net || (mode && !('mode' in mode)) ? new FreeShop(p) : null, emit: (e) => this.emit(e, i) });
    });
    this.grenades = new GrenadeSystem(this.phys, level);
    this.pickupsTaken = level.pickups.map(() => false);
    this.restockAt = level.pickups.map(() => 0);
    const p = this.player;
    this.targets = this.humans.map((h) => h.me);
    this.walkers = this.humans.map((h) => h.player);
    this.ctx = {
      phys: this.phys, nav: this.nav, rng: this.rng, level, time: 0, others: this.enemies, grenades: this.grenades, emit: this.emit,
      targets: this.targets,
      hurt: (id, a, head, from, at, dir, by) => {
        const author = { who: by, weapon: by.def.weapon };
        const h = this.human(id);
        if (h) this.hurtPlayer(h, a, from, at, dir, author); else this.hurtEnemy(id, a, head, at, dir, false, author);
      },
      heard: (by) => { by.safe = false; this.noise(by); },
      goal: (e) => this.mode?.goal(e) ?? null,
      shoot: (from, dir, max, filter, out, by) => this.fixtures.shot(from, dir, max, this.friendly ? (filter | (by.team === 0 ? G.ALLY | G.PLAYER : G.ENEMY | G.RIVAL)) >>> 0 : filter, out, by.def.damage, { who: by, weapon: by.def.weapon }, by.body),
      waits: (at, dx, dz) => this.fixtures.waits(at, dx, dz),
      deflect: (from, dir, max, by) => this.deflect(from, dir, max, by),
      requestToken: (id) => this.mode !== null || this.token(id),
      friendly: false,
      // Granada do próprio time não fere: não há por que correr dela.
      threat: (e) => this.grenades.threat({ x: e.pos.x, y: e.eyeY, z: e.pos.z }, (g) => this.harms(this.throwers.get(g.uid) ?? this.me, e.team)),
      toss: (by, id, from, v) => {
        const g = this.grenades.throw(id, { x: by.pos.x, y: by.eyeY, z: by.pos.z }, from, v);
        by.safe = false;
        this.throwers.set(g.uid, by);
        this.bomb?.spend(by.id, id);
        this.emit({ type: 'grenadeThrow', id, uid: g.uid, how: 'long', from: { ...from } });
      },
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
        level, nav: this.nav, phys: this.phys, rng: this.rng, me: this.me, people: this.humans.map((h) => h.me), targets: this.targets, emit: this.emit,
        spawn: (s: EnemySpawn, team: Team, def: EnemyDef) => this.spawnBot(s, team, def),
        revive: (at: P3, yaw: number, i = 0) => { const h = this.humans[i]!; h.player.respawn(at, yaw); this.sync(h); },
        finish: () => { this.status = 'over'; },
        equip: (o: Outfit) => p.equip(o, this.emit),
        explode: (at: P3) => {
          const p = { x: at.x, y: at.y + 0.6, z: at.z };
          this.blast(p, BOMB, BOMB_BLAST);
          this.noise(this.me, Infinity, p, BURST_LOUD);
        },
        bench: () => { p.health = 0; p.fall(); this.targets.length = 0; this.sync(this.humans[0]!); },
      };
      if ('mode' in mode) this.bomb = new BombPlay(mode, world); else this.match = this.rules = new TeamMatch(mode, world, crew);
    }
    this.phys.step();
  }

  /** Quem joga neste aparelho; em rede, o servidor trata todos por `humans`. */
  get player(): Player { return this.humans[0]!.player; }
  private get me(): Me { return this.humans[0]!.me; }
  get kills(): number { return this.humans[0]!.kills; }
  get nearTerminal(): string | null { return this.humans[0]!.nearTerminal; }
  get nearUse(): string | null { return this.humans[0]!.nearUse; }
  get interact(): number { return this.humans[0]!.interact; }
  /** Pessoas têm número negativo; bots, o índice em `enemies`. */
  private human(id: number): Human | undefined { return id < 0 ? this.humans[PLAYER_ID - id] : undefined; }

  /** Partida em times, também a que roda no servidor. */
  get teams(): boolean { return this.match !== null || this.bomb !== null; }
  /** Regra da partida em times que roda aqui; em rede, só o servidor a tem. */
  private get mode(): TeamMatch | BombPlay | null { return this.rules ?? this.bomb; }
  private get friendly(): boolean { return this.mode?.config.friendlyFire ?? false; }
  /** Quem ataca pode ferir alguém deste time. */
  private harms(by: TargetView, team: Team): boolean { return by.id === BOMB_ID || by.team !== team || this.friendly; }
  /** O que barra o tiro e a faca de uma pessoa. */
  private aimMask(h: Human): number {
    const mate = h.me.team === 0 ? G.ALLY | G.PLAYER : G.ENEMY | G.RIVAL, base = h.me.team === 0 ? PLAYER_SHOT_MASK : ENEMY_SHOT_MASK;
    return this.friendly ? (base | mate) >>> 0 : base;
  }
  /** Em rede cada disparo tem sorteio próprio: quem atira o repete no aparelho dele e vê o tiro no lugar certo sem esperar a resposta. */
  private dice(h: Human): Rng { return this.net ? new Rng((this.seed ^ Math.imul((this.net.index ?? h.crew) + 1, 0x9e3779b1)) + h.player.shots * 7919) : this.rng; }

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

  protected sync(h: Human): void {
    const p = h.player, t = h.me;
    t.eyeY = p.eyeY; t.crouched = p.crouched; t.alive = p.alive;
  }

  private token(id: number): boolean {
    for (const [k, until] of this.shooters) if (until < this.time) this.shooters.delete(k);
    if (!this.shooters.has(id) && this.shooters.size >= MAX_SHOOTERS) return false;
    this.shooters.set(id, this.time + 0.9);
    return true;
  }

  /** Avança um passo fixo, com a entrada de cada pessoa na ordem de `humans`. */
  step(...inputs: PlayerInput[]): void {
    if (this.status !== 'running') return;
    const dt = FIXED_DT;
    this.time += dt;
    // Quem planta ou desarma não anda nem atira.
    const acts = this.bomb ? inputs.map((q) => this.bomb!.limit(q)) : inputs;
    this.humans.forEach((h, i) => {
      const input = acts[i]!;
      this.trade(h, input);
      if (h.player.alive) { h.player.update(dt, input, h.emit); this.attack(h, dt, input); }
      // Consumidos também por quem está caído: o clique não espera o renascimento.
      input.fireTap = input.aimTap = false;
      inputs[i]!.fireTap = inputs[i]!.aimTap = false;
    });
    for (const s of this.grenades.update(dt)) this.signal(s);
    for (const b of this.fixtures.update(dt, this.walkers, this.enemies, this.grenades.live)) {
      this.emit({ type: 'grenadeBurst', id: 'frag', uid: -1, p: b.p, n: { x: 0, y: 0, z: 0 } });
      this.blast(b.p, b.by);
      this.noise(b.by.who, Infinity, b.p, BURST_LOUD);
    }
    if (this.match) this.restock();
    this.humans.forEach((h, i) => {
      const p = h.player, input = acts[i]!;
      if (p.alive) { this.pickups(h); this.terminals(h, dt, input); this.fixtures.use(p.pos, p.yaw, input.interact && h.nearTerminal === null, i); this.emergencyAmmo(h, dt); }
      h.nearUse = p.alive && h.nearTerminal === null ? this.fixtures.prompt(p.pos, p.yaw) : null;
      this.sync(h);
    });
    this.ctx.time = this.time;
    this.ctx.friendly = this.friendly;
    for (const e of this.enemies) e.update(dt, this.ctx);
    this.phys.step();
    this.objectives.update(dt);
    if (this.rules) this.rules.update(dt, inputs);
    else if (this.bomb) this.bomb.update(dt, inputs[0]!);
    else if (!this.player.alive) { this.status = 'lost'; this.emit({ type: 'playerDeath' }); } else if (this.objectives.won) this.status = 'won';
  }

  /** Entrega os eventos acumulados e esvazia a fila. O array é reutilizado: consuma antes do próximo passo. */
  drain(): readonly SimEvent[] {
    const out = this.events;
    this.events = this.spare;
    this.events.length = 0;
    this.spare = out;
    const from = this.owners;
    this.owners = this.spareOwners;
    this.owners.length = 0;
    this.spareOwners = from;
    return out;
  }
  /** De quem é o evento `i` da última entrega; vale o combinado em `owners`. */
  ownerOf(i: number): number { return this.spareOwners[i] ?? -1; }

  protected attack(h: Human, dt: number, input: PlayerInput): void {
    const p = h.player, ready = p.switching <= 0, slash = (input.fire || input.fireTap) && !p.guarding;
    if (p.guarding) p.weapon.forget(); else if (input.fireTap && !p.holding) p.weapon.press();
    // Clique dado no fim do saque fica guardado.
    if (!p.alive || (!ready && (p.holding || !p.weapon.def.melee))) return;
    if (p.holding) { this.toss(h, dt, input); return; }
    // Com escudo, o botão direito é dele; levantado, a outra mão espera.
    if (!p.weapon.def.melee) { this.fire(h, input.fire && !p.guarding); return; }
    const { start, land } = p.melee.update(dt, slash, (input.aim || input.aimTap) && !p.shield, ready);
    if (start) { const a = p.melee.def[start.kind]; h.emit({ type: 'swing', kind: start.kind, side: start.side, seconds: a.interval, windup: a.windup }); }
    if (land) this.strike(h, land);
  }

  /** Puxa o pino, segura e solta a granada da mão. */
  private toss(h: Human, dt: number, input: PlayerInput): void {
    const p = h.player, { pin, release, done } = p.hand.update(dt, input.fire || input.fireTap, input.aim || input.aimTap);
    if (pin) h.emit({ type: 'grenadePin', id: p.belt.selected });
    const id = release && p.belt.take();
    if (release && id) {
      this.bomb?.rules.use(0, id);
      this.lob(h, id, release);
    }
    if (done) p.stow(h.emit);
  }
  protected lob(h: Human, id: GrenadeId, how: ThrowKind): void {
    const p = h.player, { p: at, v } = launch(p, how), g = this.grenades.throw(id, { x: p.pos.x, y: p.eyeY, z: p.pos.z }, at, v);
    this.throwers.set(g.uid, h.me);
    h.emit({ type: 'grenadeThrow', id, uid: g.uid, how });
  }

  private signal(s: GrenadeSignal): void {
    const me = this.throwers.get(s.uid) ?? this.me;
    this.emit(s);
    if (s.type === 'grenadeBounce') { this.noise(me, BOUNCE_NOISE, s.p); return; }
    this.throwers.delete(s.uid);
    if (s.id === 'frag') this.blast(s.p, { who: me, weapon: 'frag' });
    else if (s.id === 'flash') this.flash(s.p, me);
    this.noise(me, s.id === 'smoke' ? SMOKE_NOISE : Infinity, s.p, s.id === 'smoke' ? 1 : BURST_LOUD);
  }

  private blast(at: P3, by: Author = { who: this.me, weapon: 'frag' }, b: Blast = FRAG_BLAST): void {
    this.fixtures.blast(at, by);
    for (const e of this.enemies) {
      // Sem fogo amigo, o time de quem detonou não se fere.
      if (!e.alive || e.safe || !this.harms(by.who, e.team)) continue;
      const { near, shown } = exposure(this.phys, at, e.body3), dmg = blastDamage(near, b) * shown;
      // Parede inteira na frente: nem estilhaço nem sopro.
      if (!shown) continue;
      const c = { x: e.pos.x, y: e.pos.y + e.def.height * 0.55, z: e.pos.z }, dir = blastDir(at, c), bulk = e.def.kind === 'heavy' ? 0.7 : 1;
      if (dmg > 0) this.hurtEnemy(e.id, dmg, false, c, dir, false, by, throwSpeed(near, b) * bulk);
      const s = e.alive ? shockStrength(near, shown, b) : 0, seconds = staggerSeconds(s), v = shoveSpeed(s) * bulk;
      if (seconds > 0) { e.shove(dir.x * v, dir.z * v, seconds); this.emit({ type: 'enemyStunned', id: e.id, seconds }); }
    }
    for (const h of this.humans) if (h.player.alive) this.blastPlayer(h, at, by, b);
  }

  /** Dano, empurrão e atordoamento. Atrás de parede sobra só o abalo. */
  private blastPlayer(h: Human, at: P3, by: Author, b: Blast): void {
    const p = h.player, { near, shown } = exposure(this.phys, at, p), own = blastDamage(near, b) * shown * (by.who === h.me ? SELF_BLAST : 1);
    const covered = p.guarding && facing(p.yaw, 0, p.pos, { x: at.x, y: p.pos.y, z: at.z }) > 0.35;
    const c = { x: p.pos.x, y: p.pos.y + p.height * 0.55, z: p.pos.z };
    if (own > 0) this.hurtPlayer(h, own * (covered ? GUARD_BLAST : 1), at, undefined, blastDir(at, c), by, throwSpeed(near, b));
    if (!p.alive || !this.open(h, by.who)) return;
    const dist = shown ? near : Math.hypot(c.x - at.x, c.y - at.y, c.z - at.z);
    const strength = shockStrength(dist, shown, b) * (covered ? 0.6 : 1), dir = blastDir(at, c), v = shown ? shoveSpeed(strength) : 0;
    if (dazeSeconds(strength) <= 0) return;
    if (v > 0) p.shove(dir.x * v, dir.y * v, dir.z * v);
    h.emit({ type: 'shocked', strength, from: { ...at } });
  }

  /** Clarão: quem tem linha limpa e está olhando sofre mais; de costas quase não sente. */
  private flash(at: P3, by: TargetView = this.me): void {
    const seen = (yaw: number, pitch: number, eye: P3): number => (this.grenades.sees(eye, at) ? flashStrength(Math.hypot(at.x - eye.x, at.y - eye.y, at.z - eye.z), facing(yaw, pitch, eye, at)) : 0);
    for (const e of this.enemies) {
      const seconds = e.alive && this.harms(by, e.team) ? stunSeconds(seen(e.yaw, 0, { x: e.pos.x, y: e.eyeY, z: e.pos.z })) : 0;
      if (seconds > 0) { e.stun(seconds); this.emit({ type: 'enemyStunned', id: e.id, seconds }); }
    }
    for (const { player: p, me, emit } of this.humans) {
      const strength = p.alive && (me === by || this.harms(by, me.team)) ? seen(p.yaw, p.pitch, { x: p.pos.x, y: p.eyeY, z: p.pos.z }) : 0;
      if (strength > 0) emit({ type: 'flashed', strength });
    }
  }

  /** Eixos da mira, já com o recuo: frente, direita e cima. */
  private axes(p: Player): { f: P3; r: P3; u: P3 } {
    const yaw = p.yaw + p.kickYaw, pitch = p.pitch + p.kickPitch;
    const cy = Math.cos(yaw), sy = Math.sin(yaw), cp = Math.cos(pitch), sp = Math.sin(pitch);
    return { f: { x: -sy * cp, y: sp, z: -cy * cp }, r: { x: cy, y: 0, z: -sy }, u: { x: sy * sp, y: cp, z: cy * sp } };
  }

  /** A lâmina passa: parede no caminho protege, e inimigo na mira tem prioridade sobre os lados. Chamado até acertar algo ou o arco acabar. */
  private strike(hu: Human, s: Swing): void {
    const p = hu.player, a = p.melee.def[s.kind], { f, r, u } = this.axes(p), h = this.hit, author = { who: hu.me, weapon: p.weapon.def.id };
    const k = Math.tan((a.arc * Math.PI) / 180);
    let wall: Extract<SimEvent, { type: 'impact' }> | null = null;
    for (const [sx, sy] of SWEEP) {
      let dx = f.x + (r.x * sx + u.x * sy) * k, dy = f.y + u.y * sy * k, dz = f.z + (r.z * sx + u.z * sy) * k;
      const l = Math.hypot(dx, dy, dz);
      dx /= l; dy /= l; dz /= l;
      if (!this.phys.raycast(p.pos.x, p.eyeY, p.pos.z, dx, dy, dz, a.reach, this.aimMask(hu), h, true, p.body)) continue;
      const at = { x: p.pos.x + dx * h.dist, y: p.eyeY + dy * h.dist, z: p.pos.z + dz * h.dist };
      const e = h.tag.kind === 'enemy' ? this.enemies[h.tag.enemyId] : undefined;
      if (e?.alive) {
        const back = isBehind(p.pos.x, p.pos.z, e.pos.x, e.pos.z, e.yaw);
        this.hurtEnemy(e.id, s.damage * (back ? a.back : 1), false, at, f, true, author);
        this.noise(hu.me, BLADE_NOISE);
        p.melee.spend();
        return;
      }
      const rival = h.tag.kind === 'player' ? this.human(h.tag.enemyId) : undefined;
      if (rival) {
        const { pos, yaw } = rival.player;
        this.hurtPlayer(rival, s.damage * (isBehind(p.pos.x, p.pos.z, pos.x, pos.z, yaw) ? a.back : 1), p.pos, undefined, f, author, 1.2, at);
        this.noise(hu.me, BLADE_NOISE);
        p.melee.spend();
        return;
      }
      if (sx === 0 && sy === 0) this.fixtures.stab(at, f, h.tag, author);
      if (sx === 0 && sy === 0) wall = { type: 'impact', p: at, n: { x: h.nx, y: h.ny, z: h.nz }, surface: h.tag.surface, byPlayer: true, blade: true };
    }
    if (!wall) return;
    p.melee.spend();
    this.emit(wall, -2 - hu.crew);
    this.noise(hu.me, BLADE_NOISE);
  }

  /** Avisa os adversários próximos de quem fez o barulho. Sem alcance, vale a audição de cada um. */
  private noise(by: TargetView, range = Infinity, p: P3 = by.pos, loud = 1): void {
    for (const e of this.enemies) if (e.alive && e.team !== by.team && Math.hypot(e.pos.x - p.x, e.pos.z - p.z) < Math.min(range, e.def.hearing * loud)) e.hear(p, this.ctx, by);
  }

  private fire(hu: Human, pull: boolean): void {
    const p = hu.player, rng = this.dice(hu), author: Author = { who: hu.me, weapon: p.weapon.def.id };
    const w = p.weapon;
    const spread = (p.spread * Math.PI) / 180;
    const loading = w.reloading > 0, res = w.trigger(pull);
    if (loading && w.reloading <= 0) hu.emit({ type: 'reloadEnd', cut: true });
    if (res === 'dry' || res === 'spin') hu.emit({ type: res });
    if (res !== 'fire') return;
    p.shots++;
    hu.me.safe = false;
    const { f, r, u } = this.axes(p), eye = { x: p.pos.x, y: p.eyeY, z: p.pos.z };
    const dirs: P3[] = [], ends: P3[] = [];
    const total = new Map<number, { dmg: number; head: boolean; p: P3 }>();
    let landed = false;
    for (let i = 0; i < w.def.pellets; i++) {
      const a = rng.range(0, Math.PI * 2), k = Math.tan(spread) * Math.sqrt(rng.next());
      const rx = Math.cos(a) * k, ry = Math.sin(a) * k;
      let dx = f.x + r.x * rx + u.x * ry, dy = f.y + u.y * ry, dz = f.z + r.z * rx + u.z * ry;
      const l = Math.hypot(dx, dy, dz);
      dx /= l; dy /= l; dz /= l;
      const dir = { x: dx, y: dy, z: dz }, max = w.def.rangeMax * 1.5, got = this.fixtures.shot(eye, dir, max, this.aimMask(hu), this.hit, w.def.damage, author, p.body);
      const h = this.hit, reach = got ? h.dist : max, at = { x: eye.x + dx * reach, y: eye.y + dy * reach, z: eye.z + dz * reach };
      // O escudo de um adversário para a bala; o raio que o procura reusa `hit`.
      const tag = h.tag, n = { x: h.nx, y: h.ny, z: h.nz }, stop = this.net ? this.deflect(eye, dir, reach, hu.me) : null;
      dirs.push(dir); ends.push(stop ?? at);
      if (!got || stop) continue;
      if (tag.kind === 'enemy' || tag.kind === 'player') {
        const rival = this.human(tag.enemyId);
        if ((rival?.me ?? this.enemies[tag.enemyId])?.team !== hu.me.team) landed = true;
        // Na cabeça de uma pessoa o bônus entra em `hurtPlayer`, que também conta o capacete.
        const acc = total.get(tag.enemyId) ?? { dmg: 0, head: false, p: at }, head = rival ? rival.player.isHead(at) : tag.head;
        acc.dmg += damageAtDistance(w.def, reach) * (tag.head ? w.def.headshot : 1);
        acc.head ||= head;
        total.set(tag.enemyId, acc);
      } else this.emit({ type: 'impact', p: at, n, surface: tag.surface, byPlayer: true }, -2 - hu.crew);
    }
    if (landed) p.hits++;
    hu.emit({ type: 'playerShot', weapon: w.def.id as GunId, dirs, ends });
    p.addKick(w.def.recoil * rng.range(0.85, 1.15), w.def.recoilSide * rng.range(-1, 1));
    for (const [id, d] of total) {
      const rival = this.human(id);
      if (rival) this.hurtPlayer(rival, d.dmg, p.pos, d.p, dirs[0]!, author, 0, d.p, d.head); else this.hurtEnemy(id, d.dmg, d.head, d.p, dirs[0]!, false, author);
    }
    this.noise(hu.me);
  }

  /** `thrown`: velocidade do arremesso quando a causa é explosão. */
  hurtEnemy(id: number, amount: number, head: boolean, at: P3, dir: P3, blade = false, by: Author = { who: this.me, weapon: this.player.weapon.def.id }, thrown = 0): void {
    const e = this.enemies[id];
    if (!e?.alive || e.safe || !this.harms(by.who, e.team)) return;
    const armored = e.armor > 0, stealth = blade && e.awareness < 1;
    const res = applyDamage(e, amount);
    this.emit({ type: 'enemyHit', id, p: at, head, killed: res.killed, armored, blade, dir, dealt: res.dealt, by: by.who.id });
    // Bala de aliado dói, mas não vira briga.
    if (!res.killed) { if (e.team !== by.who.team && by.who.id !== BOMB_ID) e.onDamaged(by.who); return; }
    e.die(this.phys);
    this.mode?.fell(e, by, head);
    const mine = this.reward(by.who, e.team, id);
    const bounty = mine && !this.mode ? e.def.bounty + (stealth ? STEALTH_BONUS : 0) : 0;
    this.bounty += bounty;
    this.emit({ type: 'enemyDeath', id, p: { ...e.pos }, dir, bounty, stealth, head, by: by.who.id, power: thrown || (blade ? 1.2 : Math.min(4.5, Math.max(1.5, amount / 24))), blast: thrown > 0 });
  }

  /** Compra pedida pela tela ou vinda da rede. */
  private trade({ shop, player, emit }: Human, input: PlayerInput): void {
    if (!shop) return;
    input.buy ||= shop.take();
    if (input.buy && shop.buy(input.buy, emit) === null) emit({ type: 'denied', ...player.arms });
    input.buy = 0;
  }

  /** Pessoa que derruba um adversário soma o abate e recolhe munição dele. */
  private reward(by: TargetView, fallen: Team, victim: number): boolean {
    const h = this.human(by.id);
    if (h && by.id !== victim) h.shop?.kill(h.me.team === fallen);
    if (!h || h.me.team === fallen) return false;
    h.kills++;
    for (const w of h.player.slots) w?.addReserve(0.08);
    return true;
  }

  /** Esta pessoa pode ser ferida por quem ataca. */
  private open(h: Human, by: TargetView): boolean { return !h.me.safe && (by === h.me || this.harms(by, h.me.team)); }

  /** `at` é o ponto do corpo atingido por tiro; explosão não tem. `mark` é onde os outros veem o acerto. */
  private hurtPlayer(h: Human, amount: number, from: P3, at: P3 | undefined, dir: P3, by: Author, thrown = 0, mark = at, head = at !== undefined && h.player.isHead(at)): void {
    const p = h.player;
    if (!p.alive || !this.open(h, by.who)) return;
    const armored = p.armor > 0, was = p.health;
    h.emit({ type: 'playerHit', amount: p.damage(amount, head), from: { ...from } });
    // Os outros aparelhos veem o corpo desta pessoa reagir como o de qualquer personagem.
    const spot = mark ?? { x: p.pos.x, y: p.pos.y + p.height * 0.55, z: p.pos.z }, id = h.me.id, blade = thrown === 1.2;
    if (this.net) this.emit({ type: 'enemyHit', id, p: { ...spot }, head, killed: !p.alive, armored, blade, dir, dealt: was - p.health, by: by.who.id });
    if (p.alive || !this.mode) return;
    if (this.net) this.emit({ type: 'enemyDeath', id, p: { ...p.pos }, dir, bounty: 0, stealth: false, head, by: by.who.id, power: thrown || Math.min(4.5, Math.max(1.5, amount / 24)), blast: thrown > 1.2 });
    p.fall();
    this.sync(h);
    h.emit({ type: 'playerDeath' });
    this.mode.fell(h.me, by, head);
    this.reward(by.who, h.me.team, h.me.id);
  }

  /** Tiro contra o escudo de alguém que ele pode ferir: devolve onde parou, ou nulo se passou por fora. */
  private deflect(from: P3, dir: P3, max: number, by: TargetView): P3 | null {
    for (const h of this.humans) {
      const { player: p, me } = h, s = p.shield && p.alive && me !== by && this.harms(by, me.team) ? shieldHit(p, from, dir, max) : null;
      if (s) return this.ricochet(h, from, dir, s);
    }
    return null;
  }
  private ricochet(hu: Human, from: P3, dir: P3, s: NonNullable<ReturnType<typeof shieldHit>>): P3 {
    const p = hu.player;
    const j = (): number => this.rng.range(-1, 1), r = ricochet(dir, s.n, j(), j(), j()), h = this.hit;
    const hit = this.phys.raycast(s.p.x, s.p.y, s.p.z, r.x, r.y, r.z, RICOCHET_RANGE, SOLID_MASK, h), d = hit ? h.dist : RICOCHET_RANGE;
    const to = { x: s.p.x + r.x * d, y: s.p.y + r.y * d, z: s.p.z + r.z * d };
    hu.emit({ type: 'shieldHit', p: s.p, to, from, u: s.u, v: s.v, raised: p.guarding });
    if (hit) this.emit({ type: 'impact', p: to, n: { x: h.nx, y: h.ny, z: h.nz }, surface: h.tag.surface, byPlayer: false });
    return s.p;
  }

  /** Pessoa que saiu da partida em rede: o corpo cai e não volta. */
  dismiss(i: number): void {
    const h = this.humans[i]!, p = h.player;
    if (p.alive) {
      this.emit({ type: 'enemyDeath', id: h.me.id, p: { ...p.pos }, dir: { x: 0, y: 0, z: 1 }, bounty: 0, stealth: false, head: false, by: h.me.id, power: 0, blast: false });
      p.health = 0;
      p.fall();
      this.sync(h);
    }
    this.rules?.retire(i);
  }

  private restock(): void {
    this.pickupsTaken.forEach((taken, i) => {
      if (!taken || this.time < this.restockAt[i]!) return;
      this.pickupsTaken[i] = false;
      this.emit({ type: 'restock', index: i });
    });
  }

  private pickups(h: Human): void {
    const p = h.player;
    this.level.pickups.forEach((k, i) => {
      if (this.pickupsTaken[i] || Math.hypot(k.p[0] - p.pos.x, k.p[2] - p.pos.z) > PICKUP_RANGE || Math.abs(k.p[1] - p.pos.y) > 1.2) return;
      let used = false;
      if (k.kind === 'ammo') for (const w of p.slots) used = (w?.addReserve(0.5) ?? false) || used;
      else if (k.kind === 'health' && p.health < p.loadout.stats.maxHealth) { p.health = Math.min(p.loadout.stats.maxHealth, p.health + 50); used = true; }
      else if (k.kind === 'armor' && p.armor < p.maxArmor) { p.armor = Math.min(p.maxArmor, p.armor + 50); used = true; }
      if (!used) return;
      this.pickupsTaken[i] = true;
      this.restockAt[i] = this.time + RESTOCK;
      h.emit({ type: 'pickup', kind: k.kind, index: i });
    });
  }

  /** Sem nenhuma munição, a pistola recebe um pente de emergência: a fase nunca fica sem saída. */
  private emergencyAmmo(h: Human, dt: number): void {
    const p = h.player;
    h.emptyFor = p.slots.every((w) => !w || w.ammo + w.reserve === 0) ? h.emptyFor + dt : 0;
    if (h.emptyFor < 3) return;
    h.emptyFor = 0;
    const w = p.slots[1]!;
    w.reserve = w.capacity;
    h.emit({ type: 'pickup', kind: 'ammo', index: -1 });
  }

  private terminals(h: Human, dt: number, input: PlayerInput): void {
    const p = h.player.pos;
    h.nearTerminal = null;
    for (const id of this.objectives.activeTerminals()) {
      const t = this.level.terminals.find((q) => q.id === id);
      if (!t || Math.hypot(t.p[0] - p.x, t.p[2] - p.z) > INTERACT_RANGE || Math.abs(t.p[1] - p.y) > 1.5) continue;
      h.nearTerminal = id;
      if (input.interact) {
        h.interact = Math.min(1, h.interact + dt / t.holdSeconds);
        if (h.interact >= 1) { this.objectives.useTerminal(id); h.interact = 0; h.nearTerminal = null; }
      } else h.interact = Math.max(0, h.interact - dt * 2);
      return;
    }
    h.interact = 0;
  }

  get accuracy(): number { return this.player.shots ? this.player.hits / this.player.shots : 0; }
  dispose(): void { for (const h of this.humans) h.player.dispose(); this.phys.dispose(); }
}
