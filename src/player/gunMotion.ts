import { MathUtils } from 'three';

/** Contas do movimento da arma, por quadro desenhado: dão o mesmo em qualquer taxa. Só números, sem DOM. */

/** Limite do giro que a arma sente, em rad/s. */
const MAX_TURN = 6;
/** Giro medido numa janela de 1/60 s: em monitor rápido há quadro sem evento do mouse e quadro com dois. */
const WINDOW = 60;

/** A arma fica para trás no giro. Recebe os ângulos do jogador, sem recuo nem tremor da câmera. */
export class TurnSway {
  x = 0;
  y = 0;
  private yaw = 0;
  private pitch = 0;
  private rateX = 0;
  private rateY = 0;
  private jump = true;

  /** O próximo ângulo é adotado sem contar como giro (renascer, trocar de arma). */
  rebase(): void { this.jump = true; }

  update(dt: number, yaw: number, pitch: number): void {
    if (dt > 0 && !this.jump) {
      const d = yaw - this.yaw, k = Math.min(1, dt * WINDOW);
      this.rateX += (Math.atan2(Math.sin(d), Math.cos(d)) / dt - this.rateX) * k;
      this.rateY += ((pitch - this.pitch) / dt - this.rateY) * k;
      this.x = MathUtils.damp(this.x, MathUtils.clamp(this.rateX, -MAX_TURN, MAX_TURN), 10, dt);
      this.y = MathUtils.damp(this.y, MathUtils.clamp(this.rateY, -MAX_TURN, MAX_TURN), 10, dt);
    }
    this.jump = false;
    this.yaw = yaw; this.pitch = pitch;
  }
}

/** Mola do recuo ajustada em passos de 1/60 s: `(x, v)` do passo seguinte é esta matriz vezes o atual. */
const H = 1 / 60, STIFF = 190, DRAG = 19;
const XX = 1 - STIFF * H * H, XV = H * (1 - DRAG * H), VX = -STIFF * H, VV = 1 - DRAG * H;
const SHRINK = Math.sqrt(XX * VV - XV * VX), COS = (XX + VV) / 2 / SHRINK, SIN = Math.sqrt(1 - COS * COS), ANGLE = Math.acos(COS);

export class RecoilSpring {
  x = 0;
  v = 0;

  /** Potência fracionária da matriz: a 60 Hz é o passo de sempre, e as outras taxas caem na mesma curva sem divergir. */
  update(dt: number): void {
    const n = dt / H, r = SHRINK ** n, b = r * Math.sin(n * ANGLE) / SIN, a = r * Math.cos(n * ANGLE) - b * COS, c = b / SHRINK, { x, v } = this;
    this.x = (a + c * XX) * x + c * XV * v;
    this.v = c * VX * x + (a + c * VV) * v;
  }
}
