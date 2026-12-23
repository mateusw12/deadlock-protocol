import type { ThrowKind } from '../combat/grenades';
import type { PoseKey } from '../combat/PoseTrack';

/**
 * Arremesso visto de fora. Mão direita em relação ao ombro direito e esquerda ao esquerdo (direita, cima, trás), giro da
 * granada, e o corpo: tronco para a esquerda, inclinação à frente, peso à frente em metros e passo do pé esquerdo, de 0 a 1.
 */
export const THROW_REST = [-0.05, -0.28, -0.33, 0.12, -0.3, -0.33, 0, 0, 0, 0, 0] as const;

/** Tira o pino diante do peito e leva o braço para trás; termina dentro do preparo dos bots. */
export const WIND: Record<ThrowKind, readonly PoseKey[]> = {
  long: [
    { t: 0.12, pose: [-0.03, -0.22, -0.32, 0.08, -0.24, -0.32, 0.1, 0.06, 0.06, 0, 0] },
    { t: 0.38, pose: [0.2, 0.16, 0.22, -0.02, 0.04, -0.48, 1.5, -0.6, -0.2, -0.09, 0] },
  ],
  short: [
    { t: 0.12, pose: [-0.03, -0.26, -0.32, 0.08, -0.28, -0.32, 0.1, 0.06, 0.08, 0, 0] },
    { t: 0.38, pose: [0.12, -0.42, 0.26, 0, -0.14, -0.44, -0.9, -0.42, 0.24, -0.05, 0] },
  ],
};
/** O tronco puxa, o braço chicoteia, a granada sai em `RELEASE_TIME` e o movimento se completa cruzando o corpo. */
export const HURL: Record<ThrowKind, readonly PoseKey[]> = {
  long: [
    { t: 0.06, pose: [0.16, 0.36, 0.02, -0.08, -0.12, -0.36, 1.1, -0.05, 0.05, 0.03, 0.6] },
    { t: 0.12, pose: [0.02, 0.24, -0.42, -0.12, -0.3, -0.16, 0.2, 0.4, 0.26, 0.1, 1] },
    { t: 0.24, pose: [-0.2, -0.22, -0.4, -0.14, -0.4, 0.08, -0.9, 0.72, 0.42, 0.14, 1] },
    { t: 0.4, pose: [-0.26, -0.42, -0.22, -0.12, -0.42, 0.04, -1.1, 0.6, 0.34, 0.12, 1] },
    { t: 0.8, pose: THROW_REST },
  ],
  short: [
    { t: 0.06, pose: [0.08, -0.52, 0.02, -0.06, -0.26, -0.32, -0.5, -0.15, 0.26, 0, 0.6] },
    { t: 0.12, pose: [0.02, -0.26, -0.42, -0.1, -0.36, -0.14, 0.2, 0.2, 0.2, 0.06, 1] },
    { t: 0.24, pose: [-0.04, 0.1, -0.46, -0.12, -0.4, 0.04, 0.9, 0.38, 0.08, 0.08, 1] },
    { t: 0.4, pose: [-0.06, -0.12, -0.4, -0.08, -0.4, -0.04, 0.5, 0.26, 0.08, 0.06, 1] },
    { t: 0.8, pose: THROW_REST },
  ],
};
