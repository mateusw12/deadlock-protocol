import generated from './props.generated.json';

export type PropId = keyof typeof generated;
export type ColliderKind = 'world' | 'clip' | 'none';

export interface PropInfo {
  size: readonly [number, number, number];
  collider: ColliderKind;
  /** Fator aplicado à caixa do colisor em X/Z. */
  shrink: number;
  castShadow: boolean;
  /** Massa em kg de quem é solto; 0 é fixo. */
  mass: number;
}

const NO_COLLIDER = new Set<PropId>(['fluorescent', 'hanging_industrial_lamp', 'lifebuoy', 'security_camera_01', 'security_light',
  'bush_a', 'bush_c', 'tree_a', 'tree_b', 'flowers_gazania', 'flowers_yellow', 'flowers_violet', 'fern', 'shrub_low', 'grass_tuft', 'manhole', 'classic_laptop', 'industrial_microscope', 'medical_box', 'power_box_01', 'overhead_crane', 'aircon', 'aircon_rusted',
  'truck_cab', 'trailer', 'trailer_short', 'shutter_window', 'shutter_window_graffiti', 'shutter_door', 'shutter_door_graffiti', 'modular_fire_escape', 'wetfloorsign_01', 'television_02']);
const CLIP = new Set<PropId>(['chainlink', 'large_iron_gate', 'hand_truck', 'cafe_chair', 'cafe_table']);
/** Objetos que se mexem com tiro, explosão ou encontrão, e a massa em kg. */
const LOOSE: Partial<Record<PropId, number>> = {
  barrel_01: 26, barrel_03: 24, propane_tank: 14, small_lpg_tank: 16, cardboard_box_01: 3, plastic_crate_02: 3, industrial_pastic_container: 5, trash_can: 9, trash_can_rust: 9, trashbag: 4, old_tyre: 9,
  wetfloorsign_01: 2, wooden_crate_01: 8, ammo_crate: 13, cafe_chair: 5, cafe_table: 12, hand_truck: 12, classic_laptop: 2, television_02: 8, medical_box: 2, planter_pot_clay: 3, potted_plant_02: 12,
};
/** O que estoura quando leva tiro. */
export const EXPLOSIVE: ReadonlySet<PropId> = new Set<PropId>(['barrel_01', 'propane_tank', 'small_lpg_tank']);
const PAIR = [-1, 1] as const;
const axle = (x: number, zs: readonly number[], r: number, w: number): [number, number, number, number][] => zs.flatMap((z) => PAIR.map((k): [number, number, number, number] => [k * x, z, r, w]));
/** Pneus por veículo: x, z, raio e largura, no espaço do modelo. */
export const WHEELS: Partial<Record<PropId, readonly [number, number, number, number][]>> = {
  truck_cab: [...axle(1.02, [-2.12], 0.5, 0.34), ...axle(0.9, [1.18, 2.36], 0.5, 0.64)], trailer: axle(0.92, [3.2, 4.4], 0.5, 0.66), trailer_short: axle(0.92, [1.9, 3.1], 0.5, 0.66), covered_car: axle(0.74, [-1.34, 1.32], 0.33, 0.26),
};
const SHRINK: Partial<Record<PropId, number>> = { street_lamp_01: 0.35, covered_car: 0.92, hydrant: 0.8 };

export function propInfo(id: PropId): PropInfo {
  const raw = generated[id];
  return {
    size: raw.size as [number, number, number],
    collider: NO_COLLIDER.has(id) ? 'none' : CLIP.has(id) ? 'clip' : 'world',
    shrink: SHRINK[id] ?? 0.96,
    castShadow: id !== 'fluorescent' && id !== 'manhole',
    mass: LOOSE[id] ?? 0,
  };
}

export const PROP_IDS = Object.keys(generated) as PropId[];
