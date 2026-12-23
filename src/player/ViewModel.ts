import { AdditiveBlending, CanvasTexture, Color, DoubleSide, Euler, Group, MathUtils, Matrix4, Mesh, MeshBasicMaterial, MeshStandardMaterial, Object3D, PerspectiveCamera, PlaneGeometry, Quaternion, Scene, Vector3, type Texture } from 'three';
import { clone as cloneTree } from 'three/examples/jsm/utils/SkeletonUtils.js';
import type { AssetManager } from '../assets/AssetManager';
import { AmbientCube, dyeSleeves, dynamicMaterial } from '../assets/shading';
import type { MeleeKind, SwingSide } from '../combat/melee';
import type { GrenadeId } from '../data/grenades';
import { WEAPONS, type WeaponId } from '../data/weapons';
import type { ProbeGrid } from '../levels/LevelView';
import { GrenadeHold } from './GrenadeHold';
import { RecoilSpring, TurnSway } from './gunMotion';
import { HandRig, type HandFrame } from './handPoses';
import type { Player } from './Player';
import { ShieldHold } from './ShieldHold';

/** Peça móvel e sua posição de repouso. */
interface Piece { o: Object3D; rest: Vector3 }
/** Segundos do clarão na boca do cano. */
const FLASH_TIME = 0.05;
interface Gun { root: Object3D; mag?: Piece; bolt?: Piece; lever?: Object3D; pump?: Piece; barrels?: Object3D; sight: Vector3; muzzle: Object3D; reflex: boolean; }
/** Posição de quadril por arma: direita, baixo, frente. */
const HIP: Record<WeaponId, readonly [number, number, number]> = {
  pistol: [0.115, -0.165, -0.42], smg: [0.12, -0.2, -0.36], carbine: [0.12, -0.205, -0.36], shotgun: [0.125, -0.2, -0.37], marksman: [0.13, -0.21, -0.35],
  revolver: [0.115, -0.165, -0.42], bullpup: [0.12, -0.2, -0.34], drum: [0.125, -0.205, -0.36], dmr: [0.125, -0.205, -0.35], lmg: [0.13, -0.215, -0.35],
  autopistol: [0.115, -0.165, -0.42], pdw: [0.12, -0.2, -0.34], battle: [0.125, -0.205, -0.36], scout: [0.12, -0.205, -0.36], lever: [0.12, -0.195, -0.36], rotary: [0.13, -0.24, -0.34], minigun: [0.15, -0.265, -0.36], pump: [0.125, -0.2, -0.37],
  antimat: [0.14, -0.225, -0.35], precision: [0.125, -0.205, -0.35],
  knife: [0.15, -0.16, -0.4], karambit: [0.15, -0.16, -0.4],
};
/** Distância do olho à mira. */
const EYE: Record<WeaponId, number> = { pistol: 0.36, smg: 0.24, carbine: 0.22, shotgun: 0.24, marksman: 0.12, revolver: 0.36, bullpup: 0.22, drum: 0.24, dmr: 0.1, lmg: 0.2, autopistol: 0.36, pdw: 0.22, battle: 0.22, scout: 0.12, lever: 0.24, rotary: 0.3, minigun: 0.34, pump: 0.26, antimat: 0.12, precision: 0.12, knife: 0.4, karambit: 0.4 };
/** Para onde o carregador sai na recarga; sem entrada, cai para baixo. */
const MAG_OUT: Partial<Record<WeaponId, Vector3>> = { revolver: new Vector3(-0.1, -0.03, 0), pdw: new Vector3(-0.8, -0.25, 0.25), pump: new Vector3(-0.2, -1, 0.35) };
/** Curso da telha e do cartucho até a janela de carga, em metros. */
const PUMP_TRAVEL = 0.055;
const SHELL_NEAR = 0.03;
const SHELL_FAR = 0.17;
const DOWN = new Vector3(0, -1, 0);
const ONE = new Vector3(1, 1, 1);
const SLIDE = new Set<WeaponId>(['pistol', 'autopistol']);

/** Deslocamento da faca em relação ao repouso: posição e rotação (x, y, z). */
type Pose = readonly [number, number, number, number, number, number];
const REST: Pose = [0, 0, 0, 0, 0, 0];
/** Preparo, contato e fim de cada golpe. O corte alterna o lado; a volta começa onde a ida terminou. */
const SWINGS: Record<'right' | 'left' | 'stab', readonly [Pose, Pose, Pose]> = {
  right: [[0.1, 0.09, 0.04, 0.25, -0.7, -0.35], [-0.12, 0.11, -0.12, 0.08, 0.3, -0.75], [-0.27, 0.05, -0.03, 0, 1.05, -0.9]],
  left: [[-0.27, 0.07, -0.02, 0.05, 1.1, 0.5], [-0.12, 0.09, -0.13, 0.08, 0.25, 0.95], [0.1, 0.03, 0, 0, -0.7, 0.8]],
  stab: [[0.05, 0.04, 0.13, 0.12, -0.05, -0.2], [-0.13, 0.1, -0.2, 0.06, 0.02, -0.35], [-0.13, 0.09, -0.17, 0.03, 0.04, -0.4]],
};
const INSPECT: Pose = [-0.11, 0.07, 0.03, 0.55, 0.95, -0.5];
/** Centro do anel da karambit. */
const RING = new Vector3(0, -0.063, 0.023);
const INSPECT_TIME = 1.9;
const DRAW_TIME = 0.45;
const v = new Vector3(), v2 = new Vector3(), q = new Quaternion(), e = new Euler(0, 0, 0, 'YXZ');

/** Arma e braços em primeira pessoa, em cena própria para nunca atravessar paredes. */
export class ViewModel {
  readonly scene = new Scene();
  readonly camera = new PerspectiveCamera(54, 1, 0.01, 5);
  private readonly rig = new Group();
  private readonly guns = new Map<WeaponId, Gun>();
  private hands: HandRig | null = null;
  private left: Object3D | undefined;
  private readonly body = new Matrix4();
  private readonly held = new Matrix4();
  private readonly handFrame: HandFrame = { dt: 0, reach: 0, mag: new Vector3(), lever: 0, pump: 0, spin: 0 };
  private readonly cube = new AmbientCube();
  private readonly target = Array.from({ length: 6 }, () => new Vector3());
  private readonly mats: MeshStandardMaterial[] = [];
  private readonly flash: Mesh;
  private readonly dot: Mesh;
  private readonly tongue: Mesh;
  private flashT = 0;
  /** Força do clarão do último tiro. */
  private flare = 1;
  private bob = 0;
  /** Passada mostrada, em m/s: a da simulação muda em degraus de um passo. */
  private pace = 0;
  private readonly sway = new TurnSway();
  private readonly recoil = new RecoilSpring();
  private roll = 0;
  private boltT = 0;
  private reloadT = 0;
  private reloadLen = 0;
  /** 0 a 1: escopeta inclinada para receber cartuchos. */
  private feed = 0;
  private lower = 1;
  private sprint = 0;
  private land = 0;
  private sinceProbe = 9;
  private leverT = 0;
  private readonly pose: [number, number, number, number, number, number] = [0, 0, 0, 0, 0, 0];
  private swingT = -1;
  private hit: { path: readonly [Pose, Pose, Pose]; len: number; windup: number } = { path: SWINGS.stab, len: 1, windup: 0.1 };
  private inspectT = 0;
  private drawT = 0;
  /** Granada no lugar da arma. */
  private readonly nade = new GrenadeHold();
  /** Preso à câmera, sem o balanço da arma. */
  private readonly carry = new Group();
  private shield: ShieldHold | null = null;
  private readonly toShield = new Matrix4();
  current: WeaponId = 'pistol';
  /** Cor da manga; mudar vale na hora. */
  private readonly dye = new Color();

  constructor(tex: { flash: Texture; tongue: Texture }) {
    this.scene.add(this.rig, this.carry);
    this.flash = new Mesh(new PlaneGeometry(0.26, 0.26), new MeshBasicMaterial({ map: tex.flash, transparent: true, blending: AdditiveBlending, depthWrite: false }));
    this.flash.visible = false;
    // Duas folhas cruzadas ao longo do cano: a chama tem comprimento vista de lado.
    const side = new PlaneGeometry(0.13, 0.3).translate(0, 0.1, 0).rotateX(-Math.PI / 2);
    this.tongue = new Mesh(side, new MeshBasicMaterial({ map: tex.tongue, transparent: true, blending: AdditiveBlending, depthWrite: false, side: DoubleSide }));
    const cross = new Mesh(side, this.tongue.material);
    cross.rotation.z = Math.PI / 2;
    this.tongue.add(cross);
    this.flash.add(this.tongue);
    this.rig.add(this.flash);
    this.dot = new Mesh(new PlaneGeometry(0.0045, 0.0045), new MeshBasicMaterial({ map: dotTexture(), transparent: true, blending: AdditiveBlending, depthTest: false, depthWrite: false, color: 0xff4a28 }));
    this.dot.position.z = -0.5;
    this.dot.renderOrder = 10;
    this.scene.add(this.dot);
  }

  private prep(o: Object3D, dyed = false): Object3D {
    const c = cloneTree(o);
    c.traverse((n) => {
      const m = n as Mesh;
      if (!m.isMesh) return;
      m.frustumCulled = false;
      const src = m.material as MeshStandardMaterial;
      if (src.name === 'glass' || m.name.startsWith('lens')) { m.material = new MeshBasicMaterial({ color: 0x6fa0b0, transparent: true, opacity: 0.07, depthWrite: false }); return; }
      const mat = dynamicMaterial(src.clone(), this.cube, 1.25);
      if (dyed) dyeSleeves(mat, this.dye);
      this.mats.push(mat);
      m.material = mat;
    });
    return c;
  }
  sleeve(color: string): void { this.dye.set(color); }

  private addGun(id: WeaponId, model: Object3D): void {
    if (this.guns.has(id)) return;
    const root = this.prep(model);
    const at = (n: string): Vector3 => root.getObjectByName(n)?.position.clone() ?? new Vector3(0, 0.1, 0);
    let reflex = false;
    root.traverse((n) => { reflex ||= (n as Mesh).isMesh && (n as Mesh).material instanceof MeshBasicMaterial; });
    root.visible = false;
    this.rig.add(root);
    const piece = (n: string): Piece | undefined => { const o = root.getObjectByName(n); return o && { o, rest: o.position.clone() }; };
    this.guns.set(id, { root, mag: piece('mag'), bolt: piece('bolt'), lever: root.getObjectByName('lever'), pump: piece('pump'), barrels: root.getObjectByName('barrels'), sight: at('sight'), muzzle: root.getObjectByName('muzzle') ?? root, reflex });
  }
  /** Traz uma arma comprada no meio da partida; se ela já está na mão, aparece ao chegar. */
  async bring(assets: AssetManager, id: WeaponId): Promise<void> {
    if (this.guns.has(id)) return;
    const model = await assets.model(`models/weapons/${id}.glb`, true);
    this.addGun(id, model);
    if (this.current === id && !this.nade.active) this.guns.get(id)!.root.visible = true;
  }

  async load(assets: AssetManager, ids: readonly WeaponId[], grenades: readonly GrenadeId[] = [], shield = false, sleeve: string | null = null): Promise<void> {
    const [arms, ...guns] = await Promise.all([assets.model('models/weapons/arms.glb', true), ...ids.map((i) => assets.model(`models/weapons/${i}.glb`, true))]);
    if (sleeve) this.sleeve(sleeve);
    this.hands = new HandRig(this.prep(arms!, sleeve !== null));
    this.hands.setWeapon(this.current);
    this.rig.add(this.hands.root);
    this.left = this.hands.root.getObjectByName('hand_l');
    ids.forEach((id, i) => this.addGun(id, guns[i]!));
    for (const id of grenades) this.nade.add(id, this.prep(await assets.model(`models/grenades/${id}.glb`, true)), this.rig);
    if (shield) this.shield = new ShieldHold(this.prep(await assets.model('models/gear/shield.glb', true)), this.carry);
  }

  /** Granada na mão, até o próximo `setWeapon`. */
  holdGrenade(id: GrenadeId): void {
    this.setWeapon(this.current);
    for (const g of this.guns.values()) g.root.visible = false;
    this.drawT = 0;
    this.nade.show(id);
    this.hands?.holdGrenade(id);
  }
  setWeapon(id: WeaponId): void {
    this.nade.show(null);
    this.current = id;
    this.hands?.setWeapon(id);
    this.lower = 1;
    this.sway.rebase();
    this.reloadT = this.reloadLen = this.feed = this.leverT = this.inspectT = 0;
    this.swingT = -1;
    this.drawT = WEAPONS[id].melee ? DRAW_TIME : 0;
    for (const [k, g] of this.guns) g.root.visible = k === id;
  }
  fire(strength: number, soft: boolean): void { this.recoil.v += 1.6 + strength * 0.75; this.roll = (Math.random() - 0.5) * 0.05 * strength; this.flashT = FLASH_TIME; this.flare = soft ? 0.8 : 1.9; this.boltT = 1; this.leverT = 0.52; this.hands?.pull(); this.flash.rotation.z = Math.random() * 6.28; this.flash.scale.setScalar((0.75 + Math.random() * 0.45) * Math.min(1.4, 0.85 + strength * 0.15)); this.tongue.scale.z = 0.7 + Math.random() * 0.7; }
  swing(kind: MeleeKind, side: SwingSide, seconds: number, windup: number): void {
    this.hit = { path: SWINGS[kind === 'stab' ? 'stab' : side > 0 ? 'right' : 'left'], len: seconds, windup };
    this.swingT = this.inspectT = 0;
  }
  /** Tranco da lâmina ao encontrar corpo ou parede. */
  jolt(): void { this.recoil.v += 1.5; this.roll += (Math.random() - 0.5) * 0.12; }
  /** Tiro no escudo; abaixado, só o tranco aparece. */
  shieldHit(u: number, vert: number, raised: boolean, reduce: boolean): void { if (raised) this.shield?.hit(u, vert, reduce); else this.jolt(); }
  inspect(): void { if (this.inspectT <= 0) this.inspectT = INSPECT_TIME; }
  reload(seconds: number): void { this.reloadLen = seconds; this.reloadT = seconds; }
  stopReload(): void { this.reloadT = 0; }
  /** Bombeia sem atirar, depois de a mão voltar à telha. */
  rack(): void { this.leverT = 0.6; }
  landed(speed: number): void { this.land = Math.min(1, speed / 9); }

  /** `look` é o giro do jogador; `aimed` e `guard`, a mira e o escudo entre os dois últimos passos da simulação. */
  update(dt: number, p: Player, look: { yaw: number; pitch: number }, aimed: number, guard: number, main: PerspectiveCamera, probes: ProbeGrid, reduce: boolean): void {
    const g = this.guns.get(this.current);
    if (!g || !this.hands) return;
    this.camera.aspect = main.aspect;
    this.camera.fov = MathUtils.lerp(54, 44, aimed);
    this.camera.updateProjectionMatrix();
    this.camera.quaternion.copy(main.quaternion);
    this.sinceProbe += dt;
    if (this.sinceProbe > 0.1) { this.sinceProbe = 0; probes.sample(p.pos.x, p.pos.y + 1.3, p.pos.z, this.target); }
    this.cube.set(this.target, Math.min(1, dt * 5));

    const aim = aimed * aimed * (3 - 2 * aimed);
    const speed = Math.hypot(p.vel.x, p.vel.z);
    const k = reduce ? 0.35 : 1;
    this.bob += dt * (p.grounded ? 2.2 + speed * 1.55 : 0.5);
    this.pace = MathUtils.damp(this.pace, p.grounded ? Math.min(6, speed) : 0, 30, dt);
    const amp = Math.min(1, this.pace / 6) * (1 - aim * 0.88) * k;
    this.sway.update(dt, look.yaw, look.pitch);
    this.recoil.update(dt);
    this.roll = MathUtils.damp(this.roll, 0, 12, dt);
    this.boltT = Math.max(0, this.boltT - dt * 14);
    this.lower = MathUtils.damp(this.lower, p.switching > 0.2 ? 1 : 0, 13, dt);
    this.sprint = MathUtils.damp(this.sprint, p.sprinting && this.swingT < 0 ? 1 : 0, 9, dt);
    this.land = MathUtils.damp(this.land, 0, 9, dt);
    const breathe = Math.sin(this.bob * 0.35) * 0.0018 * (1 - aim * 0.7) * k;

    const hip = HIP[this.current];
    v.set(hip[0], hip[1], hip[2]);
    v2.set(-g.sight.x, -g.sight.y, -EYE[this.current] - g.sight.z);
    v.lerp(v2, aim);
    const sw = (1 - aim * 0.8) * k;
    v.x += Math.sin(this.bob) * 0.011 * amp + this.sway.x * 0.0035 * sw;
    v.y += -Math.abs(Math.cos(this.bob)) * 0.012 * amp + breathe - this.sway.y * 0.003 * sw - this.land * 0.05;
    v.z += this.recoil.x * 0.075 * (1 - aim * 0.35);
    e.set(this.recoil.x * 0.11 * (1 - aim * 0.75) + this.sway.y * 0.012 * sw, this.sway.x * 0.016 * sw, this.roll + this.sway.x * 0.012 * sw + Math.sin(this.bob) * 0.01 * amp);
    // Corrida: arma cruzada junto ao corpo.
    const s = this.sprint * (1 - aim);
    v.x -= 0.03 * s; v.y -= 0.035 * s; v.z += 0.05 * s;
    e.x -= 0.28 * s; e.y += 0.62 * s; e.z += 0.16 * s;
    v.y -= this.lower * 0.24; e.x -= this.lower * 0.7;
    // Escudo levantado: a outra mão recolhe a arma para trás da placa.
    const cover = guard * guard * (3 - 2 * guard);
    v.x += cover * 0.06; v.y -= cover * 0.13; v.z += cover * 0.17; e.x += cover * 0.85; e.z -= cover * 0.15;
    const hf = this.handFrame;
    hf.dt = dt; hf.reach = hf.lever = hf.pump = hf.spin = 0; hf.body = hf.rig = hf.shield = undefined;
    if (this.nade.active) {
      const k = HIP.knife;
      hf.body = this.body.compose(v2.set(v.x - hip[0] + k[0], v.y - hip[1] + k[1], v.z - hip[2] + k[2]), q.setFromEuler(e), ONE);
      hf.grenade = this.nade.pose(dt, p.hand, hip, v, e);
    } else hf.grenade = undefined;
    if (p.weapon.def.melee && !hf.grenade) { hf.body = this.body.compose(v, q.setFromEuler(e), ONE); this.knife(dt, g); }

    // Recarga: inclina, tira o carregador, encaixa outro e puxa o ferrolho.
    const outDir = MAG_OUT[this.current] ?? DOWN;
    let magOut = 0, magVisible = true;
    if (g.pump) {
      // Um cartucho por volta: sobe de baixo até a janela, entra, e a mão desce para buscar outro.
      this.feed = MathUtils.damp(this.feed, this.reloadT > 0 ? 1 : 0, 15, dt);
      this.reloadT = Math.max(0, this.reloadT - dt);
      const t = this.reloadLen ? 1 - this.reloadT / this.reloadLen : 1, l = this.feed;
      e.z -= 0.34 * l; e.x += 0.16 * l; v.y += 0.03 * l; v.x -= 0.03 * l;
      if (this.reloadT > 0) {
        magOut = MathUtils.lerp(SHELL_FAR, SHELL_NEAR, MathUtils.smoothstep(t, 0.05, 0.55) * (1 - MathUtils.smoothstep(t, 0.72, 1)));
        magVisible = t < 0.62;
        v.y += Math.sin(MathUtils.clamp((t - 0.5) / 0.2, 0, 1) * Math.PI) * 0.005;
      } else magOut = SHELL_NEAR * l;
      hf.reach = l;
    } else if (this.reloadT > 0) {
      this.reloadT = Math.max(0, this.reloadT - dt);
      const t = 1 - this.reloadT / this.reloadLen;
      const tilt = Math.sin(Math.min(1, t * 1.15) * Math.PI) ** 0.6;
      e.z -= 0.42 * tilt; e.x += 0.2 * tilt; v.y += 0.02 * tilt; v.x -= 0.03 * tilt;
      const out = MathUtils.smoothstep(t, 0.12, 0.34), back = MathUtils.smoothstep(t, 0.48, 0.72);
      magOut = (out - back) * 0.3;
      magVisible = !(t > 0.34 && t < 0.48);
      hf.reach = MathUtils.smoothstep(t, 0.02, 0.14) * (1 - MathUtils.smoothstep(t, 0.76, 0.92));
      if (t > 0.76 && t < 0.9) this.boltT = Math.max(this.boltT, Math.sin(((t - 0.76) / 0.14) * Math.PI));
      if (Math.abs(t - 0.72) < 0.04) v.y += 0.008;
    }
    // O tambor do revólver bascula para o lado em vez de cair.
    if (g.mag) { g.mag.o.position.copy(g.mag.rest).addScaledVector(outDir, magOut); g.mag.o.visible = magVisible || this.current === 'revolver'; }
    const slide = SLIDE.has(this.current);
    if (g.lever) {
      // Alavanca desce e volta depois do tiro, levando o ferrolho junto.
      this.leverT = Math.max(0, this.leverT - dt);
      const open = Math.sin(MathUtils.clamp((0.52 - this.leverT - 0.12) / 0.4, 0, 1) * Math.PI);
      if (this.reloadT <= 0) this.boltT = this.leverT > 0 ? open : 0;
      g.lever.rotation.x = open * 0.95; hf.lever = open;
      e.z -= open * 0.1; e.x += open * 0.05; v.y -= open * 0.008;
    }
    if (g.pump) {
      this.leverT = Math.max(0, this.leverT - dt);
      const open = Math.sin(MathUtils.clamp((0.52 - this.leverT - 0.12) / 0.36, 0, 1) * Math.PI);
      this.boltT = open;
      hf.pump = open * PUMP_TRAVEL;
      g.pump.o.position.z = g.pump.rest.z + hf.pump;
      e.z -= open * 0.05; e.x += open * 0.04; v.y -= open * 0.006;
    }
    if (g.barrels) g.barrels.rotation.z -= p.weapon.spin * 44 * dt;
    if (g.bolt) g.bolt.o.position.z = g.bolt.rest.z + this.boltT * (slide ? 0.032 : 0.045) + (p.weapon.ammo === 0 && slide && this.reloadT <= 0 ? 0.03 : 0);

    this.rig.position.copy(v).applyQuaternion(this.camera.quaternion);
    this.rig.quaternion.copy(this.camera.quaternion).multiply(q.setFromEuler(e));
    hf.mag.copy(outDir).multiplyScalar(magOut);
    if (hf.body) hf.rig = this.held.compose(v, q, ONE);
    if (this.shield) {
      this.carry.quaternion.copy(this.camera.quaternion);
      this.toShield.compose(v, q, ONE).invert();
      this.shield.update(dt, guard, hf.grenade !== undefined, this.sway, Math.sin(this.bob) * 0.012 * amp, this.sprint);
      // Granada precisa das duas mãos: o escudo sai de quadro.
      if (!hf.grenade) hf.shield = this.toShield.multiply(this.shield.matrix);
    }
    this.hands.update(hf);
    if (hf.grenade) this.nade.pin(this.hands.pin, this.left);
    else if (this.left) this.left.visible = true;
    // Luneta: liga no mesmo passo em que o HUD mostra a dela.
    this.rig.visible = !(p.weapon.def.scope && p.aim > 0.8);

    this.flashT -= dt;
    this.flash.visible = this.flashT > 0;
    if (this.flash.visible) {
      const k = this.flare * (0.45 + 0.55 * (this.flashT / FLASH_TIME));
      for (const m of [this.flash, this.tongue]) (m.material as MeshBasicMaterial).color.setRGB(k, k * 0.7, k * 0.36);
    }
    this.flash.position.copy(g.muzzle.position); this.flash.position.z -= 0.04;
    const reflex = g.reflex && !p.weapon.def.scope;
    this.dot.visible = reflex && aim > 0.6 && this.rig.visible;
    if (this.dot.visible) {
      this.dot.position.set(0, 0, -0.5).applyQuaternion(this.camera.quaternion);
      this.dot.quaternion.copy(this.camera.quaternion);
      (this.dot.material as MeshBasicMaterial).opacity = (aim - 0.6) * 2.5;
    }
  }

  /** Golpe, saque e exame da faca, somados a `v` e `e`. */
  private knife(dt: number, g: Gun): void {
    let want = REST, a = REST, k = 1;
    if (this.swingT >= 0) {
      this.swingT += dt;
      const { path: [cock, meet, end], len, windup } = this.hit, t = this.swingT;
      const stop = windup + 0.08, back = Math.min(len * 0.55, stop + 0.16);
      if (t < windup * 0.45) want = cock;
      else if (t < windup) { a = cock; want = meet; k = (t / windup - 0.45) / 0.55; } else if (t < stop) { a = meet; want = end; k = (t - windup) / 0.08; } else if (t < back) want = end;
      else { a = end; k = MathUtils.smoothstep(t, back, len); }
      if (t >= len) this.swingT = -1;
    }
    let turn = 0;
    if (this.inspectT > 0) {
      this.inspectT -= dt;
      const t = 1 - Math.max(0, this.inspectT) / INSPECT_TIME;
      a = REST; want = INSPECT; k = MathUtils.smoothstep(t, 0, 0.22) * (1 - MathUtils.smoothstep(t, 0.78, 1));
      e.z += Math.sin(MathUtils.smoothstep(t, 0.25, 0.75) * Math.PI) * 1.1;
      if (this.current === 'karambit') turn = MathUtils.smoothstep(t, 0.3, 0.6);
    }
    this.drawT = Math.max(0, this.drawT - dt);
    const d = this.drawT / DRAW_TIME;
    if (this.current === 'karambit') turn = Math.max(turn, d > 0 ? 1 - d : 0); else e.z -= d * d * 1.6;
    // A garra dá uma volta em torno do anel, presa ao dedo.
    this.handFrame.spin = turn;
    g.root.rotation.x = turn * Math.PI * 2;
    g.root.position.copy(RING).applyEuler(g.root.rotation).negate().add(RING);
    // O amortecimento emenda golpes encadeados sem salto.
    for (let i = 0; i < 6; i++) this.pose[i] = MathUtils.damp(this.pose[i]!, a[i]! + (want[i]! - a[i]!) * k, 48, dt);
    v.x += this.pose[0]; v.y += this.pose[1]; v.z += this.pose[2];
    e.x += this.pose[3] + 0.06; e.y += this.pose[4] + 0.22; e.z += this.pose[5] - 0.12;
  }

  /** Boca do cano no espaço do mundo, aproximada pela câmera principal. */
  muzzleWorld(main: PerspectiveCamera, out: Vector3): Vector3 {
    const g = this.guns.get(this.current);
    if (!g) return out.copy(main.position);
    g.muzzle.getWorldPosition(out);
    return out.add(main.position);
  }

  setEnvironment(env: Texture | null, intensity: number): void {
    this.scene.environment = env;
    this.scene.environmentIntensity = intensity;
  }
  dispose(): void {
    for (const m of this.mats) m.dispose();
    this.shield?.dispose();
    this.flash.geometry.dispose(); this.tongue.geometry.dispose(); this.dot.geometry.dispose();
    (this.dot.material as MeshBasicMaterial).map?.dispose();
    this.scene.clear();
  }
}

function dotTexture(): Texture {
  const c = document.createElement('canvas');
  c.width = c.height = 64;
  const x = c.getContext('2d')!;
  const g = x.createRadialGradient(32, 32, 0, 32, 32, 32);
  g.addColorStop(0, '#fff'); g.addColorStop(0.35, '#fff'); g.addColorStop(0.5, 'rgba(255,255,255,.35)'); g.addColorStop(1, 'rgba(255,255,255,0)');
  x.fillStyle = g; x.fillRect(0, 0, 64, 64);
  return new CanvasTexture(c);
}
