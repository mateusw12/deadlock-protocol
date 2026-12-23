import { Color, DodecahedronGeometry, Group, InstancedMesh, Matrix4, MeshBasicMaterial, PlaneGeometry, Quaternion, Vector3, type DataTexture, type Fog, type Mesh, type MeshStandardMaterial, type Object3D, type Scene, type Texture } from 'three';
import { AmbientCube, dynamicMaterial } from '../assets/shading';
import type { P3 } from '../core/events';
import { newHit, SOLID_MASK, type PhysicsWorld } from '../core/physics';
import type { QualityPreset } from '../core/settings';
import { GRENADE_LIST, GRENADES, type GrenadeId } from '../data/grenades';
import type { ProbeGrid } from '../levels/LevelView';
import type { GrenadeEvent, GrenadeSystem, LiveGrenade } from './grenades';
import { alphaTex, fbm, litBy, rnd, smooth, Sprites } from './Sprites';

type Burst = Extract<GrenadeEvent, { type: 'grenadeBurst' }>;
const m4 = new Matrix4(), q = new Quaternion(), q2 = new Quaternion(), p = new Vector3(), s = new Vector3(), n = new Vector3(), a3 = new Vector3(), Y = new Vector3(0, 1, 0), Z = new Vector3(0, 0, 1);
const ZERO = new Matrix4().makeScale(0, 0, 0);

/** Queimado no piso: miolo escuro, borda desfiada e riscos para fora. */
function scorch(): DataTexture {
  const S = 256, f = fbm(S, 907), ray = fbm(S, 911);
  return alphaTex(S, (x, y) => {
    const u = (x + 0.5) / S - 0.5, v = (y + 0.5) / S - 0.5, d = Math.hypot(u, v) * 2, k = f(x, y);
    const streak = Math.max(0, ray((Math.atan2(v, u) / (Math.PI * 2) + 0.5) * S, 20) - 0.42) * 2.2;
    const r = d * (0.62 + 0.85 * k) * (1.12 - streak * 0.55), rim = 1 - smooth(Math.min(1, Math.max(0, d * 1.6 - 0.6)));
    return [0.1 + 0.25 * k, (0.9 * (1 - smooth(Math.min(1, r / 0.62))) + 0.4 * Math.max(0, 1 - r) * k) * rim];
  });
}

interface Chip { t: number; p: Vector3; v: Vector3; axis: Vector3; r: number; w: number; size: number; floor: number }
/** Pedaço em chamas que deixa um rastro de fumaça. */
interface Trail { t: number; max: number; acc: number; p: Vector3; v: Vector3; floor: number }
/** Coluna que continua subindo do ponto do estouro. */
interface Plume { t: number; acc: number; p: Vector3; floor: number; soot: Color }
interface Flying { root: Object3D; body: Object3D; cube: AmbientCube; id: GrenadeId; uid: number; q: Quaternion; probe: number; left: number }

export interface GrenadeFxHost {
  scene: Scene;
  phys: PhysicsWorld;
  probes: ProbeGrid;
  /** Uma cena por tipo, com os nós `body`, `pin` e `lever`. */
  models: Record<GrenadeId, Object3D>;
  /** Nuvens em folha 2 × 2, de `makeFxTextures`. */
  billow: Texture;
  /** Clarão nas superfícies: usa uma luz que já existe na cena, para não recompilar materiais. `fade`: quanto some por segundo. */
  light(at: P3, power: number, color: number, fade: number): void;
}

const CHIPS = 64;
const TRAILS = 14;
/** Segundos entre as baforadas de um rastro. */
const TRAIL_STEP = 0.02;
const PLUMES = 2;
const PLUME_TIME = 1.5;
const MARKS = 6;
/** Granadas do mesmo tipo desenhadas ao mesmo tempo. */
const AIRBORNE = 5;
/** Radianos do tranco mais forte da câmera. */
const SHAKE = 0.034;
const DUST = new Color(0x7c776f), SOOT = new Color(0x2b2826), FIRE = new Color(1, 0.42, 0.12), HOT = new Color(1, 0.86, 0.6), WHITE = new Color(0.92, 0.96, 1);
const c1 = new Color(), amb = Array.from({ length: 6 }, () => new Vector3());

/** Parte visual das granadas: modelos em voo, explosão, clarão, marca no piso e tranco da câmera. A nuvem de fumaça fica no `SmokePass`. */
export class GrenadeEffects {
  /** Desvio da câmera neste quadro, em radianos. */
  readonly shake = { pitch: 0, yaw: 0, roll: 0 };
  private readonly tex = { scorch: scorch() };
  private readonly smoke: Sprites;
  private readonly fire: Sprites;
  private readonly sparks: Sprites;
  private readonly chips: InstancedMesh;
  private readonly chip: Chip[] = [];
  private chipI = 0;
  private readonly marks: InstancedMesh;
  private markI = 0;
  private readonly trails: Trail[] = [];
  private trailI = 0;
  private readonly plumes: Plume[] = [];
  private plumeI = 0;
  private readonly pool: Flying[] = [];
  private readonly mats: MeshStandardMaterial[] = [];
  private readonly k: number;
  private trauma = 0;
  private time = 0;
  private readonly hit = newHit();

  constructor(private readonly host: GrenadeFxHost, preset: QualityPreset, private readonly reduce: boolean) {
    const { scene } = host, fog = scene.fog as Fog | null;
    this.k = (0.4 + 0.6 * Math.min(1, preset.particles / 420)) * (reduce ? 0.55 : 1);
    this.smoke = new Sprites(Math.round(300 * this.k), host.billow, 'smoke', fog);
    this.fire = new Sprites(Math.round(72 * this.k), host.billow, 'fire', fog);
    this.sparks = new Sprites(Math.round(260 * this.k), null, 'spark', fog);
    this.chips = new InstancedMesh(new DodecahedronGeometry(1, 0), new MeshBasicMaterial(), CHIPS);
    this.marks = new InstancedMesh(new PlaneGeometry(1, 1), new MeshBasicMaterial({ map: this.tex.scorch, color: 0x3a3532, transparent: true, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -3, polygonOffsetUnits: -3 }), MARKS);
    this.marks.renderOrder = 1;
    for (const m of [this.chips, this.marks]) { m.frustumCulled = false; for (let i = 0; i < m.count; i++) { m.setMatrixAt(i, ZERO); if (m === this.chips) m.setColorAt(i, WHITE); } }
    for (let i = 0; i < CHIPS; i++) this.chip.push({ t: 0, p: new Vector3(), v: new Vector3(), axis: new Vector3(1, 0, 0), r: 0, w: 0, size: 0, floor: 0 });
    for (let i = 0; i < TRAILS; i++) this.trails.push({ t: 0, max: 1, acc: 0, p: new Vector3(), v: new Vector3(), floor: 0 });
    for (let i = 0; i < PLUMES; i++) this.plumes.push({ t: 0, acc: 0, p: new Vector3(), floor: 0, soot: new Color() });
    scene.add(this.smoke.mesh, this.fire.mesh, this.sparks.mesh, this.chips, this.marks);
    for (const { id, max } of GRENADE_LIST) for (let i = 0; i < max; i++) this.pool.push(this.flying(id));
  }

  private flying(id: GrenadeId): Flying {
    const root = new Group(), body = this.host.models[id].clone(true), cube = new AmbientCube();
    body.traverse((o) => {
      const m = o as Mesh;
      if (!m.isMesh) return;
      const mat = dynamicMaterial((m.material as MeshStandardMaterial).clone(), cube, 1.1);
      this.mats.push(mat);
      m.material = mat; m.castShadow = true;
    });
    // Pino e alavanca ficam para trás no arremesso.
    for (const name of ['pin', 'lever']) { const o = body.getObjectByName(name); if (o) o.visible = false; }
    root.add(body);
    root.visible = false;
    this.host.scene.add(root);
    return { root, body, cube, id, uid: 0, q: new Quaternion(), probe: 0, left: 0 };
  }

  /** Granada saiu da mão. */
  thrown(id: GrenadeId, uid: number): void {
    const same = this.pool.filter((g) => g.id === id);
    let f = same.find((g) => g.uid === 0) ?? same[0]!;
    // Vários bots lançando ao mesmo tempo: a reserva cresce até o limite.
    if (f.uid && same.length < AIRBORNE) this.pool.push(f = this.flying(id));
    f.uid = uid; f.left = 0; f.probe = 0;
    f.q.setFromAxisAngle(a3.set(rnd(-1, 1), rnd(-1, 1), rnd(-1, 1)).normalize(), rnd(0.3, 1));
  }

  burst(e: Burst): void {
    const f = this.pool.find((g) => g.uid === e.uid);
    // A lata continua no chão enquanto solta fumaça.
    if (f) { if (e.id === 'smoke') f.left = GRENADES.smoke.duration; else { f.uid = 0; f.root.visible = false; } }
    this.host.probes.sample(e.p.x, e.p.y + 0.8, e.p.z, amb);
    const floor = this.floorAt(e.p);
    if (e.id === 'frag') this.explode(e, floor); else if (e.id === 'flash') this.flash(e, floor); else this.pop(e, floor);
  }
  private floorAt(at: P3): number { return this.host.phys.raycast(at.x, at.y + 0.05, at.z, 0, -1, 0, 6, SOLID_MASK, this.hit) ? at.y + 0.05 - this.hit.dist : at.y - 6; }
  private lit(c: Color, gain = 1): Color { return litBy(amb, c, gain, c1); }
  private readonly tmp = new Color();

  private explode(e: Burst, floor: number): void {
    const { p: at } = e, k = this.k, soft = this.reduce, low = at.y - floor < 1.2;
    this.host.light(at, soft ? 2 : 11, 0xff9a48, soft ? 20 : 9);
    this.fire.emit(at, [0, 0, 0], soft ? 0.22 : 0.1, soft ? 1.6 : 3.6, soft ? 0.6 : 2, this.tmp.copy(HOT).multiplyScalar(soft ? 0.8 : 1.7), { floor });
    for (let i = 0; i < 24 * k; i++) {
      const a = rnd(0, 6.28), up = rnd(0.1, 1), v = rnd(3, 7.5), h = Math.sqrt(1 - up * up);
      this.fire.emit(at, [Math.cos(a) * h * v, up * v, Math.sin(a) * h * v], rnd(0.3, 0.62), rnd(0.5, 0.9), rnd(1.3, 2.1), this.tmp.copy(FIRE).multiplyScalar(rnd(0.45, 1) * (soft ? 0.5 : 1)), { drag: 7, cool: 0.75, floor, spin: rnd(-2, 2) });
    }
    // Labaredas que sobem depois da bola de fogo.
    for (let i = 0; i < 12 * k; i++) this.fire.emit({ x: at.x + rnd(-0.7, 0.7), y: at.y + rnd(0.1, 0.8), z: at.z + rnd(-0.7, 0.7) }, [rnd(-1, 1), rnd(1.6, 4), rnd(-1, 1)], rnd(0.5, 1), rnd(0.35, 0.7), rnd(0.6, 1.2), this.tmp.copy(FIRE).multiplyScalar(rnd(0.6, 1.1) * (soft ? 0.5 : 1)), { drag: 2.2, cool: 0.85, floor, spin: rnd(-2.5, 2.5) });
    const soot = this.lit(SOOT, 1.6).clone(), dust = this.lit(DUST, 0.85).clone();
    for (let i = 0; i < 34 * k; i++) {
      const a = rnd(0, 6.28), v = rnd(1.4, 4.4);
      this.smoke.emit({ x: at.x + Math.cos(a) * 0.3, y: at.y + rnd(0.1, 0.7), z: at.z + Math.sin(a) * 0.3 }, [Math.cos(a) * v, rnd(1.2, 4.2), Math.sin(a) * v], rnd(1.3, 2.6), rnd(0.7, 1.1), rnd(1.6, 2.6), this.tmp.lerpColors(soot, dust, rnd(0, 0.7)), { drag: 3, g: -0.25, alpha: rnd(0.6, 0.9), glow: soft ? 0 : rnd(0.4, 1.6), floor, spin: rnd(-0.7, 0.7) });
    }
    // Saia de poeira correndo rente ao piso.
    if (low) for (let i = 0; i < 30 * k; i++) {
      const a = (i / (30 * k)) * 6.28 + rnd(-0.2, 0.2), v = rnd(7, 11);
      this.smoke.emit({ x: at.x, y: floor + 0.25, z: at.z }, [Math.cos(a) * v, rnd(0.2, 0.8), Math.sin(a) * v], rnd(0.9, 1.7), 0.5, rnd(1.3, 2.1), this.tmp.copy(dust).multiplyScalar(rnd(0.85, 1.1)), { drag: 4.2, alpha: rnd(0.35, 0.6), floor, spin: rnd(-1, 1) });
    }
    for (let i = 0; i < 110 * k; i++) {
      const a = rnd(0, 6.28), up = rnd(-0.1, 1), v = rnd(6, 21), h = Math.sqrt(1 - up * up);
      this.sparks.emit(at, [Math.cos(a) * h * v, up * v, Math.sin(a) * h * v], rnd(0.2, 0.75), rnd(0.02, 0.045), 0, this.tmp.copy(FIRE).multiplyScalar(soft ? 1.5 : rnd(3, 7)), { g: 13, drag: 1.8, cool: 0.7, floor });
    }
    // Brasas leves, que flutuam e demoram a apagar.
    for (let i = 0; i < 40 * k; i++) {
      const a = rnd(0, 6.28), v = rnd(1, 6);
      this.sparks.emit({ x: at.x + rnd(-0.5, 0.5), y: at.y + rnd(0, 0.8), z: at.z + rnd(-0.5, 0.5) }, [Math.cos(a) * v, rnd(1.5, 6), Math.sin(a) * v], rnd(1, 2.4), rnd(0.012, 0.026), 0, this.tmp.copy(FIRE).multiplyScalar(soft ? 1 : rnd(2, 5)), { g: 1.1, drag: 1.7, cool: 0.8, floor });
    }
    for (let i = 0; i < 5 * k; i++) this.trail(at, floor);
    const pl = this.plumes[this.plumeI]!;
    this.plumeI = (this.plumeI + 1) % PLUMES;
    pl.t = PLUME_TIME; pl.acc = 0; pl.floor = floor; pl.p.set(at.x, at.y, at.z); pl.soot.lerpColors(soot, dust, 0.25);
    for (let i = 0; i < 34 * k; i++) {
      const c = this.chip[this.chipI]!, a = rnd(0, 6.28), v = rnd(2, 7);
      c.t = rnd(2.2, 3.4); c.p.set(at.x, at.y + 0.05, at.z); c.v.set(Math.cos(a) * v, rnd(2.5, 7.5), Math.sin(a) * v); c.axis.set(rnd(-1, 1), rnd(-1, 1), rnd(-1, 1)).normalize(); c.w = rnd(8, 26); c.size = rnd(0.012, 0.042); c.floor = floor;
      this.chips.setColorAt(this.chipI, this.tmp.copy(dust).multiplyScalar(rnd(0.35, 0.9)));
      this.chipI = (this.chipI + 1) % CHIPS;
    }
    this.chips.instanceColor!.needsUpdate = true;
    this.mark(e, floor, 3.2);
  }

  /** O rastro para na primeira parede. */
  private trail(at: P3, floor: number): void {
    const r = this.trails[this.trailI]!, a = rnd(0, 6.28), up = rnd(0.25, 0.9), h = Math.sqrt(1 - up * up), v = rnd(7, 12);
    this.trailI = (this.trailI + 1) % TRAILS;
    a3.set(Math.cos(a) * h, up, Math.sin(a) * h);
    const free = this.host.phys.raycast(at.x, at.y + 0.05, at.z, a3.x, a3.y, a3.z, 8, SOLID_MASK, this.hit) ? this.hit.dist : 8;
    r.t = r.max = Math.min(rnd(0.4, 0.75), free / v);
    r.acc = 0; r.floor = floor; r.p.set(at.x, at.y + 0.05, at.z); r.v.copy(a3).multiplyScalar(v);
  }

  private burn(dt: number): void {
    const soft = this.reduce;
    for (const r of this.trails) {
      if (r.t <= 0) continue;
      r.t -= dt; r.acc += dt; r.v.y -= 9 * dt; r.p.addScaledVector(r.v, dt);
      if (r.p.y < r.floor) { r.t = 0; continue; }
      if (r.acc < TRAIL_STEP) continue;
      const left = Math.max(0, r.t / r.max);
      // Vários por quadro, espalhados no trecho percorrido: o rastro não vira uma fila de bolinhas.
      for (; r.acc >= TRAIL_STEP; r.acc -= TRAIL_STEP) this.smoke.emit({ x: r.p.x - r.v.x * r.acc + rnd(-0.04, 0.04), y: r.p.y - r.v.y * r.acc + rnd(-0.04, 0.04), z: r.p.z - r.v.z * r.acc + rnd(-0.04, 0.04) }, [r.v.x * 0.08, 0.3, r.v.z * 0.08], rnd(0.6, 1.2), 0.24 + 0.2 * left, rnd(0.3, 0.6), this.plumes[(this.plumeI + PLUMES - 1) % PLUMES]!.soot, { drag: 2, g: -0.2, alpha: 0.3 + 0.35 * left, glow: soft ? 0 : 1.2 * left * left, floor: r.floor, spin: rnd(-1, 1) });
    }
    for (const l of this.plumes) {
      if (l.t <= 0) continue;
      l.t -= dt; l.acc += dt;
      if (l.acc < 0.075 / this.k) continue;
      l.acc = 0;
      const left = Math.max(0, l.t / PLUME_TIME);
      this.smoke.emit({ x: l.p.x + rnd(-0.35, 0.35), y: l.p.y + 0.25, z: l.p.z + rnd(-0.35, 0.35) }, [rnd(-0.4, 0.4), rnd(1.2, 2.4), rnd(-0.4, 0.4)], rnd(1.2, 2.1), 0.4, rnd(1, 1.7), l.soot, { drag: 0.9, g: -0.2, alpha: 0.2 + 0.4 * left, glow: soft ? 0 : left * 0.9, floor: l.floor, spin: rnd(-0.8, 0.8) });
      if (left > 0.4) this.fire.emit({ x: l.p.x + rnd(-0.4, 0.4), y: l.p.y + 0.15, z: l.p.z + rnd(-0.4, 0.4) }, [0, rnd(0.6, 1.4), 0], rnd(0.3, 0.55), 0.25, rnd(0.2, 0.5), this.tmp.copy(FIRE).multiplyScalar(soft ? 0.4 : 0.9), { cool: 0.7, floor: l.floor, spin: rnd(-2, 2) });
    }
  }

  /** A bomba do ponto: um clarão maior, explosões em volta e uma marca larga no piso. */
  bomb(at: P3): void {
    const e: Burst = { type: 'grenadeBurst', id: 'frag', uid: -1, p: { x: at.x, y: at.y + 0.5, z: at.z }, n: { x: 0, y: 0, z: 0 } }, floor = this.floorAt(e.p);
    this.host.probes.sample(at.x, at.y + 1.3, at.z, amb);
    this.explode(e, floor);
    if (this.reduce) return;
    this.host.light(e.p, 20, 0xff9a48, 14);
    this.fire.emit(e.p, [0, 1, 0], 0.3, 6, 9, this.tmp.copy(HOT).multiplyScalar(3), { floor });
    for (let i = 0; i < 26 * this.k; i++) {
      const a = rnd(0, 6.28), up = rnd(0.1, 1), v = rnd(6, 15), h = Math.sqrt(1 - up * up);
      this.fire.emit(e.p, [Math.cos(a) * h * v, up * v, Math.sin(a) * h * v], rnd(0.5, 1), rnd(1, 1.8), rnd(2.4, 4), this.tmp.copy(FIRE).multiplyScalar(rnd(0.7, 1.4)), { drag: 5, cool: 0.75, floor, spin: rnd(-2, 2) });
    }
    const soot = this.lit(SOOT, 1.6).clone();
    for (let i = 0; i < 24 * this.k; i++) {
      const a = rnd(0, 6.28), v = rnd(3, 8);
      this.smoke.emit(e.p, [Math.cos(a) * v, rnd(2, 7), Math.sin(a) * v], rnd(2.4, 4.4), rnd(1.4, 2.2), rnd(2.6, 4.4), soot, { drag: 2.4, g: -0.3, alpha: rnd(0.7, 0.95), floor, spin: rnd(-0.5, 0.5) });
    }
    this.mark(e, floor, 7);
  }

  /** Marca só até onde a superfície vai: encolhe perto de borda e canto. */
  private mark(e: Burst, floor: number, size: number): void {
    n.set(e.n.x, e.n.y, e.n.z);
    if (n.lengthSq() < 0.5) { if (e.p.y - floor > 0.9) return; n.copy(Y); p.set(e.p.x, floor, e.p.z); } else {
      if (!this.host.phys.raycast(e.p.x, e.p.y, e.p.z, -n.x, -n.y, -n.z, 0.6, SOLID_MASK, this.hit)) return;
      p.set(e.p.x, e.p.y, e.p.z).addScaledVector(n, -this.hit.dist);
    }
    q.setFromUnitVectors(Z, n);
    let r = size / 2;
    for (let i = 0; i < 8; i++) {
      a3.set(Math.cos(i * 0.785), Math.sin(i * 0.785), 0).applyQuaternion(q);
      for (const f of [0.35, 0.65, 1]) {
        const d = (f * size) / 2, x = p.x + a3.x * d + n.x * 0.1, y = p.y + a3.y * d + n.y * 0.1, z = p.z + a3.z * d + n.z * 0.1;
        if (!this.host.phys.raycast(x, y, z, -n.x, -n.y, -n.z, 0.16, SOLID_MASK, this.hit) || this.hit.dist < 0.04) { r = Math.min(r, Math.max(0.3, d * 0.8)); break; }
      }
    }
    q.multiply(q2.setFromAxisAngle(Z, rnd(0, 6.28)));
    this.marks.setMatrixAt(this.markI, m4.compose(p.addScaledVector(n, 0.006), q, s.set(r * 2, r * 2, 1)));
    this.markI = (this.markI + 1) % MARKS;
    this.marks.instanceMatrix.needsUpdate = true;
  }

  private flash(e: Burst, floor: number): void {
    const { p: at } = e, k = this.k, soft = this.reduce;
    this.host.light(at, soft ? 1.5 : 14, 0xe8f0ff, 22);
    this.fire.emit(at, [0, 0, 0], soft ? 0.25 : 0.14, soft ? 1 : 4.5, soft ? 0.4 : 2, this.tmp.copy(WHITE).multiplyScalar(soft ? 0.8 : 8), { floor });
    for (let i = 0; i < 70 * k; i++) {
      const a = rnd(0, 6.28), up = rnd(-0.2, 1), v = rnd(4, 14), h = Math.sqrt(1 - up * up);
      this.sparks.emit(at, [Math.cos(a) * h * v, up * v, Math.sin(a) * h * v], rnd(0.15, 0.5), rnd(0.02, 0.035), 0, this.tmp.copy(WHITE).multiplyScalar(soft ? 1 : 6), { g: 11, drag: 2.5, cool: 0.5, floor });
    }
    const grey = this.lit(WHITE, 0.6).clone();
    for (let i = 0; i < 16 * k; i++) this.smoke.emit(at, [rnd(-1.6, 1.6), rnd(0.4, 1.8), rnd(-1.6, 1.6)], rnd(0.8, 1.6), 0.4, rnd(0.9, 1.5), grey, { drag: 2.6, g: -0.2, alpha: 0.4, floor, spin: rnd(-1, 1) });
    this.mark(e, floor, 0.8);
  }
  private pop(e: Burst, floor: number): void {
    const grey = this.lit(WHITE, 0.75).clone();
    for (let i = 0; i < 22 * this.k; i++) this.smoke.emit(e.p, [rnd(-2.6, 2.6), rnd(0.6, 2.6), rnd(-2.6, 2.6)], rnd(0.6, 1.1), 0.25, rnd(1, 1.7), grey, { drag: 3, alpha: 0.6, floor, spin: rnd(-1, 1) });
  }

  /** Tranco na câmera; some com a distância e com parede na frente. Com efeitos reduzidos, quase nada. */
  jolt(dist: number, open = true): void { this.trauma = Math.min(1, this.trauma + Math.max(0, 1 - dist / 16) ** 1.3 * (open ? 1 : 0.35) * (this.reduce ? 0.3 : 1)); }

  /** `k`: fração do passo de simulação já passada, para o voo não tremer. */
  update(dt: number, sys: GrenadeSystem, k: number): void {
    this.time += dt;
    this.burn(dt);
    this.smoke.update(dt); this.fire.update(dt); this.sparks.update(dt);
    for (const f of this.pool) if (f.uid) this.fly(f, sys.live.find((g) => g.uid === f.uid), dt, k);
    let any = false;
    this.chip.forEach((c, i) => {
      if (c.t <= 0) return;
      any = true;
      c.t -= dt; c.v.y -= 14 * dt; c.p.addScaledVector(c.v, dt);
      if (c.p.y < c.floor + c.size * 0.5) { c.p.y = c.floor + c.size * 0.5; c.v.y = Math.abs(c.v.y) * 0.35; c.v.x *= 0.55; c.v.z *= 0.55; c.w *= 0.5; if (c.v.y < 0.6) { c.v.set(0, 0, 0); c.w = 0; } }
      c.r += c.w * dt;
      this.chips.setMatrixAt(i, c.t <= 0 ? ZERO : m4.compose(c.p, q.setFromAxisAngle(c.axis, c.r), s.set(c.size, c.size * 0.6, c.size * 0.8).multiplyScalar(Math.min(1, c.t * 4))));
    });
    if (any) this.chips.instanceMatrix.needsUpdate = true;
    this.trauma = Math.max(0, this.trauma - dt * 1.5);
    const t = this.time, w = this.trauma ** 2 * SHAKE;
    this.shake.pitch = w * (Math.sin(t * 61) + 0.6 * Math.sin(t * 97 + 1)); this.shake.yaw = w * (Math.sin(t * 53 + 2) + 0.6 * Math.sin(t * 89)); this.shake.roll = w * 1.2 * Math.sin(t * 47 + 4);
  }

  private fly(f: Flying, g: LiveGrenade | undefined, dt: number, k: number): void {
    if (!g) { f.left -= dt; if (f.left <= 0) { f.uid = 0; f.root.visible = false; } return; }
    f.root.visible = true;
    f.root.position.set(g.prev.x + (g.pos.x - g.prev.x) * k, g.prev.y + (g.pos.y - g.prev.y) * k, g.prev.z + (g.pos.z - g.prev.z) * k);
    const sp = Math.hypot(g.vel.x, g.vel.z), down = g.floor.y > 0.5;
    if (sp > 0.05) {
      a3.set(g.vel.z / sp, 0, -g.vel.x / sp);
      f.q.premultiply(q.setFromAxisAngle(a3, (down ? sp / 0.03 : 5 + sp * 0.8) * dt));
      // No chão ela deita e rola em torno do próprio eixo.
      if (down) { n.copy(Y).applyQuaternion(f.q); if (n.dot(a3) < 0) a3.negate(); f.q.premultiply(q.identity().slerp(q2.setFromUnitVectors(n, a3), Math.min(1, dt * 9))); }
    } else if (down) { n.copy(Y).applyQuaternion(f.q); a3.set(n.x, 0, n.z); if (a3.lengthSq() < 0.01) a3.set(1, 0, 0); f.q.premultiply(q.identity().slerp(q2.setFromUnitVectors(n, a3.normalize()), Math.min(1, dt * 9))); }
    f.root.quaternion.copy(f.q);
    f.probe -= dt;
    if (f.probe <= 0) { const first = f.probe <= -dt; f.probe = 0.08; this.host.probes.sample(g.pos.x, g.pos.y + 0.3, g.pos.z, amb); f.cube.set(amb, first ? 1 : 0.6); }
  }

  dispose(): void {
    for (const p2 of [this.smoke, this.fire, this.sparks]) p2.dispose();
    for (const m of [this.chips, this.marks]) { m.geometry.dispose(); (m.material as MeshBasicMaterial).dispose(); m.dispose(); }
    for (const m of this.mats) m.dispose();
    this.tex.scorch.dispose();
  }
}
