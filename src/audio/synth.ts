/** Sons originais sintetizados em memória: nada para baixar nem licenciar. */
import type { GunId } from '../data/weapons';
import { modal, Noise, SVF, TAU, type Gen } from './dsp';
import { GRENADE_SOUNDS, type GrenadeSoundId } from './grenadeSounds';
import { WORLD_SOUNDS, type WorldSoundId } from './worldSounds';

export type SoundId = GunId | GrenadeSoundId | WorldSoundId | 'spinUp' | 'leverCycle' | 'pumpCycle' | 'shellIn' | 'slash' | 'stab' | 'bladeFlesh' | 'bladeWall' | 'bladeDraw' | 'enemyShot' | 'dry' | 'magOut' | 'magIn' | 'bolt' | 'switch' | 'hit' | 'head' | 'kill' | 'hurt' | 'impactHard' | 'impactMetal' | 'impactWood' | 'stepHard' | 'stepMetal' | 'stepWood' | 'stepDirt'
  | 'jump' | 'land' | 'pickup' | 'terminal' | 'beep' | 'gate' | 'objective' | 'win' | 'lose' | 'uiHover' | 'uiClick' | 'uiBuy' | 'uiDeny' | 'alert' | 'whiz' | 'shell' | 'clank';

const env = (t: number, a: number, d: number): number => (t < a ? t / a : Math.exp(-(t - a) / d));

function gun(seed: number, o: { body: number; bright: number; tail: number; thump: number; thumpHz: number; crack: number; mech: number }, sr: number): Gen {
  const n = new Noise(seed), n2 = new Noise(seed + 99), a = new SVF(), b = new SVF(), c = new SVF();
  let ph = 0;
  return (t) => {
    const crack = n.next() * Math.exp(-t / 0.0035) * o.crack;
    const body = a.run(n.next(), 900 + o.bright * Math.exp(-t / 0.03), 0.9, sr, 'lp') * Math.exp(-t / o.body) * 1.9;
    const tail = b.run(n2.next(), 500 + o.bright * 0.25 * Math.exp(-t / 0.2), 1.1, sr, 'lp') * Math.exp(-t / o.tail) * 0.42 * Math.min(1, t / 0.012);
    ph += (TAU * (o.thumpHz * 0.45 + o.thumpHz * Math.exp(-t / 0.025))) / sr;
    const th = Math.sin(ph) * Math.exp(-t / 0.075) * o.thump;
    const mt = t - 0.055;
    const mech = mt > 0 ? c.run(n2.next(), 3600, 0.35, sr, 'bp') * Math.exp(-mt / 0.012) * o.mech : 0;
    return Math.tanh((crack + body + tail + th + mech) * 1.5) * 0.85;
  };
}
function step(seed: number, hz: number, q: number, d: number, low: number, sr: number): Gen {
  const n = new Noise(seed), a = new SVF(), b = new SVF();
  return (t) => {
    const heel = env(t, 0.002, d), toe = t > 0.07 ? env(t - 0.07, 0.004, d * 0.7) * 0.5 : 0;
    return a.run(n.next(), hz, q, sr, 'bp') * (heel + toe) * 1.2 + b.run(n.next(), 160, 0.8, sr, 'lp') * heel * low;
  };
}
/** Ar cortado: ruído que varre de grave a agudo e volta. */
function whoosh(seed: number, len: number, lo: number, hi: number, sr: number): Gen {
  const n = new Noise(seed), f = new SVF();
  return (t) => { const k = Math.sin(Math.min(1, t / len) * Math.PI); return f.run(n.next(), lo + (hi - lo) * k, 0.45, sr, 'bp') * k * k * 0.9; };
}
const seq = (notes: readonly (readonly [number, number])[], d: number, wave: (p: number) => number): Gen => (t) => {
  let x = 0;
  for (const [at, hz] of notes) if (t > at) { const u = t - at; x += wave(hz * u) * env(u, 0.006, d); }
  return x * 0.4;
};
const soft = (p: number): number => Math.sin(TAU * p) + 0.25 * Math.sin(TAU * 2 * p) + 0.08 * Math.sin(TAU * 3 * p);

const DEFS: Record<SoundId, [number, (sr: number) => Gen]> = {
  ...GRENADE_SOUNDS,
  ...WORLD_SOUNDS,
  pistol: [0.5, (sr) => gun(11, { body: 0.045, bright: 5200, tail: 0.13, thump: 0.8, thumpHz: 130, crack: 0.9, mech: 0.5 }, sr)],
  smg: [0.4, (sr) => gun(23, { body: 0.032, bright: 4200, tail: 0.1, thump: 0.65, thumpHz: 120, crack: 0.6, mech: 0.6 }, sr)],
  carbine: [0.65, (sr) => gun(37, { body: 0.055, bright: 6200, tail: 0.18, thump: 1.0, thumpHz: 105, crack: 1.1, mech: 0.45 }, sr)],
  shotgun: [0.95, (sr) => gun(41, { body: 0.1, bright: 4600, tail: 0.28, thump: 1.6, thumpHz: 80, crack: 1.0, mech: 0.2 }, sr)],
  marksman: [1.3, (sr) => gun(53, { body: 0.09, bright: 7600, tail: 0.42, thump: 1.7, thumpHz: 74, crack: 1.5, mech: 0.15 }, sr)],
  revolver: [0.9, (sr) => gun(71, { body: 0.075, bright: 5400, tail: 0.26, thump: 1.4, thumpHz: 92, crack: 1.25, mech: 0.35 }, sr)],
  bullpup: [0.5, (sr) => gun(79, { body: 0.042, bright: 5000, tail: 0.14, thump: 0.85, thumpHz: 112, crack: 0.8, mech: 0.6 }, sr)],
  drum: [0.75, (sr) => gun(83, { body: 0.085, bright: 4000, tail: 0.21, thump: 1.35, thumpHz: 86, crack: 0.8, mech: 0.4 }, sr)],
  dmr: [0.95, (sr) => gun(89, { body: 0.07, bright: 7000, tail: 0.3, thump: 1.3, thumpHz: 88, crack: 1.3, mech: 0.35 }, sr)],
  lmg: [0.6, (sr) => gun(97, { body: 0.062, bright: 4700, tail: 0.18, thump: 1.2, thumpHz: 90, crack: 0.9, mech: 0.75 }, sr)],
  autopistol: [0.36, (sr) => gun(101, { body: 0.03, bright: 5600, tail: 0.09, thump: 0.6, thumpHz: 138, crack: 0.8, mech: 0.6 }, sr)],
  pdw: [0.36, (sr) => gun(103, { body: 0.028, bright: 6400, tail: 0.1, thump: 0.5, thumpHz: 128, crack: 0.75, mech: 0.7 }, sr)],
  battle: [0.8, (sr) => gun(107, { body: 0.07, bright: 5800, tail: 0.24, thump: 1.35, thumpHz: 88, crack: 1.2, mech: 0.5 }, sr)],
  scout: [0.65, (sr) => gun(109, { body: 0.05, bright: 6800, tail: 0.2, thump: 0.95, thumpHz: 108, crack: 1.15, mech: 0.4 }, sr)],
  lever: [1.05, (sr) => gun(113, { body: 0.085, bright: 6000, tail: 0.32, thump: 1.5, thumpHz: 82, crack: 1.3, mech: 0 }, sr)],
  rotary: [0.34, (sr) => gun(127, { body: 0.036, bright: 4400, tail: 0.09, thump: 0.95, thumpHz: 96, crack: 0.6, mech: 0.9 }, sr)],
  minigun: [0.42, (sr) => gun(163, { body: 0.046, bright: 4300, tail: 0.12, thump: 1.35, thumpHz: 84, crack: 0.8, mech: 0.9 }, sr)],
  pump: [1.05, (sr) => gun(167, { body: 0.11, bright: 5000, tail: 0.32, thump: 1.8, thumpHz: 74, crack: 1.2, mech: 0 }, sr)],
  // Motor subindo de giro com o estalo das seis bocas passando.
  spinUp: [0.9, (sr) => { const n = new Noise(131), f = new SVF(); let ph = 0; return (t) => { const k = Math.min(1, t / 0.6); ph += (60 + 260 * k) / sr; const saw = (ph % 1) * 2 - 1; return (f.run(saw * 0.7 + n.next() * 0.5, 700 + 1500 * k, 0.6, sr, 'lp') * 0.42) * Math.min(1, t * 14) * (t < 0.6 ? 1 : Math.exp(-(t - 0.6) / 0.09)); }; }],
  leverCycle: [0.42, (sr) => { const a = modal([520, 1350, 2700], [0.024, 0.016, 0.01], [0.3, 0.2, 0.1], 1.4, 137, sr), b = modal([410, 1150, 2350], [0.034, 0.018, 0.012], [0.4, 0.24, 0.12], 1.6, 139, sr); return (t, i) => a(t, i) + (t > 0.17 ? b(t - 0.17, i) : 0); }],
  antimat: [1.7, (sr) => gun(197, { body: 0.12, bright: 6800, tail: 0.55, thump: 2.1, thumpHz: 60, crack: 1.6, mech: 0.1 }, sr)],
  precision: [1.1, (sr) => gun(199, { body: 0.075, bright: 7200, tail: 0.34, thump: 1.4, thumpHz: 82, crack: 1.35, mech: 0.35 }, sr)],
  // Telha para trás e para a frente, com o arrasto entre os dois batentes.
  pumpCycle: [0.5, (sr) => { const a = modal([460, 1180, 2450], [0.03, 0.018, 0.011], [0.4, 0.26, 0.14], 1.8, 173, sr), b = modal([360, 980, 2100], [0.04, 0.022, 0.013], [0.5, 0.3, 0.15], 2, 179, sr), n = new Noise(181), f = new SVF(); return (t, i) => a(t, i) + f.run(n.next(), 1900, 0.6, sr, 'bp') * (t < 0.2 ? 0.16 : 0) + (t > 0.19 ? b(t - 0.19, i) : 0); }],
  shellIn: [0.2, (sr) => { const a = modal([980, 2050, 3300], [0.012, 0.009, 0.006], [0.2, 0.14, 0.08], 1, 191, sr), b = modal([540, 1500, 2800], [0.022, 0.013, 0.008], [0.32, 0.2, 0.1], 1.2, 193, sr); return (t, i) => a(t, i) * 0.7 + (t > 0.05 ? b(t - 0.05, i) : 0); }],
  slash: [0.24, (sr) => whoosh(141, 0.17, 1500, 3400, sr)],
  stab: [0.36, (sr) => whoosh(143, 0.26, 700, 2100, sr)],
  bladeFlesh: [0.26, (sr) => { const n = new Noise(147), a = new SVF(), b = new SVF(); return (t) => a.run(n.next(), 3100 * Math.exp(-t / 0.03) + 380, 0.6, sr, 'lp') * Math.exp(-t / 0.032) * 1.5 + b.run(n.next(), 1500, 0.5, sr, 'bp') * env(Math.max(0, t - 0.03), 0.015, 0.035) * 0.55 + Math.sin(TAU * (120 - 160 * t) * t) * Math.exp(-t / 0.05) * 0.8; }],
  bladeWall: [0.5, (sr) => { const m = modal([2350, 3720, 5480, 7100], [0.12, 0.08, 0.05, 0.03], [0.2, 0.15, 0.1, 0.06], 0.9, 149, sr), n = new Noise(151), f = new SVF(); return (t, i) => m(t, i) + f.run(n.next(), 4300, 0.3, sr, 'bp') * Math.exp(-t / 0.05) * 0.55; }],
  bladeDraw: [0.5, (sr) => { const n = new Noise(153), f = new SVF(), m = modal([3100, 4650, 6900], [0.16, 0.1, 0.06], [0.1, 0.07, 0.04], 0, 157, sr); return (t, i) => f.run(n.next(), 2200 + 9000 * t, 0.25, sr, 'bp') * Math.sin(Math.min(1, t / 0.2) * Math.PI) * 0.4 + (t > 0.16 ? m(t - 0.16, i) : 0); }],
  enemyShot: [0.55, (sr) => gun(67, { body: 0.05, bright: 3600, tail: 0.17, thump: 0.8, thumpHz: 110, crack: 0.6, mech: 0.1 }, sr)],
  dry: [0.08, (sr) => modal([2100, 3400], [0.008, 0.005], [0.25, 0.15], 0.8, 3, sr)],
  magOut: [0.2, (sr) => modal([620, 1450, 2300], [0.02, 0.014, 0.01], [0.2, 0.16, 0.1], 1.1, 5, sr)],
  magIn: [0.22, (sr) => modal([420, 1100, 2600], [0.03, 0.018, 0.01], [0.35, 0.2, 0.12], 1.4, 7, sr)],
  bolt: [0.25, (sr) => { const a = modal([900, 2400, 3900], [0.018, 0.012, 0.008], [0.2, 0.18, 0.1], 1.2, 9, sr), b = modal([700, 1900, 3300], [0.025, 0.014, 0.01], [0.3, 0.2, 0.1], 1.4, 13, sr); return (t, i) => a(t, i) + (t > 0.1 ? b(t - 0.1, i) : 0); }],
  switch: [0.25, (sr) => { const s = step(17, 1500, 0.7, 0.05, 0, sr), m = modal([800, 1700], [0.02, 0.01], [0.15, 0.1], 0.6, 19, sr); return (t, i) => s(t, i) * 0.5 + (t > 0.12 ? m(t - 0.12, i) : 0); }],
  hit: [0.09, () => (t) => Math.sin(TAU * 1500 * t) * Math.exp(-t / 0.014) * 0.5],
  head: [0.22, (sr) => modal([1850, 2790, 4300], [0.06, 0.045, 0.02], [0.3, 0.2, 0.1], 0.3, 21, sr)],
  kill: [0.35, () => seq([[0, 620], [0.06, 930]], 0.08, soft)],
  hurt: [0.3, (sr) => { const n = new Noise(29), f = new SVF(); return (t) => f.run(n.next(), 700, 0.9, sr, 'lp') * Math.exp(-t / 0.05) * 1.4 + Math.sin(TAU * (95 - t * 120) * t) * Math.exp(-t / 0.09) * 0.8; }],
  impactHard: [0.25, (sr) => { const n = new Noise(31), f = new SVF(); return (t) => f.run(n.next(), 2600 * Math.exp(-t / 0.05) + 500, 0.7, sr, 'lp') * Math.exp(-t / 0.035) * 1.6; }],
  impactMetal: [0.6, (sr) => modal([1320, 2145, 3010, 4470], [0.16, 0.1, 0.07, 0.04], [0.2, 0.16, 0.12, 0.08], 1.1, 33, sr)],
  impactWood: [0.2, (sr) => modal([310, 540, 890], [0.03, 0.02, 0.012], [0.5, 0.3, 0.15], 1.2, 35, sr)],
  stepHard: [0.24, (sr) => step(61, 1300, 0.9, 0.022, 0.9, sr)], stepMetal: [0.35, (sr) => { const a = step(63, 1800, 0.6, 0.025, 0.7, sr), m = modal([430, 910, 1640], [0.07, 0.05, 0.03], [0.12, 0.08, 0.05], 0, 1, sr); return (t, i) => a(t, i) * 0.8 + m(t, i); }],
  stepWood: [0.26, (sr) => step(65, 620, 0.7, 0.03, 1.2, sr)], stepDirt: [0.28, (sr) => step(69, 2300, 1.4, 0.05, 0.5, sr)],
  jump: [0.2, (sr) => step(71, 900, 1.2, 0.05, 0.6, sr)], land: [0.35, (sr) => { const n = new Noise(73), f = new SVF(); return (t) => f.run(n.next(), 420, 0.8, sr, 'lp') * Math.exp(-t / 0.06) * 2.2; }],
  pickup: [0.3, (sr) => { const a = modal([700, 1500, 2700], [0.03, 0.02, 0.01], [0.3, 0.2, 0.1], 1, 77, sr); return (t, i) => a(t, i) + (t > 0.09 ? a(t - 0.09, i) * 0.5 : 0); }],
  terminal: [0.7, () => seq([[0, 520], [0.09, 660], [0.18, 990]], 0.13, soft)], beep: [0.09, () => (t) => Math.sin(TAU * 1180 * t) * env(t, 0.004, 0.025) * 0.35],
  gate: [1.9, (sr) => { const n = new Noise(81), f = new SVF(), m = modal([110, 176, 243], [0.4, 0.3, 0.2], [0.6, 0.4, 0.2], 2, 83, sr); return (t, i) => f.run(n.next(), 300 + 90 * Math.sin(t * 40), 0.5, sr, 'lp') * Math.min(1, t * 6) * (t < 1.5 ? 1 : Math.exp(-(t - 1.5) / 0.05)) * 1.1 + (t > 1.5 ? m(t - 1.5, i) : 0); }],
  objective: [1.1, () => seq([[0, 392], [0.12, 523.25], [0.24, 659.25]], 0.28, soft)], win: [2.6, () => seq([[0, 392], [0.16, 523.25], [0.32, 659.25], [0.52, 783.99], [0.52, 1046.5]], 0.7, soft)],
  lose: [2.4, () => seq([[0, 220], [0.3, 207.65], [0.6, 164.81], [0.6, 110]], 0.8, soft)],
  uiHover: [0.05, () => (t) => Math.sin(TAU * 880 * t) * env(t, 0.003, 0.012) * 0.25], uiClick: [0.1, (sr) => modal([1200, 1900], [0.02, 0.012], [0.3, 0.15], 0.4, 91, sr)],
  uiBuy: [0.5, () => seq([[0, 587.33], [0.07, 880]], 0.14, soft)], uiDeny: [0.3, () => seq([[0, 196], [0.09, 174.6]], 0.08, soft)],
  alert: [0.35, () => seq([[0, 740], [0.07, 698]], 0.07, soft)], whiz: [0.22, (sr) => { const n = new Noise(93), f = new SVF(); return (t) => f.run(n.next(), 4200 - t * 15000, 0.25, sr, 'bp') * Math.sin(Math.min(1, t / 0.16) * Math.PI) * 0.9; }],
  shell: [0.35, (sr) => { const m = modal([4100, 6200, 7800], [0.05, 0.035, 0.02], [0.12, 0.09, 0.05], 0.1, 95, sr); return (t, i) => m(t, i) + (t > 0.13 ? m(t - 0.13, i) * 0.5 : 0); }],
  clank: [2.2, (sr) => modal([188, 311, 467, 742], [0.7, 0.5, 0.35, 0.2], [0.35, 0.3, 0.2, 0.12], 0.8, 97, sr)],
};

export function renderSounds(ctx: BaseAudioContext): Map<SoundId, AudioBuffer> {
  const out = new Map<SoundId, AudioBuffer>();
  const sr = ctx.sampleRate;
  for (const [id, [len, make]] of Object.entries(DEFS) as [SoundId, [number, (sr: number) => Gen]][]) {
    const n = Math.floor(len * sr);
    const b = ctx.createBuffer(1, n, sr);
    const d = b.getChannelData(0);
    const g = make(sr);
    const fade = Math.floor(sr * 0.01);
    for (let i = 0; i < n; i++) { const x = g(i / sr, i); d[i] = Number.isFinite(x) ? Math.max(-1, Math.min(1, x)) * Math.min(1, (n - i) / fade) : 0; }
    out.set(id, b);
  }
  return out;
}

/** Eco da sala: ruído com decaimento, mais escuro no fim. */
export function impulse(ctx: BaseAudioContext, seconds: number): AudioBuffer {
  const sr = ctx.sampleRate, n = Math.floor(sr * seconds);
  const b = ctx.createBuffer(2, n, sr);
  for (let c = 0; c < 2; c++) {
    const d = b.getChannelData(c), ns = new Noise(1234 + c);
    let lp = 0;
    for (let i = 0; i < n; i++) { const t = i / n; lp += (ns.next() - lp) * (0.65 - 0.55 * t); d[i] = lp * (1 - t) ** 2.6 * (i < sr * 0.012 ? 0.15 : 1); }
  }
  return b;
}

/** Leito de ambiente em laço contínuo. */
export function ambience(ctx: BaseAudioContext, kind: 'warehouse' | 'station' | 'city' | 'lab' | 'port'): AudioBuffer {
  const sr = ctx.sampleRate, len = 9, n = sr * len, x = Math.floor(sr * 1);
  const b = ctx.createBuffer(2, n, sr);
  const P = { warehouse: { hz: 260, w: 0.5, hum: 0.05, humHz: 60, gust: 0.35 }, station: { hz: 150, w: 0.7, hum: 0.09, humHz: 50, gust: 0.2 }, city: { hz: 420, w: 0.6, hum: 0, humHz: 0, gust: 0.6 }, lab: { hz: 520, w: 0.28, hum: 0.12, humHz: 100, gust: 0.05 }, port: { hz: 600, w: 0.6, hum: 0.02, humHz: 45, gust: 0.8 } }[kind];
  for (let c = 0; c < 2; c++) {
    const d = b.getChannelData(c), ns = new Noise(77 + c * 13), f = new SVF(), tmp = new Float32Array(n + x);
    for (let i = 0; i < n + x; i++) {
      const t = i / sr, g = 1 + P.gust * Math.sin(TAU * t / len * 2 + c) * Math.sin(TAU * t / len * 3 + 1);
      tmp[i] = f.run(ns.next(), P.hz * g, 0.9, sr, 'lp') * P.w * g + P.hum * (Math.sin(TAU * P.humHz * t) + 0.4 * Math.sin(TAU * P.humHz * 2 * t) + 0.2 * Math.sin(TAU * P.humHz * 3 * t));
    }
    for (let i = 0; i < n; i++) { const k = i < x ? i / x : 1; d[i] = tmp[i]! * k + (i < x ? tmp[n + i]! * (1 - k) : 0); }
  }
  return b;
}
