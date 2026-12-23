import { AdditiveBlending, Color, DataTexture, DoubleSide, DynamicDrawUsage, InstancedBufferAttribute, InstancedBufferGeometry, LinearFilter, LinearMipmapLinearFilter, Mesh, NormalBlending, PlaneGeometry, ShaderMaterial, type Fog, type Texture, type Vector3 } from 'three';
import type { P3 } from '../core/events';

export const rnd = (a: number, b: number): number => a + Math.random() * (b - a);
export const smooth = (t: number): number => t * t * (3 - 2 * t);

/** Ruído suave que emenda, em um quadrado de `size`. */
export function fbm(size: number, seed: number): (x: number, y: number) => number {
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
export function alphaTex(size: number, at: (x: number, y: number) => readonly [number, number]): DataTexture {
  const px = new Uint8Array(size * size * 4);
  for (let y = 0; y < size; y++) for (let x = 0; x < size; x++) { const [c, a] = at(x, y), o = (y * size + x) * 4; px[o] = px[o + 1] = px[o + 2] = Math.max(0, Math.min(1, c)) * 255; px[o + 3] = Math.max(0, Math.min(1, a)) * 255; }
  const t = new DataTexture(px, size, size);
  t.magFilter = LinearFilter; t.minFilter = LinearMipmapLinearFilter; t.generateMipmaps = true; t.needsUpdate = true;
  return t;
}
/** Quatro nuvens diferentes numa folha 2 × 2: rgb é o relevo, alfa o contorno com sobra para corroer. */
export function billows(): DataTexture {
  const S = 192, e = Math.round(S * 0.04), h = Math.round(S * 0.055), f = [1, 2, 3, 4].map((k) => fbm(S, k * 71));
  return alphaTex(S * 2, (x, y) => {
    const g = f[(x >= S ? 1 : 0) + (y >= S ? 2 : 0)]!, u = x % S, v = y % S, r = Math.hypot(u - S / 2 + 0.5, v - S / 2 + 0.5) / (S / 2), k = g(u, v);
    return [0.55 + (k - g(Math.min(S - 1, u + e), Math.min(S - 1, v + h))) * 3.2, Math.max(0, 1 - r) ** 0.8 * (0.35 + 1.5 * (k - 0.2))];
  });
}
/** Cor opaca sob a luz do lugar; `amb` são as seis faces da sonda. */
export function litBy(amb: readonly Vector3[], c: Color, gain: number, out: Color): Color {
  const k = gain / Math.PI, up = amb[2]!, x = amb[0]!, y = amb[1]!, z = amb[4]!, w = amb[5]!;
  return out.setRGB(c.r * k * (up.x * 0.5 + (x.x + y.x + z.x + w.x) * 0.125), c.g * k * (up.y * 0.5 + (x.y + y.y + z.y + w.y) * 0.125), c.b * k * (up.z * 0.5 + (x.z + y.z + z.z + w.z) * 0.125));
}

interface Bit { life: number; max: number; x: number; y: number; z: number; vx: number; vy: number; vz: number; g: number; drag: number; size: number; grow: number; rot: number; spin: number; alpha: number; r: number; gr: number; b: number; cool: number; glow: number; floor: number; cell: number }

/** Partículas instanciadas viradas para a câmera no shader. Somem perto do piso e da câmera em vez de cortar reto. */
export class Sprites {
  readonly mesh: Mesh<InstancedBufferGeometry, ShaderMaterial>;
  private readonly bits: Bit[] = [];
  private readonly pos: InstancedBufferAttribute;
  private readonly misc: InstancedBufferAttribute;
  private readonly tint: InstancedBufferAttribute;
  private readonly vel: InstancedBufferAttribute;
  private next = 0;
  private live = false;

  constructor(readonly size: number, tex: Texture | null, private readonly kind: 'smoke' | 'fire' | 'spark', fog: Fog | null) {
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
        ${kind === 'smoke' ? 'gl_FragColor = vec4(mix(vT.rgb * (0.55 + 0.9 * t.r), fogColor, f), a);' : `float heat = clamp((t.a - vE) * 1.7, 0.0, 1.0) * (0.55 + 0.9 * t.r), warm = 1.0 - clamp(vT.b / max(vT.r, 0.001) * 1.4, 0.0, 1.0);
          vec3 burn = mix(vec3(0.75, 0.3, 0.14), vec3(1.35, 1.75, 2.6), heat * heat);
          gl_FragColor = vec4(vT.rgb * mix(mix(vec3(1.0), vec3(1.0, 0.45, 0.2), vE * 1.4), burn, warm) * (0.35 + 1.3 * t.r) * (1.0 - f), a);`}`} }`,
    });
    this.mesh = new Mesh(geo, mat);
    this.mesh.frustumCulled = false;
    this.mesh.renderOrder = kind === 'smoke' ? 4 : 5;
    for (let i = 0; i < size; i++) this.bits.push({ life: 0, max: 1, x: 0, y: 0, z: 0, vx: 0, vy: 0, vz: 0, g: 0, drag: 0, size: 0, grow: 0, rot: 0, spin: 0, alpha: 0, r: 0, gr: 0, b: 0, cool: 0, glow: 0, floor: 0, cell: 0 });
  }

  /** `cool`: quanto a cor escurece até o fim. `glow`: brasa por dentro da fumaça, que se apaga logo. */
  emit(o: P3, v: readonly [number, number, number], life: number, size: number, grow: number, c: Color, o2: { g?: number; drag?: number; alpha?: number; cool?: number; glow?: number; floor?: number; spin?: number } = {}): void {
    const b = this.bits[this.next]!;
    this.next = (this.next + 1) % this.size;
    this.live = true;
    b.life = b.max = life; b.x = o.x; b.y = o.y; b.z = o.z; [b.vx, b.vy, b.vz] = v; b.size = size; b.grow = grow; b.r = c.r; b.gr = c.g; b.b = c.b;
    b.g = o2.g ?? 0; b.drag = o2.drag ?? 0; b.alpha = o2.alpha ?? 1; b.cool = o2.cool ?? 0; b.glow = o2.glow ?? 0; b.floor = o2.floor ?? -1e4; b.spin = o2.spin ?? 0; b.rot = Math.random() * 6.28; b.cell = Math.floor(Math.random() * 4);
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
      const k = 1 - b.cool * t, e = b.glow * (1 - t) ** 6;
      this.pos.setXYZW(i, b.x, b.y, b.z, b.size + b.grow * (1 - (1 - t) ** 2.4));
      this.misc.setXYZW(i, b.rot, b.floor, 0.04 + 0.6 * t * t, b.cell);
      this.tint.setXYZW(i, b.r * k + e, b.gr * k + e * 0.3, b.b * k + e * 0.06, b.alpha * Math.min(1, t * 14) * Math.min(1, (1 - t) * 2.6));
      this.vel.setXYZ(i, b.vx, b.vy, b.vz);
    });
    this.pos.needsUpdate = this.misc.needsUpdate = this.tint.needsUpdate = true;
    if (this.kind === 'spark') this.vel.needsUpdate = true;
  }
  dispose(): void { this.mesh.geometry.dispose(); this.mesh.material.dispose(); }
}
