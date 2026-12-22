import { LevelBuilder } from './builder';
import { stationClutter } from './clutter';
import { stationDetails } from './details';
import { reseed, rnd, sandbags, wagon } from './kit';
import type { LevelDef } from './types';
import { shopArcade, trainDepot } from './zones';

/** Fase 2: estação subterrânea, luz falhando, dois quadros de energia. */
export function station(): LevelDef {
  reseed(23);
  const b = new LevelBuilder();
  const H = 6.4;
  // Plataformas (y=0) e vala dos trilhos (y=-1.1).
  b.block(-42, -1.4, 5, 42, 0, 14, 'tilesFloor'); b.block(-42, -1.4, -14, 42, 0, -5, 'tilesFloor');
  b.floor(-42, -5, 62, 5, 'gravel', -1.1);
  for (const z of [4.75, -4.75]) b.deco([0, 0.01, z], [84, 0.02, 0.4], 'flat', { tint: 0xd8b23a });
  for (const z of [3.3, 1.7, -1.7, -3.3]) b.deco([10, -0.98, z], [104, 0.14, 0.08], 'rust', { tint: 0xffffff });
  for (let x = -41; x < 61; x += 1.5) for (const z of [2.5, -2.5]) b.deco([x, -1.07, z], [0.26, 0.12, 2.4], 'wood', { unlit: false });
  // Paredes: azulejo com faixa verde.
  const sGaps = [{ a: 62, b: 64, y1: 2.4 }, { a: 74, b: 76, y1: 2.4 }];
  b.wall(-42, 14, 42, 14, 0, 1.2, 'tilesGreen', { gaps: sGaps.map((g) => ({ a: g.a, b: g.b, y1: 1.2 })) });
  b.wall(-42, 14, 42, 14, 1.2, H - 1.2, 'tilesOld', { gaps: sGaps.map((g) => ({ a: g.a, b: g.b, y1: 1.2 })) });
  b.wall(-42, -14, 42, -14, 0, 1.2, 'tilesGreen'); b.wall(-42, -14, 42, -14, 1.2, H - 1.2, 'tilesOld');
  for (const s of [-1, 1]) b.wall(42, s * 5, 42, s * 14, 0, H, 'tilesOld');
  // Teto em caixão.
  b.block(-42, H, -14.2, 42.2, H + 0.3, 14.2, 'concreteDark');
  for (let x = -36; x <= 36; x += 12) b.deco([x, H - 0.35, 0], [0.7, 0.7, 28], 'concreteDark');
  for (let x = -36; x <= 36; x += 6) for (const z of [7.4, -7.4]) {
    b.box([x, H / 2, z], [0.7, H, 0.7], 'tilesOld'); b.deco([x, 0.6, z], [0.78, 1.2, 0.78], 'tilesGreen'); b.deco([x, H - 0.5, z], [1.1, 0.5, 1.1], 'concreteDark');
  }
  // Túnel leste e saída.
  b.wall(42, 5, 62, 5, -1.1, H + 1.1, 'concreteDark'); b.wall(42, -5, 62, -5, -1.1, H + 1.1, 'concreteDark');
  b.block(42, 4.2, -5, 62.2, 4.5, 5, 'concreteDark'); b.block(41.9, 4.2, -5, 42.3, H, 5, 'concreteDark');
  b.wall(-42, -5, -42, 5, -1.1, 1.1, 'concreteDark');
  // Vagões: o do sul é atravessável de ponta a ponta.
  wagon(b, -22, 0, 2.6, 16, 0x9c3a24, true, true); wagon(b, -4.6, 0, 2.6, 16, 0x9c3a24, true, true); wagon(b, 20, 0, -2.6, 16, 0x2f5f63, true, true);
  b.block(-13.95, -0.06, 2.1, -12.65, 0, 3.1, 'grate'); // passagem entre vagões
  // Passarelas de tábuas para cruzar a vala.
  for (const [x, w] of [[-33.5, 2], [8.5, 2.4], [34, 2.2]] as const) { b.block(x - w / 2, -0.08, -5, x + w / 2, 0, 5, 'wood'); }
  for (const z of [2.6, -2.6]) { const s = z > 0 ? 1 : -1; for (const x of [-22, -4.6]) if (s < 0) b.block(x - 0.7, -0.08, 0, x + 0.7, 0, 1.3, 'wood'); }
  b.block(19.3, -0.08, -1.3, 20.7, 0, 5, 'wood'); b.block(19.3, -0.08, -5, 20.7, 0, -3.9, 'wood'); b.block(-22.7, -0.08, -5, -21.3, 0, 1.3, 'wood');
  b.block(-22.7, -0.08, 3.9, -21.3, 0, 5, 'wood'); b.block(-5.3, -0.08, 3.9, -3.9, 0, 5, 'wood');
  // Escadas para a vala.
  b.stairs(29.5, 3.9, '-x', 1.6, -1.1, 0, 2, 'concrete', { solid: true }); b.stairs(38, -1.2, '-z', 1.6, -1.1, 0, 3.8, 'concrete', { solid: true });
  b.stairs(-37.5, 1.2, '+z', 1.6, -1.1, 0, 3.8, 'concrete', { solid: true });
  b.block(25.7, -1.1, 3.1, 27.5, 0, 5, 'concrete');

  // Saguão oeste (y=3.6) com duas escadas largas.
  b.block(-66, 3.3, -14, -52, 3.6, 14, 'tilesFloor'); b.block(-52, -1.4, -14, -42, 0, 14, 'tilesFloor');
  b.wall(-66, -14, -66, 14, 3.6, 4.6, 'tilesOld', { gaps: [{ a: 2.6, b: 6, y1: 3 }, { a: 11.4, b: 16.6, y1: 3 }] }); b.wall(-66, 14, -42, 14, 0, 8.2, 'tilesOld'); b.wall(-66, -14, -42, -14, 0, 8.2, 'tilesOld');
  b.wall(-52, -14, -52, 14, 0, 3.3, 'tilesOld'); b.block(-66.2, 8.2, -14.2, -41.8, 8.5, 14.2, 'concreteDark'); b.wall(-42, -14, -42, 14, H, 1.8, 'concreteDark');
  b.wall(-42, -5, -42, 5, 0, H, 'tilesGreen');
  b.stairs(-45.2, 9.5, '-x', 4, 0, 3.6, 6.8, 'concrete', { solid: true, rail: true }); b.stairs(-45.2, -9.5, '-x', 4, 0, 3.6, 6.8, 'concrete', { solid: true, rail: true });
  b.rail(-52, -7.5, -52, 7.5, 3.6); b.rail(-52, 11.5, -52, 13.8, 3.6); b.rail(-52, -13.8, -52, -11.5, 3.6);
  for (const z of [-4.5, -1.5, 1.5, 4.5]) { b.box([-57, 4.15, z], [1.5, 1.1, 0.35], 'metalFlat', { tint: 0x9ba3a3 }); b.deco([-57, 4.72, z], [1.5, 0.06, 0.4], 'flat', { tint: 0xd8b23a }); }
  b.box([-63.8, 5, 8.5], [2.4, 2.8, 6], 'paintedSteel', { tint: 0x2f5f63 }); b.deco([-62.55, 5.2, 8.5], [0.05, 1.1, 4.6], 'windowDark', { unlit: true });
  b.prop('trash_can', -60, 3.6, 13.3, 180).prop('television_02', -63.4, 3.6, 4.4, 100);
  b.shaft([-65, 8, -9], [0.7, -0.7, 0], 8, 1.4, 3, 0xa9c4ff, 0.07);

  // Salas de manutenção ao sul (quadro B).
  b.block(16, -0.3, 14, 40, 0, 23, 'concreteWorn'); b.wall(16, 23, 40, 23, 0, 3.4, 'concrete'); b.wall(16, 14, 16, 23, 0, 3.4, 'concrete'); b.wall(40, 14, 40, 23, 0, 3.4, 'concrete');
  b.wall(28, 14.2, 28, 23, 0, 3.4, 'plaster', { t: 0.2, gaps: [{ a: 5.5, b: 7, y1: 2.3 }] }); b.block(16, 3.4, 14, 40.2, 3.6, 23.2, 'concreteDark');
  b.prop('worn_metal_rack', 17, 0, 22.3, 180).prop('steel_frame_shelves_03', 20, 0, 22.4, 180).prop('metal_tool_chest', 23, 0, 22.4, 180, 1.4).prop('industrial_storage_cart', 25.4, 0, 18, 90);
  b.prop('utility_box_02', 38, 0, 22.5, 180).prop('utility_box_01', 36.6, 0, 22.5, 180).prop('portable_generator', 30, 0, 22, 160).prop('barrel_01', 29.3, 0, 15, 0).prop('barrel_01', 30, 0, 15.1, 70);
  for (const y of [2.6, 2.95]) b.pipe([16, y, 22.7], [40, y, 22.7], 0.18, y > 2.8 ? 0x9a3b22 : 0x6f7a78);
  for (let i = 0; i < 4; i++) b.pipe([33 + i * 0.35, 0, 22.75], [33 + i * 0.35, 3.4, 22.75], 0.12, 0x6f7a78);

  // Cobertura das plataformas.
  const bench = (x: number, z: number): void => { b.box([x, 0.45, z], [2.2, 0.08, 0.5], 'wood'); b.deco([x, 0.8, z + 0.24], [2.2, 0.5, 0.06], 'wood'); for (const k of [-0.9, 0.9]) b.box([x + k, 0.22, z], [0.08, 0.44, 0.45], 'metalFlat', { tint: 0x3a3d3f }); };
  for (const [x, z] of [[-28, 12.6], [-16, 12.6], [2, 12.6], [-28, -12.4], [-8, -12.4], [14, -12.4]] as const) bench(x, z);
  const kiosk = (x: number, z: number): void => { b.box([x, 1.3, z], [3, 2.6, 2.4], 'paintedSteel', { tint: 0x2f5f63 }); b.deco([x, 2.75, z], [3.4, 0.3, 2.8], 'paintedSteel', { tint: 0xb9b6a8 }); };
  kiosk(-10, 10.4); b.prop('shutter_window_graffiti', -10, 0.5, 11.72, 0); kiosk(3, -9.8); b.prop('shutter_window', 3, 0.5, -11.1, 180);
  for (const [x, z, r] of [[-25, 8.8, 90], [11, 8.8, 85], [24, -8.6, 95], [-18, -8.5, 88]] as const) b.prop('concrete_road_barrier_02', x, 0, z, r).prop('concrete_road_barrier_02', x, 0, z + 1.7 * (z > 0 ? 1 : -1), r + 4);
  sandbags(b, 33, 9.5, 3, false); sandbags(b, 35, -9, 3.1, false); b.crate(-31, 0, 9.6, 1.2, 0.2).crate(-1, 0, -8.8, 1.2, -0.1).crate(30, 0, -11.8, 1.2, 0.1).crate(28.7, 0, -12, 1.1, 0.4);
  b.prop('trash_can_rust', -20, 0, 13.3, 180).prop('trash_can', 6.4, 0, -13.2, 0).prop('trashbag', 6.9, 0, -12.6, 0).prop('trashbag', -21.2, 0, 13, 90).prop('barrel_03', 39.6, 0, 12.8, 0).prop('barrel_01', 40.4, 0, 12.4, 40);
  b.prop('wetfloorsign_01', 17, 0, 9.5, 20).prop('ammo_crate', 37.4, 0, -12.9, 10).prop('ammo_crate', 37.3, 0.3, -12.9, 0).prop('wooden_military_crate', 38.7, 0, -12.9, 5);
  for (const s of [-1, 1]) { b.pipe([-42, 5.5, s * 13.6], [42, 5.5, s * 13.6], 0.3, 0x6f7a78); b.pipe([-42, 5.1, s * 13.7], [42, 5.1, s * 13.7], 0.14, 0x9a3b22); }
  for (const x of [-24, 0, 24]) for (const s of [-1, 1]) { b.deco([x, 3.5, s * 13.8], [3.4, 0.7, 0.08], 'paintedSteel', { tint: 0x1f3d40 }); b.deco([x, 3.5, s * 13.74], [2.8, 0.08, 0.03], 'flat', { tint: 0xe8e2cc, unlit: true }); }

  // Luzes: poucas funcionando.
  for (let x = -30; x <= 36; x += 12) for (const s of [-1, 1]) {
    const dead = rnd() < 0.2;
    if (dead) b.deco([x, H - 0.05, s * 10], [1.9, 0.08, 0.26], 'flat', { tint: 0x80857f, unlit: true });
    else b.tube(x, H, s * 10, true, 0xd6e8dc, 130, 1.8, { flicker: rnd() < 0.3 });
  }
  b.tube(-59, 8.2, -6, false, 0xcfe0ff, 60); b.tube(-59, 8.2, 6, false, 0xcfe0ff, 60, 1.8, { flicker: true }); b.tube(-46, 8.2, 0, false, 0xcfe0ff, 44);
  b.tube(22, 3.4, 18.5, true, 0xffe0b0, 26); b.tube(34, 3.4, 18.5, true, 0xffe0b0, 26);
  for (const x of [-26, -18, -8, -1]) b.tube(x, 2.5, 2.6, true, 0xffd9a0, 9, 1.0); for (const x of [16, 24]) b.tube(x, 2.5, -2.6, true, 0xbfe0ff, 9, 1.0, { flicker: x > 20 });
  b.tube(50, 4.2, 0, false, 0xff3420, 30); b.tube(59, 4.2, 0, false, 0xdcecff, 40);
  b.light([12, 5, 0], 0x9fc2ff, 30, { kind: 'spot', angle: 60, range: 14, realtime: true });

  b.enemy('scout', 'start', -34, 0, 11, 90, [[-38, 11], [-20, 10.8]]).enemy('scout', 'start', -34, 0, -11, 90, [[-38, -11], [-24, -10]]);
  b.enemy('scout', 'start', -4, 0, 9, 90, [[-14, 9], [0, 9.4]]).enemy('heavy', 'start', 14, 0, 11, 90, [[14, 11], [27, 10]]);
  b.enemy('scout', 'start', 8, 0, -11, 90, [[0, -12], [20, -10.6]]).enemy('marksman', 'start', 39, 0, -9.5, 90).enemy('scout', 'start', 22, 0, 18, 0, [[20, 17], [26, 20.5]]);
  b.enemy('scout', 'a', 39, 0, 8, 90, [], true).enemy('scout', 'a', 39, 0, 10, 90, [], true).enemy('scout', 'a', -46, 0, -11.5, -90, [], true);
  b.enemy('heavy', 'b', -40, 0, -11, -90, [], true).enemy('scout', 'b', -40, 0, 11, -90, [], true).enemy('marksman', 'b', 48, -1.1, -2, 90, [], true).enemy('scout', 'b', 47, -1.1, 2, 90, [], true);
  b.pickup('ammo', 24.5, 0, 21.4).pickup('armor', 34.5, 0, 21.8).pickup('health', 20, 0, -2.6).pickup('ammo', -22, 0, 2.6).pickup('ammo', 39.8, 0, -11.6);
  shopArcade(b); trainDepot(b); stationDetails(b); stationClutter(b);

  return b.build({
    index: 1, id: 'station', name: 'Estação Lameiro', place: 'Linha 3, desativada · 23h15',
    briefing: 'A carga segue por baixo da cidade. Religue os dois quadros de energia para abrir a comporta do túnel, chegue à oficina de trens e destrave o portão dos fundos.',
    bounds: { min: [-107, -2.5, -23], max: [133, 9, 24] },
    env: {
      hdri: 'qwantani_moonrise_puresky', sky: null, skyRotation: 0, skyIntensity: 0, envIntensity: 0.4,
      sun: null, fog: { color: 0x0e1514, near: 10, far: 85 }, background: 0x050807, exposure: 1.3, fill: 0.3, particles: 'dust', reverb: 2.8, ambience: 'station',
    },
    objectives: [
      { type: 'activate', label: 'Religue os quadros de energia', terminals: ['quadroA', 'quadroB'], reward: 300 },
      { type: 'eliminate', label: 'Quebre o cerco', groups: ['b'], spawn: ['b'], reward: 200 },
      { type: 'activate', label: 'Destrave o portão da oficina', terminals: ['portao'], spawn: ['depot'], reward: 250 },
      { type: 'reach', label: 'Saia pelos fundos da oficina', zone: { p: [128, -1.1, 0], r: 2.6 }, spawn: ['last'], reward: 100 },
    ],
    terminals: [
      { id: 'quadroA', label: 'Quadro A', p: [31, 0, -13.5], yaw: Math.PI, holdSeconds: 2.5 },
      { id: 'quadroB', label: 'Quadro B', p: [34, 0, 22.3], yaw: 0, holdSeconds: 2.5 },
      { id: 'portao', label: 'Comando do portão', p: [66.5, 2.9, 19.6], yaw: Math.PI / 2, holdSeconds: 3 },
    ],
    gates: [{ p: [44, 1.55, 0], s: [0.25, 5.3, 9.7], mat: 'paintedSteel', tint: 0x6b6f66, opensOn: 0 }, { p: [120, 1.1, 0], s: [0.2, 4.4, 6], mat: 'shutter', tint: 0xffffff, opensOn: 2 }],
    start: { p: [-101.6, 3.6, 2.4], yaw: -Math.PI / 2 }, exit: { p: [128, -1.1, 0], r: 2.6 }, reward: 550,
    difficulty: { reaction: 1.15, accuracy: 0.9, health: 1 },
  });
}
