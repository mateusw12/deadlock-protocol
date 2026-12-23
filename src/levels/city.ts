import { LevelBuilder } from './builder';
import { bareTree, building, reseed, rnd, sandbags } from './kit';
import type { LevelDef } from './types';
import { buildingLot, clockSquare } from './zones';

/** Fase 3: avenida sob céu nublado, cruzamento bloqueado, prédio com telhado de comunicação. */
export function city(): LevelDef {
  reseed(37);
  const b = new LevelBuilder();
  // Ruas: avenida ao longo de Z (x -6..6) e travessa em X (z -6..4).
  b.floor(-60, -62, 60, 62, 'asphalt');
  const walk = (x0: number, z0: number, x1: number, z1: number): void => { b.block(x0, 0, z0, x1, 0.14, z1, 'pavers'); };
  walk(-10, 4, -6, 50); walk(6, 4, 10, 50); walk(-10, -50, -6, -6); walk(6, -50, 10, -6); walk(-40, 4, -10, 7); walk(10, 4, 40, 7); walk(-40, -9, -10, -6); walk(10, -9, 40, -6);
  for (let z = -46; z < 48; z += 5) if (Math.abs(z + 1) > 8) b.deco([0, 0.012, z], [0.16, 0.02, 2.2], 'flat', { tint: 0xd9d4c4 });
  for (const z of [6.2, -8.2]) for (let x = -5; x <= 5; x += 1.25) b.deco([x, 0.012, z], [0.6, 0.02, 2.4], 'flat', { tint: 0xcfcabb });

  // Quarteirões.
  building(b, -24, 34, -10, 50, 4, { mat: 'plasterOchre', trim: 0xe6dcc6, shops: true }, 'nse'); building(b, -22, 20, -10, 31, 3, { mat: 'brick', trim: 0xd8d2c4, shops: false }, 'nse');
  building(b, -20, 7, -10, 17, 4, { mat: 'plasterBlue', trim: 0xe3e6e4, shops: true }, 'nsew');
  building(b, 10, 36, 24, 50, 3, { mat: 'plaster', trim: 0xbfb8aa, shops: true }, 'nsw'); building(b, 10, 22, 22, 33, 5, { mat: 'cladding', trim: 0x8d8a84, shops: true }, 'nsw');
  building(b, -24, -24, -10, -9, 3, { mat: 'plasterRose', trim: 0xe2d6c6, shops: true }, 'nse'); building(b, -26, -50, -10, -28, 5, { mat: 'concrete', trim: 0x9da2a0, shops: true }, 'nse');
  building(b, 10, -50, 26, -34, 4, { mat: 'brickPale', trim: 0xd9d2c0, shops: true }, 'nsw');
  building(b, -40, 7, -28, 30, 4, { mat: 'concrete', trim: 0x9da2a0, shops: false }, 'nse'); building(b, -40, -30, -30, -9, 4, { mat: 'brickPale', trim: 0xd9d2c0, shops: false }, 'nse');
  building(b, 32, -30, 44, -9, 5, { mat: 'plasterOchre', trim: 0xe6dcc6, shops: false }, 'nsw'); building(b, 30, 7, 44, 30, 4, { mat: 'brick', trim: 0xd8d2c4, shops: false }, 'nsw');
  // Fechamentos.
  building(b, -14, -62, 14, -56, 4, { mat: 'plasterBlue', trim: 0xe3e6e4, shops: true }, 's');
  building(b, -52, -10, -42, 8, 5, { mat: 'plaster', trim: 0xbfb8aa, shops: true }, 'e'); building(b, 46, -10, 56, 8, 4, { mat: 'plasterRose', trim: 0xe2d6c6, shops: true }, 'w');
  b.wall(-42, 30, -24, 30, 0, 3, 'brickPainted'); b.wall(-41, -30, -26, -30, 0, 3, 'brickPainted'); b.wall(26, -40, 44, -40, 0, 3, 'brickPainted'); b.wall(22, 30, 32, 30, 0, 3, 'brickPainted', { gaps: [{ a: 2, b: 5.4, y1: 2.7 }] });
  b.wall(-26, -56, -14, -56, 0, 3, 'concrete'); b.wall(14, -56, 28, -56, 0, 3, 'concrete'); b.wall(-26, -56, -26, -50, 0, 3, 'concrete'); b.wall(28, -56, 28, -40, 0, 3, 'concrete');
  b.wall(-24, 50, -12, 50.2, 0, 3, 'concrete'); b.wall(12, 50, 24, 50.2, 0, 3, 'concrete'); b.wall(-42, 8, -42, 30, 0, 3, 'concrete'); b.wall(44, -40, 44, -10, 0, 3, 'concrete'); b.wall(-41, -30, -41, -10, 0, 3, 'concrete');
  b.wall(-42, -9.9, -40, -9.9, 0, 3, 'concrete'); b.wall(44, -9.9, 46, -9.9, 0, 3, 'concrete'); b.wall(44, 7.9, 46, 7.9, 0, 3, 'concrete');
  b.wall(-44, 30, -42, 30, 0, 3, 'brickPainted'); b.wall(-44, 30, -44, 40, 0, 3, 'brickPainted'); b.wall(44, 30, 44, 40, 0, 3, 'brickPainted'); b.wall(-24.3, 40, -24.3, 50, 0, 4.4, 'concreteDark', { t: 0.9 }); b.wall(24.3, 40, 24.3, 50, 0, 4.4, 'concreteDark', { t: 0.9 });
  b.floor(10, 33, 24, 36, 'concreteWorn', 0.02, 0.02);
  // Quintais dos fundos: garagens, entulho e varal.
  for (const s of [-1, 1]) {
    const x = (o: number): number => s * o;
    b.floor(s < 0 ? -44 : 24, 30, s < 0 ? -24 : 44, 40, 'concreteWorn', 0.02, 0.02);
    b.block(x(37.4), 0, 36.4, x(43.8), 2.7, 39.9, 'plaster', { tint: 0xd8cbb4 }); b.block(x(37.2), 2.7, 36.2, x(43.9), 2.86, 40, 'corrugated'); for (const o of [39, 42.2]) b.deco([x(o), 1.15, 36.38], [2.6, 2.2, 0.06], 'shutter');
    b.crate(x(33.4), 0.02, 38.6, 1.2, 0.2).crate(x(32), 0.02, 38.8, 1.1, -0.1).crate(x(33.2), 1.22, 38.7, 0.9, 0.5); b.prop('industrial_pastic_container', x(30), 0.02, 39.2, 0, 1.7).prop('trashbag', x(28.4), 0.02, 39, 20).prop('old_tyre', x(35.6), 0.02, 37.4, 0);
    b.box([x(29), 0.55, 33.4], [3.2, 1.1, 0.5], 'brickPainted'); for (const o of [31, 40]) b.cyl([x(o), 1.2, 32.4], 0.1, 2.4, 'metalFlat', { tint: 0x7a7f80 }); b.deco([x(35.5), 2.3, 32.4], [9, 0.02, 0.02], 'flat', { tint: 0x202224, unlit: true, castShadow: false });
    for (const [o, w, c] of [[33, 0.9, 0xb8c4cc], [34.6, 0.7, 0x9c3a24], [36.2, 1.1, 0xd8cfb8], [38, 0.7, 0x2f5f63]] as const) b.deco([x(o), 1.86, 32.4], [w, 0.84, 0.03], 'flat', { tint: c, unlit: true });
  }

  // Edifício Relógio: entrável, dois andares e terraço (x 10..24, z -26..-9 fica recuado).
  const wx0 = 10, wx1 = 26, wz0 = -30, wz1 = -9;
  b.floor(wx0, wz0, wx1, wz1, 'tilesFloor', 0.14, 0.14);
  const gapsW = [{ a: 3, b: 6, y0: 0.9, y1: 2.6 }, { a: 8, b: 10, y1: 2.6 }, { a: 12, b: 15, y0: 0.9, y1: 2.6 }, { a: 17, b: 20, y0: 0.9, y1: 2.6 }];
  b.wall(wx0, wz0, wx0, wz1, 0.14, 3.6, 'brickPale', { gaps: gapsW }); b.wall(wx0, wz1, wx1, wz1, 0.14, 3.6, 'brickPale', { gaps: [{ a: 2, b: 5, y0: 0.9, y1: 2.6 }, { a: 7, b: 9, y1: 2.6 }, { a: 11, b: 14, y0: 0.9, y1: 2.6 }] });
  b.wall(wx1, wz0, wx1, wz1, 0.14, 3.6, 'brickPale', { gaps: [{ a: 9, b: 11, y1: 2.6 }] }); b.wall(wx0, wz0, wx1, wz0, 0.14, 3.6, 'brickPale', { gaps: [{ a: 11, b: 13, y1: 2.6 }] });
  // Laje do 2º andar com vão da escada (x 21..25.8, z -20.5..-12).
  b.block(wx0, 3.6, wz0, 21, 3.85, wz1, 'concreteWorn'); b.block(21, 3.6, wz0, wx1, 3.85, -20.15, 'concreteWorn'); b.block(21, 3.6, -12.4, wx1, 3.85, wz1, 'concreteWorn');
  const up = [2, 6.5, 11, 15.5].map((a) => ({ a, b: a + 2.6, y0: 0.9, y1: 2.5 }));
  b.wall(wx0, wz0, wx0, wz1, 3.85, 3.4, 'brickPale', { gaps: up }); b.wall(wx0, wz1, wx1, wz1, 3.85, 3.4, 'brickPale', { gaps: [{ a: 2, b: 5, y0: 0.9, y1: 2.5 }, { a: 8, b: 11, y0: 0.9, y1: 2.5 }] });
  b.wall(wx1, wz0, wx1, wz1, 3.85, 3.4, 'brickPale'); b.wall(wx0, wz0, wx1, wz0, 3.85, 3.4, 'brickPale');
  b.block(wx0 - 0.3, 7.25, wz0 - 0.3, wx1 + 0.3, 7.55, wz1 + 0.3, 'concrete'); b.deco([18, 7.9, -9.1], [16.5, 0.7, 0.2], 'concrete'); b.deco([9.9, 7.9, -19.5], [0.2, 0.7, 21], 'concrete');
  b.stairs(23.4, -12.6, '-z', 2, 0.14, 3.85, 7.6, 'concrete', { rail: true });
  b.rail(21, -20.2, 21, -12.4, 3.85); b.rail(24.6, -12.4, 25.8, -12.4, 3.85); b.rail(21, -12.4, 22.2, -12.4, 3.85);
  b.wall(10.2, -20, 18.5, -20, 0.14, 3.46, 'plasterClean', { t: 0.15, gaps: [{ a: 4, b: 5.6, y1: 2.3 }] }); b.wall(16.5, -29.8, 16.5, -21, 3.85, 3.4, 'plasterClean', { t: 0.15, gaps: [{ a: 5.5, b: 7, y1: 2.3 }] });
  b.box([14.5, 0.7, -13], [4, 1.1, 0.7], 'crateWood', { tint: 0x8f6a48 }); b.box([12.6, 0.7, -15.2], [0.7, 1.1, 3.6], 'crateWood', { tint: 0x8f6a48 });
  b.prop('steel_frame_shelves_03', 20, 0.14, -29.3, 0).prop('metal_office_desk', 13, 0.14, -26, 0).prop('drawer_cabinet', 11, 0.14, -29.4, 0).prop('metal_office_desk', 19, 3.85, -27, 0).prop('classic_laptop', 19.2, 4.64, -27, 0);
  b.prop('steel_frame_shelves_01', 24.8, 3.85, -29.4, 0).prop('worn_metal_rack', 12, 3.85, -29.3, 0).crate(12, 3.85, -12, 1.1, 0.2).crate(19, 3.85, -16, 1.1, 0.1).crate(13.8, 3.85, -21, 1, 0.3);
  b.tube(15, 3.58, -14.5, true, 0xfff0d8, 30); b.tube(14, 3.58, -25, true, 0xfff0d8, 26); b.tube(15, 7.24, -15, true, 0xfff0d8, 30); b.tube(21, 7.24, -25.5, true, 0xfff0d8, 26); b.tube(12.8, 7.24, -26, true, 0xfff0d8, 20);
  // Antena no telhado.
  b.deco([14, 10.4, -24], [0.14, 5.6, 0.14], 'metalFlat', { tint: 0xb8b8b8 }); for (const y of [9.4, 10.6, 11.8]) b.deco([14, y, -24], [1.6, 0.05, 0.05], 'metalFlat', { tint: 0xb8b8b8, unlit: true });

  // Bloqueio no cruzamento e carros.
  for (const [x, z, r] of [[-3.6, 9.5, 4], [-1.9, 9.6, -3], [3.2, 10.2, 8], [-4.6, -11.5, 0], [4.4, -12, 10], [2.7, -11.8, -4]] as const) b.prop('concrete_road_barrier_02', x, 0, z, r);
  sandbags(b, 0.6, 3.4, 3.7, true); sandbags(b, -7.2, -3, 3.1, false); sandbags(b, 12.5, 1.6, 3.1, false);
  for (const [x, z, r] of [[4.6, 40, 178], [-4.4, 31, 4], [4.4, 21.5, 183], [-3.8, 14, 24], [1.6, -4, 72], [-16, -2.6, 88], [17, -3, 95], [-4.4, -20, 2], [4.3, -30, 181], [-3.4, -39, -30], [-26, 0.6, 92], [27, 1.2, 86]] as const) b.prop('covered_car', x, 0, z, r, 1.03);
  // Ônibus atravessado como cobertura central.
  b.box([-0.8, 1.75, -25.4], [9.5, 2.7, 2.5], 'paintedSteel', { ry: 0.32, tint: 0x9a6a2a }); b.deco([-0.8, 2.25, -25.4], [9.0, 0.95, 2.54], 'windowDark', { ry: 0.32, unlit: true }); b.deco([-0.8, 0.45, -25.4], [8, 0.8, 2.3], 'rubber', { ry: 0.32 });
  // Mobiliário urbano.
  for (const z of [44, 28, 12, -14, -28, -44]) for (const s of [-1, 1]) b.prop('street_lamp_01', s * 6.7, 0.14, z + s * 2, s > 0 ? 90 : -90, 1.25);
  for (const [x, z] of [[-8.4, 40], [8.2, 30], [-8.4, 24], [-8.2, -16], [-8.4, -36], [8.6, -46]] as const) bareTree(b, x, z, rnd(5.5, 7.5), 0.14);
  b.prop('hydrant', 6.9, 0.14, 16, 90).prop('hydrant', -6.9, 0.14, -34, -90).prop('trash_can', -9.3, 0.14, 21.4, 90).prop('trashbag', -9.3, 0.14, 22.3, 0).prop('trashbag', -9, 0.14, 32.6, 50).prop('trash_can_rust', 9.4, 0.14, 37, -90);
  b.prop('industrial_pastic_container', -9.4, 0.14, 32, 90, 1.7).prop('industrial_pastic_container', 9.3, 0.14, 38.4, -90, 1.7).prop('utility_box_02', -9.6, 0.14, 5.4, 90).prop('utility_box_01', 9.5, 0.14, 12, -90);
  // Beco oeste (rota alternativa): x -28..-20, z -9..30.
  b.floor(-28, 7, -10, 34, 'concreteWorn', 0.03, 0.03); b.prop('trash_can', -17.6, 0.03, 19.5, 0).prop('industrial_pastic_container', -27.3, 0.03, 12, 90, 1.8).prop('industrial_pastic_container', -27.3, 0.03, 13.4, 90, 1.8).crate(-22, 0.03, 32.6, 1.2, 0.3).crate(-24.5, 0.03, 17.6, 1.2, 0.1).crate(-24.3, 1.23, 17.6, 0.9, 0.4);
  b.prop('modular_fire_escape', -27.2, 1.4, 22, 90, 0.95); b.prop('barrel_01', -26.8, 0.03, 26, 0).prop('old_tyre', -25.5, 0.03, 28.8, 0).prop('trashbag', -16.6, 0.03, 19.5, 30);
  // Pátio leste atrás do prédio.
  b.floor(26, -34, 32, -9, 'concreteWorn', 0.03, 0.03); b.crate(29.5, 0.03, -14, 1.3, 0.2).crate(28.4, 0.03, -23, 1.2, 0.1).prop('ammo_crate', 27.4, 0.03, -28, 30).prop('wooden_military_crate', 30.6, 0.03, -29, 80); b.prop('portable_generator', 27, 0.03, -18.4, 80);
  // Postes e fiação.
  for (const z of [46, 22, -11, -32]) { b.cyl([-9.2, 4, z + 0.6], 0.22, 8, 'wood', { tint: 0x9a8a78 }); b.deco([-9.2, 7.4, z + 0.6], [2, 0.12, 0.12], 'wood'); }
  for (const [z0, z1] of [[46.6, 22.6], [22.6, -10.4], [-10.4, -31.4]] as const) for (const o of [-0.9, 0.9]) b.deco([-9.2 + o, 7.45, (z0 + z1) / 2], [0.025, 0.025, Math.abs(z0 - z1)], 'flat', { tint: 0x151515, unlit: true, castShadow: false });
  // Largo norte, ponto de extração.
  b.floor(-26, -56, 28, -50, 'pavers', 0.05, 0.05); b.box([0, 0.35, -53.4], [3, 0.7, 1.6], 'concrete'); b.prop('concrete_road_barrier_02', -8, 0.05, -51.4, 20).prop('concrete_road_barrier_02', 9, 0.05, -52, -15);
  b.light([15, 3.2, -14.5], 0xffe8c8, 40, { kind: 'spot', angle: 70, range: 9, realtime: true });

  b.enemy('scout', 'start', -2, 0, 26, 180, [[-2, 28], [1.5, 17]]).enemy('scout', 'start', 8, 0.14, 14, 180, [[8, 20], [8, 8]]).enemy('heavy', 'start', 0, 0, 0.5, 180, [[-5, 0.5], [6, 0]]);
  b.enemy('scout', 'start', -14, 0, 0, 180, [[-22, 1], [-10, 1]]).enemy('scout', 'start', 20, 0, 0, 180, [[13, -1], [24, -1]]).enemy('marksman', 'start', 11.3, 3.85, -11, 160).enemy('scout', 'start', 16, 0.14, -17, 90, [[12, -18], [19, -14]]);
  b.enemy('scout', 'start', -24.5, 0.03, 13.8, 180, [[-24, 9], [-24, 22]]).enemy('scout', 'start', 0, 0, -17, 180, [[-6, -15], [7, -16]]);
  b.enemy('scout', 'w2', -2, 0, -45, 180, [], true).enemy('scout', 'w2', 3, 0, -46, 180, [], true).enemy('heavy', 'w2', 0, 0, -48, 180, [], true).enemy('scout', 'w2', 29, 0.03, -31, 180, [], true).enemy('scout', 'w2', -38, 0, -1, -90, [], true);
  b.enemy('scout', 'w3', 40, 0, -1, 90, [], true).enemy('scout', 'w3', 40, 0, 1.5, 90, [], true).enemy('heavy', 'w3', 2, 0, 12.6, 0, [], true).enemy('marksman', 'w3', -2, 0, -47, 180, [], true);
  b.pickup('ammo', 24, 0.14, -27.5).pickup('armor', 13.5, 3.85, -27.5).pickup('health', -23, 0.03, 25).pickup('ammo', -22, 0, -4.6).pickup('health', 23.6, 3.85, -28).pickup('ammo', 7.9, 0.14, -41);
  clockSquare(b);
  buildingLot(b);

  return b.build({
    index: 2, id: 'city', name: 'Avenida do Relógio', place: 'Centro de Vila Aurora · 11h05',
    briefing: 'O bairro foi evacuado e a Hélix controla da praça ao cruzamento. Atravesse a praça, suba a avenida, tome o edifício de tijolos claros, acione o rádio no segundo andar e segure a posição até a extração confirmar.',
    bounds: { min: [-53, -2, -57], max: [57, 20, 108] },
    env: {
      hdri: 'kloofendal_48d_partly_cloudy_puresky', sky: 'kloofendal_48d_partly_cloudy_puresky', skyRotation: 0, skyIntensity: 1, envIntensity: 1,
      sun: { dir: [-0.45, -0.72, -0.38], color: 0xffefd8, intensity: 5 }, fog: { color: 0xb4c1ca, near: 40, far: 260 },
      background: 0xb4c1ca, exposure: 1.05, fill: 0.2, particles: 'ash', reverb: 1.1, ambience: 'city',
    },
    objectives: [
      { type: 'eliminate', label: 'Tome a praça do relógio', groups: ['praca'], spawn: ['praca'], reward: 200 },
      { type: 'activate', label: 'Acione o rádio no segundo andar', terminals: ['radio'], reward: 250 },
      { type: 'defend', label: 'Segure o edifício', seconds: 50, zone: { p: [18, 3.85, -19], r: 16 }, waves: [{ at: 1, group: 'w2' }, { at: 24, group: 'w3' }], reward: 350 },
      { type: 'reach', label: 'Vá para a extração no largo norte', zone: { p: [0, 0.05, -51.6], r: 2.8 }, reward: 100 },
    ],
    terminals: [{ id: 'radio', label: 'Rádio', p: [21.5, 3.85, -29.2], yaw: Math.PI, holdSeconds: 3 }],
    gates: [], start: { p: [1.5, 0.1, 103.6], yaw: 0 }, exit: { p: [0, 0.05, -51.6], r: 2.8 }, reward: 700,
    difficulty: { reaction: 1, accuracy: 1, health: 1 },
  });
}
