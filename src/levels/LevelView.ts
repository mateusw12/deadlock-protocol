import {
  AdditiveBlending, BoxGeometry, BufferAttribute, BufferGeometry, Color, CylinderGeometry, DirectionalLight, DoubleSide, Euler, Float32BufferAttribute, Fog, Frustum, Group, InstancedBufferAttribute,
  InstancedMesh, Matrix4, Mesh, MeshBasicMaterial, MeshLambertMaterial, MeshStandardMaterial, Object3D, PMREMGenerator, Quaternion, RingGeometry, Scene, ShaderMaterial, Sphere, SpotLight, Texture, Vector3,
  type Camera, type Group as ThreeGroup, type MeshPhysicalMaterial, type WebGLRenderer,
} from 'three';
import type { AssetManager } from '../assets/AssetManager';
import { AmbientCube, dynamicMaterial, isStandard, lightUniforms, litMaterial, propMaterial } from '../assets/shading';
import type { QualityPreset } from '../core/settings';
import { MATERIALS, wearOf, type MaterialId } from '../data/materials';
import { propInfo, type PropId } from '../data/props';
import { appendSolid, emptyMesh, floorHeights, type MeshData } from './geometry';
import { packLightmap, type LightmapLayout } from './lightmap';
import { BackdropView } from './BackdropView';
import { surroundingsOf } from './surroundings';
import type { LevelDef } from './types';

interface LightData { range: number; probeRange: number; origin: [number, number]; step: number; nx: number; nz: number; ys: number[]; probes: string }

/** Luz ambiente nos pontos da fase para objetos sem lightmap. */
export class ProbeGrid {
  private readonly data: Uint8Array | null;
  constructor(private readonly d: LightData | null, private readonly fallback: number) {
    this.data = d ? Uint8Array.from(atob(d.probes), (c) => c.charCodeAt(0)) : null;
  }
  /** Escreve irradiância (já multiplicada por pi) nas seis direções. */
  sample(x: number, y: number, z: number, out: readonly Vector3[]): void {
    const { d, data } = this;
    if (!d || !data) { out.forEach((v, i) => v.setScalar(this.fallback * (i === 2 ? 1.4 : i === 3 ? 0.4 : 0.9))); return; }
    let iy = 0;
    for (let i = 1; i < d.ys.length; i++) if (Math.abs(d.ys[i]! - y) < Math.abs(d.ys[iy]! - y)) iy = i;
    const fx = Math.min(d.nx - 1.001, Math.max(0, (x - d.origin[0]) / d.step)), fz = Math.min(d.nz - 1.001, Math.max(0, (z - d.origin[1]) / d.step));
    const ix = Math.floor(fx), iz = Math.floor(fz), tx = fx - ix, tz = fz - iz;
    for (const v of out) v.set(0, 0, 0);
    for (let a = 0; a < 4; a++) {
      const cx = ix + (a & 1), cz = iz + (a >> 1);
      const w = (a & 1 ? tx : 1 - tx) * (a >> 1 ? tz : 1 - tz) * Math.PI * d.probeRange;
      const o = ((iy * d.nz + cz) * d.nx + cx) * 18;
      for (let f = 0; f < 6; f++) {
        const r = data[o + f * 3]! / 255, g = data[o + f * 3 + 1]! / 255, b = data[o + f * 3 + 2]! / 255;
        const v = out[f]!;
        v.x += r * r * w; v.y += g * g * w; v.z += b * b * w;
      }
    }
  }
  /** Luz ambiente a céu aberto: mediana na borda da fase, na altura mais alta. */
  open(): Vector3[] {
    const { d } = this, out = Array.from({ length: 6 }, () => new Vector3());
    if (!d) { this.sample(0, 0, 0, out); return out; }
    const y = Math.max(...d.ys), W = (d.nx - 1) * d.step, D = (d.nz - 1) * d.step, at: Vector3[][] = [];
    for (let i = 0; i < 40; i++) { const t = (i % 10) / 10, s = Math.floor(i / 10), c = Array.from({ length: 6 }, () => new Vector3()); this.sample(d.origin[0] + (s === 0 ? t : s === 1 ? 1 : s === 2 ? 1 - t : 0) * W, y, d.origin[1] + (s === 0 ? 0 : s === 1 ? t : s === 2 ? 1 : 1 - t) * D, c); at.push(c); }
    out.forEach((v, f) => { for (const k of ['x', 'y', 'z'] as const) v[k] = at.map((c) => c[f]![k]).sort((a, b) => a - b)[24]!; });
    return out;
  }
}

interface PropBatch { id: PropId; near: InstancedMesh[]; far: InstancedMesh[]; mats: Matrix4[]; pos: Vector3[]; radius: number; amb: Float32Array[]; /** Luminárias quebradas. */ dark: Set<number> }

const CHUNK = 32;
const SHADOW_CHUNK = 48;
const sphere = new Sphere();
const cube = Array.from({ length: 6 }, () => new Vector3());

export class LevelView {
  readonly scene = new Scene();
  probes!: ProbeGrid;
  sun: DirectionalLight | null = null;
  private readonly spots: SpotLight[] = [];
  private readonly batches: PropBatch[] = [];
  /** Onde está cada objeto de `level.props`: lote e posição nele. */
  private readonly slot = new Map<number, [PropBatch, number]>();
  /** Lotes com objeto que se moveu neste quadro. */
  private readonly stirred = new Set<PropBatch>();
  private readonly gates: Mesh[] = [];
  private readonly gateDrop: number[] = [];
  readonly terminals = new Map<string, { group: Group; screen: MeshStandardMaterial }>();
  private readonly pickups: Group[] = [];
  private readonly marker = new Group();
  private readonly shafts: ShaderMaterial[] = [];
  private readonly probed: BufferGeometry[] = [];
  private env: Texture | null = null;
  private sinceBucket = 99;
  private frame = 0;
  private readonly cubes: AmbientCube[] = [];
  private readonly owned: { dispose(): void }[] = [];
  private readonly frustum = new Frustum();
  private readonly pv = new Matrix4();
  private readonly layout: LightmapLayout;
  private readonly snapDir = new Vector3();

  constructor(readonly level: LevelDef, private readonly assets: AssetManager, private readonly quality: QualityPreset) { this.layout = packLightmap(level.solids); }

  async load(renderer: WebGLRenderer): Promise<void> {
    const { level, assets, scene } = this;
    const env = level.env;
    const [hdr, light, lm, sky] = await Promise.all([
      assets.hdri(env.sky ? `env_${level.id}` : env.hdri), assets.json<LightData>(`lightmaps/${level.id}.json`),
      assets.texture(`lightmaps/${level.id}.webp`, { repeat: false }), env.sky ? assets.texture(`hdri/sky_${level.id}.webp`, { srgb: true, repeat: false }) : null,
      this.buildSolids(), this.buildProps(),
    ]);
    if (hdr) {
      const pm = new PMREMGenerator(renderer);
      this.env = pm.fromEquirectangular(hdr).texture;
      hdr.dispose();
      pm.dispose();
      scene.environment = this.env;
      scene.environmentIntensity = env.envIntensity;
    }
    if (sky) { sky.mapping = 303; scene.background = sky; scene.backgroundIntensity = env.skyIntensity; } else scene.background = new Color(env.background);
    scene.fog = new Fog(env.fog.color, env.fog.near, env.fog.far);
    this.probes = new ProbeGrid(light, env.sky ? 1.4 : 0.6);
    lightUniforms.uLmRange.value = light?.range ?? 0.5;
    lightUniforms.uFill.value.set(env.fog.color).lerp(new Color(0xffffff), 0.5).multiplyScalar(env.fill / 0.5);
    lightUniforms.uSpecScale.value = env.sky ? 0.7 : 1.4;
    lm.flipY = true;
    scene.traverse((o) => {
      const m = (o as Mesh).material;
      if ((m instanceof MeshStandardMaterial || m instanceof MeshLambertMaterial) && m.userData.lit) { m.lightMap = lm; lm.channel = 1; m.needsUpdate = true; }
    });
    this.ambientForProps();
    const around = sky ? surroundingsOf(level.id) : null;
    if (sky && around) { const view = new BackdropView(level, around, sky, this.probes.open(), this.quality.normalMaps ? 2048 : 1024); this.owned.push(view); scene.add(view.root); }
    this.buildLights();
    await this.buildDynamic();
    this.buildShafts();
    scene.updateMatrixWorld(true);
  }

  private async material(id: MaterialId, lit: boolean): Promise<MeshStandardMaterial | MeshLambertMaterial> {
    if (lit && this.quality.plainSurfaces && !('transparent' in MATERIALS[id])) return this.plain(id);
    const d: (typeof MATERIALS)[MaterialId] & { gray?: boolean; rough?: number; metal?: number; normal?: number; emissive?: number; transparent?: number } = MATERIALS[id];
    const m = new MeshStandardMaterial({ color: d.tint, vertexColors: true, roughness: d.rough ?? 1, metalness: d.metal ?? (d.tex ? 1 : 0) });
    if (d.tex) {
      const [map, arm, nor] = await Promise.all([
        this.assets.texture(`textures/${d.tex}_${d.gray ? 'gray' : 'diff'}.webp`, { srgb: true }), this.assets.texture(`textures/${d.tex}_arm.webp`),
        this.quality.normalMaps ? this.assets.texture(`textures/${d.tex}_nor.webp`) : null,
      ]);
      m.map = map; m.roughnessMap = arm; m.metalnessMap = arm;
      if (nor) { m.normalMap = nor; m.normalScale.setScalar(d.normal ?? 1); }
    }
    if (d.emissive) { m.emissive.set(d.tint); m.emissiveIntensity = d.emissive; }
    if (d.transparent) { m.transparent = true; m.opacity = d.transparent; m.depthWrite = false; m.side = DoubleSide; }
    if (lit) { m.userData.lit = true; litMaterial(m, wearOf(d), this.quality.normalMaps); } else if (!d.emissive && !d.transparent) { m.userData.probed = true; propMaterial(m); }
    this.owned.push(m);
    return m;
  }

  /** Superfície só difusa: sem reflexo nem relevo, custa bem menos por ponto na tela. */
  private async plain(id: MaterialId): Promise<MeshLambertMaterial> {
    const d: (typeof MATERIALS)[MaterialId] & { gray?: boolean; metal?: number; emissive?: number } = MATERIALS[id];
    const m = new MeshLambertMaterial({ color: d.tint, vertexColors: true });
    if (d.tex) m.map = await this.assets.texture(`textures/${d.tex}_${d.gray ? 'gray' : 'diff'}.webp`, { srgb: true });
    if (d.emissive) { m.emissive.set(d.tint); m.emissiveIntensity = d.emissive; }
    m.userData.lit = true;
    litMaterial(m, wearOf(d), false, (d.metal ?? 0) > 0.25);
    this.owned.push(m);
    return m;
  }

  private async buildSolids(): Promise<void> {
    const { solids } = this.level;
    const lm = this.layout;
    const floors = floorHeights(solids);
    const groups = new Map<string, { mat: MaterialId; lit: boolean; data: MeshData }>();
    solids.forEach((s, i) => {
      if (!s.visible) return;
      const big = Math.max(s.s[0], s.s[2]) > CHUNK;
      const key = `${s.mat}|${s.unlit}|${big ? 'g' : `${Math.floor(s.p[0] / CHUNK)},${Math.floor(s.p[2] / CHUNK)}`}`;
      let g = groups.get(key);
      if (!g) groups.set(key, (g = { mat: s.mat, lit: !s.unlit, data: emptyMesh() }));
      appendSolid(g.data, s, i, lm, floors);
    });
    if (this.level.env.sun) this.buildShadowCasters();
    const mats = new Map<string, Promise<MeshStandardMaterial | MeshLambertMaterial>>();
    await Promise.all([...groups.values()].map(async (g) => {
      const k = `${g.mat}|${g.lit}`;
      let mp = mats.get(k);
      if (!mp) mats.set(k, (mp = this.material(g.mat, g.lit)));
      const geo = new BufferGeometry();
      geo.setAttribute('position', new Float32BufferAttribute(g.data.pos, 3));
      geo.setAttribute('normal', new Float32BufferAttribute(g.data.nor, 3));
      geo.setAttribute('uv', new Float32BufferAttribute(g.data.uv, 2));
      if (g.lit) { geo.setAttribute('uv1', new Float32BufferAttribute(g.data.uv1, 2)); geo.setAttribute('wear', new Float32BufferAttribute(g.data.wear, 4)); }
      geo.setAttribute('color', new Float32BufferAttribute(g.data.col, 3));
      geo.setIndex(g.data.pos.length / 3 > 65535 ? new BufferAttribute(new Uint32Array(g.data.idx), 1) : new BufferAttribute(new Uint16Array(g.data.idx), 1));
      const mat = await mp, mesh = new Mesh(geo, mat);
      mesh.receiveShadow = g.lit || mat.userData.probed === true;
      if (mat.userData.probed) this.probed.push(geo);
      mesh.matrixAutoUpdate = false;
      this.owned.push(geo);
      this.scene.add(mesh);
    }));
  }

  /** Sombra dos sólidos: uma malha só de posições por bloco, sem separar por material. Na passada de cor ela não desenha nada. */
  private buildShadowCasters(): void {
    const { solids } = this.level;
    const lm = this.layout;
    const chunks = new Map<string, MeshData>();
    solids.forEach((s, i) => {
      if (!s.visible || !s.castShadow || (MATERIALS[s.mat] as { transparent?: number }).transparent) return;
      const key = `${Math.floor(s.p[0] / SHADOW_CHUNK)},${Math.floor(s.p[2] / SHADOW_CHUNK)}`;
      let d = chunks.get(key);
      if (!d) chunks.set(key, (d = emptyMesh()));
      appendSolid(d, s, i, lm);
    });
    const mat = new MeshBasicMaterial({ colorWrite: false, depthWrite: false });
    this.owned.push(mat);
    for (const d of chunks.values()) {
      const geo = new BufferGeometry();
      geo.setAttribute('position', new Float32BufferAttribute(d.pos, 3));
      geo.setIndex(d.idx);
      geo.setDrawRange(0, 0);
      const mesh = new Mesh(geo, mat);
      mesh.castShadow = true;
      mesh.matrixAutoUpdate = false;
      mesh.onBeforeShadow = () => geo.setDrawRange(0, Infinity);
      mesh.onAfterShadow = () => geo.setDrawRange(0, 0);
      this.owned.push(geo);
      this.scene.add(mesh);
    }
  }

  private async buildProps(): Promise<void> {
    const by = new Map<PropId, typeof this.level.props>();
    const order = new Map<PropId, number[]>();
    this.level.props.forEach((p, i) => { (by.get(p.id) ?? by.set(p.id, []).get(p.id)!).push(p); (order.get(p.id) ?? order.set(p.id, []).get(p.id)!).push(i); });
    const e = new Euler(), q = new Quaternion(), t = new Vector3(), s = new Vector3();
    await Promise.all([...by].map(async ([id, list]) => {
      const src: ThreeGroup = await this.assets.model(`models/props/${id}.glb`);
      src.updateMatrixWorld(true);
      const mats = list.map((p) => new Matrix4().compose(t.set(...p.p), q.setFromEuler(e.set(0, p.ry, 0)), s.setScalar(p.scale)));
      const info = propInfo(id);
      const batch: PropBatch = { id, near: [], far: [], mats, pos: list.map((p) => new Vector3(p.p[0], p.p[1] + (info.size[1] * p.scale) / 2, p.p[2])), radius: Math.hypot(...info.size) * 0.55 * Math.max(...list.map((p) => p.scale)), amb: [], dark: new Set() };
      const make = (root: string): InstancedMesh[] => {
        const out: InstancedMesh[] = [];
        src.getObjectByName(root)?.traverse((o) => {
          const m = o as Mesh;
          if (!m.isMesh || !isStandard(m.material as MeshStandardMaterial)) return;
          const geo = m.geometry.clone().applyMatrix4(m.matrixWorld);
          for (const n of ['aUp', 'aSide', 'aDown']) geo.setAttribute(n, new InstancedBufferAttribute(new Float32Array(list.length * 3), 3));
          const source = m.material as MeshStandardMaterial, lamp = source.emissiveMap !== null;
          if (lamp) geo.setAttribute('aLit', new InstancedBufferAttribute(new Float32Array(list.length).fill(1), 1));
          const mat = propMaterial(source.clone(), source.name === 'cards', lamp);
          if (!this.quality.normalMaps) mat.normalMap = null;
          if (mat.transparent || mat.alphaTest > 0 || id === 'chainlink' || id.startsWith('bush')) { mat.transparent = false; mat.alphaTest = 0.4; mat.side = DoubleSide; }
          // Vidro com refração faria o cenário inteiro ser desenhado duas vezes.
          if ((mat as MeshPhysicalMaterial).transmission > 0) { (mat as MeshPhysicalMaterial).transmission = 0; mat.transparent = true; mat.opacity = 0.35; mat.depthWrite = false; }
          const im = new InstancedMesh(geo, mat, list.length);
          im.frustumCulled = false;
          im.count = 0;
          im.castShadow = info.castShadow && !!this.level.env.sun;
          im.receiveShadow = true;
          this.owned.push(geo, mat, im);
          this.scene.add(im);
          out.push(im);
        });
        return out;
      };
      batch.near = make('lod0');
      batch.far = make('lod1');
      if (!batch.far.length) batch.far = batch.near;
      this.batches.push(batch);
      order.get(id)!.forEach((prop, i) => this.slot.set(prop, [batch, i]));
    }));
  }

  private ambientForProps(): void {
    const cube = Array.from({ length: 6 }, () => new Vector3());
    // Sólidos fora do atlas: uma amostra por face, logo à frente dela.
    for (const geo of this.probed) {
      const p = geo.getAttribute('position').array, n = geo.getAttribute('normal').array, out = [0, 1, 2].map(() => new Float32Array(p.length));
      for (let i = 0; i < p.length; i += 3) {
        if (i % 12 === 0) this.probes.sample(p[i]! + n[i]! * 0.6, p[i + 1]! + n[i + 1]! * 0.6, p[i + 2]! + n[i + 2]! * 0.6, cube);
        cube[2]!.toArray(out[0]!, i); cube[3]!.toArray(out[2]!, i);
        for (let c = 0; c < 3; c++) { const k = (['x', 'y', 'z'] as const)[c]!, wx = Math.abs(n[i]!), wz = Math.abs(n[i + 2]!), w = wx + wz; out[1]![i + c] = w > 0.01 ? (cube[n[i]! > 0 ? 0 : 1]![k] * wx + cube[n[i + 2]! > 0 ? 4 : 5]![k] * wz) / w : cube[0]![k]; }
      }
      (['aUp', 'aSide', 'aDown'] as const).forEach((a, k) => geo.setAttribute(a, new BufferAttribute(out[k]!, 3)));
    }
    this.probed.length = 0;
    for (const b of this.batches) {
      const n = b.pos.length;
      b.amb = [new Float32Array(n * 3), new Float32Array(n * 3), new Float32Array(n * 3)];
      b.pos.forEach((p, i) => {
        this.probes.sample(p.x, p.y, p.z, cube);
        cube[2]!.toArray(b.amb[0]!, i * 3);
        cube[3]!.toArray(b.amb[2]!, i * 3);
        cube[0]!.add(cube[1]!).add(cube[4]!).add(cube[5]!).multiplyScalar(0.25).toArray(b.amb[1]!, i * 3);
      });
    }
  }

  private buildLights(): void {
    const { env, lights } = this.level;
    const q = this.quality;
    if (env.sun) {
      const l = new DirectionalLight(env.sun.color, env.sun.intensity);
      l.castShadow = true;
      l.shadow.mapSize.set(q.shadowSize, q.shadowSize);
      const r = q.shadowRange;
      Object.assign(l.shadow.camera, { left: -r, right: r, top: r, bottom: -r, near: 1, far: 140 });
      l.shadow.bias = -0.0006; l.shadow.normalBias = 0.035;
      this.scene.add(l, l.target);
      this.sun = l;
    }
    for (const s of lights) {
      if (!s.realtime) continue;
      const l = new SpotLight(s.color, s.intensity, s.range * 1.6, (s.angle * Math.PI) / 180, 0.6, 2);
      l.position.set(...s.p);
      l.target.position.set(s.p[0] + s.dir[0], s.p[1] + s.dir[1], s.p[2] + s.dir[2]);
      l.castShadow = q.spotShadow;
      l.shadow.mapSize.set(1024, 1024); l.shadow.bias = -0.002; l.shadow.normalBias = 0.03;
      this.scene.add(l, l.target);
      this.spots.push(l);
    }
  }

  /** Material móvel com ambiente fixo do ponto dado. */
  dynamic(m: MeshStandardMaterial, x: number, y: number, z: number): MeshStandardMaterial {
    const c = new AmbientCube();
    this.probes.sample(x, y, z, c.value);
    this.cubes.push(c);
    this.owned.push(m);
    return dynamicMaterial(m, c);
  }

  private async buildDynamic(): Promise<void> {
    const { level, scene } = this;
    const [skin, relief] = level.gates.length ? await Promise.all([this.assets.texture('textures/worn_shutter_diff.webp', { srgb: true }), this.quality.normalMaps ? this.assets.texture('textures/worn_shutter_nor.webp') : null]) : [null, null];
    const box = (parent: Object3D, m: MeshStandardMaterial, sx: number, sy: number, sz: number, x: number, y: number, z: number, rx = 0): Mesh => {
      const g = new BoxGeometry(sx, sy, sz);
      this.owned.push(g);
      const o = new Mesh(g, m);
      o.position.set(x, y, z); o.rotation.x = rx; o.castShadow = true; o.receiveShadow = true;
      parent.add(o);
      return o;
    };
    level.gates.forEach((g) => {
      // Amostra a luz à frente do portão, do lado de dentro da área jogável.
      const thinX = g.s[0] < g.s[2], [sx, sz] = thinX ? [Math.sign(level.start.p[0] - g.p[0]) || 1, 0] : [0, Math.sign(level.start.p[2] - g.p[2]) || 1];
      const lit = (o: MeshStandardMaterial): MeshStandardMaterial => this.dynamic(o, g.p[0] + sx * 1.6, g.p[1], g.p[2] + sz * 1.6);
      const m = lit(new MeshStandardMaterial({ color: new Color(g.tint).multiplyScalar(0.62), map: skin, normalMap: relief, roughness: 0.7, metalness: 0.2 }));
      const root = box(scene, m, g.s[0], g.s[1], g.s[2], ...g.p);
      const uv = root.geometry.getAttribute('uv'), w = Math.max(g.s[0], g.s[2]) / 2.2, t = g.s[1] / 2.2;
      for (let i = 0; i < uv.count; i++) uv.setXY(i, uv.getX(i) * w, uv.getY(i) * t);
      // Nervuras horizontais e luz de travamento.
      const dark = lit(new MeshStandardMaterial({ color: 0x2b3033, roughness: 0.6, metalness: 0.5 }));
      for (let y = -g.s[1] / 2 + 0.3; y < g.s[1] / 2; y += 0.42) box(root, dark, thinX ? g.s[0] + 0.05 : g.s[0] - 0.1, 0.05, thinX ? g.s[2] - 0.1 : g.s[2] + 0.05, 0, y, 0);
      const lamp = new MeshStandardMaterial({ color: 0x220000, emissive: 0xff3420, emissiveIntensity: 5 });
      this.owned.push(lamp);
      box(root, lamp, thinX ? g.s[0] + 0.08 : 0.5, 0.07, thinX ? 0.5 : g.s[2] + 0.08, 0, Math.min(0.9, g.s[1] / 2 - 0.4), 0);
      this.gates.push(root);
      this.gateDrop.push(-1);
    });
    for (const t of level.terminals) {
      const g = new Group();
      const shell = this.dynamic(new MeshStandardMaterial({ color: 0x39434a, roughness: 0.5, metalness: 0.5 }), t.p[0], t.p[1] + 1.2, t.p[2]);
      const trim = this.dynamic(new MeshStandardMaterial({ color: 0xc8641e, roughness: 0.6 }), t.p[0], t.p[1] + 1.2, t.p[2]);
      const screen = new MeshStandardMaterial({ color: 0x05080a, emissive: 0xff9a2e, emissiveIntensity: 2.2, roughness: 0.3 });
      this.owned.push(screen);
      box(g, shell, 0.8, 0.95, 0.42, 0, 0.475, 0.03); box(g, shell, 0.84, 0.08, 0.6, 0, 1.0, -0.03, 0.35); box(g, trim, 0.82, 0.05, 0.44, 0, 0.12, 0.03);
      box(g, shell, 0.7, 0.5, 0.08, 0, 1.36, 0.14, 0.14); box(g, screen, 0.6, 0.38, 0.02, 0, 1.365, 0.092, 0.14);
      for (let i = 0; i < 4; i++) box(g, screen, 0.08, 0.03, 0.04, -0.24 + i * 0.16, 1.06, -0.1, 0.35);
      g.position.set(...t.p);
      g.rotation.y = t.yaw;
      scene.add(g);
      this.terminals.set(t.id, { group: g, screen });
    }
    const kinds = { ammo: 0x8a9a5b, armor: 0x4f8fb8, health: 0xb84a3c };
    for (const k of level.pickups) {
      const g = new Group();
      const m = this.dynamic(new MeshStandardMaterial({ color: kinds[k.kind], roughness: 0.55, metalness: 0.2 }), k.p[0], k.p[1] + 0.8, k.p[2]);
      const band = new MeshStandardMaterial({ color: 0x111111, emissive: kinds[k.kind], emissiveIntensity: 1.6 });
      this.owned.push(band);
      box(g, m, 0.42, 0.22, 0.28, 0, 0.11, 0); box(g, band, 0.44, 0.03, 0.3, 0, 0.17, 0); box(g, m, 0.16, 0.04, 0.05, 0, 0.25, 0);
      g.position.set(k.p[0], k.p[1], k.p[2]);
      g.rotation.y = k.p[0] * 1.7;
      scene.add(g);
      this.pickups.push(g);
    }
    // Marcador de área do objetivo: anel no chão e coluna de luz.
    const ringG = new RingGeometry(0.92, 1, 64).rotateX(-Math.PI / 2), colG = new CylinderGeometry(1, 1, 1, 40, 1, true).translate(0, 0.5, 0);
    const ringM = new MeshBasicMaterial({ color: 0xffb347, transparent: true, opacity: 0.8, depthWrite: false, fog: false });
    const colM = new ShaderMaterial({ transparent: true, depthWrite: false, side: DoubleSide, blending: AdditiveBlending, uniforms: { c: { value: new Color(0xffa040) } },
      vertexShader: 'varying float h; void main(){ h = position.y; gl_Position = projectionMatrix * modelViewMatrix * vec4(position,1.0); }', fragmentShader: 'varying float h; uniform vec3 c; void main(){ float a = pow(1.0-h,2.5)*0.28; gl_FragColor = vec4(c*a, a); }' });
    this.owned.push(ringG, colG, ringM, colM);
    const ring = new Mesh(ringG, ringM), col = new Mesh(colG, colM);
    ring.position.y = 0.04; col.scale.y = 1.6;
    this.marker.add(ring, col);
    this.marker.visible = false;
    scene.add(this.marker);
  }

  private buildShafts(): void {
    for (const s of this.level.shafts) {
      const g = new CylinderGeometry(s.w0 * 0.5, s.w1 * 0.5, s.length, 24, 1, true).translate(0, -s.length / 2, 0);
      const m = new ShaderMaterial({ transparent: true, depthWrite: false, side: DoubleSide, blending: AdditiveBlending,
        uniforms: { c: { value: new Color(s.color) }, o: { value: s.opacity }, len: { value: s.length }, t: { value: 0 } },
        vertexShader: 'varying float h; varying vec3 n; varying vec3 v; varying vec3 w; uniform float len; void main(){ h = -position.y/len; vec4 p = modelViewMatrix*vec4(position,1.0); n = normalMatrix*normal; v = -p.xyz; w = (modelMatrix*vec4(position,1.0)).xyz; gl_Position = projectionMatrix*p; }',
        fragmentShader: `varying float h; varying vec3 n; varying vec3 v; varying vec3 w; uniform vec3 c; uniform float o; uniform float t;
          void main(){ float e = abs(dot(normalize(n), normalize(v))); float d = 0.75+0.25*sin(w.x*3.1+t*0.3)*sin(w.y*2.3-t*0.2+w.z*2.7);
          float a = o*pow(e,2.2)*smoothstep(0.0,0.08,h)*(1.0-smoothstep(0.45,1.0,h))*d*smoothstep(0.6,2.5,length(v)); gl_FragColor = vec4(c*a,a); }` });
      const mesh = new Mesh(g, m);
      mesh.position.set(...s.p);
      mesh.quaternion.setFromUnitVectors(new Vector3(0, -1, 0), new Vector3(...s.dir).normalize());
      this.scene.add(mesh);
      this.shafts.push(m);
      this.owned.push(g, m);
    }
  }

  /** Move um objeto da fase; `m` nulo some com ele. A luz do lugar novo é relida. */
  moveProp(prop: number, m: Matrix4 | null, relight = true): void {
    const s = this.slot.get(prop);
    if (!s) return;
    const [b, i] = s, p = b.pos[i]!;
    this.stirred.add(b);
    if (!m) { p.y = -1e4; return; }
    b.mats[i]!.copy(m);
    if (!relight) return;
    p.setFromMatrixPosition(m);
    this.probes.sample(p.x, p.y + 0.3, p.z, cube);
    cube[2]!.toArray(b.amb[0]!, i * 3); cube[3]!.toArray(b.amb[2]!, i * 3);
    cube[0]!.add(cube[1]!).add(cube[4]!).add(cube[5]!).multiplyScalar(0.25).toArray(b.amb[1]!, i * 3);
  }

  /** Apaga a luminária de vez. */
  darken(prop: number): void {
    const s = this.slot.get(prop);
    if (!s || s[0].dark.has(s[1])) return;
    const [b, i] = s;
    b.dark.add(i);
    // A luz pré-calculada em volta da cúpula vinha dela mesma.
    for (const a of b.amb) for (let c = i * 3; c < i * 3 + 3; c++) a[c]! *= 0.12;
    this.stirred.add(b);
  }

  openGate(i: number): void { this.gateDrop[i] = 0; }
  takePickup(i: number): void { const p = this.pickups[i]; if (p) p.visible = false; }
  restock(i: number): void { const p = this.pickups[i]; if (p) p.visible = true; }
  terminalDone(id: string): void { this.terminals.get(id)?.screen.emissive.set(0x4fe08a); }
  setMarker(p: readonly [number, number, number] | null, r = 1): void {
    this.marker.visible = p !== null;
    if (p) { this.marker.position.set(...p); this.marker.scale.set(r, 1, r); }
  }

  /** `stride`: refaz a sombra só a cada tantas atualizações da qualidade escolhida. */
  update(dt: number, time: number, camera: Camera, shadows: WebGLRenderer['shadowMap'], stride = 1): void {
    this.gates.forEach((g, i) => {
      const d = this.gateDrop[i]!;
      if (d < 0 || !g.visible) return;
      this.gateDrop[i] = d + dt;
      const s = this.level.gates[i]!;
      g.position.y = s.p[1] + Math.min(1, (d / 1.6) ** 1.6) * s.s[1];
      if (d > 1.6) g.visible = false;
    });
    for (const s of this.shafts) s.uniforms.t!.value = time;
    for (const [i, k] of this.pickups.entries()) if (k.visible) k.position.y = this.level.pickups[i]!.p[1] + 0.02 + Math.abs(Math.sin(time * 1.6 + i)) * 0.03;
    // Troca de LOD e recorte de instâncias.
    this.sinceBucket += dt;
    if (this.sinceBucket > 0.08) { this.sinceBucket = 0; this.bucket(camera, this.batches); } else if (this.stirred.size) this.bucket(camera, this.stirred);
    this.stirred.clear();
    const f = this.frame++;
    if (this.sun) {
      // Sombra acompanha a câmera, presa à grade de texels para não tremer.
      const c = camera.position, d = this.snapDir.set(...this.level.env.sun!.dir).normalize();
      const step = (this.quality.shadowRange * 2) / this.quality.shadowSize * 8;
      const tx = Math.round(c.x / step) * step, ty = Math.round(c.y / step) * step, tz = Math.round(c.z / step) * step;
      this.sun.target.position.set(tx, ty, tz);
      this.sun.position.set(tx - d.x * 70, ty - d.y * 70, tz - d.z * 70);
    }
    shadows.autoUpdate = false;
    if (f % (this.quality.shadowEvery * stride) === 0) shadows.needsUpdate = true;
  }

  private bucket(camera: Camera, batches: Iterable<PropBatch>): void {
    this.frustum.setFromProjectionMatrix(this.pv.multiplyMatrices(camera.projectionMatrix, camera.matrixWorldInverse));
    const { lodNear, propFar } = this.quality;
    for (const b of batches) {
      let n = 0, f = 0;
      const same = b.far === b.near;
      const farMax = b.radius > 1.2 ? propFar * 1.8 : b.radius > 0.5 ? propFar : propFar * 0.5;
      b.pos.forEach((p, i) => {
        const d = p.distanceTo(camera.position);
        if (d > farMax) return;
        sphere.center.copy(p); sphere.radius = b.radius + (this.sun ? 3 : 0.6);
        if (d > 9 && !this.frustum.intersectsSphere(sphere)) return;
        const near = same || d < lodNear * (1 + b.radius * 0.6);
        const slot = near ? n++ : f++;
        for (const im of near ? b.near : b.far) {
          im.setMatrixAt(slot, b.mats[i]!);
          (['aUp', 'aSide', 'aDown'] as const).forEach((k, j) => { const a = im.geometry.getAttribute(k); const s = b.amb[j]!; a.setXYZ(slot, s[i * 3]!, s[i * 3 + 1]!, s[i * 3 + 2]!); });
          (im.geometry.getAttribute('aLit') as InstancedBufferAttribute | undefined)?.setX(slot, b.dark.has(i) ? 0 : 1);
        }
      });
      for (const im of b.near) this.commit(im, n);
      if (!same) for (const im of b.far) this.commit(im, f);
    }
  }
  private commit(im: InstancedMesh, n: number): void {
    im.count = n;
    im.visible = n > 0;
    if (!n) return;
    im.instanceMatrix.needsUpdate = true;
    for (const k of ['aUp', 'aSide', 'aDown', 'aLit']) { const a = im.geometry.attributes[k]; if (a) a.needsUpdate = true; }
  }

  dispose(): void {
    for (const o of this.owned) o.dispose();
    this.env?.dispose();
    this.sun?.dispose();
    for (const s of this.spots) s.dispose();
    this.scene.clear();
  }
}
