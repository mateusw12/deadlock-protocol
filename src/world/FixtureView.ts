import {
  BoxGeometry, BufferGeometry, Color, CylinderGeometry, DoubleSide, Euler, Float32BufferAttribute, InstancedMesh, Matrix4, Mesh, MeshBasicMaterial, MeshStandardMaterial, Quaternion, SphereGeometry, Vector3,
  type Scene,
} from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import type { Effects } from '../combat/Effects';
import type { P3, SimEvent } from '../core/events';
import { newHit, SOLID_MASK, type PhysicsWorld } from '../core/physics';
import { propInfo } from '../data/props';
import type { LevelView } from '../levels/LevelView';
import type { DoorDef, DoorStyle } from '../levels/types';
import type { Door, Fixtures, Vehicle } from './Fixtures';

const ZERO = new Matrix4().makeScale(0, 0, 0), ONE = new Vector3(1, 1, 1), UP = new Vector3(0, 1, 0);
const m4 = new Matrix4(), m2 = new Matrix4(), p = new Vector3(), s = new Vector3(), q = new Quaternion(), q2 = new Quaternion(), e = new Euler(0, 0, 0, 'YXZ');
const SHARDS = 180;
const LAMP_TOP = 1.35;

const SKIN: Record<DoorStyle, { leaf: number; panel: number; metal: number; plate: number; glow: number }> = {
  steel: { leaf: 0x4d6a78, panel: 0x456070, metal: 0x9aa0a2, plate: 0x7d8486, glow: 0xc79a22 }, office: { leaf: 0x8f8471, panel: 0x7f7564, metal: 0xaeb2b2, plate: 0x8f9494, glow: 0x6d7274 },
  lab: { leaf: 0xc9d2d5, panel: 0xb9c4c8, metal: 0x8f999d, plate: 0x9aa5a9, glow: 0x2f8fa8 }, wood: { leaf: 0x6e4a2e, panel: 0x5e3f27, metal: 0xb09050, plate: 0xa08850, glow: 0x5a3a22 },
};

/** Caixa pintada por vértice, para a folha inteira virar uma malha só. */
function part(sx: number, sy: number, sz: number, x: number, y: number, z: number, color: number): BufferGeometry {
  const g = new BoxGeometry(sx, sy, sz).translate(x, y, z);
  return paint(g, color);
}
function paint(g: BufferGeometry, color: number): BufferGeometry {
  const c = new Color(color), n = g.getAttribute('position').count, a = new Float32Array(n * 3);
  for (let i = 0; i < n; i++) c.toArray(a, i * 3);
  g.setAttribute('color', new Float32BufferAttribute(a, 3));
  g.deleteAttribute('uv');
  return g;
}

/** Folha com almofadas, visor, chapa de pé, maçaneta dos dois lados e dobradiças. A origem é o pé da dobradiça. */
function leaf(d: DoorDef): BufferGeometry {
  const { w, h } = d, c = SKIN[d.style], T = 0.045, out: BufferGeometry[] = [], glass = d.style !== 'wood';
  const vw = Math.min(0.34, w * 0.42), vh = d.style === 'lab' ? 0.72 : 0.46, vy = h - 0.36 - vh / 2, vx = d.style === 'office' ? w - 0.24 : w / 2;
  if (glass) {
    // Quatro peças em volta do visor: dá para ver através dele.
    out.push(part(w, vy - vh / 2, T, w / 2, (vy - vh / 2) / 2, 0, c.leaf), part(w, h - vy - vh / 2, T, w / 2, (h + vy + vh / 2) / 2, 0, c.leaf));
    out.push(part(vx - vw / 2, vh, T, (vx - vw / 2) / 2, vy, 0, c.leaf), part(w - vx - vw / 2, vh, T, (w + vx + vw / 2) / 2, vy, 0, c.leaf));
    for (const k of [-1, 1]) {
      for (const [sx, sy, x, y] of [[vw + 0.05, 0.025, vx, vy - vh / 2], [vw + 0.05, 0.025, vx, vy + vh / 2], [0.025, vh, vx - vw / 2, vy], [0.025, vh, vx + vw / 2, vy]] as const) out.push(part(sx, sy, 0.012, x, y, k * (T / 2 + 0.005), c.metal));
    }
  } else out.push(part(w, h, T, w / 2, h / 2, 0, c.leaf));
  for (const k of [-1, 1]) {
    const z = k * (T / 2);
    const rows: [number, number][] = glass ? [[0.34, vy - vh / 2 - 0.12]] : [[0.18, h * 0.42], [h * 0.42 + 0.12, h - 0.16]];
    // Almofada em relevo: moldura e miolo.
    for (const [a, b] of rows) { out.push(part(w - 0.2, b - a, 0.01, w / 2, (a + b) / 2, z, c.panel)); out.push(part(w - 0.3, b - a - 0.1, 0.018, w / 2, (a + b) / 2, z, c.leaf)); }
    out.push(part(w - 0.08, 0.24, 0.008, w / 2, 0.14, z, c.plate));
    if (d.style === 'steel' || d.style === 'lab') { out.push(part(w * 0.62, 0.05, 0.05, w * 0.58, 1.02, k * (T / 2 + 0.04), c.metal)); for (const x of [w * 0.3, w * 0.86]) out.push(part(0.05, 0.09, 0.05, x, 1.02, k * (T / 2 + 0.02), 0x33393b)); if (d.style === 'steel') out.push(part(w - 0.08, 0.06, 0.009, w / 2, 1.24, z, c.glow)); else out.push(part(0.05, h - 0.1, 0.009, 0.08, h / 2, z, c.glow)); } else {
      out.push(part(0.045, 0.2, 0.012, w - 0.075, 1.02, z, c.metal), part(0.025, 0.025, 0.055, w - 0.075, 1.05, k * (T / 2 + 0.03), c.metal), part(0.13, 0.022, 0.022, w - 0.12, 1.05, k * (T / 2 + 0.055), c.metal));
    }
  }
  for (const y of [0.22, h / 2, h - 0.22]) out.push(paint(new CylinderGeometry(0.014, 0.014, 0.11, 8).translate(0, y, 0), c.metal));
  return finish(out);
}

/** Lâminas do portão de enrolar, com a barra de baixo. A origem é o pé, no meio. */
function curtain(d: DoorDef): BufferGeometry {
  const out: BufferGeometry[] = [], H = 0.115, n = Math.ceil(d.h / H), W = d.w - 0.12;
  for (let i = 0; i < n; i++) {
    const y = 0.09 + (i + 0.5) * H, tint = i % 7 === 3 ? 0x7b8587 : 0x8a9496;
    out.push(part(W, H * 0.72, 0.035, 0, y, 0, tint), part(W, H * 0.28, 0.018, 0, y + H / 2, 0, 0x5b6567));
  }
  out.push(part(W, 0.1, 0.07, 0, 0.05, 0, 0x3c4446), part(W, 0.02, 0.05, 0, 0.005, 0, 0x181a1b));
  for (const k of [-1, 1]) { out.push(part(0.4, 0.05, 0.03, 0, 0.16, k * 0.045, 0x2d3335)); for (let i = 0; i < 8; i++) out.push(part(0.14, 0.05, 0.004, (i - 3.5) * (W / 8.4), 0.05, k * 0.037, i % 2 ? 0xc79a22 : 0x1c1d1c)); }
  return finish(out);
}
function finish(parts: BufferGeometry[]): BufferGeometry {
  const g = mergeGeometries(parts.map((x) => (x.index ? x.toNonIndexed() : x)));
  for (const x of parts) x.dispose();
  return g;
}

/** Cacos que sobram presos no caixilho de um vidro de 1 × 1. */
function jagged(): BufferGeometry {
  const pos: number[] = [], N = 26, edge = (t: number): [number, number] => { const k = (t % 1) * 4, i = Math.floor(k), f = k - i - 0.5; return i === 0 ? [f, -0.5] : i === 1 ? [0.5, f] : i === 2 ? [-f, 0.5] : [-0.5, -f]; };
  for (let i = 0; i < N; i++) {
    const a = edge(i / N + 1e-4), b = edge((i + 1) / N - 1e-4), r = 0.62 + 0.34 * Math.abs(Math.sin(i * 12.9898) * 43758.5453 % 1), c = edge((i + 0.3 + 0.4 * Math.abs(Math.sin(i * 7.7))) / N);
    pos.push(a[0], a[1], 0, b[0], b[1], 0, c[0] * r, c[1] * r, 0);
  }
  const g = new BufferGeometry();
  g.setAttribute('position', new Float32BufferAttribute(pos, 3));
  g.computeVertexNormals();
  return g;
}

interface Leaf { door: Door; def: DoorDef; mesh: Mesh; at: number; side: number }
interface Shard { t: number; p: Vector3; v: Vector3; axis: Vector3; r: number; w: number; size: number; floor: number }
interface Lamp { prop: number; x: number; z: number; vx: number; vz: number; base: Matrix4; top: Vector3; scale: number; still: boolean; broken: boolean; spark: number }
interface Jet { at: Vector3; dir: Vector3; t: number }
const rnd = (a: number, b: number): number => a + Math.random() * (b - a);

/** Desenho das peças que reagem. O estado mora em `Fixtures`; aqui só se move, quebra e solta partículas. */
export class FixtureView {
  private readonly scene: Scene;
  private readonly leaves: Leaf[] = [];
  private readonly panes: InstancedMesh;
  private readonly rims: InstancedMesh;
  private readonly shards: InstancedMesh;
  private readonly shard: Shard[] = [];
  private shardI = 0;
  private readonly bulge: InstancedMesh;
  private bulgeI = 0;
  private readonly bulges: { v: Vehicle; tyre: number; i: number }[] = [];
  private readonly bulbs: InstancedMesh | null = null;
  private readonly lamps: Lamp[] = [];
  private readonly strips: { mesh: InstancedMesh; belt: Fixtures<unknown>['belts'][number]; n: number }[] = [];
  private readonly jets: Jet[] = [];
  private readonly owned: { dispose(): void }[] = [];
  private readonly hit = newHit();
  private readonly fx1: number;

  constructor(private readonly view: LevelView, private readonly fixtures: Fixtures<unknown>, private readonly phys: PhysicsWorld, private readonly fx: Effects, reduce: boolean) {
    this.scene = view.scene;
    this.fx1 = reduce ? 0.45 : 1;
    const level = view.level;
    for (const door of fixtures.doors) for (const { def } of door.leaves) {
      const geo = door.kind === 'lift' ? curtain(def) : leaf(def), metal = def.style === 'steel';
      // Amostra a luz um passo à frente da porta, onde ela é vista.
      const mat = view.dynamic(new MeshStandardMaterial({ vertexColors: true, roughness: metal ? 0.55 : 0.75, metalness: metal ? 0.25 : 0 }), door.p.x + door.nx * 0.8, door.p.y + 1.2, door.p.z + door.nz * 0.8);
      const mesh = new Mesh(geo, mat);
      mesh.castShadow = mesh.receiveShadow = true;
      mesh.matrixAutoUpdate = false;
      this.owned.push(geo);
      this.scene.add(mesh);
      this.leaves.push({ door, def, mesh, at: -1, side: 0 });
    }

    const glass = new MeshStandardMaterial({ color: 0x7fa0a8, roughness: 0.1, metalness: 0, transparent: true, opacity: 0.13, depthWrite: false, side: DoubleSide });
    const shard = new MeshBasicMaterial({ color: 0x9fb8be, transparent: true, opacity: 0.42, depthWrite: false, side: DoubleSide });
    const n = fixtures.panes.length, box = new BoxGeometry(1, 1, 1), rim = jagged(), tri = new BufferGeometry();
    tri.setAttribute('position', new Float32BufferAttribute([-0.5, -0.4, 0, 0.55, -0.3, 0, 0.05, 0.6, 0], 3));
    this.panes = this.many(box, glass, Math.max(1, n)); this.rims = this.many(rim, shard, Math.max(1, n)); this.shards = this.many(tri, shard, SHARDS);
    fixtures.panes.forEach(({ def }, i) => this.panes.setMatrixAt(i, m4.compose(p.set(...def.p), q.setFromAxisAngle(UP, def.ry), s.set(...def.s))));
    this.panes.renderOrder = 1;
    for (let i = 0; i < SHARDS; i++) this.shard.push({ t: 0, p: new Vector3(), v: new Vector3(), axis: new Vector3(1, 0, 0), r: 0, w: 0, size: 0, floor: 0 });

    // Barriga do pneu vazio, espalhada no piso.
    const tyres = fixtures.vehicles.reduce((k, v) => k + v.tyres.length, 0);
    this.bulge = this.many(new SphereGeometry(0.5, 18, 8), new MeshStandardMaterial({ color: 0x17181a, roughness: 0.95 }), Math.max(1, tyres));

    if (fixtures.lamps.length) {
      this.bulbs = this.many(new CylinderGeometry(0.1, 0.1, 0.05, 14), new MeshStandardMaterial({ color: 0xffd8a8, emissive: 0xffc98a, emissiveIntensity: 6 }), fixtures.lamps.length);
      fixtures.lamps.forEach((l, i) => {
        const o = level.props[l.prop]!, base = new Matrix4().compose(p.set(...o.p), q.setFromEuler(e.set(0, o.ry, 0)), s.setScalar(o.scale));
        this.lamps.push({ prop: l.prop, x: 0, z: 0, vx: 0, vz: 0, base, top: new Vector3(o.p[0], o.p[1] + LAMP_TOP * o.scale, o.p[2]), scale: o.scale, still: false, broken: false, spark: 0 });
        this.hang(this.lamps[i]!, i);
      });
    }

    for (const belt of fixtures.belts) {
      const d = belt.def, k = Math.floor((d.z1 - d.z0 - 0.4) / 0.6), mesh = this.many(new BoxGeometry(0.98, 0.008, 0.03), new MeshBasicMaterial({ color: 0x101112 }), k);
      this.strips.push({ mesh, belt, n: k });
      this.roll(this.strips[this.strips.length - 1]!);
    }
  }

  private many(g: BufferGeometry, m: MeshStandardMaterial | MeshBasicMaterial, n: number): InstancedMesh {
    const im = new InstancedMesh(g, m, n);
    im.frustumCulled = false;
    for (let i = 0; i < n; i++) im.setMatrixAt(i, ZERO);
    this.owned.push(g, m, im);
    this.scene.add(im);
    return im;
  }

  on(ev: SimEvent): void {
    switch (ev.type) {
      case 'glass': this.shatter(ev.pane, ev.p, ev.dir); break;
      case 'tyre': this.flat(ev.vehicle, ev.tyre, ev.p, ev.out); break;
      case 'lamp': this.knock(ev.prop, ev.dir, ev.broke); break;
      case 'propGone': this.view.moveProp(ev.prop, null); break;
    }
  }

  private shatter(i: number, at: P3, dir: P3): void {
    const { def } = this.fixtures.panes[i]!, [w, h] = def.s;
    this.panes.setMatrixAt(i, ZERO); this.panes.instanceMatrix.needsUpdate = true;
    q.setFromAxisAngle(UP, def.ry);
    this.rims.setMatrixAt(i, m4.compose(p.set(...def.p), q, s.set(w, h, 1))); this.rims.instanceMatrix.needsUpdate = true;
    const c = Math.cos(def.ry), k = Math.sin(def.ry), floor = this.phys.raycast(def.p[0] + dir.x * 0.4, def.p[1], def.p[2] + dir.z * 0.4, 0, -1, 0, 8, SOLID_MASK, this.hit) ? def.p[1] - this.hit.dist : def.p[1] - 2;
    const count = Math.round(Math.min(46, 14 + w * h * 22) * this.fx1);
    for (let j = 0; j < count; j++) {
      const a = this.shard[this.shardI]!, u = rnd(-0.48, 0.48) * w, v = rnd(-0.48, 0.48) * h;
      this.shardI = (this.shardI + 1) % SHARDS;
      a.p.set(def.p[0] + c * u, def.p[1] + v, def.p[2] - k * u);
      // Perto do furo o caco sai com a bala; longe, só despenca.
      const near = Math.exp(-Math.hypot(a.p.x - at.x, a.p.y - at.y, a.p.z - at.z) * 2.2), f = rnd(0.2, 1) + near * rnd(1.5, 4.5);
      a.v.set(dir.x * f + rnd(-0.5, 0.5), dir.y * f + rnd(-0.2, 1) * (0.4 + near), dir.z * f + rnd(-0.5, 0.5));
      a.axis.set(rnd(-1, 1), rnd(-1, 1), rnd(-1, 1)).normalize(); a.r = rnd(0, 6); a.w = rnd(-11, 11); a.size = rnd(0.035, 0.05 + Math.min(0.13, h * 0.12)); a.floor = floor + 0.006; a.t = rnd(9, 14);
    }
    for (let j = 0; j < 7 * this.fx1; j++) this.fx.puff(at, { x: dir.x + rnd(-0.6, 0.6), y: rnd(-0.2, 0.6), z: dir.z + rnd(-0.6, 0.6) }, 0.6, 0xcfe0e4);
  }

  private flat(vi: number, ti: number, at: P3, out: P3): void {
    const v = this.fixtures.vehicles[vi]!;
    this.bulges.push({ v, tyre: ti, i: this.bulgeI++ });
    this.jets.push({ at: new Vector3(at.x, at.y, at.z), dir: new Vector3(out.x, out.y, out.z).normalize(), t: 2.4 });
    for (let j = 0; j < 9 * this.fx1; j++) this.fx.puff(at, { x: out.x + rnd(-0.5, 0.5), y: rnd(-0.2, 0.8), z: out.z + rnd(-0.5, 0.5) }, 1.1, 0x8a857c);
  }

  private knock(prop: number, d: P3, broke: boolean): void {
    const i = this.lamps.findIndex((l) => l.prop === prop), l = this.lamps[i];
    if (!l) return;
    l.vx += d.x * 3.4; l.vz += d.z * 3.4; l.still = false;
    if (broke) { l.broken = true; l.spark = 1.6; this.view.darken(prop); this.hang(l, i); }
  }

  /** Posição da luminária no pêndulo, com a lâmpada dentro da cúpula. */
  private hang(l: Lamp, i: number): void {
    q.setFromEuler(e.set(-l.z, 0, l.x));
    m2.makeTranslation(l.top.x, l.top.y, l.top.z).multiply(m4.makeRotationFromQuaternion(q)).multiply(m4.makeTranslation(-l.top.x, -l.top.y, -l.top.z));
    this.view.moveProp(l.prop, m4.multiplyMatrices(m2, l.base), false);
    if (!this.bulbs) return;
    this.bulbs.setMatrixAt(i, l.broken ? ZERO : m4.compose(p.set(l.top.x, l.top.y - (LAMP_TOP - 0.2) * l.scale, l.top.z).applyMatrix4(m2), q, ONE));
    this.bulbs.instanceMatrix.needsUpdate = true;
  }

  private roll(r: FixtureView['strips'][number]): void {
    const { def, shift } = r.belt, step = 0.6;
    for (let i = 0; i < r.n; i++) r.mesh.setMatrixAt(i, m4.makeTranslation(def.x, def.y + 0.003, def.z0 + 0.2 + ((((i * step + shift) % (r.n * step)) + r.n * step) % (r.n * step))));
    r.mesh.instanceMatrix.needsUpdate = true;
  }

  private stance(v: Vehicle): void {
    const o = this.view.level.props[v.prop]!;
    // Altura, arfagem e rolagem em torno do chão embaixo do veículo.
    m4.compose(p.set(v.p.x, v.p.y + v.y, v.p.z), q.setFromEuler(e.set(0, v.ry, 0)).multiply(q2.setFromEuler(new Euler(v.pitch, 0, v.roll, 'XYZ'))), s.setScalar(o.scale));
    this.view.moveProp(v.prop, m4, false);
  }

  update(dt: number, time: number): void {
    for (const l of this.leaves) {
      if (l.at === l.door.at && l.side === l.door.side) continue;
      l.at = l.door.at; l.side = l.door.side;
      const { def, door } = l;
      if (door.kind === 'lift') {
        // Enrola na caixa: o que passou da verga some achatado lá dentro.
        const up = door.at * (def.h - 0.1);
        l.mesh.matrix.compose(p.set(def.p[0], def.p[1] + 0.012, def.p[2]), q.setFromAxisAngle(UP, def.ry), ONE);
        this.lift(l.mesh.geometry, up, def.h);
      } else l.mesh.matrix.compose(p.set(def.p[0], def.p[1] + 0.012, def.p[2]), q.setFromAxisAngle(UP, this.fixtures.angle(def, door)), ONE);
      l.mesh.matrixWorldNeedsUpdate = true;
    }

    for (const v of this.fixtures.vehicles) if (v.dirty) this.stance(v);
    for (const b of this.bulges) {
      const t = b.v.tyres[b.tyre]!, k = Math.max(0, Math.min(1.1, t.sag)), c = Math.cos(b.v.ry), z = Math.sin(b.v.ry);
      if (b.v.dirty) { this.bulge.setMatrixAt(b.i, m4.compose(p.set(b.v.p.x + t.x * c + t.z * z, b.v.p.y + 0.02, b.v.p.z - t.x * z + t.z * c), q.setFromAxisAngle(UP, b.v.ry), s.set(t.w * (1 + 0.34 * k), t.r * 0.34 * k, t.r * 1.5))); this.bulge.instanceMatrix.needsUpdate = true; }
    }
    for (let i = this.jets.length - 1; i >= 0; i--) {
      const j = this.jets[i]!, k = Math.max(0, j.t / 2.4);
      if ((j.t -= dt) <= 0) { this.jets.splice(i, 1); continue; }
      if (Math.random() < dt * 60 * (0.25 + 0.6 * k) * this.fx1) this.fx.puff(j.at, j.dir, 0.5 + k * 0.9);
    }

    for (const o of this.fixtures.loose.values()) {
      if (!o.moving) continue;
      const b = o.body.translation(), r = o.body.rotation(), k = this.view.level.props[o.prop]!.scale, h = (propInfo(this.view.level.props[o.prop]!.id).size[1] * k) / 2;
      q.set(r.x, r.y, r.z, r.w);
      p.set(0, -h, 0).applyQuaternion(q);
      this.view.moveProp(o.prop, m4.compose(p.set(p.x + b.x, p.y + b.y, p.z + b.z), q, s.setScalar(k)));
    }

    this.lamps.forEach((l, i) => {
      // Balanço quase imperceptível do ar, sem redesenhar quando parou.
      const breeze = Math.sin(time * 0.7 + i * 2.1) * 0.02 * this.fx1;
      l.vx += (-(l.x - breeze) * 8.2 - l.vx * 0.45) * dt; l.vz += (-l.z * 8.2 - l.vz * 0.45) * dt;
      l.x += l.vx * dt; l.z += l.vz * dt;
      l.x = Math.max(-1, Math.min(1, l.x)); l.z = Math.max(-1, Math.min(1, l.z));
      this.hang(l, i);
      if (l.spark > 0) { l.spark -= dt; if (Math.random() < dt * 9) this.fx.spark(p.set(l.top.x, l.top.y - 1.05 * l.scale, l.top.z).applyMatrix4(m2)); }
    });

    let dirty = false;
    this.shard.forEach((a, i) => {
      if (a.t <= 0) return;
      dirty = true;
      a.t -= dt;
      const resting = a.p.y <= a.floor && Math.abs(a.v.y) < 0.4;
      if (!resting) {
        a.v.y -= 9.8 * dt; a.p.addScaledVector(a.v, dt); a.r += a.w * dt;
        if (a.p.y < a.floor) { a.p.y = a.floor; a.v.y = Math.abs(a.v.y) * 0.22; a.v.x *= 0.45; a.v.z *= 0.45; a.w *= 0.35; if (a.v.y < 0.4) { a.v.set(0, 0, 0); a.axis.set(1, 0, 0); a.r = Math.PI / 2; } }
      }
      const k = a.size * Math.min(1, a.t);
      this.shards.setMatrixAt(i, a.t <= 0 ? ZERO : m4.compose(a.p, q.setFromAxisAngle(a.axis, a.r), s.setScalar(k)));
    });
    if (dirty) this.shards.instanceMatrix.needsUpdate = true;
    for (const r of this.strips) if (r.belt.on) this.roll(r);
  }

  /** Sobe os vértices da cortina e prende na verga os que passariam dela. */
  private lift(g: BufferGeometry, up: number, h: number): void {
    const a = g.getAttribute('position'), rest = (g.userData.rest ??= Float32Array.from({ length: a.count }, (_, i) => a.getY(i))) as Float32Array;
    for (let i = 0; i < a.count; i++) a.setY(i, Math.min(h - 0.02, rest[i]! + up));
    a.needsUpdate = true;
  }

  dispose(): void { for (const o of this.owned) o.dispose(); }
}
