import { Color, InstancedBufferAttribute, InstancedMesh, Matrix4, PlaneGeometry, ShaderMaterial, Vector3, type CanvasTexture, type Fog, type Scene, type Texture } from 'three';
import type { P3 } from '../core/events';
import { G, mask, newHit, type PhysicsWorld } from '../core/physics';
import { Rng } from '../core/rng';
import type { QualityPreset } from '../core/settings';
import type { ProbeGrid } from '../levels/LevelView';
import { canvasTex, ParticlePool } from './Effects';

/** O que o ferimento diz sobre o sangue. `dealt` é a vida perdida, já sem a parte que a proteção segurou. */
export interface Wound { dealt: number; head: boolean; killed: boolean; armored: boolean }
/** Corpo que caiu: diz onde está o tronco quando para de se mexer. */
export interface Corpse { lying(out: P3): boolean }

/** Força do sangramento, de 0 (nada) a 2. */
export function bleed(w: Wound): number {
  if (!(w.dealt > 0)) return 0;
  return Math.min(2, Math.min(1, 0.25 + w.dealt / 70) * (w.head ? 1.5 : 1) * (w.killed ? 1.4 : 1) * (w.armored ? 0.35 : 1));
}
/** Manchas atrás do alvo; tiro que a proteção segurou não chega a manchar. */
export const splatsOf = (power: number): number => (power < 0.3 ? 0 : power < 1 ? 1 : power < 1.6 ? 2 : 3);

export function bloodLimits(q: Pick<QualityPreset, 'particles' | 'decals'>, reduce: boolean): { drops: number; mist: number; splats: number; pools: number } {
  const k = reduce ? 0.4 : 1;
  return { drops: Math.round(q.particles * 0.6 * k), mist: Math.round(q.particles * 0.15 * k), splats: Math.round(q.decals * 0.6 * k), pools: Math.max(3, Math.round(q.decals * 0.12 * k)) };
}

/** Folha 2 × 2, só o alfa importa: dois respingos que apontam para cima, um escorrido e uma poça. */
export const makeBloodTexture = (): CanvasTexture => canvasTex(512, (c, w) => {
  const S = w / 2, r = new Rng(41);
  const blob = (x: number, y: number, rad: number, rough: number, sy = 1): void => {
    const a = r.range(0, 6), b = r.range(0, 6);
    c.beginPath();
    for (let i = 0; i <= 48; i++) { const t = (i / 48) * Math.PI * 2, k = rad * (1 + rough * (Math.sin(t * 3 + a) * 0.5 + Math.sin(t * 5 + b) * 0.35 + Math.sin(t * 9 + a * b) * 0.25)); c.lineTo(x + Math.cos(t) * k, y + Math.sin(t) * k * sy); }
    c.fill();
  };
  c.fillStyle = '#fff';
  for (const cx of [S / 2, S * 1.5]) {
    c.globalAlpha = 0.95;
    blob(cx, S * 0.58, S * 0.13, 0.3, 1.25);
    // Gotas em leque, menores e mais compridas quanto mais longe.
    for (let i = 0; i < 46; i++) {
      const a = -Math.PI / 2 + (r.next() - 0.5) * (i % 4 ? 2 : 6), d = S * r.range(0.1, 0.34), k = S * r.range(0.008, 0.034) * (1 - d / S);
      c.globalAlpha = r.range(0.6, 0.95);
      c.save(); c.translate(cx + Math.cos(a) * d, S * 0.56 + Math.sin(a) * d); c.rotate(a + Math.PI / 2); blob(0, 0, k, 0.15, 1 + (d / S) * 4); c.restore();
    }
  }
  c.globalAlpha = 0.95;
  blob(S / 2, S * 1.36, S * 0.12, 0.35);
  for (let i = 0; i < 30; i++) { const a = r.range(0, 6.28), d = S * r.range(0.12, 0.3); c.globalAlpha = r.range(0.55, 0.95); blob(S / 2 + Math.cos(a) * d, S * 1.36 + Math.sin(a) * d * 0.8, S * r.range(0.006, 0.026), 0.2); }
  c.globalAlpha = 0.85; c.strokeStyle = '#fff'; c.lineCap = 'round';
  for (let i = 0; i < 6; i++) { const x = S * (0.4 + i * 0.04), y = S * (1.4 + r.range(0, 0.05)), e = y + S * r.range(0.08, 0.36); c.lineWidth = S * r.range(0.007, 0.014); c.beginPath(); c.moveTo(x, y); c.lineTo(x + S * r.range(-0.006, 0.006), e); c.stroke(); blob(x, e, S * 0.011, 0.1, 1.4); }
  c.globalAlpha = 1; c.filter = `blur(${S * 0.008}px)`;
  blob(S * 1.5, S * 1.5, S * 0.36, 0.17);
  for (let i = 0; i < 7; i++) { const a = r.range(0, 6.28); blob(S * 1.5 + Math.cos(a) * S * 0.3, S * 1.5 + Math.sin(a) * S * 0.3, S * r.range(0.05, 0.1), 0.2); }
});
const DRIP = 2, POOL = 3;

const FLAT = mask(G.WORLD);
/** Mancha não gruda no que abre, quebra ou rola: pararia no ar. */
const MOVES = mask(G.GATE, G.DOOR, G.GLASS, G.LOOSE);
const UP = new Vector3(0, 1, 0), X = new Vector3(1, 0, 0), ZERO = new Matrix4().makeScale(0, 0, 0);
const hit = newHit(), t = new Vector3(), b = new Vector3(), e = new Vector3(), o = new Vector3(), d = new Vector3(), n = new Vector3(), c = new Vector3(), m4 = new Matrix4();
const LIFT = 0.04;
const RIM = Array.from({ length: 8 }, (_, i) => [Math.cos((i * Math.PI) / 4), Math.sin((i * Math.PI) / 4)] as const);
const along = (at: P3, dir: P3, k: number): Vector3 => c.set(at.x + dir.x * k, at.y + dir.y * k, at.z + dir.z * k);
const rnd = (lo: number, hi: number): number => lo + Math.random() * (hi - lo);

/** O plano da superfície continua até este desvio do centro, sem parede nem degrau no caminho? */
function level(phys: PhysicsWorld, at: Vector3, nm: Vector3, x: number, y: number): boolean {
  const l = Math.hypot(x, y);
  o.copy(at).addScaledVector(nm, LIFT);
  e.copy(t).multiplyScalar(x / l).addScaledVector(b, y / l);
  if (phys.raycast(o.x, o.y, o.z, e.x, e.y, e.z, l, FLAT, hit)) return false;
  o.addScaledVector(e, l);
  return phys.raycast(o.x, o.y, o.z, -nm.x, -nm.y, -nm.z, LIFT * 2, FLAT, hit) && !!hit.tag.flat && Math.abs(hit.dist - LIFT) < 0.008 && hit.nx * nm.x + hit.ny * nm.y + hit.nz * nm.z > 0.99;
}
/** Encaixa um disco em superfície plana: perto de quina ele se afasta e encolhe. Move `at`; devolve o raio que coube, ou 0. */
export function fitStain(phys: PhysicsWorld, at: Vector3, nm: Vector3, r: number, min: number): number {
  t.crossVectors(Math.abs(nm.y) > 0.9 ? X : UP, nm).normalize();
  b.crossVectors(nm, t);
  for (; r >= min; r *= 0.85) {
    let x = 0, y = 0, bad = false;
    for (const [u, v] of RIM) if (!level(phys, at, nm, u * r, v * r) || (r > 0.25 && !level(phys, at, nm, u * r * 0.5, v * r * 0.5))) { bad = true; x -= u; y -= v; }
    if (!bad) return r;
    const l = Math.hypot(x, y) / (r * 0.35);
    if (l > 0.1 && level(phys, at, nm, x / l, y / l)) at.addScaledVector(t, x / l).addScaledVector(b, y / l);
  }
  return 0;
}

export interface BloodHost { scene: Scene; phys: PhysicsWorld; probes: Pick<ProbeGrid, 'sample'>; tex: { blob: Texture; puff: Texture; blood: Texture } }
const POOL_TIME = 11;
const RED = new Color(1.1, 0.024, 0.019), DRY = new Color(0.24, 0.006, 0.005), ink = new Color(), amb = Array.from({ length: 6 }, () => new Vector3());

/** Sangue: gotas e névoa no acerto, respingo atrás do alvo e poça sob o corpo. Tudo em quantidade fixa; o mais antigo dá lugar ao novo. */
export class Blood {
  readonly limits: ReturnType<typeof bloodLimits>;
  private readonly drops: ParticlePool;
  private readonly mist: ParticlePool;
  /** Primeiro as poças, depois os respingos. */
  readonly stains: InstancedMesh<PlaneGeometry, ShaderMaterial>;
  private readonly cell: InstancedBufferAttribute;
  private readonly ink: InstancedBufferAttribute;
  private readonly pools: { t: number; r: number; at: Matrix4 }[] = [];
  private poolI = 0;
  private splatI = 0;
  private readonly fallen: Corpse[] = [];
  private quiet = 0;

  constructor(private readonly host: BloodHost, quality: QualityPreset, reduce: boolean, private on: boolean) {
    const l = this.limits = bloodLimits(quality, reduce), size = l.pools + l.splats, geo = new PlaneGeometry(1, 1), fog = host.scene.fog as Fog | null;
    this.drops = new ParticlePool(l.drops, host.tex.blob, false, true, true);
    this.mist = new ParticlePool(l.mist, host.tex.puff, false, false);
    this.cell = new InstancedBufferAttribute(new Float32Array(size), 1);
    this.ink = new InstancedBufferAttribute(new Float32Array(size * 3), 3);
    geo.setAttribute('aCell', this.cell); geo.setAttribute('aInk', this.ink);
    this.stains = new InstancedMesh(geo, new ShaderMaterial({
      transparent: true, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -4, polygonOffsetUnits: -4,
      uniforms: { map: { value: host.tex.blood }, haze: { value: fog?.color ?? new Color() }, fog: { value: { x: fog?.near ?? 1e5, y: fog?.far ?? 2e5 } } },
      vertexShader: 'attribute float aCell; attribute vec3 aInk; varying vec2 u; varying float z; varying vec3 k; void main(){ k = aInk; u = (uv + vec2(mod(aCell, 2.0), 1.0 - floor(aCell * 0.5))) * 0.5; vec4 p = viewMatrix*instanceMatrix*vec4(position,1.0); z = -p.z; gl_Position = projectionMatrix*p; }',
// Borda fina mais clara, miolo espesso mais escuro.
      fragmentShader: 'uniform sampler2D map; uniform vec3 haze; uniform vec2 fog; varying vec2 u; varying float z; varying vec3 k; void main(){ float a = texture2D(map,u).a; gl_FragColor = vec4(mix(k*mix(1.5,0.75,smoothstep(0.3,0.95,a)), haze, smoothstep(fog.x,fog.y,z)), smoothstep(0.08,0.6,a)*0.93); }',
    }), size);
    this.stains.frustumCulled = false;
    this.stains.renderOrder = 2;
    for (let i = 0; i < l.pools; i++) this.pools.push({ t: POOL_TIME, r: 0, at: new Matrix4() });
    host.scene.add(this.drops.mesh, this.mist.mesh, this.stains);
    this.clear();
  }

  /** Vale na hora: desligar apaga o que existe. */
  enable(on: boolean): void { this.on = on; if (!on) this.clear(); }

  clear(): void {
    this.drops.clear(); this.mist.clear();
    for (let i = 0; i < this.stains.count; i++) this.stains.setMatrixAt(i, ZERO);
    this.stains.instanceMatrix.needsUpdate = true;
    for (const k of this.pools) k.t = POOL_TIME;
    this.fallen.length = 0;
    this.drops.mesh.visible = this.mist.mesh.visible = this.stains.visible = false;
  }

  /** `dir`: para onde ia o disparo. */
  hit(at: P3, dir: P3, w: Wound): void {
    const k = this.on ? bleed(w) : 0;
    if (k <= 0) return;
    const color = this.lit(RED, at), j = 0.7 + k * 0.6;
    for (let i = Math.round((k * this.limits.drops) / 4); i > 0; i--) {
      // Uma em cada três volta para quem atirou; o resto sai pelas costas.
      const back = i % 3 === 0, v = back ? -rnd(0.5, 1.8) : rnd(1.2, 4.6) * (0.7 + k * 0.3), from = along(at, dir, back ? -0.03 : 0.22);
      this.drops.emit(from, dir.x * v + rnd(-1.3, 1.3) * j, dir.y * v + rnd(-0.5, 1.8) * j, dir.z * v + rnd(-1.3, 1.3) * j, rnd(0.3, 0.65), rnd(0.08, 0.2), 0, 9.5, 0.9, color);
    }
    for (let i = Math.ceil((k * this.limits.mist) / 5); i > 0; i--) {
      const back = i % 3 === 0, v = back ? -0.5 : rnd(0.5, 1.8);
      this.mist.emit(along(at, dir, back ? -0.05 : 0.2), dir.x * v + rnd(-0.4, 0.4), dir.y * v + rnd(-0.1, 0.5), dir.z * v + rnd(-0.4, 0.4), rnd(0.22, 0.42), 0.1 + k * 0.04, 0.24 + k * 0.14, 1.6, 3, color);
    }
    for (let i = splatsOf(k); i > 0; i--) this.splat(at, dir, 1.8 + k, rnd(0.13, 0.2) + k * 0.09, 0.16);
  }

  /** Jogador ferido: só uma mancha pequena atrás dele, fora da mira. */
  self(at: P3, from: P3): void {
    if (!this.on || this.quiet > 0) return;
    this.quiet = 0.35;
    const x = at.x - from.x, z = at.z - from.z, l = Math.hypot(x, z) || 1;
    this.splat(at, { x: x / l, y: -0.15, z: z / l }, 1.6, rnd(0.09, 0.15), 0.3);
  }

  /** A poça só começa quando o corpo para, no lugar em que ele parou. */
  body(k: Corpse): void { if (this.on) this.fallen.push(k); }

  update(dt: number, cam: Parameters<ParticlePool['update']>[1]): void {
    if (!this.on) return;
    this.quiet -= dt;
    this.drops.mesh.visible = this.drops.update(dt, cam);
    this.mist.mesh.visible = this.mist.update(dt, cam);
    for (let i = this.fallen.length - 1; i >= 0; i--) if (this.fallen[i]!.lying(c)) { this.fallen.splice(i, 1); this.pool(c); }
    this.pools.forEach((k, i) => {
      if (k.t >= POOL_TIME) return;
      k.t = Math.min(POOL_TIME, k.t + dt);
      const f = 1 - (1 - k.t / POOL_TIME) ** 2.2, s = 2 * k.r * (0.18 + 0.82 * f);
      this.stains.setMatrixAt(i, m4.copy(k.at).scale(e.set(s, s, 1)));
      this.stains.instanceMatrix.needsUpdate = true;
    });
  }

  private pool(at: Vector3): void {
    if (!this.down(at, 0.9) || n.y < 0.9) return;
    const r = fitStain(this.host.phys, at, n, rnd(0.55, 0.72), 0.16);
    if (!r) return;
    const k = this.pools[this.poolI]!, a = rnd(0, 6.28);
    k.t = 0; k.r = r;
    this.lay(k.at, at, d.set(Math.cos(a), 0, Math.sin(a)));
    this.mark(this.poolI, POOL, at);
    this.poolI = (this.poolI + 1) % this.pools.length;
  }

  /** Mancha na parede logo atrás ou, sem parede perto, no chão adiante. */
  private splat(at: P3, dir: P3, reach: number, r: number, loose: number): void {
    const { phys } = this.host;
    d.set(dir.x + rnd(-loose, loose), dir.y + rnd(-loose, loose), dir.z + rnd(-loose, loose)).normalize();
    c.copy(at);
    if (phys.raycast(at.x, at.y, at.z, d.x, d.y, d.z, reach, FLAT, hit)) { if (!hit.tag.flat) return; n.set(hit.nx, hit.ny, hit.nz); c.addScaledVector(d, hit.dist); }
    else if (!this.down(c.addScaledVector(d, rnd(0.4, 0.55) * reach), 2.6)) return;
    if (!phys.clear(at.x, at.y, at.z, c.x + n.x * 0.05, c.y + n.y * 0.05, c.z + n.z * 0.05, MOVES)) return;
    const wall = Math.abs(n.y) < 0.5;
    if (!(r = fitStain(phys, c, n, r, 0.05))) return;
    const i = this.limits.pools + this.splatI;
    this.splatI = (this.splatI + 1) % this.limits.splats;
    // Na parede escorre para baixo; no chão aponta para onde o disparo ia.
    this.lay(m4, c, wall ? UP : d);
    this.stains.setMatrixAt(i, m4.scale(e.set(2 * r, 2 * r, 1)));
    this.mark(i, wall ? DRIP : Math.random() < 0.5 ? 0 : 1, c);
  }

  /** Leva o ponto ao piso logo abaixo e guarda a normal dele em `n`. */
  private down(at: Vector3, max: number): boolean {
    if (!this.host.phys.raycast(at.x, at.y + 0.05, at.z, 0, -1, 0, max, FLAT, hit) || !hit.tag.flat) return false;
    at.y += 0.05 - hit.dist;
    n.set(hit.nx, hit.ny, hit.nz);
    return true;
  }
  /** Matriz deitada na superfície de normal `n`, com o alto da figura virado para `to`. */
  private lay(out: Matrix4, at: Vector3, to: Vector3): void {
    b.copy(to).addScaledVector(n, -to.dot(n));
    if (b.lengthSq() < 1e-4) b.crossVectors(n, X);
    t.crossVectors(b.normalize(), n);
    out.makeBasis(t, b, n).setPosition(at.x + n.x * 0.004, at.y + n.y * 0.004, at.z + n.z * 0.004);
  }
  private mark(i: number, cell: number, at: Vector3): void {
    const k = this.lit(DRY, o.copy(at).addScaledVector(n, 0.5), n);
    this.cell.setX(i, cell); this.ink.setXYZ(i, k.r, k.g, k.b);
    this.cell.needsUpdate = this.ink.needsUpdate = this.stains.instanceMatrix.needsUpdate = this.stains.visible = true;
  }
  /** Cor sob a luz do lugar: a que chega à face de normal `nm` ou, solta no ar, a média de todos os lados. */
  private lit(color: Color, at: P3, nm?: Vector3): Color {
    this.host.probes.sample(at.x, at.y, at.z, amb);
    ink.setRGB(0, 0, 0);
    amb.forEach((a, i) => {
      const v = nm ? Math.max(0, (i < 2 ? nm.x : i < 4 ? nm.y : nm.z) * (i % 2 ? -1 : 1)) ** 2 : 1 / 6;
      ink.r += a.x * v; ink.g += a.y * v; ink.b += a.z * v;
    });
    return ink.multiply(color).multiplyScalar(1 / Math.PI);
  }

  dispose(): void { this.drops.dispose(); this.mist.dispose(); this.stains.geometry.dispose(); this.stains.material.dispose(); this.stains.dispose(); }
}
