import type RapierNs from '@dimforge/rapier3d-compat';
import { applyDamage, ARMOR_ABSORB, type Vitals } from '../combat/damage';
import { GrenadeBelt, GrenadeHand } from '../combat/grenades';
import { MeleeState } from '../combat/melee';
import { GUARD_SPEED, GUARD_TIME, GUARD_UP, HEAD_BONUS } from '../combat/shield';
import { WeaponState } from '../combat/weapon';
import type { P3, PlayerInput, SimEvent } from '../core/events';
import { collisionGroups, G, newHit, RAPIER, SOLID_MASK, type PhysicsWorld, type SurfaceKind } from '../core/physics';
import { GEAR, type GearDef, type VestId } from '../data/gear';
import { GRENADE_LIST, type GrenadeCounts } from '../data/grenades';
import type { PlayerStats } from '../data/stats';
import { WEAPONS, type WeaponId } from '../data/weapons';
import type { LevelDef } from '../levels/types';

const RADIUS = 0.34;
const STAND = 1.78;
const CROUCH = 1.22;
const EYE_DROP = 0.14;
/** Do topo do corpo até o queixo. */
const HEAD = 0.26;
const GRAVITY = 16;
const JUMP = 5.4;
const MAX_SHOVE = 9;
const WALK = 4.4;
const SPRINT = 6.5;
const CROUCHED = 2.2;
const AIMING = 0.62;
const REGEN_DELAY = 6;
const REGEN_TO = 0.4;
const REGEN_RATE = 9;
const SWITCH_TIME = 0.42;
const QUICK_DRAW = 0.16;
/** Posição da granada na roda, depois das armas. */
const BELT = 3;
/** Como corpo do jogador, para a folha de porta aberta poder deixá-lo passar. */
const MOVE_MASK = collisionGroups(G.PLAYER, G.WORLD | G.CLIP | G.GATE | G.DOOR | G.GLASS | G.ENEMY);

export interface Loadout { primary: WeaponId | null; sidearm?: WeaponId; melee?: WeaponId; grenades?: Partial<GrenadeCounts>; vest?: VestId | null; shield?: boolean; stats: PlayerStats }

export class Player implements Vitals {
  /** Pés. */
  readonly pos: P3 = { x: 0, y: 0, z: 0 };
  readonly vel: P3 = { x: 0, y: 0, z: 0 };
  health: number;
  armor: number;
  yaw = 0;
  pitch = 0;
  /** Deslocamento de mira causado pelo recuo, em radianos. */
  kickPitch = 0;
  kickYaw = 0;
  grounded = true;
  crouched = false;
  sprinting = false;
  /** 0–1: transição de mira. */
  aim = 0;
  height = STAND;
  /** Escudo: 0 abaixado, 1 levantado. */
  guard = 0;
  readonly shield: boolean;
  private readonly vest: GearDef | null;
  /** Principal, secundária e faca. */
  readonly slots: (WeaponState | null)[];
  readonly melee: MeleeState;
  readonly belt: GrenadeBelt;
  readonly hand = new GrenadeHand();
  /** Granada na mão; `active` guarda a arma que volta depois. */
  holding = false;
  active: number;
  /** Espaço usado antes do atual (tecla Q). */
  private previous: number;
  switching = 0;
  shots = 0;
  hits = 0;
  private sinceHit = 99;
  private stepDist = 0;
  private readonly body: RapierNs.RigidBody;
  private readonly collider: RapierNs.Collider;
  private readonly ctrl: RapierNs.KinematicCharacterController;
  private readonly standProbe: RapierNs.Capsule;
  private readonly hit = newHit();
  private jumpHeld = false;
  private readonly safe: P3 = { x: 0, y: 0, z: 0 };
  private readonly minY: number;

  constructor(private readonly phys: PhysicsWorld, level: LevelDef, readonly loadout: Loadout) {
    const { p, yaw } = level.start;
    this.pos.x = p[0]; this.pos.y = p[1] + 0.02; this.pos.z = p[2];
    Object.assign(this.safe, this.pos);
    this.yaw = yaw;
    this.minY = level.bounds.min[1] - 4;
    this.health = loadout.stats.maxHealth;
    this.vest = loadout.vest ? GEAR[loadout.vest] : null;
    this.shield = loadout.shield ?? false;
    this.armor = loadout.stats.startArmor + (this.vest?.armor ?? 0);
    // O escudo ocupa a mão que seguraria a arma grande.
    this.slots = [loadout.primary && !this.shield ? new WeaponState(WEAPONS[loadout.primary], loadout.stats) : null, new WeaponState(WEAPONS[loadout.sidearm ?? 'pistol'], loadout.stats), new WeaponState(WEAPONS[loadout.melee ?? 'knife'], loadout.stats)];
    this.melee = new MeleeState((this.slots[2]!.def.melee ?? WEAPONS.knife.melee)!);
    this.belt = new GrenadeBelt(loadout.grenades);
    this.active = this.slots[0] ? 0 : 1;
    this.previous = this.slots[0] ? 1 : 2;
    this.body = phys.world.createRigidBody(RAPIER.RigidBodyDesc.kinematicPositionBased().setTranslation(this.pos.x, this.pos.y + STAND / 2, this.pos.z));
    this.collider = phys.world.createCollider(RAPIER.ColliderDesc.capsule(STAND / 2 - RADIUS, RADIUS).setCollisionGroups(collisionGroups(G.PLAYER, 0xffff)), this.body);
    phys.tag(this.collider, { kind: 'player', surface: 'dirt', enemyId: -1, head: false });
    this.ctrl = phys.world.createCharacterController(0.015);
    this.ctrl.enableAutostep(0.36, 0.18, false);
    this.ctrl.enableSnapToGround(0.32);
    this.ctrl.setMaxSlopeClimbAngle((50 * Math.PI) / 180);
    this.standProbe = new RAPIER.Capsule(STAND / 2 - RADIUS - 0.1, RADIUS - 0.02);
  }

  get weapon(): WeaponState { return this.slots[this.active]!; }
  get alive(): boolean { return this.health > 0; }
  get eyeY(): number { return this.pos.y + this.height - EYE_DROP; }
  get maxArmor(): number { return Math.max(100, this.loadout.stats.startArmor + (this.vest?.armor ?? 0)); }
  /** Escudo na frente do corpo; a arma não atira. */
  get guarding(): boolean { return this.guard >= GUARD_UP; }
  /** Dispersão atual em graus, com movimento, pulo e mira considerados. */
  get spread(): number {
    const w = this.weapon;
    const speed = Math.hypot(this.vel.x, this.vel.z);
    let s = w.spread * (1 + (w.def.aimSpread - 1) * this.aim);
    s += speed * 0.22 * (1 - 0.75 * this.aim);
    if (!this.grounded) s += 2.5;
    if (this.crouched) s *= 0.72;
    return s;
  }

  update(dt: number, input: PlayerInput, emit: (e: SimEvent) => void): void {
    this.yaw = input.yaw;
    this.pitch = input.pitch;
    this.move(dt, input, emit);
    this.handle(dt, input, emit);
    const decay = Math.exp(-9 * dt);
    this.kickPitch *= decay;
    this.kickYaw *= decay;
    this.sinceHit += dt;
    const cap = this.loadout.stats.maxHealth * REGEN_TO;
    if (this.sinceHit > REGEN_DELAY && this.health < cap) this.health = Math.min(cap, this.health + REGEN_RATE * dt);
  }

  private move(dt: number, input: PlayerInput, emit: (e: SimEvent) => void): void {
    // Agachar: só levanta se houver espaço.
    const wantCrouch = input.crouch;
    if (!wantCrouch && this.crouched && !this.phys.capsuleFree(this.pos.x, this.pos.y + STAND / 2 + 0.06, this.pos.z, this.standProbe, SOLID_MASK)) this.crouched = true;
    else this.crouched = wantCrouch;
    const target = this.crouched ? CROUCH : STAND;
    this.height += (target - this.height) * Math.min(1, dt * 12);
    const bodyH = this.crouched ? CROUCH : STAND;
    this.collider.setHalfHeight(bodyH / 2 - RADIUS);

    const len = Math.hypot(input.right, input.forward);
    const r = len > 1 ? input.right / len : input.right;
    const f = len > 1 ? input.forward / len : input.forward;
    // Golpe de faca não corta a corrida: senão quem foge nunca é alcançado.
    const firing = input.fire && (this.holding || !this.weapon.def.melee);
    this.sprinting = input.sprint && f > 0.3 && !this.crouched && this.aim < 0.3 && this.guard === 0 && this.weapon.reloading <= 0 && !firing;
    let speed = this.crouched ? CROUCHED : this.sprinting ? SPRINT : WALK;
    speed *= this.loadout.stats.speedMul * (this.holding ? 1 : this.weapon.def.mobility) * (1 + (AIMING - 1) * this.aim) * (this.vest?.mobility ?? 1);
    if (this.shield) speed *= GEAR.shield.mobility * (1 + (GUARD_SPEED - 1) * this.guard);
    const s = Math.sin(this.yaw), c = Math.cos(this.yaw);
    const wx = (c * r - s * f) * speed;
    const wz = (-s * r - c * f) * speed;
    const accel = 1 - Math.exp(-(this.grounded ? 13 : 2.2) * dt);
    this.vel.x += (wx - this.vel.x) * accel;
    this.vel.z += (wz - this.vel.z) * accel;

    if (input.jump && !this.jumpHeld && this.grounded && !this.crouched) {
      this.vel.y = JUMP;
      this.grounded = false;
      emit({ type: 'jump' });
    }
    this.jumpHeld = input.jump;
    this.vel.y -= GRAVITY * dt;
    if (this.grounded && this.vel.y < 0) this.vel.y = Math.max(this.vel.y, -2);

    // O corpo é posicionado pelos pés; a altura do colisor muda ao agachar.
    this.body.setTranslation({ x: this.pos.x, y: this.pos.y + bodyH / 2, z: this.pos.z }, false);
    this.ctrl.computeColliderMovement(this.collider, { x: this.vel.x * dt, y: this.vel.y * dt, z: this.vel.z * dt }, undefined, MOVE_MASK);
    const m = this.ctrl.computedMovement();
    const wasGrounded = this.grounded;
    const fall = this.vel.y;
    this.grounded = this.ctrl.computedGrounded() && this.vel.y <= 0.01;
    this.pos.x += m.x; this.pos.y += m.y; this.pos.z += m.z;
    if (dt > 0) {
      // Velocidade real após colisões, para não acumular contra paredes.
      const ax = m.x / dt, az = m.z / dt;
      if (Math.abs(ax) < Math.abs(this.vel.x)) this.vel.x = ax;
      if (Math.abs(az) < Math.abs(this.vel.z)) this.vel.z = az;
      if (this.vel.y > 0 && m.y / dt < this.vel.y * 0.5) this.vel.y = 0;
    }
    if (this.grounded) {
      if (!wasGrounded && fall < -4) emit({ type: 'land', speed: -fall });
      this.vel.y = 0;
      Object.assign(this.safe, this.pos);
    } else if (this.pos.y < this.minY) {
      Object.assign(this.pos, this.safe);
      this.vel.x = this.vel.y = this.vel.z = 0;
    }
    this.body.setTranslation({ x: this.pos.x, y: this.pos.y + bodyH / 2, z: this.pos.z }, false);

    const sp = Math.hypot(this.vel.x, this.vel.z);
    if (this.grounded && sp > 1) {
      this.stepDist += sp * dt;
      if (this.stepDist > (this.sprinting ? 2.5 : 1.9)) {
        this.stepDist = 0;
        emit({ type: 'footstep', player: true, p: { ...this.pos }, surface: this.ground(), loud: this.crouched ? 0.25 : this.sprinting ? 1 : 0.6 });
      }
    }
  }

  private ground(): SurfaceKind {
    return this.phys.raycast(this.pos.x, this.pos.y + 0.3, this.pos.z, 0, -1, 0, 1, SOLID_MASK, this.hit) ? this.hit.tag.surface : 'concrete';
  }

  private handle(dt: number, input: PlayerInput, emit: (e: SimEvent) => void): void {
    const w = this.weapon;
    const step = w.update(dt);
    if (step === 'end') emit({ type: 'reloadEnd' });
    else if (step === 'next') emit({ type: 'reloadStart', seconds: w.reloadTime, next: true });
    const free = input.aim && !this.holding && this.switching <= 0 && w.reloading <= 0, canAim = free && !this.shield && !w.def.melee;
    if (this.shield) this.cover(dt, free, emit);
    this.aim += ((canAim ? 1 : 0) - this.aim) * Math.min(1, dt * (w.def.scope ? 9 : 14));
    if (this.aim < 0.001) this.aim = 0;
    if (this.switching > 0) this.switching = Math.max(0, this.switching - dt);
    const want = this.wanted(input.slot);
    if (want === BELT) this.raise(input.slot === 4, emit);
    else if ((want !== this.active || this.holding) && this.slots[want] && this.hand.phase !== 'throw') this.wield(want, emit);
    if (input.quick && !this.belt.empty) {
      if (!this.holding) { this.raise(false, emit); this.switching = QUICK_DRAW; }
      this.hand.hurry();
    }
    if (!this.holding && (input.reload || (w.ammo === 0 && w.cooldown <= 0 && !input.fire && this.guard === 0))) this.startReload(emit);
    if (input.inspect && !this.holding && this.weapon.def.melee && this.switching <= 0 && !this.melee.busy) emit({ type: 'inspect' });
    input.slot = 0;
    input.reload = input.inspect = input.quick = false;
  }

  /** Levanta ou abaixa o escudo. */
  private cover(dt: number, up: boolean, emit: (e: SimEvent) => void): void {
    const was = this.guard;
    this.guard = up ? Math.min(1, was + dt / GUARD_TIME) : Math.max(0, was - dt / GUARD_TIME);
    if (up ? was === 0 : was === 1) emit({ type: 'guard', up });
  }

  /** Empunha a arma do espaço, guardando a granada se houver. */
  private wield(slot: number, emit: (e: SimEvent) => void): void {
    this.weapon.holster();
    this.melee.cancel();
    this.hand.cancel();
    this.holding = false;
    if (slot !== this.active) { this.previous = this.active; this.active = slot; }
    this.switching = SWITCH_TIME;
    this.aim = 0;
    emit({ type: 'switch', weapon: this.weapon.def.id });
  }

  /** Saca a granada escolhida; com ela já na mão, `next` passa ao próximo tipo. */
  private raise(next: boolean, emit: (e: SimEvent) => void): void {
    if (this.belt.empty || this.hand.phase === 'throw') return;
    if (this.holding) {
      const was = this.belt.selected;
      if (next) this.belt.cycle();
      if (this.belt.selected === was) return;
    } else { this.weapon.holster(); this.melee.cancel(); this.holding = true; this.aim = 0; }
    this.hand.cancel();
    this.switching = SWITCH_TIME * 0.7;
    emit({ type: 'grenadeDraw', id: this.belt.selected });
  }

  /** Depois do arremesso, a arma de antes volta sozinha. */
  stow(emit: (e: SimEvent) => void): void { if (this.holding) this.wield(this.active, emit); }

  /** Espaço pedido pela entrada; a roda pula os vazios e dá a volta. */
  private wanted(slot: PlayerInput['slot']): number {
    const at = this.holding ? BELT : this.active;
    if (slot === 0) return at;
    if (slot === 'last') return this.holding ? this.active : this.previous;
    if (typeof slot === 'number') return slot - 1;
    const n = BELT + 1, d = slot === 'next' ? 1 : n - 1;
    let i = at;
    do i = (i + d) % n; while (i === BELT ? this.belt.empty : !this.slots[i]);
    return i;
  }

  private startReload(emit: (e: SimEvent) => void): void {
    if (this.switching > 0) return;
    if (this.weapon.startReload()) emit({ type: 'reloadStart', seconds: this.weapon.reloadTime });
  }

  addKick(pitchDeg: number, yawDeg: number): void {
    const k = (Math.PI / 180) * this.loadout.stats.recoilMul * (this.crouched ? 0.8 : 1);
    this.kickPitch = Math.min(0.22, this.kickPitch + pitchDeg * k);
    this.kickYaw += yawDeg * k;
  }

  /** Sopro de explosão: tira do chão; no passo seguinte a colisão segura nas paredes. */
  shove(x: number, y: number, z: number): void {
    const k = this.crouched ? 0.6 : 1;
    this.vel.x += x * k; this.vel.z += z * k;
    const m = Math.min(1, MAX_SHOVE / (Math.hypot(this.vel.x, this.vel.z) || 1));
    this.vel.x *= m; this.vel.z *= m;
    this.vel.y = Math.min(JUMP, Math.max(0, this.vel.y) + y * k);
    this.grounded = false;
  }

  /** Se o ponto atingido fica na altura da cabeça. */
  isHead(at: P3): boolean { return at.y > this.pos.y + (this.crouched ? CROUCH : STAND) - HEAD; }

  /** Devolve o dano antes da proteção. */
  damage(amount: number, head = false): number {
    this.sinceHit = 0;
    const total = head && !this.vest?.helmet ? amount * HEAD_BONUS : amount;
    applyDamage(this, total, this.vest?.absorb ?? ARMOR_ABSORB);
    return total;
  }

  /** Caído: o corpo sai do caminho das balas até renascer. */
  fall(): void { this.weapon.holster(); this.hand.cancel(); this.body.setTranslation({ x: this.pos.x, y: this.minY - 60, z: this.pos.z }, false); }

  /** Volta ao jogo em outro ponto, com o equipamento do começo. */
  respawn(at: P3, yaw: number): void {
    Object.assign(this.pos, { x: at.x, y: at.y + 0.02, z: at.z });
    Object.assign(this.safe, this.pos);
    this.vel.x = this.vel.y = this.vel.z = this.kickPitch = this.kickYaw = this.pitch = this.aim = this.guard = this.switching = this.stepDist = 0;
    this.yaw = yaw;
    this.health = this.loadout.stats.maxHealth;
    this.armor = this.loadout.stats.startArmor + (this.vest?.armor ?? 0);
    this.sinceHit = 99;
    this.height = STAND;
    this.crouched = this.sprinting = this.holding = false;
    this.grounded = true;
    for (const w of this.slots) if (w) { w.holster(); w.ammo = w.capacity; w.reserve = w.maxReserve; w.cooldown = w.bloom = 0; }
    this.melee.cancel();
    this.hand.cancel();
    for (const { id } of GRENADE_LIST) this.belt.add(id, (this.loadout.grenades?.[id] ?? 0) - this.belt.count[id]);
    this.active = this.slots[0] ? 0 : 1;
    this.previous = this.slots[0] ? 1 : 2;
    this.body.setTranslation({ x: this.pos.x, y: this.pos.y + STAND / 2, z: this.pos.z }, false);
  }

  dispose(): void { this.phys.world.removeCharacterController(this.ctrl); }
}
