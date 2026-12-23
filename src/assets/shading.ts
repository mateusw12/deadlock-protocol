import { Color, DataTexture, LinearMipmapLinearFilter, LinearFilter, RepeatWrapping, Vector3, type Material, type MeshLambertMaterial, type MeshStandardMaterial, type WebGLProgramParametersWithUniforms } from 'three';

/** Valores compartilhados por todos os materiais da fase. */
export const lightUniforms = { uLmRange: { value: 1 }, uSpecScale: { value: 1 }, uFill: { value: new Color(0, 0, 0) } };

const SPEC = /* glsl */ `
  #if defined( USE_ENVMAP ) && defined( RE_IndirectSpecular )
    float specOcc = clamp( dot( bakedIrr, vec3( 0.2126, 0.7152, 0.0722 ) ) * uSpecScale, 0.0, 1.0 );
    radiance += getIBLRadiance( geometryViewDir, geometryNormal, material.roughness ) * specOcc;
  #endif
`;

function inject(sh: WebGLProgramParametersWithUniforms, decl: string, irr: string): void {
  Object.assign(sh.uniforms, lightUniforms);
  sh.fragmentShader = sh.fragmentShader
    .replace('#include <common>', `#include <common>\nuniform float uLmRange;\nuniform float uSpecScale;\nuniform vec3 uFill;\n${decl}`)
    .replace('#include <lights_fragment_maps>', `vec3 bakedIrr = vec3( 0.0 );\n${irr}\nbakedIrr += uFill;\n#if defined( RE_IndirectDiffuse )\n irradiance += bakedIrr;\n#endif\n${SPEC}`);
}

/** Ruído que emenda nas bordas: r manchas largas, g manchas médias, b escorridos, a grão fino. */
let noise: DataTexture | null = null;
export function noiseTexture(): DataTexture {
  if (noise) return noise;
  const N = 256, px = new Uint8Array(N * N * 4);
  const hash = (x: number, y: number, s: number): number => { let h = Math.imul(x, 374761393) ^ Math.imul(y, 668265263) ^ Math.imul(s, 1640531527); h = Math.imul(h ^ (h >>> 13), 1274126177); return ((h ^ (h >>> 16)) >>> 0) / 4294967296; };
  const layer = (x: number, y: number, cells: number, s: number): number => {
    const u = (x / N) * cells, v = (y / N) * cells, i = Math.floor(u), j = Math.floor(v), a = u - i, b = v - j;
    const p = a * a * (3 - 2 * a), q = b * b * (3 - 2 * b), i1 = (i + 1) % cells, j1 = (j + 1) % cells;
    return (hash(i, j, s) * (1 - p) + hash(i1, j, s) * p) * (1 - q) + (hash(i, j1, s) * (1 - p) + hash(i1, j1, s) * p) * q;
  };
  const fbm = (x: number, y: number, cells: number, oct: number, s: number): number => { let v = 0, a = 0.5, t = 0; for (let k = 0; k < oct; k++) { v += layer(x, y, cells << k, s + k) * a; t += a; a *= 0.55; } return v / t; };
  for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) {
    const o = (y * N + x) * 4, c = (v: number, k: number): number => Math.max(0, Math.min(255, ((v - 0.5) * k + 0.5) * 255));
    px[o] = c(fbm(x, y, 4, 6, 1), 2.1); px[o + 1] = c(fbm(x, y, 8, 5, 20), 2.1); px[o + 2] = c(fbm(x, y, 16, 3, 40), 2); px[o + 3] = c(fbm(x, y, 64, 2, 60), 1.6);
  }
  noise = new DataTexture(px, N, N);
  noise.wrapS = noise.wrapT = RepeatWrapping;
  noise.magFilter = LinearFilter; noise.minFilter = LinearMipmapLinearFilter; noise.generateMipmaps = true; noise.anisotropy = 4;
  noise.needsUpdate = true;
  return noise;
}

const WEAR_DECL = /* glsl */ `
uniform sampler2D uNoise;
uniform vec3 uWear;
uniform float uBare;
varying vec4 vWear;
varying vec3 vPosW;
varying vec3 vNorW;
float wearRough = 0.0, wearMetal = 0.0, wearGrain = 0.5;
vec2 wearUv() { vec3 a = abs( vNorW ); return a.y > 0.6 ? vPosW.xz : a.x > a.z ? vPosW.zy : vPosW.xy; }`;

/** Mancha, sujeira, escorrido e quina gasta, em metros do mundo: nada repete junto com a textura. */
const WEAR_COLOR = /* glsl */ `
  vec2 wuv = wearUv();
  float wall = 1.0 - smoothstep( 0.5, 0.8, abs( vNorW.y ) );
  vec4 nA = texture2D( uNoise, wuv * 0.083 ), nB = texture2D( uNoise, wuv.yx * 0.41 + 0.37 );
  float macro = nA.r * 0.6 + nB.g * 0.4 - 0.5;
  diffuseColor.rgb *= 1.0 + macro * uWear.x * 0.55;
  wearRough = macro * uWear.x * 0.5;
  // Manchas escuras e lustrosas no piso; poeira nas partes altas.
  float stain = smoothstep( 0.6, 0.82, nA.g * 0.55 + nB.r * 0.45 ) * uWear.x * ( 1.0 - 0.6 * wall );
  diffuseColor.rgb *= mix( vec3( 1.0 ), vec3( 0.62, 0.59, 0.55 ), stain );
  wearRough -= stain * ( 0.13 - 0.08 * wall );
  float hv = abs( vWear.w ), up = vWear.y + hv;
  float low = vWear.w > 0.0 ? exp( -up * 2.4 ) * 0.9 + exp( -up * 14.0 ) * 0.5 : 0.0;
  float grime = wall * uWear.y * clamp( low * ( 0.35 + 1.3 * nB.r ), 0.0, 0.85 );
  float patches = 0.7;
#ifdef WEAR_DETAIL
  float run = texture2D( uNoise, vec2( wuv.x * 0.31, wuv.y * 0.021 ) ).b;
  grime += wall * uWear.y * 0.38 * smoothstep( 0.62, 0.95, run ) * smoothstep( 0.25, 0.75, nB.g );
  patches = 0.25 + 0.75 * smoothstep( 0.4, 0.7, texture2D( uNoise, wuv * 0.9 + 0.2 ).g );
#endif
  diffuseColor.rgb = mix( diffuseColor.rgb, diffuseColor.rgb * vec3( 0.36, 0.31, 0.25 ) + vec3( 0.012, 0.010, 0.008 ), clamp( grime, 0.0, 0.9 ) );
  wearRough += grime * 0.25;
#ifdef WEAR_DETAIL
  wearGrain = texture2D( uNoise, wuv * 1.9 ).a * 0.5 + texture2D( uNoise, wuv.yx * 5.3 ).a * 0.5;
  diffuseColor.rgb *= 0.9 + 0.2 * wearGrain;
  wearRough += ( wearGrain - 0.5 ) * 0.22;
#endif
  vec2 toEdge = vec2( vWear.z - abs( vWear.x ), hv - abs( vWear.y ) );
  float edge = min( toEdge.x, toEdge.y ), span = min( min( vWear.z, hv ) * 0.22, 0.02 );
  float chip = ( 1.0 - smoothstep( 0.0, span, edge + ( nB.g - 0.62 ) * span * 2.2 + ( wearGrain - 0.5 ) * span * 2.4 ) ) * uWear.z * patches;
  vec3 bare = mix( vec3( 0.14, 0.075, 0.045 ), vec3( 0.21, 0.205, 0.2 ), smoothstep( 0.35, 0.65, nB.r ) );
  diffuseColor.rgb = mix( diffuseColor.rgb, mix( diffuseColor.rgb * 0.55, bare, uBare ), clamp( chip, 0.0, 0.85 ) );
  wearMetal = chip * uBare * 0.3;
`;

const WEAR_NORMAL = /* glsl */ `
#ifdef WEAR_DETAIL
  float fine = ( 1.0 - smoothstep( 3.0, 11.0, length( vViewPosition ) ) ) * mix( 0.0011, 0.0003, uBare );
  vec3 gX = dFdx( -vViewPosition ), gY = dFdy( -vViewPosition );
  vec3 r1 = cross( gY, normal ), r2 = cross( normal, gX );
  float dt = dot( gX, r1 );
  normal = normalize( abs( dt ) * normal - sign( dt ) * fine * ( dFdx( wearGrain ) * r1 + dFdy( wearGrain ) * r2 ) );
#endif
`;

/** Superfícies da fase: GI vem do atlas pré-calculado; reflexo do HDRI atenuado onde é escuro; desgaste por cima da textura. */
export function litMaterial(m: MeshStandardMaterial | MeshLambertMaterial, wear: readonly [number, number, number], detail: boolean, metal = 'metalness' in m && m.metalness > 0.25): void {
  const worn = wear.some((v) => v > 0);
  m.onBeforeCompile = (sh) => {
    inject(sh, worn ? WEAR_DECL : '', 'vec3 lmT = texture2D( lightMap, vLightMapUv ).rgb;\nbakedIrr = lmT * lmT * uLmRange * PI;');
    if (!worn) return;
    Object.assign(sh.uniforms, { uNoise: { value: noiseTexture() }, uWear: { value: new Vector3(...wear) }, uBare: { value: metal ? 1 : 0 } });
    // Vértices já estão no mundo.
    sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>\nattribute vec4 wear;\nvarying vec4 vWear;\nvarying vec3 vPosW;\nvarying vec3 vNorW;').replace('#include <fog_vertex>', '#include <fog_vertex>\nvWear = wear; vPosW = position; vNorW = normal;');
    sh.fragmentShader = `${detail ? '#define WEAR_DETAIL\n' : ''}${sh.fragmentShader}`
      .replace('#include <color_fragment>', `#include <color_fragment>\n${WEAR_COLOR}`)
      .replace('#include <roughnessmap_fragment>', '#include <roughnessmap_fragment>\nroughnessFactor = clamp( roughnessFactor + wearRough, 0.05, 1.0 );')
      .replace('#include <metalnessmap_fragment>', '#include <metalnessmap_fragment>\nmetalnessFactor = clamp( metalnessFactor + wearMetal, 0.0, 1.0 );')
      .replace('#include <normal_fragment_maps>', `#include <normal_fragment_maps>\n${WEAR_NORMAL}`);
  };
  m.customProgramCacheKey = () => `lit${worn ? 1 : 0}${detail ? 1 : 0}`;
}

/** Objetos instanciados e miudezas: ambiente (cima, lados, baixo) por instância ou por vértice. `leaves`: a normal da copa vale para os dois lados da folha. `lamp`: cada instância acende ou apaga por `aLit`. */
export function propMaterial(m: MeshStandardMaterial, leaves = false, lamp = false): MeshStandardMaterial {
  m.onBeforeCompile = (sh) => {
    // Folha deixa a luz atravessar: a sombra da copa nunca fecha no preto.
    inject(sh, 'varying vec3 vAmb;', leaves ? 'bakedIrr = vAmb * 1.6 + vec3( 0.05, 0.06, 0.03 );' : 'bakedIrr = vAmb;');
    sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>\nattribute vec3 aUp;\nattribute vec3 aSide;\nattribute vec3 aDown;\nvarying vec3 vAmb;')
      .replace('#include <fog_vertex>', `#include <fog_vertex>
        vec3 nW = inverseTransformDirection( transformedNormal, viewMatrix );
        vAmb = nW.y > 0.0 ? mix( aSide, aUp, nW.y * nW.y ) : mix( aSide, aDown, nW.y * nW.y );`);
    if (leaves) sh.fragmentShader = sh.fragmentShader.replace('#include <normal_fragment_begin>', 'float faceDirection = 1.0;\nvec3 normal = normalize( vNormal );\nvec3 nonPerturbedNormal = normal;');
    if (!lamp) return;
    sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>\nattribute float aLit;\nvarying float vLit;').replace('#include <fog_vertex>', '#include <fog_vertex>\nvLit = aLit;');
    sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>\nvarying float vLit;').replace('#include <emissivemap_fragment>', '#include <emissivemap_fragment>\ntotalEmissiveRadiance *= vLit;');
  };
  m.customProgramCacheKey = () => (leaves ? 'leaves' : lamp ? 'lamp' : 'prop');
  return m;
}

/** Cubo ambiente: irradiância em +x -x +y -y +z -z. */
export class AmbientCube {
  readonly value = Array.from({ length: 6 }, () => new Vector3(0.6, 0.6, 0.6));
  set(target: readonly Vector3[], k: number): void { this.value.forEach((v, i) => v.lerp(target[i]!, k)); }
}

/** Personagens, armas e objetos móveis. */
export function dynamicMaterial<T extends MeshStandardMaterial>(m: T, cube: AmbientCube, boost = 1): T {
  m.onBeforeCompile = (sh) => {
    inject(sh, 'uniform vec3 uAmb[6];\nuniform float uBoost;', `vec3 nW = inverseTransformDirection( geometryNormal, viewMatrix );
      vec3 n2 = nW * nW;
      bakedIrr = uBoost * ( n2.x * ( nW.x > 0.0 ? uAmb[0] : uAmb[1] ) + n2.y * ( nW.y > 0.0 ? uAmb[2] : uAmb[3] ) + n2.z * ( nW.z > 0.0 ? uAmb[4] : uAmb[5] ) );`);
    sh.uniforms.uAmb = { value: cube.value };
    sh.uniforms.uBoost = { value: boost };
  };
  m.customProgramCacheKey = () => 'dyn';
  return m;
}

/** Troca o verde da manga por `color` e deixa a luva como está; dobras e costuras continuam pelo brilho da textura. Chamar depois de `dynamicMaterial`. */
export function dyeSleeves(m: MeshStandardMaterial, color: string): void {
  const base = m.onBeforeCompile;
  m.onBeforeCompile = (sh, gl) => {
    base.call(m, sh, gl);
    sh.uniforms.uDye = { value: new Color(color) };
    sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>\nuniform vec3 uDye;').replace('#include <map_fragment>', `#include <map_fragment>
      float top = max( diffuseColor.r, diffuseColor.g );
      float cloth = smoothstep( 0.15, 0.35, ( min( diffuseColor.r, diffuseColor.g ) - diffuseColor.b ) / max( top, 0.001 ) );
      diffuseColor.rgb = mix( diffuseColor.rgb, uDye * top / 0.127, cloth );`);
  };
  m.customProgramCacheKey = () => 'sleeves';
}

export const isStandard = (m: Material): m is MeshStandardMaterial => (m as MeshStandardMaterial).isMeshStandardMaterial === true;
export const tmpColor = new Color();
