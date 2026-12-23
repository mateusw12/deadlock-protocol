import { AdditiveBlending, Box3, BufferGeometry, Color, DoubleSide, EdgesGeometry, Float32BufferAttribute, Group, LineBasicMaterial, LineSegments, MathUtils, Mesh, MeshBasicMaterial, Object3D, PerspectiveCamera, RingGeometry, Scene, Vector3, type SkinnedMesh } from 'three';
import type { AssetManager } from '../assets/AssetManager';
import type { GameRenderer } from '../core/Renderer';
import type { GearId } from '../data/gear';
import type { GrenadeId } from '../data/grenades';
import type { UpgradeId } from '../data/upgrades';
import type { WeaponId } from '../data/weapons';

/** Osso em destaque na figura para cada melhoria. */
const SPOT: Record<UpgradeId, string> = { reserve: 'hips', armor: 'chest', mobility: 'foot_l', reload: 'hand_r', vitality: 'neck', stability: 'forearm_l' };
/** Para onde cada peça se afasta na vista explodida. */
const EXPLODE: Record<string, readonly [number, number, number]> = { mag: [0, -0.16, 0.02], bolt: [0, 0.09, 0.04], lens: [0, 0.07, 0], lever: [0, -0.12, 0], barrels: [0, 0, -0.18], pump: [0, -0.1, -0.04], pin: [-0.05, 0.02, 0] };

interface Plan { root: Group; parts: { o: Object3D; dir: Vector3 }[]; size: Vector3; spots: Map<string, Vector3>; /** Mostrada de frente, e não de perfil como as armas. */ front: boolean }

/** Planta técnica: o mesmo modelo 3D da partida desenhado em linhas. */
export class ShopView {
  private readonly scene = new Scene();
  private readonly camera = new PerspectiveCamera(22, 1, 0.1, 60);
  private readonly plans = new Map<string, Promise<Plan>>();
  private readonly pivot = new Group();
  private readonly ring: Mesh;
  private readonly bright = new LineBasicMaterial({ color: 0x9fe0d8, transparent: true, opacity: 0.85, toneMapped: false });
  private readonly faint = new LineBasicMaterial({ color: 0x4a9a96, transparent: true, opacity: 0.3, toneMapped: false });
  private readonly body = new MeshBasicMaterial({ color: 0x123c40, polygonOffset: true, polygonOffsetFactor: 1.5, polygonOffsetUnits: 1.5, toneMapped: false, side: DoubleSide });
  private current: Plan | null = null;
  private wanted = '';
  private open = 0;
  private time = 0;
  private spin = 0;
  private drag = 0;
  private focus: Vector3 | null = null;
  reduce = false;

  constructor(private readonly renderer: GameRenderer, private readonly assets: AssetManager) {
    this.scene.background = new Color(0x0a2226);
    this.scene.add(this.pivot);
    this.ring = new Mesh(new RingGeometry(0.075, 0.084, 40), new MeshBasicMaterial({ color: 0xe6b93c, transparent: true, depthTest: false, blending: AdditiveBlending, toneMapped: false }));
    this.ring.renderOrder = 5;
    this.ring.visible = false;
    this.scene.add(this.ring);
  }

  private plan(path: string, front: boolean): Promise<Plan> {
    const hit = this.plans.get(path);
    if (hit) return hit;
    const p = this.assets.model(path, true).then((src) => this.build(src, front));
    this.plans.set(path, p);
    return p;
  }

  private build(src: Object3D, front: boolean): Plan {
    const root = new Group();
    const parts: Plan['parts'] = [];
    const spots = new Map<string, Vector3>();
    src.updateMatrixWorld(true);
    src.traverse((o) => {
      if (Object.values(SPOT).includes(o.name)) spots.set(o.name, o.getWorldPosition(new Vector3()));
      const m = o as Mesh;
      if (!m.isMesh || /lod1/.test(m.name) || /lod1/.test(m.parent?.name ?? '')) return;
      const skinned = (m as SkinnedMesh).isSkinnedMesh === true;
      const g = new Group();
      const edges = (deg: number): BufferGeometry => new EdgesGeometry(m.geometry, deg);
      g.add(new Mesh(m.geometry, this.body), new LineSegments(edges(skinned ? 38 : 32), this.bright), new LineSegments(edges(skinned ? 14 : 12), this.faint));
      // Malha com esqueleto já está em espaço do mundo na pose de repouso.
      if (!skinned) m.matrixWorld.decompose(g.position, g.quaternion, g.scale);
      let name = m.name;
      for (let q: Object3D | null = m; q && !EXPLODE[name]; q = q.parent) name = q.name;
      const dir = EXPLODE[name];
      const holder = new Group();
      holder.add(g);
      root.add(holder);
      if (dir) parts.push({ o: holder, dir: new Vector3(...dir) });
    });
    const box = new Box3().setFromObject(root);
    const mid = box.getCenter(new Vector3()), size = box.getSize(new Vector3());
    for (const c of root.children) c.children[0]!.position.sub(mid);
    for (const s of spots.values()) s.sub(mid);
    return { root, parts, size, spots, front };
  }

  /** Eixo com marcas de medida embaixo da peça. */
  private ruler(len: number, y: number): LineSegments {
    const pts: number[] = [-len / 2, y, 0, len / 2, y, 0];
    const n = Math.max(2, Math.round(len / 0.05));
    for (let i = 0; i <= n; i++) { const x = -len / 2 + (len * i) / n; pts.push(x, y, 0, x, y + (i % 5 === 0 ? 0.022 : 0.01), 0); }
    const g = new BufferGeometry();
    g.setAttribute('position', new Float32BufferAttribute(pts, 3));
    return new LineSegments(g, this.faint);
  }

  async showWeapon(id: WeaponId): Promise<void> { await this.swap(`models/weapons/${id}.glb`, null); }
  async showGrenade(id: GrenadeId): Promise<void> { await this.swap(`models/grenades/${id}.glb`, null); }
  async showGear(id: GearId): Promise<void> { await this.swap(`models/gear/${id}.glb`, null, true); }
  async showUpgrade(id: UpgradeId): Promise<void> { await this.swap('models/enemies/scout.glb', SPOT[id], true); }

  private async swap(path: string, spot: string | null, front = false): Promise<void> {
    this.wanted = path;
    const p = await this.plan(path, front);
    if (this.wanted !== path) return;
    this.focus = spot ? (p.spots.get(spot) ?? null) : null;
    if (this.current === p) return;
    this.current = p;
    this.open = this.reduce ? 0 : 1;
    this.spin = 0;
    this.pivot.clear();
    this.pivot.add(p.root);
    if (!front) { const r = this.ruler(p.size.z, -p.size.y / 2 - 0.07); r.rotation.y = Math.PI / 2; this.pivot.add(r); }
  }

  rotate(px: number): void { this.drag += px * 0.006; }

  render(dt: number, insetLeft: number, insetRight: number, insetBottom: number): void {
    this.time += dt;
    const w = window.innerWidth, h = window.innerHeight, cam = this.camera, p = this.current;
    cam.aspect = w / h;
    // Centro óptico deslocado para o vão livre entre os painéis.
    const freeW = Math.max(200, w - insetLeft - insetRight), freeH = Math.max(160, h - insetBottom - 90);
    cam.setViewOffset(w, h, (insetRight - insetLeft) / 2, (insetBottom - 90) / 2, w, h);
    if (p) {
      this.open = MathUtils.damp(this.open, 0, 3.2, dt);
      for (const q of p.parts) q.o.position.copy(q.dir).multiplyScalar(this.open);
      this.spin = MathUtils.damp(this.spin, this.drag, 8, dt);
      const idle = this.reduce ? 0 : Math.sin(this.time * 0.35) * 0.22;
      this.pivot.rotation.set(p.front ? 0 : 0.1, (p.front ? Math.PI + 0.35 : Math.PI / 2 - 0.12) + idle + this.spin, 0);
      const wide = p.front ? p.size.x : Math.max(p.size.z, p.size.x), t = Math.tan(MathUtils.degToRad(cam.fov / 2));
      const d = Math.max((p.size.y * 1.12) / (2 * t * (freeH / h)), (wide * 1.12) / (2 * t * (w / h) * (freeW / w)));
      cam.position.set(0, 0, d + 0.2);
      cam.updateProjectionMatrix();
      this.ring.visible = this.focus !== null;
      if (this.focus) {
        this.pivot.updateMatrixWorld();
        this.ring.position.copy(this.focus).applyMatrix4(this.pivot.matrixWorld);
        this.ring.scale.setScalar(1.6 + (this.reduce ? 0 : Math.sin(this.time * 3) * 0.12));
      }
    }
    this.renderer.renderPlain(this.scene, cam);
  }
}
