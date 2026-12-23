import { Group, MathUtils, Vector3, type Euler, type Object3D } from 'three';
import { PIN_TIME, RELEASE_TIME, type GrenadeHand, type ThrowKind } from '../combat/grenades';
import { PoseTrack, type PoseKey } from '../combat/PoseTrack';
import type { GrenadeId } from '../data/grenades';

/**
 * Posição (direita, cima, trás) e rotação (x, y, z) do conjunto em relação ao quadril; por último, o desvio da mão esquerda
 * livre em relação à guarda da faca.
 */
const HIP = [0.1, -0.15, -0.4] as const;
/** Desvio que deixa a mão esquerda fora do quadro. */
const HIDDEN = -0.34;
const REST = [0, 0, 0, 0.12, 0.25, -0.1, 0, HIDDEN, 0.1] as const;
/** Junta as mãos, dá o tranco que tira o pino e leva o braço para trás, com a outra mão apontando. */
const WIND: Record<ThrowKind, readonly PoseKey[]> = {
  long: [
    { t: 0.08, pose: [-0.05, 0.04, 0.02, 0.15, 0.35, 0.12, 0, HIDDEN, 0.1] },
    { t: 0.18, pose: [-0.02, 0.03, 0.05, 0.25, 0.3, -0.1, 0, HIDDEN, 0.1] },
    { t: 0.28, pose: [0.07, 0.09, 0.09, 0.7, 0.12, -0.25, 0.02, HIDDEN, 0.02] },
    { t: 0.42, pose: [0.13, 0.13, 0.1, 1, 0, -0.35, 0.02, 0.06, -0.06] },
  ],
  short: [
    { t: 0.08, pose: [-0.05, 0.03, 0.02, 0.15, 0.35, 0.12, 0, HIDDEN, 0.1] },
    { t: 0.18, pose: [-0.02, 0.02, 0.05, 0.2, 0.3, -0.05, 0, HIDDEN, 0.1] },
    { t: 0.28, pose: [0.03, 0.01, 0.07, -0.05, 0.2, -0.1, 0.02, HIDDEN, 0.04] },
    { t: 0.42, pose: [0.06, 0.01, 0.08, -0.25, 0.1, -0.14, 0.02, 0.03, -0.03] },
  ],
};
/** Por cima do ombro (ou por baixo, no curto): a granada sai em `RELEASE_TIME` e o braço completa o arco cruzando o corpo. */
const HURL: Record<ThrowKind, readonly PoseKey[]> = {
  long: [
    { t: 0.06, pose: [0.08, 0.2, -0.04, 0.85, 0.05, -0.2, 0.02, -0.08, 0.02] },
    { t: 0.12, pose: [-0.01, 0.15, -0.2, 0.15, 0.15, -0.05, -0.02, -0.2, 0.08] },
    { t: 0.21, pose: [-0.12, 0, -0.24, -0.5, 0.3, 0.15, -0.04, HIDDEN, 0.12] },
    { t: 0.32, pose: [-0.24, -0.2, -0.12, -0.9, 0.45, 0.3, 0, HIDDEN, 0.1] },
    { t: 0.44, pose: [-0.24, -0.42, 0, -1, 0.4, 0.3, 0, HIDDEN, 0.1] },
  ],
  short: [
    { t: 0.06, pose: [0.04, -0.07, 0, -0.35, 0.12, -0.08, 0.02, -0.12, 0.04] },
    { t: 0.12, pose: [-0.02, 0.02, -0.18, 0.3, 0.15, 0, 0, -0.22, 0.08] },
    { t: 0.21, pose: [-0.05, 0.13, -0.2, 0.85, 0.15, 0.05, 0, HIDDEN, 0.1] },
    { t: 0.32, pose: [-0.06, 0, -0.1, 0.5, 0.2, 0.05, 0, HIDDEN, 0.1] },
    { t: 0.44, pose: [-0.06, -0.4, 0, -0.2, 0.2, 0, 0, HIDDEN, 0.1] },
  ],
};

interface Model { root: Object3D; pin: Object3D | undefined; rest: Vector3 }

/** Granada em primeira pessoa: segurar, puxar o pino, armar o braço e soltar. */
export class GrenadeHold {
  private readonly models = new Map<GrenadeId, Model>();
  private id: GrenadeId | null = null;
  private readonly track = new PoseTrack(REST);
  private readonly free = new Vector3();
  /** Pino puxado e mão aberta, de 0 a 1, e a mão esquerda livre, para `HandRig`. */
  private readonly frame: { pull: number; open: number; free: Vector3 | null } = { pull: 0, open: 0, free: null };

  get active(): boolean { return this.id !== null; }

  add(id: GrenadeId, model: Object3D, parent: Object3D): void {
    const root = new Group(), pin = model.getObjectByName('pin');
    root.add(model);
    root.visible = false;
    parent.add(root);
    this.models.set(id, { root, pin, rest: pin?.position.clone() ?? new Vector3() });
  }
  show(id: GrenadeId | null): void {
    this.id = id;
    this.frame.pull = this.frame.open = 0;
    this.frame.free = null;
    this.track.reset();
    for (const [k, m] of this.models) m.root.visible = k === id;
  }

  /** Soma a pose a `v` e `e`, que chegam com o balanço da arma no quadril `hip`. */
  pose(dt: number, { phase, how, t }: GrenadeHand, hip: readonly [number, number, number], v: Vector3, e: Euler): { pull: number; open: number; free: Vector3 | null } {
    const out = phase === 'throw' && t >= RELEASE_TIME;
    if (phase === 'throw') this.track.play(HURL[how]); else if (phase !== 'idle') this.track.play(WIND[how]);
    this.track.update(dt);
    const [x, y, z, rx, ry, rz, fx, fy, fz] = this.track.at as [number, number, number, number, number, number, number, number, number];
    v.x += HIP[0] - hip[0] + x; v.y += HIP[1] - hip[1] + y; v.z += HIP[2] - hip[2] + z;
    e.x += rx; e.y += ry; e.z += rz;
    // Some com o pino um pouco antes do fim da etapa, para voltar apontando.
    this.frame.pull = phase === 'idle' ? 0 : phase === 'pin' ? Math.min(1, t / (PIN_TIME * 0.85)) : 1;
    this.frame.free = this.frame.pull < 1 ? null : this.free.set(fx, fy, fz);
    this.frame.open = MathUtils.damp(this.frame.open, out ? 1 : 0, 30, dt);
    const m = this.id && this.models.get(this.id);
    if (m) m.root.visible = !out;
    return this.frame;
  }

  /** O pino segue a mão esquerda e sai de quadro com ela. */
  pin(offset: Vector3, left: Object3D | undefined): void {
    if (left) left.visible = this.frame.pull < 1 || this.free.y > HIDDEN + 0.01;
    const m = this.id && this.models.get(this.id);
    if (!m?.pin) return;
    m.pin.position.copy(m.rest).add(offset);
    m.pin.visible = this.frame.pull < 1;
  }
}
