import RAPIER from '@dimforge/rapier3d-compat';
import { Euler, Quaternion } from 'three';
import type { MaterialId } from '../data/materials';
import { propInfo } from '../data/props';
import type { LevelDef } from '../levels/types';

export const G = { WORLD: 1, CLIP: 2, PLAYER: 4, ENEMY: 8, GATE: 16, /** Bots do time do jogador: balas e corpo dele passam por eles. 32 é a casca das granadas. */ ALLY: 64, GLASS: 128, DOOR: 256, /** Miudeza solta: leva tiro, mas não barra ninguém. */ LOOSE: 512, /** Pessoa no time adversário, só em rede. */ RIVAL: 1024 } as const;
const groups = (member: number, filter: number): number => ((member << 16) | filter) >>> 0;
/** Máscara para consultas: enxerga os grupos indicados. */
export const mask = (...g: number[]): number => groups(0xffff, g.reduce((a, b) => a | b, 0));

export const SOLID_MASK = mask(G.WORLD, G.CLIP, G.GATE, G.DOOR, G.GLASS);
export const SIGHT_MASK = mask(G.WORLD, G.GATE, G.DOOR);
export const PLAYER_SHOT_MASK = mask(G.WORLD, G.GATE, G.DOOR, G.GLASS, G.LOOSE, G.ENEMY, G.RIVAL);
export const ENEMY_SHOT_MASK = mask(G.WORLD, G.GATE, G.DOOR, G.GLASS, G.LOOSE, G.PLAYER, G.ALLY);
export const NAV_MASK = mask(G.WORLD, G.CLIP);

export type SurfaceKind = 'concrete' | 'metal' | 'wood' | 'dirt' | 'glass';

export interface ColliderTag {
  kind: 'world' | 'enemy' | 'player' | 'gate';
  surface: SurfaceKind;
  enemyId: number;
  head: boolean;
  /** Índice do vidro ou do objeto solto atingido. */
  pane?: number;
  prop?: number;
  /** Face lisa e fixa, igual ao que se vê: aceita mancha sem ela boiar. */
  flat?: boolean;
}

export interface RayHit { dist: number; nx: number; ny: number; nz: number; tag: ColliderTag }

const METAL = new Set<MaterialId>(['corrugated', 'corrugatedTint', 'container', 'sheet', 'paintedSteel', 'rustSteel', 'rust', 'grate', 'shutter', 'metalFlat', 'factory']);
const WOOD = new Set<MaterialId>(['wood', 'crateWood', 'crateFrame']);
const DIRT = new Set<MaterialId>(['grass', 'gravel']);
export function surfaceOf(mat: MaterialId): SurfaceKind {
  if (METAL.has(mat)) return 'metal';
  if (WOOD.has(mat)) return 'wood';
  if (DIRT.has(mat)) return 'dirt';
  if (mat === 'glass' || mat === 'glowCyan' || mat === 'windowDark') return 'glass';
  return 'concrete';
}

let ready: Promise<void> | null = null;
export function initPhysics(): Promise<void> {
  ready ??= RAPIER.init();
  return ready;
}

const DEFAULT_TAG: ColliderTag = { kind: 'world', surface: 'concrete', enemyId: -1, head: false };

export class PhysicsWorld {
  readonly world: RAPIER.World;
  private readonly tags = new Map<number, ColliderTag>();
  private readonly gates: (RAPIER.Collider | null)[] = [];
  /** Corpos dos objetos soltos, pelo índice em `props`. Nascem dormindo. */
  readonly loose = new Map<number, RAPIER.RigidBody>();
  private readonly ray = new RAPIER.Ray({ x: 0, y: 0, z: 0 }, { x: 0, y: 0, z: 1 });

  constructor(level: LevelDef) {
    this.world = new RAPIER.World({ x: 0, y: -12, z: 0 });
    const e = new Euler(0, 0, 0, 'YXZ');
    const q = new Quaternion();
    for (const s of level.solids) {
      if (s.collider === 'none') continue;
      const desc = s.shape === 'cyl' ? RAPIER.ColliderDesc.cylinder(s.s[1] / 2, s.s[0] / 2) : RAPIER.ColliderDesc.cuboid(s.s[0] / 2, s.s[1] / 2, s.s[2] / 2);
      q.setFromEuler(e.set(s.rx, s.ry, s.rz));
      desc.setTranslation(s.p[0], s.p[1], s.p[2]).setRotation(q).setCollisionGroups(groups(s.collider === 'world' ? G.WORLD : G.CLIP, 0xffff));
      this.tag(this.world.createCollider(desc), { kind: 'world', surface: surfaceOf(s.mat), enemyId: -1, head: false, flat: s.visible && s.shape === 'box' });
    }
    level.props.forEach((p, i) => {
      const info = propInfo(p.id);
      if (info.collider === 'none' && !info.mass) return;
      const [w, h, d] = info.size;
      const k = info.shrink * p.scale;
      const desc = RAPIER.ColliderDesc.cuboid((w * k) / 2, (h * p.scale) / 2, (d * k) / 2);
      q.setFromEuler(e.set(0, p.ry, 0));
      const member = info.collider === 'world' ? G.WORLD : info.mass ? G.LOOSE | (info.collider === 'clip' ? G.CLIP : 0) : G.CLIP;
      const surface = p.id.includes('crate') && !p.id.includes('plastic') ? 'wood' : p.id.includes('concrete') || p.id === 'cement_bag' ? 'concrete' : p.id.startsWith('cardboard') || p.id === 'trashbag' ? 'dirt' : 'metal';
      desc.setCollisionGroups(groups(member, 0xffff));
      if (!info.mass) { this.tag(this.world.createCollider(desc.setTranslation(p.p[0], p.p[1] + (h * p.scale) / 2, p.p[2]).setRotation(q)), { kind: 'world', surface, enemyId: -1, head: false }); return; }
      const body = this.world.createRigidBody(RAPIER.RigidBodyDesc.dynamic().setTranslation(p.p[0], p.p[1] + (h * p.scale) / 2, p.p[2]).setRotation(q).setAngularDamping(0.7).setLinearDamping(0.15).setSleeping(true));
      this.tag(this.world.createCollider(desc.setMass(info.mass).setFriction(0.75).setRestitution(0.12), body), { kind: 'world', surface, enemyId: -1, head: false, prop: i });
      this.loose.set(i, body);
    });
    for (const t of level.terminals) {
      q.setFromEuler(e.set(0, t.yaw, 0));
      const desc = RAPIER.ColliderDesc.cuboid(0.4, 0.62, 0.24).setTranslation(t.p[0], t.p[1] + 0.62, t.p[2]).setRotation(q).setCollisionGroups(groups(G.WORLD, 0xffff));
      this.tag(this.world.createCollider(desc), { kind: 'world', surface: 'metal', enemyId: -1, head: false });
    }
    for (const g of level.gates) {
      const desc = RAPIER.ColliderDesc.cuboid(g.s[0] / 2, g.s[1] / 2, g.s[2] / 2).setTranslation(g.p[0], g.p[1], g.p[2]).setCollisionGroups(groups(G.GATE, 0xffff));
      const c = this.world.createCollider(desc);
      this.tag(c, { kind: 'gate', surface: 'metal', enemyId: -1, head: false });
      this.gates.push(c);
    }
    this.world.timestep = 1 / 60;
    this.world.step();
  }

  tag(c: RAPIER.Collider, t: ColliderTag): RAPIER.Collider { this.tags.set(c.handle, t); return c; }

  openGate(i: number): void {
    const c = this.gates[i];
    if (!c) return;
    this.tags.delete(c.handle);
    this.world.removeCollider(c, false);
    this.gates[i] = null;
  }

  /** `solid=false` ignora o volume em que o raio começa; `skip` é um corpo que o raio atravessa. */
  raycast(ox: number, oy: number, oz: number, dx: number, dy: number, dz: number, max: number, filter: number, out: RayHit, solid = true, skip?: RAPIER.RigidBody): boolean {
    const r = this.ray;
    r.origin.x = ox; r.origin.y = oy; r.origin.z = oz;
    r.dir.x = dx; r.dir.y = dy; r.dir.z = dz;
    const hit = this.world.castRayAndGetNormal(r, max, solid, undefined, filter, undefined, skip);
    if (!hit) return false;
    out.dist = hit.timeOfImpact;
    out.nx = hit.normal.x; out.ny = hit.normal.y; out.nz = hit.normal.z;
    out.tag = this.tags.get(hit.collider.handle) ?? DEFAULT_TAG;
    return true;
  }

  /** Verdadeiro se o segmento está livre. */
  clear(ax: number, ay: number, az: number, bx: number, by: number, bz: number, filter: number): boolean {
    const dx = bx - ax, dy = by - ay, dz = bz - az;
    const len = Math.hypot(dx, dy, dz);
    if (len < 1e-4) return true;
    const r = this.ray;
    r.origin.x = ax; r.origin.y = ay; r.origin.z = az;
    r.dir.x = dx / len; r.dir.y = dy / len; r.dir.z = dz / len;
    return this.world.castRay(r, len - 0.02, true, undefined, filter) === null;
  }

  private readonly ident = { x: 0, y: 0, z: 0, w: 1 };
  private readonly probe = { x: 0, y: 0, z: 0 };
  capsuleFree(x: number, yCenter: number, z: number, shape: RAPIER.Shape, filter: number): boolean {
    const p = this.probe;
    p.x = x; p.y = yCenter; p.z = z;
    return this.world.intersectionWithShape(p, this.ident, shape, undefined, filter) === null;
  }

  createEnemyColliders(id: number, height: number, headY: number, radius: number, group: number = G.ENEMY): { body: RAPIER.RigidBody } {
    const body = this.world.createRigidBody(RAPIER.RigidBodyDesc.kinematicPositionBased());
    const torsoTop = headY - 0.2;
    const c1 = RAPIER.ColliderDesc.capsule(torsoTop / 2 - radius, radius).setTranslation(0, torsoTop / 2, 0).setCollisionGroups(groups(group, G.PLAYER));
    const c2 = RAPIER.ColliderDesc.ball(0.17).setTranslation(0, Math.min(headY, height - 0.12), 0).setCollisionGroups(groups(group, G.PLAYER));
    this.tag(this.world.createCollider(c1, body), { kind: 'enemy', surface: 'dirt', enemyId: id, head: false });
    this.tag(this.world.createCollider(c2, body), { kind: 'enemy', surface: 'dirt', enemyId: id, head: true });
    return { body };
  }

  removeBody(body: RAPIER.RigidBody): void {
    for (let i = 0; i < body.numColliders(); i++) this.tags.delete(body.collider(i).handle);
    this.world.removeRigidBody(body);
  }

  step(): void { this.world.step(); }
  dispose(): void { this.world.free(); }
}

export { RAPIER };
export const collisionGroups = groups;
export const newHit = (): RayHit => ({ dist: 0, nx: 0, ny: 1, nz: 0, tag: DEFAULT_TAG });
