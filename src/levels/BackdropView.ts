import { BufferAttribute, BufferGeometry, CanvasTexture, Color, Euler, Float32BufferAttribute, FrontSide, Group, IcosahedronGeometry, Matrix4, Mesh, Quaternion, ShaderMaterial, SRGBColorSpace, Vector3, type Side, type Texture } from 'three';
import { noiseTexture } from '../assets/shading';
import { REACH, RIDGE, ridge, type Look, type Piece, type Surroundings } from './surroundings';
import type { LevelDef } from './types';

const STYLE: Record<Look, number> = { plain: 0, homes: 1, office: 2, shed: 3, leaf: 4, box: 5 };
const SECTORS = 8;

/** Luz e névoa comuns: sol e ambiente da fase; ao longe a cor vira a do próprio céu naquela direção. */
const COMMON = /* glsl */ `
uniform sampler2D uSky, uNoise;
uniform vec3 uSunDir, uSun, uUp, uSide, uDown;
uniform float uHaze, uGain;
varying vec3 vP, vN;
vec3 skyAt( vec3 d, float el ) { return textureLod( uSky, vec2( atan( d.z, d.x ) * 0.15915494 + 0.5, 0.5 + el ), 4.0 ).rgb; }
vec3 lit( vec3 albedo, vec3 n, float sun ) {
  vec3 amb = n.y > 0.0 ? mix( uSide, uUp, n.y * n.y ) : mix( uSide, uDown, n.y * n.y );
  return albedo * uGain * 0.31831 * ( amb + uSun * max( 0.0, dot( n, uSunDir ) ) * sun );
}
vec3 hazed( vec3 c ) {
  vec3 d = vP - cameraPosition; float r = length( d );
  float f = 1.0 - exp( -pow( r / uHaze, 1.6 ) );
  return mix( c, skyAt( d, 0.012 ), f );
}`;

const VERT = /* glsl */ `
attribute vec3 color; attribute vec4 info;
varying vec3 vP, vN, vC; varying vec4 vI; varying vec2 vUv;
void main() { vP = position; vN = normal; vC = color; vI = info; vUv = uv; gl_Position = projectionMatrix * viewMatrix * vec4( position, 1.0 ); }`;

const FRAG = /* glsl */ `
varying vec3 vC; varying vec4 vI; varying vec2 vUv;
uniform float uLit;
${COMMON}
float hash( vec2 p ) { p = fract( p * vec2( 0.1031, 0.1030 ) + vI.y ); p += dot( p, p.yx + 33.33 ); return fract( ( p.x + p.y ) * p.x * 17.0 ); }
float rect( vec2 c, vec2 a, vec2 b, vec2 w ) { vec2 m = smoothstep( a - w, a + w, c ) * ( 1.0 - smoothstep( b - w, b + w, c ) ); return m.x * m.y; }
void main() {
  vec3 n = normalize( vN );
  int style = int( vI.x + 0.5 );
  float wall = 1.0 - smoothstep( 0.4, 0.7, abs( n.y ) );
  vec2 q = abs( n.y ) > 0.6 ? vP.xz : abs( n.x ) > abs( n.z ) ? vP.zy : vP.xy;
  vec4 nA = texture2D( uNoise, q * 0.045 + vI.y ), nB = texture2D( uNoise, q * 0.21 );
  vec3 c = vC, glow = vec3( 0.0 );
  if ( style == 4 ) {
    // Copa: tufos claros por cima, miolo escuro.
    float t = nB.r * 0.6 + texture2D( uNoise, q * 0.55 + vI.y ).g * 0.4;
    c *= mix( 0.45, 1.2, smoothstep( 0.22, 0.8, t ) ) * mix( 0.5, 1.05, n.y * 0.5 + 0.5 );
  } else {
    c *= 1.0 + ( nA.r - 0.5 ) * 0.34 + ( nB.g - 0.5 ) * 0.2;
    if ( style < 3 && n.y > 0.97 ) c = mix( c, vec3( 0.2, 0.195, 0.185 ), 0.75 ) * ( 0.8 + 0.4 * nB.r );
  }
  vec2 w = fwidth( vUv ) * 0.75 + 1e-4;
  float seen = 1.0 - smoothstep( 0.22, 0.55, max( w.x, w.y ) );
  if ( style == 1 && wall > 0.5 ) {
    vec2 id = floor( vUv ), f = vUv - id; float r = hash( id ), g = step( id.y, 0.5 );
    float street = g * step( 0.45, hash( vec2( floor( id.x / 3.0 ), 7.0 ) ) );
    float slab = smoothstep( 0.05 + w.y, 0.05, f.y ) * ( 1.0 - g );
    float win = rect( f, vec2( 0.27, 0.34 ), vec2( 0.73, 0.8 ), w ), frame = rect( f, vec2( 0.235, 0.3 ), vec2( 0.765, 0.835 ), w ) - win, sill = rect( f, vec2( 0.21, 0.26 ), vec2( 0.79, 0.305 ), w );
    float under = rect( f, vec2( 0.24, 0.14 ), vec2( 0.76, 0.26 ), w * 2.0 );
    vec3 refl = skyAt( reflect( normalize( vP - cameraPosition ), n ), 0.06 );
    vec3 glass = mix( vec3( 0.03, 0.04, 0.05 ), refl * 0.55, 0.3 ) * ( 1.0 - 0.5 * smoothstep( 0.68, 0.8, f.y ) );
    float shut = step( 0.62, r ); vec3 blind = mix( vC * 0.5, vec3( 0.55, 0.52, 0.46 ), fract( r * 7.0 ) ) * ( 0.8 + 0.2 * step( 0.5, fract( f.y * 14.0 ) ) );
    glass = mix( glass, blind, shut * step( mix( 0.34, 0.7, fract( r * 13.0 ) ), f.y ) );
    glass *= 1.0 - 0.6 * smoothstep( 0.03 + w.x, 0.0, abs( f.x - 0.5 ) ) * 0.6;
    glow += win * step( 1.0 - uLit, fract( r * 5.3 ) ) * vec3( 1.0, 0.62, 0.28 ) * 0.55 * ( 1.0 - street );
    vec3 up = mix( c, c * 1.18 + 0.03, slab ); up = mix( up, vec3( 0.62, 0.6, 0.55 ), frame ); up = mix( up, vec3( 0.55, 0.53, 0.49 ), sill ); up *= 1.0 - 0.28 * under; up = mix( up, glass, win );
    float ds = rect( f, vec2( 0.08, 0.0 ), vec2( 0.92, 0.74 ), w ); vec3 door = mix( vec3( 0.36, 0.38, 0.38 ), vC * 0.55, step( 0.5, fract( r * 3.1 ) ) ) * ( 0.82 + 0.18 * step( 0.5, fract( f.y * 16.0 ) ) );
    vec3 low = mix( c * 0.9, door, ds );
    vec3 full = mix( up, low, street );
    vec3 avg = mix( c, vec3( 0.13, 0.14, 0.15 ), 0.24 );
    c = mix( avg, full, seen ); glow *= mix( 0.3, 1.0, seen );
  } else if ( style == 2 && wall > 0.5 ) {
    vec2 id = floor( vUv ), f = vUv - id; float r = hash( id );
    float band = smoothstep( 0.3 - w.y, 0.3 + w.y, f.y ) * ( 1.0 - smoothstep( 0.86 - w.y, 0.86 + w.y, f.y ) ), mull = smoothstep( 0.045 + w.x, 0.045, min( f.x, 1.0 - f.x ) );
    vec3 refl = skyAt( reflect( normalize( vP - cameraPosition ), n ), 0.08 );
    vec3 glass = mix( vec3( 0.03, 0.045, 0.055 ), refl * 0.6, 0.38 + 0.15 * r ); glass = mix( glass, vec3( 0.42, 0.42, 0.38 ), step( 0.74, r ) * step( 0.5 + 0.2 * fract( r * 9.0 ), f.y ) );
    glow += band * ( 1.0 - mull ) * step( 1.0 - uLit, fract( r * 5.3 ) ) * vec3( 1.0, 0.78, 0.5 ) * 0.45;
    vec3 full = mix( c, mix( glass, vec3( 0.2, 0.21, 0.22 ), mull ), band );
    c = mix( mix( c, vec3( 0.14, 0.16, 0.18 ), 0.52 ), full, seen ); glow *= mix( 0.3, 1.0, seen );
  } else if ( style == 3 || style == 5 ) {
    float along = abs( n.y ) > 0.35 ? ( vI.z > 0.5 ? vP.z : vP.x ) : ( abs( n.x ) > abs( n.z ) ? vP.z : vP.x );
    float k = along * ( style == 5 ? 3.6 : 2.6 ), fw = fwidth( k ), rib = mix( 0.5 + 0.5 * sin( k * 6.2832 ), 0.5, smoothstep( 0.2, 0.7, fw ) );
    c *= 0.8 + 0.32 * rib;
    float run = texture2D( uNoise, vec2( q.x * 0.17, q.y * 0.012 ) + vI.y ).b;
    c = mix( c, c * vec3( 0.62, 0.42, 0.3 ), smoothstep( 0.56, 0.9, run * 0.7 + nB.r * 0.3 ) * 0.75 );
    if ( style == 3 && wall > 0.5 ) { vec2 f = fract( vUv ); float win = rect( f, vec2( 0.1, 0.0 ), vec2( 0.9, 1.0 ), w ) * rect( vec2( 0.5, vI.w ), vec2( 0.0, 0.72 ), vec2( 1.0, 0.86 ), vec2( 0.012 ) ); c = mix( c, mix( vec3( 0.05, 0.06, 0.07 ), skyAt( n, 0.05 ), 0.22 ), win * seen + win * ( 1.0 - seen ) * 0.8 ); }
  }
  // Sujeira e sombra de contato no pé das paredes.
  float foot = vUv.y < 0.0 ? 1.0 : 1.0 - 0.45 * wall * exp( -max( 0.0, vP.y ) * 0.55 );
  c = lit( c * foot, n, vI.z > 1.5 ? 1.0 : fract( vI.z ) * 1.0101 ) + glow;
  gl_FragColor = vec4( hazed( c ), 1.0 );
  #include <tonemapping_fragment>
  #include <colorspace_fragment>
}`;

const GROUND = /* glsl */ `
uniform sampler2D uMap, uShade; uniform vec4 uRect; uniform vec3 uBase; uniform float uCut;
${COMMON}
void main() {
  if ( vP.x < uCut ) discard;
  vec2 t = ( vP.xz - uRect.xy ) / uRect.zw; t.y = 1.0 - t.y;
  vec2 e = smoothstep( vec2( 0.0 ), vec2( 0.03 ), t ) * smoothstep( vec2( 0.0 ), vec2( 0.03 ), 1.0 - t );
  vec4 nA = texture2D( uNoise, vP.xz * 0.021 ), nB = texture2D( uNoise, vP.xz * 0.19 ), nC = texture2D( uNoise, vP.xz * 1.3 );
  vec3 c = mix( uBase, texture2D( uMap, t ).rgb, e.x * e.y );
  c *= 1.0 + ( nA.r - 0.5 ) * 0.4 + ( nB.g - 0.5 ) * 0.28 + ( nC.a - 0.5 ) * 0.2;
  float sh = texture2D( uShade, t ).r * e.x * e.y;
  gl_FragColor = vec4( hazed( lit( c, vec3( 0.0, 1.0, 0.0 ), 1.0 - sh ) * ( 1.0 - 0.25 * sh ) ), 1.0 );
  #include <tonemapping_fragment>
  #include <colorspace_fragment>
}`;
const GROUND_VERT = 'varying vec3 vP, vN; void main() { vP = position; vN = vec3( 0.0, 1.0, 0.0 ); gl_Position = projectionMatrix * viewMatrix * vec4( position, 1.0 ); }';

/** Mar: marola em duas escalas, reflexo do céu e rastro do sol. */
const WATER = /* glsl */ `
uniform float uTime;
${COMMON}
void main() {
  vec3 e = normalize( vP - cameraPosition ); float r = length( vP - cameraPosition ), near = 1.0 / ( 1.0 + r * 0.02 );
  vec2 q = vP.xz, s = vec2( uTime * 0.012, uTime * 0.008 );
  vec4 a = texture2D( uNoise, q * 0.031 + s ), b = texture2D( uNoise, q.yx * 0.093 - s * 1.7 ), c = texture2D( uNoise, q * 0.011 - s * 0.4 );
  vec2 w = ( vec2( a.r - a.g, a.g - a.b ) * 0.3 + vec2( b.g - b.r, b.r - b.b ) * 0.24 * near );
  vec3 n = normalize( vec3( w.x, 1.0, w.y ) );
  float f = 0.03 + 0.62 * pow( 1.0 - max( 0.0, dot( -e, n ) ), 4.0 );
  vec3 d = reflect( e, n ); d.y = abs( d.y );
  vec3 deep = mix( vec3( 0.012, 0.03, 0.034 ), vec3( 0.03, 0.055, 0.055 ), c.r );
  vec3 col = mix( deep, skyAt( d, 0.02 + 0.3 * d.y ) * ( 0.62 + 0.4 * c.g ), f );
  col += uSun * 0.05 * pow( max( 0.0, dot( d, uSunDir ) ), 180.0 );
  gl_FragColor = vec4( hazed( col ), 1.0 );
  #include <tonemapping_fragment>
  #include <colorspace_fragment>
}`;

/** Faixa de névoa que cola o fim do terreno no céu. */
const VEIL = /* glsl */ `
${COMMON}
void main() { vec3 d = normalize( vP - cameraPosition ); gl_FragColor = vec4( skyAt( d, 0.012 ), 1.0 - smoothstep( 0.0, 0.055, d.y ) ); 
  #include <tonemapping_fragment>
  #include <colorspace_fragment>
}`;

interface Bag { pos: number[]; nor: number[]; uv: number[]; col: number[]; info: number[]; idx: number[] }
interface Box { cx: number; cy: number; cz: number; hx: number; hy: number; hz: number }

const m = new Matrix4(), q = new Quaternion(), e = new Euler(0, 0, 0, 'YXZ'), v = new Vector3(), n = new Vector3(), one = new Vector3(1, 1, 1), tint = new Color();

/** Desenha o entorno em poucas malhas: uma por setor do horizonte, o chão e a faixa de névoa. */
export class BackdropView {
  readonly root = new Group();
  private readonly owned: { dispose(): void }[] = [];

  constructor(level: LevelDef, private readonly def: Surroundings, sky: Texture, amb: readonly Vector3[], mapSize: number) {
    const { min, max } = level.bounds, cx = (min[0] + max[0]) / 2, cz = (min[2] + max[2]) / 2, sun = level.env.sun;
    const dir = sun ? new Vector3(...sun.dir).normalize().negate() : new Vector3(0, 1, 0);
    const side = new Vector3().add(amb[0]!).add(amb[1]!).add(amb[4]!).add(amb[5]!).multiplyScalar(0.25);
    const shared = {
      uSky: { value: sky }, uNoise: { value: noiseTexture() }, uSunDir: { value: dir }, uSun: { value: new Color(sun?.color ?? 0).multiplyScalar(sun?.intensity ?? 0) },
      uUp: { value: amb[2]!.clone() }, uSide: { value: side }, uDown: { value: amb[3]!.clone() }, uHaze: { value: def.haze }, uGain: { value: def.gain },
    };
    const mat = (vertexShader: string, fragmentShader: string, uniforms: object = {}, o: { side?: Side; transparent?: boolean; depthWrite?: boolean } = {}): ShaderMaterial => {
      const s = new ShaderMaterial({ vertexShader, fragmentShader, uniforms: { ...shared, ...uniforms }, side: FrontSide, ...o });
      this.owned.push(s);
      return s;
    };
    const casters = def.pieces.filter((p) => p.form !== 'blob' && p.s[1] > 3.5 && Math.min(p.s[0], p.s[2]) > 2.5).map(boxOf);
    for (const s of level.solids) if (s.castShadow && s.shape === 'box' && !s.rx && !s.rz && s.p[1] + s.s[1] / 2 > 2.3 && Math.max(s.s[0], s.s[2]) > 6 && s.s[1] > 1.5) casters.push({ cx: s.p[0], cy: s.p[1], cz: s.p[2], hx: s.s[0] / 2, hy: s.s[1] / 2, hz: s.s[2] / 2 });

    const facade = mat(VERT, FRAG, { uLit: { value: def.lit } });
    const bags = Array.from({ length: SECTORS }, (): Bag => ({ pos: [], nor: [], uv: [], col: [], info: [], idx: [] }));
    for (const p of def.pieces) {
      const bag = bags[Math.min(SECTORS - 1, Math.floor(((Math.atan2(p.p[2] - cz, p.p[0] - cx) / Math.PI + 1) / 2) * SECTORS))]!;
      const near = Math.hypot(p.p[0] - cx, p.p[2] - cz) < 170;
      this.piece(bag, p, near ? casters : null, dir);
    }
    this.hills(bags, cx, cz);
    for (const b of bags) this.mesh(b, facade, 4);

    const S = 2 * 230, rect = [cx - S / 2, cz - S / 2, S, S] as const;
    const ground = mat(GROUND_VERT, GROUND, { ...this.paint(rect, casters, dir, mapSize), uRect: { value: rect }, uBase: { value: new Color(def.ground) }, uCut: { value: def.shore ?? -1e6 } });
    const geo = new BufferGeometry(), pts: number[] = [], idx: number[] = [], N = 48;
    pts.push(cx, def.y, cz);
    for (let i = 0; i <= N; i++) { const a = (i / N) * Math.PI * 2; pts.push(cx + Math.cos(a) * REACH, def.y, cz + Math.sin(a) * REACH); if (i < N) idx.push(0, i + 2, i + 1); }
    geo.setAttribute('position', new Float32BufferAttribute(pts, 3)); geo.setIndex(idx);
    this.put(geo, ground, 5);

    if (def.shore !== undefined) {
      const time = { value: 0 }, sea = new BufferGeometry();
      sea.setAttribute('position', new Float32BufferAttribute([cx - REACH, -3, cz - REACH, cx - REACH, -3, cz + REACH, def.shore + 0.5, -3, cz + REACH, def.shore + 0.5, -3, cz - REACH], 3)); sea.setIndex([0, 1, 2, 0, 2, 3]);
      this.put(sea, mat(GROUND_VERT, WATER, { uTime: time }), 6).onBeforeRender = () => { time.value = performance.now() / 1000; };
    }

    const veil = new BufferGeometry(), vp: number[] = [], vi: number[] = [];
    for (let i = 0; i <= N; i++) { const a = (i / N) * Math.PI * 2, x = cx + Math.cos(a) * REACH * 0.97, z = cz + Math.sin(a) * REACH * 0.97; vp.push(x, -30, z, x, 60, z); if (i < N) vi.push(i * 2, i * 2 + 1, i * 2 + 2, i * 2 + 2, i * 2 + 1, i * 2 + 3); }
    veil.setAttribute('position', new Float32BufferAttribute(vp, 3)); veil.setIndex([...vi, ...[...vi].reverse()]);
    this.put(veil, mat(GROUND_VERT, VEIL, {}, { transparent: true, depthWrite: false }), -5);
  }

  private put(geo: BufferGeometry, mat: ShaderMaterial, order: number): Mesh {
    const mesh = new Mesh(geo, mat);
    mesh.renderOrder = order;
    mesh.matrixAutoUpdate = false;
    this.owned.push(geo);
    this.root.add(mesh);
    return mesh;
  }
  private mesh(b: Bag, mat: ShaderMaterial, order: number): void {
    if (!b.idx.length) return;
    const g = new BufferGeometry();
    g.setAttribute('position', new Float32BufferAttribute(b.pos, 3)); g.setAttribute('normal', new Float32BufferAttribute(b.nor, 3)); g.setAttribute('uv', new Float32BufferAttribute(b.uv, 2));
    g.setAttribute('color', new Float32BufferAttribute(b.col, 3)); g.setAttribute('info', new Float32BufferAttribute(b.info, 4));
    g.setIndex(new BufferAttribute(new Uint32Array(b.idx), 1));
    this.put(g, mat, order);
  }

  /** `info`: estilo, semente, quanto sol chega (0–0,99, +1 se a peça está virada em Z) e altura relativa. */
  private piece(b: Bag, p: Piece, casters: readonly Box[] | null, sun: Vector3): void {
    const [sx, sy, sz] = p.s, style = STYLE[p.look];
    tint.set(p.tint);
    m.compose(v.set(...p.p), q.setFromEuler(e.set(0, p.ry, p.rz)), one);
    const turned = Math.abs(Math.sin(p.ry)) > 0.7 ? 1 : 0;
    const big = casters && (p.look === 'homes' || p.look === 'office' || p.look === 'shed') && p.form === 'box';
    const put = (x: number, y: number, z: number, nx: number, ny: number, nz: number, u: number, w: number, dim = 1): void => {
      v.set(x, y, z).applyMatrix4(m); n.set(nx, ny, nz).applyQuaternion(q);
      b.pos.push(v.x, v.y, v.z); b.nor.push(n.x, n.y, n.z); b.uv.push(u, w); b.col.push(tint.r * dim, tint.g * dim, tint.b * dim);
      const lit = big && n.dot(sun) > 0 ? sunAt(casters, v.x + n.x * 0.4, Math.max(0.5, v.y - 0.3), v.z + n.z * 0.4, sun) : 1;
      b.info.push(style, p.seed, turned + lit * 0.99, y / sy + 0.5);
    };
    const face = (c: readonly (readonly [number, number, number])[], nx: number, ny: number, nz: number, uw: number, vh: number): void => {
      const at = b.pos.length / 3;
      c.forEach((k, i) => put(k[0], k[1], k[2], nx, ny, nz, i === 1 || i === 2 ? uw : 0, i > 1 ? vh : 0));
      b.idx.push(at, at + 1, at + 2); if (c.length === 4) b.idx.push(at, at + 2, at + 3);
    };
    const hx = sx / 2, hy = sy / 2, hz = sz / 2, floors = p.look === 'homes' || p.look === 'office' ? Math.max(1, Math.round(sy / 3.1)) : 1;
    const cells = (len: number): number => Math.max(1, Math.round(len / (p.look === 'office' ? 1.9 : p.look === 'shed' ? 3.4 : 2.7)));
    if (p.form === 'box') {
      face([[hx, -hy, hz], [hx, -hy, -hz], [hx, hy, -hz], [hx, hy, hz]], 1, 0, 0, cells(sz), floors); face([[-hx, -hy, -hz], [-hx, -hy, hz], [-hx, hy, hz], [-hx, hy, -hz]], -1, 0, 0, cells(sz), floors);
      face([[-hx, -hy, hz], [hx, -hy, hz], [hx, hy, hz], [-hx, hy, hz]], 0, 0, 1, cells(sx), floors); face([[hx, -hy, -hz], [-hx, -hy, -hz], [-hx, hy, -hz], [hx, hy, -hz]], 0, 0, -1, cells(sx), floors);
      face([[-hx, hy, hz], [hx, hy, hz], [hx, hy, -hz], [-hx, hy, -hz]], 0, 1, 0, 1, 1);
      if (p.p[1] - hy > 1) face([[-hx, -hy, -hz], [hx, -hy, -hz], [hx, -hy, hz], [-hx, -hy, hz]], 0, -1, 0, 1, 1);
    } else if (p.form === 'gable') {
      const k = Math.hypot(sy, hz), ny = hz / k, nz = sy / k;
      face([[-hx, -hy, hz], [hx, -hy, hz], [hx, hy, 0], [-hx, hy, 0]], 0, ny, nz, 1, 1); face([[hx, -hy, -hz], [-hx, -hy, -hz], [-hx, hy, 0], [hx, hy, 0]], 0, ny, -nz, 1, 1);
      face([[hx, -hy, hz], [hx, -hy, -hz], [hx, hy, 0]], 1, 0, 0, 1, 1); face([[-hx, -hy, -hz], [-hx, -hy, hz], [-hx, hy, 0]], -1, 0, 0, 1, 1);
      face([[-hx, -hy, -hz], [hx, -hy, -hz], [hx, -hy, hz], [-hx, -hy, hz]], 0, -1, 0, 1, 1);
    } else if (p.form === 'cyl') {
      const N = sx > 1.5 ? 16 : 6, at = b.pos.length / 3;
      for (let i = 0; i <= N; i++) { const a = (i / N) * Math.PI * 2, x = Math.sin(a), z = Math.cos(a); put(x * hx, -hy, z * hz, x, 0, z, 0, 0); put(x * hx, hy, z * hz, x, 0, z, 0, 0); if (i < N) { const k = at + i * 2; b.idx.push(k, k + 2, k + 3, k, k + 3, k + 1); } }
      const top = b.pos.length / 3; put(0, hy, 0, 0, 1, 0, 0, 0);
      for (let i = 0; i <= N; i++) { const a = (i / N) * Math.PI * 2; put(Math.sin(a) * hx, hy, Math.cos(a) * hz, 0, 1, 0, 0, 0); if (i < N) b.idx.push(top, top + 1 + i, top + 2 + i); }
    } else {
      const src = BLOB.getAttribute('position'), at = b.pos.length / 3;
      for (let i = 0; i < src.count; i++) {
        const x = src.getX(i), y = src.getY(i), z = src.getZ(i), r = 0.9 + 0.13 * Math.sin(x * 4.1 + p.seed * 40) * Math.sin(y * 3.7 + 1) + 0.07 * Math.sin(z * 6.1 + p.seed * 17);
        put(x * hx * r, y * hy * r, z * hz * r, x, y, z, 0, -1, 0.75 + 0.25 * (y * 0.5 + 0.5)); b.idx.push(at + i);
      }
    }
  }

  private hills(bags: Bag[], cx: number, cz: number): void {
    const { hills: h, shore } = this.def, N = 24;
    tint.set(h.tint);
    bags.forEach((b, s) => {
      const at = b.pos.length / 3;
      for (let i = 0; i <= N; i++) {
        const a = -Math.PI + ((s + i / N) / SECTORS) * Math.PI * 2, H = ridge(a, h.h), ca = Math.cos(a), sa = Math.sin(a), sea = shore !== undefined && cx + ca * 300 < shore;
        for (const [r, y] of [[RIDGE - 62, sea ? 1 : this.def.y], [RIDGE - 26, H * 0.55], [RIDGE, H], [RIDGE + 40, H * 0.4]] as const) {
          b.pos.push(cx + ca * r, y, cz + sa * r); n.set(-ca * 0.55, 0.83, -sa * 0.55); b.nor.push(n.x, n.y, n.z); b.uv.push(0, -1); b.col.push(tint.r, tint.g, tint.b); b.info.push(STYLE.leaf, 0.3, 0.99, 0);
        }
        if (i < N) for (let k = 0; k < 3; k++) { const o = at + i * 4 + k; b.idx.push(o, o + 1, o + 4, o + 1, o + 5, o + 4); }
      }
    });
  }

  /** Pinta ruas, calçadas e as sombras dos prédios em duas texturas. */
  private paint([x0, z0, w]: readonly [number, number, number, number], casters: readonly Box[], sun: Vector3, size: number): { uMap: { value: Texture }; uShade: { value: Texture } } {
    const make = (n: number, bg: string, draw: (g: CanvasRenderingContext2D, k: number) => void): CanvasTexture => {
      const c = document.createElement('canvas'); c.width = c.height = n;
      const g = c.getContext('2d')!; g.fillStyle = bg; g.fillRect(0, 0, n, n); draw(g, n / w);
      const t = new CanvasTexture(c); t.anisotropy = 4; this.owned.push(t);
      return t;
    };
    const css = (c: number): string => `#${c.toString(16).padStart(6, '0')}`;
    const map = make(size, css(this.def.ground), (g, k) => {
      for (const r of this.def.paint) {
        g.fillStyle = css(r.color);
        const X = (r.x0 - x0) * k, Z = (r.z0 - z0) * k, W = (r.x1 - r.x0) * k, D = (r.z1 - r.z0) * k;
        if (!r.dash) { g.fillRect(X, Z, W, D); continue; }
        const step = r.dash * k;
        g.globalAlpha = 0.7;
        if (W > D) for (let o = 0; o < W; o += step * 2) g.fillRect(X + o, Z, step, Math.max(D, 0.8)); else for (let o = 0; o < D; o += step * 2) g.fillRect(X, Z + o, Math.max(W, 0.8), step);
        g.globalAlpha = 1;
      }
    });
    map.colorSpace = SRGBColorSpace;
    const shade = make(1024, '#000', (g, k) => {
      if (sun.y < 0.05) return;
      g.filter = 'blur(1.5px)'; g.fillStyle = '#fff';
      for (const c of casters) {
        const h = Math.min(60, c.cy + c.hy), ox = (-sun.x / sun.y) * h, oz = (-sun.z / sun.y) * h;
        const p = [[-1, -1], [1, -1], [1, 1], [-1, 1]].flatMap(([a, b]): [number, number][] => { const x = c.cx + a! * c.hx, z = c.cz + b! * c.hz; return [[x, z], [x + ox, z + oz]]; });
        g.beginPath(); hull(p).forEach(([x, z], i) => { const X = (x - x0) * k, Z = (z - z0) * k; if (i) g.lineTo(X, Z); else g.moveTo(X, Z); }); g.closePath(); g.fill();
      }
    });
    return { uMap: { value: map }, uShade: { value: shade } };
  }

  dispose(): void { for (const o of this.owned) o.dispose(); this.root.removeFromParent(); }
}

const BLOB = new IcosahedronGeometry(1, 2);

function boxOf(p: Piece): Box {
  const t = Math.abs(Math.sin(p.ry)) > 0.7, sx = t ? p.s[2] : p.s[0], sz = t ? p.s[0] : p.s[2];
  return { cx: p.p[0], cy: p.p[1], cz: p.p[2], hx: sx / 2, hy: p.s[1] / 2, hz: sz / 2 };
}

/** 1 com sol, 0 na sombra de outro volume. */
function sunAt(casters: readonly Box[], x: number, y: number, z: number, s: Vector3): number {
  for (const c of casters) {
    if (c.cy + c.hy < y || Math.abs(c.cx - x) > 70 || Math.abs(c.cz - z) > 70) continue;
    let a = 0.01, b = 200;
    for (const [o, d, h] of [[x - c.cx, s.x, c.hx], [y - c.cy, s.y, c.hy], [z - c.cz, s.z, c.hz]] as const) {
      const i = 1 / (d || 1e-9), t0 = (-h - o) * i, t1 = (h - o) * i;
      a = Math.max(a, Math.min(t0, t1)); b = Math.min(b, Math.max(t0, t1));
    }
    if (a < b) return 0;
  }
  return 1;
}

/** Contorno convexo (cadeia monótona). */
function hull(p: [number, number][]): [number, number][] {
  p.sort((a, b) => a[0] - b[0] || a[1] - b[1]);
  const half = (list: [number, number][]): [number, number][] => { const o: [number, number][] = []; for (const c of list) { while (o.length > 1) { const a = o[o.length - 2]!, b = o[o.length - 1]!; if ((b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0]) > 0) break; o.pop(); } o.push(c); } o.pop(); return o; };
  return [...half(p), ...half([...p].reverse())];
}
