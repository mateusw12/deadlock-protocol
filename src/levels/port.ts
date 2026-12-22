import { LevelBuilder } from './builder';
import { portDetails } from './details';
import { forklift, pallet, rack, reseed, sandbags } from './kit';
import type { LevelDef } from './types';
import { portGate, shipDeck } from './zones';

const RED = 0x9c3f2c, BLUE = 0x2f5676, GREEN = 0x47684a, OCHRE = 0xb08032, GREY = 0x868b88, TEAL = 0x2f6b6b;

/** Fase 5: porto ao pôr do sol, labirinto de contêineres, guindaste e navio atracado. */
export function port(): LevelDef {
  reseed(71);
  const b = new LevelBuilder();
  b.block(-28, -4, -42, 44, 0, 42, 'asphaltWet'); b.block(-29, -4, -42, -28, 0.02, 42, 'concrete'); b.deco([-27.4, 0.012, 0], [0.3, 0.02, 84], 'flat', { tint: 0xd8b23a });
  b.block(-140, -3.2, -160, -28.9, -3, 160, 'water', { collider: 'none', unlit: true, castShadow: false }); b.clip(-29.1, 0, -33.4, -28.7, 1.4, 17.1); b.clip(-29.1, 0, 19.5, -28.7, 1.4, 42); b.clip(-29.1, 0, -42, -28.7, 1.4, -36.6);
  for (let z = -40; z <= 40; z += 8) if (Math.abs(z + 35) > 3) { b.cyl([-28.4, 0.3, z], 0.4, 0.6, 'metalFlat', { tint: 0x2b2f30 }); b.cyl([-28.4, 0.62, z], 0.6, 0.12, 'metalFlat', { tint: 0x2b2f30, collider: 'none' }); }
  // Muros do terminal.
  b.wall(-28, 42, 44, 42, 0, 3, 'concrete', { gaps: [{ a: 9, b: 15 }, { a: 48, b: 55 }] }); b.wall(-28, -42, 44, -42, 0, 3, 'concrete'); b.wall(44, -42, 44, 42, 0, 3, 'concrete');
  for (let x = -26; x < 44; x += 1.9) for (const z of [41.9, -41.9]) if (z < 0 || !((x > -21 && x < -12) || (x > 18 && x < 27.5))) b.prop('chainlink', x + 0.9, 3, z, 0);

  // Pilhas de contêineres: corredores em X e Z, com dois atravessáveis.
  const c = (x: number, z: number, t: number, alongZ: boolean, lv = 0, open = false): void => { b.container(x, lv * 2.6, z, t, { alongZ, open }); };
  c(-18, 25, RED, true); c(-18, 25, BLUE, true, 1); c(-18, 18.6, GREEN, true); c(-10.5, 27.5, OCHRE, false); c(-10.5, 27.5, GREY, false, 1); c(-10.5, 21, BLUE, false, 0, true); c(-10.5, 21, TEAL, false, 1);
  c(-2.5, 24, RED, true); c(-2.5, 24, GREEN, true, 1); c(-2.5, 17.6, GREY, true); c(4, 28.6, TEAL, false); c(6, 20.6, OCHRE, false); c(6, 20.6, RED, false, 1);
  c(-20, 7, TEAL, false); c(-20, 7, RED, false, 1); c(-11, 9.5, GREY, true); c(-11, 3, GREEN, true, 0, true); c(-11, 3, OCHRE, true, 1); c(-3.4, 8.4, BLUE, false); c(-3.4, 8.4, RED, false, 1); c(-3.4, 1, OCHRE, false);
  c(5, 9.4, GREEN, true); c(5, 3, RED, true); c(5, 3, GREY, true, 1); c(12.4, 12, BLUE, true); c(12.4, 12, TEAL, true, 1);
  c(-19, -9, OCHRE, true); c(-12, -8, RED, false); c(-12, -8, BLUE, false, 1); c(-12, -14.6, GREEN, false); c(-3.6, -10, TEAL, true, 0, true); c(-3.6, -10, GREY, true, 1); c(3, -7, GREY, false); c(3, -13.6, RED, false); c(3, -13.6, GREEN, false, 1); c(11.6, -9, OCHRE, true);
  c(-19, -22, BLUE, false); c(-10, -22.6, GREY, true); c(-10, -22.6, RED, true, 1); c(-2, -21.6, OCHRE, false); c(-2, -21.6, TEAL, false, 1); c(6.6, -22, BLUE, true, 0, true); c(6.6, -22, GREEN, true, 1); c(-4, -30.4, RED, false); c(4.6, -31, GREY, false); c(-15, -30.8, GREEN, false); c(12.8, -29, TEAL, true);
  // Plataforma sobre contêineres (rota alta) com escadas.
  b.container(16.6, 0, 27, BLUE, { alongZ: true }); b.stairs(16.6, 17.6, '+z', 1.4, 0, 2.6, 6.3, 'grate', { rail: true }); b.rail(15.45, 24.1, 15.45, 30, 2.6); b.rail(17.8, 24.1, 17.8, 30, 2.6); b.rail(15.45, 30, 17.8, 30, 2.6);

  // Armazém leste: aberto nas duas pontas (x 21..43, z -16..14).
  b.floor(21, -16, 43, 14, 'concreteFloor', 0.02, 0.02);
  b.wall(21, -16, 21, 14, 0, 6.5, 'sheet', { tint: 0x5f7476, gaps: [{ a: 5, b: 10, y1: 4 }, { a: 19, b: 21, y1: 2.5 }] }); b.wall(43, -16, 43, 14, 0, 6.5, 'sheet', { tint: 0x5f7476, gaps: [{ a: 3, b: 27, y0: 4.2, y1: 5.4 }] });
  b.wall(21, 14, 43, 14, 0, 6.5, 'sheet', { tint: 0x5f7476, gaps: [{ a: 8, b: 13, y1: 4 }] }); b.wall(21, -16, 43, -16, 0, 6.5, 'sheet', { tint: 0x5f7476, gaps: [{ a: 9, b: 14, y1: 4 }] });
  b.block(20.6, 6.5, -16.4, 43.4, 6.7, 14.4, 'corrugated'); for (const z of [-10, -4, 2, 8]) b.deco([32, 6.25, z], [22, 0.4, 0.2], 'paintedSteel', { tint: 0x4b5453 });
  rack(b, 27, -9, -1); rack(b, 32.4, -11, -3); rack(b, 32.4, 1, 9); rack(b, 38, -9, 2); forklift(b, 27.5, 6, true); pallet(b, 36, 0.02, 10); b.crate(36, 0.16, 10, 1.1, 0.1); b.crate(24, 0.02, 11.4, 1.3, 0.2).crate(40.6, 0.02, 11.8, 1.3, 0).crate(40.6, 1.32, 11.8, 1, 0.4).crate(23, 0.02, -13.6, 1.3, 0.1);
  b.wall(36, -16, 36, -11, 0, 3.2, 'plaster', { t: 0.15, gaps: [{ a: 2, b: 3.6, y1: 2.3 }] }); b.wall(36, -11, 43, -11, 0, 3.2, 'plaster', { t: 0.15, gaps: [{ a: 1.5, b: 5, y0: 1, y1: 2.2 }] }); b.block(35.9, 3.2, -16, 43, 3.35, -10.9, 'crateWood');
  b.prop('metal_office_desk', 40, 0.02, -14.6, 0).prop('classic_laptop', 40.2, 0.81, -14.6, 0).prop('drawer_cabinet', 42.6, 0.02, -12.4, -90);
  for (const [x, z] of [[27, 11], [38, 6], [30, -6], [35, -2]] as const) b.hangingLamp(x, 6.2, z, 0xffd2a0, 750); b.tube(39.5, 3.18, -13.5, true, 0xffe6c4, 40);

  // Guindaste pórtico sobre o cais.
  const Y = 0xb98a1e;
  for (const z of [-7, 7]) { for (const x of [-26, -15.4]) { b.box([x, 7, z], [0.9, 14, 0.9], 'paintedSteel', { tint: Y }); b.box([x, 0.5, z], [1.5, 1, 2.6], 'paintedSteel', { tint: 0x3a3f41 }); } b.deco([-20.7, 13.6, z], [12, 1, 0.8], 'paintedSteel', { tint: Y }); b.deco([-20.7, 6.6, z], [13, 0.35, 0.35], 'paintedSteel', { tint: Y, rz: 0.75 }); }
  for (const x of [-26, -15.4]) b.deco([x, 13.6, 0], [0.8, 1, 14], 'paintedSteel', { tint: Y }); for (const z of [-1.3, 1.3]) b.deco([-29, 14.6, z], [40, 0.9, 0.5], 'paintedSteel', { tint: Y }); for (let i = 0; i < 13; i++) b.deco([-47.5 + i * 3.1, 14.6, 0], [0.25, 0.4, 2.6], 'paintedSteel', { tint: Y });
  b.deco([-33, 13.6, 0], [2.6, 1.4, 2.4], 'paintedSteel', { tint: 0xd8d8d0 }); for (const dx of [-1, 1]) b.deco([-33 + dx, 10.4, 0], [0.05, 5.4, 0.05], 'flat', { tint: 0x111111, unlit: true }); b.container(-33, 5.2, 0, RED, {});
  // Navio atracado.
  const hull = 0x3a2a2a; b.block(-52, -3.4, -34, -31, 2.6, 36, 'paintedSteel', { tint: hull }); b.deco([-41.5, 2.95, 1], [21.4, 0.5, 70.6], 'paintedSteel', { tint: 0x8f3324 }); b.deco([-41.5, 3.1, 1], [20.4, 0.5, 69.6], 'paintedSteel', { tint: 0x40504c });
  for (let i = 0; i < 6; i++) for (let j = 0; j < 3; j++) for (let k = 0; k < 1 + ((i * 7 + j * 5) % 3); k++) b.container(-46 + j * 4.6, 3.35 + k * 2.6, -26 + i * 6.6, [RED, BLUE, GREEN, OCHRE, GREY, TEAL][(i + j * 2 + k * 3) % 6] ?? RED, { alongZ: true });
  b.block(-50, 3.3, 20, -33, 13, 32, 'plasterClean'); for (const y of [6, 8.6, 11.4]) b.deco([-32.95, y, 26], [0.1, 0.9, 10], 'windowDark', { unlit: true }); b.block(-49, 13, 22, -36, 15, 30, 'plasterClean'); b.cyl([-43, 17, 27], 3, 4.4, 'paintedSteel', { tint: 0x8f3324 });

  // Píer de extração (noroeste) e lancha.
  b.block(-31, -0.3, -36.6, -28.9, 0, -33.4, 'wood'); b.block(-38, -0.3, -38, -31, 0, -34.6, 'wood'); for (const x of [-37.6, -34, -31.4]) for (const z of [-37.8, -34.8]) b.cyl([x, -1.2, z], 0.3, 3.4, 'wood');
  b.clip(-38, 0, -34.7, -31, 1.2, -34.5); b.clip(-38, 0, -38.1, -28.8, 1.2, -37.9); b.clip(-38.1, 0, -38, -37.9, 1.2, -34.6); b.clip(-31.1, 0, -34.6, -30.9, 1.2, -33.3); b.clip(-31, 0, -33.5, -28.8, 1.2, -33.3); b.clip(-31.1, 0, -38, -30.9, 1.2, -36.5); b.clip(-31, 0, -36.8, -28.8, 1.2, -36.6);
  b.deco([-35, -2.4, -40.4], [6.4, 1.2, 2.3], 'flat', { tint: 0xdfe3e0 }); b.deco([-35, -1.75, -40.4], [6.6, 0.14, 2.5], 'paintedSteel', { tint: 0x2f5676 }); b.deco([-34.4, -1.1, -40.4], [2.2, 1.2, 1.8], 'windowDark', { unlit: true });
  b.prop('lifebuoy', -28.6, 0.6, -32.6, 90);
  // Cobertura solta.
  for (const [x, z, r] of [[-23.4, 30, 0], [-22, 30.3, 5], [0.8, 14, 90], [16, 4, 90], [16, 5.7, 86], [-24, -3.4, 0], [-7.4, -27, 90], [16.8, -18, 10], [18.4, -18.2, -4], [-24.4, -26.5, 6]] as const) b.prop('concrete_road_barrier_02', x, 0, z, r);
  sandbags(b, -24.3, 14, 3.1, true); sandbags(b, 17.4, -7.4, 3.1, false); sandbags(b, -21.6, -34, 3.1, false); forklift(b, 11.8, -2.4, false, 0x9a3b22); b.prop('covered_car', 24, 0, 32, 70).prop('covered_car', 32, 0, -28, 15).prop('covered_car', 36, 0, 33, 100);
  b.crate(-6.2, 0, 14, 1.3, 0.2).crate(0.6, 0, 3.6, 1.2, 0.1).crate(17.4, 0, 16, 1.3, 0.3).crate(-15.4, 0, -4.4, 1.2, 0.2).crate(24, 0, -24, 1.3, 0.1).crate(25.4, 0, -23.6, 1.2, 0.3).crate(24.6, 1.3, -23.9, 1, 0.1).crate(30, 0, 22, 1.3, 0.1).crate(38, 0, -36, 1.3, 0.2);
  b.prop('barrel_01', 19.6, 0, 9, 0).prop('barrel_01', 19.8, 0, 9.8, 50).prop('barrel_03', 19.2, 0, 10.2, 0).prop('barrel_03', -23.6, 0, 20, 0).prop('barrel_01', -24.2, 0, 20.4, 90).prop('old_tyre', -26, 0, 24, 0).prop('old_tyre', -26, 0.16, 24.05, 30).prop('trashbag', 19.8, 0, -14, 0).prop('utility_box_02', 20.5, 0, 12.8, -90).prop('ammo_crate', -7.6, 0, 24.4, 0).prop('portable_generator', -14.4, 0, 14, 20);
  // Refletores altos.
  for (const [x, z] of [[-6.8, 33.6], [16, -2], [-15.2, -18.6], [19, -34], [28, 26]] as const) { b.cyl([x, 4.5, z], 0.22, 9, 'metalFlat', { tint: 0x6a6f70 }); b.deco([x, 9, z], [1.6, 0.4, 0.4], 'metalFlat', { tint: 0x3a3f41 }); b.deco([x, 8.78, z], [1.4, 0.06, 0.3], 'glowWarm', { unlit: true, castShadow: false }); b.light([x, 8.6, z], 0xffc27a, 420, { kind: 'spot', angle: 66, range: 26 }); }
  b.light([31, 5.6, -6], 0xffcf94, 60, { kind: 'spot', angle: 64, range: 12, realtime: true });

  b.enemy('scout', 'start', -6.6, 0, 31, 180, [[-14, 31.5], [0, 32]]).enemy('scout', 'start', -14.6, 0, 14, 180, [[-22, 13], [-6, 13.4]]).enemy('scout', 'start', 9, 0, 16, 180, [[9, 25], [9, 7]]).enemy('marksman', 'start', 16.6, 2.6, 28, 90).enemy('heavy', 'start', 1, 0, 5, 180, [[-7.6, 5], [1.4, 12]]);
  b.enemy('scout', 'start', -23.5, 0, 0, 180, [[-23.5, 11], [-23.5, -14]]).enemy('scout', 'start', 25, 0.02, 2, 90, [[24, 9], [24, -11]]).enemy('heavy', 'start', 35, 0.02, 0, 90, [[35, 7], [35, -9]]).enemy('scout', 'start', 8, 0, -16.8, 180, [[17, -15], [-7, -17.6]]);
  b.enemy('scout', 'w2', -24, 0, -20, 180, [], true).enemy('scout', 'w2', 18, 0, -26, 180, [], true).enemy('scout', 'w2', 34, 0, -22, 180, [], true).enemy('heavy', 'w2', -7, 0, -27.8, 180, [], true).enemy('scout', 'w2', 24, 0, 22, 90, [], true).enemy('scout', 'w2', -22, 0, 34, -90, [], true);
  b.enemy('heavy', 'boss', -24.5, 0, -30, 180, [], true).enemy('heavy', 'boss', -12, 0, -35, 180, [], true).enemy('marksman', 'boss', 0, 0, -37, 180, [], true).enemy('scout', 'boss', -20, 0, -37.5, 180, [], true).enemy('scout', 'boss', 8, 0, -36.5, 180, [], true);
  b.pickup('ammo', -10.5, 0.1, 21).pickup('health', 16.6, 2.6, 25).pickup('armor', 41, 0.02, -12).pickup('ammo', 34.6, 0.02, 5).pickup('ammo', -3.6, 0.1, -10).pickup('health', 6.6, 0.1, -22).pickup('ammo', -16, 0, -26.6);
  portGate(b); shipDeck(b); portDetails(b);

  return b.build({
    index: 4, id: 'port', name: 'Cais Morto', place: 'Terminal 5 · 18h55',
    briefing: 'O navio parte ao anoitecer. Passe pela portaria, tome o armazém, sabote o guindaste, suba a bordo para parar as máquinas e derrube a elite que protege o píer. Depois disso, a linha acaba.',
    bounds: { min: [-53, -4.5, -43], max: [45, 19, 99] },
    env: {
      hdri: 'kloppenheim_02_puresky', sky: 'kloppenheim_02_puresky', skyRotation: 0, skyIntensity: 1, envIntensity: 1.5, sun: { dir: [0.78, -0.42, 0.46], color: 0xffc48e, intensity: 4.6 },
      fog: { color: 0x8d949c, near: 35, far: 230 }, background: 0x8d949c, exposure: 0.95, fill: 0.25, particles: 'none', reverb: 1.4, ambience: 'port',
    },
    objectives: [
      { type: 'eliminate', label: 'Tome a portaria do terminal', groups: ['portaria'], spawn: ['portaria'], reward: 250 },
      { type: 'activate', label: 'Desligue o quadro do armazém', terminals: ['quadro'], reward: 250 },
      { type: 'activate', label: 'Sabote o guindaste', terminals: ['guindaste'], spawn: ['w2'], reward: 300 },
      { type: 'activate', label: 'Pare as máquinas do navio', terminals: ['navio'], spawn: ['navio'], reward: 350 },
      { type: 'eliminate', label: 'Derrube o destacamento de elite', groups: ['boss'], spawn: ['boss'], reward: 500 },
      { type: 'reach', label: 'Embarque na lancha do píer', zone: { p: [-35, 0, -36.3], r: 2.4 }, reward: 100 },
    ],
    terminals: [{ id: 'quadro', label: 'Quadro geral', p: [37.6, 0.02, -15.4], yaw: Math.PI, holdSeconds: 3 }, { id: 'guindaste', label: 'Controle do guindaste', p: [-25.2, 0, 4.4], yaw: -Math.PI / 2, holdSeconds: 3.5 }, { id: 'navio', label: 'Casa de máquinas', p: [-41.5, 3.35, 19.5], yaw: 0, holdSeconds: 3.5 }],
    gates: [], start: { p: [40, 0, 95], yaw: 0.5 }, exit: { p: [-35, 0, -36.3], r: 2.4 }, reward: 1200, difficulty: { reaction: 0.78, accuracy: 1.2, health: 1.2 },
  });
}
