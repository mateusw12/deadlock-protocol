import type { GrenadeHand } from '../combat/grenades';
import type { Player } from './Player';

/** O que o balanço lê do jogador. */
export type Walker = Pick<Player, 'yaw' | 'grounded' | 'sprinting' | 'aim'> & { readonly vel: { readonly x: number; readonly z: number }; readonly hand?: Pick<GrenadeHand, 'phase' | 'how' | 't'> };
/** Fim de partida: a simulação para com a última velocidade ainda guardada no jogador. */
export const STILL: Walker = { vel: { x: 0, z: 0 }, yaw: 0, grounded: true, sprinting: false, aim: 0 };

/** Metros por passo, iguais aos do som de passo: o ponto baixo cai na pisada. */
const STRIDE = 1.9;
const STRIDE_RUN = 2.5;
/** Balanço na corrida (6,5 m/s), em metros para cada lado do centro; andando é proporcional. */
const FULL_SPEED = 6.5;
const BOB_UP = 0.011;
const BOB_SIDE = 0.008;
/** Rolagem ao andar de lado a 4,4 m/s, em radianos (0,6°), e até onde ela passa disso se empurrado. */
const LEAN = 0.0105;
const LEAN_SPEED = 4.4;
const LEAN_OVER = 1.3;
/** Afundamento por m/s de queda acima de `DIP_FROM`: o pulo comum chega a uns 5,5 m/s e tem de ser discreto. */
const DIP = 0.007;
const DIP_FROM = 3;
const DIP_MAX = 0.065;
/** Mola do pescoço, por segundo: fundo em 77 ms, de volta em uns 0,4 s. */
const SPRING = 13;
/** Suavização por segundo. A velocidade do jogador só muda a cada 1/60 s; direto dela, tremeria em monitor rápido. */
const EASE = 9;
const LEAN_EASE = 7;
/** Acerto com o som de passo: devagar o bastante para a fase nunca andar para trás. */
const SYNC = 4;
/** Quanto some mirando. */
const AIM_BOB = 0.92;
const AIM_LEAN = 0.7;
const AIM_DIP = 0.5;
/** Corpo no arremesso: recua e pende para o braço ao armar, avança e pende para o outro lado ao soltar. Metros e radianos. */
const HEAVE_PUSH = 0.045;
const HEAVE_DROP = 0.022;
const HEAVE_ROLL = 0.026;
/** Quanto do arremesso o corpo passa à frente, em segundos, e a parte que vale no curto. */
const HEAVE_TIME = 0.2;
const HEAVE_SHORT = 0.5;
/** O que sobra com efeitos reduzidos: quem sente enjoo depende disso. */
const SOFT = 0.15;
const SUB = 1 / 120;

/** Vida da câmera: passo, queda e inclinação. Só posição e rolagem, para a mira não sair do lugar. */
export class CameraMotion {
  /** Desvio do olho, em metros no mundo. */
  x = 0;
  y = 0;
  z = 0;
  /** Em radianos; negativo inclina para a direita. */
  roll = 0;
  /** Um passo a cada meia-volta. */
  private phase = 0;
  private fix = 0;
  private pace = 0;
  private bob = 0;
  private lean = 0;
  private dip = 0;
  private dipV = 0;
  /** -1 com o peso atrás, 1 com o corpo lançado à frente; `heaveTo` suaviza a chegada. */
  private heave = 0;
  private heaveTo = 0;

  clear(): void {
    this.x = this.y = this.z = this.roll = this.phase = this.fix = this.pace = this.bob = this.lean = this.dip = this.dipV = this.heave = this.heaveTo = 0;
  }

  /** Queda de `speed` m/s terminou no chão. */
  land(speed: number, aim: number): void {
    const depth = Math.min(DIP_MAX, Math.max(0, speed - DIP_FROM) * DIP) * (1 - aim * AIM_DIP);
    // Velocidade que leva a mola exatamente até `depth`; a maior vale, para quedas seguidas não somarem.
    this.dipV = Math.min(this.dipV, -depth * SPRING * Math.E);
  }

  /** O pé tocou o chão agora: puxa a fase para a pisada mais próxima. */
  step(): void {
    const over = this.phase % Math.PI;
    this.fix = over < Math.PI / 2 ? -over : Math.PI - over;
  }

  update(dt: number, p: Walker, reduce: boolean): void {
    if (dt <= 0) return;
    const s = Math.sin(p.yaw), c = Math.cos(p.yaw), speed = p.grounded ? Math.hypot(p.vel.x, p.vel.z) : 0;
    const bob = Math.min(1, speed / FULL_SPEED) * (1 - p.aim * AIM_BOB);
    const lean = Math.max(-LEAN_OVER, Math.min(LEAN_OVER, (c * p.vel.x - s * p.vel.z) / LEAN_SPEED)) * (1 - p.aim * AIM_LEAN);
    const n = Math.ceil(dt / SUB - 1e-6), h = dt / n, turn = Math.PI / (p.sprinting ? STRIDE_RUN : STRIDE);
    const ease = 1 - Math.exp(-EASE * h), tilt = 1 - Math.exp(-LEAN_EASE * h), sync = 1 - Math.exp(-SYNC * h);
    for (let i = 0; i < n; i++) {
      const was = this.pace, pull = this.fix * sync;
      this.pace += (speed - was) * ease;
      this.phase += (was + this.pace) / 2 * turn * h + pull;
      this.fix -= pull;
      this.bob += (bob - this.bob) * ease;
      this.lean += (lean - this.lean) * tilt;
    }
    this.phase %= Math.PI * 2;
    // Mola com amortecimento crítico na forma exata: dá o mesmo com qualquer passo e nunca diverge.
    const fade = Math.exp(-SPRING * dt), drive = (this.dipV + SPRING * this.dip) * dt;
    this.dip = (this.dip + drive) * fade;
    this.dipV = (this.dipV - SPRING * drive) * fade;

    const phase = p.hand?.phase ?? 'idle', goal = phase === 'pin' || phase === 'ready' ? -1 : phase === 'throw' && p.hand!.t < HEAVE_TIME ? 1.2 : 0;
    const rate = phase === 'throw' ? (goal ? 22 : 9) : 8;
    this.heaveTo += (goal * (p.hand?.how === 'short' ? HEAVE_SHORT : 1) - this.heaveTo) * (1 - Math.exp(-rate * dt));
    this.heave += (this.heaveTo - this.heave) * (1 - Math.exp(-rate * 1.5 * dt));

    const k = reduce ? SOFT : 1, side = Math.sin(this.phase) * BOB_SIDE * this.bob * k;
    const push = this.heave * HEAVE_PUSH * k;
    this.x = c * side - s * push;
    this.z = -s * side - c * push;
    this.y = (Math.max(-DIP_MAX, this.dip) - Math.cos(this.phase * 2) * BOB_UP * this.bob - Math.max(0, this.heave) * HEAVE_DROP) * k;
    this.roll = (this.heave * HEAVE_ROLL - this.lean * LEAN) * k;
  }
}
