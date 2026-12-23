import { ACESFilmicToneMapping, DepthTexture, HalfFloatType, NoBlending, PCFSoftShadowMap, PerspectiveCamera, SRGBColorSpace, UnsignedIntType, Vector2, Vector4, WebGLRenderer, WebGLRenderTarget, type Camera, type Fog, type InstancedMesh, type Material, type Mesh, type Object3D, type Scene } from 'three';
import { EffectComposer } from 'three/examples/jsm/postprocessing/EffectComposer.js';
import { GTAOPass } from 'three/examples/jsm/postprocessing/GTAOPass.js';
import { FullScreenQuad } from 'three/examples/jsm/postprocessing/Pass.js';
import { RenderPass } from 'three/examples/jsm/postprocessing/RenderPass.js';
import { ShaderPass } from 'three/examples/jsm/postprocessing/ShaderPass.js';
import { UnrealBloomPass } from 'three/examples/jsm/postprocessing/UnrealBloomPass.js';
import type { SmokeCloud } from '../combat/grenades';
import { SmokePass } from '../combat/SmokePass';
import type { ProbeGrid } from '../levels/LevelView';
import { CUTS, Governor } from './governor';
import { QUALITY, type QualityId, type QualityPreset, type Settings } from './settings';

/** O passo de AO redesenha a cena com um material próprio, sem recorte nem transparência: folhas, grades e fumaça ficam de fora para não virarem retângulos escuros. */
class SolidGTAOPass extends GTAOPass {
  /** Só passa a imagem adiante, sem calcular o AO: a fumaça foi montada contando com a troca de alvos deste passo. */
  bare = false;
  private readonly quad = new FullScreenQuad(this.copyMaterial);

  override render(...args: Parameters<GTAOPass['render']>): void {
    if (this.bare) {
      const [gl, write, read] = args, clear = gl.autoClear;
      this.copyMaterial.uniforms.tDiffuse!.value = read.texture;
      this.copyMaterial.blending = NoBlending;
      gl.setRenderTarget(write);
      gl.autoClear = false;
      this.quad.render(gl);
      gl.autoClear = clear;
      return;
    }
    const hidden: Object3D[] = [];
    this.scene.traverseVisible((o) => {
      const m = (o as Mesh).material as Material | Material[] | undefined;
      if (m && !Array.isArray(m) && (m.alphaTest > 0 || m.transparent)) hidden.push(o);
    });
    for (const o of hidden) o.visible = false;
    super.render(...args);
    for (const o of hidden) o.visible = true;
  }
}

/** Tone mapping, gradação, vinheta, dano, atordoamento e suavização de bordas numa passada só. */
const FINAL = {
  name: 'Final',
  uniforms: { tDiffuse: { value: null }, uExposure: { value: 1 }, uHurt: { value: 0 }, uLow: { value: 0 }, uTime: { value: 0 }, uPx: { value: new Vector2() }, uFxaa: { value: 1 }, uGrain: { value: 1 }, uDaze: { value: new Vector2() } },
  vertexShader: 'varying vec2 vUv; void main(){ vUv = uv; gl_Position = projectionMatrix * modelViewMatrix * vec4(position,1.0); }',
  fragmentShader: /* glsl */ `
    varying vec2 vUv; uniform sampler2D tDiffuse; uniform float uExposure, uHurt, uLow, uTime, uFxaa, uGrain; uniform vec2 uPx, uDaze;
    vec3 aces(vec3 v){ mat3 a = mat3(0.59719,0.076,0.0284,0.35458,0.90834,0.13383,0.04823,0.01566,0.83777); mat3 b = mat3(1.60475,-0.10208,-0.00327,-0.53108,1.10813,-0.07276,-0.07367,-0.00605,1.07602);
      v = a*v; vec3 n = v*(v+0.0245786)-0.000090537; vec3 d = v*(0.983729*v+0.4329510)+0.238081; return clamp(b*(n/d),0.0,1.0); }
    vec3 tone(vec3 l){ vec3 c = aces(l*uExposure/0.75); return mix(c*12.92, 1.055*pow(c,vec3(1.0/2.4))-0.055, step(0.0031308,c)); }
    vec3 tone(vec2 u){ return tone(texture2D(tDiffuse,u).rgb); }
    float lum(vec3 c){ return dot(c, vec3(0.299,0.587,0.114)); }
    void main(){
      vec2 q = vUv-0.5; float v = dot(q,q); vec3 c;
      // Vista turva no lugar da suavização de bordas: custo parecido, e nenhum quando não há atordoamento.
      if(uDaze.y > 0.01){
        vec2 r = vec2(uPx.x/uPx.y,1.0)*uDaze.y*(0.003+0.026*smoothstep(0.0,0.4,v)); c = texture2D(tDiffuse,vUv).rgb;
        for(int i=1;i<12;i++){ float k = float(i); c += min(texture2D(tDiffuse,vUv+vec2(cos(k*2.4),sin(k*2.4))*sqrt(k/11.0)*r).rgb, 8.0); }
        c = tone(c/12.0);
      } else c = tone(vUv);
      if(uFxaa > 0.5 && uDaze.y <= 0.01){
        vec3 a = tone(vUv+vec2(-1.0,-1.0)*uPx), b = tone(vUv+vec2(1.0,-1.0)*uPx), d = tone(vUv+vec2(-1.0,1.0)*uPx), e = tone(vUv+vec2(1.0,1.0)*uPx);
        float la=lum(a), lb=lum(b), ld=lum(d), le=lum(e), lc=lum(c); float mn=min(lc,min(min(la,lb),min(ld,le))), mx=max(lc,max(max(la,lb),max(ld,le)));
        if(mx-mn > max(0.04, mx*0.12)){ vec2 dir = vec2(-((la+lb)-(ld+le)), (la+ld)-(lb+le)); float r = max((la+lb+ld+le)*0.03, 0.008); dir = clamp(dir/(min(abs(dir.x),abs(dir.y))+r), -6.0, 6.0)*uPx;
          vec3 s1 = 0.5*(tone(vUv+dir*(1.0/3.0-0.5))+tone(vUv+dir*(2.0/3.0-0.5))); vec3 s2 = s1*0.5+0.25*(tone(vUv-dir*0.5)+tone(vUv+dir*0.5)); float l2=lum(s2); c = (l2<mn||l2>mx)?s1:s2; }
      }
      float g = lum(c);
      c = mix(vec3(g), c, mix(1.06, 0.35, uLow));
      c = mix(c, c*vec3(0.95,1.0,1.03)+vec3(0.0,0.006,0.008), 1.0-smoothstep(0.0,0.5,g));
      c = mix(c, vec3(g)*0.85+0.05, uDaze.x*0.6);
      c *= (1.0 - v*0.75)*(1.0 - uDaze.x*smoothstep(0.03,0.42,v)*0.85);
      c = mix(c, vec3(0.5,0.05,0.02), clamp(uHurt*smoothstep(0.05,0.5,v)*1.3,0.0,0.85));
      float n = fract(sin(dot(vUv*vec2(1920.0,1080.0)+uTime*61.0, vec2(12.9898,78.233)))*43758.5453);
      c += (n-0.5)*0.022*uGrain;
      gl_FragColor = vec4(c,1.0);
    }`,
};

export class GameRenderer {
  readonly gl: WebGLRenderer;
  readonly camera = new PerspectiveCamera(75, 1, 0.05, 400);
  private composer: EffectComposer | null = null;
  private ao: SolidGTAOPass | null = null;
  private bloom: UnrealBloomPass | null = null;
  private smoke: SmokePass | null = null;
  private final: ShaderPass | null = null;
  preset: QualityPreset = QUALITY.medium;
  readonly governor = new Governor();
  private settings: Settings | null = null;
  private scene: Scene | null = null;
  private exposure = 1;

  constructor(readonly canvas: HTMLCanvasElement) {
    this.gl = new WebGLRenderer({ canvas, antialias: false, powerPreference: 'high-performance', stencil: false });
    this.gl.outputColorSpace = SRGBColorSpace;
    this.gl.toneMapping = ACESFilmicToneMapping;
    this.gl.shadowMap.enabled = true;
    this.gl.shadowMap.type = PCFSoftShadowMap;
    this.gl.info.autoReset = false;
    // De perto para longe: o que está atrás de uma parede nem chega a ser pintado.
    this.gl.setOpaqueSort((a, b) => a.groupOrder - b.groupOrder || a.renderOrder - b.renderOrder || a.z - b.z || a.id - b.id);
  }

  suggestQuality(): QualityId {
    const gl = this.gl.getContext();
    const ext = gl.getExtension('WEBGL_debug_renderer_info');
    const name = String(gl.getParameter(ext ? ext.UNMASKED_RENDERER_WEBGL : gl.RENDERER));
    if (/swiftshader|llvmpipe|basic render|intel|uhd|iris|mali|adreno/i.test(name)) return 'low';
    return /rtx|radeon rx|geforce gtx 1[06-9]|apple m\d/i.test(name) ? 'high' : 'medium';
  }

  apply(s: Settings): void {
    const old = this.settings;
    this.settings = s;
    this.preset = QUALITY[s.quality];
    // Mexer no volume com o jogo pausado não refaz a busca pela resolução.
    this.govern(old?.quality === s.quality && old.resolution === s.resolution);
    this.resize();
  }

  get pixelRatio(): number { return Math.min(window.devicePixelRatio || 1, this.preset.maxPixelRatio) * (this.settings?.resolution ?? 1) * this.governor.scale; }
  /** De quantas em quantas atualizações normais a sombra é refeita. */
  get shadowStride(): number { return this.governor.cuts.has('shadows') ? 2 : 1; }

  /** Recomeça o ajuste automático com tudo ligado. */
  private govern(keepScale: boolean): void {
    this.governor.reset(this.settings?.autoResolution ?? false, CUTS.filter((c) => c === 'ao' ? this.ao : c === 'bloom' ? this.bloom : true), keepScale);
  }

  resize(): void {
    const w = Math.max(1, window.innerWidth), h = Math.max(1, window.innerHeight);
    this.gl.setPixelRatio(this.pixelRatio);
    this.gl.setSize(w, h, false);
    this.camera.aspect = w / h;
    this.camera.updateProjectionMatrix();
    this.composer?.setPixelRatio(this.pixelRatio);
    this.composer?.setSize(w, h);
    if (this.final) (this.final.uniforms.uPx!.value as Vector2).set(1 / (w * this.pixelRatio), 1 / (h * this.pixelRatio));
  }

  /** Monta a cadeia de passes para uma fase. */
  setup(scene: Scene, overlay: Scene, overlayCam: Camera, exposure: number): void {
    const same = scene === this.scene;
    this.teardown();
    const size = this.gl.getDrawingBufferSize(new Vector2());
    const c = new EffectComposer(this.gl, new WebGLRenderTarget(size.x, size.y, { type: HalfFloatType, samples: this.preset.msaa }));
    const main = new RenderPass(scene, this.camera);
    c.addPass(main);
    if (this.preset.ao) {
      this.ao = new SolidGTAOPass(scene, this.camera, size.x, size.y);
      this.ao.updateGtaoMaterial({ radius: 0.45, distanceExponent: 1.4, thickness: 1, scale: 1.1, samples: 12 });
      this.ao.blendIntensity = 0.85;
      c.addPass(this.ao);
    }
    // A fumaça lê a profundidade em que a cena foi desenhada.
    for (const rt of [c.renderTarget1, c.renderTarget2]) rt.depthTexture = new DepthTexture(rt.width, rt.height, UnsignedIntType);
    this.smoke = new SmokePass(this.camera, this.preset, scene.fog as Fog | null, this.ao !== null);
    c.addPass(this.smoke);
    const vm = new RenderPass(overlay, overlayCam);
    vm.clear = false;
    vm.clearDepth = true;
    c.addPass(vm);
    if (this.preset.bloom && !this.settings?.reduceEffects) c.addPass(this.bloom = new UnrealBloomPass(new Vector2(size.x / 2, size.y / 2), 0.28, 0.55, 1.1));
    this.final = new ShaderPass(FINAL);
    this.exposure = exposure;
    this.final.uniforms.uExposure!.value = exposure;
    this.final.uniforms.uFxaa!.value = 1;
    this.final.uniforms.uGrain!.value = this.settings?.reduceEffects ? 0 : 1;
    c.addPass(this.final);
    this.composer = c;
    this.govern(same);
    this.scene = scene;
    this.resize();
  }

  /** Entrega as nuvens do quadro; sem nenhuma, o passe não custa nada. */
  clouds(list: readonly SmokeCloud[], probes: ProbeGrid): void {
    const { composer: c, smoke, ao } = this;
    if (!c || !smoke) return;
    smoke.sync(list, probes);
    if (ao) { ao.bare = this.governor.cuts.has('ao'); ao.enabled = !ao.bare || smoke.enabled; }
    for (const rt of [c.renderTarget1, c.renderTarget2]) rt.resolveDepthBuffer = smoke.enabled;
  }

  grade(hurt: number, low: number, time: number, adapt: number): void {
    const u = this.final?.uniforms;
    if (!u) return;
    u.uExposure!.value = this.exposure * adapt;
    u.uHurt!.value = hurt; u.uLow!.value = low; u.uTime!.value = time % 10;
  }

  /** Atordoamento, 0–1: cor lavada com bordas escuras, e embaçado. */
  daze(haze: number, blur: number): void { (this.final?.uniforms.uDaze!.value as Vector2 | undefined)?.set(haze, blur); }

  render(dt: number): void {
    this.gl.info.reset();
    this.composer?.render(dt);
    this.adapt(dt);
  }

  /** Compila os materiais para o alvo em que serão desenhados; para a tela o programa seria outro. */
  async compile(scene: Scene, camera: Camera): Promise<void> {
    this.gl.setRenderTarget(this.composer?.renderTarget1 ?? null);
    const done = this.gl.compileAsync(scene, camera);
    this.gl.setRenderTarget(null);
    await done;
  }

  /** Desenha uma vez tudo o que existe, até o que está escondido, para nada ser enviado à placa no meio da partida. */
  warm(...scenes: Scene[]): void {
    const undo: (() => void)[] = [];
    for (const s of scenes) s.traverse((o) => {
      const { visible, frustumCulled } = o, m = o as InstancedMesh, count = m.isInstancedMesh ? m.count : 0;
      undo.push(() => { o.visible = visible; o.frustumCulled = frustumCulled; if (m.isInstancedMesh) m.count = count; });
      o.visible = true; o.frustumCulled = false;
      if (m.isInstancedMesh && !count) m.count = 1;
    });
    this.gl.shadowMap.needsUpdate = true;
    this.composer?.render(0);
    for (const f of undo) f();
  }

  /** Render direto, usado pela loja. */
  renderPlain(scene: Scene, camera: Camera): void { this.gl.setRenderTarget(null); this.gl.info.reset(); this.gl.render(scene, camera); }

  /** Persegue 60 FPS: primeiro a resolução, depois os efeitos. Desligar um passe não recria nem recompila nada. */
  private adapt(dt: number): void {
    if (this.governor.update(dt) === 'scale') this.resize();
    if (this.bloom) this.bloom.enabled = !this.governor.cuts.has('bloom');
  }

  teardown(): void {
    this.composer?.passes.forEach((p) => p.dispose());
    this.composer?.dispose();
    this.composer = null; this.ao = null; this.bloom = null; this.smoke = null; this.final = null; this.scene = null;
    this.gl.setRenderTarget(null);
    this.gl.setViewport(new Vector4(0, 0, window.innerWidth, window.innerHeight));
  }
}
