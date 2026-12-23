import type { Settings } from '../core/settings';
import type { P3 } from '../core/events';
import type { LevelEnv } from '../levels/types';
import { ambience, impulse, renderSounds, type SoundId } from './synth';

/** `ear` soa dentro da cabeça: não passa pelo abafador. */
type Bus = 'sfx' | 'ui' | 'ear';

/** Web Audio com barramentos separados. Só nasce depois de um gesto do usuário. */
export class AudioEngine {
  private ctx: AudioContext | null = null;
  private master!: GainNode;
  private sfx!: GainNode;
  private ui!: GainNode;
  private ear!: GainNode;
  private amb!: GainNode;
  private wet!: GainNode;
  private conv!: ConvolverNode;
  private duck!: BiquadFilterNode;
  private sounds = new Map<SoundId, AudioBuffer>();
  private bed: AudioBufferSourceNode | null = null;
  private readonly live = new Set<AudioBufferSourceNode>();
  private readonly lastAt = new Map<SoundId, number>();
  private distant = 0;

  constructor(private settings: Settings) {}
  get ready(): boolean { return this.ctx !== null; }

  /** Chamar dentro de clique ou tecla. */
  unlock(): void {
    if (this.ctx) { if (this.ctx.state === 'suspended' && !this.held) void this.ctx.resume(); return; }
    try {
      const c = new AudioContext({ latencyHint: 'interactive' });
      this.ctx = c;
      const g = (to: AudioNode): GainNode => { const n = c.createGain(); n.connect(to); return n; };
      const limiter = c.createDynamicsCompressor();
      limiter.threshold.value = -10; limiter.ratio.value = 8; limiter.attack.value = 0.002; limiter.release.value = 0.15;
      limiter.connect(c.destination);
      this.master = g(limiter);
      this.duck = c.createBiquadFilter(); this.duck.type = 'lowpass'; this.duck.frequency.value = 20000; this.duck.connect(this.master);
      this.sfx = g(this.duck); this.amb = g(this.duck); this.ui = g(this.master); this.ear = g(this.master);
      this.wet = g(this.duck); this.wet.gain.value = 0.35;
      this.conv = c.createConvolver(); this.conv.buffer = impulse(c, 1.2); this.conv.connect(this.wet);
      this.sounds = renderSounds(c);
      this.apply(this.settings);
    } catch { this.ctx = null; }
  }

  apply(s: Settings): void {
    this.settings = s;
    if (!this.ctx) return;
    const t = this.ctx.currentTime;
    this.master.gain.setTargetAtTime(s.volMaster, t, 0.02);
    this.sfx.gain.setTargetAtTime(s.volSfx, t, 0.02);
    this.ear.gain.setTargetAtTime(s.volSfx, t, 0.02);
    this.wet.gain.setTargetAtTime(s.volSfx * 0.35, t, 0.02);
    this.amb.gain.setTargetAtTime(s.volAmbience * 0.55, t, 0.02);
    this.ui.gain.setTargetAtTime(s.volUi, t, 0.02);
  }

  startLevel(env: LevelEnv): void {
    if (!this.ctx) return;
    this.stopAll();
    this.conv.buffer = impulse(this.ctx, env.reverb);
    const s = this.ctx.createBufferSource();
    s.buffer = ambience(this.ctx, env.ambience);
    s.loop = true;
    s.connect(this.amb);
    s.start();
    this.bed = s;
    this.distant = this.ctx.currentTime + 6;
  }

  play(id: SoundId, o: { bus?: Bus; gain?: number; rate?: number; at?: P3; wet?: number; minGap?: number } = {}): void {
    const c = this.ctx;
    const b = this.sounds.get(id);
    if (!c || !b || c.state !== 'running') return;
    const now = c.currentTime;
    if (now - (this.lastAt.get(id) ?? -1) < (o.minGap ?? 0.02) || this.live.size > 40) return;
    this.lastAt.set(id, now);
    const s = c.createBufferSource();
    s.buffer = b;
    s.playbackRate.value = o.rate ?? 1;
    const g = c.createGain();
    g.gain.value = o.gain ?? 1;
    s.connect(g);
    let out: AudioNode = g;
    if (o.at) {
      const p = c.createPanner();
      p.panningModel = 'HRTF'; p.distanceModel = 'inverse'; p.refDistance = 3; p.rolloffFactor = 1.1; p.maxDistance = 120;
      p.positionX.value = o.at.x; p.positionY.value = o.at.y; p.positionZ.value = o.at.z;
      g.connect(p);
      out = p;
    }
    out.connect(o.bus === 'ui' ? this.ui : o.bus === 'ear' ? this.ear : this.sfx);
    if (o.wet && !o.bus) { const w = c.createGain(); w.gain.value = o.wet; out.connect(w); w.connect(this.conv); }
    this.live.add(s);
    s.onended = () => { this.live.delete(s); s.disconnect(); g.disconnect(); };
    s.start();
  }

  listener(p: P3, fx: number, fy: number, fz: number, health: number, muffle = 0): void {
    const c = this.ctx;
    if (!c) return;
    const l = c.listener;
    if (l.positionX) {
      l.positionX.value = p.x; l.positionY.value = p.y; l.positionZ.value = p.z;
      l.forwardX.value = fx; l.forwardY.value = fy; l.forwardZ.value = fz; l.upX.value = 0; l.upY.value = 1; l.upZ.value = 0;
    } else { l.setPosition(p.x, p.y, p.z); l.setOrientation(fx, fy, fz, 0, 1, 0); }
    // Vida baixa e explosão perto abafam o som.
    this.duck.frequency.setTargetAtTime(Math.min(health < 0.25 ? 1100 : 20000, 20000 * 0.018 ** muffle), c.currentTime, 0.15);
    if (this.bed && c.currentTime > this.distant) {
      this.distant = c.currentTime + 9 + Math.random() * 16;
      const a = Math.random() * 6.28;
      this.play('clank', { gain: 0.35, rate: 0.6 + Math.random() * 0.6, wet: 1.2, at: { x: p.x + Math.cos(a) * 25, y: p.y + 3, z: p.z + Math.sin(a) * 25 } });
    }
  }

  private held = false;
  /** Pausa: congela tudo, inclusive caudas e ambiente. */
  hold(on: boolean): void { this.held = on; if (this.ctx) void (on ? this.ctx.suspend() : this.ctx.resume()); }

  stopAll(): void {
    this.bed?.stop(); this.bed?.disconnect(); this.bed = null;
    for (const s of this.live) { try { s.stop(); } catch { /* já terminou */ } }
    this.live.clear();
    if (this.ctx) this.duck.frequency.value = 20000;
    if (this.held) this.hold(false);
  }
}
