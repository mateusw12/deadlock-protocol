/** Peças de síntese comuns a todos os sons. */
export type Gen = (t: number, i: number) => number;
export const TAU = Math.PI * 2;

export class Noise {
  private s: number;
  constructor(seed: number) { this.s = seed; }
  next(): number { this.s = (this.s * 16807) % 2147483647; return (this.s / 1073741823.5) - 1; }
}
/** Filtro de estado variável; o corte pode variar no tempo. */
export class SVF {
  private lo = 0;
  private bd = 0;
  run(x: number, fc: number, q: number, sr: number, mode: 'lp' | 'bp' | 'hp'): number {
    const f = 2 * Math.sin(Math.PI * Math.min(0.24, fc / sr));
    let hi = 0;
    for (let k = 0; k < 2; k++) { hi = x - this.lo - q * this.bd; this.bd += f * 0.5 * hi * 1; this.lo += f * 0.5 * this.bd; }
    return mode === 'lp' ? this.lo : mode === 'bp' ? this.bd : hi;
  }
}
/** Ressonadores amortecidos: metal, vidro, cliques. */
export function modal(freqs: readonly number[], decays: readonly number[], gains: readonly number[], noise: number, seed: number, sr: number): Gen {
  const n = new Noise(seed), f = new SVF();
  return (t) => {
    let x = f.run(n.next(), 3800, 0.8, sr, 'lp') * Math.exp(-t / 0.006) * noise;
    freqs.forEach((hz, i) => { x += Math.sin(TAU * hz * t) * Math.exp(-t / decays[i]!) * gains[i]!; });
    return x;
  };
}
