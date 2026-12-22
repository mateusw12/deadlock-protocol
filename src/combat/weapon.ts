import type { WeaponDef } from '../data/weapons';
import type { PlayerStats } from '../data/stats';

/** Estado de uma arma na mão do jogador. Lógica pura, sem render nem áudio. */
export class WeaponState {
  ammo: number;
  reserve: number;
  readonly maxReserve: number;
  readonly capacity: number;
  readonly reloadTime: number;
  cooldown = 0;
  /** Tempo restante da recarga; 0 = não está recarregando. */
  reloading = 0;
  /** Dispersão acumulada, em graus, somada à base. */
  bloom = 0;
  private triggerHeld = false;

  constructor(readonly def: WeaponDef, private readonly stats: PlayerStats) {
    this.capacity = def.capacity;
    this.maxReserve = Math.round(def.reserve * stats.reserveMul);
    this.reloadTime = def.reloadTime * stats.reloadMul;
    this.ammo = def.capacity;
    this.reserve = this.maxReserve;
  }

  get spread(): number { return Math.min(this.def.spreadMax, this.def.spread + this.bloom); }

  /** Avança o tempo. Retorna verdadeiro no instante em que a recarga termina. */
  update(dt: number): boolean {
    this.cooldown = Math.max(0, this.cooldown - dt);
    this.bloom = Math.max(0, this.bloom - this.def.spreadRecovery * dt * (0.25 + this.bloom * 0.35));
    if (this.reloading > 0) {
      this.reloading -= dt;
      if (this.reloading <= 0) {
        this.reloading = 0;
        const take = Math.min(this.capacity - this.ammo, this.reserve);
        this.ammo += take;
        this.reserve -= take;
        return true;
      }
    }
    return false;
  }

  startReload(): boolean {
    if (this.reloading > 0 || this.ammo >= this.capacity || this.reserve <= 0) return false;
    this.reloading = this.reloadTime;
    return true;
  }

  cancelReload(): void { this.reloading = 0; }

  /** `held` é o estado atual do gatilho. */
  trigger(held: boolean): 'fire' | 'dry' | 'none' {
    const fresh = held && !this.triggerHeld;
    this.triggerHeld = held;
    if (!held || this.cooldown > 0 || this.reloading > 0) return 'none';
    if (!this.def.automatic && !fresh) return 'none';
    if (this.ammo <= 0) return fresh ? 'dry' : 'none';
    this.ammo--;
    this.cooldown = 60 / this.def.fireRate;
    this.bloom = Math.min(this.def.spreadMax, this.bloom + this.def.spreadPerShot * this.stats.recoilMul);
    return 'fire';
  }

  addReserve(fraction: number): boolean {
    if (this.reserve >= this.maxReserve) return false;
    this.reserve = Math.min(this.maxReserve, this.reserve + Math.ceil(this.maxReserve * fraction));
    return true;
  }
}
