import { modal, Noise, SVF, TAU, type Gen } from './dsp';

export type WorldSoundId = 'glassBreak' | 'glassFall' | 'doorOpen' | 'doorClose' | 'woodOpen' | 'woodClose' | 'shutterMove' | 'shutterEnd' | 'tyrePop' | 'tyreLeak' | 'bulb' | 'thudSoft' | 'thudHard' | 'relay';

const ease = (t: number, a: number): number => Math.min(1, t / a);

/** Muitas batidinhas de caco, com densidade que cai no tempo. */
function shards(seed: number, count: number, spread: number, lo: number, hi: number, gain: number, sr: number): Gen {
  const r = new Noise(seed), hits: { at: number; g: Gen; k: number }[] = [];
  for (let i = 0; i < count; i++) {
    const u = (r.next() + 1) / 2, w = (r.next() + 1) / 2, hz = lo + (hi - lo) * w;
    hits.push({ at: spread * u * u, g: modal([hz, hz * 1.47, hz * 2.13], [0.05, 0.03, 0.018], [0.2, 0.14, 0.08], 0.35, seed + i + 1, sr), k: gain * (1 - u * 0.7) * (0.5 + 0.5 * w) });
  }
  return (t, i) => { let x = 0; for (const h of hits) if (t > h.at && t < h.at + 0.22) x += h.g(t - h.at, i) * h.k; return x; };
}
/** Rangido de dobradiça: serra lenta e irregular passando por ressonâncias. */
function creak(seed: number, len: number, hz: number, gain: number, sr: number): Gen {
  const n = new Noise(seed), f = new SVF(), g = new SVF();
  let ph = 0, wob = 0;
  return (t) => {
    if (t > len) return 0;
    wob += (n.next() - wob) * 0.004;
    ph += (hz * (0.7 + 0.5 * Math.sin((t / len) * Math.PI)) * (1 + wob * 6)) / sr;
    const pulse = Math.exp(-(ph % 1) * 9);
    return (f.run(pulse, 1150, 0.18, sr, 'bp') + g.run(pulse, 2350, 0.2, sr, 'bp') * 0.6) * Math.sin((t / len) * Math.PI) * gain;
  };
}
const latch = (seed: number, sr: number): Gen => modal([780, 1620, 2900], [0.022, 0.014, 0.009], [0.28, 0.2, 0.12], 1.2, seed, sr);
/** Batida de folha no batente. */
function slam(seed: number, low: number, ring: number, sr: number): Gen {
  const n = new Noise(seed), f = new SVF(), m = modal([low, low * 1.9, low * 3.4], [0.09, 0.05, 0.03], [0.6, 0.3, 0.15], 1.4, seed + 1, sr), r = modal([640, 1180, 1960], [0.16, 0.1, 0.06], [0.2, 0.12, 0.07], 0, seed + 2, sr);
  return (t, i) => m(t, i) + f.run(n.next(), 900, 0.8, sr, 'lp') * Math.exp(-t / 0.05) * 0.9 + r(t, i) * ring;
}

/** Sons do cenário que reage. Mesmo formato da tabela principal. */
export const WORLD_SOUNDS: Record<WorldSoundId, [number, (sr: number) => Gen]> = {
  glassBreak: [1.1, (sr) => { const n = new Noise(311), f = new SVF(), s = shards(313, 30, 0.55, 2600, 8200, 1, sr); return (t, i) => f.run(n.next(), 5200, 0.5, sr, 'hp') * Math.exp(-t / 0.03) * 0.8 + f.run(n.next(), 3000, 0.6, sr, 'bp') * Math.exp(-t / 0.012) + s(t, i); }],
  glassFall: [1.2, (sr) => shards(347, 24, 0.9, 3400, 9000, 0.75, sr)],
  doorOpen: [0.9, (sr) => { const l = latch(379, sr), c = creak(383, 0.62, 62, 0.55, sr); return (t, i) => l(t, i) + (t > 0.09 ? c(t - 0.09, i) : 0); }],
  doorClose: [0.7, (sr) => { const s = slam(389, 120, 1, sr), l = latch(397, sr); return (t, i) => s(t, i) + (t > 0.05 ? l(t - 0.05, i) * 0.7 : 0); }],
  woodOpen: [0.8, (sr) => { const l = latch(401, sr), c = creak(409, 0.55, 44, 0.42, sr); return (t, i) => l(t, i) * 0.7 + (t > 0.08 ? c(t - 0.08, i) : 0); }],
  woodClose: [0.45, (sr) => { const s = slam(419, 165, 0, sr), l = latch(421, sr); return (t, i) => s(t, i) + (t > 0.04 ? l(t - 0.04, i) * 0.5 : 0); }],
  // Lâminas entrando no rolo, uma batida por lâmina, sobre o ronco do motor.
  shutterMove: [2.3, (sr) => { const n = new Noise(431), f = new SVF(), m = modal([310, 690, 1240, 2100], [0.05, 0.035, 0.02, 0.012], [0.3, 0.22, 0.14, 0.08], 1, 433, sr); let ph = 0; return (t, i) => { ph += 82 / sr; const k = ease(t, 0.15) * ease(Math.max(0, 2.2 - t), 0.25), u = (t * 11) % 1; return (m(u / 11, i) * 0.55 + f.run((ph % 1) * 2 - 1 + n.next() * 0.4, 520, 0.6, sr, 'lp') * 0.28) * k; }; }],
  shutterEnd: [0.7, (sr) => slam(439, 82, 1.4, sr)],
  tyrePop: [0.5, (sr) => { const n = new Noise(443), f = new SVF(); let ph = 0; return (t) => { ph += (TAU * (60 + 150 * Math.exp(-t / 0.03))) / sr; return Math.tanh((f.run(n.next(), 700 + 5200 * Math.exp(-t / 0.018), 0.7, sr, 'lp') * Math.exp(-t / 0.045) * 2.2 + Math.sin(ph) * Math.exp(-t / 0.09) * 1.1) * 1.2) * 0.85; }; }],
  // Ar escapando: forte, depois assobio que cai de tom e engasga no fim.
  tyreLeak: [2.9, (sr) => { const n = new Noise(449), n2 = new Noise(457), a = new SVF(), b = new SVF(); let w = 0; return (t) => { w += (n2.next() - w) * 0.002; const p = Math.exp(-t / 1.05), flap = t > 1.5 ? 0.6 + 0.4 * Math.sign(Math.sin(TAU * (15 - t * 2) * t)) : 1; return (a.run(n.next(), 2000 + 3800 * p + w * 5000, 0.5, sr, 'bp') + b.run(n2.next(), 900, 0.7, sr, 'bp') * 0.4) * p * flap * ease(t, 0.02) * Math.max(0, 1 - t / 2.8) * 0.8; }; }],
  bulb: [0.6, (sr) => { const s = shards(461, 12, 0.22, 3800, 9500, 0.8, sr), n = new Noise(463), f = new SVF(); return (t, i) => s(t, i) + f.run(n.next(), 2600, 0.6, sr, 'bp') * Math.exp(-t / 0.018) * 0.9 + Math.sign(Math.sin(TAU * 100 * t)) * Math.exp(-t / 0.05) * 0.16; }],
  thudSoft: [0.25, (sr) => { const n = new Noise(467), f = new SVF(); return (t) => f.run(n.next(), 520 * Math.exp(-t / 0.08) + 180, 0.8, sr, 'lp') * Math.exp(-t / 0.045) * 2; }],
  thudHard: [0.8, (sr) => modal([148, 262, 415, 730], [0.24, 0.17, 0.1, 0.05], [0.42, 0.3, 0.2, 0.1], 1.3, 479, sr)],
  relay: [0.4, (sr) => { const l = latch(487, sr), m = modal([98, 196], [0.12, 0.08], [0.4, 0.2], 0.8, 491, sr); return (t, i) => l(t, i) + (t > 0.05 ? m(t - 0.05, i) : 0); }],
};
