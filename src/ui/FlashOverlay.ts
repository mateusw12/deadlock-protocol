import { blindness, blindSeconds } from '../combat/grenades';

/** Segundos que o véu leva para escurecer com efeitos reduzidos. */
const SOFT_RISE = 0.35;

/** Cegueira da granada de luz. Com efeitos reduzidos, troca o branco por um véu cinza-escuro que entra devagar. */
export class FlashOverlay {
  readonly el = document.createElement('div');
  private t = 0;
  private strength = 0;
  private shown = 0;

  constructor(private readonly reduce: boolean) {
    this.el.className = 'flash';
    Object.assign(this.el.style, { position: 'absolute', inset: '0', pointerEvents: 'none', opacity: '0', background: reduce ? '#24272a' : '#fdfeff' });
    this.el.setAttribute('aria-hidden', 'true');
  }
  /** Uma granada mais fraca não encurta a cegueira em andamento. */
  hit(strength: number): void {
    if (blindSeconds(this.strength) - this.t > blindSeconds(strength)) return;
    this.strength = strength; this.t = 0;
  }
  update(dt: number): void {
    if (this.strength <= 0 && this.shown <= 0) return;
    this.t += dt;
    const want = blindness(this.t, this.strength) * (this.reduce ? 0.82 : 1);
    // Só o véu cinza sobe aos poucos; o clarão é um corte único.
    this.shown = this.reduce ? Math.min(want, this.shown + dt / SOFT_RISE) : want;
    if (this.t >= blindSeconds(this.strength)) this.strength = 0;
    this.el.style.opacity = this.shown.toFixed(3);
  }
}
