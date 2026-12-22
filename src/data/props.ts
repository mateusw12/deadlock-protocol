import generated from './props.generated.json';

export type PropId = keyof typeof generated;
export type ColliderKind = 'world' | 'clip' | 'none';

export interface PropInfo {
  size: readonly [number, number, number];
  collider: ColliderKind;
  /** Fator aplicado à caixa do colisor em X/Z. */
  shrink: number;
  castShadow: boolean;
}

const NO_COLLIDER = new Set<PropId>(['fluorescent', 'hanging_industrial_lamp', 'lifebuoy', 'security_camera_01', 'security_light',
  'bush_a', 'bush_c', 'tree_a', 'tree_b', 'flowers_gazania', 'flowers_yellow', 'flowers_violet', 'fern', 'shrub_low', 'grass_tuft', 'manhole', 'classic_laptop', 'industrial_microscope', 'medical_box', 'power_box_01', 'overhead_crane', 'aircon', 'aircon_rusted',
  'shutter_window', 'shutter_window_graffiti', 'shutter_door', 'shutter_door_graffiti', 'modular_fire_escape', 'wetfloorsign_01', 'television_02']);
const CLIP = new Set<PropId>(['chainlink', 'large_iron_gate', 'hand_truck', 'cafe_chair', 'cafe_table']);
const SHRINK: Partial<Record<PropId, number>> = { street_lamp_01: 0.35, covered_car: 0.92, hydrant: 0.8 };

export function propInfo(id: PropId): PropInfo {
  const raw = generated[id];
  return {
    size: raw.size as [number, number, number],
    collider: NO_COLLIDER.has(id) ? 'none' : CLIP.has(id) ? 'clip' : 'world',
    shrink: SHRINK[id] ?? 0.96,
    castShadow: id !== 'fluorescent' && id !== 'manhole',
  };
}

export const PROP_IDS = Object.keys(generated) as PropId[];
