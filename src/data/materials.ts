export interface MaterialDef {
  /** Slug em public/assets/textures (sem sufixo); null = cor lisa. */
  tex: string | null;
  /** Usa a variante cinza, feita para ser tingida. */
  gray?: boolean;
  /** Metros por repetição. */
  tile: number;
  tint: number;
  rough?: number;
  metal?: number;
  normal?: number;
  /** Intensidade emissiva (a cor é a do tint). */
  emissive?: number;
  transparent?: number;
  /** Envelhecimento: manchas largas, sujeira junto ao piso e escorridos, quinas gastas (0–1). */
  wear?: readonly [stains: number, grime: number, edges: number];
}

/** Desgaste padrão: metal pintado descasca nas quinas; o resto só acumula sujeira. */
export function wearOf(d: { tex: string | null; metal?: number; transparent?: number; wear?: MaterialDef['wear'] }): readonly [number, number, number] {
  if (d.wear) return d.wear;
  if (d.transparent) return [0, 0, 0];
  if (!d.tex) return [0.35, 0.45, 0.5];
  return d.metal ? [0.6, 0.7, 0.9] : [0.6, 0.7, 0];
}

const m = (def: MaterialDef): MaterialDef => def;

export const MATERIALS = {
  concreteFloor: m({ tex: 'hangar_concrete_floor', tile: 4, tint: 0xffffff, rough: 0.9 }),
  concreteWorn: m({ tex: 'concrete_floor_worn_001', tile: 3, tint: 0xffffff }),
  antislip: m({ tex: 'anti_slip_concrete', tile: 2, tint: 0xd8d4cc }),
  asphalt: m({ tex: 'asphalt_02', tile: 4, tint: 0xe0e0e0 }),
  asphaltWet: m({ tex: 'asphalt_02', tile: 4, tint: 0x8d9298, rough: 0.8 }),
  pavers: m({ tex: 'concrete_pavers', tile: 2.2, tint: 0xe6e2dc }),
  gravel: m({ tex: 'gravel_floor_02', tile: 2, tint: 0x8d8880 }),
  grass: m({ tex: 'sparse_grass', tile: 3, tint: 0xffffff }),
  soil: m({ tex: 'brown_mud_leaves_01', tile: 2.4, tint: 0xd8cfc2 }),
  stone: m({ tex: 'sandstone_blocks_05', tile: 2.6, tint: 0xf2ece0 }),
  tilesWhite: m({ tex: 'long_white_tiles', tile: 1.8, tint: 0xf2f0ea }),
  tilesOld: m({ tex: 'long_white_tiles', tile: 1.8, tint: 0xa9b3a4, rough: 1.2 }),
  tilesGreen: m({ tex: 'long_white_tiles', tile: 1.8, tint: 0x3f6f60 }),
  tilesFloor: m({ tex: 'interior_tiles', gray: true, tile: 2.4, tint: 0xb9b4a8, rough: 0.7 }),
  labFloor: m({ tex: 'interior_tiles', gray: true, tile: 2.4, tint: 0xe3ebef, rough: 0.45, wear: [0.8, 0, 0] }),
  rubber: m({ tex: 'rubber_tiles', tile: 2, tint: 0xffffff }),
  concrete: m({ tex: 'concrete_wall_008', tile: 3, tint: 0xd9d9d6 }),
  concreteDark: m({ tex: 'concrete_wall_008', tile: 3, tint: 0xb9bdb9 }),
  plaster: m({ tex: 'worn_plaster_wall', tile: 3, tint: 0xf0ece4 }),
  plasterClean: m({ tex: 'white_plaster_02', tile: 3, tint: 0xffffff }),
  labWall: m({ tex: 'beige_wall_001', gray: true, tile: 2.5, tint: 0xe9eeee, rough: 0.7, normal: 0.4, wear: [0.4, 0.7, 0] }),
  labSteel: m({ tex: 'blue_metal_plate', gray: true, tile: 2.5, tint: 0xa3b6be, rough: 0.75, metal: 0.3, wear: [0.3, 0.6, 0] }),
  plasterOchre: m({ tex: 'white_plaster_02', tile: 3, tint: 0xcdb592 }),
  plasterBlue: m({ tex: 'white_plaster_02', tile: 3, tint: 0x9db4c0 }),
  plasterRose: m({ tex: 'white_plaster_02', tile: 3, tint: 0xc6a596 }),
  brick: m({ tex: 'red_brick_03', tile: 2, tint: 0xf4ece6 }),
  brickPale: m({ tex: 'brick_wall_09', tile: 2.5, tint: 0xffffff }),
  brickPainted: m({ tex: 'painted_worn_brick', gray: true, tile: 2.5, tint: 0xc9c5b4 }),
  corrugated: m({ tex: 'corrugated_iron_02', tile: 2.2, tint: 0xffffff, metal: 0.45 }),
  corrugatedTint: m({ tex: 'corrugated_iron_02', gray: true, tile: 2.2, tint: 0xffffff, metal: 0.45 }),
  factory: m({ tex: 'factory_wall', tile: 4, tint: 0xd6ded2 }),
  cladding: m({ tex: 'exterior_wall_cladding', tile: 3, tint: 0xffffff }),
  container: m({ tex: 'container_side', gray: true, tile: 2.4, tint: 0xffffff, normal: 1.3, rough: 0.9, metal: 0.45 }),
  sheet: m({ tex: 'box_profile_metal_sheet', gray: true, tile: 2, tint: 0xffffff, metal: 0.45 }),
  paintedSteel: m({ tex: 'blue_metal_plate', gray: true, tile: 2, tint: 0xffffff, rough: 0.9, metal: 0.45 }),
  rustSteel: m({ tex: 'green_metal_rust', gray: true, tile: 2, tint: 0xffffff, metal: 0.45 }),
  rust: m({ tex: 'metal_plate_02', tile: 2, tint: 0xffffff, metal: 0.45 }),
  grate: m({ tex: 'metal_grate_rusty', gray: true, tile: 1.2, tint: 0x8f9394, metal: 0.45 }),
  wood: m({ tex: 'wood_planks_grey', tile: 2, tint: 0xffffff }),
  crateWood: m({ tex: 'plywood', gray: true, tile: 1.6, tint: 0xcbb08a }),
  crateFrame: m({ tex: 'plywood', gray: true, tile: 1, tint: 0x9d835f }),
  shutter: m({ tex: 'worn_shutter', tile: 2.2, tint: 0xffffff }),
  flat: m({ tex: null, tile: 1, tint: 0xffffff, rough: 0.75, metal: 0 }),
  metalFlat: m({ tex: null, tile: 1, tint: 0xffffff, rough: 0.45, metal: 0.7 }),
  windowDark: m({ tex: null, tile: 1, tint: 0x1b242b, rough: 0.12, metal: 0.3, wear: [0.15, 0, 0] }),
  water: m({ tex: null, tile: 1, tint: 0x16262b, rough: 0.12, metal: 0.1, wear: [0.15, 0, 0] }),
  puddle: m({ tex: null, tile: 1, tint: 0x2a2f33, rough: 0.06, metal: 0, wear: [0.15, 0, 0] }),
  glass: m({ tex: null, tile: 1, tint: 0xa9c7cf, rough: 0.08, metal: 0, transparent: 0.18 }),
  glowWhite: m({ tex: null, tile: 1, tint: 0xeaf4ff, emissive: 6 }),
  glowWarm: m({ tex: null, tile: 1, tint: 0xffca8a, emissive: 6 }),
  glowRed: m({ tex: null, tile: 1, tint: 0xff3420, emissive: 5 }),
  glowCyan: m({ tex: null, tile: 1, tint: 0x5fd8ff, emissive: 3 }),
  glowAmber: m({ tex: null, tile: 1, tint: 0xff9a2e, emissive: 4 }),
} as const;

export type MaterialId = keyof typeof MATERIALS;
