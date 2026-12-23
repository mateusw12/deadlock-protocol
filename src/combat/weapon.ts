import type { WeaponDef } from '../data/weapons';
import type { PlayerStats } from '../data/stats';

/** Pausa para bombear depois do último cartucho da recarga. */
const RACK = 0.5;
/** Por quanto tempo vale um clique dado antes de a arma poder atirar. */
const QUEUE = 0.1;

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
  /** 0–1: giro dos canos (só armas com `spinUp`). */
  spin = 0;
  private spinning = false;
  private triggerHeld = false;
  /** Tempo de vida do clique ainda não atendido; 0 = nenhum. */
  private queued = 0;

  constructor(readonly def: WeaponDef, private readonly stats: PlayerStats) {
    this.capacity = def.capacity;
    this.maxReserve = Math.round(def.reserve * stats.reserveMul);
    this.reloadTime = def.reloadTime * stats.reloadMul;
    this.ammo = def.capacity;
    this.reserve = this.maxReserve;
  }

  get spread(): number { return Math.min(this.def.spreadMax, this.def.spread + this.bloom); }

  /** Avança o tempo. Avisa o instante em que a recarga termina ou passa ao próximo cartucho. */
  update(dt: number): 'end' | 'next' | null {
    // O resto do passo passa para o próximo disparo: a cadência real é a da ficha, sem arredondar para 1/60 s.
    this.cooldown = this.cooldown > 0 ? this.cooldown - dt : 0;
    this.queued = Math.max(0, this.queued - dt);
    if (this.def.spinUp) this.spin = Math.max(0, Math.min(1, this.spin + (this.spinning && this.reloading <= 0 && this.ammo > 0 ? dt / this.def.spinUp : -dt)));
    this.bloom = Math.max(0, this.bloom - this.def.spreadRecovery * dt * (0.25 + this.bloom * 0.35));
    if (this.reloading > 0) {
      this.reloading -= dt;
      if (this.reloading <= 0) {
        this.reloading = 0;
        const { perShell } = this.def, take = Math.min(perShell ? 1 : this.capacity, this.capacity - this.ammo, this.reserve);
        this.ammo += take;
        this.reserve -= take;
        // O próximo cartucho não é recarga nova: o clique que a interrompe continua valendo.
        const { queued } = this;
        if (perShell && this.startReload()) { this.queued = queued; return 'next'; }
        if (perShell) this.cooldown = RACK;
        return 'end';
      }
    }
    return null;
  }

  startReload(): boolean {
    if (this.reloading > 0 || this.ammo >= this.capacity || this.reserve <= 0) return false;
    this.reloading = this.reloadTime;
    this.forget();
    return true;
  }

  cancelReload(): void { this.reloading = 0; }
  /** Guardar a arma: interrompe recarga e giro. */
  holster(): void { this.cancelReload(); this.forget(); this.spin = 0; this.spinning = false; }

  /** Aperto novo do gatilho, mesmo que o botão já tenha sido solto: sem isto, o clique entre dois passos some. */
  press(): void { this.queued = QUEUE; this.triggerHeld = false; }
  /** Descarta o clique guardado. */
  forget(): void { this.queued = 0; }

  /** `held` é o estado atual do gatilho; o clique guardado sai na primeira vez em que a arma puder atirar. */
  trigger(held: boolean): 'fire' | 'dry' | 'spin' | 'none' {
    if (held && !this.triggerHeld) this.queued = QUEUE;
    this.triggerHeld = held;
    const fresh = this.queued > 0;
    this.spinning = held || fresh;
    if (fresh && this.def.perShell && this.ammo > 0) this.cancelReload();
    if (this.cooldown > 0 || this.reloading > 0) return 'none';
    if (!fresh && !(held && this.def.automatic)) return 'none';
    this.forget();
    if (this.ammo <= 0) return fresh ? 'dry' : 'none';
    if (this.def.spinUp && this.spin < 1) return fresh ? 'spin' : 'none';
    this.ammo--;
    this.cooldown += 60 / this.def.fireRate;
    this.bloom = Math.min(this.def.spreadMax, this.bloom + this.def.spreadPerShot * this.stats.recoilMul);
    return 'fire';
  }

  addReserve(fraction: number): boolean {
    if (this.reserve >= this.maxReserve) return false;
    this.reserve = Math.min(this.maxReserve, this.reserve + Math.ceil(this.maxReserve * fraction));
    return true;
  }
}
