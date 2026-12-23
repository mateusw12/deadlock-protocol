import type RapierNs from '@dimforge/rapier3d-compat';
import { Quaternion } from 'three';
import type { P3, SimEvent } from '../core/events';
import { collisionGroups, G, mask, NAV_MASK, RAPIER, type PhysicsWorld, type RayHit } from '../core/physics';
import type { Rng } from '../core/rng';
import { EXPLOSIVE, propInfo, WHEELS } from '../data/props';
import type { BeltDef, DoorDef, LevelDef, PaneDef } from '../levels/types';

const REACH = 2;
/** Radianos de uma porta escancarada. */
const WIDE = 1.66;
const LEAF = 0.05;
const BODY = 0.36;
/** Altura do pé da porta e do portão acima do piso. */
const GAP = 0.012;
const BELT_SPEED = 0.55;
const BELT_NEAR = 45;
/** Quanto o aro desce com o pneu vazio, em fração do raio. */
const DROP = 0.28;
const BLAST_REACH = 8;
const LAMP_R = 0.3;
const WALLS = mask(G.WORLD, G.GATE);

/** Quem anda pela fase, para empurrar objetos e abrir portas. */
export interface Walker { pos: P3; vel: P3; alive: boolean }

/** Porta de uma ou duas folhas, ou portão. `at` vai de 0 (fechada) a 1. */
export interface Door {
  group: number;
  kind: DoorDef['kind'];
  leaves: { def: DoorDef; body: RapierNs.RigidBody }[];
  /** Meio do vão, no piso, e a direção que atravessa a parede. */
  p: P3;
  nx: number;
  nz: number;
  width: number;
  height: number;
  open: boolean;
  at: number;
  speed: number;
  /** Lado para onde as folhas giram. */
  side: 1 | -1;
  held: number;
  /** Folha já aberta: o jogador passa por ela em vez de ficar preso; bala continua batendo. */
  soft: boolean;
}
export interface Pane { def: PaneDef; collider: RapierNs.Collider; broken: boolean }
export interface Tyre { x: number; z: number; r: number; w: number; flat: boolean; /** 0 cheio, 1 vazio. */ sag: number; speed: number; leak: number }
export interface Vehicle { prop: number; tow: Vehicle | null; tyres: Tyre[]; p: P3; ry: number; /** Altura, arfagem e rolagem atuais. */ y: number; pitch: number; roll: number; /** Entre-eixos; o baú apoia a frente no cavalo ou nos pés. */ front: number; rear: number; dirty: boolean }
interface Loose { body: RapierNs.RigidBody; prop: number; mass: number; vy: number; moving: boolean; half: number; quiet: number }
interface Bomb { prop: number; p: P3; left: number; fuse: number; by: unknown }

export type FixtureSignal<A> = { p: P3; by: A };

const q = new Quaternion();
const UP = { x: 0, y: 1, z: 0 };

/** Tudo o que reage na fase: portas, vidros, pneus, objetos soltos, tambores, luminárias e esteiras. Sem render nem DOM. */
export class Fixtures<A> {
  readonly doors: Door[] = [];
  readonly panes: Pane[] = [];
  readonly vehicles: Vehicle[] = [];
  readonly belts: { def: BeltDef; on: boolean; shift: number }[] = [];
  readonly loose = new Map<number, Loose>();
  /** Luminárias penduradas, pelo índice em `props`. */
  readonly lamps: { prop: number; p: P3; broken: boolean }[] = [];
  private readonly bombs = new Map<number, Bomb>();
  private readonly out: FixtureSignal<A>[] = [];
  private readonly gone: RapierNs.Collider[] = [];
  /** Cópia de uma partida em rede: quem decide o que abre, quebra ou explode é o servidor, por `apply` e `turn`. */
  mirror = false;
  /** Quem está com a tecla de usar apertada. */
  private readonly held = new Set<number>();

  constructor(private readonly phys: PhysicsWorld, private readonly level: LevelDef, private readonly rng: Rng, private readonly emit: (e: SimEvent) => void) {
    const f = level.fixtures, world = phys.world;
    for (const d of f.doors) {
      const body = world.createRigidBody(RAPIER.RigidBodyDesc.kinematicPositionBased());
      const lift = d.kind === 'lift', desc = RAPIER.ColliderDesc.cuboid(d.w / 2, d.h / 2, lift ? 0.04 : LEAF / 2).setTranslation(lift ? 0 : d.w / 2, d.h / 2 + GAP, 0);
      phys.tag(world.createCollider(desc.setCollisionGroups(collisionGroups(G.DOOR, 0xffff)), body), { kind: 'world', surface: d.style === 'wood' || d.style === 'office' ? 'wood' : 'metal', enemyId: -1, head: false });
      let g = this.doors.find((o) => o.group === d.group);
      if (!g) {
        const c = Math.cos(d.ry), s = Math.sin(d.ry), k = lift ? 0 : d.w / 2;
        this.doors.push((g = { group: d.group, kind: d.kind, leaves: [], p: { x: d.p[0] + c * k, y: d.p[1], z: d.p[2] - s * k }, nx: s, nz: c, width: d.w, height: d.h, open: d.open, at: d.open ? 1 : 0, speed: 0, side: 1, held: 0, soft: false }));
      } else {
        // Segunda folha: o meio do vão fica entre as duas dobradiças.
        const a = g.leaves[0]!.def;
        g.p.x = (a.p[0] + d.p[0]) / 2; g.p.z = (a.p[2] + d.p[2]) / 2; g.width += d.w;
      }
      g.leaves.push({ def: d, body });
    }
    for (const d of this.doors) this.place(d, true);
    for (const def of f.panes) {
      const c = world.createCollider(RAPIER.ColliderDesc.cuboid(def.s[0] / 2, def.s[1] / 2, def.s[2] / 2).setTranslation(...def.p).setRotation(q.setFromAxisAngle(UP, def.ry)).setCollisionGroups(collisionGroups(G.GLASS, 0xffff)));
      phys.tag(c, { kind: 'world', surface: 'glass', enemyId: -1, head: false, pane: this.panes.length });
      this.panes.push({ def, collider: c, broken: false });
    }
    for (const v of f.vehicles) {
      const p = level.props[v.prop];
      if (!p) continue;
      const wheels = WHEELS[p.id]!, tyres = wheels.map((w) => ({ x: w[0] * p.scale, z: w[1] * p.scale, r: w[2] * p.scale, w: w[3] * p.scale, flat: false, sag: 0, speed: 0, leak: 0 }));
      const zs = tyres.map((t) => t.z), mid = (Math.min(...zs) + Math.max(...zs)) / 2;
      const fronts = zs.filter((z) => z < mid), rears = zs.filter((z) => z >= mid), avg = (a: number[]): number => a.reduce((n, z) => n + z, 0) / (a.length || 1), trailer = p.id.startsWith('trailer');
      this.vehicles.push({ prop: v.prop, tow: null, tyres, p: { x: p.p[0], y: p.p[1], z: p.p[2] }, ry: p.ry, y: 0, pitch: 0, roll: 0, front: trailer ? -(propInfo(p.id).size[2] / 2 - 0.13) : avg(fronts), rear: trailer ? avg(zs) : avg(rears), dirty: false });
    }
    f.vehicles.forEach((v, i) => { if (v.tow !== null && this.vehicles[i]) this.vehicles[i]!.tow = this.vehicles[v.tow] ?? null; });
    for (const def of f.belts) this.belts.push({ def, on: true, shift: 0 });
    level.props.forEach((p, i) => {
      if (p.id === 'hanging_industrial_lamp') this.lamps.push({ prop: i, p: { x: p.p[0], y: p.p[1] + 0.3, z: p.p[2] }, broken: false });
      const body = phys.loose.get(i);
      if (body) this.loose.set(i, { body, prop: i, mass: body.mass(), vy: 0, moving: false, half: (propInfo(p.id).size[1] * p.scale) / 2, quiet: 0 });
      if (body && EXPLOSIVE.has(p.id)) this.bombs.set(i, { prop: i, p: { x: 0, y: 0, z: 0 }, left: 45, fuse: -1, by: null });
    });
    world.step();
    this.settle();
  }

  /** Peça que já nasce enterrada em outra fica presa: solta, ela seria cuspida. */
  private settle(): void {
    for (const [i, o] of this.loose) {
      const p = this.level.props[i]!, [w, h, d] = propInfo(p.id).size, k = p.scale * 0.36;
      const buried = this.phys.world.intersectionWithShape(o.body.translation(), o.body.rotation(), new RAPIER.Cuboid(w * k, h * k, d * k), undefined, NAV_MASK, undefined, o.body) !== null;
      if (!buried) continue;
      o.body.setBodyType(RAPIER.RigidBodyType.Fixed, false);
      this.loose.delete(i);
    }
  }

  // ---------------------------------------------------------------- tiros

  /** Raio de um tiro. Vidro no caminho quebra e a bala segue; o que ela atinge reage. */
  shot(o: P3, d: P3, max: number, filter: number, out: RayHit, power: number, by: A, skip?: RapierNs.RigidBody): boolean {
    let from = 0, got = false;
    for (let i = 0; i < 6 && from < max; i++) {
      got = this.phys.raycast(o.x + d.x * from, o.y + d.y * from, o.z + d.z * from, d.x, d.y, d.z, max - from, (filter | G.GLASS | G.DOOR | G.LOOSE) >>> 0, out, true, skip);
      if (!got) break;
      out.dist += from;
      if (out.tag.pane === undefined) break;
      this.shatter(out.tag.pane, { x: o.x + d.x * out.dist, y: o.y + d.y * out.dist, z: o.z + d.z * out.dist }, d);
      from = out.dist + 0.05;
      got = false;
    }
    const end = got ? out.dist : max;
    if (!this.mirror) for (const l of this.lamps) {
      const t = (l.p.x - o.x) * d.x + (l.p.y - o.y) * d.y + (l.p.z - o.z) * d.z;
      if (t < 0 || t > end || Math.hypot(o.x + d.x * t - l.p.x, o.y + d.y * t - l.p.y, o.z + d.z * t - l.p.z) > LAMP_R) continue;
      this.emit({ type: 'lamp', prop: l.prop, p: { ...l.p }, dir: { ...d }, broke: !l.broken });
      l.broken = true;
    }
    if (!got) return false;
    const at = { x: o.x + d.x * out.dist, y: o.y + d.y * out.dist, z: o.z + d.z * out.dist };
    if (out.tag.prop !== undefined) this.strike(out.tag.prop, at, d, power, by);
    else if (out.tag.kind === 'world' && !this.mirror) this.puncture(at, 0.09);
    return true;
  }

  /** Repete aqui o que aconteceu no servidor; o que já foi visto neste aparelho não se repete. */
  apply(e: SimEvent): void {
    switch (e.type) {
      case 'glass': this.shatter(e.pane, e.p, e.dir); break;
      case 'tyre': { const t = this.vehicles[e.vehicle]?.tyres[e.tyre]; if (t && !t.flat) { t.flat = true; t.speed = 0.6; this.emit(e); } break; }
      case 'lamp': { const l = this.lamps.find((q) => q.prop === e.prop); if (l) l.broken = true; this.emit(e); break; }
      case 'propGone': { const o = this.loose.get(e.prop); if (o) { this.loose.delete(e.prop); this.phys.removeBody(o.body); this.emit(e); } break; }
      case 'belt': { const b = this.belts.find((q) => Math.hypot(q.def.panel[0] - e.p.x, q.def.panel[2] - e.p.z) < 0.1); if (b) b.on = e.on; this.emit(e); break; }
    }
  }
  /** Porta na posição do servidor; diferença pequena se resolve no próprio movimento. */
  turn(i: number, open: boolean, side: 1 | -1, at: number): void {
    const d = this.doors[i];
    if (!d) return;
    d.open = open; d.side = side;
    if (Math.abs(d.at - at) > 0.2) { d.at = at; this.place(d); }
  }

  /** Golpe de faca na parede: vidro e pneu também cedem. */
  stab(at: P3, d: P3, tag: RayHit['tag'], by: A): void {
    if (tag.pane !== undefined) this.shatter(tag.pane, at, d);
    else if (tag.prop !== undefined) this.strike(tag.prop, at, d, 12, by);
    else this.puncture(at, 0.09);
  }

  private shatter(i: number, at: P3, dir: P3): void {
    const g = this.panes[i];
    if (!g || g.broken) return;
    g.broken = true;
    // Some dos raios já neste passo; a caixa sai do mundo no próximo.
    g.collider.setCollisionGroups(0);
    this.gone.push(g.collider);
    this.emit({ type: 'glass', pane: i, p: { ...at }, dir: { ...dir } });
  }

  private strike(i: number, at: P3, d: P3, power: number, by: A): void {
    const o = this.loose.get(i);
    if (!o) return;
    const k = Math.min(power * 0.3, o.mass * 4);
    o.body.applyImpulseAtPoint({ x: d.x * k, y: d.y * k + k * 0.25, z: d.z * k }, at, true);
    o.moving = true; o.quiet = 0;
    const b = this.bombs.get(i);
    if (!b || b.fuse >= 0 || this.mirror) return;
    b.left -= power;
    if (b.left <= 0) { b.fuse = 0.04; b.by = by; }
  }

  private puncture(at: P3, slack: number): void {
    for (const v of this.vehicles) {
      const dx = at.x - v.p.x, dz = at.z - v.p.z;
      if (dx * dx + dz * dz > 64) continue;
      const c = Math.cos(v.ry), s = Math.sin(v.ry), lx = dx * c - dz * s, lz = dx * s + dz * c, ly = at.y - v.p.y;
      v.tyres.forEach((t, i) => {
        if (t.flat || Math.abs(lx - t.x) > t.w / 2 + slack || Math.hypot(ly - t.r, lz - t.z) > t.r + slack) return;
        t.flat = true; t.speed = 0.6;
        this.emit({ type: 'tyre', vehicle: this.vehicles.indexOf(v), tyre: i, p: { ...at }, out: { x: Math.sign(t.x) * c, y: 0.15, z: -Math.sign(t.x) * s } });
      });
    }
  }

  // ---------------------------------------------------------------- explosões

  /** Onda de choque: empurra, estilhaça, abre portas, fura pneus e detona o que explode. */
  blast(at: P3, by: A): void {
    for (const o of this.loose.values()) {
      const p = o.body.translation(), dx = p.x - at.x, dy = p.y - at.y, dz = p.z - at.z, d = Math.hypot(dx, dy, dz);
      if (d > BLAST_REACH) continue;
      const b = this.bombs.get(o.prop);
      if (b && b.fuse < 0 && d < 4.2 && !this.mirror && this.reaches(at, p, d)) { b.fuse = this.rng.range(0.12, 0.38); b.by = by; }
      const k = o.mass * 9 * (1 - d / BLAST_REACH) ** 1.5 * Math.min(1, 14 / o.mass), l = d || 1;
      o.body.applyImpulse({ x: (dx / l) * k, y: (dy / l) * k + k * 0.55, z: (dz / l) * k }, true);
      o.body.applyTorqueImpulse({ x: this.rng.range(-1, 1) * k * 0.06, y: this.rng.range(-1, 1) * k * 0.06, z: this.rng.range(-1, 1) * k * 0.06 }, true);
      o.moving = true; o.quiet = 0;
    }
    if (this.mirror) return;
    this.panes.forEach((g, i) => {
      const [x, y, z] = g.def.p, d = Math.hypot(x - at.x, y - at.y, z - at.z);
      if (!g.broken && d < BLAST_REACH) this.shatter(i, { x, y, z }, { x: (x - at.x) / (d || 1), y: (y - at.y) / (d || 1), z: (z - at.z) / (d || 1) });
    });
    for (const d of this.doors) if (d.kind === 'swing' && !d.open && Math.hypot(d.p.x - at.x, d.p.y + 1 - at.y, d.p.z - at.z) < 5) { this.toggle(d, at); d.speed = 9; }
    this.puncture(at, 2.4);
    for (const l of this.lamps) {
      const x = l.p.x - at.x, y = l.p.y - at.y, z = l.p.z - at.z, d = Math.hypot(x, y, z);
      if (d < 12) { const near = d < 6 && !l.broken; this.emit({ type: 'lamp', prop: l.prop, p: { ...l.p }, dir: { x: (x / d) * (1 - d / 14) * 2, y: 0, z: (z / d) * (1 - d / 14) * 2 }, broke: near }); l.broken ||= near; }
    }
  }

  /** Caminho livre até a beirada do objeto. */
  private reaches(a: P3, b: P3, d: number): boolean {
    const k = Math.max(0, d - 0.5) / (d || 1);
    return this.phys.clear(a.x, a.y + 0.2, a.z, a.x + (b.x - a.x) * k, a.y + 0.2 + (b.y - a.y) * k, a.z + (b.z - a.z) * k, WALLS);
  }

  // ---------------------------------------------------------------- botão de usar

  /** O que o jogador alcança olhando para lá. */
  private target(p: P3, yaw: number): { door: Door } | { belt: Fixtures<A>['belts'][number] } | null {
    const fx = -Math.sin(yaw), fz = -Math.cos(yaw);
    let best: Door | null = null, bd = Infinity;
    for (const d of this.doors) {
      if (Math.abs(d.p.y - p.y) > 1.5) continue;
      const dx = d.p.x - p.x, dz = d.p.z - p.z, side = Math.abs(dx * d.nz - dz * d.nx), depth = Math.abs(dx * d.nx + dz * d.nz), l = Math.hypot(dx, dz);
      // Portão largo: a botoeira fica ao lado, mas vale chegar perto de qualquer ponto dele.
      if (depth > REACH || side > d.width / 2 + 0.7 || l > bd) continue;
      if (depth > 0.5 && (dx * d.nx + dz * d.nz) * (fx * d.nx + fz * d.nz) < 0.25 * depth) continue;
      best = d; bd = l;
    }
    if (best) return { door: best };
    for (const b of this.belts) {
      const dx = b.def.panel[0] - p.x, dz = b.def.panel[2] - p.z, l = Math.hypot(dx, dz);
      if (l < 1.7 && Math.abs(b.def.y - 0.885 - p.y) < 1.2 && dx * fx + dz * fz > l * 0.4) return { belt: b };
    }
    return null;
  }
  /** Aviso na tela para o que está ao alcance. */
  prompt(p: P3, yaw: number): string | null {
    const t = this.target(p, yaw);
    if (!t) return null;
    if ('belt' in t) return t.belt.on ? 'Parar a esteira' : 'Ligar a esteira';
    return t.door.kind === 'lift' ? (t.door.open ? 'Baixar o portão' : 'Levantar o portão') : t.door.open ? 'Fechar a porta' : 'Abrir a porta';
  }
  /** `down` é a tecla; só o aperto conta. */
  use(p: P3, yaw: number, down: boolean, who = 0): void {
    const press = down && !this.held.has(who) && !this.mirror;
    if (down) this.held.add(who); else this.held.delete(who);
    const t = press ? this.target(p, yaw) : null;
    if (!t) return;
    if ('belt' in t) { t.belt.on = !t.belt.on; this.emit({ type: 'belt', on: t.belt.on, p: { x: t.belt.def.panel[0], y: t.belt.def.panel[1], z: t.belt.def.panel[2] } }); } else this.toggle(t.door, p);
  }
  private toggle(d: Door, from: P3): void {
    d.open = !d.open; d.held = 0;
    // Abre para longe de quem mexe.
    if (d.open && d.at < 0.05) d.side = (from.x - d.p.x) * d.nx + (from.z - d.p.z) * d.nz > 0 ? 1 : -1;
    this.emit({ type: 'door', kind: d.kind, open: d.open, wood: d.leaves[0]!.def.style === 'wood' || d.leaves[0]!.def.style === 'office', p: { x: d.p.x, y: d.p.y + 1.1, z: d.p.z } });
  }

  /** Porta fechada no rumo de quem anda: manda abrir e diz para esperar. Quem só passa ao lado segue. */
  waits(p: P3, dx: number, dz: number): boolean {
    for (const d of this.doors) {
      if (d.at > (d.kind === 'lift' ? 0.72 : 0.45) || Math.abs(d.p.y - p.y) > 1.2) continue;
      const x = d.p.x - p.x, z = d.p.z - p.z, depth = x * d.nx + z * d.nz, go = dx * d.nx + dz * d.nz;
      if (Math.abs(depth) > 0.95 || go * Math.sign(depth) < 0.3 || Math.abs(x * d.nz - z * d.nx) > d.width / 2 + 0.1) continue;
      if (!d.open) this.toggle(d, p);
      return true;
    }
    return false;
  }

  // ---------------------------------------------------------------- passo

  /** Avança um passo. Devolve os tambores que estouraram; o array é reaproveitado. */
  update(dt: number, players: readonly Walker[], bots: readonly Walker[], grenades: readonly { pos: P3; vel: P3 }[]): readonly FixtureSignal<A>[] {
    this.out.length = 0;
    for (const c of this.gone) this.phys.world.removeCollider(c, false);
    this.gone.length = 0;
    for (const d of this.doors) this.swing(d, dt, players, bots);
    for (const v of this.vehicles) this.sag(v, dt);
    this.push(dt, players, bots);
    for (const b of this.belts) this.carry(b, dt, players);
    for (const g of grenades) if (Math.hypot(g.vel.x, g.vel.y, g.vel.z) > 3) this.panes.forEach((n, i) => { if (!n.broken && this.crosses(n.def, g.pos)) this.shatter(i, g.pos, g.vel); });
    for (const [i, b] of this.bombs) {
      if (b.fuse < 0 || (b.fuse -= dt) > 0) continue;
      this.bombs.delete(i);
      const o = this.loose.get(i)!, p = o.body.translation();
      this.loose.delete(i);
      this.phys.removeBody(o.body);
      this.emit({ type: 'propGone', prop: i });
      this.out.push({ p: { x: p.x, y: p.y, z: p.z }, by: b.by as A });
    }
    return this.out;
  }

  private crosses(d: PaneDef, p: P3): boolean {
    const x = p.x - d.p[0], z = p.z - d.p[2], c = Math.cos(d.ry), s = Math.sin(d.ry);
    return Math.abs(p.y - d.p[1]) < d.s[1] / 2 && Math.abs(x * c - z * s) < d.s[0] / 2 && Math.abs(x * s + z * c) < 0.2;
  }

  private swing(d: Door, dt: number, players: readonly Walker[], bots: readonly Walker[]): void {
    if (!this.mirror && (!d.open || (d.at < 0.3 && d.speed <= 0))) for (const b of bots) {
      if (!b.alive || Math.abs(b.pos.y - d.p.y) > 1.2) continue;
      const x = d.p.x - b.pos.x, z = d.p.z - b.pos.z, depth = x * d.nx + z * d.nz;
      if (Math.abs(depth) > (d.kind === 'lift' ? 3.2 : 1.7) || Math.abs(x * d.nz - z * d.nx) > d.width / 2 + 0.2) continue;
      // Só quem vai atravessar mexe na porta; parado em cima dela não deixa fechar.
      if (depth * (b.vel.x * d.nx + b.vel.z * d.nz) > 0.3 * Math.abs(depth) || Math.abs(depth) < 0.6) { if (!d.open) this.toggle(d, b.pos); break; }
    }
    this.soften(d, players);
    const goal = d.open ? 1 : 0;
    if (d.at === goal) { d.speed = 0; return; }
    const lift = d.kind === 'lift', top = lift ? 0.55 : 3.1, gap = Math.abs(goal - d.at);
    d.speed = Math.max(d.speed > top ? d.speed * (1 - dt * 4) : Math.min(top, d.speed + dt * (lift ? 1 : 14)), 0.05);
    const v = Math.min(d.speed, lift ? top : Math.max(0.35, gap * 7)), next = d.at + Math.sign(goal - d.at) * Math.min(gap, v * dt);
    if (!this.mirror && ((!(d.soft && d.open) && players.some((p) => this.jams(d, next, p))) || (lift && bots.some((b) => b.alive && this.jams(d, next, b))))) {
      d.speed = 0; d.held += dt;
      // Alguém no caminho da folha: gira para o outro lado; portão descendo volta a subir.
      if (d.held > 0.35) { d.held = 0; if (lift) d.open = true; else if (d.open && d.at < 0.4) d.side = d.side === 1 ? -1 : 1; }
      return;
    }
    d.at = next;
    this.place(d);
    if (next === goal) this.emit({ type: 'doorEnd', kind: d.kind, open: d.open, p: { x: d.p.x, y: d.p.y + 1, z: d.p.z } });
  }

  /** Só volta a barrar o corpo quando ele já saiu de cima da folha. */
  private soften(d: Door, players: readonly Walker[]): void {
    const soft = d.kind === 'swing' && ((d.open && d.at > 0.4) || (d.soft && players.some((w) => Math.abs(w.pos.y - d.p.y) < 1.6 && d.leaves.some(({ def }) => this.gapTo(def, d, d.at, w.pos) < BODY + LEAF))));
    if (soft === d.soft) return;
    d.soft = soft;
    for (const { body } of d.leaves) body.collider(0).setCollisionGroups(collisionGroups(G.DOOR, soft ? 0xffff & ~G.PLAYER : 0xffff));
  }

  private jams(d: Door, at: number, w: Walker): boolean {
    if (Math.abs(w.pos.y - d.p.y) > 1.6) return false;
    if (d.kind === 'lift') {
      const x = w.pos.x - d.p.x, z = w.pos.z - d.p.z;
      return at < d.at && at * d.height < 1.9 && Math.abs(x * d.nx + z * d.nz) < BODY + 0.1 && Math.abs(x * d.nz - z * d.nx) < d.width / 2;
    }
    return d.leaves.some(({ def }) => {
      const now = this.gapTo(def, d, d.at, w.pos), then = this.gapTo(def, d, at, w.pos);
      return then < BODY + LEAF && then < now;
    });
  }
  /** Distância de um ponto à folha, vista de cima. */
  private gapTo(def: DoorDef, d: Door, at: number, p: P3): number {
    const a = this.angle(def, d, at), ux = Math.cos(a), uz = -Math.sin(a), x = p.x - def.p[0], z = p.z - def.p[2], t = Math.max(0, Math.min(def.w, x * ux + z * uz));
    return Math.hypot(x - ux * t, z - uz * t);
  }
  angle(def: DoorDef, d: Door, at = d.at): number { return def.ry + at * WIDE * d.side * def.hand; }

  private place(d: Door, now = false): void {
    for (const { def, body } of d.leaves) {
      const lift = d.kind === 'lift', p = { x: def.p[0], y: def.p[1] + (lift ? d.at * (def.h - 0.1) : 0), z: def.p[2] }, r = q.setFromAxisAngle(UP, lift ? def.ry : this.angle(def, d));
      if (now) { body.setTranslation(p, false); body.setRotation(r, false); } else { body.setNextKinematicTranslation(p); body.setNextKinematicRotation(r); }
    }
  }

  /** Pneu furado esvazia em uns dois segundos e a suspensão balança até assentar. */
  private sag(v: Vehicle, dt: number): void {
    let live = v.tow?.dirty ?? false;
    for (const t of v.tyres) {
      if (!t.flat) continue;
      t.leak += (1 - t.leak) * (1 - Math.exp(-dt * 1.5));
      t.speed += ((t.leak - t.sag) * 70 - t.speed * 4.2) * dt;
      t.sag += t.speed * dt;
      if (Math.abs(t.speed) > 0.002 || t.leak < 0.995) live = true;
    }
    v.dirty = live;
    if (!live) return;
    // Cada canto cede conforme os pneus vazios dele; o par que sobra ainda segura boa parte.
    const mid = (v.front + v.rear) / 2, trailer = v.tyres.every((t) => t.z > mid);
    const corner = (front: boolean, side: number): number => {
      const set = v.tyres.filter((t) => (trailer || t.z < mid === front) && Math.sign(t.x) === side), sum = set.reduce((n, t) => n + t.sag, 0) / (set.length || 1);
      return Math.sign(sum) * Math.abs(sum) ** 1.5 * (set[0]?.r ?? 0) * DROP;
    };
    const track = Math.abs(v.tyres[0]!.x) * 2, rl = corner(false, -1), rr = corner(false, 1);
    let fl = trailer ? 0 : corner(true, -1), fr = trailer ? 0 : corner(true, 1);
    if (trailer && v.tow) {
      // A frente do baú pousa na quinta roda, perto do eixo de trás do cavalo.
      const t = v.tow, hitch = -(t.y - t.pitch * t.rear); fl = hitch + (t.roll * track) / 2; fr = hitch - (t.roll * track) / 2;
    }
    const f = (fl + fr) / 2, r = (rl + rr) / 2;
    v.pitch = (r - f) / (v.rear - v.front);
    v.roll = (rl - rr + (fl - fr)) / 2 / track;
    v.y = -(f + ((r - f) * (0 - v.front)) / (v.rear - v.front));
  }

  private push(dt: number, players: readonly Walker[], bots: readonly Walker[]): void {
    for (const o of this.loose.values()) {
      const p = o.body.translation(), light = Math.min(1, 16 / o.mass);
      const nudge = (w: Walker): void => {
        const dx = p.x - w.pos.x, dz = p.z - w.pos.z, d = Math.hypot(dx, dz), sp = Math.hypot(w.vel.x, w.vel.z);
        if (d > 0.72 || sp < 0.6 || p.y < w.pos.y - 0.3 || p.y > w.pos.y + 1.5 || dx * w.vel.x + dz * w.vel.z < 0) return;
        const k = o.mass * (0.4 + sp * 0.22) * light * dt * 12, l = d || 1;
        o.body.applyImpulse({ x: (dx / l) * k, y: 0, z: (dz / l) * k }, true);
        o.moving = true; o.quiet = 0;
      };
      for (const p of players) if (p.alive) nudge(p);
      for (const b of bots) if (b.alive) nudge(b);
      if (o.body.isSleeping()) { if (o.moving && (o.quiet += dt) > 0.1) o.moving = false; o.vy = 0; continue; }
      o.moving = true; o.quiet = 0;
      const vy = o.body.linvel().y;
      if (o.vy < -1.4 && vy > o.vy * 0.4) this.emit({ type: 'propLand', p: { x: p.x, y: p.y, z: p.z }, speed: -o.vy, metal: o.mass > 9 });
      o.vy = vy;
      if (p.y < this.level.bounds.min[1] - 5) { o.body.setBodyType(RAPIER.RigidBodyType.Fixed, false); this.loose.delete(o.prop); this.emit({ type: 'propGone', prop: o.prop }); }
    }
  }

  /** Carga em cima da esteira anda com ela e, no fim, volta por dentro do túnel da outra ponta. */
  private carry(b: Fixtures<A>['belts'][number], dt: number, players: readonly Walker[]): void {
    const { x, z0, z1, y, dir } = b.def;
    if (!b.on || players.every(({ pos: p }) => Math.hypot(p.x - x, p.z - Math.max(z0, Math.min(z1, p.z))) > BELT_NEAR)) return;
    b.shift += dt * BELT_SPEED * dir;
    const a = z0 + 0.5, e = z1 - 0.5, last = dir < 0 ? a : e, first = dir < 0 ? e : a, on: Loose[] = [];
    for (const o of this.loose.values()) { const p = o.body.translation(); if (Math.abs(p.x - x) < 0.6 && p.z > z0 && p.z < z1 && p.y > y - 0.05 && p.y < y + 0.7) on.push(o); }
    for (const o of on) {
      const p = o.body.translation(), v = o.body.linvel();
      if ((last - p.z) * dir <= 0) {
        // Sem vaga na entrada, espera parada no túnel.
        if (on.every((n) => n === o || Math.abs(n.body.translation().z - first) > 0.75)) o.body.setTranslation({ x, y: y + o.half + 0.01, z: first }, true);
        o.body.setLinvel({ x: 0, y: v.y, z: 0 }, true);
      } else o.body.setLinvel({ x: v.x * 0.9 + (x - p.x) * 0.05, y: v.y, z: BELT_SPEED * dir }, true);
      const w = o.body.angvel();
      o.body.setAngvel({ x: w.x * 0.9, y: w.y * 0.9, z: w.z * 0.9 }, false);
    }
  }
}
