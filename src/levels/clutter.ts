import type { MaterialId } from '../data/materials';
import type { LevelBuilder, SolidOpts } from './builder';
import { cone, pallets, spool } from './details';
import type { V3 } from './types';

/** Objetos que ocupam os ambientes: máquinas, mobiliário e equipamentos. Nada aqui sorteia. */

const H = Math.PI / 2, DARK = 0x2b3134, STEEL = 0x8a9194, WHITE = 0xdcdad0;
type Face = 'n' | 's' | 'e' | 'w';

/** Desenha em coordenadas locais: +w ao longo da parede, +d para a frente (`face`). */
function local(b: LevelBuilder, x: number, y: number, z: number, face: Face) {
  const [fx, fz] = face === 'e' ? [1, 0] : face === 'w' ? [-1, 0] : face === 's' ? [0, 1] : [0, -1];
  const at = (w: number, h: number, d: number): V3 => [x + fx * d + fz * w, y + h, z + fz * d - fx * w];
  const size = (w: number, h: number, d: number): V3 => (fx ? [d, h, w] : [w, h, d]);
  const deg = face === 's' ? 0 : face === 'e' ? 90 : face === 'n' ? 180 : -90;
  return {
    box: (w: number, h: number, d: number, sw: number, sh: number, sd: number, mat: MaterialId, tint: number, o: SolidOpts = {}): void => { b.deco(at(w, h, d), size(sw, sh, sd), mat, { tint, ...o }); },
    /** Cilindro: eixo 'h' em pé, 'w' ao longo da parede, 'd' para a frente. */
    cyl: (w: number, h: number, d: number, dia: number, len: number, axis: 'h' | 'w' | 'd', mat: MaterialId, tint: number, o: SolidOpts = {}): void => {
      const alongX = axis === 'w' ? !fx : !!fx;
      b.cyl(at(w, h, d), dia, len, mat, { collider: 'none', tint, ...(axis === 'h' ? {} : alongX ? { rz: H } : { rx: H }), ...o });
    },
    solid: (w: number, d: number, sw: number, sh: number, sd: number, kind: 'world' | 'clip' = 'world'): void => { const [cx, , cz] = at(w, 0, d), [lx, , lz] = size(sw, 0, sd); b.clip(cx - lx / 2, y, cz - lz / 2, cx + lx / 2, y + sh, cz + lz / 2, kind); },
    prop: (id: Parameters<LevelBuilder['prop']>[0], w: number, h: number, d: number, r = 0, s = 1): void => { const [px, py, pz] = at(w, h, d); b.prop(id, px, py, pz, deg + r, s); },
  };
}
const GLOW: SolidOpts = { unlit: true, castShadow: false };
/** Miudezas: fora do atlas de luz e sem sombra própria. */
const SMALL: SolidOpts = { unlit: true, castShadow: false };

/** Rodeiro de trem: eixo, duas rodas com friso e caixas de graxa. */
export function wheelset(b: LevelBuilder, x: number, y: number, z: number, face: Face): void {
  const l = local(b, x, y, z, face);
  l.cyl(0, 0.46, 0, 0.2, 2.1, 'w', 'metalFlat', 0x6a5a4e);
  for (const k of [-1, 1]) { l.cyl(k * 0.72, 0.46, 0, 0.92, 0.12, 'w', 'metalFlat', 0x7c746a); l.cyl(k * 0.64, 0.46, 0, 1.0, 0.03, 'w', 'metalFlat', 0x8f877c); l.cyl(k * 0.79, 0.46, 0, 0.62, 0.03, 'w', 'rust', 0xc09a80); l.cyl(k * 0.98, 0.46, 0, 0.34, 0.2, 'w', 'paintedSteel', 0x3a4044); }
  l.solid(0, 0, 2.1, 0.95, 0.9);
}
/** Bancada de oficina com morsa, gavetas e painel de ferramentas. */
export function workbench(b: LevelBuilder, x: number, y: number, z: number, face: Face): void {
  const l = local(b, x, y, z, face);
  l.box(0, 0.87, 0, 2.4, 0.08, 0.8, 'wood', 0xd8c4a0); for (const k of [-1, 1]) for (const d of [-0.32, 0.32]) l.box(k * 1.1, 0.42, d, 0.08, 0.84, 0.08, 'paintedSteel', 0x2f5a52);
  l.box(-0.7, 0.55, 0, 0.8, 0.54, 0.7, 'paintedSteel', 0x9a3b22); for (const h of [0.4, 0.58, 0.74]) l.box(-0.7, h, 0.36, 0.72, 0.13, 0.02, 'paintedSteel', 0xb04a2c); for (const h of [0.4, 0.58, 0.74]) l.box(-0.7, h, 0.38, 0.3, 0.02, 0.02, 'metalFlat', STEEL);
  l.box(0.5, 0.2, 0, 1.2, 0.04, 0.7, 'metalFlat', STEEL); l.solid(0, 0, 2.4, 0.9, 0.8);
  l.box(0.85, 0.98, 0.26, 0.16, 0.16, 0.3, 'paintedSteel', 0x2f5676); l.box(0.85, 1.07, 0.16, 0.2, 0.1, 0.07, 'metalFlat', 0x5a6062); l.box(0.85, 1.07, 0.38, 0.2, 0.1, 0.07, 'metalFlat', 0x5a6062);
  l.box(0, 1.65, -0.38, 2.4, 1.1, 0.04, 'labWall', 0x6f8f84);
  [[-1, 0.5], [-0.82, 0.42], [-0.64, 0.36], [-0.46, 0.3], [0.35, 0.56], [0.55, 0.44], [0.75, 0.5], [1.0, 0.36]].forEach(([w, h], i) => { l.box(w!, 1.95 - h! / 2, -0.345, 0.05, h!, 0.025, 'metalFlat', i % 2 ? 0x9aa0a2 : 0x6a7072); l.box(w!, 1.97, -0.34, 0.12, 0.07, 0.03, i % 3 ? 'metalFlat' : 'flat', i % 3 ? 0x9aa0a2 : 0xb8432a); });
  l.cyl(-0.05, 1.7, -0.34, 0.34, 0.03, 'd', 'metalFlat', 0x9aa0a2); l.prop('cement_bag', 0.5, 0.22, 0, 90, 0.8); l.prop('medical_box', 0.1, 0.91, 0.05, 15, 0.8);
}
/** Conjunto de solda: dois cilindros num carrinho. */
export function weldCart(b: LevelBuilder, x: number, y: number, z: number, face: Face): void {
  const l = local(b, x, y, z, face);
  l.box(0, 0.12, 0, 0.62, 0.04, 0.36, 'metalFlat', DARK); for (const [w, t, h] of [[-0.15, 0x2f6b3f, 1.35], [0.15, 0x8f2c1e, 1.05]] as const) { l.cyl(w, 0.14 + h / 2, 0, 0.25, h, 'h', 'paintedSteel', t); l.cyl(w, 0.2 + h, 0, 0.12, 0.12, 'h', 'metalFlat', 0xb0a060); l.cyl(w, 0.32 + h, 0, 0.07, 0.12, 'h', 'metalFlat', STEEL); }
  for (const k of [-1, 1]) { l.box(k * 0.3, 0.75, -0.17, 0.03, 1.3, 0.03, 'metalFlat', 0xc79a22); l.cyl(k * 0.34, 0.14, -0.17, 0.28, 0.06, 'w', 'rubber', 0x3a3a3a); } l.box(0, 0.9, 0.0, 0.62, 0.03, 0.3, 'metalFlat', 0xc79a22);
  l.solid(0, 0, 0.6, 1.4, 0.4);
}
/** Torre de andaime com plataforma e escada. */
export function scaffold(b: LevelBuilder, x: number, y: number, z: number, h: number, face: Face): void {
  const l = local(b, x, y, z, face), t = 0xc79a22;
  for (const w of [-1.1, 1.1]) for (const d of [-0.6, 0.6]) { l.cyl(w, h / 2 + 0.5, d, 0.06, h + 1, 'h', 'metalFlat', t); l.cyl(w, 0.07, d, 0.14, 0.08, 'd', 'rubber', DARK); }
  for (let k = 0.5; k <= h + 1; k += 1) { for (const d of [-0.6, 0.6]) l.cyl(0, k, d, 0.04, 2.2, 'w', 'metalFlat', t); for (const w of [-1.1, 1.1]) l.cyl(w, k, 0, 0.04, 1.2, 'd', 'metalFlat', t); }
  for (let i = 0; i < 4; i++) l.box(0, h, -0.45 + i * 0.3, 2.3, 0.05, 0.27, 'wood', 0xc8b490); for (let k = 0.3; k < h; k += 0.32) l.cyl(-1.1, k, 0, 0.03, 0.5, 'd', 'metalFlat', STEEL);
  l.solid(0, 0, 2.3, h, 1.3, 'clip');
}
/** Fileira de armários de vestiário. */
export function lockers(b: LevelBuilder, x: number, y: number, z: number, face: Face, n: number, tint = 0x4a6a78): void {
  const l = local(b, x, y, z, face), W = 0.42;
  l.box(0, 0.98, 0, n * W, 1.84, 0.48, 'paintedSteel', DARK); l.solid(0, 0, n * W, 1.9, 0.5);
  for (let i = 0; i < n; i++) { const w = (i - (n - 1) / 2) * W; l.box(w, 0.98, 0.245, W - 0.03, 1.78, 0.02, 'paintedSteel', tint); for (const h of [1.6, 1.66, 1.72]) l.box(w, h, 0.258, W * 0.55, 0.015, 0.01, 'flat', 0x101416); l.box(w + 0.13, 1.0, 0.265, 0.03, 0.12, 0.03, 'metalFlat', STEEL); }
}
/** Dormentes empilhados. */
export function sleepers(b: LevelBuilder, x: number, y: number, z: number, face: Face): void {
  const l = local(b, x, y, z, face);
  for (let r = 0; r < 3; r++) for (let i = 0; i < 4 - r; i++) l.box((i % 2) * 0.05 - r * 0.04, 0.1 + r * 0.2, (i - (3 - r) / 2) * 0.3, 2.4, 0.18, 0.25, 'wood', i % 2 ? 0x8a7258 : 0x776048);
  l.solid(0, 0, 2.5, 0.6, 1.2);
}
/** Máquina de venda automática, com vitrine acesa. */
export function vending(b: LevelBuilder, x: number, y: number, z: number, face: Face, tint: number): void {
  const l = local(b, x, y, z, face);
  l.box(0, 0.96, 0, 1.0, 1.9, 0.76, 'paintedSteel', tint); l.solid(0, 0, 1.0, 1.92, 0.78); l.box(-0.12, 1.22, 0.385, 0.68, 1.1, 0.02, 'flat', 0xbfd8d8, GLOW);
  const C = [0xb8482c, 0x2f6b6b, 0xc79a22, 0x5c7a4a, 0x3a4f6a]; for (let r = 0; r < 4; r++) { l.box(-0.12, 0.76 + r * 0.27, 0.4, 0.68, 0.025, 0.03, 'metalFlat', DARK); for (let i = 0; i < 5; i++) l.box(-0.38 + i * 0.13, 0.87 + r * 0.27, 0.402, 0.08, 0.17, 0.03, 'flat', C[(i + r * 2) % 5]!, GLOW); }
  l.box(0.36, 1.3, 0.39, 0.18, 0.36, 0.02, 'flat', DARK); l.box(0.36, 1.4, 0.402, 0.12, 0.08, 0.01, 'glowCyan', 0xffffff, GLOW); l.box(-0.12, 0.4, 0.385, 0.6, 0.2, 0.02, 'flat', 0x101416); l.box(0, 1.82, 0.39, 0.92, 0.12, 0.02, 'flat', WHITE);
}
/** Bilheteria automática. */
export function ticketMachine(b: LevelBuilder, x: number, y: number, z: number, face: Face): void {
  const l = local(b, x, y, z, face);
  l.box(0, 0.86, 0, 0.8, 1.7, 0.5, 'paintedSteel', 0xc4c6bd); l.solid(0, 0, 0.8, 1.72, 0.5); l.box(0, 1.56, 0.255, 0.8, 0.2, 0.02, 'flat', 0xb5432a); l.box(-0.12, 1.22, 0.255, 0.4, 0.3, 0.02, 'glowCyan', 0x9fd2e0, GLOW);
  l.box(0.25, 1.2, 0.26, 0.14, 0.24, 0.02, 'flat', DARK); l.box(-0.1, 0.82, 0.26, 0.34, 0.09, 0.03, 'flat', 0x101416); l.box(0.25, 0.86, 0.26, 0.12, 0.03, 0.03, 'glowAmber', 0xffffff, GLOW); l.box(0, 0.05, 0, 0.86, 0.1, 0.56, 'metalFlat', DARK);
}
/** Banco de espera com quatro assentos. */
export function seats(b: LevelBuilder, x: number, y: number, z: number, face: Face, tint = 0xc8641e): void {
  const l = local(b, x, y, z, face);
  l.box(0, 0.36, 0, 2.2, 0.06, 0.08, 'metalFlat', STEEL); for (const k of [-0.8, 0.8]) { l.box(k, 0.18, 0, 0.06, 0.36, 0.06, 'metalFlat', STEEL); l.box(k, 0.015, 0, 0.08, 0.03, 0.5, 'metalFlat', STEEL); }
  for (let i = 0; i < 4; i++) { const w = -0.84 + i * 0.56; l.box(w, 0.42, 0.04, 0.48, 0.04, 0.44, 'flat', tint); l.box(w, 0.68, -0.2, 0.48, 0.42, 0.04, 'flat', tint); } l.solid(0, 0, 2.2, 0.5, 0.5);
}
/** Dewar criogênico com manômetro. */
export function cryoTank(b: LevelBuilder, x: number, y: number, z: number, face: Face): void {
  const l = local(b, x, y, z, face);
  b.cyl([x, y + 0.82, z], 0.72, 1.4, 'metalFlat', { tint: 0xc4ccd0 }); for (const h of [0.35, 1.28]) l.cyl(0, h, 0, 0.75, 0.05, 'h', 'metalFlat', 0x8a9498); l.cyl(0, 1.6, 0, 0.44, 0.18, 'h', 'metalFlat', 0xa4acb0); l.cyl(0, 1.76, 0, 0.12, 0.16, 'h', 'metalFlat', 0xb0a060); l.cyl(0.16, 1.7, 0.12, 0.14, 0.05, 'd', 'flat', WHITE);
  for (let i = 0; i < 4; i++) { const a = i * H + 0.78; b.cyl([x + Math.sin(a) * 0.28, y + 0.06, z + Math.cos(a) * 0.28], 0.1, 0.12, 'rubber', { collider: 'none', tint: DARK }); } l.box(0, 0.95, 0.365, 0.3, 0.3, 0.02, 'flat', 0xc79a22); l.box(0, 0.95, 0.38, 0.14, 0.14, 0.01, 'flat', DARK);
}
/** Quadro com anotações e painel de avisos. */
export function whiteboard(b: LevelBuilder, x: number, y: number, z: number, face: Face): void {
  const l = local(b, x, y, z, face);
  l.box(0, 1.6, 0, 2.2, 1.2, 0.04, 'metalFlat', STEEL); l.box(0, 1.6, 0.025, 2.1, 1.1, 0.01, 'flat', 0xa9adad); l.box(0, 1.0, 0.06, 1.6, 0.03, 0.1, 'metalFlat', STEEL);
  [[-0.7, 1.95, 0.5, 0x2a4a6a], [-0.62, 1.82, 0.66, 0x2a4a6a], [-0.74, 1.69, 0.42, 0x2a4a6a], [-0.6, 1.4, 0.7, 0xa8321f], [0.35, 1.9, 0.9, 0x20262a], [0.2, 1.25, 0.5, 0x20262a]].forEach(([w, h, s, t]) => l.box(w!, h!, 0.033, s!, 0.025, 0.004, 'flat', t!)); l.box(0.35, 1.58, 0.033, 0.02, 0.5, 0.004, 'flat', 0x20262a); for (let i = 0; i < 4; i++) l.box(0.1 + i * 0.18, 1.45 + i * 0.09, 0.034, 0.1, 0.02 + i * 0.05, 0.004, 'flat', 0x3f8fa8);
}
/** Lixeiras de resíduos com tampa. */
export function bins(b: LevelBuilder, x: number, y: number, z: number, face: Face): void {
  const l = local(b, x, y, z, face);
  [0xc79a22, 0xa8321f, 0x3f6f8a].forEach((t, i) => { const w = (i - 1) * 0.5; l.box(w, 0.36, 0, 0.42, 0.7, 0.42, 'flat', t); l.box(w, 0.74, 0, 0.45, 0.07, 0.45, 'flat', DARK); l.box(w, 0.45, 0.215, 0.2, 0.2, 0.01, 'flat', WHITE); }); l.solid(0, 0, 1.44, 0.78, 0.45);
}
/** Carregador de carro elétrico. */
function charger(b: LevelBuilder, x: number, z: number, face: Face): void {
  const l = local(b, x, 0, z, face);
  l.box(0, 0.72, 0, 0.4, 1.44, 0.3, 'flat', 0xd4dadb); l.solid(0, 0, 0.4, 1.45, 0.3); l.box(0, 1.2, 0.155, 0.28, 0.2, 0.01, 'glowCyan', 0x7fd8a0, GLOW); l.box(0, 0.85, 0.155, 0.12, 0.2, 0.05, 'flat', DARK); l.cyl(0.14, 0.62, 0.18, 0.3, 0.04, 'd', 'rubber', 0x303030); l.box(0, 0.05, 0, 0.6, 0.1, 0.5, 'concrete', 0xffffff);
}
/** Carrinho de motor/peças sobre cavaletes. */
function engine(b: LevelBuilder, x: number, y: number, z: number, face: Face): void {
  const l = local(b, x, y, z, face);
  for (const k of [-0.6, 0.6]) { l.box(k, 0.24, 0, 0.12, 0.48, 0.7, 'paintedSteel', 0xc79a22); l.box(k, 0.03, 0, 0.3, 0.06, 0.9, 'paintedSteel', 0xc79a22); }
  l.box(0, 0.8, 0, 1.5, 0.6, 0.72, 'paintedSteel', 0x5a6e66); l.cyl(0.98, 0.8, 0, 0.56, 0.44, 'w', 'metalFlat', 0x70787a); l.cyl(1.24, 0.8, 0, 0.14, 0.14, 'w', 'metalFlat', STEEL); for (let i = 0; i < 7; i++) l.box(-0.6 + i * 0.2, 1.12, 0, 0.05, 0.08, 0.66, 'paintedSteel', 0x4a5c55); l.box(-0.4, 0.8, 0.38, 0.4, 0.3, 0.06, 'metalFlat', DARK); l.solid(0.1, 0, 1.9, 1.1, 0.75);
}

/** Talha de corrente presa à treliça. */
function chainHoist(b: LevelBuilder, x: number, z: number): void {
  b.deco([x, 7.75, z], [2.6, 0.16, 0.14], 'paintedSteel', { tint: 0xc79a22 }); b.deco([x, 7.45, z], [0.4, 0.4, 0.3], 'paintedSteel', { tint: 0xc8641e }); for (const k of [-0.08, 0.08]) b.cyl([x + k, 4.6, z], 0.025, 5.3, 'metalFlat', { collider: 'none', tint: 0x6a7072 }); b.deco([x, 1.9, z], [0.18, 0.22, 0.12], 'paintedSteel', { tint: 0xc8641e }); b.cyl([x, 1.72, z], 0.1, 0.16, 'metalFlat', { collider: 'none', tint: STEEL });
}
/** Estação Lameiro: oficina, galeria, saguão e plataformas. */
export function stationClutter(b: LevelBuilder): void {
  const y = -1.1, c = 3.6;
  // Oficina de trens.
  for (const [x, z, f] of [[65, -6.4, 'e'], [66.6, -6.4, 'e'], [68.2, -6.4, 'e'], [116.6, 7.6, 'n'], [116.6, 9, 'n']] as const) wheelset(b, x, y, z, f);
  for (const x of [73, 77.6, 95, 111]) workbench(b, x, y, -21.4, 's'); engine(b, 81.4, y, -7.8, 's'); engine(b, 101.4, y, 7.8, 'n'); engine(b, 64.6, y, 13.6, 'e');
  weldCart(b, 90.4, y, 8.8, 's'); weldCart(b, 98.4, y, -21.2, 's'); weldCart(b, 113.6, y, 8.4, 'w'); scaffold(b, 92.6, y, 15.2, 2.2, 's'); scaffold(b, 71.6, y, -9.4, 2.2, 's');
  sleepers(b, 64.4, y, -12.6, 'e'); sleepers(b, 117.6, y, -5.8, 'e'); lockers(b, 100.6, y, 21.4, 'n', 8); lockers(b, 78, y, 21.4, 'n', 6, 0x7a5a3a); spool(b, 109.6, 9.4, 1.4, true, 0x33393c, y); spool(b, 87.6, -5.4, 1.2, true, 0x7a3a20, y); pallets(b, 116.8, 15.6, 6, y); pallets(b, 69.4, 14.4, 5, y);
  for (const [x, z] of [[74, 1.4], [74.4, -0.6], [92.6, 1.6], [109.6, 1.6], [109.4, -1.4], [67.4, 5]] as const) cone(b, x, z, y);
  b.prop('barrel_01', 79.6, y, 20.6, 10).prop('barrel_01', 82.6, y, 21, 40).prop('barrel_03', 83.4, y, 20.8, 0).prop('barrel_01', 92.8, y, -21.2, 0).prop('barrel_03', 93.6, y, -21, 30).prop('metal_tool_chest', 84.4, y, -8.2, 20, 1.3).prop('metal_tool_chest', 103.8, y, 8.4, 200, 1.3).prop('hand_truck', 86, y, 21, 180).prop('steel_frame_shelves_03', 88.4, y, 21.4, 180).prop('steel_frame_shelves_03', 106.6, y, 21.4, 180).prop('worn_metal_rack', 109.4, y, 21.4, 180).prop('old_tyre', 95.4, y, 20.8, 0).prop('old_tyre', 95.4, y + 0.17, 20.85, 40).prop('wetfloorsign_01', 88.6, y, 1.6, 30).prop('industrial_storage_cart', 91.6, y, -8.4, 10).prop('cardboard_box_01', 91.4, y + 1.0, -8.4, 20, 1.1).prop('cement_bag', 65.4, y, 16.8, 20).prop('cement_bag', 65.4, y + 0.17, 16.8, 10).prop('cement_bag', 65.5, y + 0.34, 16.8, 25);
  b.prop('wooden_crate_01', 107.8, y, -20.8, 10).prop('wooden_crate_02', 109, y, -20.6, 80).prop('plastic_crate_02', 107.8, y + 0.35, -20.8, 25).prop('industrial_pastic_container', 100.4, y, -21, 0).prop('industrial_pastic_container', 101, y, -21.1, 20).prop('industrial_pastic_container', 100.7, y + 0.42, -21, 8).prop('trash_can', 69.6, y, -21.2, 0).prop('television_02', 95.6, y + 0.91, -21.4, 0);
  // Galeria e saguão.
  vending(b, -83, c, -6.86, 's', 0x7a2a22); vending(b, -97.4, c, 6.86, 'n', 0x1f3d50); vending(b, -53.4, c, 13.4, 'n', 0x7a2a22); vending(b, -55, c, 13.4, 'n', 0x1f3d50); for (const z of [-12.4, -11.2, -10]) ticketMachine(b, -65.5, c, z, 'e');
  seats(b, -94, c, 6.5, 'n'); seats(b, -74.2, c, 6.5, 'n'); seats(b, -90.6, c, -6.5, 's'); seats(b, -60.4, c, -13.3, 's', 0x2f6b6b); seats(b, -57.8, c, -13.3, 's', 0x2f6b6b); bins(b, -87.2, c, 6.8, 'n'); bins(b, -70, c, -6.8, 's');
  b.prop('trashbag', -100, c, 5.8, 20).prop('trashbag', -100.5, c, 6.3, 80).prop('cardboard_box_01', -85.4, c, -5.8, 30, 1.2).prop('cardboard_box_01', -85.9, c, -6.3, 70, 1.1).prop('plastic_crate_02', -78, c, 6.6, 20).prop('plastic_crate_02', -78, c + 0.25, 6.6, 28).prop('wetfloorsign_01', -60, c, -4, 40).prop('industrial_storage_cart', -104.6, c, 6, 0).prop('trashbag', -62.8, c, 12.9, 0);
  for (const [x, z] of [[-99, 2.8], [-99, -2.8], [-58.8, 2.8]] as const) cone(b, x, z, c);
  // Plataformas.
  vending(b, 15.8, 0, -13.4, 's', 0x1f3d50); vending(b, -23.6, 0, 13.4, 'n', 0x7a2a22); seats(b, 21.4, 0, -13.2, 's'); seats(b, 6.4, 0, 13.2, 'n'); seats(b, -36, 0, 13.2, 'n', 0x2f6b6b); seats(b, -24.4, 0, -13.2, 's', 0x2f6b6b); bins(b, -31.6, 0, -13.5, 's'); bins(b, 11.4, 0, 13.5, 'n'); ticketMachine(b, -40.8, 0, 13.4, 'n');
  b.prop('cardboard_box_01', 26.6, 0, -13, 20, 1.2).prop('cardboard_box_01', 27.2, 0, -13.2, 70, 1).prop('cardboard_box_01', 26.8, 0.36, -13.1, 5, 1).prop('trashbag', 13.6, 0, 13.2, 0).prop('trashbag', -37.6, 0, -13, 50).prop('hand_truck', -39.6, 0, -12.8, 30).prop('industrial_storage_cart', -11.6, 0, -12.8, 90).prop('wetfloorsign_01', -14, 0, 8.6, 10);
}

/** Complexo Ícaro: garagem, corredores, laboratórios e contenção. */
export function labClutter(b: LevelBuilder): void {
  // Garagem.
  for (const x of [-26.8, -20.8, 11.8, 20.8]) charger(b, x, 29, 's'); charger(b, -15, 65, 'n'); charger(b, 12.4, 65, 'n');
  for (const [x, z] of [[-3.6, 34.6], [3.6, 34.6], [-2.4, 42.8], [22.4, 62], [27.6, 62], [25, 61.2], [-12.8, 41.4]] as const) cone(b, x, z);
  pallets(b, 30.4, 60.6, 7); pallets(b, 28.8, 61, 4); spool(b, -30.4, 63.6, 1.4, true, 0x33393c); spool(b, 9.6, 30.4, 1.2, false, 0x7a3a20); weldCart(b, -31.2, 0, 46.4, 'e'); lockers(b, 31.4, 0, 45.6, 'w', 6); vending(b, 5.4, 0, 28.9, 's', 0x1f3d50); seats(b, -6.4, 0, 28.9, 's', 0x3f6f8a); bins(b, -9.4, 0, 28.8, 's'); workbench(b, 31.3, 0, 41.6, 'w');
  b.prop('old_tyre', 30.6, 0, 50, 0).prop('old_tyre', 30.6, 0.17, 50, 30).prop('old_tyre', 30.62, 0.34, 50, 70).prop('old_tyre', 30, 0, 50.6, 10).prop('cardboard_box_01', -31, 0, 57.6, 10, 1.3).prop('cardboard_box_01', -31, 0.42, 57.6, 40, 1.1).prop('cardboard_box_01', -30.6, 0, 58.3, 70, 1.2).prop('trashbag', 30.8, 0, 63.8, 0).prop('trashbag', 30.2, 0, 64.2, 60).prop('industrial_storage_cart', -9.6, 0, 30.6, 10).prop('hand_truck', 14.6, 0, 40, 60).prop('metal_tool_chest', 31.2, 0, 39.8, -90, 1.3).prop('barrel_01', -31.2, 0, 36.2, 0).prop('barrel_03', -30.6, 0, 36.8, 0).prop('security_camera_01', -8, 3.7, 29, 180).prop('security_camera_01', 8, 3.7, 29, 180).prop('cement_bag', 12.4, 0, 57.4, 0).prop('cement_bag', 12.5, 0.18, 57.4, 12).prop('cement_bag', 13.1, 0, 57.3, 80);
  // Recepção, segurança e corredor.
  seats(b, -5.6, 0, 26.9, 'n', 0x3f6f8a); seats(b, 5.4, 0, 26.9, 'n', 0x3f6f8a); vending(b, 6.4, 0, 25, 'w', 0x2a4a5c); whiteboard(b, -31.7, 0, 24.6, 'e'); whiteboard(b, -10, 0, 17.16, 's'); lockers(b, 12.4, 0, 17.4, 's', 7, 0x6a8088); lockers(b, 24.4, 0, 17.4, 's', 5, 0x6a8088);
  seats(b, -22.6, 0, 16.6, 'n', 0x3f6f8a); seats(b, 20.4, 0, 16.6, 'n', 0x3f6f8a); bins(b, -9.8, 0, 16.65, 'n'); bins(b, 15.2, 0, 16.65, 'n'); cryoTank(b, 30.8, 0, 11.8, 's'); cryoTank(b, 30, 0, 11.8, 's'); cryoTank(b, -30.8, 0, 16.3, 'n'); cryoTank(b, -30, 0, 16.3, 'n'); cryoTank(b, 7.8, 0, 16.4, 'n');
  b.prop('industrial_storage_cart', -16.2, 0, 11.8, 0).prop('medical_box', -16.2, 1.05, 11.8, 20).prop('industrial_storage_cart', 25.4, 0, 11.8, 0).prop('cardboard_box_01', 25.2, 1.0, 11.8, 10).prop('trash_can', -7.8, 0, 16.6, 180).prop('security_camera_01', -6.6, 3.2, 17.3, 0).prop('cardboard_box_01', 14, 0, 27.2, 20, 1.2).prop('cardboard_box_01', 14, 0.4, 27.2, 60, 1);
  // Alas, corredor norte e hangar.
  whiteboard(b, -31.7, 0, 4, 'e'); whiteboard(b, 24, 0, 10.84, 'n'); bins(b, -14.4, 0, 10.6, 'n'); bins(b, 31.4, 0, 8, 'w'); cryoTank(b, -13.8, 0, -8.2, 's'); cryoTank(b, -14.6, 0, -8.2, 's'); cryoTank(b, -15.4, 0, -8.2, 's'); seats(b, 26, 0, -13.5, 's', 0x3f6f8a); seats(b, -14, 0, -13.5, 's', 0x3f6f8a); bins(b, 5.4, 0, -13.6, 's'); vending(b, -6.4, 0, -13.5, 's', 0x2a4a5c); lockers(b, -30.4, 0, -13.5, 's', 5, 0x6a8088);
  pallets(b, -12.8, -16, 6); pallets(b, 12.8, -20.6, 5); spool(b, -4.6, -28.6, 1.2, true, 0x33393c); weldCart(b, 29.6, 0, -29.2, 's'); workbench(b, -24, 0, -29.3, 's'); lockers(b, 17, 0, -14.6, 'n', 6, 0x6a8088); cone(b, -3.8, -25.4); cone(b, 3.8, -25.4);
  b.prop('industrial_pastic_container', -16, 0, -29.2, 0).prop('industrial_pastic_container', -16.6, 0, -29.1, 10).prop('industrial_pastic_container', -16.3, 0.42, -29.2, 4).prop('hand_truck', 10.2, 0, -28.8, 20).prop('barrel_03', 28.6, 0, -16, 0).prop('barrel_03', 29.4, 0, -15.6, 40).prop('propane_tank', 30.6, 0, -15.2, 0).prop('propane_tank', 31, 0, -15.8, 0).prop('wooden_crate_02', -27, 0, -16, 80).prop('cardboard_box_01', 8.4, 1.3, -19.4, 30, 1.2);
  // Ala leste.
  for (const [x, z] of [[34, -8], [34.8, -8], [66.8, -20.4], [66.8, -21.3], [66.8, -22.2]] as const) cryoTank(b, x, 0, z, 's'); whiteboard(b, 40, 0, 6.88, 'n'); whiteboard(b, 62, 0, -6.88, 's'); seats(b, 36.4, 0, 6.5, 'n', 0x3f6f8a); bins(b, 46, 0, 6.6, 'n'); bins(b, 55.6, 0, -6.6, 's'); lockers(b, 67.6, 0, -4.4, 'w', 5, 0x6a8088);
  b.prop('industrial_storage_cart', 47.4, 0, -25.6, 90).prop('medical_box', 47.4, 1.05, -25.6, 0).prop('plastic_crate_02', 36, 0, 26.8, 10).prop('plastic_crate_02', 36, 0.25, 26.8, 22).prop('cement_bag', 38, 0, 27, 80).prop('cement_bag', 38, 0.18, 27, 95).prop('industrial_pastic_container', 44, 0, 27.4, 0).prop('industrial_pastic_container', 60, 0, 27.4, 0).prop('trash_can', 52, 0, 27.4, 180);
}

/** Carga paletizada e cintada, com filme e etiqueta. */
export function load(b: LevelBuilder, x: number, y: number, z: number, face: Face, layers: number, tint = 0xffe6c4): void {
  const l = local(b, x, y, z, face), top = 0.15 + layers * 0.36;
  l.box(0, 0.13, 0, 1.2, 0.03, 1, 'crateWood', 0xb59a78); for (const k of [-0.5, 0, 0.5]) l.box(k, 0.06, 0, 0.12, 0.11, 0.98, 'crateFrame', 0xc0a888);
  for (let r = 0; r < layers; r++) for (let i = 0; i < 2; i++) for (let j = 0; j < 2; j++) { if (r === layers - 1 && i + j === 2 && layers > 2) continue; l.box((i - 0.5) * 0.56 + (r % 2) * 0.012, 0.33 + r * 0.36, (j - 0.5) * 0.47, 0.545, 0.35, 0.455, 'crateFrame', (i + j + r) % 3 ? tint : 0xe9cba0); l.box((i - 0.5) * 0.56, 0.33 + r * 0.36, (j - 0.5) * 0.94 + (j ? -0.004 : 0.004), 0.06, 0.352, 0.02, 'flat', 0xa08a62, SMALL); }
  for (const k of [-0.28, 0.28]) for (const s of [-1, 1]) l.box(k, (top + 0.15) / 2, s * 0.475, 0.016, top - 0.5 * (layers > 2 ? 0.72 : 0), 0.008, 'flat', DARK, SMALL);
  l.box(0.3, 0.7, 0.474, 0.16, 0.11, 0.006, 'flat', WHITE, SMALL); l.box(0.3, 0.7, 0.479, 0.11, 0.03, 0.004, 'flat', DARK, SMALL);
  l.solid(0, 0, 1.2, top, 1);
}
/** Paleteira manual. */
function palletJack(b: LevelBuilder, x: number, z: number, face: Face, tint = 0xb8432a): void {
  const l = local(b, x, 0, z, face);
  for (const k of [-0.2, 0.2]) { l.box(k, 0.11, 0.35, 0.16, 0.05, 1.15, 'paintedSteel', tint); l.cyl(k, 0.05, 0.85, 0.09, 0.12, 'w', 'rubber', DARK); }
  l.box(0, 0.2, -0.32, 0.56, 0.3, 0.2, 'paintedSteel', tint); l.cyl(0, 0.36, -0.42, 0.12, 0.44, 'h', 'metalFlat', STEEL); for (const k of [-0.09, 0.09]) l.cyl(k, 0.1, -0.44, 0.2, 0.05, 'w', 'rubber', DARK);
  l.box(0, 0.76, -0.56, 0.05, 0.9, 0.05, 'metalFlat', DARK); l.box(0, 1.24, -0.56, 0.34, 0.05, 0.05, 'metalFlat', DARK); for (const k of [-0.16, 0.16]) l.box(k, 1.16, -0.56, 0.04, 0.2, 0.04, 'rubber', DARK);
  l.solid(0, 0.1, 0.56, 0.5, 1.4, 'clip');
}
/** Escada de estoque com rodas e patamar. */
function stockLadder(b: LevelBuilder, x: number, z: number, face: Face): void {
  const l = local(b, x, 0, z, face), t = 0x2f5a86;
  for (let i = 0; i < 6; i++) { l.box(0, 0.25 + i * 0.27, 0.75 - i * 0.24, 0.62, 0.04, 0.24, 'grate', 0x9aa3a5); for (const k of [-0.33, 0.33]) l.box(k, (0.25 + i * 0.27) / 2, 0.75 - i * 0.24, 0.04, 0.25 + i * 0.27, 0.04, 'metalFlat', t); }
  l.box(0, 1.6, -0.72, 0.62, 0.04, 0.44, 'grate', 0x9aa3a5); for (const k of [-0.33, 0.33]) { l.box(k, 1.3, -0.92, 0.04, 2.6, 0.04, 'metalFlat', t); l.box(k, 2.1, -0.5, 0.04, 1.0, 0.04, 'metalFlat', t); l.box(k, 2.58, -0.71, 0.04, 0.04, 0.46, 'metalFlat', t); for (const d of [-0.92, 0.75]) l.cyl(k * 1.12, 0.09, d, 0.18, 0.05, 'w', 'rubber', DARK); }
  l.box(0, 2.58, -0.92, 0.66, 0.04, 0.04, 'metalFlat', t); l.solid(0, -0.05, 0.72, 1.6, 1.8, 'clip');
}
/** Prensa de papelão com fardo. */
function baler(b: LevelBuilder, x: number, z: number, face: Face): void {
  const l = local(b, x, 0, z, face), g = 0x3f6b4c;
  for (const k of [-0.86, 0.86]) l.box(k, 1.35, 0, 0.16, 2.7, 1.0, 'paintedSteel', g); l.box(0, 1.2, -0.42, 1.6, 2.4, 0.1, 'paintedSteel', g); l.box(0, 2.62, 0, 1.88, 0.2, 1.02, 'paintedSteel', g); l.box(0, 0.12, 0, 1.6, 0.24, 1, 'paintedSteel', DARK);
  l.box(0, 0.62, 0.02, 1.5, 0.74, 0.84, 'crateFrame', 0xffe6c4); for (const h of [0.36, 0.5, 0.66, 0.8]) l.box(0, h, 0.445, 1.46, 0.02, 0.01, 'flat', 0x7c5f3a, SMALL); for (const k of [-0.45, 0, 0.45]) l.box(k, 0.62, 0.452, 0.02, 0.75, 0.01, 'metalFlat', STEEL, SMALL);
  l.box(0, 1.72, 0, 1.52, 0.12, 0.84, 'metalFlat', STEEL); l.cyl(0, 2.15, 0, 0.16, 0.8, 'h', 'metalFlat', 0xb4babc); l.cyl(0, 3.0, 0, 0.3, 0.62, 'h', 'paintedSteel', g);
  l.box(0, 0.42, 0.5, 1.58, 0.36, 0.05, 'paintedSteel', 0xc79a22); l.box(0.86, 1.5, 0.53, 0.14, 0.34, 0.08, 'flat', 0x2a2d2f); l.cyl(0.86, 1.58, 0.58, 0.06, 0.03, 'd', 'flat', 0xc03020); l.cyl(0.86, 1.46, 0.58, 0.05, 0.03, 'd', 'flat', 0x3f8a4c); l.solid(0, 0, 1.9, 2.7, 1.02);
}
/** Fardo de papelão prensado. */
function bale(b: LevelBuilder, x: number, y: number, z: number, face: Face): void {
  const l = local(b, x, y, z, face);
  l.box(0, 0.4, 0, 1.4, 0.8, 0.8, 'crateFrame', 0xf6d9b0); for (let i = 0; i < 9; i++) l.box((i % 3 - 1) * 0.02, 0.07 + i * 0.083, 0, 1.43 + (i % 2) * 0.03, 0.03, 0.82 + (i % 3) * 0.02, 'crateFrame', i % 2 ? 0xcfae84 : 0xffe9c8, SMALL); for (const k of [-0.42, 0, 0.42]) l.box(k, 0.4, 0, 0.02, 0.83, 0.87, 'metalFlat', STEEL, SMALL);
  l.solid(0, 0, 1.4, 0.8, 0.82);
}
/** Envolvedora: mesa giratória e coluna. */
function wrapper(b: LevelBuilder, x: number, z: number, face: Face): void {
  const l = local(b, x, 0, z, face);
  l.cyl(0, 0.05, 0.3, 1.7, 0.09, 'h', 'metalFlat', 0x6d7476); l.box(0, 0.05, -0.85, 1.0, 0.1, 0.8, 'paintedSteel', 0xc8641e); l.box(0, 1.25, -0.95, 0.36, 2.4, 0.34, 'paintedSteel', 0xc8641e); l.box(0.02, 1.2, -0.74, 0.3, 0.6, 0.12, 'paintedSteel', DARK); l.cyl(0.02, 1.2, -0.6, 0.18, 0.52, 'h', 'flat', 0xc9d6da);
  l.box(0.34, 1.35, -0.86, 0.26, 0.34, 0.16, 'flat', 0x2a2d2f); l.box(0.34, 1.42, -0.775, 0.16, 0.1, 0.01, 'glowCyan', 0x9fd2e0, GLOW); l.solid(0, -0.95, 0.6, 2.4, 0.5);
}
/** Balança de piso com mostrador. */
function scale(b: LevelBuilder, x: number, z: number, face: Face): void {
  const l = local(b, x, 0, z, face);
  l.box(0, 0.05, 0, 1.3, 0.09, 1.3, 'metalFlat', 0x767d80); l.box(0, 0.1, 0, 1.22, 0.012, 1.22, 'grate', 0x9aa3a5); l.cyl(0.55, 0.6, -0.72, 0.06, 1.2, 'h', 'metalFlat', STEEL); l.box(0.55, 1.25, -0.7, 0.34, 0.24, 0.12, 'flat', 0x2a2d2f); l.box(0.55, 1.27, -0.635, 0.24, 0.1, 0.01, 'glowRed', 0xffffff, GLOW); l.solid(0.55, -0.72, 0.2, 1.4, 0.2);
}
/** Gaiola de rodízios com pacotes. */
function cage(b: LevelBuilder, x: number, z: number, face: Face, full: number): void {
  const l = local(b, x, 0, z, face), t = 0x9aa3a5;
  l.box(0, 0.17, 0, 0.8, 0.04, 0.7, 'metalFlat', t); for (const w of [-0.38, 0.38]) for (const d of [-0.33, 0.33]) { l.box(w, 0.95, d, 0.035, 1.55, 0.035, 'metalFlat', t); l.cyl(w * 0.9, 0.07, d * 0.9, 0.13, 0.04, 'w', 'rubber', DARK); }
  for (const h of [0.45, 0.75, 1.05, 1.35, 1.7]) { for (const w of [-0.38, 0.38]) l.box(w, h, 0, 0.02, 0.02, 0.66, 'metalFlat', t, SMALL); l.box(0, h, -0.33, 0.76, 0.02, 0.02, 'metalFlat', t, SMALL); } for (let i = 0; i < 4; i++) { const o = -0.22 + i * 0.15; for (const w of [-0.38, 0.38]) l.box(w, 0.95, o, 0.014, 1.5, 0.014, 'metalFlat', t, SMALL); l.box(o, 0.95, -0.33, 0.014, 1.5, 0.014, 'metalFlat', t, SMALL); }
  for (let i = 0; i < full; i++) l.prop('cardboard_box_01', (i % 2 ? 0.17 : -0.17), 0.19 + Math.floor(i / 2) * 0.35, 0, 86 + ((i * 53) % 12), 1); l.solid(0, 0, 0.8, 1.7, 0.7);
}
/** Relógio de ponto com cartões. */
function timeClock(b: LevelBuilder, x: number, z: number, face: Face): void {
  const l = local(b, x, 0, z, face);
  l.box(0, 1.5, 0.07, 0.3, 0.4, 0.14, 'flat', 0xc4c6bd); l.cyl(0, 1.58, 0.145, 0.2, 0.01, 'd', 'flat', 0xf0eee2); l.box(0, 1.61, 0.152, 0.012, 0.07, 0.004, 'flat', DARK, SMALL); l.box(0.025, 1.58, 0.152, 0.05, 0.012, 0.004, 'flat', DARK, SMALL);
  l.box(0.55, 1.5, 0.03, 0.5, 0.62, 0.05, 'metalFlat', 0x5a6265); for (let r = 0; r < 4; r++) for (let i = 0; i < 4; i++) if ((r * 4 + i) % 5) l.box(0.37 + i * 0.12, 1.28 + r * 0.15, 0.062, 0.09, 0.11, 0.01, 'flat', (r + i) % 3 ? 0xe3d9b8 : 0xc9b48a, SMALL);
}
/** Placa de corredor pendurada: barra de cor e algarismo em estêncil. */
function aisleSign(b: LevelBuilder, x: number, z: number, n: 1 | 2 | 3): void {
  for (const k of [-0.5, 0.5]) b.deco([x + k, 6.55, z], [0.02, 2.5, 0.02], 'metalFlat', { tint: DARK, ...SMALL }); b.deco([x, 5.1, z], [1.3, 0.8, 0.05], 'paintedSteel', { tint: 0x1f4a63 });
  const on = { 1: 'bc', 2: 'abged', 3: 'abgcd' }[n];
  for (const s of [-1, 1]) {
    const w = z + s * 0.03, p = (dx: number, y: number, sx: number, sy: number, t = WHITE): void => { b.deco([x + s * dx, 5.1 + y, w], [sx, sy, 0.008], 'flat', { tint: t, ...SMALL }); };
    p(-0.54, 0, 0.12, 0.7, 0xc79a22);
    const seg: Record<string, [number, number, number, number]> = { a: [0, 0.25, 0.28, 0.07], b: [0.12, 0.13, 0.07, 0.3], c: [0.12, -0.13, 0.07, 0.3], d: [0, -0.25, 0.28, 0.07], e: [-0.12, -0.13, 0.07, 0.3], g: [0, 0, 0.28, 0.07] };
    for (const c of on) p(...seg[c]!); p(0.42, 0.1, 0.26, 0.05); p(0.42, -0.02, 0.26, 0.05); p(0.36, -0.14, 0.14, 0.05);
  }
}
/** Papéis, papelão e cintas soltas no piso, e manchas de óleo. */
function litter(b: LevelBuilder, spots: readonly (readonly [number, number])[], y = 0): void {
  spots.forEach(([x, z], i) => {
    const a = (i * 2.4) % 6.28, k = i % 4, o: SolidOpts = { ry: a, castShadow: false };
    if (k === 0) for (let j = 0; j < 4; j++) b.deco([x + Math.sin(a + j * 1.7) * 0.3 * j, y + 0.006 + j * 0.002, z + Math.cos(a + j * 1.7) * 0.28 * j], [0.21, 0.004, 0.297], 'flat', { tint: j % 2 ? 0xe3dfd0 : 0xcfc8b0, ry: a + j, castShadow: false, unlit: true });
    else if (k === 1) { b.deco([x, y + 0.008, z], [0.95, 0.012, 0.6], 'crateFrame', { tint: 0xffe6c4, ...o }); b.deco([x + 0.3, y + 0.02, z + 0.24], [0.5, 0.01, 0.4], 'crateFrame', { tint: 0xe9cba0, ...o, ry: a + 0.5 }); }
    else if (k === 2) for (let j = 0; j < 3; j++) b.deco([x + j * 0.09, y + 0.012 + j * 0.02, z + j * 0.13], [1.1 - j * 0.2, 0.022, 0.1], 'crateWood', { tint: 0xb59a78, ...o, ry: a + j * 0.45 });
    else for (let j = 0; j < 3; j++) b.cyl([x + j * 0.37, y + 0.003 + j * 0.001, z + (j % 2) * 0.3], 0.9 - j * 0.26, 0.004, 'puddle', { collider: 'none', tint: 0x4a4038, castShadow: false });
  });
}

/** Galpão 12: expedição, manutenção, reciclagem e vestiário. */
export function warehouseClutter(b: LevelBuilder): void {
  // Oeste: manutenção sob as janelas.
  workbench(b, -21.1, 0, 12.2, 'e'); weldCart(b, -21, 0, 13.9, 'e'); scaffold(b, -20.7, 0, 17, 3, 'e'); engine(b, -18, 0, 19.2, 'n'); chainHoist(b, -18, 19.2); lockers(b, -14.8, 0, 20.5, 'n', 4, 0x7a5a3a);
  b.prop('metal_tool_chest', -20.9, 0, 10, 90, 1.2).prop('old_tyre', -20.8, 0, 7.4, 0).prop('old_tyre', -20.8, 0.17, 7.42, 40).prop('old_tyre', -20.8, 0.34, 7.38, 70).prop('old_tyre', -20.2, 0, 6.4, 10).prop('worn_metal_rack', -21.1, 0, 5, 90).prop('barrel_01', -21, 0, 1.8, 0).prop('barrel_03', -21, 0, 1.1, 40).prop('barrel_01', -20.3, 0, 1.4, 80).prop('portable_generator', -20.8, 0, -0.9, 90);
  // Oeste: reciclagem.
  baler(b, -20.9, -13, 'e'); bale(b, -20.8, 0, -10.6, 'e'); bale(b, -20.8, 0.8, -10.7, 'e'); bale(b, -19.7, 0, -10.6, 'e'); bale(b, -20.7, 0, -16.8, 'n'); pallets(b, -17.9, -9.2, 9); pallets(b, -16.5, -9.4, 5); spool(b, -14.2, -12.6, 1.3, true, 0x33393c); spool(b, -14, -14.2, 1.1, true, 0x7a3a20);
  b.prop('industrial_storage_cart', -17.6, 0, -14.4, 80).prop('cardboard_box_01', -17.6, 1.0, -14.4, 20, 1.2).prop('trashbag', -19.2, 0, -15.6, 0).prop('trashbag', -18.7, 0, -15.9, 70).prop('trash_can_rust', -21, 0, -19.3, 90);
  // Leste: expedição junto às docas.
  wrapper(b, 18.9, 5.4, 'w'); load(b, 18.6, 0.1, 5.4, 'w', 4); scale(b, 18.8, -3.4, 'w'); charger(b, 21.3, -6.4, 'w'); charger(b, 21.3, -8, 'w'); load(b, 20.6, 0, -11, 'w', 3); load(b, 20.6, 0, -12.6, 'w', 4, 0xf2dcc0); load(b, 19.1, 0, -11.2, 'w', 2); palletJack(b, 17.2, -11.4, 'e'); palletJack(b, 11.6, 5.4, 's', 0x2f5a86);
  for (const z of [-4.35, 0.35, 7.65, 12.35]) for (let i = 0; i < 2; i++) b.deco([21.5, 0.45 + i * 0.6, z], [0.16, 0.5, 0.26], 'rubber', { tint: DARK });
  // Leste: canto do descanso.
  vending(b, 21.2, 0, 19, 'w', 0x1f3d50); vending(b, 21.2, 0, 17.8, 'w', 0x7a2a22); seats(b, 17.4, 0, 20.4, 'n', 0x2f6b6b); whiteboard(b, 14.6, 0, 20.76, 'n'); timeClock(b, 11.6, 20.8, 'n'); bins(b, 19.6, 0, 20.5, 'n');
  // Corredores: escada de estoque, paleteira, carga à espera e placas.
  stockLadder(b, 1.7, -8.4, 's'); stockLadder(b, -5.4, 8.6, 'n'); palletJack(b, -4.2, 0.2, 'e'); load(b, 5, 0, -4.6, 'e', 3); load(b, 5, 0, -6, 'e', 2, 0xf2dcc0); load(b, -8.5, 0, 13.4, 'w', 3); load(b, 0.6, 0, 0.4, 'n', 2);
  for (const z of [14.6, -14.6]) ([-6.5, -1.8, 3] as const).forEach((x, i) => { aisleSign(b, x, z, ([1, 2, 3] as const)[i]!); });
  for (const x of [-6.5, -1.8, 3]) for (const z of [2.7, 14.3, -2.7, -14.3]) { b.deco([x - 0.55, 0.22, z], [0.2, 0.44, 0.2], 'flat', { tint: 0xc08c18 }); b.deco([x + 0.55, 0.22, z], [0.2, 0.44, 0.2], 'flat', { tint: 0xc08c18 }); for (const k of [-0.55, 0.55]) b.deco([x + k, 0.24, z], [0.204, 0.1, 0.204], 'flat', { tint: 0x1c1d1c, ...SMALL }); }
  // Junto à parede da doca, dos dois lados.
  load(b, -7, 0, 20.1, 'n', 4); load(b, -5.5, 0, 20.1, 'n', 3, 0xf2dcc0); load(b, -1.4, 0, 20.1, 'n', 2); pallets(b, 1.8, 20.1, 6); cage(b, -9.2, 20.3, 'n', 6); cage(b, -10.2, 20.3, 'n', 4);
  load(b, -12, 0, 28.6, 'n', 4); load(b, -10.4, 0, 28.7, 'n', 3); pallets(b, -8.6, 28.8, 10); load(b, 9.6, 0, 28.8, 'n', 2); cage(b, 16.4, 22, 's', 6); cage(b, 17.4, 22, 's', 3); cage(b, 18.4, 22, 's', 6); lockers(b, 20.9, 0, 26.6, 'w', 6); workbench(b, -6.2, 0, 21.8, 's'); bins(b, -9, 0, 21.6, 's'); timeClock(b, 11.4, 21.2, 's'); palletJack(b, 0.6, 26.6, 'w');
  for (const [x, z] of [[2.4, 28], [7.6, 28], [2.6, 18.8], [9.6, 18.8], [19.6, 0.4], [19.6, 7.7]] as const) cone(b, x, z);
  // Norte, sob a passarela.
  spool(b, -11.4, -28.9, 1.4, true, 0x33393c); pallets(b, -9.6, -28.9, 8); load(b, -6, 0, -28.9, 's', 3); load(b, -4.4, 0, -28.9, 's', 2); scaffold(b, 3.2, 0, -26, 2.2, 's'); weldCart(b, 5.9, 0, -28.6, 's');
  b.prop('barrel_01', -2.6, 0, -29, 0).prop('barrel_01', -1.9, 0, -29.1, 50).prop('barrel_03', -2.3, 0, -28.4, 20).prop('wooden_military_crate', 0.6, 0, -29, 0).prop('wooden_military_crate', 0.6, 0.47, -29, 5).prop('wooden_crate_01', 2, 0, -29, 10).prop('steel_frame_shelves_03', 7.8, 0, -29.3, 0);
  b.prop('security_camera_01', -9.4, 5.6, 20.7, 180).prop('security_camera_01', 9.6, 5, 21.3, 0).prop('power_box_01', -21.6, 1.4, 3.8, 90).prop('power_box_01', 21.6, 1.5, 3, -90).prop('wetfloorsign_01', 7, 0, 12, 40).prop('plastic_crate_02', 11, 0, 7.2, 10).prop('plastic_crate_02', 11, 0.25, 7.2, 22).prop('industrial_pastic_container', 12, 0, -10.4, 10).prop('industrial_pastic_container', 12, 0.42, -10.4, 4).prop('industrial_pastic_container', 12.7, 0, -10.6, 30).prop('fluorescent', 14.6, 4.6, 19, 0);
  litter(b, [[-9.4, 17.6], [6.2, 16.8], [-11.6, -10.8], [15.6, -3.4], [0.2, 16.6], [-18.4, -12], [-3.6, -6.4], [-18.4, 14.6], [7.2, -12.4], [18.4, -9.4], [-9.6, -17.6], [16.4, 14.6], [9, 23.4], [-12, 23.6], [-4.4, 11.4], [2, 24.8]]);
  // Triagem: gaiolas e carga.
  for (let i = 0; i < 5; i++) cage(b, 38 + i, 13.2, 'n', [6, 4, 6, 0, 5][i]!); load(b, 48, 0, 12.8, 'n', 3); load(b, 49.6, 0, 12.8, 'n', 4); load(b, 34, 0, -28.6, 's', 4); load(b, 35.6, 0, -28.6, 's', 3); load(b, 37.2, 0, -28.6, 's', 2); bale(b, 44, 0, -28.8, 's'); bale(b, 44, 0.8, -28.8, 's'); palletJack(b, 39.4, -26, 'e'); stockLadder(b, 52.2, 4.6, 'n'); scale(b, 41.4, -2.6, 's'); vending(b, 24, 0, -29.2, 's', 0x1f3d50); lockers(b, 26, 0, -29.4, 's', 5); whiteboard(b, 30, 0, 13.76, 'n');
  litter(b, [[33.2, 8], [38.6, -12], [48.6, -7], [31, -25], [40, 4.4], [51.4, 10], [33.4, -16], [42.6, -22]]);
}
