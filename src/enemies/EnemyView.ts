import { Bone, Group, MathUtils, Mesh, MeshBasicMaterial, PlaneGeometry, Quaternion, Vector3, type MeshStandardMaterial, type Object3D, type SkinnedMesh, type Texture } from 'three';
import { clone as cloneSkinned } from 'three/examples/jsm/utils/SkeletonUtils.js';
import type { AssetManager } from '../assets/AssetManager';
import { AmbientCube, dynamicMaterial } from '../assets/shading';
import type { EnemyKind } from '../data/enemies';
import type { WeaponId } from '../data/weapons';
import type { ProbeGrid } from '../levels/LevelView';
import type { Enemy } from './Enemy';

export const ENEMY_WEAPON: Record<EnemyKind, WeaponId> = { scout: 'smg', heavy: 'carbine', marksman: 'marksman' };
const X = new Vector3(1, 0, 0), Y = new Vector3(0, 1, 0);
const v1 = new Vector3(), v2 = new Vector3(), v3 = new Vector3(), v4 = new Vector3(), v5 = new Vector3(), v6 = new Vector3();
const q1 = new Quaternion(), q2 = new Quaternion(), q3 = new Quaternion();
const ease = (t: number): number => t * t * (3 - 2 * t);

interface Rest { q: Quaternion; p: Vector3; /** Direção até o filho, no espaço do pai. */ dir: Vector3; len: number }

/** Aponta o osso (em espaço de mundo) preservando ao máximo a torção original. */
function aim(bone: Object3D, rest: Rest, dir: Vector3): void {
  bone.parent!.updateWorldMatrix(true, false);
  bone.parent!.getWorldQuaternion(q1).invert();
  v6.copy(dir).applyQuaternion(q1).normalize();
  bone.quaternion.setFromUnitVectors(rest.dir, v6).multiply(rest.q);
}

/** Personagem riggado animado por código: passada, mira, recuo e queda. */
export class EnemyView {
  readonly root = new Group();
  private readonly rig: Object3D;
  private readonly bones = new Map<string, Object3D>();
  private readonly rest = new Map<string, Rest>();
  private readonly weapon: Object3D;
  private readonly gripL = new Vector3();
  readonly muzzle = new Vector3();
  private readonly muzzleNode: Object3D | undefined;
  private readonly lod0: SkinnedMesh[] = [];
  private readonly lod1: SkinnedMesh[] = [];
  private readonly shadow: Mesh;
  private readonly cube = new AmbientCube();
  private readonly mats: MeshStandardMaterial[] = [];
  private readonly target = Array.from({ length: 6 }, () => new Vector3());
  private phase = Math.random() * 6;
  private aimK = 0;
  private crouch = 0;
  private flinch = 0;
  private kick = 0;
  private deadFor = -1;
  private readonly fallDir = new Vector3();
  private fallType = 0;
  private readonly prev = new Vector3();
  private readonly moveDir = new Vector3(0, 0, -1);
  private sinceProbe = 9;
  private hipY = 0.95;
  private skip = 0;
  gone = false;

  private constructor(readonly enemy: Enemy, body: Object3D, weapon: Object3D, blob: Texture) {
    this.rig = cloneSkinned(body);
    this.root.add(this.rig);
    this.rig.traverse((o) => {
      if ((o as Bone).isBone) this.bones.set(o.name, o);
      const m = o as SkinnedMesh;
      if (!m.isSkinnedMesh) return;
      const mat = dynamicMaterial((m.material as MeshStandardMaterial).clone(), this.cube, 1.15);
      this.mats.push(mat);
      m.material = mat;
      m.frustumCulled = false;
      const far = m.name.startsWith('lod1') || m.parent?.name.startsWith('lod1');
      m.castShadow = true;
      m.receiveShadow = true;
      (far ? this.lod1 : this.lod0).push(m);
    });
    for (const [n, b] of this.bones) {
      const child = b.children.find((c) => (c as Bone).isBone && !(n === 'chest' && c.name !== 'neck') && !(n === 'hips' && c.name !== 'spine'));
      const dir = child ? child.position.clone().applyQuaternion(b.quaternion) : new Vector3(0, 1, 0);
      this.rest.set(n, { q: b.quaternion.clone(), p: b.position.clone(), len: dir.length(), dir: dir.clone().normalize() });
    }
    this.root.updateMatrixWorld(true);
    this.hipY = this.bones.get('hips')?.getWorldPosition(v1).y ?? 0.95;
    this.weapon = weapon.clone(true);
    this.weapon.traverse((o) => {
      const m = o as Mesh;
      if (!m.isMesh) return;
      if (m.name.startsWith('lens')) { m.visible = false; return; }
      const mat = dynamicMaterial((m.material as MeshStandardMaterial).clone(), this.cube, 1.2);
      this.mats.push(mat);
      m.material = mat;
      m.castShadow = false;
    });
    const l = this.weapon.getObjectByName('hand_l');
    if (l) this.gripL.copy(l.position);
    this.muzzleNode = this.weapon.getObjectByName('muzzle');
    this.root.add(this.weapon);
    this.shadow = new Mesh(new PlaneGeometry(1.1, 1.1).rotateX(-Math.PI / 2), new MeshBasicMaterial({ map: blob, transparent: true, depthWrite: false, opacity: 0.55, color: 0x000000 }));
    this.shadow.renderOrder = 1;
    this.root.add(this.shadow);
    this.prev.set(enemy.pos.x, enemy.pos.y, enemy.pos.z);
  }

  static async create(enemy: Enemy, assets: AssetManager, blob: Texture): Promise<EnemyView> {
    const [body, gun] = await Promise.all([assets.model(`models/enemies/${enemy.def.kind}.glb`, true), assets.model(`models/weapons/${ENEMY_WEAPON[enemy.def.kind]}.glb`, true)]);
    return new EnemyView(enemy, body, gun, blob);
  }

  hit(): void { this.flinch = 1; }
  shoot(): void { this.kick = 1; }
  die(dir: Vector3, seed: number): void {
    this.deadFor = 0;
    this.fallDir.copy(dir).setY(0).normalize();
    this.fallType = seed % 2;
    this.shadow.visible = false;
  }

  update(dt: number, probes: ProbeGrid, eye: Vector3, forward: Vector3): void {
    const e = this.enemy;
    const dist = v1.set(e.pos.x, e.pos.y + 1, e.pos.z).distanceTo(eye);
    // A simulação anda em passos fixos; o corpo suaviza entre eles.
    this.root.position.lerp(v2.set(e.pos.x, e.pos.y, e.pos.z), this.root.position.distanceToSquared(v2) > 1 ? 1 : 1 - Math.exp(-dt * 28));
    // Fora da tela ou longe: anima menos.
    const behind = v1.sub(eye).dot(forward) < -2 && dist > 6;
    this.root.visible = dist < 140;
    if (this.deadFor >= 0) this.deadFor += dt;
    if (this.deadFor > 14) { this.root.position.y -= (this.deadFor - 14) * 0.35; if (this.deadFor > 16.5) { this.gone = true; this.root.visible = false; } }
    const near = dist < 16;
    for (const m of this.lod0) m.visible = near || !this.lod1.length;
    for (const m of this.lod1) m.visible = !near;
    this.sinceProbe += dt;
    if (this.sinceProbe > 0.15) { this.sinceProbe = 0; probes.sample(e.pos.x, e.pos.y + 1.1, e.pos.z, this.target); this.cube.set(this.target, 0.5); }
    this.skip += dt;
    if (behind || (dist > 45 && this.skip < 0.05)) { this.prev.set(e.pos.x, e.pos.y, e.pos.z); return; }
    dt = Math.min(0.1, this.skip);
    this.skip = 0;
    if (this.deadFor >= 0) this.poseDead(); else this.poseAlive(dt);
  }

  private poseAlive(dt: number): void {
    const e = this.enemy;
    this.root.rotation.set(0, e.yaw, 0);
    v1.set(e.pos.x - this.prev.x, 0, e.pos.z - this.prev.z);
    const sp = v1.length() / Math.max(dt, 1e-3);
    this.prev.set(e.pos.x, e.pos.y, e.pos.z);
    if (sp > 0.2) { v1.normalize().applyAxisAngle(Y, -e.yaw); this.moveDir.lerp(v1, Math.min(1, dt * 8)); }
    const speed = Math.min(6, sp);
    const combat = e.state === 'attack' || e.state === 'alert' || e.state === 'chase' || e.state === 'search';
    this.aimK = MathUtils.damp(this.aimK, e.state === 'attack' || e.state === 'alert' ? 1 : combat ? 0.45 : 0, 7, dt);
    this.crouch = MathUtils.damp(this.crouch, e.crouched ? 1 : 0, 8, dt);
    this.flinch = Math.max(0, this.flinch - dt * 4);
    this.kick = Math.max(0, this.kick - dt * 9);
    const stride = MathUtils.clamp(speed * 0.21, 0, 0.62);
    this.phase += dt * (speed < 0.2 ? 0 : (speed / Math.max(0.35, stride * 2)) * Math.PI);
    this.pose(speed, stride, 0);
  }

  private pose(speed: number, stride: number, limp: number): void {
    const B = (n: string): Object3D | undefined => this.bones.get(n);
    const hips = B('hips'), spine = B('spine'), chest = B('chest'), neck = B('neck'), head = B('head');
    if (!hips || !spine || !chest || !head || !neck) return;
    const e = this.enemy;
    const run = MathUtils.clamp((speed - 2) / 2.5, 0, 1);
    const bob = Math.abs(Math.sin(this.phase)) * stride * 0.09;
    const drop = 0.03 + this.crouch * 0.4 + run * 0.05 + (1 - this.crouch) * this.aimK * 0.04;
    const scale = this.hipY;
    const rh = this.rest.get('hips')!;
    hips.position.copy(rh.p);
    hips.position.y += 0;
    // O osso raiz pode estar em outro espaço: desloca em mundo.
    hips.parent!.updateWorldMatrix(true, false);
    hips.parent!.getWorldPosition(v2);
    v1.set(0, scale - drop + bob, 0).applyAxisAngle(Y, e.yaw).add(this.root.position);
    hips.parent!.worldToLocal(v1);
    hips.position.copy(v1);
    const lean = run * 0.2 + this.crouch * 0.28 + this.aimK * 0.08;
    const blade = -0.34 * this.aimK - 0.12;
    const twist = Math.sin(this.phase) * stride * 0.18;
    const local = (b: Object3D, name: string, pitch: number, yaw: number, roll = 0): void => {
      // Rotação no referencial do corpo aplicada sobre a pose de descanso.
      b.parent!.updateWorldMatrix(true, false);
      b.parent!.getWorldQuaternion(q1);
      q2.setFromAxisAngle(Y, e.yaw);
      q3.copy(q1).invert().multiply(q2); // pai <- corpo
      const d = q2.setFromAxisAngle(X, pitch).premultiply(new Quaternion().setFromAxisAngle(Y, yaw));
      if (roll) d.multiply(new Quaternion().setFromAxisAngle(v5.set(0, 0, 1), roll));
      const inv = q3.clone().invert();
      b.quaternion.copy(q3).multiply(d).multiply(inv).multiply(this.rest.get(name)!.q);
    };
    local(hips, 'hips', -lean * 0.4, blade * 0.5 + twist);
    local(spine, 'spine', -lean * 0.5 + e.aimPitch * 0.35 * this.aimK, blade * 0.3 - twist);
    local(chest, 'chest', -lean * 0.3 + e.aimPitch * 0.4 * this.aimK + this.flinch * 0.22, blade * 0.4 - twist, this.flinch * 0.12);
    local(neck, 'neck', lean * 0.6, -blade * 0.5);
    local(head, 'head', lean * 0.5 + e.aimPitch * 0.2, -blade * 0.6 + (1 - this.aimK) * Math.sin(this.phase * 0.11 + e.id) * 0.25);

    // Pernas: alvo dos tornozelos e IK de dois ossos.
    for (const [s, k] of [['l', -1], ['r', 1]] as const) {
      const ph = this.phase + (k > 0 ? Math.PI : 0);
      const swing = Math.max(0, Math.sin(ph));
      const fwd = Math.cos(ph) * stride * 0.5 * -1;
      const ankle = 0.09 * (scale / 0.95);
      const stance = (1 - Math.min(1, speed)) * (k > 0 ? 0.12 : -0.14) * (0.4 + this.aimK * 0.6 + this.crouch);
      v3.set(k * (0.1 + 0.03 * this.aimK) + this.moveDir.x * -fwd, ankle + swing * (0.09 + run * 0.2), 0.02 + stance + this.moveDir.z * -fwd + limp);
      v3.applyAxisAngle(Y, e.yaw).add(this.root.position);
      v4.set(k * 0.12, 0, -1).applyAxisAngle(Y, e.yaw);
      this.ik(`thigh_${s}`, `shin_${s}`, v3, v4);
      const foot = B(`foot_${s}`);
      if (foot) local(foot, `foot_${s}`, swing * -0.5 * (stride > 0.05 ? 1 : 0), blade * 0.3 * k);
    }

    // Arma: relaxada na frente do corpo ou no ombro.
    const a = ease(this.aimK);
    chest.updateWorldMatrix(true, false);
    const long = e.def.kind === 'marksman' ? 0.05 : 0;
    const sh = B('upper_arm_r')!.getWorldPosition(v5);
    this.root.worldToLocal(sh);
    const hold = v1.set(sh.x - 0.09, sh.y - 0.12, sh.z - 0.36 - long + this.kick * 0.045);
    const rest = v2.set(0.13, sh.y - 0.4, -0.24);
    this.weapon.position.copy(rest).lerp(hold, a);
    const idleSway = Math.sin(this.phase * 0.7) * 0.02;
    q1.setFromAxisAngle(Y, (1 - a) * 0.75 + idleSway);
    q2.setFromAxisAngle(X, MathUtils.lerp(-0.5, e.aimPitch + this.kick * 0.05, a));
    this.weapon.quaternion.copy(q1).multiply(q2);
    this.weapon.updateWorldMatrix(true, false);
    if (this.muzzleNode) this.muzzleNode.getWorldPosition(this.muzzle);
    this.arms();
  }

  private arms(): void {
    const e = this.enemy;
    // O punho fica um pouco atrás e abaixo da empunhadura.
    v3.set(0.015, -0.02, 0.085); this.weapon.localToWorld(v3);
    v4.set(0.75, -0.9, 0.25).applyAxisAngle(Y, e.yaw);
    this.ik('upper_arm_r', 'forearm_r', v3, v4);
    v3.copy(this.gripL).add(v2.set(-0.03, -0.055, 0.075)); this.weapon.localToWorld(v3);
    v4.set(-0.6, -1, 0.1).applyAxisAngle(Y, e.yaw);
    this.ik('upper_arm_l', 'forearm_l', v3, v4);
    this.point('hand_r', v3.set(0, 0, -1).applyQuaternion(this.weapon.getWorldQuaternion(q3)), 0.55);
    this.point('hand_l', v3.set(0.15, 0.35, -1).applyQuaternion(q3.copy(this.weapon.getWorldQuaternion(q3))), 0.5);
  }

  private point(name: string, dir: Vector3, k: number): void {
    const b = this.bones.get(name);
    const r = this.rest.get(name);
    if (!b || !r) return;
    // Sem filho: usa a direção do antebraço em repouso.
    const fr = this.rest.get(name.replace('hand', 'forearm'));
    if (!fr) return;
    b.parent!.updateWorldMatrix(true, false);
    b.parent!.getWorldQuaternion(q1).invert();
    v6.copy(dir).applyQuaternion(q1).normalize();
    v5.copy(b.position).normalize();
    q2.setFromUnitVectors(v5, v6);
    b.quaternion.identity().slerp(q2, k).multiply(r.q);
  }

  /** IK analítico de dois ossos com vetor de polo. */
  private ik(upper: string, lower: string, target: Vector3, pole: Vector3): void {
    const u = this.bones.get(upper), l = this.bones.get(lower);
    const ru = this.rest.get(upper), rl = this.rest.get(lower);
    if (!u || !l || !ru || !rl) return;
    u.parent!.updateWorldMatrix(true, false);
    const o = v1.copy(u.position).applyMatrix4(u.parent!.matrixWorld);
    const d = v2.copy(target).sub(o);
    const a = ru.len, b = rl.len;
    const L = MathUtils.clamp(d.length(), Math.abs(a - b) + 0.01, (a + b) * 0.995);
    d.normalize();
    const cos = MathUtils.clamp((a * a + L * L - b * b) / (2 * a * L), -1, 1);
    const p = v5.copy(pole).addScaledVector(d, -pole.dot(d)).normalize();
    const knee = p.multiplyScalar(a * Math.sqrt(1 - cos * cos)).addScaledVector(d, a * cos);
    const end = new Vector3().copy(d).multiplyScalar(L).sub(knee);
    aim(u, ru, knee);
    aim(l, rl, end);
  }

  private poseDead(): void {
    const t = Math.min(1, this.deadFor / 0.75);
    const k = t * t * (2.2 - 1.2 * t);
    const e = this.enemy;
    if (t < 1 || this.deadFor < 0.85) {
      this.aimK = Math.max(0, 1 - t * 2.5);
      this.crouch = Math.min(1, t * 1.8) * (this.fallType ? 1.1 : 0.7);
      this.pose(0, 0, 0);
      // Tomba na direção do disparo, girando em torno dos pés.
      const away = this.fallType ? -0.55 : 1;
      v1.copy(this.fallDir).multiplyScalar(away).normalize();
      v2.crossVectors(Y, v1).normalize();
      q1.setFromAxisAngle(v2, k * 1.48);
      this.rig.parent!.getWorldQuaternion(q2);
      // Converte o giro de mundo para o espaço local da raiz.
      this.root.quaternion.setFromAxisAngle(Y, e.yaw).premultiply(q1);
      this.root.position.y += Math.sin(Math.min(1, t) * Math.PI) * 0.03 + k * 0.1;
      this.weapon.position.y -= k * 0.15;
      this.weapon.rotation.z = k * 1.2;
    } else this.root.position.y += 0.1;
  }

  dispose(): void {
    for (const m of this.mats) m.dispose();
    this.shadow.geometry.dispose();
    (this.shadow.material as MeshBasicMaterial).dispose();
    this.root.removeFromParent();
  }
}
