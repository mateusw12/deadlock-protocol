import type { MeleeAttack, MeleeDef } from '../data/weapons';

export type MeleeKind = 'slash' | 'stab';
/** Lado de onde o corte parte: 1 = direita. */
export type SwingSide = 1 | -1;
export interface Swing { kind: MeleeKind; side: SwingSide; damage: number }

/** Pausa depois da cadência que devolve a força do primeiro golpe. */
const REST = 0.35;
/** Cosseno do meio-ângulo do cone às costas do alvo. */
const BEHIND = 0.45;

/** Ritmo dos golpes de faca. Lógica pura, sem física nem render. */
export class MeleeState {
  cooldown = 0;
  private idle = 9;
  private side: SwingSide = -1;
  private pending: Swing | null = null;
  private landsIn = 0;

  constructor(readonly def: MeleeDef) {}

  get busy(): boolean { return this.cooldown > 0; }
  attack(kind: MeleeKind): MeleeAttack { return this.def[kind]; }

  /** Avança um passo. `start` é o começo do movimento; `land`, o instante em que a lâmina chega. */
  update(dt: number, slash: boolean, stab: boolean): { start: Swing | null; land: Swing | null } {
    let start: Swing | null = null, land: Swing | null = null;
    if (this.cooldown > 0) this.cooldown -= dt; else { this.cooldown = 0; this.idle += dt; }
    if (this.cooldown <= 0 && (slash || stab)) {
      const kind = slash ? 'slash' : 'stab', a = this.def[kind];
      this.side = kind === 'slash' && this.idle < REST ? (-this.side as SwingSide) : 1;
      start = this.pending = { kind, side: this.side, damage: this.idle < REST ? a.chained : a.damage };
      this.cooldown += a.interval;
      this.landsIn = a.windup;
      this.idle = 0;
    }
    if (this.pending) {
      this.landsIn -= dt;
      if (this.landsIn <= 0) { land = this.pending; this.pending = null; }
    }
    return { start, land };
  }

  /** Guardar a faca desfaz o golpe em andamento. */
  cancel(): void { this.pending = null; this.cooldown = 0; this.idle = 9; }
}

/** Verdadeiro quando (x, z) está atrás de quem olha para `yaw` em (tx, tz). */
export function isBehind(x: number, z: number, tx: number, tz: number, yaw: number): boolean {
  const dx = x - tx, dz = z - tz, d = Math.hypot(dx, dz);
  return d > 1e-4 && (dx * Math.sin(yaw) + dz * Math.cos(yaw)) / d > BEHIND;
}
