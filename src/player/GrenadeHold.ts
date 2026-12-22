import { Group, MathUtils, Vector3, type Euler, type Object3D } from 'three';
import { PIN_TIME, RELEASE_TIME, type GrenadeHand } from '../combat/grenades';
import type { GrenadeId } from '../data/grenades';

/** Posição (direita, cima, trás) e rotação (x, y, z) do conjunto em relação ao quadril. */
type Pose = readonly [number, number, number, number, number, number];
const HIP = [0.1, -0.15, -0.4] as const;
const REST: Pose = [0, 0, 0, 0.12, 0.25, -0.1];
const PULL: Pose = [-0.05, 0.035, 0.02, 0.15, 0.35, 0.12];
const COCK: Record<GrenadeHand['how'], Pose> = { long: [0.08, 0.1, 0.08, 0.75, 0.05, -0.3], short: [0.02, 0.01, 0.02, -0.35, 0.2, -0.05] };
const SWING: Record<GrenadeHand['how'], Pose> = { long: [-0.07, 0.05, -0.17, -0.4, 0.25, 0], short: [-0.04, 0.07, -0.16, 0.6, 0.15, 0.05] };
const AWAY: Pose = [-0.06, -0.34, 0, -0.55, 0.2, 0];

interface Model { root: Object3D; pin: Object3D | undefined; rest: Vector3 }

/** Granada em primeira pessoa: segurar, puxar o pino, armar o braço e soltar. */
export class GrenadeHold {
  private readonly models = new Map<GrenadeId, Model>();
  private id: GrenadeId | null = null;
  private readonly at: [number, number, number, number, number, number] = [...REST];
  /** Pino puxado e mão aberta, de 0 a 1, para `HandRig`. */
  private readonly frame = { pull: 0, open: 0 };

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
    REST.forEach((x, i) => { this.at[i] = x; });
    for (const [k, m] of this.models) m.root.visible = k === id;
  }

  /** Soma a pose a `v` e `e`, que chegam com o balanço da arma no quadril `hip`. */
  pose(dt: number, { phase, how, t }: GrenadeHand, hip: readonly [number, number, number], v: Vector3, e: Euler): { pull: number; open: number } {
    const out = phase === 'throw' && t >= RELEASE_TIME, fast = phase === 'throw' && t < RELEASE_TIME + 0.05;
    let want = REST;
    if (phase === 'pin') want = t < PIN_TIME * 0.7 ? PULL : COCK[how];
    else if (phase === 'ready') want = COCK[how];
    else if (phase === 'throw') want = fast ? SWING[how] : AWAY;
    const rate = phase === 'throw' ? (fast ? 26 : 12) : 15;
    for (let i = 0; i < 6; i++) this.at[i] = MathUtils.damp(this.at[i]!, want[i]!, rate, dt);
    v.x += HIP[0] - hip[0] + this.at[0]; v.y += HIP[1] - hip[1] + this.at[1]; v.z += HIP[2] - hip[2] + this.at[2];
    e.x += this.at[3]; e.y += this.at[4]; e.z += this.at[5];
    this.frame.pull = phase === 'idle' ? 0 : phase === 'pin' ? Math.min(1, t / PIN_TIME) : 1;
    this.frame.open = MathUtils.damp(this.frame.open, out ? 1 : 0, 30, dt);
    const m = this.id && this.models.get(this.id);
    if (m) m.root.visible = !out;
    return this.frame;
  }

  /** O pino segue a mão esquerda e sai de quadro com ela; com o braço armado, ela não volta a aparecer. */
  pin(offset: Vector3, left: Object3D | undefined): void {
    if (left) left.visible = this.frame.pull < 1;
    const m = this.id && this.models.get(this.id);
    if (!m?.pin) return;
    m.pin.position.copy(m.rest).add(offset);
    m.pin.visible = this.frame.pull < 1;
  }
}
