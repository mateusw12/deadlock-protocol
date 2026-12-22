import { LevelBuilder } from './builder';
import { warehouseClutter } from './clutter';
import { hColumn, warehouseDetails } from './details';
import { forklift, pallet, rack, reseed, rnd, sandbags, truss } from './kit';
import type { LevelDef } from './types';
import { sortingHall, truckYard } from './zones';

/** Fase 1: galpão com luz de fim de tarde entrando pelas claraboias. */
export function warehouse(): LevelDef {
  reseed(11);
  const b = new LevelBuilder();
  b.floor(-22, -30, 22, 30, 'concreteFloor');
  // Casca: alvenaria embaixo, chapa ondulada em cima.
  const win = [3, 12, 21, 30, 39, 48].map((a) => ({ a, b: a + 6, y0: 2.2, y1: 4.6 }));
  b.wall(-22, -30, -22, 30, 0, 3.2, 'brick', { t: 0.4 });
  b.wall(-22, -30, -22, 30, 3.2, 6, 'corrugated', { t: 0.25, gaps: win });
  for (const g of win) {
    const z = -30 + (g.a + g.b) / 2;
    for (const k of [-2, 0, 2]) b.deco([-22, 6.6, z + k], [0.08, 2.4, 0.08], 'metalFlat', { tint: 0x2c302f });
    b.deco([-22, 6.6, z], [0.08, 0.08, 6], 'metalFlat', { tint: 0x2c302f });
  }
  b.wall(22, -30, 22, 30, 0, 3.2, 'brick', { t: 0.4, gaps: [{ a: 26, b: 30, y1: 3.2 }, { a: 38, b: 42, y1: 3.2 }] });
  b.wall(22, -30, 22, 30, 3.2, 6, 'corrugated', { t: 0.25 });
  for (const z of [-2, 10]) { b.block(21.75, 3.2, z - 2.2, 22, 3.7, z + 2.2, 'paintedSteel', { tint: 0xc79a22, collider: 'none' }); }
  b.wall(-22, 30, 22, 30, 0, 3.2, 'brick', { t: 0.4, gaps: [{ a: 25, b: 29, y1: 3, shutter: 'closed' }, { a: 5, b: 6.8, y1: 2.4 }] });
  b.wall(-22, 30, 22, 30, 3.2, 6, 'corrugated', { t: 0.25 });
  b.wall(-22, -30, 22, -30, 0, 3.6, 'brick', { t: 0.4, gaps: [{ a: 4, b: 8, y1: 3.4 }] });
  b.wall(-22, -30, 22, -30, 3.6, 5.6, 'corrugated', { t: 0.25 });
  // Telhado com duas faixas de claraboia.
  for (const [x0, x1] of [[-22.3, -12], [-9, 7], [10, 22.3]] as const) b.block(x0, 9.05, -30.3, x1, 9.25, 30.3, 'corrugated', { collider: 'none' });
  for (const x of [-12, 7]) for (let z = -30; z < 30; z += 6) b.block(x, 9.05, z, x + 3, 9.25, z + 2.2, 'corrugated', { collider: 'none' });
  for (let z = -27; z <= 27; z += 6) truss(b, -21.8, 21.8, 7.9, z);
  for (const x of [-10.5, 10.5]) for (const z of [-15, -3, 9]) {
    hColumn(b, x, z, 8, undefined, 0.34);
  }
  b.prop('overhead_crane', 1, 4.3, 14, 0, 1.0);

  // Doca de entrada, separada do galpão por parede com duas passagens.
  b.wall(-22, 21, 22, 21, 0, 5, 'brickPainted', { t: 0.35, gaps: [{ a: 7, b: 9.4, y1: 2.5 }, { a: 25, b: 31, y1: 3.8, shutter: 'open' }] });
  b.deco([6, 3.9, 21], [6.4, 0.3, 0.5], 'paintedSteel', { tint: 0xd0a020 });
  b.prop('hand_truck', -5, 0, 28.6, 200); pallet(b, -2, 0, 28); b.crate(-2, 0.14, 28, 1); b.crate(-16, 0, 27, 1.3, 0.2); b.crate(-17.6, 0, 26.6, 1.1, -0.1);
  b.prop('barrel_01', 14, 0, 28.5, 30).prop('barrel_01', 14.8, 0, 28.8, 120).prop('barrel_03', 14.4, 0, 27.9, 60);
  forklift(b, 11, 24.2, false);
  b.prop('utility_box_01', -20.9, 0, 24, 90).prop('metal_tool_chest', 19, 0, 29.2, 180, 1.3);

  // Corredores de estantes no centro.
  for (const x of [-6.5, -1.8, 3]) { rack(b, x, 3, 14); rack(b, x, -14, -3); }
  // Lado oeste: contêiner atravessável, cobertura para flanquear.
  b.container(-16.2, 0, 9, 0x9c4a2f, { alongZ: true, open: true });
  b.container(-16.2, 2.6, 9.3, 0x35586b, { alongZ: true });
  b.container(-18.6, 0, -3.5, 0x4c6b4a, { alongZ: true });
  b.crate(-14, 0, -1, 1.3, 0.12).crate(-14.1, 0, -2.5, 1.2, -0.05).crate(-14, 1.3, -1.6, 1, 0.3);
  sandbags(b, -13, 1.8, 3, true);
  b.prop('barrel_03', -12.6, 0, 16.5, 10).prop('barrel_03', -13.3, 0, 16.2, 80).prop('trashbag', -20.6, 0, 18.6, 20);
  // Lado leste: docas de carga.
  pallet(b, 15, 0, 9.5); b.crate(15, 0.14, 9.5, 1.05); b.crate(16.3, 0, 7.6, 1.3, 0.25); b.crate(14.6, 0, 6.6, 1.1, -0.2); b.crate(15.2, 1.2, 7.1, 0.9, 0.5);
  pallet(b, 18, 0, 1); for (let i = 0; i < 6; i++) b.prop('cement_bag', 17.8 + (i % 2) * 0.5, 0.14 + Math.floor(i / 2) * 0.17, 1, 90 + rnd(-5, 5));
  b.prop('concrete_road_barrier_02', 13.4, 0, -1.4, 90).prop('concrete_road_barrier_02', 13.4, 0, 0.3, 88);
  forklift(b, 17, -7.5, true, 0x9a3b22);
  b.prop('wooden_military_crate', 12.6, 0, 13.4, 20).prop('ammo_crate', 12.7, 0, 14.4, 80);
  b.prop('propane_tank', 20.9, 0, 15, 0).prop('propane_tank', 20.9, 0, 15.5, 60).prop('small_lpg_tank', 20.4, 0, 15.3, 20);

  // Mezanino do escritório (nordeste) e passarela até a escada noroeste.
  b.block(9, 3.3, -30, 21.9, 3.5, -17, 'grate'); b.block(-21.9, 3.3, -29.8, 9, 3.5, -27.2, 'grate');
  for (const [x, z] of [[9.2, -17.2], [15, -17.2], [21.5, -17.2], [9.2, -23]] as const) b.box([x, 1.65, z], [0.22, 3.3, 0.22], 'paintedSteel', { tint: 0x5a6360 });
  for (const x of [-15, -8, -1, 5]) b.box([x, 1.65, -27.4], [0.18, 3.3, 0.18], 'paintedSteel', { tint: 0x5a6360 });
  b.deco([15.4, 3.22, -17], [12.9, 0.3, 0.12], 'paintedSteel', { tint: 0xc8641e });
  b.stairs(12.5, -10.9, '-z', 1.7, 0, 3.5, 6.1, 'grate', { rail: true });
  b.stairs(-17, -21, '-z', 1.7, 0, 3.5, 6.2, 'grate', { rail: true });
  b.rail(9, -17, 11.6, -17, 3.5); b.rail(13.4, -17, 21.8, -17, 3.5); b.rail(9, -27.2, 9, -17, 3.5);
  b.rail(-16.1, -27.2, 9, -27.2, 3.5); b.rail(-21.8, -27.2, -17.9, -27.2, 3.5);
  // Sala envidraçada no mezanino.
  b.wall(15, -30, 15, -23, 3.5, 2.8, 'plasterBlue', { t: 0.15, gaps: [{ a: 3.2, b: 4.6, y1: 2.2 }] });
  b.wall(15, -23, 22, -23, 3.5, 2.8, 'plasterBlue', { t: 0.15, gaps: [{ a: 1, b: 5.6, y0: 1, y1: 2.2 }] });
  b.block(14.9, 6.3, -30, 21.9, 6.4, -22.9, 'plasterClean', { collider: 'none' });
  b.prop('metal_office_desk', 18.5, 3.5, -26.5, 0).prop('drawer_cabinet', 20.9, 3.5, -29.3, 0).prop('classic_laptop', 18.2, 4.29, -26.5, 10);
  b.prop('television_02', 19.2, 4.29, -26.4, -20).prop('steel_frame_shelves_01', 16.2, 3.5, -29.4, 0);
  b.tube(18.5, 6.28, -26.5, true, 0xffe3bd, 30);
  // Depósito sob o mezanino.
  b.wall(9, -23.5, 22, -23.5, 0, 3.3, 'plaster', { t: 0.2, gaps: [{ a: 1.2, b: 3, y1: 2.4 }, { a: 9, b: 10.8, y1: 2.4, ajar: true }] });
  b.prop('steel_frame_shelves_03', 14.6, 0, -29.3, 0).prop('worn_metal_rack', 17, 0, -29.4, 0).prop('barrel_01', 20.8, 0, -28.8, 0).prop('trash_can', 20.7, 0, -24.4, 180);
  b.crate(12.4, 0, -28.6, 1.1, 0.1).crate(18.8, 0, -28.4, 1.2, -0.2);
  b.tube(14, 3.26, -26.5, true, 0xffd9a0, 16); b.tube(18, 3.26, -20, true, 0xdcecff, 16);

  // Pátio norte até a saída.
  b.container(-4, 0, -20.4, 0x7d7f55, {}); b.crate(1.4, 0, -20.2, 1.3, 0.1); b.crate(1.3, 1.3, -20.2, 1, 0.4);
  b.prop('concrete_road_barrier_02', -11.5, 0, -20, 4).prop('concrete_road_barrier_02', -13.3, 0, -20.1, -3);
  sandbags(b, 6, -18.6, 3, true); b.prop('portable_generator', 7.2, 0, -25.6, 40);
  b.prop('trash_can_rust', -20.9, 0, -19, 90).prop('old_tyre', -12.3, 0, -24.6, 0).prop('wetfloorsign_01', -9.4, 0, -23, 30);
  // Lá fora, atrás do portão de saída.
  b.floor(-26, -42, -10, -30, 'asphalt'); b.wall(-26, -42, -10, -42, 0, 4, 'concreteDark'); b.wall(-26, -42, -26, -30, 0, 4, 'concreteDark'); b.wall(-10, -42, -10, -30, 0, 4, 'concreteDark');
  b.deco([-16, 3.55, -29.7], [4.6, 0.3, 0.3], 'paintedSteel', { tint: 0xc79a22 });
  b.prop('covered_car', -21.5, 0, -37, 20);

  for (const [x, z] of [[-16, 2], [-4, 0], [0.5, 9], [16, 4], [-4, -17], [16, 14]] as const) b.hangingLamp(x, 7.9, z, 0xffd2a0, 900);
  b.hangingLamp(-8, 7.9, 25.5, 0xffd2a0, 700, { realtime: true }); b.hangingLamp(8, 7.9, 25.5, 0xffd2a0, 700);
  for (const [z, x] of [[-20, -10.5], [-8, -10.5], [4, -10.5], [16, -10.5], [-14, 8.5], [4, 8.5]] as const) b.shaft([x, 9, z], [0.52, -0.8, -0.18], 11, 1.7, 2.3, 0xffd9a0, 0.075);

  b.enemy('scout', 'start', -4, 0, 17, 180, [[-10, 17], [4, 17]]);
  b.enemy('scout', 'start', 8, 0, 2, 180, [[8, 14], [8, 0]]);
  b.enemy('scout', 'start', -9.5, 0, 0, 180, [[-9.5, 6], [-9.5, -9]]);
  b.enemy('scout', 'start', 8, 0, -8, 90, [[8, -4], [-8, -15.5]]);
  b.enemy('heavy', 'start', 0, 0, -17, 180, [[-9, -17], [7, -15]]);
  b.enemy('marksman', 'start', 11, 3.5, -18.5, 180);
  b.enemy('scout', 'w2', -16, 0, -25, 180, [], true).enemy('scout', 'w2', -12, 0, -25, 180, [], true);
  b.enemy('scout', 'w2', 13, 3.5, -21, 180, [], true).enemy('heavy', 'w2', 11, 0, -21, 180, [], true);
  b.pickup('ammo', 18.4, 3.5, -28).pickup('armor', 13.3, 0, -27).pickup('health', -16.2, 0.1, 9).pickup('ammo', 19, 0, -1.5);
  truckYard(b); sortingHall(b); warehouseDetails(b); warehouseClutter(b);

  return b.build({
    index: 0, id: 'warehouse', name: 'Galpão 12', place: 'Distrito industrial · 17h40',
    briefing: 'O Consórcio Hélix usa este galpão para despachar carga sem registro. Atravesse o pátio de carretas, tome o galpão, pegue o manifesto na triagem e saia pelo portão norte antes que o comboio volte.',
    bounds: { min: [-35, -2, -43], max: [59, 10, 79] },
    env: {
      hdri: 'empty_warehouse_01', sky: 'kloppenheim_07_puresky', skyRotation: 0, skyIntensity: 1, envIntensity: 2.6,
      sun: { dir: [0.52, -0.8, -0.18], color: 0xffd6a0, intensity: 7 }, fog: { color: 0x3a3127, near: 18, far: 95 },
      background: 0x2a241c, exposure: 1.15, fill: 0.34, particles: 'dust', reverb: 1.7, ambience: 'warehouse',
    },
    objectives: [
      { type: 'eliminate', label: 'Limpe o pátio de carretas', groups: ['yard'], spawn: ['yard'], reward: 120 },
      { type: 'eliminate', label: 'Neutralize a guarda do galpão', groups: ['start'], reward: 150 },
      { type: 'activate', label: 'Pegue o manifesto na triagem', terminals: ['manifesto'], spawn: ['annex'], reward: 180 },
      { type: 'eliminate', label: 'Contenha os reforços', groups: ['w2'], spawn: ['w2'], reward: 200 },
      { type: 'reach', label: 'Saia pelo portão norte', zone: { p: [-16, 0, -36], r: 2.6 }, reward: 100 },
    ],
    terminals: [{ id: 'manifesto', label: 'Manifesto de carga', p: [57.4, 3.5, -27.4], yaw: -Math.PI / 2, holdSeconds: 2.5 }],
    gates: [
      { p: [-16, 1.7, -30], s: [4, 3.4, 0.16], mat: 'shutter', tint: 0xffffff, opensOn: 3 },
      { p: [22, 1.6, -2], s: [0.16, 3.2, 4], mat: 'shutter', tint: 0xffffff, opensOn: 1 }, { p: [22, 1.6, 10], s: [0.16, 3.2, 4], mat: 'shutter', tint: 0xffffff, opensOn: 1 },
    ],
    start: { p: [0, 0, 75.4], yaw: 0 }, exit: { p: [-16, 0, -36], r: 2.6 }, reward: 400,
    difficulty: { reaction: 1.35, accuracy: 0.75, health: 0.9 },
  });
}
