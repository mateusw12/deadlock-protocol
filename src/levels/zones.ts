import type { LevelBuilder } from './builder';
import { scaffold } from './clutter';
import { cone, conveyor, hColumn, pallets, spool } from './details';
import { bareTree, building, fence, forklift, guardhouse, labBench, mast, pallet, planter, rack, rnd, sandbags, serverRack, stall, truck, wagon } from './kit';

/** Áreas que ampliam cada fase. São chamadas depois do miolo para não mudar o sorteio dele. */

/** Galpão 12: pátio de carretas ao sul (x -34..34, z 30..78). */
export function truckYard(b: LevelBuilder): void {
  b.floor(-34, 30.2, 34, 78, 'asphalt');
  fence(b, -34, 30, -34, 78); fence(b, 34, 30, 34, 78); fence(b, -34, 78, -4, 78); fence(b, 4, 78, 34, 78); fence(b, -34, 30, -22, 30); fence(b, 22, 30, 34, 30);
  b.block(-4, 0, 77.9, 4, 3.4, 78.1, 'shutter'); b.deco([0, 3.55, 78], [8.6, 0.35, 0.5], 'paintedSteel', { tint: 0xc79a22 });
  for (const x of [-16, -6, 4.6, 16]) b.deco([x, 0.008, 39.5], [0.14, 0.014, 9], 'flat', { tint: 0xd9c98a });
  // Marquise da doca.
  b.block(-12, 4.1, 30.2, 18, 4.35, 35.2, 'corrugated'); for (const x of [-11.6, -4, 9.6, 17.6]) b.box([x, 2.05, 34.9], [0.24, 4.1, 0.24], 'paintedSteel', { tint: 0xc79a22 });
  // Carretas: duas de ré na doca, outras espalhadas formando corredores.
  truck(b, 13.4, 43, true, false); truck(b, -9, 44.5, true, false);
  truck(b, 2, 60.5, false); truck(b, -20.5, 57, true); truck(b, 23, 62, true, false, 8.4);
  b.container(-29.8, 0, 38, 0x4c6b4a, { alongZ: true }); b.container(-29.8, 2.6, 38, 0x9c4a2f, { alongZ: true }); b.container(-29.8, 0, 45, 0x35586b, { alongZ: true, open: true }); b.container(-24.8, 0, 36, 0xb08032, {});
  b.container(29.6, 0, 40, 0x9c4a2f, { alongZ: true }); b.container(29.6, 0, 46.8, 0x7d7f55, { alongZ: true }); b.container(29.6, 2.6, 43, 0x35586b, { alongZ: true });
  // Guarita.
  guardhouse(b, 8, 69, 13, 74); b.prop('metal_office_desk', 11.6, 0.13, 71.6, -90).prop('television_02', 11.6, 0.92, 71.2, -90).prop('drawer_cabinet', 9.2, 0.13, 73.6, 180); b.tube(10.5, 2.82, 71.5, true, 0xffe3bd, 20);
  // Cobertura.
  for (const [x, z, r] of [[-3, 52, 4], [-1.2, 52.2, -3], [6.4, 48, 90], [-14, 66, 12], [18, 53.6, 0], [19.8, 53.4, 6], [-3.4, 70.5, 2], [3.6, 70.3, -4]] as const) b.prop('concrete_road_barrier_02', x, 0, z, r);
  sandbags(b, -15, 40.6, 3.1, true); sandbags(b, 5, 40, 3.1, true); forklift(b, 1, 45.6, true); pallet(b, -4.4, 0, 38); b.crate(-4.4, 0.14, 38, 1.1, 0.1).crate(19.6, 0, 37, 1.3, 0.1).crate(20.9, 0, 37.3, 1.2, -0.2).crate(20.2, 1.3, 37.1, 1, 0.4).crate(-15.6, 0, 51, 1.3, 0.3).crate(8, 0, 55.4, 1.2, 0.1);
  b.prop('covered_car', 28.8, 0, 70, 8).prop('covered_car', 25.4, 0, 70.4, -3).prop('covered_car', -28, 0, 70, 95);
  b.prop('barrel_01', -25, 0, 49, 0).prop('barrel_03', -25.6, 0, 49.7, 40).prop('barrel_01', 22, 0, 48.4, 0).prop('old_tyre', 16.4, 0, 56.8, 0).prop('old_tyre', 16.4, 0.17, 56.8, 40).prop('trash_can_rust', -21, 0, 31.2, 0).prop('trashbag', -20, 0, 31.3, 30).prop('utility_box_02', 24.4, 0, 31, 0).prop('portable_generator', 20.6, 0, 44, 30);
  mast(b, -17, 47, 8.5); mast(b, 9.4, 64.4, 8.5); mast(b, 25.6, 52, 8.5);
  b.enemy('scout', 'yard', -13, 0, 48, 180, [[-13, 41.6], [-12.6, 62]]).enemy('scout', 'yard', 8.6, 0, 44, 180, [[8.6, 38], [8.8, 54]]).enemy('scout', 'yard', -1, 0, 36.6, 180, [[-10, 37], [8, 37]]);
  b.enemy('scout', 'yard', 19, 0, 58, 180, [[19, 50], [18.6, 67]]).enemy('scout', 'yard', -25, 0, 62, 180, [[-25, 53], [-26, 66]]);
  b.pickup('ammo', -29.8, 0.1, 45).pickup('health', 10.4, 0.13, 70.4).pickup('ammo', 26.6, 0, 33.4);
}

/** Galpão 12: setor de triagem a leste (x 22..58, z -30..14). */
export function sortingHall(b: LevelBuilder): void {
  b.floor(22, -30, 58, 14, 'concreteFloor');
  for (const [x0, z0, x1, z1] of [[22, -30, 58, -30], [22, 14, 58, 14], [58, -30, 58, 14]] as const) { b.wall(x0, z0, x1, z1, 0, 2.8, 'brick', { t: 0.4 }); b.wall(x0, z0, x1, z1, 2.8, 4.6, 'corrugated', { t: 0.25, gaps: z1 === 14 && z0 === 14 ? [{ a: 6, b: 14, y0: 1.4, y1: 3.4 }, { a: 20, b: 28, y0: 1.4, y1: 3.4 }] : [] }); }
  b.block(22.3, 7.4, -30.3, 58.3, 7.6, 14.3, 'corrugated', { collider: 'none' });
  for (let z = -26; z <= 12; z += 7.6) b.deco([40, 7.1, z], [35.6, 0.4, 0.2], 'paintedSteel', { tint: 0x4b5453 });
  for (const x of [31, 40, 49]) for (const z of [-20, -7, 6]) hColumn(b, x, z, 7.3);
  // Esteiras com carga.
  const belt = (x: number, z0: number, z1: number): void => {
    conveyor(b, x, z0, z1);
    for (let z = z0 + 1; z < z1 - 0.6; z += rnd(0.9, 2)) b.prop(rnd() < 0.75 ? 'cardboard_box_01' : 'plastic_crate_02', x + rnd(-0.15, 0.15), 0.9, z, rnd(-25, 25), rnd(1, 1.35));
  };
  belt(35.5, -22, -3); belt(35.5, 1, 11); belt(44.6, -24, -9); belt(44.6, -4, 10);
  rack(b, 53.4, -4, 8); rack(b, 27.4, -26, -9);
  // Gaiolas de carga controlada.
  for (let i = 0; i < 4; i++) { b.prop('chainlink', 50.4 + i * 1.9, 0, -9, 0); b.prop('chainlink', 49.4, 0, -13 - i * 1.9, 90); }
  b.prop('wooden_military_crate', 52, 0, -10.4, 10).prop('wooden_military_crate', 52, 0.47, -10.4, 4).prop('ammo_crate', 53.4, 0, -10.6, 80).prop('industrial_storage_cart', 31.8, 0, -14, 80).prop('industrial_storage_cart', 40.6, 0, 9.6, 10).prop('hand_truck', 47.6, 0, 3, 40);
  // Escritório elevado com o terminal.
  b.block(48, 3.3, -30, 57.9, 3.5, -16, 'grate'); for (const [x, z] of [[48.2, -16.2], [53, -16.2], [57.6, -16.2], [48.2, -23]] as const) b.box([x, 1.65, z], [0.22, 3.3, 0.22], 'paintedSteel', { tint: 0x5a6360 });
  b.stairs(46.9, -9.8, '-z', 1.6, 0, 3.5, 6.2, 'grate', { rail: true }); b.block(46.1, 3.3, -18.4, 48, 3.5, -16, 'grate'); b.rail(46.1, -18.4, 48, -18.4, 3.5); b.rail(46.1, -18.4, 46.1, -16, 3.5); b.rail(48, -30, 48, -18.4, 3.5); b.rail(48, -16, 57.8, -16, 3.5);
  b.wall(52, -30, 52, -20, 3.5, 2.7, 'plasterBlue', { t: 0.15, gaps: [{ a: 6.6, b: 8.2, y1: 2.2 }] }); b.wall(52, -20, 58, -20, 3.5, 2.7, 'plasterBlue', { t: 0.15, gaps: [{ a: 0.8, b: 5, y0: 1, y1: 2.2 }] }); b.block(51.9, 6.2, -30, 57.9, 6.3, -19.9, 'plasterClean', { collider: 'none' });
  b.prop('metal_office_desk', 55.8, 3.5, -23, -90).prop('classic_laptop', 55.8, 4.29, -23.3, -80).prop('steel_frame_shelves_01', 53, 3.5, -29.5, 0).prop('drawer_cabinet', 54.6, 3.5, -29.5, 0); b.tube(55, 6.18, -25, false, 0xffe3bd, 30);
  b.crate(24.6, 0, 11.6, 1.3, 0.1).crate(26, 0, 11.8, 1.2, 0.3).crate(41, 0, -14.6, 1.2, 0.2).crate(31.6, 0, 2.4, 1.3, 0.1).crate(50, 0, -5, 1.2, 0.3); b.prop('concrete_road_barrier_02', 30, 0, -3.4, 90).prop('barrel_03', 56.6, 0, 12.4, 0).prop('barrel_01', 55.8, 0, 12.8, 40).prop('trash_can', 23, 0, -29, 0); forklift(b, 29, 9.4, false, 0x9a3b22);
  for (const [x, z] of [[27, 0], [40, -2], [40, -18], [52, 2], [31, -20], [40, 10]] as const) b.hangingLamp(x, 7.3, z, 0xffd8ac, 1000);
  b.enemy('scout', 'annex', 40, 0, 4, 90, [[40, 10], [40, -8]]).enemy('scout', 'annex', 31.4, 0, -10, 90, [[31.4, -26], [31.6, -7]]).enemy('heavy', 'annex', 41, 0, -20, 90, [[40, -27], [40, -11]]).enemy('scout', 'annex', 50.6, 0, 9, 90, [[50.6, 11], [50.4, -3]]).enemy('marksman', 'annex', 50, 3.5, -17.2, 90);
  b.pickup('ammo', 56.4, 0, -11).pickup('armor', 24, 0, -20).pickup('health', 50.4, 3.5, -28.6);
}

/** Estação Lameiro: galeria de lojas entre a rua e as catracas (x -106..-66, y 3.6). */
export function shopArcade(b: LevelBuilder): void {
  const y = 3.6;
  b.block(-106, 3.3, -14, -66, y, 14, 'tilesFloor'); b.block(-106.2, 8.2, -14.2, -65.8, 8.5, 14.2, 'concreteDark');
  b.wall(-106, -14, -106, 14, y, 4.6, 'tilesOld'); b.wall(-106, 14, -66, 14, y, 4.6, 'tilesOld'); b.wall(-106, -14, -66, -14, y, 4.6, 'tilesOld');
  // Escada da rua, soterrada.
  b.stairs(-103.4, 0, '-x', 6, y, 5.2, 2.6, 'concrete', { solid: true }); b.block(-105.9, 5.2, -3.4, -104.2, 8.2, 3.4, 'shutter'); b.prop('concrete_road_barrier_02', -102.6, y, -4.2, 90).prop('trashbag', -103.8, y, 4.4, 0);
  for (let x = -98; x < -68; x += 8) for (const z of [-4.6, 4.6]) { b.box([x, 5.9, z], [0.7, 4.6, 0.7], 'tilesOld'); b.deco([x, y + 0.6, z], [0.78, 1.2, 0.78], 'tilesGreen'); }
  for (const s of [-1, 1]) {
    const z = s * 7.4;
    const gaps = [0, 1, 2, 3].flatMap((i) => [{ a: i * 10 + 1.2, b: i * 10 + 5.4, y0: 0.9, y1: 2.7 }, { a: i * 10 + 6.6, b: i * 10 + 8.4, y1: 2.5 }]);
    b.wall(-106, z, -66, z, y, 4.6, 'tilesGreen', { t: 0.25, gaps });
    for (const x of [-96, -86, -76]) b.wall(x, Math.min(z, s * 14), x, Math.max(z, s * 14), y, 4.6, 'plaster', { t: 0.2, gaps: [s > 0 ? { a: 4, b: 5.6, y1: 2.3 } : { a: 1, b: 2.6, y1: 2.3 }] });
    for (let i = 0; i < 4; i++) { b.deco([-102.7 + i * 10, y + 3.2, z - s * 0.2], [4.4, 0.8, 0.12], 'paintedSteel', { tint: [0x7a4a22, 0x1f3d40, 0x6a2c22, 0x4c5a34][(i + (s > 0 ? 0 : 2)) % 4] ?? 0x7a4a22 }); b.box([-102.7 + i * 10, y + 0.55, s * 10], [3.2, 1.1, 0.7], 'crateWood', { tint: 0xa9855e }); }
    for (let i = 0; i < 4; i++) { b.prop('steel_frame_shelves_01', -104 + i * 10, y, s * 13.6, s > 0 ? 180 : 0).prop('steel_frame_shelves_03', -100.4 + i * 10, y, s * 13.5, s > 0 ? 180 : 0); if (rnd() < 0.7) b.prop('cardboard_box_01', -98 + i * 10, y, s * 12.6, rnd(0, 90), 1.3); }
  }
  b.prop('television_02', -92.4, y + 1.1, -10, 180).prop('television_02', -91.8, y + 1.1, -10, 160).prop('trash_can', -84, y, 6.6, 180).prop('wetfloorsign_01', -79, y, 1, 20).prop('concrete_road_barrier_02', -88, y, 1.4, 88).prop('concrete_road_barrier_02', -88, y, -0.4, 92).prop('concrete_road_barrier_02', -74, y, -2.4, 90).prop('hand_truck', -70, y, 5.8, 30);
  b.box([-93, y + 0.45, 0], [3, 0.9, 1], 'concrete'); b.box([-80, y + 1.2, 0], [2.6, 2.4, 2.2], 'paintedSteel', { tint: 0x2f5f63 }); b.deco([-80, y + 2.55, 0], [3, 0.3, 2.6], 'paintedSteel', { tint: 0xb9b6a8 });
  for (const [x, f] of [[-101, false], [-90, true], [-79, false], [-69, false]] as const) b.tube(x, 8.2, 0, true, 0xdbe6ff, 120, 1.8, { flicker: f }); for (const [x, z] of [[-91, -11], [-71, -11], [-101, 11], [-81, 11]] as const) b.tube(x, 8.2, z, true, 0xffe0b0, 80);
  b.enemy('scout', 'start', -84, y, -3, 90, [[-90, -3], [-77, -3]]).enemy('scout', 'start', -73, y, 3, 90, [[-85, 3], [-70, 2.4]]).enemy('scout', 'start', -78.6, y, 11.8, 90, [[-84, 12], [-78, 11.8]]);
  b.pickup('ammo', -104.6, y, -11.6).pickup('armor', -78, y, -12);
}

/** Estação Lameiro: oficina de trens no fim do túnel (x 62..120, z -22..22, y -1.1). */
export function trainDepot(b: LevelBuilder): void {
  const y = -1.1, H = 9;
  b.block(62, y - 0.3, -22, 120, y, 22, 'concreteWorn');
  b.wall(62, -22, 62, 22, y, H, 'concrete', { t: 0.4, gaps: [{ a: 17, b: 27, y1: 5.3 }] }); b.wall(120, -22, 120, 22, y, H, 'concrete', { t: 0.4, gaps: [{ a: 19, b: 25, y1: 4.4 }] }); b.wall(62, -22, 120, -22, y, H, 'concrete', { t: 0.4 }); b.wall(62, 22, 120, 22, y, H, 'concrete', { t: 0.4 });
  b.block(61.8, y + H, -22.2, 120.2, y + H + 0.3, 22.2, 'concreteDark'); for (let x = 68; x < 120; x += 8) b.deco([x, y + H - 0.4, 0], [0.4, 0.8, 44], 'paintedSteel', { tint: 0x4b5453 });
  for (const z of [3.3, 1.7, -1.7, -3.3, 12.8, 11.2, -11.2, -12.8]) b.deco([91, y + 0.06, z], [58, 0.12, 0.08], 'rust');
  for (const x of [76, 92, 108]) for (const z of [7.2, -7.2]) { b.box([x, y + H / 2, z], [0.6, H, 0.6], 'concrete'); b.deco([x, y + 0.7, z], [0.68, 1.4, 0.68], 'paintedSteel', { tint: 0xd0a020 }); }
  // Trens em manutenção: um atravessável por passarelas, outro como parede de cobertura.
  wagon(b, 82, 0, 2.5, 16, 0x9c3a24, false, false); wagon(b, 99.5, 0, -12, 16, 0x2f5f63, true, true); wagon(b, 100, 0, 12, 16, 0x9c3a24, false, false); wagon(b, 78, 0, -12, 14, 0x6d6f58, false, false);
  b.stairs(107.7 + 2.4, -12, '-x', 1.1, y, 0, 2.3, 'grate', { solid: true }); b.stairs(89.2, -12, '+x', 1.1, y, 0, 2.2, 'grate', { solid: true });
  // Mezanino de ferramentas ao sul e passarela transversal.
  const m = 2.9;
  b.block(66, m - 0.2, 17.6, 116, m, 21.8, 'grate'); for (let x = 68; x <= 116; x += 8) b.box([x, (y + m) / 2 - 0.1, 17.8], [0.2, m - y - 0.2, 0.2], 'paintedSteel', { tint: 0x5a6360 });
  b.block(89, m - 0.2, -21.8, 91.2, m, 17.6, 'grate'); b.rail(89, -19.4, 89, 17.6, m); b.rail(91.2, -21.7, 91.2, 17.6, m); b.rail(66, 17.6, 89, 17.6, m); b.rail(91.2, 17.6, 113.8, 17.6, m); b.rail(66, 17.6, 66, 21.7, m); b.rail(116, 17.6, 116, 21.7, m);
  b.stairs(114.9, 10.9, '+z', 1.7, y, m, 6.7, 'grate', { rail: true }); b.stairs(82.2, -20.6, '+x', 1.7, y, m, 6.8, 'grate', { rail: true });
  // Sala de comando do portão, sobre o mezanino.
  b.wall(70, 17.7, 70, 21.8, m, 2.6, 'plaster', { t: 0.15, gaps: [{ a: 1.2, b: 2.6, y1: 2.2 }] }); b.prop('metal_office_desk', 67.6, m, 21, 180).prop('utility_box_02', 74, m, 21.5, 180).prop('drawer_cabinet', 76, m, 21.4, 180).prop('metal_tool_chest', 96, m, 21.4, 180, 1.4).prop('worn_metal_rack', 99, m, 21.4, 180).prop('steel_frame_shelves_03', 103, m, 21.4, 180);
  for (const [x, z, r] of [[71, 8, 90], [71, 9.8, 86], [94, 4.6, 0], [112, -4, 90], [112, -2.2, 94], [104, 5.6, 10], [72, -4.6, 88]] as const) b.prop('concrete_road_barrier_02', x, y, z, r);
  b.crate(86, y, 8, 1.3, 0.2).crate(87.4, y, 8.2, 1.1, 0).crate(66, y, -17, 1.3, 0.1).crate(116, y, -17.4, 1.3, 0.3).crate(114.5, y, -17, 1.1, 0).crate(94, y, -5.4, 1.2, 0.1).crate(106, y, -18.6, 1.2, 0.3);
  b.prop('barrel_01', 64, y, 19, 0).prop('barrel_01', 64.8, y, 19.4, 50).prop('barrel_03', 64.2, y, 20.2, 10).prop('portable_generator', 85, y, -8, 30).prop('industrial_storage_cart', 97, y, 6.6, 0).prop('industrial_storage_cart', 74, y, 14.6, 90).prop('old_tyre', 118, y, 14, 0).prop('trash_can_rust', 118.6, y, -9, -90).prop('propane_tank', 70, y, -20.8, 0).prop('propane_tank', 70.5, y, -20.6, 0).prop('ammo_crate', 118.8, y, 18, 90);
  b.block(119.5, y, -3, 120, 3.3, 3, 'shutter', { collider: 'none', visible: false });
  for (const [x, z] of [[70, 0], [84, -6.6], [98, 0], [112, 0], [84, 15.4], [106, 15.4], [106, -17], [70, -14]] as const) b.hangingLamp(x, y + H - 0.4, z, rnd() < 0.5 ? 0xffdcb4 : 0xdfeaff, 900);
  for (const x of [72, 86, 100, 112]) b.tube(x, 2.6, 19.8, true, 0xcfe6d8, 40);
  // Pátio de saída.
  b.block(120, y - 0.3, -6, 132, y, 6, 'gravel'); b.wall(120, -6, 132, -6, y, 6, 'concreteDark'); b.wall(120, 6, 132, 6, y, 6, 'concreteDark'); b.wall(132, -6, 132, 6, y, 6, 'concreteDark'); b.block(120, y + 6, -6.2, 132.2, y + 6.3, 6.2, 'concreteDark'); b.tube(127, y + 6, 0, false, 0xdcecff, 50);
  b.enemy('scout', 'depot', 75, y, 6, 90, [[66, 6], [90, 6]]).enemy('scout', 'depot', 96, y, -4, 90, [[75, -7], [110, -6]]).enemy('heavy', 'depot', 108, y, 5, 90, [[92, 6.4], [113, 4]]).enemy('marksman', 'depot', 90, m, 6, 90).enemy('scout', 'depot', 88, y, -19, 90, [[72, -18], [80, -17]]).enemy('scout', 'depot', 104, m, 19.6, 90, [[94, 19.6], [112, 19.6]]);
  b.enemy('scout', 'last', 117, y, -13, 90, [], true).enemy('scout', 'last', 117, y, 9, 90, [], true).enemy('heavy', 'last', 116, y, 0, 90, [], true);
  b.pickup('health', 64, y, -20).pickup('ammo', 118, y, 20).pickup('ammo', 100, 0, -12).pickup('armor', 80, m, 20.4);
}

/** Embasamento, portas, cornijas, sineira e telhado da torre. */
function clockTower(b: LevelBuilder): void {
  const at = (y: number, w: number, h: number, mat: 'concrete' | 'stone' | 'concreteDark' = 'concrete', tint = 0xffffff): void => { b.deco([0, y, 80], [w, h, w], mat, { tint }); };
  at(1.0, 4.3, 0.34); at(4.3, 4.2, 0.18); at(4.5, 4.5, 0.24); at(4.7, 4.2, 0.16); at(10.5, 4.1, 0.16); at(10.68, 4.4, 0.24); at(14.8, 4.2, 0.2); at(15.02, 4.7, 0.28); at(15.24, 4.4, 0.18);
  for (const [dx, dz] of [[0, 1], [0, -1], [1, 0], [-1, 0]] as const) {
    const p = (u: number, y: number, o: number): [number, number, number] => [dx * o + (dz ? u : 0), y, 80 + dz * o + (dx ? u : 0)], q = (w: number, h: number, t: number): [number, number, number] => (dz ? [w, h, t] : [t, h, w]);
    // Porta em arco nas faces norte e sul; nichos nas outras.
    const door = dz !== 0; b.deco(p(0, 2.25, 1.97), q(1.5, 2.7, 0.1), 'concrete', { tint: 0xd2cdc0 }); b.deco(p(0, 2.05, 2.0), q(1.1, 2.3, 0.1), door ? 'wood' : 'concreteDark', { tint: door ? 0x6a4a34 : 0x9a968c }); b.deco(p(0, 3.72, 1.99), q(0.34, 0.4, 0.16), 'concrete', { tint: 0xd2cdc0 });
    if (door) { b.deco(p(0, 2.05, 2.06), q(0.03, 2.3, 0.02), 'flat', { tint: 0x15120f, unlit: true }); for (const k of [-0.28, 0.28]) for (const y of [1.45, 2.55]) b.deco(p(k, y, 2.06), q(0.36, 0.8, 0.03), 'wood', { tint: 0x7c5840, unlit: true }); b.deco(p(0.1, 2.0, 2.08), q(0.04, 0.16, 0.05), 'metalFlat', { tint: 0xb0904a, unlit: true }); }
    // Janelas estreitas no fuste.
    for (const y of [6.3, 8.7]) { b.deco(p(0, y, 1.8), q(0.9, 1.6, 0.12), 'concrete', { tint: 0xd2cdc0 }); b.deco(p(0, y, 1.84), q(0.6, 1.3, 0.1), 'windowDark', { unlit: true }); b.deco(p(0, y, 1.89), q(0.04, 1.3, 0.03), 'flat', { tint: 0xd8d2c4, unlit: true }); b.deco(p(0, y - 0.86, 1.88), q(1.1, 0.12, 0.26), 'concrete', { tint: 0xd2cdc0 }); }
    for (let i = 0; i < 9; i++) b.deco(p(-1.96 + i * 0.49, 14.62, 1.98), q(0.2, 0.2, 0.24), 'concrete', { tint: 0xd2cdc0, unlit: true });
    // Venezianas da sineira.
    b.deco(p(0, 16.6, 1.44), q(1.7, 1.9, 0.08), 'concreteDark', { tint: 0x5a5852 }); for (let i = 0; i < 8; i++) b.deco(p(0, 15.8 + i * 0.22, 1.5), q(1.6, 0.05, 0.14), 'wood', { tint: 0x6f5e4c, unlit: true });
  }
  at(16.5, 2.9, 2.4, 'stone'); for (const sx of [-1, 1]) for (const sz of [-1, 1]) b.deco([sx * 1.4, 16.5, 80 + sz * 1.4], [0.36, 2.4, 0.36], 'concrete'); at(17.8, 3.4, 0.24);
  for (let i = 0; i < 10; i++) b.deco([0, 18.05 + i * 0.26, 80], [3.2 - i * 0.3, 0.27, 3.2 - i * 0.3], 'paintedSteel', { tint: 0x4a6a60 });
  b.cyl([0, 21.3, 80], 0.1, 1.6, 'metalFlat', { tint: 0x2c2f31, collider: 'none' }); b.cyl([0, 20.8, 80], 0.34, 0.3, 'metalFlat', { tint: 0xb0904a, collider: 'none' });
}

/** Praça: faixas de pedra no piso, café, ornamentos e pedras. */
function squareDetails(b: LevelBuilder): void {
  const T = 0xb9ab94, D = 0x8d8a82;
  for (const x of [-20, -11, 11, 20]) b.deco([x, 0.103, 82], [0.6, 0.012, 47.6], 'concreteWorn', { tint: T, castShadow: false }); for (const z of [64.4, 70.2, 89.8, 95.6]) b.deco([-1, 0.106, z], [62, 0.012, 0.6], 'concreteWorn', { tint: T, castShadow: false });
  b.cyl([0, 0.105, 80], 16.4, 0.016, 'concreteWorn', { collider: 'none', tint: D, castShadow: false }); b.cyl([0, 0.11, 80], 15.2, 0.018, 'pavers', { collider: 'none', tint: 0xc9b8a4, castShadow: false }); b.cyl([0, 0.115, 80], 11.6, 0.02, 'concreteWorn', { collider: 'none', tint: T, castShadow: false });
  // Canaletas e tampas.
  for (const x of [-31.6, 22]) { b.deco([x, 0.103, 82], [0.36, 0.012, 46], 'concreteDark', { castShadow: false }); for (let i = 0; i < 22; i++) b.deco([x, 0.11, 60 + i * 2.05], [0.24, 0.01, 1.7], 'metalFlat', { tint: 0x3a3f41, unlit: true, castShadow: false }); }
  for (const [x, z] of [[-4.6, 66.4], [17.4, 92.8], [-17.6, 98], [6.6, 59.4], [-29.4, 69.6], [2, 53]] as const) b.prop('manhole', x, z < 58 ? -0.06 : 0.04, z, x * 9);
  // Café na calçada da arcada.
  for (const [x, z] of [[-29.4, 88.6], [-29.2, 92.4], [-26.2, 90.2], [-29.2, 97], [-26.4, 98.6]] as const) {
    b.prop('cafe_table', x, 0.1, z, x * 20); for (const a of [20, 150, 265]) { const r = ((a + z * 11) * Math.PI) / 180; b.prop('cafe_chair', x + Math.sin(r) * 0.72, 0.1, z + Math.cos(r) * 0.72, a + z * 11 + 180); }
    b.cyl([x, 1.45, z], 0.05, 2.7, 'metalFlat', { collider: 'none', tint: 0x8a8d8c, unlit: true }); const c = z > 91 && z < 96 ? 0x2f5f63 : 0xa8432c;
    for (let i = 0; i < 8; i++) { const a = (i * Math.PI) / 4; b.deco([x + Math.sin(a) * 0.62, 2.56, z + Math.cos(a) * 0.62], [1.02, 0.02, 1.3], 'flat', { ry: a, rx: 0.32, tint: i % 2 ? 0xe2dac6 : c, unlit: true }); }
  }
  // Vasos, jardineiras e trepadeiras de floreira.
  for (let z = 61.2; z < 103; z += 8.8) b.prop('potted_plant_02', -32.2, 0.1, z, z * 40, 1.15);
  for (const [x, z, r] of [[-5.4, 75.4, 0], [5.4, 75.4, 0], [-5.4, 84.6, 0], [5.4, 84.6, 0], [22.6, 63, 90], [22.6, 85.6, 90], [22.6, 94, 90]] as const) { b.prop('planter_box_02', x, 0.1, z, r, 1.15); for (const k of [-0.34, 0.34]) b.prop(x < 0 ? 'flowers_gazania' : x > 20 ? 'flowers_violet' : 'flowers_yellow', x + (r ? 0 : k), 0.48, z + (r ? k : 0), k * 300 + x * 20, 0.72); }
  // Jardim de pedras em volta das árvores do lado oeste.
  for (const [x, z] of [[-26, 66], [-26, 94]] as const) { const S = z > 80 ? -1 : 1; b.prop('boulder_b', x + 1.9, 0.02, z - 1.2 * S, z * 7, 0.62); b.prop('rock_a', x + 2.4, 0.02, z + 0.6 * S, 40, 0.38); b.prop('boulder_c', x + 1.2, 0.08, z + 1.7 * S, 110, 0.9); b.prop('rock_c', x - 1.6, 0.04, z + 1.2 * S, 200, 0.3); for (let i = 0; i < 6; i++) { const a = i * 1.05 + z; b.prop('grass_tuft', x + 1.6 + Math.sin(a) * 0.9, 0.1, z + Math.cos(a) * 1.4, i * 61, 0.8); } }
  // Escombros junto às barricadas.
  for (const [x, z, k] of [[-6.6, 58.6, 0.34], [7.4, 58.3, 0.28], [-19.4, 88.6, 0.3], [21.6, 75.8, 0.26], [-4.8, 61.4, 0.2]] as const) { b.prop('rock_b', x, 0.06, z, x * 30, k); b.prop('boulder_c', x + 0.8, 0.08, z + 0.35, x * 50, k * 1.4); b.prop('rock_c', x - 0.6, 0.06, z + 0.5, z * 30, k * 0.6); }
}

/** Avenida do Relógio: praça da torre ao sul (x -38..38, z 50..106). */
export function clockSquare(b: LevelBuilder): void {
  b.floor(-60, 62, 60, 122, 'asphalt'); b.block(-38, 0, 58, 38, 0.1, 106, 'pavers');
  building(b, -44, 40, -24.6, 53.6, 3, { mat: 'brickPale', trim: 0xd9d2c0, shops: true }, 's'); building(b, 24.6, 40, 44, 53.6, 4, { mat: 'plasterRose', trim: 0xe2d6c6, shops: true }, 's');
  building(b, -54, 53.6, -38, 78, 4, { mat: 'plasterOchre', trim: 0xe0d8c6, shops: false }, 'e'); building(b, -54, 78, -38, 108, 5, { mat: 'plasterBlue', trim: 0xe3e6e4, shops: false }, 'e');
  building(b, 38, 53.6, 54, 80, 5, { mat: 'brick', trim: 0xd8d2c4, shops: false }, 'w'); building(b, 38, 80, 54, 108, 4, { mat: 'plasterOchre', trim: 0xe6dcc6, shops: false }, 'w');
  building(b, -38, 106.4, -9, 120, 4, { mat: 'concrete', trim: 0x9da2a0, shops: true }, 'n'); building(b, -9, 106.4, 13, 122, 6, { mat: 'brickPale', trim: 0xd9d2c0, shops: true }, 'n'); building(b, 13, 106.4, 38, 120, 4, { mat: 'plasterRose', trim: 0xe2d6c6, shops: true }, 'n');
  // Torre do relógio.
  for (const [s, h] of [[9, 0.28], [7.4, 0.56], [5.8, 0.84]] as const) b.box([0, h / 2 + 0.1, 80], [s, h, s], 'concrete');
  b.box([0, 7.9, 80], [3.6, 14, 3.6], 'brickPale'); for (const sx of [-1, 1]) for (const sz of [-1, 1]) b.deco([sx * 1.75, 7.9, 80 + sz * 1.75], [0.5, 14.1, 0.5], 'stone'); b.box([0, 2.55, 80], [3.9, 3.4, 3.9], 'stone');
  clockTower(b);
  for (const [dx, dz] of [[0, 1], [0, -1], [1, 0], [-1, 0]] as const) {
    const at = (o: number): [number, number, number] => [dx * o, 12.7, 80 + dz * o];
    b.cyl(at(1.84), 3.1, 0.14, 'metalFlat', { collider: 'none', rx: dz ? Math.PI / 2 : 0, rz: dx ? Math.PI / 2 : 0, tint: 0x4a4238 }); b.cyl(at(1.88), 2.76, 0.14, 'flat', { collider: 'none', rx: dz ? Math.PI / 2 : 0, rz: dx ? Math.PI / 2 : 0, tint: 0xe8e4d4 });
    const mark = (a: number, rad: number, len: number, t: number, o = 1.955): void => {
      const u = Math.sin(a) * rad, w = Math.cos(a) * rad, sgn = dz || -dx;
      b.deco([dx * o + (dz ? u * sgn : 0), 12.7 + w, 80 + dz * o + (dx ? u * sgn : 0)], dz ? [t, len, 0.02] : [0.02, len, t], 'flat', { tint: 0x1c1f20, unlit: true, castShadow: false, ...(dz ? { rz: -a * sgn } : { rx: a * sgn }) });
    };
    for (let i = 0; i < 12; i++) mark((i * Math.PI) / 6, 1.14, i % 3 ? 0.2 : 0.32, i % 3 ? 0.05 : 0.09); mark(Math.PI / 2, 0.32, 0.7, 0.1, 1.965); mark(0.02, 0.45, 1.02, 0.07, 1.975);
  }
  // Arcada oeste: caminho coberto.
  b.block(-37.9, 4.2, 58, -32.6, 4.6, 104, 'concrete'); for (let z = 59; z <= 103; z += 4.4) { b.box([-33, 2.15, z], [0.7, 4.1, 0.7], 'stone'); b.deco([-33, 0.35, z], [0.9, 0.5, 0.9], 'concrete'); b.deco([-33, 3.86, z], [0.86, 0.16, 0.86], 'concrete'); b.deco([-33, 4.06, z], [1.0, 0.24, 1.0], 'concrete'); } b.deco([-32.7, 4.9, 81], [0.2, 0.7, 46], 'concrete');
  for (const z of [64, 77, 90, 100]) b.light([-35.4, 3.9, z], 0xffe2b8, 40, { kind: 'spot', angle: 70, range: 8 });
  // Mercado coberto a leste.
  b.block(23, 4.6, 63, 37.9, 4.8, 95, 'corrugated'); for (let z = 64; z <= 94; z += 6) for (const x of [23.4, 30.4]) b.box([x, 2.35, z], [0.3, 4.5, 0.3], 'paintedSteel', { tint: 0x35504c });
  const T = [0x9c3a24, 0x2f5f63, 0xb08032, 0x47684a];
  for (let i = 0; i < 5; i++) { stall(b, 27, 66 + i * 6, true, T[i % 4] ?? 0x9c3a24, 0.1); stall(b, 34.4, 67.4 + i * 6, true, T[(i + 2) % 4] ?? 0x2f5f63, 0.1); }
  for (const z of [70, 80, 90]) b.light([30.4, 4.3, z], 0xffe2b8, 90, { kind: 'spot', angle: 72, range: 10 });
  // Jardins, bancos e barricadas.
  for (const [x, z, w, d] of [[-14, 68, 9, 2.4], [14, 68, 9, 2.4], [-14, 92, 9, 2.4], [14, 92, 9, 2.4], [-22, 80, 2.4, 9], [16.5, 80, 2.4, 7]] as const) planter(b, x, z, w, d, 0.1);
  for (const [x, z] of [[-14, 72.6], [14, 73], [-14, 87], [13.6, 87], [-26, 66], [-26, 94]] as const) bareTree(b, x, z, rnd(6, 8), 0.1);
  for (const [x, z, r] of [[-8, 72, 0], [8, 72, 0], [-8, 88.4, 180], [8, 88.4, 180], [-19.4, 78, 90], [-19.4, 82, 90], [-28.6, 86, -90], [-28.6, 73, -90]] as const) b.prop('bench', x, 0.1, z, r);
  sandbags(b, -3, 62, 3.7, true); sandbags(b, 4.4, 63, 3.1, true); sandbags(b, -18, 86.6, 3.1, false); sandbags(b, 20.6, 74, 3.1, false);
  for (const [x, z, r] of [[-7.4, 57, 5], [-5.6, 56.8, -4], [6, 56.4, 8], [9.4, 97.4, 0], [-9.6, 97, 5]] as const) b.prop('concrete_road_barrier_02', x, z < 58 ? 0 : 0.1, z, r);
  for (const [x, z, r] of [[-20, 56, 86], [19, 56, 94], [-24, 101, 80], [25, 101, 98]] as const) b.prop('covered_car', x, z < 58 ? 0 : 0.1, z, r, 1.03);
  b.box([20.4, 1.75, 98.6], [2.5, 2.7, 6], 'paintedSteel', { tint: 0x5c6d5a, ry: 0.5 }); b.deco([20.4, 0.55, 98.6], [2.3, 0.9, 4.8], 'rubber', { ry: 0.5 });
  for (const [x, z] of [[-9, 62], [9.6, 62], [-28.6, 80], [21.6, 90], [-9, 99], [9, 101]] as const) b.prop('street_lamp_01', x, 0.1, z, x > 0 ? 90 : -90, 1.25);
  b.box([-20, 1.4, 62.4], [3, 2.6, 2.4], 'paintedSteel', { tint: 0x2f5f63 }); b.deco([-20, 2.85, 62.4], [3.5, 0.3, 2.9], 'paintedSteel', { tint: 0xb9b6a8 }); b.prop('shutter_window', -20, 0.6, 63.75, 0);
  b.prop('trash_can', -30.8, 0.1, 71, 90).prop('trashbag', -30.8, 0.1, 72, 0).prop('hydrant', 11, 0.1, 60, 0).prop('utility_box_02', -36.8, 0.1, 84, 90).prop('industrial_pastic_container', 36.8, 0.1, 97, -90, 1.8).prop('ammo_crate', -36, 0.1, 60, 10).prop('trashbag', 31, 0.1, 96.6, 0);
  b.enemy('scout', 'praca', -5, 0.1, 70, 180, [[-7, 66], [6, 66]]).enemy('scout', 'praca', -30, 0.1, 74, 180, [[-35, 62], [-35, 88]]).enemy('scout', 'praca', 30.6, 0.1, 74, 180, [[30.6, 65], [30.6, 88]]).enemy('heavy', 'praca', 9, 0.1, 76, 180, [[9, 70], [9, 85]]).enemy('scout', 'praca', -11, 0.1, 80, 180, [[-11, 74], [-10, 86]]);
  squareDetails(b);
  b.pickup('ammo', -35.6, 0.1, 101).pickup('health', 35.6, 0.1, 64.6).pickup('ammo', 17, 0, 54.6);
}

/** Avenida do Relógio: canteiro de obra a leste do cruzamento (x 11..30, z 7..22). Não sorteia. */
export function buildingLot(b: LevelBuilder): void {
  b.floor(11, 7.2, 29.9, 21.9, 'gravel', 0.03, 0.03);
  // Tapume com sapatas; o vão central e a ponta sul dão passagem.
  const panels = (x0: number, z0: number, x1: number, z1: number): void => {
    b.wall(x0, z0, x1, z1, 0, 2.3, 'corrugatedTint', { t: 0.08, tint: 0x7fc4b4 });
    const ax = x1 - x0 > z1 - z0, len = ax ? x1 - x0 : z1 - z0, n = Math.round(len / 2.2);
    b.deco([(x0 + x1) / 2, 2.34, (z0 + z1) / 2], ax ? [len, 0.1, 0.14] : [0.14, 0.1, len], 'paintedSteel', { tint: 0xd8752a });
    for (let i = 0; i <= n; i++) { const o = (i / n) * len, x = ax ? x0 + o : x0, z = ax ? z0 : z0 + o; b.deco([x, 1.16, z], [0.1, 2.3, 0.1], 'wood', { tint: 0xc8b490 }); b.deco([x, 0.12, z], ax ? [0.34, 0.24, 0.7] : [0.7, 0.24, 0.34], 'concrete'); }
  };
  panels(11, 7.4, 11, 12.4); panels(11, 15.6, 11, 19.4); panels(11.1, 7.4, 14.6, 7.4);
  // Barracão da obra e andaime na empena.
  b.container(14.6, 0.03, 20.5, 0xb5652a); b.deco([14.6, 1.6, 19.27], [1.5, 0.7, 0.05], 'windowDark', { unlit: true }); b.deco([14.6, 1.6, 19.29], [1.66, 0.06, 0.06], 'flat', { tint: 0xdcdad0 });
  scaffold(b, 20.4, 0.03, 21.1, 2, 's'); scaffold(b, 28.9, 0.03, 13, 4, 'w');
  // Cobertura dentro do canteiro: blocos, tubos de concreto, bobina e material.
  for (const [x, z, r] of [[18.6, 7.3, 0], [20.8, 7.4, 4], [25.4, 9.6, 90]] as const) b.prop('concrete_road_barrier_02', x, 0.03, z, r);
  for (const [x, y] of [[14.2, 0.53], [15.24, 0.53], [14.72, 1.43]] as const) { b.cyl([x, y, 10.6], 1, 2.4, 'concrete', { rx: Math.PI / 2, collider: 'none' }); for (const k of [-1.205, 1.205]) b.cyl([x, y, 10.6 + k], 0.74, 0.02, 'flat', { rx: Math.PI / 2, collider: 'none', tint: 0x1c1f20 }); }
  b.clip(13.7, 0, 9.4, 15.74, 1.05, 11.8, 'world'); b.clip(14.3, 1.05, 9.4, 15.14, 1.93, 11.8, 'world');
  spool(b, 24.2, 16.2, 1.5, true, 0x2b3134, 0.03); pallets(b, 18.6, 16.6, 6, 0.03);
  for (const [x, z, n] of [[21.2, 12.4, 3], [25.6, 13.4, 4]] as const) { pallets(b, x, z, 1, 0.03); for (let i = 0; i < n; i++) for (const k of [-0.28, 0.28]) b.prop('cement_bag', x + k, 0.2 + i * 0.17, z, 90 + (i % 2) * 8, 1.15); b.clip(x - 0.6, 0.03, z - 0.5, x + 0.6, 0.2 + n * 0.17, z + 0.5, 'world'); }
  b.container(27.9, 0.03, 19.4, 0x4f6a78, { alongZ: true });
  for (const [x, z] of [[11.6, 12.2], [11.6, 15.8], [16.4, 7.5], [23, 7.7]] as const) cone(b, x, z, 0.03);
  b.prop('barrel_03', 17.9, 0.03, 20.9, 0).prop('barrel_01', 18.5, 0.03, 21.3, 40).prop('portable_generator', 23, 0.03, 20.8, 10).prop('hand_truck', 11.7, 0.03, 18.6, 80);
  // Viela e quintal que levam ao canteiro pelo sul.
  b.prop('trashbag', 13.4, 0.02, 33.5, 20).prop('trashbag', 14.1, 0.02, 33.4, 70).prop('aircon', 18, 2.9, 33.2, 0).prop('barrel_01', 20.8, 0.02, 35.5, 0).prop('old_tyre', 23.4, 0.02, 33.6, 0);
}

/** Complexo Ícaro: garagem subterrânea ao sul (x -32..32, z 28..66). */
export function garage(b: LevelBuilder): void {
  const H = 4.2;
  b.floor(-32, 28.2, 32, 66, 'concreteWorn'); b.block(-32.2, H, 28.2, 32.2, H + 0.3, 66.2, 'concreteDark');
  b.wall(-32, 28.2, -32, 66, 0, H, 'concrete', { t: 0.4 }); b.wall(32, 28.2, 32, 66, 0, H, 'concrete', { t: 0.4 }); b.wall(-32, 66, 32, 66, 0, H, 'concrete', { t: 0.4 }); b.wall(-32, 28.1, -2.2, 28.1, 3.4, H - 3.4, 'concrete'); b.wall(2.2, 28.1, 32, 28.1, 3.4, H - 3.4, 'concrete'); b.block(-2.2, 3.4, 28, 2.2, H, 28.3, 'concrete');
  for (const x of [-24, -12, 0, 12, 24]) for (const z of [36, 46, 56]) { if (x === 0 && z === 36) continue; b.box([x, H / 2, z], [0.8, H, 0.8], 'concrete'); b.deco([x, 0.7, z], [0.86, 1.4, 0.86], 'paintedSteel', { tint: 0xd0a020 }); }
  for (let x = -30; x <= 30; x += 3) for (const z of [33.4, 62.6]) if (Math.abs(x) > 5) b.deco([x, 0.006, z], [0.1, 0.012, 5], 'flat', { tint: 0xd9d4c4 });
  for (const [x, z, r] of [[-28.4, 33, 2], [-22.6, 33, -3], [-16.6, 33.2, 181], [13.6, 33, 1], [22.6, 33.2, 178], [-25.5, 62.4, 0], [-13.4, 62.6, 182], [10.6, 62.4, 0], [16.6, 62.6, 3], [-4, 50, 82], [18, 47, 95]] as const) b.prop('covered_car', x, 0, z, r);
  truck(b, -20, 48.4, false, true, 8.4); truck(b, 27.6, 48, true, false, 8.4);
  // Rampa bloqueada e guarita.
  b.block(20, 0, 65.4, 30, 3.4, 65.8, 'shutter', { collider: 'none' }); b.deco([25, 3.6, 65.6], [10.4, 0.4, 0.4], 'paintedSteel', { tint: 0xc79a22 });
  b.box([5.4, 0.55, 42], [3.2, 1.1, 2.4], 'paintedSteel', { tint: 0x8d9aa0 }); b.deco([5.4, 1.75, 42], [3.1, 1.3, 2.3], 'glass', { unlit: true, castShadow: false }); b.deco([5.4, 2.5, 42], [3.6, 0.2, 2.8], 'paintedSteel', { tint: 0x6d7a80 }); b.deco([0, 1.05, 41], [6, 0.1, 0.1], 'flat', { tint: 0xd84a2a }); b.box([3.2, 0.55, 41], [0.3, 1.1, 0.3], 'paintedSteel', { tint: 0xd0a020 });
  for (const [x, z, r] of [[-3, 37.4, 4], [3, 37.2, -5], [8, 52, 90], [-9, 41, 0], [-28, 56, 0]] as const) b.prop('concrete_road_barrier_02', x, 0, z, r);
  b.crate(-30, 0, 41, 1.3, 0.1).crate(-30.2, 0, 42.6, 1.2, 0.2).crate(8.6, 0, 58.6, 1.2, 0.3).crate(29.8, 0, 38.6, 1.3, 0.2).crate(12, 0, 41, 1.2, 0.2); b.prop('barrel_03', 30.6, 0, 56, 0).prop('barrel_01', 30.8, 0, 56.9, 0).prop('utility_box_02', -31.4, 0, 52, 90).prop('utility_box_01', -31.4, 0, 53.4, 90).prop('portable_generator', -6.6, 0, 58, 40).prop('wetfloorsign_01', -1.4, 0, 45, 0).prop('trash_can', 6, 0, 29.2, 0).prop('ammo_crate', -30.6, 0, 30, 0);
  for (const z of [31, 44, 59]) b.pipe([-31.6, 3.8, z], [31.6, 3.8, z], 0.36, z === 44 ? 0xc8641e : 0x8b989d);
  for (const x of [-26, -13, 13, 26]) for (const z of [41, 51, 61]) b.tube(x, H, z, true, rnd() < 0.25 ? 0xffdcb4 : 0xe4f1ff, 80, 1.8, { flicker: rnd() < 0.18 }); for (const z of [32, 47, 60]) b.tube(0, H, z, false, 0xe4f1ff, 80);
  for (const x of [-3, 3]) b.deco([x, 3, 28.42], [0.4, 0.16, 0.1], 'glowRed', { unlit: true, castShadow: false });
  b.enemy('scout', 'start', -8, 0, 44, 180, [[-10, 38.6], [-9, 58]]).enemy('scout', 'start', 12, 0, 38, 180, [[2, 40], [24, 38.4]]).enemy('heavy', 'start', 1, 0, 33, 180, [[-6, 33], [8, 33]]).enemy('scout', 'start', -27, 0, 45, 180, [[-28, 38], [-27, 44]]);
  b.pickup('ammo', -30.4, 0, 60).pickup('armor', 30.4, 0, 30.4).pickup('health', -10, 0, 30);
}

/** Complexo Ícaro: estufa e ala de contenção a leste (x 32..68, z -30..28). */
export function containmentWing(b: LevelBuilder): void {
  const H = 4.4, W = 'labWall' as const;
  b.floor(32.2, -30, 68, 28, 'labFloor'); b.block(32.2, H, -30.2, 68.2, H + 0.25, 28.2, W);
  b.wall(32, -30, 32, 28, 3.6, H - 3.6, 'concrete', { t: 0.4 }); b.wall(68, -30, 68, 28, 0, H, 'concrete', { t: 0.4 }); b.wall(32, -30, 68, -30, 0, H, 'concrete', { t: 0.4 }); b.wall(32, 28, 68, 28, 0, H, 'concrete', { t: 0.4 });
  // Estufa: canteiros sob luz de cultivo.
  b.wall(32.2, 7, 68, 7, 0, H, W, { t: 0.2, gaps: [{ a: 3, b: 5, y1: 2.6 }, { a: 9, b: 17, y0: 1, y1: 2.6 }, { a: 20, b: 28, y0: 1, y1: 2.6 }, { a: 31, b: 33, y1: 2.6 }] });
  for (let i = 0; i < 4; i++) {
    const x = 39 + i * 7.4;
    b.box([x, 0.4, 18], [1.5, 0.8, 13], 'metalFlat', { tint: 0x9fb0b6 }); b.deco([x, 0.82, 18], [1.3, 0.06, 12.8], 'grass', { tint: 0x9a7a5a });
    for (let k = 0; k < 7; k++) b.prop(k % 2 ? 'bush_c' : 'bush_a', x + rnd(-0.1, 0.1), 0.8, 12.6 + k * 1.8, rnd(0, 360), rnd(0.5, 0.72));
    b.deco([x, 3, 18], [0.5, 0.08, 12], 'flat', { tint: 0x2c3438 }); b.deco([x, 2.95, 18], [0.3, 0.04, 11.8], 'glowWhite', { unlit: true, castShadow: false, tint: 0xf0c4ff }); for (const z of [13.6, 18, 22.4]) b.light([x, 2.8, z], 0xe8b4ff, 20);
    for (const z of [12.2, 23.8]) b.deco([x, 3.7, z], [0.04, 1.4, 0.04], 'metalFlat', { tint: 0x55595a, unlit: true });
  }
  for (let i = 0; i < 3; i++) { b.cyl([65.8, 1.4, 12 + i * 5], 2, 2.8, 'paintedSteel', { tint: 0xb9c4c8 }); b.pipe([65.8, 3.2, 12 + i * 5], [40, 3.9, 12 + i * 5], 0.12, 0x5f8f6a); }
  labBench(b, 50, 9, 5); b.prop('industrial_microscope', 49, 0.94, 9, 0).prop('medical_box', 51, 0.94, 9, 20).prop('trash_can', 33.4, 0, 27, 90).prop('industrial_storage_cart', 35.4, 0, 22, 90);
  // Celas de contenção: três de cada lado do corredor central.
  b.wall(32.2, -7, 68, -7, 0, H, W, { t: 0.2, gaps: [{ a: 1.4, b: 3.4, y1: 2.6 }, { a: 16, b: 20, y1: 2.8 }, { a: 30, b: 32, y1: 2.6 }] });
  for (const s of [-1, 1]) {
    const x0 = s < 0 ? 38.6 : 55.6, x1 = s < 0 ? 44.6 : 61.6, front = s < 0 ? x1 : x0;
    for (let i = 0; i < 4; i++) b.wall(x0, -9.4 - i * 6, x1, -9.4 - i * 6, 0, H, 'labSteel', { t: 0.24, gaps: i === 0 || i === 3 ? [] : [{ a: 2.2, b: 3.8, y1: 2.3 }] });
    b.wall(s < 0 ? x0 : x1, -27.4, s < 0 ? x0 : x1, -9.4, 0, H, 'labSteel', { t: 0.24, gaps: [{ a: 14, b: 15.8, y1: 2.3 }] });
    for (let i = 0; i < 3; i++) {
      const z = -12.4 - i * 6;
      b.wall(front, z - 3, front, z + 3, 0, H, 'labSteel', { t: 0.24, gaps: [{ a: 0.4, b: 3.4, y0: 0.8, y1: 2.8, bare: true }, { a: 4, b: 5.6, y1: 2.4 }] });
      b.deco([front, 1.8, z - 1.1], [0.05, 2, 3], 'glass', { unlit: true, castShadow: false }); b.deco([front - s * 0.16, 3.2, z], [0.06, 0.12, 2.4], i === 1 ? 'glowRed' : 'glowCyan', { unlit: true, castShadow: false });
      const cx = (x0 + x1) / 2 + s * 1.4;
      b.cyl([cx, 0.15, z - 1.4], 1.7, 0.3, 'metalFlat', { tint: 0x5d676b }); b.cyl([cx, 1.6, z - 1.4], 1.4, 2.6, 'glass', { collider: 'world', unlit: true, castShadow: false }); b.cyl([cx, 1.6, z - 1.4], 0.5, 2.2, i === 1 ? 'glowRed' : 'glowCyan', { collider: 'none', unlit: true, castShadow: false, tint: i === 1 ? 0xa03020 : 0x3f9fb8 }); b.cyl([cx, 3, z - 1.4], 1.7, 0.3, 'metalFlat', { tint: 0x5d676b, collider: 'none' });
      b.light([(x0 + x1) / 2, 3.6, z], i === 1 ? 0xff5a3c : 0x9fe0ff, 20);
    }
  }
  for (const z of [-13, -21]) { b.box([50, 0.65, z], [1.8, 1.3, 1.1], 'paintedSteel', { tint: 0x8d9aa0 }); b.deco([50, 0.9, z + 0.56], [1.2, 0.06, 0.02], 'glowAmber', { unlit: true, castShadow: false }); }
  for (let i = 0; i < 5; i++) serverRack(b, 47 + i * 0.74, -29.3, 's'); labBench(b, 34.4, -20, 6, false); b.prop('drawer_cabinet', 67.4, 0, -12, -90).prop('steel_frame_shelves_01', 67.5, 0, -16, -90).prop('steel_frame_shelves_01', 67.5, 0, -18, -90).prop('medical_box', 34.4, 0.94, -21, 90).prop('classic_laptop', 34.4, 0.94, -18.6, 90).prop('ammo_crate', 66.8, 0, -28.6, 0);
  // Corredor entre as duas alas.
  b.crate(43, 0, 0, 1.2, 0.2).crate(57, 0, 1.6, 1.3, 0.1); b.prop('concrete_road_barrier_02', 50, 0, 0.4, 90).prop('industrial_storage_cart', 61, 0, -4.6, 10).prop('utility_box_02', 67.4, 0, 2, -90).prop('barrel_03', 66.9, 0, 5.6, 0);
  for (const x of [37, 44, 51, 58, 65]) b.tube(x, H, 0, true, 0xe4f1ff, 32); for (const z of [-11, -17, -23]) b.tube(50, H, z, false, 0xe4f1ff, 34); for (const x of [35, 65]) for (const z of [-13, -25]) b.tube(x, H, z, false, 0xe4f1ff, 26);
  b.enemy('scout', 'quar', 47, 0, 0, 90, [[36, 3], [62, 0]]).enemy('scout', 'quar', 42.6, 0, 20, 90, [[42.6, 10.4], [42.6, 26]]).enemy('heavy', 'quar', 50, 0, -10, 180, [[50, -9], [50, -25]]).enemy('scout', 'quar', 63.6, 0, -16, 90, [[64, -9], [64, -27]]).enemy('scout', 'quar', 57.4, 0, 20, 90, [[57.4, 10.4], [57.4, 26]]).enemy('marksman', 'quar', 53, 0, -26, 180);
  b.pickup('ammo', 66.6, 0, 26).pickup('health', 42, 0, -25.6).pickup('armor', 58.4, 0, -14.4).pickup('ammo', 34, 0, -28.8);
}

/** Cais Morto: portaria, tanques de combustível e administração ao sul (x -28..44, z 42..98). */
export function portGate(b: LevelBuilder): void {
  b.block(-28, -4, 42, 44, 0, 98, 'asphaltWet'); b.block(-29, -4, 42, -28, 0.02, 98, 'concrete'); b.deco([-27.4, 0.012, 70], [0.3, 0.02, 56], 'flat', { tint: 0xd8b23a }); b.clip(-29.1, 0, 42, -28.7, 1.4, 98);
  fence(b, 44, 42, 44, 98); fence(b, -28, 98, 44, 98); for (let z = 48; z < 98; z += 8) { b.cyl([-28.4, 0.3, z], 0.4, 0.6, 'metalFlat', { tint: 0x2b2f30 }); b.cyl([-28.4, 0.62, z], 0.6, 0.12, 'metalFlat', { tint: 0x2b2f30, collider: 'none' }); }
  // Pórtico da portaria com cabines.
  b.block(14, 5.2, 78, 40, 5.7, 88, 'paintedSteel', { tint: 0xb9bdb6 }); b.deco([27, 5.45, 77.95], [26.2, 0.6, 0.1], 'paintedSteel', { tint: 0x9c3f2c }); b.deco([27, 5.45, 88.05], [26.2, 0.6, 0.1], 'paintedSteel', { tint: 0x9c3f2c });
  for (const x of [15, 23, 31, 39]) for (const z of [79.4, 86.6]) b.box([x, 2.6, z], [0.4, 5.2, 0.4], 'paintedSteel', { tint: 0x5a6360 });
  for (const x of [19, 27, 35]) { b.box([x, 0.12, 83], [2.2, 0.24, 8], 'concrete'); b.box([x, 0.8, 83], [1.6, 1.15, 2.6], 'paintedSteel', { tint: 0x2f5676 }); b.deco([x, 1.95, 83], [1.5, 1.15, 2.5], 'glass', { unlit: true, castShadow: false }); b.deco([x, 2.6, 83], [1.9, 0.16, 3], 'paintedSteel', { tint: 0xd8d8d0 }); b.deco([x - 3.6, 1.05, 80], [4.6, 0.1, 0.1], 'flat', { tint: 0xd84a2a }); b.light([x - 4, 5, 83], 0xffe2b8, 50, { kind: 'spot', angle: 70, range: 10 }); }
  truck(b, 23.1, 68.4, true); truck(b, 14, 60, true); truck(b, 5.6, 86, false, false);
  // Tanques com bacia de contenção.
  for (const [x, z] of [[-20, 56], [-9, 56], [-20, 67], [-9, 67]] as const) { b.cyl([x, 3.4, z], 7.4, 6.8, 'paintedSteel', { tint: 0xc4c6bd }); b.cyl([x, 6.95, z], 7.7, 0.3, 'metalFlat', { tint: 0x8a8f8c, collider: 'none' }); b.cyl([x, 1.4, z], 7.46, 0.4, 'paintedSteel', { tint: 0x9c3f2c, collider: 'none' }); }
  b.wall(-26, 50.4, -3, 50.4, 0, 0.9, 'concrete', { gaps: [{ a: 9.6, b: 13 }] }); b.wall(-26, 72.6, -3, 72.6, 0, 0.9, 'concrete', { gaps: [{ a: 9.6, b: 13 }] }); b.wall(-3, 50.4, -3, 72.6, 0, 0.9, 'concrete', { gaps: [{ a: 9, b: 13 }] }); b.wall(-26, 50.4, -26, 72.6, 0, 0.9, 'concrete', { gaps: [{ a: 9, b: 13 }] });
  b.pipe([-20, 0.5, 61.5], [-9, 0.5, 61.5], 0.3, 0xb08032); b.pipe([-3, 4.6, 61.5], [16, 4.6, 61.5], 0.36, 0xb08032); b.pipe([-3, 5.1, 61.5], [16, 5.1, 61.5], 0.24, 0x8a8f8c); for (const x of [-2.6, 5, 9.6]) b.box([x, 2.3, 61.5], [0.24, 4.6, 0.24], 'paintedSteel', { tint: 0x5a6360 });
  // Administração: entrável.
  b.floor(30, 46, 43.6, 62, 'tilesFloor', 0.04, 0.04); b.room(30, 46, 43.6, 62, 0.04, 3.4, 'plaster', { w: [{ a: 1.4, b: 4.4, y0: 1, y1: 2.4 }, { a: 7, b: 8.8, y1: 2.4 }, { a: 11, b: 14.4, y0: 1, y1: 2.4 }], n: [{ a: 6, b: 7.8, y1: 2.4 }], s: [{ a: 2, b: 6, y0: 1, y1: 2.4 }, { a: 8, b: 9.8, y1: 2.4 }] }, { t: 0.25 });
  b.block(29.6, 3.44, 45.6, 43.9, 3.7, 62.4, 'concrete'); b.wall(30.2, 53, 43.5, 53, 0.04, 3.4, 'plasterClean', { t: 0.15, gaps: [{ a: 3, b: 4.6, y1: 2.3 }, { a: 8, b: 11, y0: 1, y1: 2.2 }] });
  b.prop('metal_office_desk', 35, 0.04, 49, 0).prop('classic_laptop', 35, 0.83, 49, 0).prop('metal_office_desk', 40.6, 0.04, 58, 90).prop('drawer_cabinet', 42.9, 0.04, 49, -90).prop('steel_frame_shelves_01', 42.9, 0.04, 55, -90).prop('television_02', 40.6, 0.83, 58.4, 90).prop('trash_can', 31, 0.04, 61, 90); b.tube(37, 3.42, 49.6, true, 0xffe6c4, 28); b.tube(37, 3.42, 57.6, true, 0xffe6c4, 28);
  // Cobertura.
  b.container(-1, 0, 80, 0x9c3f2c, {}); b.container(-1, 2.6, 80, 0x2f6b6b, {}); b.container(-12, 0, 82, 0x2f5676, { open: true }); b.container(-20, 0, 86, 0xb08032, { alongZ: true }); b.container(5, 0, 50, 0x47684a, { alongZ: true }); b.container(8, 0, 71, 0x868b88, {});
  for (const [x, z, r] of [[30, 74, 0], [32, 74.2, 5], [17, 74, 4], [10, 79, 90], [-6, 90, 0], [-8, 90.3, 4], [24, 48, 92], [24, 50, 88], [0, 66, 90]] as const) b.prop('concrete_road_barrier_02', x, 0, z, r);
  sandbags(b, 24.6, 58.6, 3.1, true); sandbags(b, 9, 46.4, 3.1, true); sandbags(b, -16, 77, 3.1, true); b.crate(40, 0, 66, 1.3, 0.2).crate(41.3, 0, 66.4, 1.1, 0).crate(18.4, 0, 52, 1.3, 0.3).crate(-24, 0, 78, 1.3, 0.1).crate(11.4, 0, 92, 1.3, 0.2).crate(2, 0, 74.6, 1.2, 0.2);
  b.prop('covered_car', 36, 0, 70, 90).prop('covered_car', 40.4, 0, 76, 5).prop('barrel_01', -1.6, 0, 53, 0).prop('barrel_03', -1.4, 0, 54, 0).prop('barrel_01', 28.6, 0, 47.4, 0).prop('old_tyre', 12, 0, 54.6, 0).prop('utility_box_01', 29.4, 0, 60.6, -90).prop('trashbag', 43, 0, 64, 0).prop('small_lpg_tank', -24.6, 0, 49, 0);
  mast(b, 10, 76, 9); mast(b, -14.5, 74.8, 9); mast(b, 27, 64, 9); mast(b, 1, 47, 9); mast(b, 38, 93, 9);
  b.enemy('scout', 'portaria', 17.6, 0, 72, 180, [[10, 73.4], [28, 75.4]]).enemy('scout', 'portaria', -6, 0, 85, -90, [[-16, 90], [2, 90]]).enemy('heavy', 'portaria', 18.4, 0, 56, 180, [[18.4, 65], [18.8, 47]]).enemy('scout', 'portaria', -14.4, 0, 61.6, 180, [[-14.5, 53], [-14.5, 70]]).enemy('scout', 'portaria', 36, 0.04, 56, 90, [[33, 60], [38, 55]]).enemy('marksman', 'portaria', 1.4, 0, 57, 180);
  b.pickup('ammo', -12, 0.1, 82).pickup('health', 42, 0.04, 60.6).pickup('armor', -23.6, 0, 61.6).pickup('ammo', 32, 0.04, 47.4);
}

/** Cais Morto: prancha de embarque e convés do navio (y 3.35). */
export function shipDeck(b: LevelBuilder): void {
  const y = 3.35;
  b.clip(-52, 3.15, -34, -31, y, 36, 'world');
  b.block(-31, -0.3, 17, -28.9, 0, 19.6, 'grate'); b.rail(-31, 19.6, -29, 19.6, 0); b.stairs(-30, 17, '-z', 1.5, 0, y, 6.6, 'grate', { rail: true }); b.block(-31, y - 0.2, 7.6, -29.1, y, 10.4, 'grate'); b.rail(-31, 7.6, -29.1, 7.6, y); b.rail(-29.1, 7.6, -29.1, 10.4, y);
  b.rail(-31.2, -33.8, -31.2, 7.6, y, 0xb9b6a8); b.rail(-31.2, 10.4, -31.2, 35.8, y, 0xb9b6a8); b.rail(-51.7, -33.8, -51.7, 35.8, y, 0xb9b6a8); b.rail(-51.7, -33.8, -31.2, -33.8, y, 0xb9b6a8); b.rail(-51.7, 35.8, -31.2, 35.8, y, 0xb9b6a8);
  b.box([-45, y + 0.6, 14.4], [2.4, 1.2, 1.6], 'paintedSteel', { tint: 0x8f3324 }); b.box([-37.4, y + 0.6, 16.4], [1.6, 1.2, 2.4], 'paintedSteel', { tint: 0x8f3324 }); b.cyl([-49.4, y + 0.55, 12.4], 1.4, 1.1, 'metalFlat', { tint: 0x3a3e40 });
  for (const [x, z] of [[-34, -30], [-48, -31]] as const) { b.cyl([x, y + 0.5, z], 1.2, 1, 'metalFlat', { tint: 0x3a3e40 }); b.box([x, y + 0.4, z + 1.6], [1.6, 0.8, 0.8], 'paintedSteel', { tint: 0x8f3324 }); }
  b.crate(-33.4, y, 0, 1.2, 0.1).crate(-33.6, y, -14, 1.2, 0.3); b.prop('lifebuoy', -41.5, y + 1.4, 19.8, 180).prop('barrel_01', -34, y, 18.8, 0).prop('ammo_crate', -47, y, 19, 0);
  for (const x of [-47, -36]) { b.deco([x, y + 4.3, 19.9], [1, 0.2, 0.3], 'glowWarm', { unlit: true, castShadow: false }); b.light([x, y + 4, 19.2], 0xffcf94, 120, { kind: 'spot', dir: [0, -1, -0.35], angle: 66, range: 16 }); }
  b.enemy('scout', 'navio', -41.4, y, 13, 180, [[-49, 16], [-34, 13]]).enemy('scout', 'navio', -33.4, y, -6, 180, [[-33.4, -24], [-33.4, 4]]).enemy('heavy', 'navio', -42, y, 17, 180).enemy('scout', 'navio', -50, y, 0, 180, [[-50, -28], [-50, 9]]).enemy('marksman', 'navio', -41.4, y, -31.4, 0);
  b.pickup('health', -50, y, 18.6).pickup('ammo', -34, y, 15);
}
