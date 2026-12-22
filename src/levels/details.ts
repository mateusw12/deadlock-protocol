import type { MaterialId } from '../data/materials';
import type { LevelBuilder, SolidOpts } from './builder';
import type { V3 } from './types';

/** Acabamento do galpão e do porto. Nada aqui sorteia: assim o resto do mapa não muda de lugar. */

const STEEL = 0x5a6360, DARK = 0x33393a, YELLOW = 0xd0a020, RED = 0xa8321f, WHITE = 0xdcdad0, RUST = 0x5a3220;
const H = Math.PI / 2;

/** Pilar de aço em perfil H, com chapa de base e proteção pintada. */
export function hColumn(b: LevelBuilder, x: number, z: number, h: number, tint = STEEL, w = 0.36): void {
  b.box([x, h / 2, z], [w, h, w], 'flat', { visible: false, unlit: true });
  for (const k of [-1, 1]) b.deco([x + k * (w / 2 - 0.02), h / 2, z], [0.04, h, w], 'paintedSteel', { tint });
  b.deco([x, h / 2, z], [w - 0.08, h, 0.035], 'paintedSteel', { tint });
  b.deco([x, 0.02, z], [w + 0.24, 0.04, w + 0.24], 'metalFlat', { tint: DARK });
  for (const kx of [-1, 1]) for (const kz of [-1, 1]) b.deco([x + kx * (w / 2 + 0.06), 0.06, z + kz * (w / 2 + 0.06)], [0.05, 0.05, 0.05], 'metalFlat', { tint: 0x8a8d8c });
  for (const k of [-1, 1]) {
    b.deco([x + k * (w / 2 + 0.015), 0.62, z], [0.03, 1.16, w + 0.06], 'paintedSteel', { tint: YELLOW });
    for (const y of [0.3, 0.62, 0.94]) b.deco([x + k * (w / 2 + 0.032), y, z], [0.01, 0.13, w + 0.062], 'flat', { tint: 0x1c1d1c });
  }
  b.deco([x, h - 0.25, z], [w + 0.5, 0.05, w], 'paintedSteel', { tint });
}

/** Faixa zebrada no piso, ao longo de X ou de Z. */
export function hazard(b: LevelBuilder, x0: number, z0: number, x1: number, z1: number, y = 0): void {
  const ax = Math.abs(x1 - x0) >= Math.abs(z1 - z0), len = ax ? x1 - x0 : z1 - z0, n = Math.round(Math.abs(len) / 0.5);
  b.deco([(x0 + x1) / 2, y + 0.005, (z0 + z1) / 2], [Math.abs(x1 - x0), 0.01, Math.abs(z1 - z0)], 'flat', { tint: 0x23231f });
  for (let i = 0; i < n; i += 2) { const c = ((i + 0.5) / n) * len; b.deco([ax ? x0 + c : (x0 + x1) / 2, y + 0.009, ax ? (z0 + z1) / 2 : z0 + c], ax ? [Math.abs(len) / n, 0.01, Math.abs(z1 - z0)] : [Math.abs(x1 - x0), 0.01, Math.abs(len) / n], 'flat', { tint: YELLOW }); }
}

const line = (b: LevelBuilder, x0: number, z0: number, x1: number, z1: number, tint = YELLOW, w = 0.1, y = 0): void => {
  const ax = Math.abs(x1 - x0) >= Math.abs(z1 - z0);
  b.deco([(x0 + x1) / 2, y + 0.004, (z0 + z1) / 2], ax ? [Math.abs(x1 - x0), 0.008, w] : [w, 0.008, Math.abs(z1 - z0)], 'flat', { tint });
};

/** Esteira de carga ao longo de Z: longarinas, roletes, tambores, pés e motor. */
export function conveyor(b: LevelBuilder, x: number, z0: number, z1: number): void {
  const len = z1 - z0, mid = (z0 + z1) / 2;
  b.fixtures.belts.push({ x, z0, z1, y: 0.885, dir: -1, panel: [x - 0.72, 1.0, z1 - 0.8] });
  // Túneis de leitura nas pontas: a carga entra por um e sai pelo outro.
  for (const z of [z0 + 0.55, z1 - 0.55]) {
    const o: SolidOpts = { unlit: true };
    for (const k of [-1, 1]) b.deco([x + k * 0.6, 1.36, z], [0.08, 0.92, 1.1], 'paintedSteel', { tint: 0x2f5676, ...o });
    b.deco([x, 1.86, z], [1.28, 0.1, 1.1], 'paintedSteel', { tint: 0x2f5676, ...o });
    for (const e of [-1, 1]) { for (let i = 0; i < 7; i++) b.deco([x - 0.48 + i * 0.16, 1.4, z + e * 0.52], [0.14, 0.82 - (i % 3) * 0.02, 0.012], 'rubber', { tint: i % 2 ? 0x2c2d2c : 0x343534, ...o }); b.deco([x, 1.86, z + e * 0.56], [0.5, 0.05, 0.02], 'glowAmber', { unlit: true, castShadow: false }); }
  }
  b.box([x, 0.86, mid], [1.04, 0.05, len - 0.2], 'rubber', { tint: 0x9a9a98 });
  b.deco([x, 0.7, mid], [1.0, 0.03, len - 0.3], 'rubber', { tint: 0x707070 });
  b.clip(x - 0.6, 0, z0, x + 0.6, 0.84, z1);
  for (const k of [-1, 1]) {
    b.deco([x + k * 0.58, 0.8, mid], [0.03, 0.22, len], 'paintedSteel', { tint: 0xc79a22 });
    for (const y of [0.69, 0.91]) b.deco([x + k * 0.61, y, mid], [0.08, 0.02, len], 'paintedSteel', { tint: 0xc79a22 });
    b.cyl([x, 0.78, k < 0 ? z0 + 0.09 : z1 - 0.09], 0.2, 1.12, 'metalFlat', { rz: H, collider: 'none', tint: 0x8d9192 });
  }
  for (let z = z0 + 0.5; z < z1 - 0.3; z += 0.6) b.cyl([x, 0.78, z], 0.07, 1.1, 'metalFlat', { rz: H, collider: 'none', tint: 0x9a9ea0 });
  for (let z = z0 + 0.6; z < z1; z += 2.4) {
    for (const k of [-1, 1]) { b.deco([x + k * 0.52, 0.34, z], [0.07, 0.68, 0.07], 'paintedSteel', { tint: DARK }); b.deco([x + k * 0.52, 0.012, z], [0.2, 0.024, 0.2], 'metalFlat', { tint: DARK }); }
    b.deco([x, 0.24, z], [1.0, 0.05, 0.05], 'paintedSteel', { tint: DARK });
    b.deco([x + 0.64, 1.02, z], [0.03, 0.24, 0.05], 'metalFlat', { tint: 0x7f8485 });
  }
  b.deco([x + 0.65, 1.12, mid], [0.03, 0.05, len - 0.6], 'metalFlat', { tint: 0x9a9ea0 });
  // Motor, quadro de comando e botão de parada.
  b.deco([x, 0.46, z0 + 1.6], [0.5, 0.3, 0.42], 'paintedSteel', { tint: 0x2f5676 }); b.cyl([x + 0.36, 0.46, z0 + 1.6], 0.24, 0.3, 'metalFlat', { rz: H, collider: 'none', tint: 0x4a5052 });
  b.deco([x - 0.72, 1.0, z1 - 0.8], [0.14, 0.44, 0.32], 'paintedSteel', { tint: 0xc4c6bd }); b.deco([x - 0.72, 0.4, z1 - 0.8], [0.06, 0.8, 0.06], 'metalFlat', { tint: DARK });
  b.deco([x - 0.8, 1.1, z1 - 0.87], [0.02, 0.06, 0.06], 'glowAmber', { unlit: true, castShadow: false }); b.deco([x - 0.81, 0.96, z1 - 0.76], [0.04, 0.1, 0.1], 'flat', { tint: 0xc02818 });
}

/** Bancada de embalagem ao longo de Z, encostada numa parede a leste (`face` -1) ou oeste (1). */
export function packingTable(b: LevelBuilder, x: number, z: number, face: 1 | -1): void {
  b.box([x, 0.88, z], [0.85, 0.06, 2.2], 'crateWood', { tint: 0xe2d2b4 });
  b.clip(x - 0.42, 0, z - 1.1, x + 0.42, 0.85, z + 1.1);
  b.deco([x, 0.83, z], [0.8, 0.06, 2.14], 'paintedSteel', { tint: 0x2f5676 }); b.deco([x, 0.24, z], [0.74, 0.04, 2.04], 'metalFlat', { tint: 0x7f8485 });
  for (const kx of [-1, 1]) for (const kz of [-1, 1]) b.deco([x + kx * 0.37, 0.42, z + kz * 1.03], [0.06, 0.84, 0.06], 'paintedSteel', { tint: 0x2f5676 });
  const bx = x - face * 0.38;
  for (const k of [-1, 1]) b.deco([bx, 1.5, z + k * 1.03], [0.05, 1.2, 0.05], 'paintedSteel', { tint: 0x2f5676 });
  b.deco([bx, 1.55, z], [0.02, 0.8, 2.0], 'sheet', { tint: 0x9aa3a5 }); b.deco([bx + face * 0.15, 2.05, z], [0.34, 0.03, 2.1], 'metalFlat', { tint: 0x7f8485 });
  b.prop('cardboard_box_01', x, 0.91, z - 0.6, 12, 1.1).prop('cardboard_box_01', bx + face * 0.16, 2.07, z + 0.5, 4, 0.8).prop('plastic_crate_02', x, 0.26, z + 0.4, 90).prop('cardboard_box_01', x, 0.26, z - 0.6, 80, 1);
  b.cyl([x + face * 0.12, 0.98, z + 0.55], 0.16, 0.1, 'flat', { collider: 'none', tint: 0xa8794a }); b.cyl([bx + face * 0.05, 1.32, z + 0.2], 0.22, 0.6, 'flat', { rx: H, collider: 'none', tint: 0xb99a6a });
}

/** Extintor com placa. `nx`/`nz` apontam para fora da parede. */
function extinguisher(b: LevelBuilder, x: number, z: number, nx: number, nz: number): void {
  const wide = (d: number, w: number): [number, number] => (nx ? [d, w] : [w, d]);
  const [bx, bz] = wide(0.02, 0.44); b.deco([x + nx * 0.02, 1.7, z + nz * 0.02], [bx, 0.5, bz], 'flat', { tint: RED });
  const [wx, wz] = wide(0.02, 0.3); b.deco([x + nx * 0.032, 1.78, z + nz * 0.032], [wx, 0.12, wz], 'flat', { tint: WHITE });
  b.cyl([x + nx * 0.12, 0.98, z + nz * 0.12], 0.17, 0.52, 'paintedSteel', { collider: 'none', tint: 0xc0281a }); b.cyl([x + nx * 0.12, 1.28, z + nz * 0.12], 0.07, 0.1, 'metalFlat', { collider: 'none', tint: 0x202222 });
}

/** Exaustor de parede. */
function fan(b: LevelBuilder, x: number, y: number, z: number, nx: number, nz: number, d = 1.3): void {
  const o: SolidOpts = { collider: 'none', rz: nx ? H : 0, rx: nz ? H : 0 };
  b.cyl([x, y, z], d + 0.16, 0.24, 'metalFlat', { ...o, tint: 0x6a6f70 }); b.cyl([x + nx * 0.125, y, z + nz * 0.125], d, 0.02, 'flat', { ...o, tint: 0x0d0f10 }); b.cyl([x + nx * 0.16, y, z + nz * 0.16], 0.24, 0.08, 'metalFlat', { ...o, tint: 0x8a8d8c });
  for (let i = 0; i < 3; i++) { const a = (i * Math.PI) / 3; b.deco([x + nx * 0.15, y, z + nz * 0.15], nx ? [0.02, d * 0.94, 0.2] : [0.2, d * 0.94, 0.02], 'metalFlat', { tint: 0x7c8182, rx: nx ? a : 0, rz: nz ? a : 0 }); }
  for (const k of [-0.3, 0, 0.3]) b.deco([x + nx * 0.2, y + k * d, z + nz * 0.2], nx ? [0.015, 0.015, d] : [d, 0.015, 0.015], 'metalFlat', { tint: 0x4a4d4c });
}

/** Duto de ventilação ao longo de Z com flanges, bocas e tirantes. */
function duct(b: LevelBuilder, x: number, y: number, z0: number, z1: number, d: number, top: number): void {
  b.pipe([x, y, z0], [x, y, z1], d, 0xb4b9b8, 'metalFlat');
  for (let z = z0; z <= z1 + 0.01; z += 3) {
    b.cyl([x, y, z], d + 0.1, 0.06, 'metalFlat', { rx: H, collider: 'none', tint: 0x8d9291 });
    for (const k of [-1, 1]) b.deco([x + k * (d / 2 + 0.03), (y + top) / 2, z], [0.02, top - y, 0.02], 'metalFlat', { tint: 0x4a4d4c });
    if (z + 1.5 < z1) { b.deco([x - d * 0.36, y - d * 0.36, z + 1.5], [0.36, 0.05, 0.8], 'metalFlat', { tint: 0x3a3e40, rz: Math.PI / 4 }); }
  }
}

/** Eletrocalha ao longo de X ou Z, com cabos. */
function tray(b: LevelBuilder, p0: V3, p1: V3): void {
  const ax = Math.abs(p1[0] - p0[0]) > Math.abs(p1[2] - p0[2]), len = ax ? Math.abs(p1[0] - p0[0]) : Math.abs(p1[2] - p0[2]);
  const c: V3 = [(p0[0] + p1[0]) / 2, p0[1], (p0[2] + p1[2]) / 2];
  const put = (o: number, dy: number, w: number, h: number, mat: MaterialId, tint: number): void => { b.deco(ax ? [c[0], c[1] + dy, c[2] + o] : [c[0] + o, c[1] + dy, c[2]], ax ? [len, h, w] : [w, h, len], mat, { tint }); };
  put(0, 0, 0.36, 0.02, 'metalFlat', 0x9a9ea0); for (const k of [-1, 1]) put(k * 0.18, 0.05, 0.02, 0.1, 'metalFlat', 0x9a9ea0);
  put(-0.09, 0.04, 0.06, 0.05, 'flat', 0x1a1b1c); put(0.0, 0.035, 0.05, 0.04, 'flat', 0x7a2a1c); put(0.09, 0.04, 0.06, 0.05, 'flat', 0x24282a);
}

/** Galpão 12: estrutura, instalações e marcações. */
export function warehouseDetails(b: LevelBuilder): void {
  // Telhado do salão: terças, dutos, sprinklers.
  for (const x of [-20.4, -17.2, -14, -7, -3.6, -0.2, 3.2, 6, 12, 15.2, 18.4, 21]) b.deco([x, 8.97, 0], [0.08, 0.16, 60], 'paintedSteel', { tint: 0x4b5453 });
  duct(b, 19.4, 7.1, -15, 21, 0.8, 8.9); tray(b, [-12.4, 7.55, -29], [-12.4, 7.55, 29]);
  for (const x of [-5, 6.6]) { b.pipe([x, 7.6, -29], [x, 7.6, 29], 0.09, RED); for (let z = -24; z <= 24; z += 6) b.cyl([x, 7.48, z], 0.07, 0.16, 'metalFlat', { collider: 'none', tint: 0xb9a060 }); }
  // Montantes das paredes, alinhados às treliças.
  for (let z = -27; z <= 27; z += 6) {
    for (const s of [-1, 1]) {
      const y0 = s > 0 && (z === -3 || z === 9) ? 3.75 : 0;
      b.deco([s * 21.72, (y0 + 8) / 2, z], [0.2, 8 - y0, 0.26], 'paintedSteel', { tint: STEEL }); b.deco([s * 21.6, (y0 + 8) / 2, z], [0.04, 8 - y0, 0.34], 'paintedSteel', { tint: STEEL });
      b.deco([s * 20.9, 7.5, z], [1.9, 0.09, 0.09], 'paintedSteel', { tint: STEEL, rz: s * -0.6 });
    }
  }
  b.deco([-21.77, 3.25, 0], [0.14, 0.16, 60], 'concrete', { tint: 0xb9b5aa }); b.deco([-21.76, 0.14, 0], [0.12, 0.28, 60], 'concrete', { tint: 0x8d8a82 });
  for (const [z0, z1] of [[-30, -4.1], [0.1, 7.9], [12.1, 30]] as const) { b.deco([21.76, 0.14, (z0 + z1) / 2], [0.12, 0.28, z1 - z0], 'concrete', { tint: 0x8d8a82 }); }
  b.deco([21.77, 3.25, -17], [0.14, 0.16, 25.6], 'concrete', { tint: 0xb9b5aa }); b.deco([21.77, 3.25, 21], [0.14, 0.16, 17.6], 'concrete', { tint: 0xb9b5aa });
  // Parede da doca: barrado escuro, friso, conduítes e proteção das quinas.
  const gaps = [{ a: 7, b: 9.4, y1: 2.5 }, { a: 25, b: 31, y1: 3.8 }];
  b.wall(-21.8, 21, 21.8, 21, 0, 1.25, 'brickPainted', { t: 0.39, tint: 0x5f7a72, collider: 'none', gaps: gaps.map((g) => ({ a: g.a - 0.2, b: g.b - 0.2 })) }); b.wall(-21.8, 21, 21.8, 21, 1.25, 0.07, 'flat', { t: 0.4, tint: YELLOW, collider: 'none', gaps: gaps.map((g) => ({ a: g.a - 0.2, b: g.b - 0.2 })) });
  for (const x of [3, 9]) for (const s of [-1, 1]) { b.deco([x, 0.75, 21 + s * 0.2], [0.24, 1.5, 0.08], 'paintedSteel', { tint: YELLOW }); for (const y of [0.35, 0.75, 1.15]) b.deco([x, y, 21 + s * 0.243], [0.24, 0.16, 0.01], 'flat', { tint: 0x1c1d1c }); }
  for (const s of [-1, 1]) {
    const z = 21 + s * 0.22;
    b.deco([-3, 3.4, z], [23, 0.05, 0.05], 'metalFlat', { tint: 0x8a8d8c }); for (const x of [-8, -2.2, 13]) { b.deco([x, 2.6, z], [0.04, 1.6, 0.04], 'metalFlat', { tint: 0x8a8d8c }); b.deco([x, 1.7, z + s * 0.04], [0.34, 0.46, 0.14], 'paintedSteel', { tint: 0x9aa3a5 }); }
    b.deco([-5, 3, z], [1.7, 0.6, 0.03], 'flat', { tint: 0x1f4a63 }); b.deco([-5, 3, z + s * 0.02], [1.4, 0.07, 0.01], 'flat', { tint: WHITE }); b.deco([-5.2, 2.86, z + s * 0.02], [1.0, 0.05, 0.01], 'flat', { tint: WHITE }); b.deco([-5.2, 3.14, z + s * 0.02], [1.0, 0.05, 0.01], 'flat', { tint: WHITE });
    extinguisher(b, 0.6, 21 + s * 0.2, 0, s);
  }
  extinguisher(b, -21.7, -6, 1, 0); extinguisher(b, 21.7, 5, -1, 0);
  fan(b, 21.78, 6.4, -12, -1, 0); fan(b, 21.78, 6.4, 0, -1, 0); fan(b, 8, 7, -29.7, 0, 1, 1.5); fan(b, -4, 7, -29.7, 0, 1, 1.5);
  // Piso: juntas, corredores e zebrado diante dos portões.
  for (let z = -25; z <= 25; z += 5) line(b, -21.7, z, 21.7, z, 0x3b352e, 0.025, -0.002); for (const x of [-16, -8.6, 0.6, 8, 16]) line(b, x, -29.6, x, 29.6, 0x3b352e, 0.025, -0.002);
  for (const x of [-7.5, -5.5, -2.8, -0.8, 2, 4]) for (const [z0, z1] of [[-14, -3], [3, 14]] as const) line(b, x, z0, x, z1);
  for (const z of [-15.2, 15.2]) line(b, -9.4, z, 9.4, z); for (const x of [-9.4, 9.4]) line(b, x, -15.2, x, 15.2);
  hazard(b, 20.7, -4, 21.7, 0); hazard(b, 20.7, 8, 21.7, 12); hazard(b, 3, 19.6, 9, 20.4); hazard(b, -18, -29.6, -14, -28.9); hazard(b, 3, 29, 7, 29.7);
  // Triagem: terças, dutos e vigas com abas.
  for (let x = 24; x <= 57; x += 2.75) b.deco([x, 7.33, -8], [0.08, 0.14, 43.6], 'paintedSteel', { tint: 0x4b5453 });
  for (let z = -26; z <= 12; z += 7.6) for (const y of [6.9, 7.28]) b.deco([40, y, z], [35.6, 0.04, 0.36], 'paintedSteel', { tint: 0x4b5453 });
  duct(b, 46.8, 6.35, -14, 13, 0.75, 7.3); tray(b, [33.4, 6.6, -29], [33.4, 6.6, 13]); b.pipe([29, 6.72, -29], [29, 6.72, 13.4], 0.09, RED); b.pipe([42.4, 6.72, -29], [42.4, 6.72, 13.4], 0.09, RED);
  for (const z of [-20, -7, 6]) for (const x of [31, 40, 49]) for (const s of [-1, 1]) b.deco([x + s * 0.62, 6.5, z], [1.2, 0.08, 0.08], 'paintedSteel', { tint: STEEL, rz: s * 0.7 });
  for (let z = -26; z <= 12; z += 7.6) { const y0 = 0; b.deco([57.7, (y0 + 7.3) / 2, z], [0.2, 7.3, 0.28], 'paintedSteel', { tint: STEEL }); if (Math.abs(z + 3.2) > 1.5 && Math.abs(z - 12) > 0.2) b.deco([22.3, 3.65, z], [0.2, 7.3, 0.28], 'paintedSteel', { tint: STEEL }); }
  for (const x of [28, 34, 40, 46, 52]) for (const z of [-29.7, 13.7]) b.deco([x, 3.65, z], [0.28, 7.3, 0.2], 'paintedSteel', { tint: STEEL });
  b.deco([57.76, 0.14, -8], [0.12, 0.28, 43.6], 'concrete', { tint: 0x8d8a82 }); b.deco([40, 0.14, -29.76], [35.6, 0.28, 0.12], 'concrete', { tint: 0x8d8a82 }); b.deco([40, 0.14, 13.76], [35.6, 0.28, 0.12], 'concrete', { tint: 0x8d8a82 });
  fan(b, 57.76, 5.6, 6, -1, 0); fan(b, 57.76, 5.6, -5, -1, 0); fan(b, 29, 5.8, -29.7, 0, 1); extinguisher(b, 57.7, -12.6, -1, 0); extinguisher(b, 37, 13.8, 0, -1);
  for (let z = -25; z <= 10; z += 5) line(b, 22.3, z, 57.7, z, 0x3b352e, 0.025, -0.002); for (const x of [28, 34, 40, 46, 52]) line(b, x, -29.6, x, 13.6, 0x3b352e, 0.025, -0.002);
  for (const x of [34, 37, 43.1, 46.1]) line(b, x, -24.6, x, 11.6); for (let i = 0; i < 6; i++) b.deco([38.2 + i * 0.75, 0.005, -6.5], [0.4, 0.01, 1.8], 'flat', { tint: WHITE });
  hazard(b, 22.3, -4, 23.2, 0); hazard(b, 22.3, 8, 23.2, 12); hazard(b, 48, -15.6, 57.6, -15.1);
  packingTable(b, 57, 0.4, -1); packingTable(b, 57, 4.4, -1); packingTable(b, 57, 8.4, -1);
  // Bordas dos mezaninos em amarelo, com viga por baixo.
  for (const [x, z, sx, sz] of [[-6.4, -27.16, 30.9, 0.06], [15.4, -16.96, 12.9, 0.06], [52.9, -15.96, 9.8, 0.06]] as const) b.deco([x, 3.4, z], [sx, 0.22, sz], 'paintedSteel', { tint: 0xc79a22 });
  for (let z = -29; z <= -18; z += 2.2) { b.deco([15.4, 3.2, z], [12.8, 0.2, 0.1], 'paintedSteel', { tint: STEEL }); b.deco([53, 3.2, z], [9.8, 0.2, 0.1], 'paintedSteel', { tint: STEEL }); }
}

/** Bobina de cabo em pé. */
export function spool(b: LevelBuilder, x: number, z: number, d: number, alongX: boolean, tint: number, y = 0): void {
  const o: SolidOpts = alongX ? { rz: H } : { rx: H }, at = (k: number): V3 => (alongX ? [x + k, y + d / 2, z] : [x, y + d / 2, z + k]);
  b.cyl(at(0), d * 0.72, 0.8, 'rubber', { ...o, tint, collider: 'none' }); for (const k of [-0.44, 0.44]) { b.cyl(at(k), d, 0.08, 'crateWood', { ...o, tint: 0xb59a78, collider: 'none' }); b.cyl(at(k * 1.1), d * 0.22, 0.02, 'metalFlat', { ...o, tint: DARK, collider: 'none' }); }
  const h = alongX ? [0.5, d / 2] : [d / 2, 0.5]; b.clip(x - h[0]!, y, z - h[1]!, x + h[0]!, y + d, z + h[1]!, 'world');
}
export function cone(b: LevelBuilder, x: number, z: number, y0 = 0): void {
  b.deco([x, y0 + 0.02, z], [0.36, 0.04, 0.36], 'rubber', { tint: 0x303030 });
  ([[0.26, 0.13, 0xd8501c], [0.2, 0.31, WHITE], [0.14, 0.45, 0xd8501c], [0.08, 0.59, 0xd8501c]] as const).forEach(([d, y, t]) => b.cyl([x, y0 + y, z], d, 0.18, 'flat', { collider: 'none', tint: t }));
}
/** Pilha de paletes, boa como cobertura baixa. */
export function pallets(b: LevelBuilder, x: number, z: number, n: number, y0 = 0): void {
  for (let i = 0; i < n; i++) { const y = y0 + i * 0.15; b.deco([x, y + 0.13, z], [1.2, 0.03, 1.0], 'crateWood', { tint: 0xb59a78, ry: ((i * 37) % 9 - 4) * 0.012 }); for (const k of [-0.5, 0, 0.5]) b.deco([x + k, y + 0.06, z], [0.12, 0.11, 0.98], 'crateFrame', { tint: 0xc0a888 }); }
  b.clip(x - 0.6, y0, z - 0.5, x + 0.6, y0 + n * 0.15, z + 0.5, 'world');
}
/** Silhueta distante: sem colisão, sem sombra e fora do atlas de luz. */
const FAR: SolidOpts = { unlit: true, castShadow: false };
function farCrane(b: LevelBuilder, x: number, z: number, y: number, s: number, tint: number): void {
  for (const dx of [-7, 7]) for (const dz of [-4, 4]) b.deco([x + dx * s, y + 14 * s, z + dz * s], [1.1 * s, 28 * s, 1.1 * s], 'flat', { tint, ...FAR });
  b.deco([x, y + 28 * s, z], [16 * s, 1.6 * s, 9.4 * s], 'flat', { tint, ...FAR }); b.deco([x + 10 * s, y + 30 * s, z], [58 * s, 1.3 * s, 2.4 * s], 'flat', { tint, ...FAR }); b.deco([x, y + 36 * s, z], [1.2 * s, 14 * s, 3 * s], 'flat', { tint, ...FAR });
  b.deco([x + 14 * s, y + 36 * s, z], [30 * s, 0.4 * s, 0.4 * s], 'flat', { tint, rz: -0.42, ...FAR }); b.deco([x - 6 * s, y + 36 * s, z], [16 * s, 0.4 * s, 0.4 * s], 'flat', { tint, rz: 0.75, ...FAR });
}

/** Cais Morto: piso, cais, navio, guindaste, tanques, armazém e horizonte. */
export function portDetails(b: LevelBuilder): void {
  // Trilhos do guindaste e canaletas.
  for (const x of [-26, -15.4]) { b.deco([x, 0.003, 21], [0.7, 0.006, 126], 'concreteWorn', { tint: 0xa09c92 }); for (const k of [-0.16, 0.16]) b.deco([x + k, 0.012, 21], [0.07, 0.024, 126], 'metalFlat', { tint: 0x5a4a40 }); }
  for (const [x, z0, z1] of [[-22.8, -40, 96], [19.4, -40, 40]] as const) for (let z = z0; z < z1; z += 8) { b.deco([x, 0.004, z], [0.44, 0.008, 1.6], 'metalFlat', { tint: 0x2a2d2e }); for (let i = 0; i < 6; i++) b.deco([x, 0.01, z - 0.65 + i * 0.26], [0.4, 0.008, 0.07], 'metalFlat', { tint: 0x7a7f80 }); }
  // Pintura: vagas de contêiner, faixas e zebrado.
  for (const [x, z, w, d] of [[-10.5, 24.2, 8, 10.4], [6, 20.6, 8, 4], [-3.4, 8.4, 8, 4], [-12, -11.3, 8, 10], [3, -10.3, 8, 10], [-2, -21.6, 8, 4], [-19, -22, 8, 4], [5, 6.2, 4, 13.4], [12.4, 12, 4, 8]] as const) { for (const k of [-1, 1]) { line(b, x - w / 2, z + (k * d) / 2, x + w / 2, z + (k * d) / 2, WHITE, 0.12); line(b, x + (k * w) / 2, z - d / 2, x + (k * w) / 2, z + d / 2, WHITE, 0.12); } }
  for (let z = -39; z < 96; z += 3.4) if (z < 38 || z > 46) b.deco([18.6, 0.005, z], [0.14, 0.01, 1.7], 'flat', { tint: WHITE });
  hazard(b, -18, 42.6, -14, 43.3); hazard(b, 20, 42.6, 27, 43.3); hazard(b, 20.1, -11, 20.8, -6); hazard(b, 29, 14.4, 34, 15.1); hazard(b, 14.6, 77, 39.4, 77.6); hazard(b, 14.6, 88.6, 39.4, 89.2);
  for (const [x, z, w, d] of [[-8, 34, 7, 3], [14, 24, 3.4, 6], [28, -30, 6, 5], [-22, -14, 4, 5], [9, -26, 3, 4], [30, 28, 5, 3], [6, 56, 6, 4], [28, 70, 4, 7], [-10, 94, 9, 3], [0, 37, 4, 4]] as const) b.deco([x, 0.002, z], [w, 0.004, d], 'asphalt', { tint: 0x77787a });
  for (const [x, z, d] of [[-7.4, 14.6, 2.4], [-6.2, 15.4, 1.5], [9.2, 5, 1.9], [9.6, 6.2, 1.2], [-22.6, 5.4, 2.6], [-23.8, 6.4, 1.7], [16, 21.4, 2.2], [-14.6, -5.6, 1.8], [15.6, -14.6, 2.8], [16.9, -13.6, 1.6], [12, 67, 2.6], [13.2, 66, 1.6], [-4, 47.4, 2.2], [22, 91.4, 2.8], [23.6, 92.2, 1.8], [-8, -34.4, 2.6], [-6.6, -35.2, 1.5], [26.4, 20, 2.2], [32, 42.8, 0.01]] as const) if (d > 0.1) b.cyl([x, 0.004, z], d, 0.008, 'puddle', { collider: 'none' });
  // Borda do cais: zebrado, defensas e amarras.
  for (let z = -41; z < 97; z += 1.6) if (z < 16.4 || z > 20) b.deco([-28.78, 0.03, z], [0.42, 0.02, 0.8], 'flat', { tint: YELLOW });
  for (let z = -32; z < 96; z += 5.3) if (z < 16 || z > 21) { b.cyl([-29.16, -0.75, z], 1.15, 0.3, 'rubber', { rz: H, collider: 'none', tint: 0x4a4a4a }); b.cyl([-29.33, -0.75, z], 0.5, 0.02, 'flat', { rz: H, collider: 'none', tint: 0x101112 }); }
  for (const z of [-24, -8, 0, 32]) { const dx = 2.7, dy = 2.5; b.deco([-28.4 - dx / 2, 0.62 + dy / 2, z], [Math.hypot(dx, dy), 0.09, 0.09], 'flat', { tint: 0xb8a884, rz: -Math.atan2(dy, dx), ...FAR }); b.cyl([-27.2, 0.07, z + 0.9], 0.8, 0.14, 'flat', { collider: 'none', tint: 0xa8976f }); b.cyl([-27.2, 0.18, z + 0.9], 0.56, 0.1, 'flat', { collider: 'none', tint: 0xb8a884 }); }
  // Casco: faixas, chapas, escovéns e ferrugem escorrida.
  const hx = -30.98; b.deco([hx, 2.3, 1], [0.05, 0.1, 69.8], 'flat', { tint: WHITE }); b.deco([hx, -1.9, 1], [0.05, 1.2, 69.9], 'paintedSteel', { tint: 0x8f3324 }); b.deco([hx, -1.26, 1], [0.05, 0.06, 69.9], 'flat', { tint: WHITE });
  for (const y of [0.2, 1.4]) b.deco([hx, y, 1], [0.03, 0.03, 69.8], 'paintedSteel', { tint: 0x2a1e1e });
  for (let i = 0; i < 17; i++) { const z = -32 + i * 4.1; b.deco([hx, 0.6, z], [0.03, 3.8, 0.03], 'paintedSteel', { tint: 0x2a1e1e }); if (i % 2) { b.deco([hx, 1.9, z + 1.6], [0.06, 0.16, 0.44], 'flat', { tint: 0x0c0d0d }); b.deco([hx + 0.012, 1.05, z + 1.6], [0.02, 1.6, 0.16], 'rust', { tint: 0xb06a44 }); b.deco([hx + 0.012, 1.3, z + 1.76], [0.02, 1.0, 0.07], 'flat', { tint: RUST }); } }
  for (let i = 0; i < 6; i++) b.cyl([hx, 1.72, 22 + i * 1.8], 0.42, 0.06, 'windowDark', { rz: H, collider: 'none', unlit: true });
  for (let i = 0; i < 9; i++) b.deco([hx, -1 + i * 0.36, -31.4], [0.04, 0.05, i % 2 ? 0.2 : 0.36], 'flat', { tint: WHITE });
  b.deco([hx, 1.72, -22], [0.05, 0.62, 7.4], 'flat', { tint: 0x1c1616 }); for (let i = 0; i < 9; i++) b.deco([hx + 0.02, 1.72, -25.2 + i * 0.8], [0.04, 0.42, i % 3 === 1 ? 0.3 : 0.46], 'flat', { tint: WHITE });
  // Superestrutura: passadiços, portas, mastro e chaminé.
  for (const y of [5.3, 7.9, 10.6]) { b.deco([-41.5, y, 19.4], [17.4, 0.12, 1.2], 'paintedSteel', { tint: 0x8d938f }); b.rail(-50, 18.86, -33, 18.86, y + 0.05, 0xb9b6a8); for (let i = 0; i < 5; i++) b.deco([-48 + i * 3.4, y + 1.35, 19.97], [1.5, 0.8, 0.06], 'windowDark', { unlit: true }); }
  for (const x of [-47, -36.4]) { b.deco([x, 4.35, 19.96], [0.95, 2, 0.08], 'paintedSteel', { tint: 0x5f6d70 }); b.cyl([x, 4.75, 19.9], 0.34, 0.06, 'windowDark', { rx: H, collider: 'none', unlit: true }); }
  b.cyl([-40, 17.4, 24], 0.28, 5.4, 'metalFlat', { collider: 'none', tint: 0xb9b6a8 }); b.deco([-40, 19, 24], [3.6, 0.12, 0.12], 'metalFlat', { tint: 0xb9b6a8 }); b.deco([-40, 20.2, 24], [2.4, 0.24, 0.3], 'flat', { tint: WHITE, ry: 0.5 }); b.cyl([-43, 17.6, 27], 3.06, 0.7, 'flat', { collider: 'none', tint: WHITE }); b.cyl([-43, 19.24, 27], 2.7, 0.1, 'flat', { collider: 'none', tint: 0x101112 });
  // Guindaste: cabine, escada, zebrado dos pés e sinaleiros.
  b.deco([-24.2, 12.1, 3.2], [2, 1.9, 1.8], 'paintedSteel', { tint: WHITE }); b.deco([-25.22, 12, 3.2], [0.06, 1.2, 1.6], 'windowDark', { unlit: true }); b.deco([-24.2, 12, 2.28], [1.6, 1.1, 0.06], 'windowDark', { unlit: true });
  for (const k of [-0.22, 0.22]) b.deco([-14.88, 6.8, 7 + k], [0.05, 12.6, 0.05], 'metalFlat', { tint: 0x9a9ea0 }); for (let y = 0.8; y < 13; y += 0.4) b.deco([-14.88, y, 7], [0.04, 0.04, 0.42], 'metalFlat', { tint: 0x9a9ea0 });
  for (const z of [-7, 7]) for (const x of [-26, -15.4]) { for (const y of [1.3, 1.9, 2.5]) b.deco([x, y, z], [0.93, 0.3, 0.93], 'flat', { tint: 0x1c1d1c }); for (const k of [-0.9, 0.9]) b.cyl([x, 0.3, z + k], 0.56, 0.5, 'metalFlat', { rz: H, collider: 'none', tint: 0x4a4f50 }); b.deco([x, 14.2, z], [0.2, 0.2, 0.2], 'glowRed', { unlit: true, castShadow: false }); }
  // Armazém: montantes, calhas, molduras dos portões e respiros.
  const W = 0x4d6062;
  for (let z = -16; z <= 14; z += 5) for (const [x, k] of [[21, -1], [43, 1]] as const) if (!(x === 21 && (z === -6 || z === 4))) { b.deco([x + k * 0.22, 3.25, z], [0.14, 6.5, 0.24], 'paintedSteel', { tint: W }); b.deco([x - k * 0.24, 3.25, z], [0.18, 6.5, 0.26], 'paintedSteel', { tint: STEEL }); }
  for (const [z, k] of [[14, 1], [-16, -1]] as const) for (const x of [21, 26, 37.6, 43]) b.deco([x, 3.25, z + k * 0.22], [0.24, 6.5, 0.14], 'paintedSteel', { tint: W });
  for (const [x0, x1, z] of [[29, 34, 14], [30, 35, -16]] as const) { for (const x of [x0, x1]) b.deco([x, 2.05, z], [0.2, 4.1, 0.5], 'paintedSteel', { tint: YELLOW }); b.deco([(x0 + x1) / 2, 4.1, z], [x1 - x0 + 0.2, 0.24, 0.5], 'paintedSteel', { tint: YELLOW }); }
  for (const z of [-11, -6]) b.deco([21, 2.05, z], [0.5, 4.1, 0.2], 'paintedSteel', { tint: YELLOW }); b.deco([21, 4.1, -8.5], [0.5, 0.24, 5.2], 'paintedSteel', { tint: YELLOW });
  for (const k of [-0.42, 0.42]) b.deco([32 + k * 53.4, 6.42, -1], [0.22, 0.2, 31], 'metalFlat', { tint: 0x7a7f80 }); for (const z of [-15.6, 13.4]) b.deco([20.6, 3.2, z], [0.12, 6.4, 0.12], 'metalFlat', { tint: 0x7a7f80 });
  for (const z of [-11, -1, 9]) { b.cyl([32, 7.1, z], 1.1, 0.8, 'metalFlat', { collider: 'none', tint: 0x9a9ea0 }); b.cyl([32, 7.6, z], 1.4, 0.12, 'metalFlat', { collider: 'none', tint: 0x9a9ea0 }); }
  b.deco([20.8, 5.3, 1], [0.06, 1.2, 1.2], 'flat', { tint: 0xc8641e }); b.deco([20.76, 5.3, 1], [0.04, 0.8, 0.22], 'flat', { tint: WHITE });
  for (let x = 23; x < 43; x += 3.2) b.deco([x, 6.44, -1], [0.08, 0.12, 29.6], 'paintedSteel', { tint: 0x4b5453 }); duct(b, 24, 5.7, -13, 11, 0.6, 6.4); b.pipe([41, 6, -10], [41, 6, 13.6], 0.09, RED); for (const x of [25.4, 28.6, 34, 36.4]) line(b, x, -12, x, 12, YELLOW, 0.1, 0.02); extinguisher(b, 42.8, 5, -1, 0); fan(b, 25, 5.4, 13.8, 0, -1);
  // Portaria: luminárias embutidas, balizas e bases.
  for (const x of [19, 23.4, 27.6, 31.4, 35]) for (const z of [80.6, 85.4]) b.deco([x, 5.18, z], [1.5, 0.05, 0.5], 'glowWhite', { unlit: true, castShadow: false, tint: 0xffe9c8 });
  for (const x of [15, 23, 31, 39]) for (const z of [79.4, 86.6]) { b.deco([x, 0.3, z], [0.7, 0.6, 0.7], 'concrete'); b.deco([x, 1.1, z], [0.43, 0.9, 0.43], 'paintedSteel', { tint: YELLOW }); }
  for (const x of [19, 27, 35]) for (const z of [78.6, 87.4]) for (const k of [-0.7, 0.7]) { b.cyl([x + k, 0.55, z], 0.2, 1.1, 'paintedSteel', { tint: YELLOW }); b.cyl([x + k, 0.8, z], 0.206, 0.14, 'flat', { collider: 'none', tint: 0x1c1d1c }); }
  for (const x of [16.6, 20.6, 24.8, 28.8, 32.8]) for (let i = 0; i < 4; i++) b.deco([x - 0.9 + i * 0.6, 0.04, 75.4], [0.6, 0.08, 0.36], 'rubber', { tint: i % 2 ? 0x303030 : 0xe0b020 });
  b.deco([27, 6.3, 77.9], [9, 1.1, 0.16], 'flat', { tint: 0x14303c }); for (let i = 0; i < 11; i++) b.deco([23.2 + i * 0.76, 6.3, 77.8], [i % 4 === 2 ? 0.26 : 0.5, 0.6, 0.06], 'flat', { tint: WHITE });
  // Tanques: anéis de solda, escada marinheiro, guarda-corpo e registro.
  for (const [x, z] of [[-20, 56], [-9, 56], [-20, 67], [-9, 67]] as const) {
    for (const y of [2.6, 3.9, 5.2, 6.5]) b.cyl([x, y, z], 7.44, 0.05, 'paintedSteel', { collider: 'none', tint: 0x9da099 });
    const s = x < -14 ? 1 : -1, lx = x + s * 3.82; for (const k of [-0.24, 0.24]) b.deco([lx, 3.7, z + k], [0.05, 7.4, 0.05], 'metalFlat', { tint: 0x7a7f80 }); for (let y = 0.4; y < 7.3; y += 0.38) b.deco([lx, y, z], [0.04, 0.04, 0.48], 'metalFlat', { tint: 0x7a7f80 });
    for (let i = 0; i < 12; i++) { const a = (i / 12) * Math.PI * 2; b.deco([x + Math.sin(a) * 3.6, 7.6, z + Math.cos(a) * 3.6], [0.05, 1, 0.05], 'metalFlat', { tint: 0x8a8f8c, ...FAR }); b.deco([x + Math.sin(a + 0.262) * 3.48, 8.08, z + Math.cos(a + 0.262) * 3.48], [1.86, 0.05, 0.05], 'metalFlat', { tint: 0x8a8f8c, ry: a + 0.262, ...FAR }); }
    b.deco([x, 4.6, z - 3.7], [2.2, 1.1, 0.14], 'flat', { tint: 0xc8641e }); b.deco([x, 4.6, z - 3.78], [1.5, 0.2, 0.04], 'flat', { tint: WHITE }); b.cyl([x + s * 2.2, 0.5, z + (z < 60 ? 3.3 : -3.3)], 0.5, 0.12, 'paintedSteel', { rx: H, collider: 'none', tint: RED });
  }
  // Carga solta.
  spool(b, -25, 37, 1.7, false, 0x33393c); spool(b, -23.4, 37.3, 1.4, false, 0x7a3a20); spool(b, 41.4, 24, 1.9, true, 0x33393c); spool(b, 41.2, 27, 1.5, true, 0x2f5676); spool(b, 40, -24, 1.7, false, 0x7a3a20); spool(b, -5, 94.6, 1.7, true, 0x33393c);
  pallets(b, 22.4, 20.6, 6); pallets(b, 41.8, 18, 9); pallets(b, 28, -39.6, 7); pallets(b, 34.4, -39.4, 4); pallets(b, 21.6, 46.4, 6); pallets(b, 41.6, 92, 8);
  for (const [x, z] of [[13.2, 34], [14.6, 34.4], [16, 34.2], [20.6, 39], [27, 39], [-21.4, -38.6], [13.4, 74.6], [12.6, 73.4], [-13.6, 47], [-16, 47.2], [22, 72.8]] as const) cone(b, x, z);
  // Horizonte: outros terminais, navios fundeados e a cidade atrás do porto.
  for (const [x, z, s, t] of [[-118, -58, 1, 0x4a525a], [-124, -26, 1.1, 0x525a62], [-120, 66, 0.95, 0x4a525a], [-126, 104, 1.1, 0x525a62], [70, -70, 0.9, 0x5a5348], [96, 20, 1.1, 0x5a5348], [84, 120, 1, 0x5a5348]] as const) farCrane(b, x, z, -2, s, t);
  b.deco([-134, -1, 20], [16, 5, 300], 'flat', { tint: 0x3f474c, ...FAR }); for (let i = 0; i < 16; i++) b.deco([-131, 4 + (i * 7) % 9 / 2, -120 + i * 18], [14, 8 + ((i * 5) % 7) * 1.6, 13], 'flat', { tint: [0x59636b, 0x4d565e, 0x636a6c][i % 3]!, ...FAR });
  for (const [x, z, l] of [[-92, -96, 46], [-98, 130, 40]] as const) { b.deco([x, 0, z], [9, 7, l], 'flat', { tint: 0x40302f, ...FAR }); b.deco([x, 9, z + l * 0.36], [8, 12, 7], 'flat', { tint: 0xa8a89e, ...FAR }); for (let i = 0; i < 4; i++) b.deco([x, 6, z - l * 0.36 + i * 7.4], [8, 5 + (i % 2) * 2.5, 6.4], 'flat', { tint: [0x7a3a2c, 0x2f5676, 0x8a6a34, 0x3f5a42][i]!, ...FAR }); }
  for (const [x, z, w, d, h, t] of [[60, -20, 24, 44, 10, 0x6a7678], [62, 34, 26, 40, 12, 0x7a6f60], [60, 84, 22, 36, 9, 0x6a7678], [-6, -62, 40, 24, 11, 0x7a6f60], [38, -64, 34, 26, 9, 0x6a7678], [8, 118, 60, 24, 11, 0x6a7678], [-24, 122, 22, 20, 15, 0x7a6f60]] as const) { b.deco([x, h / 2, z], [w, h, d], 'sheet', { tint: t, ...FAR }); b.deco([x, h + 0.3, z], [w + 1, 0.6, d + 1], 'metalFlat', { tint: 0x5a6163, ...FAR }); for (let i = 0; i < 4; i++) { const ax = w > d, o = (i / 3 - 0.5) * (ax ? w : d) * 0.8, e = x > 44; b.deco(ax ? [x + o, h * 0.72, z + (z < 0 ? d / 2 + 0.05 : -d / 2 - 0.05)] : [x + (e ? -w / 2 - 0.05 : w / 2 + 0.05), h * 0.72, z + o], ax ? [4, 1.4, 0.08] : [0.08, 1.4, 4], 'windowDark', FAR); } }
  for (let i = 0; i < 9; i++) for (let k = 0; k < 2 + ((i * 5) % 3); k++) b.deco([47.6 + (i % 2) * 0.3, 1.3 + k * 2.6, -36 + i * 6.4 + (i > 4 ? 26 : 0)], [2.44, 2.56, 6], 'container', { tint: [0x9c3f2c, 0x2f5676, 0x47684a, 0xb08032, 0x868b88][(i * 2 + k) % 5]!, ...FAR });
}

interface Trim { base?: number; stripe?: { y: number; h: number; tint: number }; dado?: { h: number; tint: number }; seams?: number; seamTint?: number }
/** Percorre as paredes já montadas e acrescenta rodapé, faixa, barrado e juntas de painel. */
function trimWalls(b: LevelBuilder, pick: (mat: MaterialId, p: V3) => boolean, t: Trim): void {
  for (const s of [...b.solids]) {
    if (s.shape !== 'box' || !s.visible || s.unlit || s.collider !== 'world' || s.ry || s.rx || s.rz || !pick(s.mat, s.p)) continue;
    const [sx, sy, sz] = s.s, ax = sx >= sz, len = ax ? sx : sz, th = ax ? sz : sx, y0 = s.p[1] - sy / 2;
    if (th > 0.45 || len < 0.4 || sy < 0.7) continue;
    const put = (y: number, h: number, extra: number, l: number, o: number, mat: MaterialId, tint: number): void => { b.deco(ax ? [s.p[0] + o, y, s.p[2]] : [s.p[0], y, s.p[2] + o], ax ? [l, h, th + extra] : [th + extra, h, l], mat, { tint }); };
    if (t.dado && sy > t.dado.h) { put(y0 + t.dado.h / 2, t.dado.h, 0.02, len, 0, 'labWall', t.dado.tint); put(y0 + t.dado.h, 0.05, 0.035, len, 0, 'flat', 0xd8c890); }
    if (t.base !== undefined) put(y0 + 0.07, 0.14, 0.05, len, 0, 'flat', t.base);
    if (t.stripe && sy > t.stripe.y + 0.3) put(y0 + t.stripe.y, t.stripe.h, 0.014, len, 0, 'flat', t.stripe.tint);
    if (t.seams && sy > 1.8) { const n = Math.floor(len / t.seams); for (let i = 1; i < n; i++) put(s.p[1], sy, 0.012, 0.022, (i / n - 0.5) * len, 'flat', t.seamTint ?? 0x59666c); }
  }
}

/** Forro modular: perfis em T, placas perfuradas e grelhas. */
function ceilingGrid(b: LevelBuilder, x0: number, z0: number, x1: number, z1: number, y: number, step = 2.4): void {
  const nx = Math.round((x1 - x0) / step), nz = Math.round((z1 - z0) / step), w = x1 - x0, d = z1 - z0;
  for (let i = 0; i <= nx; i++) b.deco([x0 + (i / nx) * w, y - 0.012, (z0 + z1) / 2], [0.05, 0.024, d], 'flat', { tint: 0x8f9a9e });
  for (let i = 0; i <= nz; i++) b.deco([(x0 + x1) / 2, y - 0.012, z0 + (i / nz) * d], [w, 0.024, 0.05], 'flat', { tint: 0x8f9a9e });
  for (let i = 0; i < nx; i++) for (let j = 0; j < nz; j++) if ((i * 3 + j * 5) % 11 === 2) {
    const cx = x0 + ((i + 0.5) / nx) * w, cz = z0 + ((j + 0.5) / nz) * d; b.deco([cx, y - 0.02, cz], [0.9, 0.04, 0.9], 'metalFlat', { tint: 0x9aa4a8 }); for (let k = 0; k < 4; k++) b.deco([cx, y - 0.045, cz - 0.3 + k * 0.2], [0.8, 0.012, 0.08], 'flat', { tint: 0x20262a });
  }
}

/** Complexo Ícaro: painéis, rodapés, forro, luzes de rota e garagem. */
export function labDetails(b: LevelBuilder): void {
  trimWalls(b, (m, p) => (m === 'labWall' || m === 'labSteel') && p[1] < 6, { base: 0x2c3438, stripe: { y: 1.16, h: 0.09, tint: 0x3f8fa8 }, seams: 1.6 });
  trimWalls(b, (m, p) => m === 'concrete' && p[2] > 28.05, { base: 0x24282a, dado: { h: 1.2, tint: 0x8aa0a4 } });
  trimWalls(b, (m, p) => m === 'concrete' && p[2] <= 28.05, { base: 0x24282a, stripe: { y: 1.16, h: 0.09, tint: 0xc8641e } });
  ceilingGrid(b, -31.8, 11.2, 31.8, 27.8, 3.6); ceilingGrid(b, -31.8, -13.8, 31.8, -9.2, 3.6); ceilingGrid(b, -31.8, -8.8, -9.3, 10.8, 3.6); ceilingGrid(b, 9.3, -8.8, 31.8, 10.8, 3.6); ceilingGrid(b, 32.4, -6.8, 67.8, 6.8, 4.4); ceilingGrid(b, 32.4, -29.8, 67.8, -7.2, 4.4);
  // Átrio: nervuras, passarela técnica e luz de borda.
  for (let x = -8; x <= 8; x += 2) for (const z of [-8.78, 10.78]) b.deco([x, 5.85, z], [0.14, 4, 0.14], 'metalFlat', { tint: 0x6a7a80 });
  for (let z = -7; z <= 9; z += 2) for (const x of [-8.78, 8.78]) b.deco([x, 5.85, z], [0.14, 4, 0.14], 'metalFlat', { tint: 0x6a7a80 });
  for (const s of [-1, 1]) { b.deco([s * 8.8, 3.95, 1], [0.08, 0.05, 19.4], 'glowCyan', { unlit: true, castShadow: false }); b.deco([0, 3.95, 1 + s * 9.8], [17.4, 0.05, 0.08], 'glowCyan', { unlit: true, castShadow: false }); }
  for (let i = 0; i < 12; i++) { const a = (i / 12) * Math.PI * 2; b.deco([Math.sin(a) * 3.6, 0.008, 1 + Math.cos(a) * 3.6], [0.3, 0.016, 1.1], 'flat', { tint: i % 2 ? 0x2c3438 : 0xd0a020, ry: a }); }
  // Hangar de carga: vigas, tubulação e faixas.
  for (const z of [-16.5, -20.5, -24.5, -28.5]) for (const [x, w] of [[-23, 17.6], [0, 27.6], [23, 17.6]] as const) b.deco([x, 3.45, z], [w, 0.28, 0.2], 'paintedSteel', { tint: 0x55606a });
  for (const [y, t] of [[3.1, 0x8b989d], [2.85, 0xc8641e]] as const) b.pipe([-13.7, y, -29.5], [-3.4, y, -29.5], 0.16, t);
  hazard(b, -3.4, -29.3, 3.4, -28.5); for (const x of [-4, 4]) line(b, x, -28, x, -14.4, 0xd0a020); for (const x of [-13.6, 13.6]) for (const z of [-27, -18]) extinguisher(b, x + (x > 0 ? 0.2 : -0.2), z, x > 0 ? -1 : 1, 0);
  // Estufa e contenção: canaletas, avisos e faixas.
  for (const x of [35.3, 42.7, 50.1, 57.5, 64]) b.deco([x, 0.005, 18], [0.3, 0.01, 17], 'metalFlat', { tint: 0x4a5459 }); for (const x of [46.8, 53.4]) line(b, x, -28, x, -8, 0xc8641e, 0.12); hazard(b, 48, -8.2, 52.6, -7.4); hazard(b, 32.6, 7.6, 35.4, 8.2);
  for (const z of [-3.6, 3.6]) b.pipe([32.4, 4.05, z], [67.6, 4.05, z], 0.26, 0xaab4b8);
  // Garagem: vigas, vagas, números e batentes.
  for (const z of [36, 46, 56]) b.deco([0, 4.02, z], [63.6, 0.36, 0.5], 'concrete'); for (const x of [-24, -12, 0, 12, 24]) b.deco([x, 4.08, 47], [0.4, 0.24, 37.6], 'concrete');
  for (let x = -28.5; x <= 28.5; x += 3) for (const z of [31.6, 64.2]) if (Math.abs(x) > 6) b.deco([x, 0.07, z], [1.7, 0.14, 0.18], 'concrete', { tint: 0xd8c890 });
  for (const x of [-9, 9]) for (const z of [40, 52]) { b.deco([x, 0.006, z], [0.2, 0.012, 2], 'flat', { tint: WHITE }); for (const k of [-1, 1]) b.deco([x + k * 0.22, 0.006, z - 0.8], [0.62, 0.012, 0.18], 'flat', { tint: WHITE, ry: k * -0.8 }); }
  for (const [x, z, d] of [[-8, 44, 1.6], [16, 52, 2.1], [17, 53, 1.2], [-19, 41, 1.4], [6, 60, 1.8]] as const) b.cyl([x, 0.004, z], d, 0.008, 'puddle', { collider: 'none' });
  tray(b, [-31, 3.7, 41], [31, 3.7, 41]); duct(b, -6, 3.45, 31, 64, 0.5, 4.1); hazard(b, -2.2, 28.4, 2.2, 29); extinguisher(b, -31.8, 48, 1, 0); extinguisher(b, 31.8, 36, -1, 0);
}

/** Estação Lameiro: cartazes, placas, piso tátil, instalações e oficina. */
export function stationDetails(b: LevelBuilder): void {
  const PAPER = [0xb8482c, 0x2f6b6b, 0xc79a22, 0x3a4f6a, 0x7a3a50, 0x5c7a4a];
  const poster = (x: number, y: number, z: number, s: number, i: number): void => {
    b.deco([x, y, z], [1.36, 1.96, 0.05], 'metalFlat', { tint: 0x6a6f70 }); b.deco([x, y, z - s * 0.03], [1.24, 1.84, 0.02], 'labWall', { tint: PAPER[i % 6]! });
    if (i % 3 === 0) { b.cyl([x, y + 0.2, z - s * 0.045], 0.8, 0.01, 'flat', { rx: H, collider: 'none', tint: 0xe8dcc0 }); b.deco([x, y - 0.62, z - s * 0.045], [0.9, 0.16, 0.01], 'flat', { tint: 0xe8dcc0 }); }
    else if (i % 3 === 1) for (let k = 0; k < 4; k++) b.deco([x, y + 0.55 - k * 0.3, z - s * 0.045], [1.0 - k * 0.2, 0.14, 0.01], 'flat', { tint: 0xe8dcc0 });
    else { b.deco([x - 0.2, y + 0.1, z - s * 0.045], [0.4, 1.1, 0.01], 'flat', { tint: 0x20262a }); b.deco([x + 0.28, y - 0.2, z - s * 0.045], [0.4, 0.7, 0.01], 'flat', { tint: 0xe8dcc0 }); }
  };
  [-33, -21, -12.6, -5, 10, 16, 30.6].forEach((x, i) => { if (x !== 16) poster(x, 2.4, 13.82, 1, i); }); [-34, -20.6, -14, -2, 8, 20, 32].forEach((x, i) => poster(x, 2.4, -13.82, -1, i + 2));
  // Plataformas: piso tátil, juntas e placas penduradas com o mapa da linha.
  for (const s of [-1, 1]) {
    b.deco([0, 0.008, s * 5.45], [84, 0.016, 0.42], 'rubber', { tint: 0xe0b840 }); b.deco([0, -0.12, s * 4.98], [84, 0.24, 0.06], 'concrete', { tint: 0xc4beb0 });
    for (const x of [-30, -6, 18]) {
      for (const k of [-1.2, 1.2]) b.deco([x + k, 5.1, s * 9], [0.04, 2.5, 0.04], 'metalFlat', { tint: 0x4a4d4c }); b.deco([x, 3.55, s * 9], [3.2, 0.62, 0.14], 'paintedSteel', { tint: 0x1f3d40 });
      for (const f of [-1, 1]) { b.deco([x, 3.42, s * 9 + f * 0.076], [2.8, 0.05, 0.01], 'flat', { tint: 0xb5432a }); for (let i = 0; i < 6; i++) b.deco([x - 1.3 + i * 0.52, 3.42, s * 9 + f * 0.082], [0.12, 0.12, 0.01], 'flat', { tint: i === 3 ? 0xe6b93c : 0xe8e2cc }); b.deco([x - 0.5, 3.68, s * 9 + f * 0.076], [1.7, 0.12, 0.01], 'flat', { tint: 0xe8e2cc }); }
    }
    tray(b, [-41.6, 5.8, s * 12.4], [41.6, 5.8, s * 12.4]);
    for (let x = -39; x <= 39; x += 6) b.deco([x, 5.3, s * 13.72], [0.08, 0.8, 0.5], 'metalFlat', { tint: 0x4a4d4c });
    b.deco([0, 1.22, s * 13.83], [84, 0.07, 0.05], 'tilesGreen', { tint: 0xd8e8dc }); b.deco([0, 0.08, s * 13.83], [84, 0.16, 0.06], 'concrete', { tint: 0x7a7a74 });
  }
  // Caixões do teto: vigas longitudinais.
  for (const z of [-10.6, -4, 4, 10.6]) b.deco([0, 6.26, z], [84, 0.28, 0.36], 'concreteDark'); for (let x = -30; x <= 36; x += 12) b.deco([x, 6.28, 0], [0.36, 0.24, 28], 'concreteDark');
  // Trilho de energia e caixas na vala.
  for (const s of [-1, 1]) { b.deco([10, -0.86, s * 4.4], [104, 0.1, 0.14], 'metalFlat', { tint: 0x8a5a30 }); for (let x = -40; x < 60; x += 5) b.deco([x, -0.98, s * 4.4], [0.16, 0.24, 0.26], 'flat', { tint: 0xc9c2b0 }); }
  for (let x = 43.5; x < 62; x += 3) for (const s of [-1, 1]) { b.deco([x, 1.6, s * 4.8], [0.3, 5.4, 0.12], 'concrete', { tint: 0x9a9a92 }); b.deco([x, 2.4, s * 4.72], [0.08, 0.5, 0.14], 'metalFlat', { tint: 0x4a4d4c }); } for (const y of [2.2, 2.35, 2.5]) for (const s of [-1, 1]) b.deco([52, y, s * 4.66], [19.6, 0.06, 0.06], 'flat', { tint: y > 2.4 ? 0x7a2a1c : 0x1a1c1d });
  // Saguão e galeria: vigas, dutos, cartazes, letreiros e faixa no piso.
  for (let x = -104; x <= -46; x += 5.8) b.deco([x, 8.02, 0], [0.4, 0.36, 28], 'concreteDark'); for (const z of [-3.4, 3.4]) b.deco([-86, 8.05, z], [39.6, 0.3, 0.3], 'concreteDark');
  for (const z of [-6.6, 6.6]) { b.pipe([-105.6, 7.6, z], [-66.4, 7.6, z], 0.24, 0x6f7a78); b.pipe([-105.6, 7.3, z], [-66.4, 7.3, z], 0.12, 0x9a3b22); }
  b.deco([-86, 3.606, 0], [39.4, 0.012, 0.16], 'flat', { tint: 0xb5432a }); for (const z of [-0.3, 0.3]) b.deco([-86, 3.606, z], [39.4, 0.012, 0.05], 'flat', { tint: 0xe0d8c0 });
  for (const s of [-1, 1]) for (let i = 0; i < 4; i++) { const x = -102.7 + i * 10; for (let k = 0; k < 6; k++) if ((i * 5 + k * 3 + (s > 0 ? 1 : 0)) % 7) b.deco([x - 1.4 + k * 0.52, 6.8, s * 7.12], [0.34, 0.4, 0.04], 'flat', { tint: 0xe8dcc0 }); b.deco([x, 6.28, s * 7.05], [4.6, 0.05, 0.5], 'metalFlat', { tint: 0x8a8d8c }); for (let k = 0; k < 4; k++) b.deco([x - 2.05 + k * 1.37, 5.4, s * 7.4], [0.05, 1.8, 0.1], 'metalFlat', { tint: 0x8a8d8c }); }
  for (const x of [-98, -90, -82, -74]) for (const z of [-4.6, 4.6]) for (const k of [-1, 1]) b.deco([x + k * 0.37, 5.7, z], [0.03, 0.9, 0.5], 'labWall', { tint: PAPER[Math.abs(x + z + k) % 6 | 0]! });
  poster(-62.5, 5.7, -13.83, -1, 0); poster(-58.5, 5.7, -13.83, -1, 4); poster(-56, 5.7, 13.83, 1, 5);
  // Oficina: barrado pintado, valas, dutos, talha e faixas de segurança.
  trimWalls(b, (m, p) => m === 'concrete' && p[0] > 61, { base: 0x24282a, dado: { h: 1.7, tint: 0x6f8f84 } });
  const y = -1.1; for (const z of [-15.6, 15.6]) b.pipe([62.4, 6.9, z], [119.6, 6.9, z], 0.8, 0xb4b9b8, 'metalFlat'); for (let x = 65; x < 120; x += 4) for (const z of [-15.6, 15.6]) b.cyl([x, 6.9, z], 0.92, 0.08, 'metalFlat', { rz: H, collider: 'none', tint: 0x8d9291 });
  for (const z of [-20.8, 20.8]) { b.pipe([62.4, 6, z], [119.6, 6, z], 0.18, RED); b.pipe([62.4, 5.7, z], [119.6, 5.7, z], 0.14, 0x6f7a78); }
  for (const x of [64, 74, 90, 106, 118]) b.deco([x, 7.3, 0], [0.24, 0.5, 44], 'paintedSteel', { tint: 0x4b5453 }); for (const z of [-5.4, 5.4]) b.deco([91, 6.6, z], [57.4, 0.3, 0.2], 'paintedSteel', { tint: 0xc79a22 });
  b.deco([90.2, 6.75, 0], [0.7, 0.5, 11.4], 'paintedSteel', { tint: 0xc79a22 }); b.deco([90.2, 6.2, 1.4], [0.8, 0.7, 0.8], 'paintedSteel', { tint: 0x9a3b22 }); b.deco([90.2, 5.2, 1.4], [0.04, 1.6, 0.04], 'flat', { tint: 0x111111, unlit: true }); b.cyl([90.2, 4.3, 1.4], 0.24, 0.3, 'metalFlat', { collider: 'none', tint: 0xc8641e });
  for (const z of [-15.2, -8.8, -5, 5, 8.8, 15.2]) line(b, 62.6, z, 119.4, z, YELLOW, 0.1, y); hazard(b, 62.4, -4.8, 63.2, 4.8, y); hazard(b, 118.6, -3, 119.6, 3, y); hazard(b, 66, 16.9, 113.6, 17.4, y);
  for (const [x, z, d] of [[75, 0, 2], [88, 0.4, 1.4], [104, -7, 2.2], [66, 10, 1.6]] as const) b.cyl([x, y + 0.004, z], d, 0.008, 'puddle', { collider: 'none' });
  for (const x of [68, 84, 102, 116]) { extinguisher(b, x, 21.78, 0, -1); b.deco([x + 2, 1.2, -21.74], [1.6, 0.9, 0.06], 'flat', { tint: 0x1f3d40 }); b.deco([x + 2, 1.3, -21.7], [1.2, 0.12, 0.02], 'flat', { tint: 0xe8e2cc }); b.deco([x + 2, 1.05, -21.7], [0.8, 0.08, 0.02], 'flat', { tint: 0xe6b93c }); }
}
