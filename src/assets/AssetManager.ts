import { BoxGeometry, Cache, DataTexture, EquirectangularReflectionMapping, FileLoader, Group, Mesh, MeshStandardMaterial, NoColorSpace, RepeatWrapping, SRGBColorSpace, TextureLoader, type BufferGeometry, type Material, type Object3D, type Texture } from 'three';
import { GLTFLoader } from 'three/examples/jsm/loaders/GLTFLoader.js';
import { HDRLoader } from 'three/examples/jsm/loaders/HDRLoader.js';

const BASE = `${import.meta.env.BASE_URL}assets/`;

export function disposeTree(root: Object3D): void {
  root.traverse((o) => {
    const m = o as Mesh;
    if (!m.isMesh) return;
    (m.geometry as BufferGeometry).dispose();
    for (const mat of Array.isArray(m.material) ? m.material : [m.material]) disposeMaterial(mat);
  });
}
export function disposeMaterial(mat: Material): void {
  for (const v of Object.values(mat)) if (v && typeof v === 'object' && (v as Texture).isTexture) (v as Texture).dispose();
  mat.dispose();
}

/** Carrega e guarda recursos por escopo: 'core' fica, 'level' é descartado ao trocar de fase. */
export class AssetManager {
  private readonly tex = new TextureLoader();
  private readonly gltf = new GLTFLoader();
  private readonly hdr = new HDRLoader();
  private readonly models = new Map<string, Promise<Group>>();
  private readonly textures = new Map<string, Promise<Texture>>();
  private readonly levelKeys = new Set<string>();
  /** Arquivos que faltaram e foram trocados por substitutos. */
  readonly missing = new Set<string>();
  private pending = 0;
  private done = 0;
  onProgress: ((ratio: number) => void) | null = null;
  anisotropy = 4;

  constructor() { Cache.enabled = false; }

  resetProgress(): void { this.pending = 0; this.done = 0; }
  private track<T>(p: Promise<T>): Promise<T> {
    this.pending++;
    const end = (): void => { this.done++; this.onProgress?.(this.done / this.pending); };
    void p.then(end, end);
    return p;
  }

  texture(path: string, o: { srgb?: boolean; repeat?: boolean; core?: boolean } = {}): Promise<Texture> {
    const hit = this.textures.get(path);
    if (hit) return hit;
    const p = this.track(this.tex.loadAsync(BASE + path).catch(() => { this.missing.add(path); return placeholder(path); })).then((t) => {
      t.colorSpace = o.srgb ? SRGBColorSpace : NoColorSpace;
      if (o.repeat !== false) { t.wrapS = t.wrapT = RepeatWrapping; }
      t.anisotropy = this.anisotropy;
      t.needsUpdate = true;
      return t;
    });
    this.textures.set(path, p);
    if (!o.core) this.levelKeys.add(`t:${path}`);
    return p;
  }

  model(path: string, core = false): Promise<Group> {
    const hit = this.models.get(path);
    if (hit) return hit;
    const p = this.track(this.gltf.loadAsync(BASE + path).then((g) => g.scene).catch(() => { this.missing.add(path); return placeholderModel(); }));
    this.models.set(path, p);
    if (!core) this.levelKeys.add(`m:${path}`);
    return p;
  }

  hdri(name: string): Promise<Texture | null> {
    return this.track(this.hdr.loadAsync(`${BASE}hdri/${name}.hdr`).then((t) => { t.mapping = EquirectangularReflectionMapping; return t as Texture; }).catch(() => { this.missing.add(`hdri/${name}.hdr`); return null; }));
  }

  async json<T>(path: string): Promise<T | null> {
    try { return JSON.parse(await this.track(new FileLoader().loadAsync(BASE + path)) as string) as T; } catch { this.missing.add(path); return null; }
  }

  /** Libera tudo que é exclusivo da fase. */
  async releaseLevel(): Promise<void> {
    const keys = [...this.levelKeys];
    this.levelKeys.clear();
    for (const k of keys) {
      const path = k.slice(2);
      if (k.startsWith('t:')) { const t = this.textures.get(path); this.textures.delete(path); (await t)?.dispose(); } else { const m = this.models.get(path); this.models.delete(path); if (m) disposeTree(await m); }
    }
  }
}

/** Cinza neutro para cor/rugosidade, plano para normal. */
function placeholder(path: string): Texture {
  const px = path.includes('_nor') ? [128, 128, 255, 255] : path.includes('_arm') ? [255, 190, 0, 255] : [150, 150, 150, 255];
  return new DataTexture(new Uint8Array(px), 1, 1) as Texture;
}
function placeholderModel(): Group {
  const g = new Group();
  const m = new Mesh(new BoxGeometry(0.5, 0.5, 0.5).translate(0, 0.25, 0), new MeshStandardMaterial({ color: 0x8a8a8a }));
  m.name = 'lod0';
  g.add(m);
  return g;
}
