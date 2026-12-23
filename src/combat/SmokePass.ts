import { ClampToEdgeWrapping, Color, Data3DTexture, LinearFilter, Matrix4, CustomBlending, NoBlending, OneFactor, OneMinusSrcAlphaFactor, RedFormat, RepeatWrapping, ShaderMaterial, Vector2, Vector3, Vector4, type Fog, type PerspectiveCamera, type Texture, type WebGLRenderer, type WebGLRenderTarget } from 'three';
import { FullScreenQuad, Pass } from 'three/examples/jsm/postprocessing/Pass.js';
import { Rng } from '../core/rng';
import type { QualityPreset } from '../core/settings';
import type { ProbeGrid } from '../levels/LevelView';
import { SMOKE_BASE, SMOKE_CELL, SMOKE_N, SMOKE_NY, SMOKE_SQUASH, type SmokeCloud } from './grenades';

/** Nuvens desenhadas ao mesmo tempo; só cabe uma granada de fumaça no cinto. */
const MAX = 2;
const TILE = 32;

/** Nuvem marchada em tela cheia, depois da cena: lê a profundidade e por isso não corta reto em parede nem piso. Uma camada só, em vez de dezenas de folhas transparentes. */
const cloud = (i: number): string => /* glsl */ `
  float shape${i}(vec3 p, out float h){
    vec3 d = p - uAt[${i}].xyz;
    vec3 q = d; q.y = (q.y - 1.0) * ${SMOKE_SQUASH.toFixed(3)};
    float r = length(q) / uAt[${i}].w;
    h = clamp(d.y * 0.28, 0.0, 1.0);
    if(r >= 1.0 || d.y < -0.4) return 0.0;
    vec3 g = vec3(d.x / CELL + float(N) * 0.5, (d.y - BASE) / CELL + 0.5, d.z / CELL + float(N) * 0.5) / vec3(float(N), float(NY), float(N));
    float fill = smoothstep(0.12, 0.7, texture(uCells${i}, g).r) * smoothstep(-0.4, -0.1, d.y) * smoothstep(1.0, 0.86, g.y);
    return fill * smoothstep(1.0, 0.42, r);
  }
  float dens${i}(vec3 p, out float h){
    float s = shape${i}(p, h);
    if(s <= 0.0) return 0.0;
    vec3 w = p * 0.21 + vec3(uAt[${i}].x, -uAge[${i}].x * 0.05, uAt[${i}].z + uAge[${i}].x * 0.018);
    float n = texture(uNoise, w).r;
  #ifdef DETAIL
    n = n * 0.7 + texture(uNoise, w * 3.1 + n * 0.22 - vec3(0.0, uAge[${i}].x * 0.03, 0.0)).r * 0.3;
  #endif
  #ifdef FINE
    // Fiapos na borda; o miolo fechado não muda.
    n += (texture(uNoise, w * 7.7 + n * 0.3).r - 0.5) * 0.16;
  #endif
    return smoothstep(0.1, 0.52, s - (n - 0.42) * 1.7 * (1.0 - s * 0.5)) * smoothstep(0.0, 0.22, s);
  }
  vec4 march${i}(vec3 o, vec3 dir, float far, float dither){
    vec3 c = uAt[${i}].xyz + vec3(0.0, 1.0, 0.0), k = vec3(1.0, ${SMOKE_SQUASH.toFixed(3)}, 1.0);
    vec3 a = (o - c) * k, b = dir * k;
    float R = uAt[${i}].w, A = dot(b, b), B = dot(a, b), D = B * B - A * (dot(a, a) - R * R);
    if(D <= 0.0) return vec4(0.0, 0.0, 0.0, 1.0);
    D = sqrt(D);
    float t0 = max(0.0, (-B - D) / A), t1 = min(far, (-B + D) / A);
    if(t1 <= t0) return vec4(0.0, 0.0, 0.0, 1.0);
    float dt = max(0.14, (t1 - t0) / float(STEPS)), t = t0 + dt * dither, T = 1.0, h, up;
    vec3 L = vec3(0.0);
    for(int s = 0; s < STEPS; s++){
      if(t >= t1 || T < 0.02) break;
      vec3 p = o + dir * t;
      float d = dens${i}(p, h) * uAge[${i}].y * smoothstep(0.12, 0.75, t);
      if(d > 0.004){
        // Sombra própria: quanta fumaça há logo acima. É o que dá volume aos gomos.
        float over = dens${i}(p + vec3(0.14, 0.5, 0.1), up) * uAge[${i}].y;
        vec3 light = mix(uBot[${i}], mix(uSide[${i}], uTop[${i}], 0.25 + 0.75 * h), 0.35 + 0.65 * h) * (1.14 - 0.72 * over);
        float a = 1.0 - exp(-d * 2.6 * dt);
        L += T * a * light;
        T *= 1.0 - a;
      }
      t += dt;
    }
    float f = smoothstep(uFog.x, uFog.y, 0.5 * (t0 + t1));
    return vec4(mix(L, uFogColor * (1.0 - T), f), T);
  }`;

const FRAGMENT = /* glsl */ `
  #define CELL ${SMOKE_CELL.toFixed(5)}
  #define BASE ${SMOKE_BASE.toFixed(3)}
  #define N ${SMOKE_N}
  #define NY ${SMOKE_NY}
  precision highp sampler3D;
  varying vec2 vUv;
  uniform sampler2D tDiffuse, tDepth;
  uniform sampler3D uNoise, uCells0, uCells1;
  uniform mat4 uToView, uToWorld;
  uniform vec3 uEye, uFogColor;
  uniform vec2 uFog;
  uniform vec4 uAt[2];
  uniform vec2 uAge[2];
  uniform vec3 uTop[2], uSide[2], uBot[2];
  uniform int uCount;
  ${cloud(0)}
  ${cloud(1)}
  void main(){
    vec4 c = vec4(0.0, 0.0, 0.0, 1.0);
    vec4 v = uToView * vec4(vUv * 2.0 - 1.0, texture2D(tDepth, vUv).r * 2.0 - 1.0, 1.0);
    vec3 view = v.xyz / v.w;
    float far = length(view);
    vec3 dir = normalize(mat3(uToWorld) * view);
    float dither = 0.2 + 0.6 * fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(0.06711056, 0.00583715))));
    // A mais distante vem primeiro.
    if(uCount > 1){ vec4 m = march1(uEye, dir, far, dither); c = vec4(c.rgb * m.a + m.rgb, c.a * m.a); }
    if(uCount > 0){ vec4 m = march0(uEye, dir, far, dither); c = vec4(c.rgb * m.a + m.rgb, c.a * m.a); }
    #ifdef OVER
      gl_FragColor = vec4(c.rgb, 1.0 - c.a);
    #else
      gl_FragColor = vec4(texture2D(tDiffuse, vUv).rgb * c.a + c.rgb, 1.0);
    #endif
  }`;

/** Ruído 3D que emenda nas bordas, com três oitavas já somadas. */
function noise3(): Data3DTexture {
  const rng = new Rng(9173), px = new Float32Array(TILE ** 3);
  let gain = 1;
  for (const cells of [4, 8, 16]) {
    const g = Float32Array.from({ length: cells ** 3 }, () => rng.next());
    const at = (x: number, y: number, z: number): number => g[(x % cells) + cells * ((y % cells) + cells * (z % cells))]!;
    const ease = (t: number): number => t * t * (3 - 2 * t);
    for (let z = 0; z < TILE; z++) for (let y = 0; y < TILE; y++) for (let x = 0; x < TILE; x++) {
      const u = (x / TILE) * cells, v = (y / TILE) * cells, w = (z / TILE) * cells, i = Math.floor(u), j = Math.floor(v), k = Math.floor(w), a = ease(u - i), b = ease(v - j), c = ease(w - k);
      const plane = (q: number): number => (at(i, j, q) * (1 - a) + at(i + 1, j, q) * a) * (1 - b) + (at(i, j + 1, q) * (1 - a) + at(i + 1, j + 1, q) * a) * b;
      px[x + TILE * (y + TILE * z)]! += (plane(k) * (1 - c) + plane(k + 1) * c) * gain;
    }
    gain *= 0.55;
  }
  let lo = Infinity, hi = -Infinity;
  for (const v of px) { lo = Math.min(lo, v); hi = Math.max(hi, v); }
  return volume(Uint8Array.from(px, (v) => ((v - lo) / (hi - lo)) * 255), TILE, TILE, TILE, true);
}
function volume(data: Uint8Array<ArrayBuffer>, w: number, h: number, d: number, tile: boolean): Data3DTexture {
  const t = new Data3DTexture(data, w, h, d);
  t.format = RedFormat; t.minFilter = t.magFilter = LinearFilter; t.unpackAlignment = 1;
  t.wrapS = t.wrapT = t.wrapR = tile ? RepeatWrapping : ClampToEdgeWrapping;
  t.needsUpdate = true;
  return t;
}

const grey = new Vector3();
/** Fumaça puxa a cor da luz para o cinza. */
const wash = (v: Vector3, k: number): Vector3 => v.lerp(grey.setScalar(v.x * 0.21 + v.y * 0.72 + v.z * 0.07), 0.55).multiplyScalar(k);
const light = Array.from({ length: 6 }, () => new Vector3());

export class SmokePass extends Pass {
  private readonly quad: FullScreenQuad;
  private readonly mat: ShaderMaterial;
  private readonly cells: Data3DTexture[] = [];
  private readonly shown: number[] = [];
  private primed = false;

  /** `swapped`: um passe já trocou os alvos depois da cena. A profundidade ficou no outro, e a fumaça se mistura direto na imagem. */
  constructor(private readonly camera: PerspectiveCamera, preset: QualityPreset, fog: Fog | null, private readonly swapped: boolean) {
    super();
    this.needsSwap = !swapped;
    for (let i = 0; i < MAX; i++) { this.cells.push(volume(new Uint8Array(SMOKE_N * SMOKE_NY * SMOKE_N), SMOKE_N, SMOKE_NY, SMOKE_N, false)); this.shown.push(-1); }
    const v3 = (): Vector3[] => Array.from({ length: MAX }, () => new Vector3());
    this.mat = new ShaderMaterial({
      name: 'Smoke', depthTest: false, depthWrite: false, ...(swapped ? { transparent: true, blending: CustomBlending, blendSrc: OneFactor, blendDst: OneMinusSrcAlphaFactor } : { blending: NoBlending }),
      defines: { ...(swapped ? { OVER: 1 } : {}), STEPS: preset.particles > 400 ? 38 : preset.particles > 200 ? 24 : 14, ...(preset.particles > 400 ? { FINE: 1 } : {}), ...(preset.particles > 200 ? { DETAIL: 1 } : {}) },
      uniforms: {
        tDiffuse: { value: null as Texture | null }, tDepth: { value: null as Texture | null }, uNoise: { value: noise3() }, uCells0: { value: this.cells[0] }, uCells1: { value: this.cells[1] },
        uToView: { value: new Matrix4() }, uToWorld: { value: new Matrix4() }, uEye: { value: new Vector3() }, uFogColor: { value: fog?.color ?? new Color() }, uFog: { value: new Vector2(fog?.near ?? 1e5, fog?.far ?? 2e5) },
        uAt: { value: Array.from({ length: MAX }, () => new Vector4()) }, uAge: { value: Array.from({ length: MAX }, () => new Vector2()) }, uTop: { value: v3() }, uSide: { value: v3() }, uBot: { value: v3() }, uCount: { value: 0 },
      },
      vertexShader: 'varying vec2 vUv; void main(){ vUv = uv; gl_Position = vec4(position.xy, 0.0, 1.0); }',
      fragmentShader: FRAGMENT,
    });
    this.quad = new FullScreenQuad(this.mat);
  }

  /** Chamar antes de desenhar. Sem fumaça o passe se desliga e não custa nada. */
  sync(clouds: readonly SmokeCloud[], probes: ProbeGrid): void {
    const u = this.mat.uniforms, eye = this.camera.position;
    const list = clouds.length > 1 ? [...clouds].sort((a, b) => dist(a, eye) - dist(b, eye)).slice(0, MAX) : clouds;
    u.uCount!.value = list.length;
    // O primeiro quadro roda vazio só para compilar no carregamento.
    this.enabled = list.length > 0 || !this.primed;
    list.forEach((c, i) => {
      const t = this.cells[i]!;
      if (this.shown[i] !== c.uid) { this.shown[i] = c.uid; (t.image.data as Uint8Array).set(c.cells); t.needsUpdate = true; }
      (u.uAt!.value as Vector4[])[i]!.set(c.at.x, c.at.y, c.at.z, c.radius);
      (u.uAge!.value as Vector2[])[i]!.set(c.age, c.density);
      probes.sample(c.at.x, c.at.y + 1.4, c.at.z, light);
      // Irradiância para luz espalhada: cinza-claro, sem estourar sob uma lâmpada.
      const k = 0.42 / Math.PI;
      (u.uTop!.value as Vector3[])[i]!.copy(wash(light[2]!, k));
      (u.uBot!.value as Vector3[])[i]!.copy(wash(light[3]!, k));
      (u.uSide!.value as Vector3[])[i]!.copy(wash(light[0]!.add(light[1]!).add(light[4]!).add(light[5]!), k / 4));
      // A luz se espalha dentro da nuvem: a base não fica preta.
      (u.uBot!.value as Vector3[])[i]!.lerp((u.uSide!.value as Vector3[])[i]!, 0.5);
    });
  }

  override render(gl: WebGLRenderer, write: WebGLRenderTarget, read: WebGLRenderTarget): void {
    const u = this.mat.uniforms, cam = this.camera;
    u.tDiffuse!.value = this.swapped ? null : read.texture;
    u.tDepth!.value = (this.swapped ? write : read).depthTexture;
    (u.uToView!.value as Matrix4).copy(cam.projectionMatrixInverse);
    (u.uToWorld!.value as Matrix4).copy(cam.matrixWorld);
    (u.uEye!.value as Vector3).setFromMatrixPosition(cam.matrixWorld);
    gl.setRenderTarget(this.swapped ? read : write);
    // Misturada por cima da imagem pronta: limpar o alvo apagaria a cena.
    const clear = gl.autoClear;
    gl.autoClear = false;
    this.quad.render(gl);
    gl.autoClear = clear;
    this.primed = true;
  }

  override dispose(): void {
    (this.mat.uniforms.uNoise!.value as Data3DTexture).dispose();
    for (const t of this.cells) t.dispose();
    this.mat.dispose();
    this.quad.dispose();
  }
}
const dist = (c: SmokeCloud, e: Vector3): number => Math.hypot(c.c.x - e.x, c.c.y - e.y, c.c.z - e.z);
