import { AdditiveBlending, BufferAttribute, BufferGeometry, CanvasTexture, Color, CylinderGeometry, DoubleSide, InstancedBufferAttribute, InstancedMesh, Matrix4, MeshBasicMaterial, MeshStandardMaterial, NormalBlending, PlaneGeometry, PointLight, Points, Quaternion, Scene, ShaderMaterial, Vector3, type Camera, type Fog, type Texture } from 'three';
import type { P3 } from '../core/events';
import type { SurfaceKind } from '../core/physics';
import type { QualityPreset } from '../core/settings';
import type { ProbeGrid } from '../levels/LevelView';
import type { LevelEnv } from '../levels/types';
import { billows, litBy, rnd, Sprites } from './Sprites';

const m4 = new Matrix4(), q = new Quaternion(), q2 = new Quaternion(), p = new Vector3(), s = new Vector3(), z = new Vector3(0, 0, 1), n = new Vector3(), up = new Vector3(0, 1, 0), x3 = new Vector3(), z3 = new Vector3();
const ZERO = new Matrix4().makeScale(0, 0, 0);

export function canvasTex(size: number, draw: (c: CanvasRenderingContext2D, s: number) => void): CanvasTexture {
  const c = document.createElement('canvas');
  c.width = c.height = size;
  draw(c.getContext('2d')!, size);
  return new CanvasTexture(c);
}
const radial = (stops: readonly (readonly [number, string])[]): CanvasTexture => canvasTex(128, (c, w) => {
  const g = c.createRadialGradient(w / 2, w / 2, 0, w / 2, w / 2, w / 2);
  for (const [a, b] of stops) g.addColorStop(a, b);
  c.fillStyle = g; c.fillRect(0, 0, w, w);
});

export interface FxTextures { billow: Texture; blob: Texture; flash: Texture; tongue: Texture; hole: Texture; puff: Texture; scratch: Texture }
export function makeFxTextures(): FxTextures {
  return {
    billow: billows(),
    blob: radial([[0, 'rgba(0,0,0,.95)'], [0.35, 'rgba(0,0,0,.6)'], [1, 'rgba(0,0,0,0)']]),
    flash: canvasTex(256, (c, w) => {
      c.translate(w / 2, w / 2);
      const spike = (a: number, L: number, k: number, o: number): void => {
        c.save(); c.rotate(a);
        const g = c.createLinearGradient(0, 0, L, 0);
        g.addColorStop(0, `rgba(255,240,205,${o})`); g.addColorStop(0.35, `rgba(255,176,78,${o * 0.6})`); g.addColorStop(1, 'rgba(255,90,20,0)');
        c.fillStyle = g; c.beginPath(); c.moveTo(0, -k * 0.6); c.quadraticCurveTo(L * 0.45, -k, L, 0); c.quadraticCurveTo(L * 0.45, k, 0, k * 0.6); c.fill();
        c.restore();
      };
      const halo = c.createRadialGradient(0, 0, 0, 0, 0, w * 0.48);
      halo.addColorStop(0, 'rgba(255,170,80,.5)'); halo.addColorStop(0.4, 'rgba(255,110,35,.16)'); halo.addColorStop(1, 'rgba(255,80,20,0)');
      c.fillStyle = halo; c.fillRect(-w / 2, -w / 2, w, w);
      // Cinco línguas largas e, entre elas, riscos finos de comprimento irregular.
      for (let i = 0; i < 5; i++) spike((i / 5) * 6.283 + Math.sin(i * 5.1) * 0.25, w * (0.32 + 0.14 * Math.abs(Math.sin(i * 2.7))), w * 0.055, 0.9);
      for (let i = 0; i < 22; i++) spike((i / 22) * 6.283 + Math.sin(i * 9.7) * 0.14, w * (0.16 + 0.3 * Math.abs(Math.sin(i * 4.3))), w * 0.012, 0.65);
      const g = c.createRadialGradient(0, 0, 0, 0, 0, w * 0.2);
      g.addColorStop(0, 'rgba(255,255,240,1)'); g.addColorStop(0.35, 'rgba(255,232,170,.8)'); g.addColorStop(1, 'rgba(255,190,90,0)');
      c.fillStyle = g; c.fillRect(-w / 2, -w / 2, w, w);
    }),
    // Língua de fogo de perfil: nasce embaixo e afina para cima.
    tongue: canvasTex(128, (c, w) => {
      c.globalCompositeOperation = 'lighter';
      for (let i = 0; i < 34; i++) {
        const t = i / 33, x = w * (0.5 + Math.sin(i * 2.1) * 0.05 * t), y = w * (0.86 - 0.7 * t), r = w * (0.05 + 0.13 * Math.sin(Math.PI * Math.min(1, 0.2 + t * 0.8)));
        const g = c.createRadialGradient(x, y, 0, x, y, r), o = 0.42 * (1 - t) ** 0.8;
        g.addColorStop(0, `rgba(255,${Math.round(225 - 90 * t)},${Math.round(150 - 110 * t)},${o})`); g.addColorStop(1, 'rgba(255,90,20,0)');
        c.fillStyle = g; c.fillRect(0, 0, w, w);
      }
    }),
    hole: canvasTex(128, (c, w) => {
      c.translate(w / 2, w / 2);
      let g = c.createRadialGradient(0, 0, 4, 0, 0, w * 0.46);
      g.addColorStop(0, 'rgba(28,26,24,.85)'); g.addColorStop(0.25, 'rgba(120,115,108,.5)'); g.addColorStop(1, 'rgba(120,115,108,0)');
      c.fillStyle = g; c.beginPath();
      for (let i = 0; i <= 22; i++) { const a = (i / 22) * 6.283, r = w * (0.3 + 0.14 * Math.sin(i * 5.7) * Math.cos(i * 2.3)); c.lineTo(Math.cos(a) * r, Math.sin(a) * r); }
      c.fill();
      g = c.createRadialGradient(0, 0, 0, 0, 0, w * 0.13);
      g.addColorStop(0, 'rgba(4,4,4,1)'); g.addColorStop(0.7, 'rgba(10,9,8,.95)'); g.addColorStop(1, 'rgba(20,18,16,0)');
      c.fillStyle = g; c.beginPath(); c.arc(0, 0, w * 0.13, 0, 7); c.fill();
      c.strokeStyle = 'rgba(15,14,13,.55)'; c.lineWidth = 1.5;
      for (let i = 0; i < 6; i++) { const a = i * 1.13; c.beginPath(); c.moveTo(Math.cos(a) * w * 0.1, Math.sin(a) * w * 0.1); c.lineTo(Math.cos(a + 0.12) * w * (0.2 + (i % 3) * 0.07), Math.sin(a + 0.12) * w * (0.2 + (i % 3) * 0.07)); c.stroke(); }
    }),
    scratch: canvasTex(128, (c, w) => {
      c.lineCap = 'round';
      for (const [dy, len, k] of [[0, 0.44, 1], [-0.045, 0.3, 0.6], [0.05, 0.22, 0.45]] as const) {
        const y = w * (0.5 + dy);
        const g = c.createLinearGradient(w * (0.5 - len), 0, w * (0.5 + len), 0);
        g.addColorStop(0, 'rgba(18,17,16,0)'); g.addColorStop(0.3, `rgba(18,17,16,${0.9 * k})`); g.addColorStop(0.75, `rgba(18,17,16,${0.8 * k})`); g.addColorStop(1, 'rgba(18,17,16,0)');
        c.strokeStyle = g; c.lineWidth = w * 0.03 * k;
        c.beginPath(); c.moveTo(w * (0.5 - len), y + w * 0.02); c.quadraticCurveTo(w * 0.5, y - w * 0.03, w * (0.5 + len), y + w * 0.01); c.stroke();
        c.strokeStyle = `rgba(205,200,190,${0.4 * k})`; c.lineWidth = w * 0.01;
        c.beginPath(); c.moveTo(w * (0.55 - len), y + w * 0.035); c.quadraticCurveTo(w * 0.5, y - w * 0.012, w * (0.45 + len), y + w * 0.025); c.stroke();
      }
    }),
    puff: canvasTex(128, (c, w) => {
      for (let i = 0; i < 26; i++) {
        const a = i * 2.4, r = Math.sqrt(i / 26) * w * 0.27, x = w / 2 + Math.cos(a) * r, y = w / 2 + Math.sin(a) * r, k = w * 0.2;
        const g = c.createRadialGradient(x, y, 0, x, y, k);
        g.addColorStop(0, 'rgba(255,255,255,.17)'); g.addColorStop(1, 'rgba(255,255,255,0)');
        c.fillStyle = g; c.fillRect(0, 0, w, w);
      }
    }),
  };
}

interface Part { life: number; max: number; x: number; y: number; z: number; vx: number; vy: number; vz: number; g: number; size: number; grow: number; drag: number }

/** Partículas em pool fixo: nenhuma alocação durante a partida. */
export class ParticlePool {
  readonly mesh: InstancedMesh;
  private readonly parts: Part[] = [];
  private readonly alpha: InstancedBufferAttribute;
  private readonly color: InstancedBufferAttribute;
  private next = 0;
  constructor(readonly size: number, tex: Texture, additive: boolean, private readonly streak: boolean, /** Risco sempre de frente para a câmera, mesmo voando na direção dela. */ private readonly facing = false) {
    const geo = new PlaneGeometry(1, 1);
    this.alpha = new InstancedBufferAttribute(new Float32Array(size), 1);
    this.color = new InstancedBufferAttribute(new Float32Array(size * 3), 3);
    geo.setAttribute('aAlpha', this.alpha); geo.setAttribute('aColor', this.color);
    const mat = new ShaderMaterial({ transparent: true, depthWrite: false, side: DoubleSide, blending: additive ? AdditiveBlending : NormalBlending, uniforms: { map: { value: tex } },
      vertexShader: 'attribute float aAlpha; attribute vec3 aColor; varying vec2 u; varying float a; varying vec3 c; void main(){ u=uv; a=aAlpha; c=aColor; gl_Position = projectionMatrix*viewMatrix*instanceMatrix*vec4(position,1.0); }',
      fragmentShader: 'uniform sampler2D map; varying vec2 u; varying float a; varying vec3 c; void main(){ vec4 t = texture2D(map,u); gl_FragColor = vec4(c, t.a*a); }' });
    this.mesh = new InstancedMesh(geo, mat, size);
    this.mesh.frustumCulled = false;
    for (let i = 0; i < size; i++) { this.parts.push({ life: 0, max: 1, x: 0, y: 0, z: 0, vx: 0, vy: 0, vz: 0, g: 0, size: 0, grow: 0, drag: 0 }); this.mesh.setMatrixAt(i, ZERO); }
  }
  emit(o: P3, vx: number, vy: number, vz: number, life: number, size: number, grow: number, g: number, drag: number, c: Color): void {
    const i = this.next;
    this.next = (this.next + 1) % this.size;
    const a = this.parts[i]!;
    a.life = a.max = life; a.x = o.x; a.y = o.y; a.z = o.z; a.vx = vx; a.vy = vy; a.vz = vz; a.g = g; a.size = size; a.grow = grow; a.drag = drag;
    this.color.setXYZ(i, c.r, c.g, c.b);
    this.color.needsUpdate = true;
  }
  /** Verdadeiro enquanto houver alguma viva. */
  update(dt: number, cam: Camera): boolean {
    let any = false;
    this.parts.forEach((a, i) => {
      if (a.life <= 0) return;
      any = true;
      a.life -= dt;
      if (a.life <= 0) { this.mesh.setMatrixAt(i, ZERO); this.alpha.setX(i, 0); return; }
      const d = Math.exp(-a.drag * dt);
      a.vx *= d; a.vz *= d; a.vy = a.vy * d - a.g * dt;
      a.x += a.vx * dt; a.y += a.vy * dt; a.z += a.vz * dt;
      const t = 1 - a.life / a.max, k = a.size + a.grow * t;
      p.set(a.x, a.y, a.z);
      if (this.facing) {
        z3.copy(cam.position).sub(p).normalize();
        n.set(a.vx, a.vy, a.vz).addScaledVector(z3, -(a.vx * z3.x + a.vy * z3.y + a.vz * z3.z));
        const l = n.length();
        if (l > 0.01) n.divideScalar(l); else n.copy(up).applyQuaternion(cam.quaternion);
        q.setFromRotationMatrix(m4.makeBasis(x3.crossVectors(n, z3), n, z3));
        s.set(k * 0.3, k * 0.45 + l * 0.026, 1);
      } else if (this.streak) {
        n.set(a.vx, a.vy, a.vz);
        const l = n.length();
        q.setFromUnitVectors(up, n.divideScalar(l || 1));
        s.set(k * 0.18, k + l * 0.022, 1);
      } else { q.copy(cam.quaternion); s.setScalar(k); }
      this.mesh.setMatrixAt(i, m4.compose(p, q, s));
      this.alpha.setX(i, this.streak ? 1 - t : (1 - t) * Math.min(1, t * 12));
    });
    if (any) { this.mesh.instanceMatrix.needsUpdate = true; this.alpha.needsUpdate = true; }
    return any;
  }
  clear(): void { this.parts.forEach((a, i) => { a.life = 0; this.mesh.setMatrixAt(i, ZERO); }); this.mesh.instanceMatrix.needsUpdate = true; }
  dispose(): void { this.mesh.geometry.dispose(); (this.mesh.material as ShaderMaterial).dispose(); this.mesh.dispose(); }
}

const DUST: Record<SurfaceKind, number> = { concrete: 0x9a958c, metal: 0x8a8d90, wood: 0x9a7a55, dirt: 0x6a5a44, glass: 0xb8d4dc };
/** Lascas soltas pelo tiro; metal e concreto soltam também fagulhas. */
const GRIT: Record<SurfaceKind, number> = { concrete: 9, metal: 2, wood: 10, dirt: 12, glass: 12 };
const SPARKS: Record<SurfaceKind, number> = { concrete: 4, metal: 16, wood: 0, dirt: 0, glass: 2 };
const MUZZLE_LIGHT = 0xffb060, MUZZLE_FADE = 28;
const c1 = new Color(), c2 = new Color(), amb = Array.from({ length: 6 }, () => new Vector3());

export class Effects {
  private readonly smoke: Sprites;
  private readonly fire: Sprites;
  private readonly sparks: Sprites;
  private readonly grit: ParticlePool;
  private readonly decals: InstancedMesh;
  private decalI = 0;
  private readonly scratches: InstancedMesh;
  private scratchI = 0;
  private readonly tracers: InstancedMesh;
  private readonly tr: { a: Vector3; b: Vector3; t: number; d: number; on: boolean }[] = [];
  private trI = 0;
  private readonly shells: InstancedMesh;
  private readonly sh: { p: Vector3; v: Vector3; r: number; w: number; t: number; floor: number }[] = [];
  private shI = 0;
  private readonly lights: PointLight[] = [];
  private readonly fade = [MUZZLE_FADE, MUZZLE_FADE];
  private ambient: Points | null = null;
  private readonly fxScale: number;

  constructor(private readonly scene: Scene, tex: FxTextures, quality: QualityPreset, env: LevelEnv, private readonly probes: ProbeGrid, private readonly reduce: boolean) {
    this.fxScale = reduce ? 0.4 : 0.5 + 0.5 * Math.min(1, quality.particles / 420);
    const fog = scene.fog as Fog | null, pool = (k: number): number => Math.max(40, Math.round(quality.particles * k * (reduce ? 0.4 : 1)));
    this.smoke = new Sprites(pool(0.8), tex.billow, 'smoke', fog);
    this.fire = new Sprites(pool(0.2), tex.billow, 'fire', fog);
    this.sparks = new Sprites(pool(1), null, 'spark', fog);
    this.grit = new ParticlePool(pool(0.8), tex.blob, false, true, true);
    this.decals = new InstancedMesh(new PlaneGeometry(1, 1), new MeshBasicMaterial({ map: tex.hole, transparent: true, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -4, polygonOffsetUnits: -4, color: 0x9a9a9a }), quality.decals);
    this.scratches = new InstancedMesh(new PlaneGeometry(1, 1), new MeshBasicMaterial({ map: tex.scratch, transparent: true, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -4, polygonOffsetUnits: -4 }), 16);
    // Apagado na cauda e em brasa na ponta.
    const streak = new CylinderGeometry(0.5, 0.2, 1, 5, 1, true), at = streak.getAttribute('position');
    streak.setAttribute('color', new BufferAttribute(Float32Array.from({ length: at.count * 3 }, (_, i) => at.getY(Math.floor(i / 3)) > 0 ? 1 : 0), 3));
    this.tracers = new InstancedMesh(streak, new MeshBasicMaterial({ color: new Color(0xffc478).multiplyScalar(reduce ? 1 : 3), vertexColors: true, transparent: true, opacity: 0.8, blending: AdditiveBlending, depthWrite: false }), 24);
    this.shells = new InstancedMesh(new CylinderGeometry(0.0045, 0.0045, 0.022, 6), new MeshStandardMaterial({ color: 0xc9a04a, metalness: 0.9, roughness: 0.35, emissive: 0x3a2a0c }), 20);
    for (const im of [this.decals, this.scratches, this.tracers, this.shells]) { im.frustumCulled = false; for (let i = 0; i < im.count; i++) im.setMatrixAt(i, ZERO); scene.add(im); }
    this.decals.renderOrder = this.scratches.renderOrder = 2;
    for (let i = 0; i < 24; i++) this.tr.push({ a: new Vector3(), b: new Vector3(), t: 0, d: 0, on: false });
    for (let i = 0; i < 20; i++) this.sh.push({ p: new Vector3(), v: new Vector3(), r: 0, w: 0, t: 0, floor: 0 });
    scene.add(this.smoke.mesh, this.fire.mesh, this.sparks.mesh, this.grit.mesh);
    // Sempre na cena, com intensidade zero, para não recompilar shaders ao atirar.
    for (let i = 0; i < 2; i++) { const l = new PointLight(MUZZLE_LIGHT, 0, 11, 2); this.lights.push(l); scene.add(l); }
    if (env.particles !== 'none' && !reduce) this.buildAmbient(env.particles, quality);
  }

  private buildAmbient(kind: LevelEnv['particles'], quality: QualityPreset): void {
    const N = kind === 'rain' ? quality.particles * 5 : quality.particles * 2;
    const pos = new Float32Array(N * 3), rnd = new Float32Array(N);
    for (let i = 0; i < N; i++) { pos[i * 3] = Math.random() * 24; pos[i * 3 + 1] = Math.random() * 9; pos[i * 3 + 2] = Math.random() * 24; rnd[i] = Math.random(); }
    const g = new BufferGeometry();
    g.setAttribute('position', new BufferAttribute(pos, 3)); g.setAttribute('r', new BufferAttribute(rnd, 1));
    const fall = kind === 'rain' ? 9 : kind === 'ash' ? 0.35 : 0.05;
    const m = new ShaderMaterial({ transparent: true, depthWrite: false, uniforms: { t: { value: 0 }, eye: { value: new Vector3() }, c: { value: new Color(kind === 'dust' ? 0xffe6c0 : kind === 'ash' ? 0x3c3f42 : 0xaebccc) }, o: { value: kind === 'dust' ? 0.35 : 0.5 }, h: { value: 700 } },
      vertexShader: `attribute float r; uniform float t; uniform float h; uniform vec3 eye; varying float a;
        void main(){ vec3 B = vec3(24.0,9.0,24.0); vec3 w = position + vec3(sin(t*0.13+r*40.0)*0.8 + t*0.12*r, -t*${fall.toFixed(2)}*(0.5+r), cos(t*0.11+r*30.0)*0.8);
        w = mod(w - eye + B*0.5, B) - B*0.5 + eye; vec4 v = viewMatrix*vec4(w,1.0); float d = -v.z; a = smoothstep(0.4,1.6,d)*(1.0-smoothstep(8.0,12.0,d))*(0.4+0.6*r);
        gl_Position = projectionMatrix*v; gl_PointSize = (${kind === 'ash' ? '0.016' : '0.009'}*(0.5+r))*h/max(d,0.2); }`,
      fragmentShader: 'uniform vec3 c; uniform float o; varying float a; void main(){ float d = length(gl_PointCoord-0.5); gl_FragColor = vec4(c, a*o*smoothstep(0.5,0.15,d)); }' });
    this.ambient = new Points(g, m);
    this.ambient.frustumCulled = false;
    this.scene.add(this.ambient);
  }

  /** Cor `hex` sob a luz de `at`. */
  private lit(at: P3, hex: number, gain = 1): Color {
    this.probes.sample(at.x, at.y, at.z, amb);
    return litBy(amb, c2.setHex(hex), gain, c1);
  }

  /** `blade`: risco e fagulhas de faca no lugar do buraco de bala. */
  impact(at: P3, nm: P3, surface: SurfaceKind, blade = false): void {
    const k = this.fxScale * (blade ? 0.5 : 1), o = { x: at.x + nm.x * 0.03, y: at.y + nm.y * 0.03, z: at.z + nm.z * 0.03 };
    this.lit(o, DUST[surface]);
    const dusty = surface === 'metal' || surface === 'glass' ? 0.5 : 1;
    // Jato que sai reto do furo e, em volta, a poeira que fica no ar.
    for (let i = 0; i < 5 * k * dusty; i++) { const v = rnd(1.5, 4.5); this.smoke.emit(o, [nm.x * v + rnd(-0.4, 0.4), nm.y * v + rnd(-0.2, 0.5), nm.z * v + rnd(-0.4, 0.4)], rnd(0.25, 0.55), 0.05, rnd(0.2, 0.42), c1, { drag: 5, alpha: 0.6, spin: rnd(-2, 2) }); }
    for (let i = 0; i < 4 * k * dusty; i++) this.smoke.emit(o, [nm.x * 0.7 + rnd(-0.5, 0.5), nm.y * 0.7 + rnd(-0.1, 0.5), nm.z * 0.7 + rnd(-0.5, 0.5)], rnd(0.8, 1.6), 0.1, rnd(0.35, 0.7), c1, { drag: 2.4, g: 0.12, alpha: 0.32, spin: rnd(-1, 1) });
    c1.multiplyScalar(surface === 'glass' ? 1.6 : 0.6);
    for (let i = 0; i < GRIT[surface] * k; i++) { const v = rnd(1, 4.5); this.grit.emit(o, nm.x * v + rnd(-1.6, 1.6), nm.y * v + rnd(-0.4, 2.4), nm.z * v + rnd(-1.6, 1.6), rnd(0.3, 0.7), rnd(0.02, 0.05), 0, 11, 0.8, c1); }
    c1.setHex(0xffa04a).multiplyScalar(this.reduce ? 1 : 4);
    for (let i = 0; i < SPARKS[surface] * k; i++) { const v = rnd(2, 8); this.sparks.emit(o, [nm.x * v + rnd(-3, 3), nm.y * v + rnd(-1, 3.5), nm.z * v + rnd(-3, 3)], rnd(0.12, 0.5), rnd(0.012, 0.024), 0, c1, { g: 12, drag: 1.6, cool: 0.7 }); }
    if (surface === 'metal' && !this.reduce) this.fire.emit(o, [0, 0, 0], 0.07, 0.16, 0.14, c1);
    n.set(nm.x, nm.y, nm.z);
    p.set(at.x, at.y, at.z).addScaledVector(n, 0.004);
    q.setFromUnitVectors(z, n);
    if (blade) {
      q.multiply(q2.setFromAxisAngle(z, (Math.random() < 0.5 ? -1 : 1) * (0.25 + Math.random() * 0.5)));
      this.scratches.setMatrixAt(this.scratchI, m4.compose(p, q, s.set(0.2 + Math.random() * 0.08, 0.14, 1)));
      this.scratchI = (this.scratchI + 1) % this.scratches.count;
      this.scratches.instanceMatrix.needsUpdate = true;
      return;
    }
    this.decals.setMatrixAt(this.decalI, m4.compose(p, q, s.setScalar(0.09 + Math.random() * 0.05)));
    this.decalI = (this.decalI + 1) % this.decals.count;
    this.decals.instanceMatrix.needsUpdate = true;
  }

  /** Fagulha elétrica solta. */
  spark(at: P3): void {
    c1.setHex(0xffd890).multiplyScalar(this.reduce ? 1 : 3);
    for (let i = 0; i < 12 * this.fxScale; i++) this.sparks.emit(at, [rnd(-1.8, 1.8), rnd(-0.6, 1), rnd(-1.8, 1.8)], rnd(0.25, 0.75), rnd(0.012, 0.022), 0, c1, { g: 10, drag: 0.8, cool: 0.6 });
  }

  /** Ar saindo com pressão: um sopro curto por chamada. */
  puff(at: P3, dir: P3, power: number, tint = 0xb9b4aa): void {
    this.lit(at, tint);
    const v = 2.4 * power, j = (): number => rnd(-0.35, 0.35) * power;
    this.smoke.emit(at, [dir.x * v + j(), dir.y * v + j() * 0.5, dir.z * v + j()], rnd(0.35, 0.75), 0.06, 0.35 + 0.35 * power, c1, { g: 0.2, drag: 3.2, alpha: 0.6, spin: rnd(-1.5, 1.5) });
  }

  /** Acerto em inimigo: fragmentos da proteção e poeira do tecido. */
  bodyHit(at: P3, armored: boolean, head: boolean): void {
    c1.setHex(armored ? 0xffb050 : 0xc0a890).multiplyScalar(armored && !this.reduce ? 3 : 0.6);
    for (let i = 0; i < (armored ? 14 : 6) * (head ? 1.5 : 1) * this.fxScale; i++) this.sparks.emit(at, [rnd(-2.6, 2.6), rnd(-0.4, 3.2), rnd(-2.6, 2.6)], rnd(0.12, 0.38), rnd(0.01, 0.02), 0, c1, { g: 9, drag: 1.5, cool: 0.6 });
    this.lit(at, 0x6a5a50);
    for (let i = 0; i < 6 * this.fxScale; i++) this.smoke.emit(at, [rnd(-0.6, 0.6), rnd(0, 0.7), rnd(-0.6, 0.6)], rnd(0.35, 0.75), 0.08, rnd(0.25, 0.45), c1, { g: 0.3, drag: 3, alpha: 0.45, spin: rnd(-1.5, 1.5) });
  }

  tracer(a: Vector3, b: P3): void {
    const t = this.tr[this.trI]!;
    this.trI = (this.trI + 1) % this.tr.length;
    t.a.copy(a); t.b.set(b.x, b.y, b.z); t.t = 0; t.d = t.a.distanceTo(t.b); t.on = t.d > 2;
  }

  /** Clarão nas superfícies. Um tiro não apaga a luz mais forte de uma explosão. */
  light(at: P3, i: 0 | 1, power: number, color = MUZZLE_LIGHT, fade = MUZZLE_FADE): void {
    const l = this.lights[i]!;
    if (l.intensity > 26 * power) return;
    l.position.set(at.x, at.y, at.z);
    l.color.setHex(color);
    l.intensity = 26 * power;
    // Explosão ilumina mais longe que um disparo.
    l.distance = power > 2 ? 20 : 11;
    this.fade[i] = fade;
  }

  /** Disparo para `dir`. `0` é o jogador: a chama dele fica no `ViewModel`, e aqui saem só fumaça e fagulhas. */
  muzzle(at: P3, i: 0 | 1, power: number, dir: P3): void {
    this.light(at, i, power);
    const k = this.fxScale;
    if (i === 1) {
      c1.setRGB(1, 0.42, 0.12).multiplyScalar(this.reduce ? 0.8 : 2.4);
      this.fire.emit(at, [0, 0, 0], 0.06, 0.26 * power, 0.12, c1);
      for (let j = 1; j <= 4 * k; j++) this.fire.emit({ x: at.x + dir.x * j * 0.07, y: at.y + dir.y * j * 0.07, z: at.z + dir.z * j * 0.07 }, [dir.x * 3, dir.y * 3, dir.z * 3], 0.07, (0.24 - j * 0.035) * power, 0.06, c1);
    }
    c1.setHex(0xffa04a).multiplyScalar(this.reduce ? 1 : 3);
    for (let j = 0; j < 5 * k * power; j++) { const v = rnd(5, 13); this.sparks.emit(at, [dir.x * v + rnd(-1.6, 1.6), dir.y * v + rnd(-1.2, 1.6), dir.z * v + rnd(-1.6, 1.6)], rnd(0.05, 0.18), rnd(0.006, 0.013), 0, c1, { g: 6, drag: 3, cool: 0.5 }); }
    if (this.reduce) return;
    this.lit(at, 0xa8a8a6);
    for (let j = 0; j < 3 * k; j++) { const v = rnd(0.6, 2.6); this.smoke.emit(at, [dir.x * v + rnd(-0.2, 0.2), dir.y * v + rnd(0.1, 0.4), dir.z * v + rnd(-0.2, 0.2)], rnd(0.4, 0.95), 0.05, rnd(0.22, 0.45), c1, { g: -0.25, drag: 2.8, alpha: 0.24, spin: rnd(-1.5, 1.5) }); }
  }

  shell(at: Vector3, right: Vector3, floorY: number): void {
    const a = this.sh[this.shI]!;
    this.shI = (this.shI + 1) % this.sh.length;
    a.p.copy(at); a.v.copy(right).multiplyScalar(1.6 + Math.random()).add(p.set(0, 1.6 + Math.random(), 0)); a.r = Math.random() * 6; a.w = 14 + Math.random() * 16; a.t = 4; a.floor = floorY + 0.006;
  }

  update(dt: number, time: number, cam: Camera, viewH: number): void {
    this.smoke.update(dt); this.fire.update(dt); this.sparks.update(dt); this.grit.update(dt, cam);
    this.lights.forEach((l, i) => { l.intensity = l.intensity < 0.05 ? 0 : l.intensity * Math.exp(-this.fade[i]! * dt); });
    let dirty = false;
    this.tr.forEach((t, i) => {
      if (!t.on) return;
      dirty = true;
      t.t += dt * 190;
      const len = Math.min(5, t.d * 0.4), head = Math.min(t.d, t.t), tail = Math.max(0, head - len);
      if (t.t - len > t.d) { t.on = false; this.tracers.setMatrixAt(i, ZERO); return; }
      n.copy(t.b).sub(t.a).divideScalar(t.d);
      p.copy(t.a).addScaledVector(n, (head + tail) / 2);
      q.setFromUnitVectors(up, n);
      // Longe, engrossa o bastante para não sumir entre os pixels.
      const wide = Math.min(0.05, Math.max(0.014, p.distanceTo(cam.position) * 0.0013));
      this.tracers.setMatrixAt(i, m4.compose(p, q, s.set(wide, Math.max(0.01, head - tail), wide)));
    });
    if (dirty) this.tracers.instanceMatrix.needsUpdate = true;
    dirty = false;
    this.sh.forEach((a, i) => {
      if (a.t <= 0) return;
      dirty = true;
      a.t -= dt;
      a.v.y -= 11 * dt;
      a.p.addScaledVector(a.v, dt);
      if (a.p.y < a.floor) { a.p.y = a.floor; a.v.multiplyScalar(0.4); a.v.y = Math.abs(a.v.y) * 0.5; a.w *= 0.5; }
      a.r += a.w * dt;
      q.setFromAxisAngle(n.set(0.3, 0.2, 1).normalize(), a.r);
      this.shells.setMatrixAt(i, a.t <= 0 ? ZERO : m4.compose(a.p, q, s.setScalar(1)));
    });
    if (dirty) this.shells.instanceMatrix.needsUpdate = true;
    if (this.ambient) { const u = (this.ambient.material as ShaderMaterial).uniforms; u.t!.value = time; (u.eye!.value as Vector3).copy(cam.position); u.h!.value = viewH; }
  }

  dispose(): void {
    this.smoke.dispose(); this.fire.dispose(); this.sparks.dispose(); this.grit.dispose();
    for (const im of [this.decals, this.scratches, this.tracers, this.shells]) { im.geometry.dispose(); (im.material as MeshBasicMaterial).dispose(); im.dispose(); }
    if (this.ambient) { this.ambient.geometry.dispose(); (this.ambient.material as ShaderMaterial).dispose(); }
  }
}
