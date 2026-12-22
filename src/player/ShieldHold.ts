import { AdditiveBlending, CanvasTexture, Euler, Group, MathUtils, Matrix4, Mesh, MeshBasicMaterial, PlaneGeometry, Quaternion, Vector3, type Object3D } from 'three';

/** Posição (direita, cima, trás) e rotação do escudo na câmera. */
type Pose = readonly [number, number, number, number, number, number];
const UP: Pose = [-0.02, -0.47, -0.36, 0, 0, 0];
const DOWN: Pose = [-0.4, -0.62, -0.32, -0.12, 0.62, 0.1];
const AWAY: Pose = [-0.55, -1.15, -0.2, -0.5, 0.9, 0.2];
/** Metade da placa e altura do centro dela acima do cabo, em metros. */
const HALF = { w: 0.3, h: 0.625, y: 0.04 };
/** Visor em volta do ponto `window` do modelo. */
const WINDOW = { w: 0.2, h: 0.105 };
const MARKS = 14;
const SPARKS = 36;
const GRAVITY = 5;

interface Spark { o: Mesh; v: Vector3; t: number; life: number }

const v = new Vector3(), e = new Euler(0, 0, 0, 'YXZ'), q = new Quaternion(), one = new Vector3(1, 1, 1);

/** Escudo na mão esquerda em primeira pessoa: levantar, abaixar, tranco do tiro, faíscas e trincas no visor. */
export class ShieldHold {
  private readonly root = new Group();
  /** Espaço do escudo no espaço da câmera. */
  readonly matrix = new Matrix4();
  private readonly at: number[] = [...AWAY];
  private readonly marks: Mesh[] = [];
  private markI = 0;
  private readonly sparks: Spark[] = [];
  private sparkI = 0;
  private readonly window = new Vector3(0, 0.455, -0.062);
  private push = 0;
  private pushV = 0;
  private twist = 0;
  private tilt = 0;

  constructor(model: Object3D, parent: Object3D) {
    this.root.add(model);
    const w = model.getObjectByName('window');
    if (w) this.window.copy(w.position);
    const crack = new MeshBasicMaterial({ map: crackTexture(), transparent: true, depthWrite: false, color: 0xdfe8ea, opacity: 0.8 });
    for (let i = 0; i < MARKS; i++) {
      const m = new Mesh(new PlaneGeometry(0.085, 0.085), crack);
      m.visible = false; m.renderOrder = 3; m.frustumCulled = false;
      this.marks.push(m); this.root.add(m);
    }
    const hot = new MeshBasicMaterial({ transparent: true, blending: AdditiveBlending, depthWrite: false, color: 0xffc27a });
    const streak = new PlaneGeometry(0.0022, 0.03);
    for (let i = 0; i < SPARKS; i++) {
      const o = new Mesh(streak, hot);
      o.visible = false; o.renderOrder = 4; o.frustumCulled = false;
      this.sparks.push({ o, v: new Vector3(), t: 0, life: 1 }); parent.add(o);
    }
    parent.add(this.root);
  }

  /** Tiro no ponto (u, v) da placa, de -1 a 1, com o escudo levantado. */
  hit(u: number, vert: number, reduce: boolean): void {
    this.pushV += 1.5; this.twist += u * 0.07; this.tilt += vert * 0.05;
    const x = u * HALF.w, y = HALF.y + vert * HALF.h;
    if (Math.abs(x - this.window.x) < WINDOW.w && Math.abs(y - this.window.y) < WINDOW.h) {
      const m = this.marks[this.markI]!;
      this.markI = (this.markI + 1) % MARKS;
      // A placa é curva: as bordas chegam mais perto de quem carrega.
      m.position.set(x, y, this.window.z + 0.53 * x * x + 0.004);
      m.rotation.z = Math.random() * 6.28; m.scale.setScalar(0.7 + Math.random() * 0.7); m.visible = true;
    }
    // Nascem na face de fora; de dentro aparecem pelo visor e pelas bordas.
    for (let i = 0; i < (reduce ? 6 : 16); i++) {
      const s = this.sparks[this.sparkI]!;
      this.sparkI = (this.sparkI + 1) % SPARKS;
      s.o.position.set(x, y, -0.085).applyMatrix4(this.matrix);
      const a = Math.random() * 6.28, k = 0.7 + Math.random() * 2.2;
      s.v.set(Math.cos(a) * k, Math.sin(a) * k + 0.5, -Math.random() * 1.2);
      s.t = 0; s.life = 0.1 + Math.random() * 0.22; s.o.visible = true;
    }
  }

  /** `guard` 0 a 1 vem da simulação; `away` esconde o escudo ao trocar ou arremessar. */
  update(dt: number, guard: number, away: boolean, sway: { x: number; y: number }, bob: number, sprint: number): void {
    const h = Math.min(dt, 1 / 30), k = guard * guard * (3 - 2 * guard);
    this.pushV += (-260 * this.push - 22 * this.pushV) * h;
    this.push += this.pushV * h;
    this.twist = MathUtils.damp(this.twist, 0, 11, dt);
    this.tilt = MathUtils.damp(this.tilt, 0, 11, dt);
    for (let i = 0; i < 6; i++) {
      const want = away ? AWAY[i]! : DOWN[i]! + (UP[i]! - DOWN[i]!) * k;
      // Levantado, segue a simulação sem atraso: o que se vê é o que protege.
      this.at[i] = MathUtils.damp(this.at[i]!, want, guard > 0 && !away ? 40 : 14, dt);
    }
    const a = this.at, loose = 1 - k * 0.6;
    v.set(a[0]! + sway.x * 0.004 * loose - sprint * 0.05, a[1]! + bob * loose - sway.y * 0.003 * loose - sprint * 0.06, a[2]! + this.push * 0.07);
    e.set(a[3]! + this.tilt, a[4]! + sway.x * 0.012 * loose + this.twist, a[5]! + bob * 0.6);
    this.matrix.compose(v, q.setFromEuler(e), one);
    this.root.position.copy(v); this.root.quaternion.copy(q);
    for (const s of this.sparks) {
      if (!s.o.visible) continue;
      s.t += dt;
      if (s.t >= s.life) { s.o.visible = false; continue; }
      s.v.y -= GRAVITY * dt;
      s.o.position.addScaledVector(s.v, dt);
      s.o.rotation.z = Math.atan2(s.v.y, s.v.x) - Math.PI / 2;
      s.o.scale.set(1 - s.t / s.life, 0.5 + s.v.length() * 0.5, 1);
    }
  }

  dispose(): void {
    const m = this.marks[0]!.material as MeshBasicMaterial;
    m.map?.dispose(); m.dispose(); (this.sparks[0]!.o.material as MeshBasicMaterial).dispose(); this.sparks[0]!.o.geometry.dispose();
    for (const x of this.marks) x.geometry.dispose();
  }
}

/** Trinca em estrela com o miolo esbranquiçado. */
function crackTexture(): CanvasTexture {
  const c = document.createElement('canvas');
  c.width = c.height = 128;
  const x = c.getContext('2d')!;
  const g = x.createRadialGradient(64, 64, 0, 64, 64, 26);
  g.addColorStop(0, 'rgba(255,255,255,.95)'); g.addColorStop(0.35, 'rgba(255,255,255,.6)'); g.addColorStop(1, 'rgba(255,255,255,0)');
  x.fillStyle = g; x.fillRect(0, 0, 128, 128);
  x.strokeStyle = 'rgba(255,255,255,.75)';
  for (let i = 0; i < 11; i++) {
    let a = (i / 11) * 6.28 + Math.sin(i * 7.3) * 0.25, px = 64, py = 64;
    const len = 30 + Math.abs(Math.sin(i * 3.7)) * 30;
    x.lineWidth = 1.6; x.beginPath(); x.moveTo(px, py);
    for (let r = 0; r < len; r += 9) { a += Math.sin(i * 11 + r) * 0.22; px += Math.cos(a) * 9; py += Math.sin(a) * 9; x.lineTo(px, py); }
    x.stroke();
  }
  for (const r of [18, 31]) { x.lineWidth = 0.9; x.beginPath(); for (let i = 0; i <= 11; i++) { const a = (i / 11) * 6.28, k = r + Math.sin(i * 5.1) * 4; x.lineTo(64 + Math.cos(a) * k, 64 + Math.sin(a) * k); } x.stroke(); }
  return new CanvasTexture(c);
}
