import { LevelBuilder } from './builder';
import { labClutter } from './clutter';
import { labDetails } from './details';
import { labBench, reseed, rnd, serverRack, workstation } from './kit';
import type { LevelDef } from './types';
import { containmentWing, garage } from './zones';

/** Fase 4: complexo de pesquisa, branco e frio, com o núcleo no átrio central. */
export function lab(): LevelDef {
  reseed(53);
  const b = new LevelBuilder();
  const H = 3.6;
  const W = 'labWall' as const;
  b.floor(-32, -30, 32, 28, 'labFloor');
  // Casca externa.
  b.room(-32, -30, 32, 28, 0, H, 'concrete', { s: [{ a: 30, b: 34, y1: 2.8 }], e: [{ a: 17.6, b: 19.6, y1: 2.5 }, { a: 43, b: 45, y1: 2.5 }] }, { t: 0.4 });
  // Teto baixo com vão do átrio (x -9..9, z -9..11).
  b.block(-32.2, H, 11, 32.2, H + 0.25, 28.2, W); b.block(-32.2, H, -30.2, 32.2, H + 0.25, -9, W); b.block(-32.2, H, -9, -9, H + 0.25, 11, W); b.block(9, H, -9, 32.2, H + 0.25, 11, W);
  b.room(-9, -9, 9, 11, H + 0.25, 4, 'labSteel', {}); b.block(-9.2, 7.85, -9.2, 9.2, 8.1, 11.2, 'concreteDark');

  // Eclusa e recepção sul.
  b.wall(-7, 17, -7, 28, 0, H, W, { t: 0.2, gaps: [{ a: 3, b: 5, y1: 2.4 }] }); b.wall(7, 17, 7, 28, 0, H, W, { t: 0.2, gaps: [{ a: 3, b: 5, y1: 2.4 }] });
  b.wall(-7, 17, 7, 17, 0, H, W, { t: 0.2, gaps: [{ a: 5.5, b: 8.5, y1: 2.6 }] });
  b.box([0, 0.55, 20.6], [4.4, 1.1, 0.8], 'flat', { tint: 0xdfe6e8 }); b.deco([0, 1.13, 20.6], [4.6, 0.06, 1], 'flat', { tint: 0x2c3438 }); b.deco([0, 0.5, 21.02], [4.2, 0.05, 0.02], 'glowCyan', { unlit: true, castShadow: false });
  b.prop('classic_laptop', -1, 1.16, 20.6, 180);
  // Corredor sul (z 11..17) e alas.
  const door = (a: number, w = 1.8): { a: number; b: number; y1: number } => ({ a, b: a + w, y1: 2.4 });
  b.wall(-32, 17, -7, 17, 0, H, W, { t: 0.2, gaps: [door(5), door(17)] }); b.wall(7, 17, 32, 17, 0, H, W, { t: 0.2, gaps: [door(4), door(17)] });
  b.wall(-32, 11, -9, 11, 0, H, W, { t: 0.2, gaps: [door(4.5), { a: 9, b: 15, y0: 1, y1: 2.4 }, door(17.5)] }); b.wall(9, 11, 32, 11, 0, H, W, { t: 0.2, gaps: [door(3.5), { a: 8, b: 14, y0: 1, y1: 2.4 }, door(17)] });
  b.wall(-9, 11, 9, 11, 0, H, 'labSteel', { t: 0.3, gaps: [{ a: 7.5, b: 10.5, y1: 2.8 }] });
  // Sala de segurança (sudoeste) e vestiário/depósito (sudeste).
  b.wall(-20, 17, -20, 28, 0, H, W, { t: 0.2, gaps: [door(7)] }); b.wall(20, 17, 20, 28, 0, H, W, { t: 0.2, gaps: [door(7)] });
  workstation(b, -28, 26.6, 180); workstation(b, -24.5, 26.6, 180); for (let i = 0; i < 3; i++) serverRack(b, -31.2, 19 + i * 0.75, 'e');
  for (let i = 0; i < 6; i++) b.deco([-29.6 + i * 1.05, 2.3, 27.74], [0.95, 0.58, 0.04], i % 3 === 1 ? 'glowCyan' : 'flat', { unlit: true, tint: i % 3 === 1 ? 0x87b4c4 : 0x11181b, castShadow: false });
  b.prop('drawer_cabinet', -17, 0, 27.4, 180).prop('metal_office_desk', -12, 0, 26, 180).prop('classic_laptop', -12, 0.79, 26, 160).prop('steel_frame_shelves_01', -9.6, 0, 27.4, 180).prop('trash_can', -8, 0, 18, 200);
  for (let i = 0; i < 4; i++) b.prop('steel_frame_shelves_01', 23 + i * 1.3, 0, 27.4, 180); b.crate(29.5, 0, 25, 1.1, 0.2).crate(29.6, 0, 23.6, 1, -0.1).prop('industrial_storage_cart', 22.4, 0, 21, 80).prop('ammo_crate', 30.8, 0, 19, 90);
  b.prop('barrel_03', 9, 0, 27, 0).prop('barrel_03', 9.8, 0, 26.9, 50).prop('small_lpg_tank', 11, 0, 27.3, 0).prop('industrial_storage_cart', 15, 0, 26.6, 0).prop('worn_metal_rack', 18.8, 0, 27.3, 180);

  // Ala oeste: laboratórios úmidos.
  b.wall(-9, -9, -9, 11, 0, H, 'labSteel', { t: 0.3, gaps: [{ a: 8.6, b: 11.2, y1: 2.6 }] });
  b.wall(-32, 1, -13, 1, 0, H, W, { t: 0.2, gaps: [door(3), { a: 7.5, b: 14.5, y0: 1, y1: 2.4 }] }); b.wall(-13, -9, -13, 11, 0, H, W, { t: 0.2, gaps: [door(4), { a: 7, b: 9.4, y0: 1, y1: 2.4 }, { a: 12.4, b: 14.4, y1: 2.4 }] });
  labBench(b, -25, 6.4, 6); labBench(b, -18, 6.4, 3.4); labBench(b, -24, -3.8, 6); labBench(b, -17.2, -4, 3, false);
  for (const [x, z, r] of [[-26.5, 6.4, 0], [-18.5, 6.4, 30], [-25, -3.8, 180]] as const) b.prop('industrial_microscope', x, 0.94, z, r);
  b.prop('classic_laptop', -23.6, 0.94, 6.4, 170).prop('medical_box', -17.4, 0.94, 6.3, 20).prop('classic_laptop', -22.4, 0.94, -3.8, 0).prop('medical_box', -17.2, 0.94, -4.6, 90);
  for (let i = 0; i < 4; i++) { const z = -7.6 + i * 1.9; b.cyl([-30.6, 1.35, z], 1.1, 2.2, 'glass', { collider: 'world', unlit: true, castShadow: false }); b.cyl([-30.6, 0.13, z], 1.3, 0.26, 'metalFlat', { tint: 0x5d676b, collider: 'none' }); b.cyl([-30.6, 2.58, z], 1.3, 0.3, 'metalFlat', { tint: 0x5d676b, collider: 'none' }); b.cyl([-30.6, 1.3, z], 0.4, 1.7, 'glowCyan', { collider: 'none', unlit: true, castShadow: false, tint: 0x3f9fb8 }); }
  b.light([-29.4, 1.6, -4.5], 0x5fd8ff, 16);

  // Ala leste: servidores ao norte, escritórios ao sul.
  b.wall(9, -9, 9, 11, 0, H, 'labSteel', { t: 0.3, gaps: [{ a: 8.6, b: 11.2, y1: 2.6 }] });
  b.wall(13, 1, 32, 1, 0, H, W, { t: 0.2, gaps: [door(13)] }); b.wall(13, -9, 13, 11, 0, H, W, { t: 0.2, gaps: [door(4), { a: 12.4, b: 14.4, y1: 2.4 }, { a: 15.2, b: 19, y0: 1, y1: 2.4 }] });
  for (const z of [-6.6, -3.6, -0.7]) for (let i = 0; i < 9; i++) if (z !== -0.7 || i > 2) serverRack(b, 18.2 + i * 0.74, z, z === -3.6 ? 'n' : 's');
  for (let i = 0; i < 6; i++) serverRack(b, 31.3, -7.6 + i * 0.74, 'w');
  workstation(b, 17, 8.6, 0); workstation(b, 21.4, 8.6, 0); workstation(b, 17, 4, 180); workstation(b, 21.4, 4, 180); workstation(b, 28, 9.4, 0); b.prop('drawer_cabinet', 31.5, 0, 5, -90).prop('drawer_cabinet', 31.5, 0, 3.8, -90);
  for (const x of [19.2, 25]) b.box([x, 0.75, 6.3], [0.08, 1.5, 4.4], 'cladding', { tint: 0xa9b8be });

  // Núcleo no átrio.
  b.cyl([0, 0.3, 1], 5.2, 0.6, 'paintedSteel', { tint: 0x6d7a80 }); b.cyl([0, 1.2, 1], 3.4, 1.4, 'metalFlat', { tint: 0x3c464b }); b.cyl([0, 4, 1], 1.5, 4.4, 'glowCyan', { unlit: true, castShadow: false, collider: 'world', tint: 0x4fb4d8 });
  for (let i = 0; i < 6; i++) { const a = (i / 6) * Math.PI * 2; b.deco([Math.sin(a) * 1.35, 4, 1 + Math.cos(a) * 1.35], [0.16, 4.6, 0.3], 'metalFlat', { ry: a, tint: 0x2f383c }); }
  for (const y of [2.1, 3.4, 4.8, 6.2]) b.cyl([0, y, 1], 3, 0.18, 'metalFlat', { tint: 0x4a565b, collider: 'none' }); b.cyl([0, 7.1, 1], 3.6, 1.6, 'paintedSteel', { tint: 0x6d7a80, collider: 'none' });
  for (const s of [-1, 1]) { b.pipe([s * 1.6, 6.9, 1], [s * 8.9, 6.9, 1], 0.6, 0x8b989d); b.pipe([s * 1.2, 6.2, 1], [s * 8.9, 6.2, 1], 0.24, 0xc8641e); }
  for (const [x, z] of [[-6, -5.6], [6, -5.6], [-6, 7.6], [6, 7.6]] as const) { b.box([x, 0.65, z], [1.8, 1.3, 1.1], 'paintedSteel', { tint: 0x8d9aa0 }); b.deco([x, 1.34, z], [1.6, 0.08, 0.9], 'rubber'); b.deco([x, 0.9, z + (z > 0 ? 0.56 : -0.56)], [1.2, 0.06, 0.02], 'glowAmber', { unlit: true, castShadow: false }); }
  b.box([-4.6, 0.6, 1], [0.5, 1.2, 2.2], 'paintedSteel', { tint: 0x8d9aa0 }); b.box([4.6, 0.6, 1], [0.5, 1.2, 2.2], 'paintedSteel', { tint: 0x8d9aa0 });
  // Faixas do piso.
  for (const s of [-1, 1]) { b.deco([s * 4.4, 0.006, 14], [0.12, 0.012, 5.8], 'flat', { tint: 0xc8641e }); b.deco([s * 2.9, 0.006, -7], [0.12, 0.012, 3.6], 'flat', { tint: 0xc8641e }); }

  // Corredor norte e hangar de carga.
  b.wall(-32, -9, -9, -9, 0, H, W, { t: 0.2, gaps: [door(5), door(20)] }); b.wall(9, -9, 32, -9, 0, H, W, { t: 0.2, gaps: [door(1.2), door(16)] }); b.wall(-9, -9, 9, -9, 0, H, 'labSteel', { t: 0.3, gaps: [{ a: 7.5, b: 10.5, y1: 2.8 }] });
  b.wall(-32, -14, 32, -14, 0, H, 'concrete', { t: 0.25, gaps: [door(10, 2), { a: 30, b: 34, y1: 2.8 }, door(51, 2)] });
  b.wall(-14, -30, -14, -14, 0, H, 'concrete', { t: 0.25, gaps: [door(4, 2)] }); b.wall(14, -30, 14, -14, 0, H, 'concrete', { t: 0.25, gaps: [door(4, 2)] });
  b.crate(-8, 0, -18, 1.3, 0.1).crate(-8, 1.3, -18, 1, 0.4).crate(-9.6, 0, -19, 1.2, -0.2).crate(8.4, 0, -19.4, 1.3, 0.2).crate(9.8, 0, -18.2, 1.2, 0.1); b.prop('concrete_road_barrier_02', -2.2, 0, -20, 0).prop('concrete_road_barrier_02', 2.6, 0, -22.6, 5);
  b.prop('barrel_01', -12.8, 0, -28.6, 0).prop('barrel_01', -12, 0, -28.9, 60).prop('barrel_03', -12.5, 0, -27.8, 60).prop('wooden_military_crate', 12, 0, -28.4, 10).prop('ammo_crate', 12, 0.47, -28.4, 5).prop('portable_generator', 11.6, 0, -16, 200);
  for (let i = 0; i < 5; i++) b.prop('steel_frame_shelves_03', -30.6, 0, -28 + i * 2.6, 90); b.crate(-22, 0, -22, 1.3, 0.2).crate(-20.4, 0, -21.6, 1.2, 0); b.prop('industrial_storage_cart', -17.4, 0, -26.4, 20);
  for (let i = 0; i < 4; i++) { b.cyl([20 + i * 3, 1.3, -27.6], 1.8, 2.6, 'paintedSteel', { tint: 0xb9c4c8 }); b.deco([20 + i * 3, 2.75, -27.6], [0.3, 0.4, 0.3], 'metalFlat', { tint: 0xc8641e }); } b.prop('utility_box_02', 31.4, 0, -20, -90).prop('utility_box_01', 31.4, 0, -21.4, -90); b.crate(21, 0, -19.6, 1.2, 0.3);
  b.block(-3, 0, -29.95, 3, 3, -29.6, 'shutter', { collider: 'none' }); b.deco([0, 3.1, -29.6], [6.4, 0.25, 0.3], 'paintedSteel', { tint: 0xd0a020 });
  // Dutos e sinalização.
  for (const z of [16.6, -9.6]) b.pipe([-31.6, 3.3, z], [31.6, 3.3, z], 0.3, 0xaab4b8); for (const x of [-31.4, 31.4]) b.prop('security_camera_01', x * 0.985, 2.9, 14, x > 0 ? -120 : 120);
  for (const [x, z] of [[-6.8, 23], [6.8, 18.4], [-20, 14], [20, 14]] as const) b.deco([x, 3.3, z], [0.3, 0.14, 0.3], 'glowRed', { unlit: true, castShadow: false });

  const cool = 0xe4f1ff;
  for (const x of [-27, -20, -13, -4, 4, 13, 20, 27]) b.tube(x, H, 14, true, cool, 24, 1.8, { flicker: rnd() < 0.15 });
  for (const x of [-27, -18, -10, 0, 10, 18, 27]) b.tube(x, H, -11.5, true, x % 4 === 2 ? 0xff3420 : cool, 22);
  for (const [x, z] of [[-3.5, 23], [3.5, 23], [-26, 23], [-14, 22], [14, 22], [26, 22], [-27, 6], [-18, 6], [-27, -4], [-18, -4], [17, 6], [23, 6], [29, 6]] as const) b.tube(x, H, z, true, cool, 28);
  for (const [x, z] of [[18, -5], [26, -5]] as const) b.tube(x, H, z, true, 0x7fc8ff, 24); for (const [x, z] of [[-8, -18], [8, -18], [-6, -26], [6, -26], [-23, -22], [23, -22]] as const) b.tube(x, H, z, false, 0xffe2b8, 34);
  for (const [x, z] of [[-6, -6], [6, -6], [-6, 8], [6, 8]] as const) b.tube(x, 7.8, z, false, cool, 46); for (const y of [2.8, 5]) for (const [dx, dz] of [[1.6, 0], [-1.6, 0], [0, 1.6], [0, -1.6]] as const) b.light([dx, y, 1 + dz], 0x4fc4f0, 22);
  b.light([0, 6.5, -5], 0x9fe0ff, 40, { kind: 'spot', dir: [0, -1, 0.1], angle: 62, range: 12, realtime: true });

  b.enemy('scout', 'start', -8.5, 0, 14, 90, [[-10, 14], [10, 14]]).enemy('scout', 'start', -26, 0, 14, 180, [[-28, 14], [-14, 14]]).enemy('scout', 'start', 25, 0, 14, 180, [[28, 14], [14, 14]]).enemy('heavy', 'start', -24, 0, 21, 0, [[-28, 22], [-22, 20]]);
  b.enemy('scout', 'start', -22, 0, 3, 180, [[-28, 3.4], [-15, 3.4]]).enemy('scout', 'start', 23.2, 0, 3, 180, [[23, 2.4], [15, 6.4]]).enemy('scout', 'start', 11, 0, -4, 180, [[11, 8], [11, -7]]).enemy('marksman', 'start', -11, 0, -7.4, 180);
  b.enemy('heavy', 'core', -7, 0, -7, 180).enemy('scout', 'core', 6, 0, 4, 90).enemy('scout', 'core', -6, 0, 5, -90).enemy('scout', 'core', 0, 0, -6, 180, [[-6, -7.6], [6, -7.6]]);
  b.enemy('scout', 'w1', -22, 0, -11.5, 180, [], true).enemy('scout', 'w1', 22, 0, -11.5, 180, [], true).enemy('scout', 'w1', 0, 0, -16.5, 180, [], true);
  b.enemy('heavy', 'w2', 1.4, 0, -17.4, 180, [], true).enemy('scout', 'w2', -28, 0, 14, 180, [], true).enemy('scout', 'w2', 28, 0, 14, 180, [], true);
  b.enemy('heavy', 'w3', -5, 0, -24, 180, [], true).enemy('marksman', 'w3', 6, 0, -26, 180, [], true).enemy('scout', 'w3', 11, 0, -23, 180, [], true);
  b.pickup('ammo', -30.5, 0, 25).pickup('armor', 30.5, 0, 26.8).pickup('health', -29.6, 0, 9.6).pickup('ammo', 29.4, 0, -8).pickup('ammo', -5, 0, 9.8).pickup('health', 5, 0, 9.8).pickup('armor', -29, 0, -8);
  garage(b); containmentWing(b); labDetails(b); labClutter(b);

  return b.build({
    index: 3, id: 'lab', name: 'Complexo Ícaro', place: 'Subsolo da Hélix · 03h30',
    briefing: 'É aqui que a carga vira arma. Entre pela garagem, passe pela sala de segurança, desligue a quarentena na ala leste e copie os dados do núcleo.',
    bounds: { min: [-33, -2, -31], max: [69, 9, 67] },
    env: {
      hdri: 'machine_shop_02', sky: null, skyRotation: 0, skyIntensity: 0, envIntensity: 0.35, sun: null, fog: { color: 0x182126, near: 16, far: 90 },
      background: 0x0a1013, exposure: 1.05, fill: 0.36, particles: 'none', reverb: 0.9, ambience: 'lab',
    },
    objectives: [
      { type: 'activate', label: 'Libere o acesso na sala de segurança', terminals: ['acesso'], spawn: [], reward: 250 },
      { type: 'activate', label: 'Desligue a quarentena na ala leste', terminals: ['quarentena'], spawn: ['quar'], reward: 280 },
      { type: 'activate', label: 'Conecte-se ao núcleo', terminals: ['nucleo'], spawn: ['core'], reward: 300 },
      { type: 'defend', label: 'Proteja a cópia dos dados', seconds: 55, zone: { p: [0, 0, 1], r: 13 }, waves: [{ at: 1, group: 'w1' }, { at: 18, group: 'w2' }, { at: 36, group: 'w3' }], reward: 400 },
      { type: 'reach', label: 'Saia pela doca de carga', zone: { p: [0, 0, -27.2], r: 2.6 }, reward: 100 },
    ],
    terminals: [{ id: 'acesso', label: 'Controle de acesso', p: [-22, 0, 27.4], yaw: 0, holdSeconds: 2.5 }, { id: 'quarentena', label: 'Controle de quarentena', p: [50, 0, -28.4], yaw: 0, holdSeconds: 3 }, { id: 'nucleo', label: 'Núcleo', p: [0, 0, 5.4], yaw: Math.PI, holdSeconds: 3.5 }],
    gates: [
      { p: [0, 1.4, 11], s: [3, 2.8, 0.2], mat: 'paintedSteel', tint: 0xd0783a, opensOn: 1 }, { p: [-9, 1.3, 0.9], s: [0.2, 2.6, 2.6], mat: 'paintedSteel', tint: 0xd0783a, opensOn: 1 },
      { p: [9, 1.3, 0.9], s: [0.2, 2.6, 2.6], mat: 'paintedSteel', tint: 0xd0783a, opensOn: 1 }, { p: [0, 1.4, -9], s: [3, 2.8, 0.2], mat: 'paintedSteel', tint: 0xd0783a, opensOn: 1 },
    ],
    start: { p: [25, 0, 60.4], yaw: 0.6 }, exit: { p: [0, 0, -27.2], r: 2.6 }, reward: 850, difficulty: { reaction: 0.88, accuracy: 1.1, health: 1.1 },
  });
}
