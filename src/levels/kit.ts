import type { PropId } from '../data/props';
import type { LevelBuilder } from './builder';

/** Peças compostas reutilizadas pelas fases. */

let seed = 7;
export function reseed(n: number): void { seed = n; }
/** Ruído determinístico: o mapa precisa ser idêntico no jogo, nos testes e no pré-cálculo de luz. */
export function rnd(a = 0, b = 1): number {
  seed = (seed * 16807) % 2147483647;
  return a + ((seed - 1) / 2147483646) * (b - a);
}

/** Estante industrial ao longo de Z com carga. */
export function rack(b: LevelBuilder, x: number, z0: number, z1: number): void {
  const w = 1.1;
  const n = Math.max(1, Math.round((z1 - z0) / 2.7));
  const step = (z1 - z0) / n;
  for (let i = 0; i <= n; i++) {
    const z = z0 + i * step;
    for (const k of [-1, 1]) b.box([x + (k * w) / 2, 2.3, z], [0.1, 4.6, 0.1], 'paintedSteel', { tint: 0x2f5a86 });
    for (const y of [0.5, 2.1, 3.7]) b.deco([x, y, z], [w, 0.05, 0.05], 'paintedSteel', { tint: 0x2f5a86 });
  }
  for (const y of [1.55, 3.05]) {
    b.box([x, y, (z0 + z1) / 2], [w, 0.06, z1 - z0], 'crateWood');
    for (const k of [-1, 1]) b.deco([x + (k * w) / 2, y - 0.07, (z0 + z1) / 2], [0.06, 0.13, z1 - z0], 'paintedSteel', { tint: 0xc8641e });
  }
  for (let i = 0; i < n; i++) {
    const z = z0 + (i + 0.5) * step;
    // Nível do chão: vãos abertos deixam ver (e atirar) através da estante.
    const r = rnd();
    if (r < 0.45) b.crate(x, 0, z, 1.0, rnd(-0.08, 0.08));
    else if (r < 0.7) { b.prop('barrel_03', x, 0, z - 0.4, rnd(0, 360)); b.prop('barrel_01', x, 0, z + 0.4, rnd(0, 360)); }
    for (const y of [1.58, 3.08]) {
      const q = rnd();
      if (q < 0.35) b.crate(x, y, z + rnd(-0.3, 0.3), 0.85, rnd(-0.1, 0.1));
      else if (q < 0.75) {
        const c = 1 + Math.floor(rnd(1, 4));
        for (let j = 0; j < c; j++) b.prop('cardboard_box_01', x + rnd(-0.15, 0.15), y, z - 0.8 + j * 0.6, rnd(-15, 15), rnd(1, 1.3));
      } else if (q < 0.9) b.prop('wooden_military_crate', x, y, z, 90 + rnd(-6, 6));
    }
  }
}

export function pallet(b: LevelBuilder, x: number, y: number, z: number, ry = 0): void {
  b.deco([x, y + 0.07, z], [1.2, 0.14, 1.0], 'crateWood', { ry, tint: 0xb59a78 });
}

export function sandbags(b: LevelBuilder, x: number, z: number, len: number, alongX: boolean, rows = 4): void {
  const n = Math.round(len / 0.62);
  for (let r = 0; r < rows; r++) {
    for (let i = 0; i < n - (r % 2); i++) {
      const o = -len / 2 + 0.31 + (i + (r % 2) * 0.5) * 0.62;
      b.deco([x + (alongX ? o : rnd(-0.03, 0.03)), 0.1 + r * 0.19, z + (alongX ? rnd(-0.03, 0.03) : o)], alongX ? [0.6, 0.2, 0.4] : [0.4, 0.2, 0.6], 'grass', { tint: 0xd9c7a2, ry: rnd(-0.08, 0.08) });
    }
  }
  const h = rows * 0.19;
  if (alongX) b.clip(x - len / 2, 0, z - 0.2, x + len / 2, h, z + 0.2, 'world');
  else b.clip(x - 0.2, 0, z - len / 2, x + 0.2, h, z + len / 2, 'world');
}

export function forklift(b: LevelBuilder, x: number, z: number, alongZ: boolean, tint = 0xd08a1c): void {
  const P = (lx: number, ly: number, lz: number, sx: number, sy: number, sz: number, mat: 'paintedSteel' | 'rubber' | 'metalFlat', t = tint, col: 'none' | 'world' = 'none'): void => {
    b.box(alongZ ? [x + lx, ly, z + lz] : [x + lz, ly, z + lx], alongZ ? [sx, sy, sz] : [sz, sy, sx], mat, { tint: t, collider: col });
  };
  P(0, 0.62, 0.35, 1.1, 0.75, 1.7, 'paintedSteel', tint, 'world');
  P(0, 0.75, 1.1, 1.08, 0.8, 0.4, 'paintedSteel', 0x33373a, 'world');
  P(0, 1.1, 0.35, 0.5, 0.25, 0.5, 'rubber', 0x222222);
  P(0, 1.45, 0.62, 0.48, 0.6, 0.12, 'rubber', 0x222222);
  for (const k of [-1, 1]) {
    P(k * 0.5, 1.5, -0.35, 0.07, 1.4, 0.07, 'metalFlat', 0x2c2f31);
    P(k * 0.5, 1.5, 1.05, 0.07, 1.4, 0.07, 'metalFlat', 0x2c2f31);
    P(k * 0.3, 1.25, -0.62, 0.1, 2.4, 0.12, 'metalFlat', 0x3a3d3f);
    P(k * 0.28, 0.1, -1.2, 0.12, 0.05, 1.1, 'metalFlat', 0x55585a);
    for (const wz of [-0.25, 0.95]) P(k * 0.5, 0.28, wz, 0.24, 0.56, 0.56, 'rubber', 0x303030);
  }
  P(0, 2.2, 0.35, 1.1, 0.06, 1.5, 'metalFlat', 0x2c2f31);
}

/** Treliça de telhado ao longo de X. */
export function truss(b: LevelBuilder, x0: number, x1: number, y: number, z: number, tint = 0x4b5453): void {
  b.deco([(x0 + x1) / 2, y, z], [x1 - x0, 0.16, 0.18], 'paintedSteel', { tint });
  b.deco([(x0 + x1) / 2, y + 0.9, z], [x1 - x0, 0.16, 0.18], 'paintedSteel', { tint });
  const n = Math.round((x1 - x0) / 1.8);
  const s = (x1 - x0) / n;
  for (let i = 0; i < n; i++) {
    b.deco([x0 + (i + 0.5) * s, y + 0.45, z], [Math.hypot(s, 0.9), 0.07, 0.07], 'paintedSteel', { tint, rz: (i % 2 ? -1 : 1) * Math.atan2(0.9, s), unlit: false });
  }
}

/** Vagão de metrô ao longo de X, atravessável por dentro. Piso em y. */
export function wagon(b: LevelBuilder, x: number, y: number, z: number, len: number, tint: number, openS: boolean, openN: boolean): void {
  const w = 2.8;
  const h = 2.5;
  b.box([x, y - 0.25, z], [len, 0.5, w], 'paintedSteel', { tint: 0x3a3f41 });
  b.deco([x, y + 0.005, z], [len - 0.1, 0.02, w - 0.2], 'rubber', { tint: 0xffffff });
  b.box([x, y + h + 0.06, z], [len, 0.14, w], 'paintedSteel', { tint: 0x8b8f8c });
  const doorAt = [-len / 2 + 2.2, 0, len / 2 - 2.2];
  for (const k of [-1, 1]) {
    const open = k > 0 ? openS : openN;
    const zz = z + k * (w / 2 - 0.05);
    const gaps = doorAt.map((d) => ({ a: d + len / 2 - 0.75, b: d + len / 2 + 0.75, y1: 2.1 }));
    // Abaixo das janelas, faixa colorida; acima, moldura.
    let c = 0;
    for (const g of [...gaps, { a: len, b: len, y1: 0 }]) {
      const mid = x - len / 2 + (c + g.a) / 2;
      const L = g.a - c;
      if (L > 0.05) {
        b.box([mid, y + 0.5, zz], [L, 1.0, 0.1], 'paintedSteel', { tint });
        b.box([mid, y + 2.2, zz], [L, 0.6, 0.1], 'paintedSteel', { tint: 0xb9b6a8 });
        b.deco([mid, y + 1.45, zz], [L, 0.9, 0.03], 'glass', { unlit: true, castShadow: false });
        for (const e of [-1, 1]) b.box([mid + e * (L / 2 - 0.05), y + 1.45, zz], [0.1, 0.9, 0.1], 'paintedSteel', { tint: 0xb9b6a8 });
      }
      if (g.b > g.a) {
        const dx = x - len / 2 + (g.a + g.b) / 2;
        b.box([dx, y + 2.3, zz], [1.5, 0.4, 0.1], 'paintedSteel', { tint: 0xb9b6a8 });
        if (!open) b.box([dx, y + 1.05, zz], [1.5, 2.1, 0.08], 'paintedSteel', { tint: 0x9a978a });
      }
      c = g.b;
    }
    // Bancos.
    for (const sx of [-len / 4 + 0.35, len / 4 - 0.35]) {
      b.box([x + sx, y + 0.42, z + k * (w / 2 - 0.38)], [1.9, 0.12, 0.5], 'paintedSteel', { tint: 0x7a4a22 });
      b.deco([x + sx, y + 0.2, z + k * (w / 2 - 0.38)], [1.7, 0.36, 0.3], 'metalFlat', { tint: 0x444444 });
    }
  }
  for (const k of [-1, 1]) {
    for (const s of [-1, 1]) b.box([x + k * (len / 2 - 0.05), y + 1.25, z + s * (w / 2 - 0.5)], [0.1, 2.5, 1.0], 'paintedSteel', { tint });
    b.box([x + k * (len / 2 - 0.05), y + 2.3, z], [0.1, 0.4, 1.0], 'paintedSteel', { tint });
    for (const wx of [0.24, 0.36]) b.deco([x + k * len * wx, y - 0.72, z], [0.8, 0.8, 1.6], 'rubber', { tint: 0x777777 });
  }
}

export type FacadeStyle = { mat: 'plasterOchre' | 'plasterBlue' | 'plasterRose' | 'plaster' | 'brick' | 'brickPale' | 'concrete' | 'cladding'; trim: number; shops: boolean };

/** Prédio maciço de fundo com janelas nas quatro faces. */
export function building(b: LevelBuilder, x0: number, z0: number, x1: number, z1: number, floors: number, st: FacadeStyle, faces = 'nsew'): void {
  const fh = 3.2;
  const h = floors * fh + 0.6;
  b.block(x0, 0, z0, x1, h, z1, st.mat);
  b.block(x0 - 0.18, h, z0 - 0.18, x1 + 0.18, h + 0.35, z1 + 0.18, 'concrete', { collider: 'none' });
  b.deco([(x0 + x1) / 2, 0.25, (z0 + z1) / 2], [x1 - x0 + 0.12, 0.5, z1 - z0 + 0.12], 'concreteDark');
  for (const f of faces) {
    const alongX = f === 'n' || f === 's';
    const L = alongX ? x1 - x0 : z1 - z0;
    const base = alongX ? (f === 'n' ? z0 : z1) : f === 'w' ? x0 : x1;
    const sign = f === 'n' || f === 'w' ? -1 : 1;
    const n = Math.max(1, Math.floor(L / 3));
    const s = L / n;
    const put = (o: number, y: number, d: number, w: number, hh: number, t: number, mat: 'windowDark' | 'flat' | 'concrete' | 'metalFlat', tint = 0xffffff, unlit = true): void => {
      const c = (alongX ? x0 : z0) + o;
      const q = base + sign * d;
      b.deco(alongX ? [c, y, q] : [q, y, c], alongX ? [w, hh, t] : [t, hh, w], mat, { tint, unlit });
    };
    // Cornija, cunhais e tubo de queda.
    put(L / 2, h - 0.16, 0.16, L + 0.3, 0.3, 0.36, 'concrete', st.trim); put(L / 2, h - 0.42, 0.08, L + 0.16, 0.14, 0.2, 'concrete', st.trim);
    for (let q = 0; q < Math.floor((h - 1) / 0.52); q++) for (const e of [0, 1]) { const w = q % 2 ? 0.62 : 0.42; put(e ? L - w / 2 + 0.05 : w / 2 - 0.05, 0.78 + q * 0.52, 0.02, w, 0.48, 0.1, 'concrete', st.trim); }
    put(s * (n > 2 ? 2 : 1), h / 2, 0.12, 0.11, h - 0.4, 0.11, 'metalFlat', 0x5a5f5e);
    for (let fl = 0; fl < floors; fl++) {
      const y = 0.4 + fl * fh + 1.65;
      if (fl > 0) put(L / 2, fl * fh + 0.35, 0.03, L, 0.16, 0.14, 'concrete', st.trim, false);
      for (let i = 0; i < n; i++) {
        const o = (i + 0.5) * s;
        if (fl === 0 && st.shops) {
          const ang = (alongX ? (f === 'n' ? 180 : 0) : f === 'w' ? -90 : 90);
          const c = (alongX ? x0 : z0) + o;
          const q = base + sign * 0.2;
          const id = rnd() < 0.4 ? 'shutter_window_graffiti' : rnd() < 0.8 ? 'shutter_window' : 'shutter_door';
          b.prop(id, alongX ? c : q, id === 'shutter_door' ? 0 : 0.45, alongX ? q : c, ang);
          continue;
        }
        put(o, y, 0.0, 1.2, 1.5, 0.1, 'windowDark');
        for (const k of [-1, 1]) put(o + k * 0.64, y, 0.03, 0.1, 1.66, 0.14, 'flat', st.trim);
        put(o, y + 0.79, 0.03, 1.38, 0.1, 0.14, 'flat', st.trim);
        put(o, y - 0.8, 0.07, 1.5, 0.1, 0.26, 'concrete', st.trim);
        put(o, y, 0.05, 0.05, 1.5, 0.06, 'flat', st.trim);
        put(o, y + 0.2, 0.05, 1.16, 0.04, 0.05, 'flat', st.trim);
        const v = (i * 7 + fl * 3 + Math.round(Math.abs(x0 + z0))) % 11;
        if (v % 3 === 0) for (const k of [-1, 1]) put(o + k * 0.42, y, 0.052, 0.3, 1.46, 0.008, 'flat', v % 2 ? 0x8f897b : 0x6f7a7c); else if (v % 3 === 1) put(o, y + 0.45, 0.052, 1.14, 0.56, 0.008, 'flat', 0xa39c8a);
        if (fl > 0) put(o, y + 0.93, 0.1, 1.62, 0.12, 0.3, 'concrete', st.trim);
        if (fl > 0 && v % 5 === 2) {
          // Sacada com gradil e floreira.
          put(o, y - 0.92, 0.42, 1.9, 0.12, 0.9, 'concrete', st.trim); for (const k of [-1, 1]) { put(o + k * 0.7, y - 1.1, 0.2, 0.12, 0.26, 0.4, 'concrete', st.trim); put(o + k * 0.92, y + 0.02, 0.42, 0.04, 0.04, 0.84, 'metalFlat', 0x23282a); for (const q of [0.12, 0.33, 0.54, 0.75]) put(o + k * 0.92, y - 0.42, q, 0.02, 0.88, 0.02, 'metalFlat', 0x23282a); }
          put(o, y + 0.02, 0.84, 1.88, 0.05, 0.05, 'metalFlat', 0x23282a); for (let q = 0; q < 13; q++) put(o - 0.9 + q * 0.15, y - 0.42, 0.84, 0.02, 0.88, 0.02, 'metalFlat', 0x23282a);
          put(o, y - 0.7, 0.66, 1.3, 0.2, 0.24, 'flat', 0x8a4a34); const c = (alongX ? x0 : z0) + o, q = base + sign * 0.66;
          for (const k of [-0.36, 0.36]) b.prop(BLOOM[v % 3]!, alongX ? c + k : q, y - 0.62, alongX ? q : c + k, v * 30 + k * 200, 0.62);
        }
        if (fl > 0 && rnd() < 0.18) {
          const c = (alongX ? x0 : z0) + o + 1.0;
          const q = base + sign * 0.22;
          b.prop(rnd() < 0.5 ? 'aircon' : 'aircon_rusted', alongX ? c : q, y - 1.1, alongX ? q : c, alongX ? (f === 'n' ? 180 : 0) : f === 'w' ? -90 : 90);
        }
      }
    }
  }
}

/** Árvore de calçada, com o canteiro em volta do tronco. */
export function bareTree(b: LevelBuilder, x: number, z: number, h = 6, y = 0): void {
  for (let i = 0; i < 27; i++) rnd(); // mantém o sorteio do resto da fase
  const broad = Math.round(Math.abs(x * 3 + z)) % 3 === 0;
  b.prop(broad ? 'tree_b' : 'tree_a', x, y, z, (x * 47 + z * 31) % 360, broad ? h / 4.4 : h / 4.7);
  b.clip(x - 0.2, y, z - 0.2, x + 0.2, y + 3, z + 0.2, 'world');
  for (const k of [-1, 1]) { b.deco([x + k * 0.84, y + 0.06, z], [0.14, 0.14, 1.82], 'concrete', { tint: 0xc9c4b8 }); b.deco([x, y + 0.06, z + k * 0.84], [1.54, 0.14, 0.14], 'concrete', { tint: 0xc9c4b8 }); }
  b.deco([x, y + 0.04, z], [1.54, 0.08, 1.54], 'soil');
  for (let i = 0; i < 4; i++) { const a = i * 1.7 + x; b.prop(i % 2 ? 'grass_tuft' : 'fern', x + Math.sin(a) * 0.52, y + 0.07, z + Math.cos(a) * 0.52, i * 97, i % 2 ? 0.8 : 0.45); }
}

/** Bancada de laboratório ao longo de X. */
export function labBench(b: LevelBuilder, x: number, z: number, len: number, alongX = true): void {
  b.box([x, 0.45, z], alongX ? [len, 0.86, 0.8] : [0.8, 0.86, len], 'flat', { tint: 0xc9d1d4 });
  b.box([x, 0.91, z], alongX ? [len + 0.1, 0.06, 0.9] : [0.9, 0.06, len + 0.1], 'flat', { tint: 0x2c3438 });
  const n = Math.round(len / 0.9);
  for (let i = 0; i < n; i++) {
    const o = -len / 2 + (i + 0.5) * (len / n);
    for (const k of [-1, 1]) b.deco(alongX ? [x + o, 0.48, z + k * 0.405] : [x + k * 0.405, 0.48, z + o], alongX ? [len / n - 0.05, 0.72, 0.02] : [0.02, 0.72, len / n - 0.05], 'flat', { tint: 0xdbe2e4, unlit: false });
  }
}

/** Rack de servidores: frente voltada para dirZ (+1/-1) ou dirX. */
export function serverRack(b: LevelBuilder, x: number, z: number, face: 'n' | 's' | 'e' | 'w'): void {
  b.box([x, 1.05, z], face === 'n' || face === 's' ? [0.7, 2.1, 0.9] : [0.9, 2.1, 0.7], 'metalFlat', { tint: 0x23282b });
  const sx = face === 'e' ? 1 : face === 'w' ? -1 : 0;
  const sz = face === 's' ? 1 : face === 'n' ? -1 : 0;
  for (let i = 0; i < 9; i++) {
    const y = 0.3 + i * 0.2;
    b.deco([x + sx * 0.46, y, z + sz * 0.46], sx ? [0.02, 0.15, 0.6] : [0.6, 0.15, 0.02], 'flat', { tint: 0x101416, unlit: true });
    const o = rnd(-0.2, 0.2);
    b.deco([x + sx * 0.475 + (sx ? 0 : o), y, z + sz * 0.475 + (sx ? o : 0)], sx ? [0.01, 0.02, 0.1] : [0.1, 0.02, 0.01], rnd() < 0.8 ? 'glowCyan' : 'glowAmber', { unlit: true, castShadow: false });
  }
}

/** Mesa com monitores acesos. */
export function workstation(b: LevelBuilder, x: number, z: number, ryDeg: number): void {
  b.prop('metal_office_desk', x, 0, z, ryDeg);
  const a = (ryDeg * Math.PI) / 180;
  const at = (dx: number, dz: number): [number, number] => [x + dx * Math.cos(a) + dz * Math.sin(a), z - dx * Math.sin(a) + dz * Math.cos(a)];
  for (const dx of [-0.35, 0.35]) {
    const [mx, mz] = at(dx, 0.1);
    b.deco([mx, 1.08, mz], [0.62, 0.38, 0.05], 'flat', { ry: a, tint: 0x15191b, unlit: true });
    const [gx, gz] = at(dx, 0.07);
    b.deco([gx, 1.08, gz], [0.56, 0.32, 0.012], 'glowCyan', { ry: a, unlit: true, castShadow: false, tint: 0x9fd2e0 });
    b.deco([mx, 0.84, mz], [0.08, 0.14, 0.08], 'flat', { ry: a, tint: 0x15191b, unlit: true });
  }
}

/** Carreta com baú (comprimento em Z quando alongZ). `cab` inclui o cavalo na frente (-eixo). */
export function truck(b: LevelBuilder, x: number, z: number, alongZ: boolean, tint: number, cab = true, len = 11): void {
  const P = (l: number, y: number, w: number, sl: number, sy: number, sw: number, mat: 'paintedSteel' | 'sheet' | 'rubber' | 'metalFlat' | 'windowDark', t: number, solid = false): void => {
    b.box(alongZ ? [x + w, y, z + l] : [x + l, y, z + w], alongZ ? [sw, sy, sl] : [sl, sy, sw], mat, { tint: t, collider: solid ? 'world' : 'none', unlit: mat === 'windowDark' });
  };
  P(0, 2.5, 0, len, 2.7, 2.5, 'sheet', tint, true);
  P(0, 1.02, 0, len - 0.6, 0.26, 1.1, 'metalFlat', 0x2b2f31);
  P(len / 2 - 0.02, 2.5, 0, 0.08, 2.6, 0.08, 'metalFlat', 0x777b7a);
  for (const w of [-0.95, 0.95]) for (const l of [len / 2 - 1.2, len / 2 - 2.4]) P(l, 0.5, w, 1, 1, 0.4, 'rubber', 0x2c2c2c, true);
  for (const w of [-0.8, 0.8]) P(-len / 2 + 2.2, 0.55, w, 0.16, 1.1, 0.16, 'metalFlat', 0x55595a, true);
  if (!cab) return;
  const c = -len / 2 - 1.5;
  P(c, 1.75, 0, 2.1, 2.5, 2.4, 'paintedSteel', 0x8d3a28, true);
  P(c - 0.55, 2.3, 0, 1.06, 0.95, 2.44, 'windowDark', 0xffffff);
  P(c - 1.08, 0.75, 0, 0.14, 0.7, 2.4, 'metalFlat', 0x3a3e40);
  P(c - 1.07, 1.45, 0, 0.06, 0.55, 1.3, 'metalFlat', 0x1d2022);
  for (const w of [-1, 1]) { P(c - 1.17, 0.85, w * 0.88, 0.05, 0.26, 0.42, 'metalFlat', 0xe8e6d8); P(c - 0.95, 2.35, w * 1.42, 0.12, 0.6, 0.26, 'metalFlat', 0x17191a); P(c + 0.2, 1.7, w * 1.21, 0.05, 1.9, 0.05, 'metalFlat', 0x3a1c16); P(c + 0.4, 0.62, w * 1.05, 0.7, 0.3, 0.34, 'metalFlat', 0x2c2f31); }
  P(c + 0.2, 3.2, 0, 1.6, 0.4, 2.1, 'paintedSteel', 0x8d3a28);
  for (const w of [-1, 1]) for (const l of [c - 0.4, c + 1.9]) P(l, 0.5, w, 1, 1, 0.38, 'rubber', 0x2c2c2c);
}

/** Poste com refletor. */
export function mast(b: LevelBuilder, x: number, z: number, h: number, color = 0xffc27a, intensity = 380): void {
  b.cyl([x, h / 2, z], 0.22, h, 'metalFlat', { tint: 0x6a6f70 });
  b.deco([x, h, z], [1.6, 0.4, 0.4], 'metalFlat', { tint: 0x3a3f41 });
  b.deco([x, h - 0.22, z], [1.4, 0.06, 0.3], 'glowWarm', { unlit: true, castShadow: false, tint: color });
  b.light([x, h - 0.4, z], color, intensity, { kind: 'spot', angle: 66, range: h * 2.8 });
}

const BLOOM: readonly PropId[] = ['flowers_gazania', 'flowers_yellow', 'flowers_violet'];

/** Canteiro de pedra: borda, terra, flores na frente, folhagem no meio e rochas. */
export function planter(b: LevelBuilder, x: number, z: number, w: number, d: number, y = 0): void {
  const n = Math.max(1, Math.round(Math.max(w, d) / 1.5));
  for (let i = 0; i < n * 3; i++) rnd(); // mantém o sorteio do resto da fase
  b.box([x, y + 0.27, z], [w - 0.06, 0.54, d - 0.06], 'stone');
  for (const k of [-1, 1]) { b.deco([x, y + 0.6, z + k * (d / 2 - 0.16)], [w + 0.08, 0.12, 0.4], 'concrete', { tint: 0xd2cdc0 }); b.deco([x + k * (w / 2 - 0.16), y + 0.6, z], [0.4, 0.12, d - 0.72], 'concrete', { tint: 0xd2cdc0 }); }
  b.deco([x, y + 0.06, z], [w + 0.12, 0.12, d + 0.12], 'concreteDark'); b.deco([x, y + 0.57, z], [w - 0.7, 0.08, d - 0.7], 'soil');
  const long = Math.max(w, d), alongX = w >= d, top = y + 0.6, v = Math.round(Math.abs(x + z * 3)), at = (o: number, c: number): [number, number] => (alongX ? [x + o, z + c] : [x + c, z + o]);
  const put = (id: PropId, o: number, c: number, r: number, s: number, dy = 0): void => { const [px, pz] = at(o, c); b.prop(id, px, top + dy, pz, r, s); };
  const m = Math.round((long - 1) / 0.72);
  for (let i = 0; i < m; i++) {
    const o = ((i + 0.5) / m - 0.5) * (long - 0.9), j = i + v;
    for (const k of [-1, 1]) put(BLOOM[(Math.floor(j / 3) + (k > 0 ? 1 : 0)) % 3]!, o + ((j * 7) % 5 - 2) * 0.03, k * 0.55, j * 67 + k * 40, 0.85 + ((j * 3) % 4) * 0.07);
    if (i % 3 === 1) put('fern', o, ((j * 5) % 3 - 1) * 0.1, j * 53, 0.75); else if (i % 3 === 2) put(j % 2 ? 'bush_a' : 'bush_c', o, 0, j * 71, 0.52); else put('shrub_low', o, 0.05, j * 37, 1.1);
    if (i % 4 === 0) put('grass_tuft', o + 0.3, ((j % 2) - 0.5) * 0.5, j * 91, 0.9);
  }
  put(v % 2 ? 'rock_a' : 'rock_b', long * 0.27, 0, v * 40, 0.32, -0.08); put('boulder_c', long * 0.27 - 0.75, 0.25, v * 70, 0.5, -0.04); put('rock_c', -long * 0.34, -0.1, v * 25, 0.27, -0.06);
}

/** Barraca de feira com toldo. */
export function stall(b: LevelBuilder, x: number, z: number, ry90: boolean, tint: number, y = 0): void {
  const S = (dx: number, yy: number, dz: number, sx: number, sy: number, sz: number, mat: 'wood' | 'metalFlat' | 'flat', t: number, solid = false): void => {
    b.box(ry90 ? [x + dz, y + yy, z + dx] : [x + dx, y + yy, z + dz], ry90 ? [sz, sy, sx] : [sx, sy, sz], mat, { tint: t, collider: solid ? 'world' : 'none' });
  };
  S(0, 0.5, 0, 2.6, 1, 1, 'wood', 0xc9b79a, true);
  for (const k of [-1.25, 1.25]) for (const d of [-0.9, 0.9]) S(k, 1.2, d, 0.06, 2.4, 0.06, 'metalFlat', 0x5a5f60);
  for (let i = 0; i < 6; i++) S(-1.17 + i * 0.468, 2.42, 0, 0.46, 0.05, 2.1, 'flat', i % 2 ? 0xd8d2c0 : tint);
  for (let i = 0; i < 3; i++) if (rnd() < 0.7) b.prop(rnd() < 0.5 ? 'plastic_crate_02' : 'cardboard_box_01', x + (ry90 ? 0 : -0.8 + i * 0.8), y + 1, z + (ry90 ? -0.8 + i * 0.8 : 0), rnd(-20, 20) + (ry90 ? 90 : 0));
}

/** Muro com tela por cima. */
export function fence(b: LevelBuilder, x0: number, z0: number, x1: number, z1: number, tint = 0xffffff): void {
  b.wall(x0, z0, x1, z1, 0, 2.4, 'concrete', { tint });
  const alongX = Math.abs(x1 - x0) >= Math.abs(z1 - z0), len = alongX ? Math.abs(x1 - x0) : Math.abs(z1 - z0), n = Math.floor(len / 1.9);
  for (let i = 0; i < n; i++) { const o = (i + 0.5) * (len / n); b.prop('chainlink', alongX ? Math.min(x0, x1) + o : x0, 2.4, alongX ? z0 : Math.min(z0, z1) + o, alongX ? 0 : 90); }
}
