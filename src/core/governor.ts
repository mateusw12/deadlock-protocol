/** Ajuste automático de desempenho: decide o que cortar e quando devolver. Só contas, sem WebGL. */

export type Cut = 'ao' | 'bloom' | 'shadows';
/** Do que custa mais e aparece menos ao contrário. */
export const CUTS: readonly Cut[] = ['ao', 'bloom', 'shadows'];

/** Segundos de cada medida, e quanto se ignora depois de uma troca, que sempre engasga. */
const WINDOW = 1.2, SETTLE = 0.3;
/** Milissegundos por quadro. Entre os dois nada muda: 60 Hz dá 16,7 e precisa caber em "leve". */
const HEAVY = 19.5, LIGHT = 17.2;
export const FLOOR = 0.6;
/** Medidas seguidas para cortar e para devolver um efeito: um tranco ou uma parede na cara não bastam. */
const STRAIN = 2, CALM = 3;
/** Um corte precisa baixar o quadro ao menos a isto; senão o gargalo é outro. */
const GAIN = 0.96;
/** Segundos até tentar de novo um corte que não adiantou. */
const RETRY = 180;
/** Espera mínima e máxima para devolver, e o tempo de pé que prova que a devolução coube. */
const WAIT = 30, WAIT_MAX = 240, PROOF = 60;

export class Governor {
  /** Multiplicador da resolução. */
  scale = 1;
  /** O que está cortado, na ordem em que saiu. */
  readonly cuts = new Set<Cut>();
  private on = false;
  private steps: readonly Cut[] = [];
  private frames = 0;
  private acc = 0;
  private settle = 0;
  private clock = 0;
  /** Medidas pesadas e leves seguidas, e a média das pesadas. */
  private strain = 0;
  private calm = 0;
  private base = 0;
  /** Maior resolução que já se mostrou pesada e por quanto tempo não devolver nada. */
  private ceiling = 1;
  private hold = 0;
  /** Corte recém-feito, à espera da medida que diz se adiantou. */
  private trial: { cut: Cut; ms: number } | null = null;
  private readonly useless = new Map<Cut, number>();
  private readonly back = new Map<Cut, number>();
  private readonly wait = new Map<Cut, number>();

  /** Devolve tudo e esquece o que mediu. `steps`: os cortes que a cena oferece. */
  reset(on: boolean, steps: readonly Cut[], keepScale = false): void {
    this.on = on; this.steps = steps;
    if (!on || !keepScale) { this.scale = this.ceiling = 1; this.hold = 0; }
    this.cuts.clear(); this.useless.clear(); this.back.clear(); this.wait.clear();
    this.trial = null;
    this.frames = this.acc = this.clock = this.strain = this.calm = 0;
    this.settle = SETTLE;
  }

  /** Conta um quadro e diz o que mudou, se mudou. */
  update(dt: number): 'scale' | 'cuts' | null {
    // O laço do jogo limita dt a 0,25: esse valor é uma pausa, não um quadro.
    if (!this.on || dt <= 0 || dt >= 0.25) return null;
    if (this.settle > 0) { this.settle -= dt; return null; }
    this.frames++; this.acc += dt;
    if (this.acc < WINDOW) return null;
    const ms = (this.acc / this.frames) * 1000;
    this.clock += this.acc; this.hold -= this.acc;
    this.frames = this.acc = 0;
    this.base = this.strain ? (this.base + ms) / 2 : ms;
    this.strain = ms > HEAVY ? this.strain + 1 : 0;
    this.calm = ms < LIGHT ? this.calm + 1 : 0;
    const change = this.decide(ms);
    if (change) { this.settle = SETTLE; this.strain = this.calm = 0; }
    return change;
  }

  private decide(ms: number): 'scale' | 'cuts' | null {
    const { trial } = this;
    this.trial = null;
    // Não adiantou (gargalo na CPU, por exemplo): devolve na hora e segue para o próximo, que pode pesar em outro lugar.
    if (trial && ms > trial.ms * GAIN) { this.cuts.delete(trial.cut); this.useless.set(trial.cut, this.clock + RETRY); return 'cuts'; }
    if (ms > HEAVY) {
      this.hold = Math.max(this.hold, WAIT);
      const next = Math.max(FLOOR, this.scale * (ms > 28 ? 0.8 : 0.9));
      if (this.scale - next > 0.02) { this.ceiling = this.scale; this.scale = next; return 'scale'; }
      return this.strain >= STRAIN ? this.trim() : null;
    }
    if (ms >= LIGHT || this.hold > 0) return null;
    const last = [...this.cuts].pop();
    if (last) {
      if (this.calm < CALM) return null;
      this.cuts.delete(last); this.back.set(last, this.clock);
      return 'cuts';
    }
    // Cada troca de resolução refaz os alvos de desenho e engasga: perto do que já pesou, sobe bem devagar.
    const next = Math.min(1, this.scale * 1.1);
    if (next - this.scale <= 0.02) return null;
    if (next >= this.ceiling) this.hold = 60;
    this.scale = next;
    return 'scale';
  }

  private trim(): 'cuts' | null {
    const cut = this.steps.find((c) => !this.cuts.has(c) && (this.useless.get(c) ?? 0) <= this.clock);
    if (!cut) return null;
    // Voltou e pesou logo: espera o dobro antes da próxima tentativa.
    const soon = this.clock - (this.back.get(cut) ?? -Infinity) < PROOF;
    this.hold = soon ? Math.min(WAIT_MAX, (this.wait.get(cut) ?? WAIT) * 2) : WAIT;
    this.wait.set(cut, this.hold);
    this.cuts.add(cut);
    this.trial = { cut, ms: this.base };
    return 'cuts';
  }
}
