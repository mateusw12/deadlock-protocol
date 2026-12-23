import { AdditiveBlending, Color, DataTexture, DodecahedronGeometry, DoubleSide, DynamicDrawUsage, Group, InstancedBufferAttribute, InstancedBufferGeometry, InstancedMesh, LinearFilter, LinearMipmapLinearFilter, Matrix4, Mesh, MeshBasicMaterial, NormalBlending, PlaneGeometry, Quaternion, ShaderMaterial, Vector3, type Fog, type MeshStandardMaterial, type Object3D, type Scene } from 'three';
import { AmbientCube, dynamicMaterial } from '../assets/shading';
import type { P3 } from '../core/events';
import { newHit, SOLID_MASK, type PhysicsWorld } from '../core/physics';
import type { QualityPreset } from '../core/settings';
import { GRENADE_LIST, GRENADES, type GrenadeId } from '../data/grenades';
import type { ProbeGrid } from '../levels/LevelView';
import type { GrenadeEvent, GrenadeSystem, LiveGrenade } from './grenades';

type Burst = Extract<GrenadeEvent, { type: 'grenadeBurst' }>;
const m4 = new Matrix4(), q = new Quaternion(), q2 = new Quaternion(), p = new Vector3(), s = new Vector3(), n = new Vector3(), a3 = new Vector3(), Y = new Vector3(0, 1, 0), Z = new Vector3(0, 0, 1);
const ZERO = new Matrix4().makeScale(0, 0, 0);
const rnd = (a: number, b: number): number => a + Math.random() * (b - a);
const smooth = (t: number): number => t * t * (3 - 2 * t);

/** Ruído suave que emenda, em um quadrado de `size`. */
function fbm(size: number, seed: number): (x: number, y: number) => number {
  const hash = (x: number, y: number, k: number): number => { let h = Math.imul(x, 374761393) ^ Math.imul(y, 668265263) ^ Math.imul(k + seed, 1640531527); h = Math.imul(h ^ (h >>> 13), 1274126177); return ((h ^ (h >>> 16)) >>> 0) / 4294967296; };
  return (x, y) => {
    let v = 0, g = 0.5, t = 0;
    for (let o = 0; o < 5; o++) {
      const c = 3 << o, u = (x / size) * c, w = (y / size) * c, i = Math.floor(u), j = Math.floor(w), a = smooth(u - i), b = smooth(w - j), i1 = (i + 1) % c, j1 = (j + 1) % c;
      v += ((hash(i, j, o) * (1 - a) + hash(i1, j, o) * a) * (1 - b) + (hash(i, j1, o) * (1 - a) + hash(i1, j1, o) * a) * b) * g; t += g; g *= 0.6;
    }
    return v / t;
  };
}
function alphaTex(size: number, at: (x: number, y: number) => readonly [number, number]): DataTexture {
  const px = new Uint8Array(size * size * 4);
  for (let y = 0; y < size; y++) for (let x = 0; x < size; x++) { const [c, a] = at(x, y), o = (y * size + x) * 4; px[o] = px[o + 1] = px[o + 2] = Math.max(0, Math.min(1, c)) * 255; px[o + 3] = Math.max(0, Math.min(1, a)) * 255; }
  const t = new DataTexture(px, size, size);
  t.magFilter = LinearFilter; t.minFilter = LinearMipmapLinearFilter; t.generateMipmaps = true; t.needsUpdate = true;
  return t;
}
/** Quatro nuvens diferentes numa folha 2 × 2: rgb é o relevo, alfa o contorno com sobra para corroer. */
function billows(): DataTexture {
  const S = 128, f = [1, 2, 3, 4].map((k) => fbm(S, k * 71));
  return alphaTex(S * 2, (x, y) => {
    const g = f[(x >= S ? 1 : 0) + (y >= S ? 2 : 0)]!, u = x % S, v = y % S, r = Math.hypot(u - S / 2 + 0.5, v - S / 2 + 0.5) / (S / 2), k = g(u, v);
    return [0.55 + (k - g(Math.min(S - 1, u + 5), Math.min(S - 1, v + 7))) * 3.2, Math.max(0, 1 - r) ** 0.8 * (0.35 + 1.5 * (k - 0.2))];
  });
}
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

interface Bit { life: number; max: number; x: number; y: number; z: number; vx: number; vy: number; vz: number; g: number; drag: number; size: number; grow: number; rot: number; spin: number; alpha: number; r: number; gr: number; b: number; cool: number; floor: number; cell: number }

/** Partículas instanciadas viradas para a câmera no shader. Somem perto do piso e da câmera em vez de cortar reto. */
class Sprites {
  readonly mesh: Mesh<InstancedBufferGeometry, ShaderMaterial>;
  private readonly bits: Bit[] = [];
  private readonly pos: InstancedBufferAttribute;
  private readonly misc: InstancedBufferAttribute;
  private readonly tint: InstancedBufferAttribute;
  private readonly vel: InstancedBufferAttribute;
  private next = 0;
  private live = false;

  constructor(readonly size: number, tex: DataTexture | null, private readonly kind: 'smoke' | 'fire' | 'spark', fog: Fog | null) {
    const base = new PlaneGeometry(1, 1), geo = new InstancedBufferGeometry();
    geo.index = base.index;
    geo.setAttribute('position', base.getAttribute('position')); geo.setAttribute('uv', base.getAttribute('uv'));
    const add = (name: string, k: number): InstancedBufferAttribute => { const a = new InstancedBufferAttribute(new Float32Array(size * k), k); a.setUsage(DynamicDrawUsage); geo.setAttribute(name, a); return a; };
    this.pos = add('iPos', 4); this.misc = add('iMisc', 4); this.tint = add('iTint', 4); this.vel = add('iVel', 3);
    geo.instanceCount = size;
    const spark = kind === 'spark';
    const mat = new ShaderMaterial({
      transparent: true, depthWrite: false, side: DoubleSide, blending: kind === 'smoke' ? NormalBlending : AdditiveBlending,
      uniforms: { map: { value: tex }, fogColor: { value: fog?.color ?? new Color() }, fogRange: { value: { x: fog?.near ?? 1e5, y: fog?.far ?? 2e5 } } },
      vertexShader: `attribute vec4 iPos, iMisc, iTint; attribute vec3 iVel; varying vec2 vUv, vQ; varying vec4 vT; varying vec3 vF; varying float vE;
        void main(){ vQ = position.xy * 2.0; vT = iTint; vE = iMisc.z; vec4 c = viewMatrix * vec4(iPos.xyz, 1.0);
        ${spark ? 'vec3 v = mat3(viewMatrix) * iVel; float l = length(v.xy); vec2 d = l > 0.001 ? v.xy / l : vec2(0.0, 1.0); vec2 o = position.xy * vec2(iPos.w, iPos.w + l * 0.028); c.xy += d * o.y + vec2(d.y, -d.x) * o.x; vUv = uv;'
    : 'float s = sin(iMisc.x), k = cos(iMisc.x); c.xy += mat2(k, s, -s, k) * position.xy * iPos.w; vUv = (uv + vec2(mod(iMisc.w, 2.0), floor(iMisc.w * 0.5))) * 0.5;'}
        vec3 w = iPos.xyz + transpose(mat3(viewMatrix)) * (c.xyz - (viewMatrix * vec4(iPos.xyz, 1.0)).xyz); vF = vec3(w.y - iMisc.y, -c.z, 0.0);
        gl_Position = iTint.a > 0.0 ? projectionMatrix * c : vec4(0.0, 0.0, 2.0, 1.0); }`,
      fragmentShader: `uniform sampler2D map; uniform vec3 fogColor; uniform vec2 fogRange; varying vec2 vUv, vQ; varying vec4 vT; varying vec3 vF; varying float vE;
        void main(){ float near = smoothstep(0.15, 0.9, vF.y), f = smoothstep(fogRange.x, fogRange.y, vF.y);
        ${spark ? 'float a = smoothstep(1.0, 0.0, length(vQ)) * vT.a; gl_FragColor = vec4(vT.rgb * (1.0 - f), a);'
    : `vec4 t = texture2D(map, vUv); float a = smoothstep(vE, vE + 0.34, t.a) * vT.a * near * smoothstep(-0.02, 0.4, vF.x)${kind === 'fire' ? ' * smoothstep(1.0, 0.3, length(vQ))' : ''};
        ${kind === 'smoke' ? 'gl_FragColor = vec4(mix(vT.rgb * (0.55 + 0.9 * t.r), fogColor, f), a);' : 'gl_FragColor = vec4(mix(vT.rgb, vT.rgb * vec3(1.0, 0.45, 0.2), vE * 1.4) * (0.4 + 1.2 * t.r) * (1.0 - f), a);'}`} }`,
    });
    this.mesh = new Mesh(geo, mat);
    this.mesh.frustumCulled = false;
    this.mesh.renderOrder = kind === 'smoke' ? 4 : 5;
    for (let i = 0; i < size; i++) this.bits.push({ life: 0, max: 1, x: 0, y: 0, z: 0, vx: 0, vy: 0, vz: 0, g: 0, drag: 0, size: 0, grow: 0, rot: 0, spin: 0, alpha: 0, r: 0, gr: 0, b: 0, cool: 0, floor: 0, cell: 0 });
  }

  /** `cool`: quanto a cor escurece até o fim. */
  emit(o: P3, v: readonly [number, number, number], life: number, size: number, grow: number, c: Color, o2: { g?: number; drag?: number; alpha?: number; cool?: number; floor?: number; spin?: number } = {}): void {
    const b = this.bits[this.next]!;
    this.next = (this.next + 1) % this.size;
    this.live = true;
    b.life = b.max = life; b.x = o.x; b.y = o.y; b.z = o.z; [b.vx, b.vy, b.vz] = v; b.size = size; b.grow = grow; b.r = c.r; b.gr = c.g; b.b = c.b;
    b.g = o2.g ?? 0; b.drag = o2.drag ?? 0; b.alpha = o2.alpha ?? 1; b.cool = o2.cool ?? 0; b.floor = o2.floor ?? -1e4; b.spin = o2.spin ?? 0; b.rot = Math.random() * 6.28; b.cell = Math.floor(Math.random() * 4);
  }
  update(dt: number): void {
    if (!this.live) return;
    this.live = false;
    this.bits.forEach((b, i) => {
      if (b.life <= 0) { if (this.tint.getW(i) !== 0) this.tint.setW(i, 0); return; }
      this.live = true;
      b.life -= dt;
      if (b.life <= 0) { this.tint.setW(i, 0); return; }
      const d = Math.exp(-b.drag * dt), t = 1 - b.life / b.max;
      b.vx *= d; b.vz *= d; b.vy = b.vy * d - b.g * dt;
      b.x += b.vx * dt; b.y += b.vy * dt; b.z += b.vz * dt; b.rot += b.spin * dt;
      if (this.kind === 'spark' && b.y < b.floor + 0.01) { b.y = b.floor + 0.01; b.vy = Math.abs(b.vy) * 0.3; b.vx *= 0.6; b.vz *= 0.6; }
      const k = 1 - b.cool * t;
      this.pos.setXYZW(i, b.x, b.y, b.z, b.size + b.grow * (1 - (1 - t) ** 2.4));
      this.misc.setXYZW(i, b.rot, b.floor, 0.04 + 0.6 * t * t, b.cell);
      this.tint.setXYZW(i, b.r * k, b.gr * k, b.b * k, b.alpha * Math.min(1, t * 14) * Math.min(1, (1 - t) * 2.6));
      this.vel.setXYZ(i, b.vx, b.vy, b.vz);
    });
    this.pos.needsUpdate = this.misc.needsUpdate = this.tint.needsUpdate = true;
    if (this.kind === 'spark') this.vel.needsUpdate = true;
  }
  dispose(): void { this.mesh.geometry.dispose(); this.mesh.material.dispose(); }
}

interface Chip { t: number; p: Vector3; v: Vector3; axis: Vector3; r: number; w: number; size: number; floor: number }
interface Flying { root: Object3D; body: Object3D; cube: AmbientCube; id: GrenadeId; uid: number; q: Quaternion; probe: number; left: number }

export interface GrenadeFxHost {
  scene: Scene;
  phys: PhysicsWorld;
  probes: ProbeGrid;
  /** Uma cena por tipo, com os nós `body`, `pin` e `lever`. */
  models: Record<GrenadeId, Object3D>;
  /** Clarão nas superfícies: usa uma luz que já existe na cena, para não recompilar materiais. */
  light(at: P3, power: number): void;
}

const CHIPS = 28;
const MARKS = 6;
/** Radianos do tranco mais forte da câmera. */
const SHAKE = 0.034;
const DUST = new Color(0x7c776f), SOOT = new Color(0x2b2826), FIRE = new Color(1, 0.42, 0.12), HOT = new Color(1, 0.86, 0.6), WHITE = new Color(0.92, 0.96, 1);
const c1 = new Color(), amb = Array.from({ length: 6 }, () => new Vector3());

/** Parte visual das granadas: modelos em voo, explosão, clarão, marca no piso e tranco da câmera. A nuvem de fumaça fica no `SmokePass`. */
export class GrenadeEffects {
  /** Desvio da câmera neste quadro, em radianos. */
  readonly shake = { pitch: 0, yaw: 0, roll: 0 };
  private readonly tex = { billow: billows(), scorch: scorch() };
  private readonly smoke: Sprites;
  private readonly fire: Sprites;
  private readonly sparks: Sprites;
  private readonly chips: InstancedMesh;
  private readonly chip: Chip[] = [];
  private chipI = 0;
  private readonly marks: InstancedMesh;
  private markI = 0;
  private readonly pool: Flying[] = [];
  private readonly mats: MeshStandardMaterial[] = [];
  private readonly k: number;
  private trauma = 0;
  private time = 0;
  private readonly hit = newHit();

  constructor(private readonly host: GrenadeFxHost, preset: QualityPreset, private readonly reduce: boolean) {
    const { scene } = host, fog = scene.fog as Fog | null;
    this.k = (0.4 + 0.6 * Math.min(1, preset.particles / 420)) * (reduce ? 0.55 : 1);
    this.smoke = new Sprites(Math.round(76 * this.k), this.tex.billow, 'smoke', fog);
    this.fire = new Sprites(Math.round(30 * this.k), this.tex.billow, 'fire', fog);
    this.sparks = new Sprites(Math.round(90 * this.k), null, 'spark', fog);
    this.chips = new InstancedMesh(new DodecahedronGeometry(1, 0), new MeshBasicMaterial(), CHIPS);
    this.marks = new InstancedMesh(new PlaneGeometry(1, 1), new MeshBasicMaterial({ map: this.tex.scorch, color: 0x3a3532, transparent: true, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -3, polygonOffsetUnits: -3 }), MARKS);
    this.marks.renderOrder = 1;
    for (const m of [this.chips, this.marks]) { m.frustumCulled = false; for (let i = 0; i < m.count; i++) { m.setMatrixAt(i, ZERO); if (m === this.chips) m.setColorAt(i, WHITE); } }
    for (let i = 0; i < CHIPS; i++) this.chip.push({ t: 0, p: new Vector3(), v: new Vector3(), axis: new Vector3(1, 0, 0), r: 0, w: 0, size: 0, floor: 0 });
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
    const f = this.pool.find((g) => g.id === id && g.uid === 0) ?? this.pool.find((g) => g.id === id)!;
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
  /** Cor opaca sob a luz do lugar. */
  private lit(c: Color, gain = 1): Color {
    const k = gain / Math.PI, up = amb[2]!, x = amb[0]!, y = amb[1]!, z = amb[4]!, w = amb[5]!;
    return c1.setRGB(c.r * k * (up.x * 0.5 + (x.x + y.x + z.x + w.x) * 0.125), c.g * k * (up.y * 0.5 + (x.y + y.y + z.y + w.y) * 0.125), c.b * k * (up.z * 0.5 + (x.z + y.z + z.z + w.z) * 0.125));
  }
  private readonly tmp = new Color();

  private explode(e: Burst, floor: number): void {
    const { p: at } = e, k = this.k, soft = this.reduce, low = at.y - floor < 1.2;
    this.host.light(at, soft ? 2 : 9);
    this.fire.emit(at, [0, 0, 0], soft ? 0.22 : 0.1, soft ? 1.6 : 3.6, soft ? 0.6 : 2, this.tmp.copy(HOT).multiplyScalar(soft ? 0.8 : 4), { floor });
    for (let i = 0; i < 11 * k; i++) {
      const a = rnd(0, 6.28), up = rnd(0.1, 1), v = rnd(3, 7.5), h = Math.sqrt(1 - up * up);
      this.fire.emit(at, [Math.cos(a) * h * v, up * v, Math.sin(a) * h * v], rnd(0.3, 0.62), rnd(0.5, 0.9), rnd(1.3, 2.1), this.tmp.copy(FIRE).multiplyScalar(rnd(0.7, 1.5) * (soft ? 0.5 : 1)), { drag: 7, cool: 0.75, floor, spin: rnd(-2, 2) });
    }
    const soot = this.lit(SOOT, 1.6).clone(), dust = this.lit(DUST, 0.85).clone();
    for (let i = 0; i < 17 * k; i++) {
      const a = rnd(0, 6.28), v = rnd(1.4, 4.4);
      this.smoke.emit({ x: at.x + Math.cos(a) * 0.3, y: at.y + rnd(0.1, 0.7), z: at.z + Math.sin(a) * 0.3 }, [Math.cos(a) * v, rnd(1.2, 4.2), Math.sin(a) * v], rnd(1.3, 2.6), rnd(0.7, 1.1), rnd(1.6, 2.6), this.tmp.lerpColors(soot, dust, rnd(0, 0.7)), { drag: 3, g: -0.25, alpha: rnd(0.7, 0.95), floor, spin: rnd(-0.7, 0.7) });
    }
    // Saia de poeira correndo rente ao piso.
    if (low) for (let i = 0; i < 18 * k; i++) {
      const a = (i / (18 * k)) * 6.28 + rnd(-0.2, 0.2), v = rnd(7, 11);
      this.smoke.emit({ x: at.x, y: floor + 0.25, z: at.z }, [Math.cos(a) * v, rnd(0.2, 0.8), Math.sin(a) * v], rnd(0.9, 1.7), 0.5, rnd(1.3, 2.1), this.tmp.copy(dust).multiplyScalar(rnd(0.85, 1.1)), { drag: 4.2, alpha: rnd(0.35, 0.6), floor, spin: rnd(-1, 1) });
    }
    for (let i = 0; i < 44 * k; i++) {
      const a = rnd(0, 6.28), up = rnd(-0.1, 1), v = rnd(6, 21), h = Math.sqrt(1 - up * up);
      this.sparks.emit(at, [Math.cos(a) * h * v, up * v, Math.sin(a) * h * v], rnd(0.2, 0.75), rnd(0.02, 0.045), 0, this.tmp.copy(FIRE).multiplyScalar(soft ? 1.5 : rnd(3, 7)), { g: 13, drag: 1.8, cool: 0.7, floor });
    }
    for (let i = 0; i < 16 * k; i++) {
      const c = this.chip[this.chipI]!, a = rnd(0, 6.28), v = rnd(2, 7);
      c.t = rnd(2.2, 3.4); c.p.set(at.x, at.y + 0.05, at.z); c.v.set(Math.cos(a) * v, rnd(2.5, 7.5), Math.sin(a) * v); c.axis.set(rnd(-1, 1), rnd(-1, 1), rnd(-1, 1)).normalize(); c.w = rnd(8, 26); c.size = rnd(0.012, 0.042); c.floor = floor;
      this.chips.setColorAt(this.chipI, this.tmp.copy(dust).multiplyScalar(rnd(0.35, 0.9)));
      this.chipI = (this.chipI + 1) % CHIPS;
    }
    this.chips.instanceColor!.needsUpdate = true;
    this.mark(e, floor, 3.2);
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
    this.host.light(at, soft ? 1.5 : 14);
    this.fire.emit(at, [0, 0, 0], soft ? 0.25 : 0.14, soft ? 1 : 4.5, soft ? 0.4 : 2, this.tmp.copy(WHITE).multiplyScalar(soft ? 0.8 : 8), { floor });
    for (let i = 0; i < 26 * k; i++) {
      const a = rnd(0, 6.28), up = rnd(-0.2, 1), v = rnd(4, 14), h = Math.sqrt(1 - up * up);
      this.sparks.emit(at, [Math.cos(a) * h * v, up * v, Math.sin(a) * h * v], rnd(0.15, 0.5), rnd(0.02, 0.035), 0, this.tmp.copy(WHITE).multiplyScalar(soft ? 1 : 6), { g: 11, drag: 2.5, cool: 0.5, floor });
    }
    const grey = this.lit(WHITE, 0.6).clone();
    for (let i = 0; i < 9 * k; i++) this.smoke.emit(at, [rnd(-1.6, 1.6), rnd(0.4, 1.8), rnd(-1.6, 1.6)], rnd(0.8, 1.6), 0.4, rnd(0.9, 1.5), grey, { drag: 2.6, g: -0.2, alpha: 0.4, floor, spin: rnd(-1, 1) });
    this.mark(e, floor, 0.8);
  }
  private pop(e: Burst, floor: number): void {
    const grey = this.lit(WHITE, 0.75).clone();
    for (let i = 0; i < 10 * this.k; i++) this.smoke.emit(e.p, [rnd(-2.6, 2.6), rnd(0.6, 2.6), rnd(-2.6, 2.6)], rnd(0.6, 1.1), 0.25, rnd(1, 1.7), grey, { drag: 3, alpha: 0.6, floor, spin: rnd(-1, 1) });
  }

  /** Tranco na câmera; some com a distância e com parede na frente. Com efeitos reduzidos, quase nada. */
  jolt(dist: number, open = true): void { this.trauma = Math.min(1, this.trauma + Math.max(0, 1 - dist / 16) ** 1.3 * (open ? 1 : 0.35) * (this.reduce ? 0.3 : 1)); }

  /** `k`: fração do passo de simulação já passada, para o voo não tremer. */
  update(dt: number, sys: GrenadeSystem, k: number): void {
    this.time += dt;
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
    this.tex.billow.dispose(); this.tex.scorch.dispose();
  }
}
