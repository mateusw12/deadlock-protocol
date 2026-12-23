import { defaultKeys, parseKeys, type Bindings } from './keys';

export type QualityId = 'low' | 'medium' | 'high';

export interface Settings {
  version: number;
  quality: QualityId;
  /** Fração da resolução da tela (0.5–1). */
  resolution: number;
  /** Ajuste automático: resolução e, se não bastar, efeitos. */
  autoResolution: boolean;
  reduceEffects: boolean;
  blood: boolean;
  fov: number;
  sensitivity: number;
  invertY: boolean;
  volMaster: number;
  volSfx: number;
  volAmbience: number;
  volUi: number;
  minimap: boolean;
  showFps: boolean;
  /** Teclas de cada ação. */
  keys: Bindings;
}

export const SETTINGS_VERSION = 1;
const KEY = 'linha-morta:config';
export const defaultSettings = (): Settings => ({
  version: SETTINGS_VERSION, quality: 'medium', resolution: 1, autoResolution: true, reduceEffects: false, blood: true, fov: 75, sensitivity: 1, invertY: false,
  volMaster: 0.8, volSfx: 0.9, volAmbience: 0.6, volUi: 0.6, minimap: true, showFps: false, keys: defaultKeys(),
});

const RANGES = { resolution: [0.5, 1], fov: [60, 100], sensitivity: [0.1, 4], volMaster: [0, 1], volSfx: [0, 1], volAmbience: [0, 1], volUi: [0, 1] } as const;

export function parseSettings(raw: string | null): Settings {
  const s = defaultSettings();
  if (!raw) return s;
  try {
    const d = JSON.parse(raw) as Record<string, unknown> | null;
    if (!d || typeof d !== 'object' || d.version !== SETTINGS_VERSION) return s;
    if (d.quality === 'low' || d.quality === 'medium' || d.quality === 'high') s.quality = d.quality;
    for (const k of ['autoResolution', 'reduceEffects', 'blood', 'invertY', 'minimap', 'showFps'] as const) if (typeof d[k] === 'boolean') s[k] = d[k];
    s.keys = parseKeys(d.keys);
    for (const k of Object.keys(RANGES) as (keyof typeof RANGES)[]) { const v = d[k]; if (typeof v === 'number' && Number.isFinite(v)) s[k] = Math.min(RANGES[k][1], Math.max(RANGES[k][0], v)); }
  } catch { /* configuração corrompida: usa o padrão */ }
  return s;
}
/** Nulo na primeira visita: aí a qualidade é sugerida pela GPU. */
export function loadSettings(): { settings: Settings; first: boolean } {
  try { const raw = localStorage.getItem(KEY); return { settings: parseSettings(raw), first: raw === null }; } catch { return { settings: defaultSettings(), first: true }; }
}
export function storeSettings(s: Settings): void { try { localStorage.setItem(KEY, JSON.stringify(s)); } catch { /* armazenamento bloqueado */ } }

export interface QualityPreset {
  maxPixelRatio: number; msaa: number; shadowSize: number; shadowEvery: number; shadowRange: number; spotShadow: boolean; ao: boolean; bloom: boolean;
  anisotropy: number; normalMaps: boolean; lodNear: number; propFar: number; particles: number; decals: number;
  /** Paredes e pisos sem reflexo nem relevo. */
  plainSurfaces: boolean;
}
export const QUALITY: Record<QualityId, QualityPreset> = {
  low: { maxPixelRatio: 0.75, msaa: 0, shadowSize: 1024, shadowEvery: 3, shadowRange: 22, spotShadow: false, ao: false, bloom: false, anisotropy: 2, normalMaps: false, lodNear: 7, propFar: 45, particles: 120, decals: 40, plainSurfaces: true },
  medium: { maxPixelRatio: 1, msaa: 2, shadowSize: 1536, shadowEvery: 2, shadowRange: 30, spotShadow: true, ao: false, bloom: true, anisotropy: 4, normalMaps: true, lodNear: 13, propFar: 75, particles: 240, decals: 90, plainSurfaces: false },
  high: { maxPixelRatio: 1.5, msaa: 4, shadowSize: 2560, shadowEvery: 1, shadowRange: 38, spotShadow: true, ao: true, bloom: true, anisotropy: 8, normalMaps: true, lodNear: 24, propFar: 130, particles: 420, decals: 160, plainSurfaces: false },
};
