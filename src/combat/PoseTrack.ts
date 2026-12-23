/** Instante, em segundos desde o começo da trilha, e os valores da pose nele. */
export interface PoseKey { readonly t: number; readonly pose: readonly number[] }

/** Pose que percorre quadros-chave em curva suave; cada trilha nova começa de onde a pose está. */
export class PoseTrack {
  readonly at: number[];
  private from: number[];
  private keys: readonly PoseKey[] = [];
  private t = 0;

  constructor(private readonly rest: readonly number[]) { this.at = [...rest]; this.from = [...rest]; }

  reset(): void { this.keys = []; this.rest.forEach((x, i) => { this.at[i] = x; }); }

  /** Repetir a trilha em curso não a reinicia. `t` entra com ela já andada. */
  play(keys: readonly PoseKey[], t = 0): void {
    if (keys === this.keys) return;
    this.from = [...this.at];
    this.keys = keys;
    this.t = t;
  }

  update(dt: number): void {
    const { keys } = this, n = keys.length;
    if (!n) return;
    this.t += dt;
    const k = keys.findIndex((x) => x.t > this.t);
    if (k < 0) { keys[n - 1]!.pose.forEach((x, i) => { this.at[i] = x; }); return; }
    // Hermite: a velocidade em cada quadro-chave vem dos vizinhos; nas pontas é zero.
    const time = (i: number): number => (i < 0 ? 0 : keys[i]!.t), value = (i: number, c: number): number => (i < 0 ? this.from[c]! : keys[i]!.pose[c]!);
    const slope = (i: number, c: number): number => (i < 0 || i === n - 1 ? 0 : (value(i + 1, c) - value(i - 1, c)) / (time(i + 1) - time(i - 1)));
    const span = time(k) - time(k - 1), u = (this.t - time(k - 1)) / span, u2 = u * u, u3 = u2 * u;
    for (let c = 0; c < this.at.length; c++) {
      this.at[c] = (2 * u3 - 3 * u2 + 1) * value(k - 1, c) + (u3 - 2 * u2 + u) * span * slope(k - 1, c) + (3 * u2 - 2 * u3) * value(k, c) + (u3 - u2) * span * slope(k, c);
    }
  }
}
