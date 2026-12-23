import { AdditiveBlending, BufferAttribute, BufferGeometry, CanvasTexture, Color, CylinderGeometry, DoubleSide, InstancedBufferAttribute, InstancedMesh, Matrix4, MeshBasicMaterial, MeshStandardMaterial, NormalBlending, PlaneGeometry, PointLight, Points, Quaternion, Scene, ShaderMaterial, Vector3, type Camera, type Texture } from 'three';
import type { P3 } from '../core/events';
import type { SurfaceKind } from '../core/physics';
import type { QualityPreset } from '../core/settings';
import type { LevelEnv } from '../levels/types';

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

export interface FxTextures { blob: Texture; flash: Texture; hole: Texture; puff: Texture; scratch: Texture }
export function makeFxTextures(): FxTextures {
  return {
    blob: radial([[0, 'rgba(0,0,0,.95)'], [0.35, 'rgba(0,0,0,.6)'], [1, 'rgba(0,0,0,0)']]),
    flash: canvasTex(256, (c, w) => {
      c.translate(w / 2, w / 2);
      for (let i = 0; i < 9; i++) {
        c.rotate((Math.PI * 2) / 9 + (i % 3) * 0.12);
        const L = w * (0.24 + ((i * 7) % 5) * 0.05);
        const g = c.createLinearGradient(0, 0, L, 0);
        g.addColorStop(0, 'rgba(255,240,205,.95)'); g.addColorStop(0.4, 'rgba(255,170,70,.55)'); g.addColorStop(1, 'rgba(255,90,20,0)');
        c.fillStyle = g; c.beginPath(); c.moveTo(0, -w * 0.035); c.quadraticCurveTo(L * 0.5, -w * 0.05, L, 0); c.quadraticCurveTo(L * 0.5, w * 0.05, 0, w * 0.035); c.fill();
      }
      const g = c.createRadialGradient(0, 0, 0, 0, 0, w * 0.2);
      g.addColorStop(0, 'rgba(255,255,240,1)'); g.addColorStop(1, 'rgba(255,190,90,0)');
      c.fillStyle = g; c.fillRect(-w / 2, -w / 2, w, w);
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
const c1 = new Color();

export class Effects {
  private readonly smoke: ParticlePool;
  private readonly sparks: ParticlePool;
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
  private ambient: Points | null = null;
  private readonly fxScale: number;

  constructor(private readonly scene: Scene, tex: FxTextures, quality: QualityPreset, env: LevelEnv, reduce: boolean) {
    this.fxScale = reduce ? 0.4 : 1;
    const N = Math.round(quality.particles * this.fxScale);
    this.smoke = new ParticlePool(Math.max(40, Math.round(N * 0.45)), tex.puff, false, false);
    this.sparks = new ParticlePool(Math.max(40, Math.round(N * 0.55)), tex.blob, true, true);
    this.decals = new InstancedMesh(new PlaneGeometry(1, 1), new MeshBasicMaterial({ map: tex.hole, transparent: true, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -4, polygonOffsetUnits: -4, color: 0x9a9a9a }), quality.decals);
    this.scratches = new InstancedMesh(new PlaneGeometry(1, 1), new MeshBasicMaterial({ map: tex.scratch, transparent: true, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -4, polygonOffsetUnits: -4 }), 16);
    this.tracers = new InstancedMesh(new CylinderGeometry(0.5, 0.5, 1, 5, 1, true), new MeshBasicMaterial({ color: 0xffcf8a, transparent: true, opacity: 0.75, blending: AdditiveBlending, depthWrite: false }), 24);
    this.shells = new InstancedMesh(new CylinderGeometry(0.0045, 0.0045, 0.022, 6), new MeshStandardMaterial({ color: 0xc9a04a, metalness: 0.9, roughness: 0.35, emissive: 0x3a2a0c }), 20);
    for (const im of [this.decals, this.scratches, this.tracers, this.shells]) { im.frustumCulled = false; for (let i = 0; i < im.count; i++) im.setMatrixAt(i, ZERO); scene.add(im); }
    this.decals.renderOrder = this.scratches.renderOrder = 2;
    for (let i = 0; i < 24; i++) this.tr.push({ a: new Vector3(), b: new Vector3(), t: 0, d: 0, on: false });
    for (let i = 0; i < 20; i++) this.sh.push({ p: new Vector3(), v: new Vector3(), r: 0, w: 0, t: 0, floor: 0 });
    scene.add(this.smoke.mesh, this.sparks.mesh);
    // Sempre na cena, com intensidade zero, para não recompilar shaders ao atirar.
    for (let i = 0; i < 2; i++) { const l = new PointLight(0xffb060, 0, 11, 2); this.lights.push(l); scene.add(l); }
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

  /** `blade`: risco e fagulhas de faca no lugar do buraco de bala. */
  impact(at: P3, nm: P3, surface: SurfaceKind, blade = false): void {
    const k = this.fxScale * (blade ? 0.5 : 1);
    c1.set(DUST[surface]);
    for (let i = 0; i < 4 * k; i++) this.smoke.emit(at, nm.x * (0.5 + Math.random()) + (Math.random() - 0.5) * 0.7, nm.y * 0.8 + Math.random() * 0.6, nm.z * (0.5 + Math.random()) + (Math.random() - 0.5) * 0.7, 0.45 + Math.random() * 0.5, 0.06, 0.38, 0.4, 2.5, c1);
    c1.setHex(surface === 'metal' ? 0xffc070 : 0xd8a060);
    for (let i = 0; i < (surface === 'metal' ? 9 : 4) * k; i++) this.sparks.emit(at, nm.x * 3 + (Math.random() - 0.5) * 5, nm.y * 3 + Math.random() * 3, nm.z * 3 + (Math.random() - 0.5) * 5, 0.12 + Math.random() * 0.28, 0.03, 0, 11, 1.2, c1);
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
    c1.setHex(0xffd890);
    for (let i = 0; i < 6 * this.fxScale; i++) this.sparks.emit(at, (Math.random() - 0.5) * 3, Math.random() * 1.2 - 0.6, (Math.random() - 0.5) * 3, 0.25 + Math.random() * 0.4, 0.03, 0, 10, 0.8, c1);
  }

  /** Ar saindo com pressão: um sopro curto por chamada. */
  puff(at: P3, dir: P3, power: number, tint = 0xb9b4aa): void {
    c1.setHex(tint);
    const v = 2.4 * power, j = (): number => (Math.random() - 0.5) * 0.7 * power;
    this.smoke.emit(at, dir.x * v + j(), dir.y * v + j() * 0.5, dir.z * v + j(), 0.3 + Math.random() * 0.35, 0.05, 0.3 + 0.3 * power, 0.2, 3.2, c1);
  }

  /** Acerto em inimigo: fragmentos da proteção e poeira do tecido. */
  bodyHit(at: P3, armored: boolean, head: boolean): void {
    c1.setHex(armored ? 0xffd08a : 0xc0a890);
    for (let i = 0; i < (head ? 12 : 7) * this.fxScale; i++) this.sparks.emit(at, (Math.random() - 0.5) * 4.5, Math.random() * 3, (Math.random() - 0.5) * 4.5, 0.12 + Math.random() * 0.22, 0.025, 0, 9, 1.5, c1);
    c1.setHex(0x5a4a42);
    for (let i = 0; i < 4 * this.fxScale; i++) this.smoke.emit(at, (Math.random() - 0.5) * 0.9, Math.random() * 0.6, (Math.random() - 0.5) * 0.9, 0.35 + Math.random() * 0.3, 0.08, 0.3, 0.6, 3, c1);
  }

  tracer(a: Vector3, b: P3): void {
    const t = this.tr[this.trI]!;
    this.trI = (this.trI + 1) % this.tr.length;
    t.a.copy(a); t.b.set(b.x, b.y, b.z); t.t = 0; t.d = t.a.distanceTo(t.b); t.on = t.d > 2;
  }

  muzzle(at: P3, i: 0 | 1, power: number): void {
    const l = this.lights[i]!;
    l.position.set(at.x, at.y, at.z);
    l.intensity = 26 * power;
    c1.setHex(0x9a9a98);
    if (this.fxScale === 1) this.smoke.emit(at, (Math.random() - 0.5) * 0.3, 0.35, (Math.random() - 0.5) * 0.3, 0.5, 0.05, 0.28, -0.2, 2, c1);
  }

  shell(at: Vector3, right: Vector3, floorY: number): void {
    const a = this.sh[this.shI]!;
    this.shI = (this.shI + 1) % this.sh.length;
    a.p.copy(at); a.v.copy(right).multiplyScalar(1.6 + Math.random()).add(p.set(0, 1.6 + Math.random(), 0)); a.r = Math.random() * 6; a.w = 14 + Math.random() * 16; a.t = 4; a.floor = floorY + 0.006;
  }

  update(dt: number, time: number, cam: Camera, viewH: number): void {
    this.smoke.update(dt, cam);
    this.sparks.update(dt, cam);
    for (const l of this.lights) l.intensity = l.intensity < 0.05 ? 0 : l.intensity * Math.exp(-28 * dt);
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
      this.tracers.setMatrixAt(i, m4.compose(p, q, s.set(0.013, Math.max(0.01, head - tail), 0.013)));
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
    this.smoke.dispose(); this.sparks.dispose();
    for (const im of [this.decals, this.scratches, this.tracers, this.shells]) { im.geometry.dispose(); (im.material as MeshBasicMaterial).dispose(); im.dispose(); }
    if (this.ambient) { this.ambient.geometry.dispose(); (this.ambient.material as ShaderMaterial).dispose(); }
  }
}
