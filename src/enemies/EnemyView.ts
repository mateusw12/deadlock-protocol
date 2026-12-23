import { Bone, DoubleSide, Group, MathUtils, Matrix4, Mesh, MeshBasicMaterial, PlaneGeometry, Quaternion, Vector3, type MeshStandardMaterial, type Material, type Object3D, type SkinnedMesh, type Texture } from 'three';
import { clone as cloneSkinned } from 'three/examples/jsm/utils/SkeletonUtils.js';
import type { AssetManager } from '../assets/AssetManager';
import { AmbientCube, dynamicMaterial } from '../assets/shading';
import type { EnemyKind } from '../data/enemies';
import type { WeaponId } from '../data/weapons';
import type { ProbeGrid } from '../levels/LevelView';
import type { SquadId } from '../match/squads';
import { RELEASE_TIME } from '../combat/grenades';
import { PoseTrack } from '../combat/PoseTrack';
import { shieldPlace, SHIELD_TILT } from '../combat/shield';
import { blastDir, throwSpeed } from '../combat/shock';
import type { P3 } from '../core/events';
import type { PhysicsWorld } from '../core/physics';
import type { Enemy } from './Enemy';
import { JOINTS, Ragdoll, type Joint } from './Ragdoll';
import { HURL, THROW_REST, WIND } from './throwPose';

export const ENEMY_WEAPON: Record<EnemyKind, WeaponId> = { scout: 'smg', heavy: 'carbine', marksman: 'marksman' };
const X = new Vector3(1, 0, 0), Y = new Vector3(0, 1, 0);
const v1 = new Vector3(), v2 = new Vector3(), v3 = new Vector3(), v4 = new Vector3(), v5 = new Vector3(), v6 = new Vector3();
const q1 = new Quaternion(), q2 = new Quaternion(), q3 = new Quaternion();
const m1 = new Matrix4();
/** Luz mínima de quem está longe na Partida Livre: a farda escura precisa de mais para não sumir na sombra. */
const FAR_LIGHT: Record<SquadId, number> = { police: 3, rust: 1 };
/** Altura do centro da placa do escudo acima do cabo, no modelo. */
const PLATE_Y = 0.04;
/** O que aparece na mão direita. */
const inHand = (e: Enemy): string => (e.gear.nade ? `models/grenades/${e.gear.nade}.glb` : `models/weapons/${e.held}.glb`);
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
  private weapon!: Object3D;
  /** Modelo mostrado na mão, ou a caminho. */
  private shown: string;
  private gunMats: MeshStandardMaterial[] = [];
  /** Escudo de quem tem um; `plateMats` são os materiais próprios dele. */
  private plate: Object3D | null = null;
  private plateAsked = false;
  private readonly plateMats: Material[] = [];
  private guard = 0;
  /** Arremesso, na ordem de `THROW_REST`, e quanto ele vale sobre a pose da arma, de 0 a 1. */
  private readonly hurl = new PoseTrack(THROW_REST);
  private nade = 0;
  /** Braço já armado: o próximo passo é soltar. */
  private wound = false;
  private readonly gripL = new Vector3();
  readonly muzzle = new Vector3();
  private muzzleNode: Object3D | undefined;
  /** Canos que giram e telha que corre, nas armas que têm. */
  private barrels: Object3D | undefined;
  private pump: Object3D | undefined;
  private barrelSpin = 0;
  /** Segundos que faltam da bombeada e recuo atual da telha, em metros. */
  private pumpT = 0;
  private slide = 0;
  private readonly lod0: SkinnedMesh[] = [];
  private readonly lod1: SkinnedMesh[] = [];
  private readonly shadow: Mesh;
  private readonly cube = new AmbientCube();
  private readonly mats: MeshStandardMaterial[] = [];
  private readonly target = Array.from({ length: 6 }, () => new Vector3());
  /** 0–1 dentro de um ciclo de dois passos. */
  private phase = Math.random();
  private breath = Math.random() * 9;
  private aimK = 0;
  private crouch = 0;
  private flinch = 0;
  /** Cambaleio mostrado. */
  private reel = 0;
  private kick = 0;
  private deadFor = -1;
  private ragdoll: Ragdoll | null = null;
  private posed = false;
  private readonly vel = new Vector3();
  private readonly push = new Vector3();
  /** Rolamento do corpo nas curvas. */
  private bank = 0;
  /** Giro mostrado, suavizado, e a velocidade dele. */
  private yaw = 0;
  private spin = 0;
  /** Quadril virado para o rumo da passada, em relação ao tronco. */
  private hipYaw = 0;
  private back = false;
  /** 0–1: passos no lugar ao virar parado. */
  private pivot = 0;
  private readonly moveDir = new Vector3(0, 0, -1);
  private sinceProbe = 9;
  private hipY = 0.95;
  private readonly farLight: number;
  private skip = 0;
  gone = false;

  private constructor(readonly enemy: Enemy, body: Object3D, weapon: Object3D, blob: Texture, private readonly assets: AssetManager) {
    this.shown = inHand(enemy);
    this.rig = cloneSkinned(body);
    const dress = enemy.def.body ?? '';
    this.farLight = dress.startsWith('police') ? FAR_LIGHT.police : dress.startsWith('rust') ? FAR_LIGHT.rust : 0;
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
    this.arm(weapon);
    this.shadow = new Mesh(new PlaneGeometry(1.1, 1.1).rotateX(-Math.PI / 2), new MeshBasicMaterial({ map: blob, transparent: true, depthWrite: false, opacity: 0.55, color: 0x000000 }));
    this.shadow.renderOrder = 1;
    this.root.add(this.shadow);
    this.yaw = enemy.yaw;
    this.root.position.set(enemy.pos.x, enemy.pos.y, enemy.pos.z);
  }

  static async create(enemy: Enemy, assets: AssetManager, blob: Texture): Promise<EnemyView> {
    const [body, gun] = await Promise.all([assets.model(`models/enemies/${enemy.def.body ?? enemy.def.kind}.glb`, true), assets.model(inHand(enemy), true)]);
    return new EnemyView(enemy, body, gun, blob, assets);
  }

  private arm(model: Object3D): void {
    this.weapon?.removeFromParent();
    for (const m of this.gunMats) m.dispose();
    this.gunMats = [];
    this.weapon = model.clone(true);
    this.weapon.traverse((o) => {
      const m = o as Mesh;
      if (!m.isMesh) return;
      if (m.name.startsWith('lens')) { m.visible = false; return; }
      const mat = dynamicMaterial((m.material as MeshStandardMaterial).clone(), this.cube, 1.2);
      this.gunMats.push(mat);
      m.material = mat;
      m.castShadow = false;
    });
    const l = this.weapon.getObjectByName('hand_l');
    // Faca não tem apoio: a mão esquerda fica solta à frente do corpo.
    if (l) this.gripL.copy(l.position); else this.gripL.set(-0.2, -0.04, 0);
    this.muzzleNode = this.weapon.getObjectByName('muzzle');
    this.barrels = this.weapon.getObjectByName('barrels');
    this.pump = this.weapon.getObjectByName('pump');
    this.slide = 0;
    this.root.add(this.weapon);
  }
  /** Escudo no braço esquerdo, no mesmo lugar em que a simulação para as balas. */
  private async equip(): Promise<void> {
    this.plateAsked = true;
    const plate = (await this.assets.model('models/gear/shield.glb', true)).clone(true);
    if (this.gone || this.deadFor >= 0 || !this.root.parent) return;
    plate.traverse((o) => {
      const m = o as Mesh;
      if (!m.isMesh) return;
      const src = m.material as MeshStandardMaterial;
      const mat = src.name === 'glass' ? new MeshBasicMaterial({ color: 0x6fa0b0, transparent: true, opacity: 0.22, depthWrite: false, side: DoubleSide }) : dynamicMaterial(src.clone(), this.cube, 1.2);
      this.plateMats.push(mat);
      m.material = mat;
      m.castShadow = src.name !== 'glass';
    });
    plate.rotation.order = 'YXZ';
    this.plate = plate;
    this.root.add(plate);
  }
  /** Troca o modelo quando a pessoa troca de arma ou saca granada; até ele chegar, fica o anterior. */
  private async rearm(path: string): Promise<void> {
    this.shown = path;
    const model = await this.assets.model(path, true);
    if (this.shown === path && !this.gone && this.deadFor < 0 && this.root.parent) this.arm(model);
  }

  hit(): void { this.flinch = 1; }
  shoot(): void { this.kick = this.barrelSpin = 1; this.pumpT = 0.55; }
  /** Solta o corpo na pose em que estava, com o empurrão do tiro. */
  die(shot: { dir: P3; head: boolean; power: number; blast?: boolean }, phys: PhysicsWorld): void {
    this.deadFor = 0;
    this.shadow.visible = false;
    if (this.skip > 0) { this.skip = 0; this.poseAlive(1 / 60); }
    this.root.updateMatrixWorld(true);
    const world = (n: Joint): P3 => {
      const g = n === 'gun_stock' ? v1.set(0, 0, 0.1) : n === 'gun_muzzle' ? v1.set(0, 0, -0.42) : n === 'gun_top' ? v1.set(0, 0.13, -0.06) : null;
      if (g) { const p = this.weapon.localToWorld(g); return { x: p.x, y: p.y, z: p.z }; }
      const p = this.bones.get(n)!.getWorldPosition(v1);
      if (n === 'head') p.y += 0.09;
      return { x: p.x, y: p.y, z: p.z };
    };
    this.ragdoll = new Ragdoll(JOINTS.map(world), { x: this.vel.x, y: 0, z: this.vel.z }, shot, phys, this.enemy.id + Math.floor(this.phase * 7));
  }

  /** Meio do tronco do corpo caído; falso enquanto ele ainda se mexe. */
  lying(out: P3): boolean {
    if (!this.ragdoll?.settled) return false;
    this.ragdoll.at('hips', v1); this.ragdoll.at('neck', v2);
    out.x = (v1.x + v2.x) / 2; out.y = (v1.y + v2.y) / 2; out.z = (v1.z + v2.z) / 2;
    return true;
  }

  /** Corpo caído perto de outra explosão. Quem está sumindo no chão fica quieto. */
  blown(at: P3): void {
    if (!this.ragdoll || this.deadFor > 13) return;
    const p = this.ragdoll.at('hips', v1), speed = throwSpeed(Math.hypot(p.x - at.x, p.y - at.y, p.z - at.z)) * 0.6;
    // Menos que isto só gastaria conta: o corpo mal se mexeria.
    if (speed > 2.4 && this.ragdoll.blow(at, blastDir(at, p), speed)) this.deadFor = Math.min(this.deadFor, 8);
  }

  update(dt: number, probes: ProbeGrid, eye: Vector3, forward: Vector3): void {
    const e = this.enemy;
    const dist = v1.set(e.pos.x, e.pos.y + 1, e.pos.z).distanceTo(eye);
    // A simulação anda em passos fixos; o corpo suaviza entre eles.
    // Avança na velocidade dele e corrige aos poucos, sem atraso nem tremor.
    if (this.deadFor < 0) {
      const want = inHand(e);
      if (want !== this.shown) void this.rearm(want);
      if (e.gear.shield && !this.plateAsked) void this.equip();
      const p = this.root.position;
      v2.set(e.pos.x, e.pos.y, e.pos.z);
      if (p.distanceToSquared(v2) > 1) { p.copy(v2); this.yaw = e.yaw; }
      else { p.x += e.vel.x * dt; p.z += e.vel.z * dt; const y = MathUtils.damp(p.y, v2.y, 16, dt); p.lerp(v2, 1 - Math.exp(-dt * 5)); p.y = y; }
    }
    // Fora da tela ou longe: anima menos.
    const behind = v1.sub(eye).dot(forward) < -2 && dist > 6;
    // Atrás da câmera nem o corpo nem a sombra aparecem.
    this.root.visible = dist < 140 && !(behind && dist > 14);
    if (this.plate && this.deadFor >= 0) {
      // Solto, o escudo tomba para a frente.
      this.plate.rotation.x = MathUtils.damp(this.plate.rotation.x, -Math.PI / 2, 6, dt);
      this.plate.position.y = MathUtils.damp(this.plate.position.y, 0.08, 6, dt);
    }
    if (this.ragdoll) { this.deadFor += dt; if (!this.ragdoll.settled) { this.ragdoll.update(dt); this.posed = false; } }
    if (this.deadFor > 14) { this.root.position.y -= dt * 0.35; if (this.deadFor > 16.5) { this.gone = true; this.root.visible = false; } }
    const near = dist < 16;
    for (const m of this.lod0) m.visible = near || !this.lod1.length;
    for (const m of this.lod1) m.visible = !near;
    this.sinceProbe += dt;
    if (this.sinceProbe > 0.15) { this.sinceProbe = 0; const o = this.ragdoll?.at('hips', v3); if (o) probes.sample(o.x, o.y + 0.3, o.z, this.target); else probes.sample(e.pos.x, e.pos.y + 1.1, e.pos.z, this.target); this.lift(dist); this.cube.set(this.target, 0.5); }
    this.skip += dt;
    if (this.ragdoll) { if (this.root.visible && !this.posed) { this.poseDead(this.ragdoll); this.posed = true; } return; }
    if (behind || (dist > 60 && this.skip < 0.03)) return;
    dt = Math.min(0.1, this.skip);
    this.skip = 0;
    this.poseAlive(dt);
  }

  /** Completa a luz que falta conforme a distância; onde já é claro nada muda. */
  private lift(dist: number): void {
    const min = this.farLight * MathUtils.smoothstep(dist, 6, 22);
    if (min > 0) for (const c of this.target) c.addScalar(Math.max(0, min - (c.x * 0.21 + c.y * 0.72 + c.z * 0.07)));
  }

  private poseAlive(dt: number): void {
    const e = this.enemy;
    let off = e.yaw - this.yaw;
    off = Math.atan2(Math.sin(off), Math.cos(off));
    const step = off * (1 - Math.exp(-dt * 22));
    this.yaw += step;
    this.spin = MathUtils.damp(this.spin, step / Math.max(dt, 1e-3), 10, dt);
    this.root.rotation.set(0, this.yaw, 0);
    v1.set(e.vel.x, 0, e.vel.z);
    if (v1.length() > 8) v1.setLength(8);
    v2.copy(this.vel);
    this.vel.lerp(v1, 1 - Math.exp(-dt * 12));
    // O corpo se inclina contra a mudança de velocidade: arranca para a frente, freia para trás, deita na curva.
    v2.subVectors(this.vel, v2).divideScalar(Math.max(dt, 1e-3)).applyAxisAngle(Y, -this.yaw);
    this.push.lerp(v2, 1 - Math.exp(-dt * 6));
    this.bank = MathUtils.clamp(-this.push.x * 0.022, -0.2, 0.2);
    const speed = Math.min(6.5, this.vel.length());
    if (speed > 0.2) {
      // Gira o rumo pelo caminho mais curto; andando de lado ou para trás, o quadril vira junto e o tronco segue na mira.
      const to = Math.atan2(this.vel.x, this.vel.z) - this.yaw, now = Math.atan2(this.moveDir.x, this.moveDir.z), d = Math.atan2(Math.sin(to - now), Math.cos(to - now));
      const a = now + d * (1 - Math.exp(-dt * 11));
      this.moveDir.set(Math.sin(a), 0, Math.cos(a));
    }
    if (this.moveDir.z > 0.25) this.back = true; else if (this.moveDir.z < 0.05) this.back = false;
    const side = this.back ? Math.atan2(this.moveDir.x, this.moveDir.z) : Math.atan2(-this.moveDir.x, -this.moveDir.z);
    this.hipYaw = MathUtils.damp(this.hipYaw, MathUtils.clamp(side, -1.35, 1.35) * 0.62 * Math.min(1, speed / 0.9), 9, dt);
    // Virando parado, dá passos curtos no lugar.
    this.pivot = MathUtils.damp(this.pivot, speed < 0.5 ? MathUtils.clamp((Math.abs(this.spin) - 0.5) / 2, 0, 1) : 0, 9, dt);
    const combat = e.state === 'attack' || e.state === 'alert' || e.state === 'chase' || e.state === 'search';
    this.aimK = MathUtils.damp(this.aimK, e.reel > 0.2 ? 0.25 : e.state === 'attack' || e.state === 'alert' ? 1 : combat ? 0.45 : 0, 7, dt);
    this.crouch = MathUtils.damp(this.crouch, e.crouched ? 1 : 0, 8, dt);
    this.flinch = Math.max(0, this.flinch - dt * 4);
    this.reel = MathUtils.damp(this.reel, e.reel, 9, dt);
    this.kick = Math.max(0, this.kick - dt * 9);
    const { gear } = e;
    this.guard = MathUtils.damp(this.guard, gear.shield ? gear.guard : 0, 28, dt);
    if (this.nade < 0.02) { this.hurl.reset(); this.wound = false; }
    this.nade = MathUtils.damp(this.nade, gear.nade ? 1 : 0, gear.nade ? 18 : 10, dt);
    const how = gear.low ? 'short' : 'long';
    if (gear.nade && gear.armed) { this.hurl.play(WIND[how]); this.wound = true; }
    // O braço vem à frente antes de a granada sair; se esse trecho não chegou pela rede, entra já na soltura.
    else if (gear.nade && this.wound) { this.hurl.play(HURL[how], gear.thrown ? RELEASE_TIME : 0); this.wound = false; }
    this.hurl.update(dt);
    if (this.barrels) { this.barrelSpin = Math.max(0, this.barrelSpin - dt * 1.4); this.barrels.rotation.z -= this.barrelSpin * 40 * dt; }
    if (this.pump) {
      // A telha e a mão que a segura vão e voltam depois do tiro.
      this.pumpT = Math.max(0, this.pumpT - dt);
      this.slide = Math.sin(Math.min(1, this.pumpT / 0.4) * Math.PI) * 0.055;
      this.pump.position.z = this.slide;
    }
    this.breath += dt;
    // Um ciclo são dois passos: andando dura 1 s, correndo 0,62 s.
    const run = MathUtils.smoothstep(speed, 2, 4);
    this.phase = (this.phase + (speed < 0.12 && this.pivot < 0.05 ? 0 : dt / MathUtils.lerp(MathUtils.lerp(1.35, 0.98, Math.min(1, speed / 1.5)), 0.62, run))) % 1;
    this.pose(speed, run);
  }

  private pose(speed: number, run: number): void {
    const B = (n: string): Object3D | undefined => this.bones.get(n);
    const hips = B('hips'), spine = B('spine'), chest = B('chest'), neck = B('neck'), head = B('head');
    if (!hips || !spine || !chest || !head || !neck) return;
    const e = this.enemy, go = Math.min(1, speed / 0.9), TAU = Math.PI * 2;
    const cycle = MathUtils.lerp(MathUtils.lerp(1.35, 0.98, Math.min(1, speed / 1.5)), 0.62, run), duty = MathUtils.lerp(0.62, 0.36, run);
    // Trecho que o pé fica parado no chão enquanto o corpo passa por cima.
    const reach = Math.min(speed * duty * cycle, MathUtils.lerp(0.8, 1.0, run)), mid = this.phase - duty / 2;
    // Andando o quadril sobe no meio do apoio; correndo ele desce ali e sobe no voo.
    const bob = Math.cos(2 * TAU * mid) * MathUtils.lerp(0.018, -0.042, run) * go, side = Math.cos(TAU * mid) * MathUtils.lerp(0.026, 0.012, run) * go;
    const drop = 0.03 + this.crouch * 0.4 + run * 0.075 + go * 0.015 + (1 - this.crouch) * this.aimK * 0.04 + (1 - go) * Math.sin(this.breath * 1.7) * 0.003;
    const scale = this.hipY;
    // O osso raiz pode estar em outro espaço: desloca em mundo.
    hips.parent!.updateWorldMatrix(true, false);
    const swayX = -side; // apoio da esquerda no meio do ciclo: o peso vai para ela
    const [, , , , , , , turnT, leanT, shiftT, stepT] = this.hurl.at.map((x) => x * this.nade) as [number, number, number, number, number, number, number, number, number, number, number];
    v1.set(swayX, scale - drop + bob - stepT * 0.05, -shiftT).applyAxisAngle(Y, this.yaw).add(this.root.position);
    hips.parent!.worldToLocal(v1);
    hips.position.copy(v1);
    const ahead = -this.moveDir.z, lean = run * 0.21 * ahead + this.crouch * 0.28 + this.aimK * 0.08 + MathUtils.clamp(-this.push.z * 0.02, -0.16, 0.2) * (1 - this.aimK * 0.5);
    // Quanto a passada segue a ponta do pé: 1 para a frente, -1 de costas.
    const toe = -this.moveDir.x * Math.sin(this.hipYaw) - this.moveDir.z * Math.cos(this.hipYaw);
    const blade = -0.34 * this.aimK - 0.12;
    // Quadril e ombros giram em sentidos opostos a cada passo.
    const twist = Math.cos(TAU * this.phase) * MathUtils.lerp(0.1, 0.2, run) * go * (1 - this.aimK * 0.6), tilt = Math.cos(TAU * mid) * 0.045 * go;
    const strafe = this.moveDir.x * run * -0.08;
    const local = (b: Object3D, name: string, pitch: number, yaw: number, roll = 0): void => {
      // Rotação no referencial do corpo aplicada sobre a pose de descanso.
      b.parent!.updateWorldMatrix(true, false);
      b.parent!.getWorldQuaternion(q1);
      q2.setFromAxisAngle(Y, this.yaw);
      q3.copy(q1).invert().multiply(q2); // pai <- corpo
      const d = q2.setFromAxisAngle(X, pitch).premultiply(new Quaternion().setFromAxisAngle(Y, yaw));
      if (roll) d.multiply(new Quaternion().setFromAxisAngle(v5.set(0, 0, 1), roll));
      const inv = q3.clone().invert();
      b.quaternion.copy(q3).multiply(d).multiply(inv).multiply(this.rest.get(name)!.q);
    };
    // Atordoado por explosão: curvado, o tronco balança e a cabeça pende.
    const reel = this.reel, wob = reel * Math.sin(this.breath * 6.3);
    const roll = this.bank + strafe + wob * 0.3;
    local(hips, 'hips', -lean * 0.4, blade * 0.5 * (1 - go * 0.7) - twist + this.hipYaw + turnT * 0.25, roll * 0.5 + tilt);
    local(spine, 'spine', -lean * 0.5 - leanT * 0.5 - reel * 0.24 + e.aimPitch * 0.35 * this.aimK, blade * (0.3 + go * 0.2) + twist * 1.1 - this.hipYaw * 0.55 + turnT * 0.35, roll * 0.3 - tilt * 0.8);
    local(chest, 'chest', -lean * 0.3 - leanT * 0.5 - reel * 0.3 + e.aimPitch * 0.4 * this.aimK + this.flinch * 0.22 + Math.sin(this.breath * 1.7) * 0.012, blade * (0.4 + go * 0.15) + twist * 0.9 - this.hipYaw * 0.45 + turnT * 0.4, this.flinch * 0.12 + roll * 0.2 - tilt * 0.4);
    // O rosto segue no alvo enquanto o tronco gira.
    local(neck, 'neck', lean * 0.6 + leanT * 0.4, -blade * 0.5 - twist * 0.5 - turnT * 0.35, -roll * 0.4);
    local(head, 'head', lean * 0.5 + leanT * 0.4 - reel * 0.3 + e.aimPitch * 0.2, -blade * 0.6 - twist * 0.5 - turnT * 0.45 + (1 - this.aimK) * Math.sin(this.breath * 0.7 + e.id) * 0.25, -roll * 0.4);

    // Pernas: caminho dos tornozelos e IK de dois ossos.
    for (const [s, k] of [['l', -1], ['r', 1]] as const) {
      const u = (this.phase + (k > 0 ? 0.5 : 0)) % 1, ankle = 0.09 * (scale / 0.95);
      const front = reach * MathUtils.lerp(0.5, 0.4, run);
      let along: number, up = 0, tip: number;
      if (u < duty) {
        // Apoio: o pé acompanha o chão, na velocidade do corpo; no fim o calcanhar sai primeiro.
        const t = u / duty, off = Math.max(0, (t - 0.62) / 0.38);
        along = front - reach * t;
        up = off * off * MathUtils.lerp(0.07, 0.17, run);
        tip = t < 0.18 ? MathUtils.lerp(0.28, 0, t / 0.18) * (1 - run * 0.7) : -off * MathUtils.lerp(0.55, 0.95, run);
      } else {
        // Passagem: o calcanhar sobe atrás, o joelho avança e a perna estica para o próximo apoio.
        const t = (u - duty) / (1 - duty), w = ease(t);
        along = front - reach + reach * w;
        up = MathUtils.lerp(0.07, 0.17, run) * (1 - t) ** 2 + Math.sin(Math.PI * Math.min(1, t * 1.06) ** 0.8) * MathUtils.lerp(0.085, 0.33, run);
        tip = MathUtils.lerp(-MathUtils.lerp(0.55, 0.95, run), 0.28 * (1 - run * 0.7), w);
      }
      along *= go; up = up * go + Math.max(0, Math.sin(TAU * u)) * 0.055 * this.pivot * (1 - go); tip *= go;
      const stance = (1 - go) * (k > 0 ? 0.12 : -0.14) * (0.4 + this.aimK * 0.6 + this.crouch);
      const width = k * MathUtils.lerp(0.1 + 0.03 * this.aimK + 0.03 * this.crouch, 0.055, run * Math.abs(this.moveDir.z));
      v3.set(width, 0, stance).applyAxisAngle(Y, this.hipYaw);
      if (go < 1) {
        // Arremesso parado: o pé esquerdo dá um passo à frente e o calcanhar direito sai do chão.
        const plant = stepT * (1 - go);
        if (k < 0) { v3.z -= plant * 0.24; up += plant * (1 - plant) * 0.28; } else { up += plant * 0.06; tip -= plant * 0.5; }
      }
      v3.set(v3.x + this.moveDir.x * along, ankle + up, 0.02 + v3.z + this.moveDir.z * along);
      v3.applyAxisAngle(Y, this.yaw).add(this.root.position);
      v4.set(k * 0.12, 0, -1).applyAxisAngle(Y, this.yaw + this.hipYaw);
      this.ik(`thigh_${s}`, `shin_${s}`, v3, v4);
      const foot = B(`foot_${s}`);
      if (foot) local(foot, `foot_${s}`, tip * toe, blade * 0.3 * k * (1 - go) + this.hipYaw * 0.9);
    }

    // Arma: relaxada na frente do corpo ou no ombro.
    const a = ease(this.aimK);
    chest.updateWorldMatrix(true, false);
    const long = e.def.kind === 'marksman' ? 0.05 : 0;
    const sh = B('upper_arm_r')!.getWorldPosition(v5);
    this.root.worldToLocal(sh);
    const hold = v1.set(sh.x - 0.09, sh.y - 0.12, sh.z - 0.36 - long + this.kick * 0.045);
    // Correndo, a arma vai atravessada no peito e balança com os ombros.
    const step = Math.sin(Math.PI * 4 * this.phase) * go, sway = Math.cos(TAU * this.phase) * go;
    const rest = v2.set(0.13 - run * 0.05 + sway * MathUtils.lerp(0.012, 0.04, run), sh.y - 0.4 + run * 0.1 + step * MathUtils.lerp(0.008, 0.028, run), -0.24 - run * 0.03 + Math.abs(sway) * run * 0.02);
    this.weapon.position.copy(rest).lerp(hold, a);
    const idleSway = Math.sin(this.breath * 1.1) * 0.02;
    q1.setFromAxisAngle(Y, (1 - a) * (0.75 + run * 0.25 + sway * run * 0.1) + idleSway);
    q2.setFromAxisAngle(X, MathUtils.lerp(-0.5 + run * 0.62, e.aimPitch + this.kick * 0.05, a));
    this.weapon.quaternion.copy(q1).multiply(q2);
    if (this.nade > 0) {
      const [x, y, z, , , , pitch] = this.hurl.at as [number, number, number, number, number, number, number];
      this.weapon.position.lerp(v1.set(sh.x + x, sh.y + y, sh.z + z), this.nade);
      this.weapon.quaternion.slerp(q1.setFromAxisAngle(X, pitch), this.nade);
    }
    this.weapon.visible = !(e.gear.nade && e.gear.thrown);
    if (this.plate) {
      const g = this.guard, [side, high, front, turn] = shieldPlace(g, false);
      this.plate.position.set(side, MathUtils.lerp(high, shieldPlace(g, true)[1], this.crouch) - PLATE_Y, -front);
      this.plate.rotation.set(e.aimPitch * SHIELD_TILT * g, turn, 0);
      this.plate.updateWorldMatrix(true, false);
      // Com a placa na frente, a arma recolhe para o lado e para trás dela.
      if (!e.gear.nade) { this.weapon.position.x += 0.08 * g; this.weapon.position.z += 0.17 * g; }
    }
    this.weapon.updateWorldMatrix(true, false);
    if (this.muzzleNode) this.muzzleNode.getWorldPosition(this.muzzle);
    this.arms();
  }

  private arms(): void {
    // O punho fica um pouco atrás e abaixo da empunhadura.
    v3.set(0.015, -0.02, 0.085); this.weapon.localToWorld(v3);
    // Cotovelo aberto para o lado enquanto a mão está acima do ombro.
    const high = this.nade * MathUtils.smoothstep(this.hurl.at[1]!, -0.1, 0.15);
    v4.set(0.75 + high * 0.25, -0.9 + high * 0.8, 0.25).applyAxisAngle(Y, this.yaw);
    this.ik('upper_arm_r', 'forearm_r', v3, v4);
    if (this.plate) this.plate.localToWorld(v3.set(0, -0.02, 0.06));
    else {
      v3.copy(this.gripL).add(v2.set(-0.03, -0.055, 0.075 + this.slide)); this.weapon.localToWorld(v3);
      if (this.nade > 0) {
        // Puxa o pino, aponta o alvo e recolhe quando o tronco gira.
        const at = this.hurl.at;
        this.root.worldToLocal(this.bones.get('upper_arm_l')!.getWorldPosition(v2)).add(v1.set(at[3]!, at[4]!, at[5]!));
        v3.lerp(this.root.localToWorld(v2), this.nade);
      }
    }
    v4.set(-0.6, -1, 0.1).applyAxisAngle(Y, this.yaw);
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

  /** Orientação de mundo a partir de um eixo para a direita e outro para cima. */
  private frame(out: Quaternion, right: Vector3, up: Vector3): Quaternion {
    up.normalize();
    right.addScaledVector(up, -right.dot(up)).normalize();
    return out.setFromRotationMatrix(m1.makeBasis(right, up, v6.crossVectors(right, up)));
  }

  /** Encaixa os ossos nas juntas do corpo solto. */
  private poseDead(r: Ragdoll): void {
    const B = (n: string): Object3D => this.bones.get(n)!;
    const world = (b: Object3D, name: string, q: Quaternion): void => { b.parent!.updateWorldMatrix(true, false); b.quaternion.copy(b.parent!.getWorldQuaternion(q1).invert()).multiply(q).multiply(this.rest.get(name)!.q); };
    const at = (n: Joint, v: Vector3): Vector3 => r.at(n, v) as Vector3;
    const hips = B('hips');
    hips.parent!.updateWorldMatrix(true, false);
    hips.position.copy(hips.parent!.worldToLocal(at('hips', v1)));
    const up = at('neck', v2).sub(at('hips', v1));
    const low = this.frame(new Quaternion(), at('thigh_r', v3).sub(at('thigh_l', v4)), v5.copy(up)), high = this.frame(new Quaternion(), at('upper_arm_r', v3).sub(at('upper_arm_l', v4)), v5.copy(up));
    world(hips, 'hips', low); world(B('spine'), 'spine', new Quaternion().slerpQuaternions(low, high, 0.5)); world(B('chest'), 'chest', high);
    const to = (bone: string, a: Joint, b: Joint): void => aim(B(bone), this.rest.get(bone)!, v3.copy(at(b, v3)).sub(at(a, v4)).normalize());
    to('neck', 'neck', 'head'); B('head').quaternion.copy(this.rest.get('head')!.q);
    for (const s of ['l', 'r'] as const) {
      to(`upper_arm_${s}`, `upper_arm_${s}`, `forearm_${s}`); to(`forearm_${s}`, `forearm_${s}`, `hand_${s}`); B(`hand_${s}`).quaternion.copy(this.rest.get(`hand_${s}`)!.q);
      to(`thigh_${s}`, `thigh_${s}`, `shin_${s}`); to(`shin_${s}`, `shin_${s}`, `foot_${s}`); B(`foot_${s}`).quaternion.setFromAxisAngle(X, -0.45).multiply(this.rest.get(`foot_${s}`)!.q);
    }
    // A arma cai solta: três pontos dão posição e giro.
    const stock = at('gun_stock', v1), back = v2.copy(stock).sub(at('gun_muzzle', v3)).normalize(), top = at('gun_top', v4).sub(stock);
    top.addScaledVector(back, -top.dot(back)).normalize();
    q2.setFromRotationMatrix(m1.makeBasis(v5.crossVectors(top, back), top, back));
    this.root.updateWorldMatrix(true, false);
    this.weapon.quaternion.copy(this.root.getWorldQuaternion(q1).invert()).multiply(q2);
    this.weapon.position.copy(this.root.worldToLocal(stock.addScaledVector(back, -0.1)));
  }

  dispose(): void {
    for (const m of [...this.mats, ...this.gunMats, ...this.plateMats]) m.dispose();
    this.shadow.geometry.dispose();
    (this.shadow.material as MeshBasicMaterial).dispose();
    this.root.removeFromParent();
  }
}
