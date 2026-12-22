import { modal, Noise, SVF, TAU, type Gen } from './dsp';

export type GrenadeSoundId = 'blast' | 'blastDebris' | 'flashBang' | 'ringing' | 'smokeOpen' | 'grenadeHard' | 'grenadeSoft' | 'pin' | 'toss';

const ease = (t: number, a: number): number => Math.min(1, t / a);

/** Estalo, onda de pressão grave, corpo de fogo e uma cauda longa que escurece. */
function blast(sr: number): Gen {
  const n = new Noise(211), n2 = new Noise(223), a = new SVF(), b = new SVF(), c = new SVF();
  let ph = 0, brown = 0;
  return (t) => {
    const crack = n.next() * Math.exp(-t / 0.005) * 1.3;
    const body = a.run(n.next(), 260 + 5200 * Math.exp(-t / 0.05), 0.8, sr, 'lp') * Math.exp(-t / 0.16) * 2.4;
    ph += (TAU * (31 + 92 * Math.exp(-t / 0.055))) / sr;
    const thump = Math.sin(ph) * ease(t, 0.003) * Math.exp(-t / 0.3) * 1.7;
    // Ronco: ruído marrom com ondulação lenta, como o som voltando das paredes.
    brown += (n2.next() - brown) * 0.05;
    const roll = b.run(brown * 7, 420 * Math.exp(-t / 0.9) + 90, 0.8, sr, 'lp') * ease(t, 0.05) * Math.exp(-t / 0.75) * (0.8 + 0.35 * Math.sin(t * 13 + 1) * Math.sin(t * 5.3));
    const air = c.run(n2.next(), 1500 * Math.exp(-t / 0.5) + 200, 1, sr, 'bp') * ease(t, 0.02) * Math.exp(-t / 0.4) * 0.4;
    return Math.tanh((crack + body + thump + roll + air) * 1.35) * 0.95;
  };
}
/** Estilhaço caindo: batidas curtas cada vez mais raras. */
function debris(sr: number): Gen {
  const r = new Noise(229), hits: { at: number; g: Gen; k: number }[] = [];
  for (let i = 0; i < 26; i++) {
    const u = (r.next() + 1) / 2, w = (r.next() + 1) / 2, hz = 700 + 3600 * w * w;
    hits.push({ at: 0.05 + 1.35 * u * u, g: modal([hz, hz * 1.63, hz * 2.4], [0.014, 0.01, 0.006], [0.3, 0.18, 0.1], 0.9, 231 + i, sr), k: 0.14 + 0.28 * (1 - u) * (1 - w * 0.6) });
  }
  return (t, i) => { let x = 0; for (const h of hits) if (t > h.at && t < h.at + 0.12) x += h.g(t - h.at, i) * h.k; return x; };
}
/** Mais seca e aguda que a explosão. */
function bang(sr: number): Gen {
  const n = new Noise(241), a = new SVF(), b = new SVF();
  let ph = 0;
  return (t) => {
    const crack = n.next() * Math.exp(-t / 0.006) * 1.9;
    const body = a.run(n.next(), 900 + 8200 * Math.exp(-t / 0.03), 0.7, sr, 'lp') * Math.exp(-t / 0.055) * 2;
    ph += (TAU * (70 + 160 * Math.exp(-t / 0.02))) / sr;
    const tail = b.run(n.next(), 1900 * Math.exp(-t / 0.25) + 260, 0.9, sr, 'lp') * ease(t, 0.01) * Math.exp(-t / 0.26) * 0.5;
    return Math.tanh((crack + body + Math.sin(ph) * Math.exp(-t / 0.08) * 1.1 + tail) * 1.5) * 0.92;
  };
}
/** Zumbido no ouvido: dois tons próximos que batem de leve e somem sem corte. */
const ringing = (): Gen => (t) => (Math.sin(TAU * 3920 * t) * 0.6 + Math.sin(TAU * 3927 * t) * 0.3 + Math.sin(TAU * 5610 * t) * 0.12 * Math.exp(-t / 0.8)) * ease(t, 0.06) * Math.exp(-t / 1.35) * Math.max(0, 1 - t / 4) * 0.3;
/** Estalo da tampa e gás saindo com pressão, que abaixa aos poucos. */
function hiss(sr: number): Gen {
  const n = new Noise(251), n2 = new Noise(257), a = new SVF(), b = new SVF(), pop = modal([240, 610, 1480], [0.05, 0.03, 0.015], [0.4, 0.22, 0.12], 0.9, 263, sr);
  let wob = 0;
  return (t, i) => {
    wob += (n2.next() - wob) * 0.0012;
    const p = Math.exp(-t / 1.5) * Math.max(0, 1 - t / 4.2);
    const gas = a.run(n.next(), 2600 + 3400 * p + wob * 5200, 0.55, sr, 'bp') * 0.75 + b.run(n2.next(), 620, 0.8, sr, 'bp') * 0.35;
    return pop(t, i) + gas * ease(t, 0.05) * p * (1 + wob * 3);
  };
}
/** Pino: raspada curta, anel solto e a alavanca saltando. */
function pin(sr: number): Gen {
  const n = new Noise(269), f = new SVF(), ring = modal([2850, 4310, 6420], [0.07, 0.045, 0.03], [0.22, 0.16, 0.08], 0.5, 271, sr), lever = modal([1240, 2210, 3650], [0.03, 0.02, 0.012], [0.32, 0.2, 0.1], 1, 277, sr);
  return (t, i) => f.run(n.next(), 3300 + 5000 * t, 0.35, sr, 'bp') * Math.sin(ease(t, 0.09) * Math.PI) * 0.5 + (t > 0.085 ? ring(t - 0.085, i) : 0) + (t > 0.27 ? lever(t - 0.27, i) * 0.6 : 0);
}

/** Mesmo formato da tabela principal: duração em segundos e gerador. */
export const GRENADE_SOUNDS: Record<GrenadeSoundId, [number, (sr: number) => Gen]> = {
  blast: [2.8, blast],
  blastDebris: [1.6, debris],
  flashBang: [1.1, bang],
  ringing: [4, ringing],
  smokeOpen: [4.2, hiss],
  grenadeHard: [0.3, (sr) => modal([980, 1730, 2890, 4400], [0.045, 0.03, 0.02, 0.012], [0.3, 0.2, 0.12, 0.07], 1.2, 281, sr)],
  grenadeSoft: [0.2, (sr) => modal([260, 470, 820], [0.03, 0.022, 0.012], [0.5, 0.25, 0.12], 1.1, 283, sr)],
  pin: [0.45, pin],
  toss: [0.3, (sr) => { const n = new Noise(293), f = new SVF(); return (t) => { const k = Math.sin(ease(t, 0.24) * Math.PI); return f.run(n.next(), 480 + 1300 * k, 0.6, sr, 'bp') * k * k * 0.7; }; }],
};
