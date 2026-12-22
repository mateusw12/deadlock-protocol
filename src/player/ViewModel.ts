import { AdditiveBlending, CanvasTexture, Euler, Group, MathUtils, Mesh, MeshBasicMaterial, MeshStandardMaterial, Object3D, PerspectiveCamera, PlaneGeometry, Quaternion, Scene, Vector3, type Texture } from 'three';
import type { AssetManager } from '../assets/AssetManager';
import { AmbientCube, dynamicMaterial } from '../assets/shading';
import type { WeaponId } from '../data/weapons';
import type { ProbeGrid } from '../levels/LevelView';
import type { Player } from './Player';

interface Gun { root: Object3D; mag?: Object3D; bolt?: Object3D; sight: Vector3; handL: Vector3; muzzle: Object3D; }
/** Posição de quadril por arma: direita, baixo, frente. */
const HIP: Record<WeaponId, readonly [number, number, number]> = {
  pistol: [0.115, -0.165, -0.42], smg: [0.12, -0.2, -0.36], carbine: [0.12, -0.205, -0.36], shotgun: [0.125, -0.2, -0.37], marksman: [0.13, -0.21, -0.35],
  revolver: [0.115, -0.165, -0.42], bullpup: [0.12, -0.2, -0.34], drum: [0.125, -0.205, -0.36], dmr: [0.125, -0.205, -0.35], lmg: [0.13, -0.215, -0.35],
};
/** Distância do olho à mira. */
const EYE: Record<WeaponId, number> = { pistol: 0.36, smg: 0.24, carbine: 0.22, shotgun: 0.24, marksman: 0.12, revolver: 0.36, bullpup: 0.22, drum: 0.24, dmr: 0.1, lmg: 0.2 };
const v = new Vector3(), v2 = new Vector3(), q = new Quaternion(), e = new Euler(0, 0, 0, 'YXZ');

/** Arma e braços em primeira pessoa, em cena própria para nunca atravessar paredes. */
export class ViewModel {
  readonly scene = new Scene();
  readonly camera = new PerspectiveCamera(54, 1, 0.01, 5);
  private readonly rig = new Group();
  private readonly guns = new Map<WeaponId, Gun>();
  private arms: { r: Object3D; l: Object3D; lp: Object3D } | null = null;
  private readonly cube = new AmbientCube();
  private readonly target = Array.from({ length: 6 }, () => new Vector3());
  private readonly mats: MeshStandardMaterial[] = [];
  private readonly flash: Mesh;
  private readonly dot: Mesh;
  private flashT = 0;
  private bob = 0;
  private readonly sway = { x: 0, y: 0 };
  private lastYaw = 0;
  private lastPitch = 0;
  private recoil = 0;
  private recoilV = 0;
  private roll = 0;
  private boltT = 0;
  private reloadT = 0;
  private reloadLen = 0;
  private lower = 1;
  private sprint = 0;
  private land = 0;
  private sinceProbe = 9;
  current: WeaponId = 'pistol';

  constructor(flashTex: Texture) {
    this.scene.add(this.rig);
    this.flash = new Mesh(new PlaneGeometry(0.26, 0.26), new MeshBasicMaterial({ map: flashTex, transparent: true, blending: AdditiveBlending, depthWrite: false, color: 0xffd9a0 }));
    this.flash.visible = false;
    this.rig.add(this.flash);
    this.dot = new Mesh(new PlaneGeometry(0.0045, 0.0045), new MeshBasicMaterial({ map: dotTexture(), transparent: true, blending: AdditiveBlending, depthTest: false, depthWrite: false, color: 0xff4a28 }));
    this.dot.position.z = -0.5;
    this.dot.renderOrder = 10;
    this.scene.add(this.dot);
  }

  async load(assets: AssetManager, ids: readonly WeaponId[]): Promise<void> {
    const prep = (o: Object3D): Object3D => {
      const c = o.clone(true);
      c.traverse((n) => {
        const m = n as Mesh;
        if (!m.isMesh) return;
        m.frustumCulled = false;
        const src = m.material as MeshStandardMaterial;
        if (src.name === 'glass' || m.name.startsWith('lens')) { m.material = new MeshBasicMaterial({ color: 0x6fa0b0, transparent: true, opacity: 0.07, depthWrite: false }); return; }
        const mat = dynamicMaterial(src.clone(), this.cube, 1.25);
        this.mats.push(mat);
        m.material = mat;
      });
      return c;
    };
    const [arms, ...guns] = await Promise.all([assets.model('models/weapons/arms.glb', true), ...ids.map((i) => assets.model(`models/weapons/${i}.glb`, true))]);
    const A = prep(arms!);
    const pick = (n: string): Object3D => A.getObjectByName(n) ?? new Group();
    this.arms = { r: pick('arm_r'), l: pick('arm_l'), lp: pick('arm_l_pistol') };
    this.rig.add(this.arms.r, this.arms.l, this.arms.lp);
    ids.forEach((id, i) => {
      const root = prep(guns[i]!);
      const at = (n: string): Vector3 => root.getObjectByName(n)?.position.clone() ?? new Vector3(0, 0.1, 0);
      root.visible = false;
      this.rig.add(root);
      this.guns.set(id, { root, mag: root.getObjectByName('mag'), bolt: root.getObjectByName('bolt'), sight: at('sight'), handL: at('hand_l'), muzzle: root.getObjectByName('muzzle') ?? root });
    });
  }

  setWeapon(id: WeaponId): void {
    this.current = id;
    this.lower = 1;
    this.reloadT = this.reloadLen = 0;
    for (const [k, g] of this.guns) g.root.visible = k === id;
  }
  fire(strength: number): void { this.recoilV += 1.6 + strength * 0.75; this.roll = (Math.random() - 0.5) * 0.05 * strength; this.flashT = 0.045; this.boltT = 1; this.flash.rotation.z = Math.random() * 6.28; this.flash.scale.setScalar(0.8 + Math.random() * 0.5); }
  reload(seconds: number): void { this.reloadLen = seconds; this.reloadT = seconds; }
  stopReload(): void { this.reloadT = 0; }
  landed(speed: number): void { this.land = Math.min(1, speed / 9); }

  update(dt: number, p: Player, main: PerspectiveCamera, probes: ProbeGrid, reduce: boolean): void {
    const g = this.guns.get(this.current);
    if (!g || !this.arms) return;
    this.camera.aspect = main.aspect;
    this.camera.fov = MathUtils.lerp(54, 44, p.aim);
    this.camera.updateProjectionMatrix();
    this.camera.quaternion.copy(main.quaternion);
    this.sinceProbe += dt;
    if (this.sinceProbe > 0.1) { this.sinceProbe = 0; probes.sample(p.pos.x, p.pos.y + 1.3, p.pos.z, this.target); }
    this.cube.set(this.target, Math.min(1, dt * 5));

    const aim = p.aim * p.aim * (3 - 2 * p.aim);
    const speed = Math.hypot(p.vel.x, p.vel.z);
    const k = reduce ? 0.35 : 1;
    this.bob += dt * (p.grounded ? 2.2 + speed * 1.55 : 0.5);
    const amp = (p.grounded ? Math.min(1, speed / 6) : 0) * (1 - aim * 0.88) * k;
    const dYaw = Math.atan2(Math.sin(p.yaw - this.lastYaw), Math.cos(p.yaw - this.lastYaw));
    const dPitch = p.pitch - this.lastPitch;
    this.lastYaw = p.yaw; this.lastPitch = p.pitch;
    this.sway.x = MathUtils.damp(this.sway.x, MathUtils.clamp(dYaw / Math.max(dt, 0.004), -6, 6), 10, dt);
    this.sway.y = MathUtils.damp(this.sway.y, MathUtils.clamp(dPitch / Math.max(dt, 0.004), -6, 6), 10, dt);
    // Mola do recuo.
    this.recoilV += (-190 * this.recoil - 19 * this.recoilV) * dt;
    this.recoil += this.recoilV * dt;
    this.roll = MathUtils.damp(this.roll, 0, 12, dt);
    this.boltT = Math.max(0, this.boltT - dt * 14);
    this.lower = MathUtils.damp(this.lower, p.switching > 0.2 ? 1 : 0, 13, dt);
    this.sprint = MathUtils.damp(this.sprint, p.sprinting ? 1 : 0, 9, dt);
    this.land = MathUtils.damp(this.land, 0, 9, dt);
    const breathe = Math.sin(this.bob * 0.35) * 0.0018 * (1 - aim * 0.7) * k;

    const hip = HIP[this.current];
    v.set(hip[0], hip[1], hip[2]);
    v2.set(-g.sight.x, -g.sight.y, -EYE[this.current] - g.sight.z);
    v.lerp(v2, aim);
    const sw = (1 - aim * 0.8) * k;
    v.x += Math.sin(this.bob) * 0.011 * amp + this.sway.x * 0.0035 * sw;
    v.y += -Math.abs(Math.cos(this.bob)) * 0.012 * amp + breathe - this.sway.y * 0.003 * sw - this.land * 0.05;
    v.z += this.recoil * 0.075 * (1 - aim * 0.35);
    e.set(this.recoil * 0.11 * (1 - aim * 0.75) + this.sway.y * 0.012 * sw, this.sway.x * 0.016 * sw, this.roll + this.sway.x * 0.012 * sw + Math.sin(this.bob) * 0.01 * amp);
    // Corrida: arma cruzada junto ao corpo.
    const s = this.sprint * (1 - aim);
    v.x -= 0.03 * s; v.y -= 0.035 * s; v.z += 0.05 * s;
    e.x -= 0.28 * s; e.y += 0.62 * s; e.z += 0.16 * s;
    v.y -= this.lower * 0.24; e.x -= this.lower * 0.7;

    // Recarga: inclina, tira o carregador, encaixa outro e puxa o ferrolho.
    let magY = 0, magVisible = true, leftY = 0, leftZ = 0, leftX = 0;
    if (this.reloadT > 0) {
      this.reloadT = Math.max(0, this.reloadT - dt);
      const t = 1 - this.reloadT / this.reloadLen;
      const tilt = Math.sin(Math.min(1, t * 1.15) * Math.PI) ** 0.6;
      e.z -= 0.42 * tilt; e.x += 0.2 * tilt; v.y += 0.02 * tilt; v.x -= 0.03 * tilt;
      const out = MathUtils.smoothstep(t, 0.12, 0.34), back = MathUtils.smoothstep(t, 0.48, 0.72);
      magY = -(out - back) * 0.3;
      magVisible = !(t > 0.34 && t < 0.48);
      const reach = MathUtils.smoothstep(t, 0.02, 0.14) * (1 - MathUtils.smoothstep(t, 0.76, 0.92));
      leftZ = reach * (g.handL.z * -0.62); leftY = reach * -0.09 + magY * 0.95; leftX = reach * -0.02;
      if (t > 0.76 && t < 0.9) this.boltT = Math.max(this.boltT, Math.sin(((t - 0.76) / 0.14) * Math.PI));
      if (Math.abs(t - 0.72) < 0.04) v.y += 0.008;
    }
    // O tambor do revólver bascula para o lado em vez de cair.
    if (g.mag && this.current === 'revolver') { g.mag.position.x = magY * 0.16; g.mag.position.y = magY * 0.07; } else if (g.mag) { g.mag.position.y = magY; g.mag.visible = magVisible; }
    if (g.bolt) g.bolt.position.z = this.boltT * (this.current === 'pistol' ? 0.032 : 0.045) + (p.weapon.ammo === 0 && this.current === 'pistol' && this.reloadT <= 0 ? 0.03 : 0);

    this.rig.position.copy(v).applyQuaternion(this.camera.quaternion);
    this.rig.quaternion.copy(this.camera.quaternion).multiply(q.setFromEuler(e));
    const pistol = p.weapon.def.slot === 'sidearm';
    this.arms.l.visible = !pistol; this.arms.lp.visible = pistol;
    this.arms.l.position.set(g.handL.x + leftX, g.handL.y + leftY, g.handL.z + leftZ);
    this.arms.lp.position.set(leftX * 2, this.reloadT > 0 ? leftY - 0.05 * Math.sin((1 - this.reloadT / this.reloadLen) * Math.PI) : 0, 0);
    this.rig.visible = !(p.weapon.def.scope && p.aim > 0.8);

    this.flashT -= dt;
    this.flash.visible = this.flashT > 0;
    this.flash.position.copy(g.muzzle.position); this.flash.position.z -= 0.04;
    const reflex = this.current === 'smg' || this.current === 'carbine' || this.current === 'bullpup';
    this.dot.visible = reflex && aim > 0.6 && this.rig.visible;
    if (this.dot.visible) {
      this.dot.position.set(0, 0, -0.5).applyQuaternion(this.camera.quaternion);
      this.dot.quaternion.copy(this.camera.quaternion);
      (this.dot.material as MeshBasicMaterial).opacity = (aim - 0.6) * 2.5;
    }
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
    this.flash.geometry.dispose(); this.dot.geometry.dispose();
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
