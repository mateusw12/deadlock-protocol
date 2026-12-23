import { dazeLevel, dazeSeconds } from '../combat/shock';
import type { P3 } from '../core/events';

const TAU = Math.PI * 2;
/** Mola do pescoço: volta em meio segundo, passando um pouco do ponto. */
const SPRING = 62;
const DAMP = 9.5;
/** Quanto sobra de cada coisa com efeitos reduzidos: o balanço é o que mais enjoa. */
const SOFT = { sway: 0.12, kick: 0.2, haze: 0.45, blur: 0 };

/** Atordoamento do jogador: tranco, balanço e vista turva. Só contas, sem DOM; quem desenha lê os campos. */
export class Daze {
  /** Desvio da vista, em radianos. */
  pitch = 0;
  yaw = 0;
  roll = 0;
  /** 0–1 para a imagem (bordas escuras e cor lavada), o embaçado e o ouvido. */
  haze = 0;
  blur = 0;
  muffle = 0;
  private t = 0;
  private clock = 0;
  private strength = 0;
  /** Balanço entra em um instante, para não saltar. */
  private sway = 0;
  private readonly kick = { p: 0, y: 0, r: 0 };
  private readonly rate = { p: 0, y: 0, r: 0 };
  private moving = false;

  get active(): boolean { return this.moving; }

  /** `from` é o centro da explosão, visto de `eye` com a cabeça em `yaw`. */
  hit(strength: number, from: P3, eye: P3, yaw: number): void {
    if (dazeSeconds(strength) <= 0) return;
    this.moving = true;
    // A cabeça vai para o lado oposto: explosão na frente joga para trás; à direita, para a esquerda.
    const dx = from.x - eye.x, dz = from.z - eye.z, l = Math.max(0.5, Math.hypot(dx, dz)), s = Math.sin(yaw), c = Math.cos(yaw);
    const ahead = (-s * dx - c * dz) / l, side = (c * dx - s * dz) / l;
    this.rate.p += ahead * strength * 2.4; this.rate.y += side * strength * 1.5; this.rate.r += side * strength * 2.6;
    // Explosão mais fraca não encurta o atordoamento em andamento.
    if (dazeSeconds(this.strength) - this.t > dazeSeconds(strength)) return;
    this.strength = strength; this.t = 0;
  }

  clear(): void {
    this.t = this.strength = this.sway = this.pitch = this.yaw = this.roll = this.haze = this.blur = this.muffle = 0;
    for (const o of [this.kick, this.rate]) o.p = o.y = o.r = 0;
    this.moving = false;
  }

  /** Dá o passo com o balanço somado à mira, para a bala ir aonde a tela aponta. Se o passo virar o jogador, como ao renascer, vale a mira nova. */
  through(aim: { yaw: number; pitch: number }, step: () => void): void {
    const { yaw, pitch } = aim, y = yaw + this.yaw, p = pitch + this.pitch;
    aim.yaw = y; aim.pitch = p;
    step();
    if (aim.yaw === y) aim.yaw = yaw;
    if (aim.pitch === p) aim.pitch = pitch;
  }

  update(dt: number, reduce: boolean): void {
    if (!this.moving || dt <= 0) return;
    this.t += dt; this.clock += dt;
    const level = dazeLevel(this.t, this.strength), { kick, rate } = this;
    for (let left = dt; left > 0; left -= 1 / 120) {
      const h = Math.min(left, 1 / 120);
      for (const a of ['p', 'y', 'r'] as const) { rate[a] += (-SPRING * kick[a] - DAMP * rate[a]) * h; kick[a] += rate[a] * h; }
    }
    this.sway += (level - this.sway) * (1 - Math.exp(-dt * 6));
    if (level === 0 && this.sway < 1e-3 && Math.abs(kick.p) + Math.abs(kick.y) + Math.abs(kick.r) + Math.abs(rate.p) + Math.abs(rate.y) + Math.abs(rate.r) < 2e-3) { this.clear(); return; }
    // Períodos que não casam entre si: o balanço nunca se repete igual.
    const w = this.sway * (reduce ? SOFT.sway : 1), k = reduce ? SOFT.kick : 1, wave = (hz: number, ph: number): number => Math.sin(TAU * hz * this.clock + ph);
    this.pitch = kick.p * k + w * 0.03 * (wave(0.47, 1) + 0.6 * wave(0.81, 4));
    this.yaw = kick.y * k + w * 0.04 * (wave(0.37, 0) + 0.6 * wave(0.67, 2));
    this.roll = kick.r * k + w * 0.085 * (wave(0.29, 3) + 0.5 * wave(0.61, 5));
    this.haze = level * (reduce ? SOFT.haze : 1);
    this.blur = level * (reduce ? SOFT.blur : 1);
    this.muffle = Math.min(1, level * 1.3);
  }
}
