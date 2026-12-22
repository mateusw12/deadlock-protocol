import type { MaterialId } from '../data/materials';
import type { PropId } from '../data/props';
import type { EnemyKind } from '../data/enemies';
import type { DoorStyle, EnemySpawn, FixtureDefs, LevelDef, LevelLight, LightShaft, PickupDef, PropInstance, Solid, V3 } from './types';

export type SolidOpts = Partial<Omit<Solid, 'p' | 's' | 'mat'>>;
/** Abertura numa parede: `a`..`b` ao longo dela, de `y0` a `y1` acima da base. */
export interface Gap {
  a: number; b: number; y0?: number; y1?: number;
  /** Vão de gente ganha porta e vão com peitoril ganha vidro, sozinhos; `bare` deixa aberto. */
  bare?: boolean;
  /** Portão de enrolar, já fechado ou levantado. */
  shutter?: 'closed' | 'open';
  /** Porta que começa aberta. */
  ajar?: boolean;
  /** Acabamento da porta; sem ele, segue a parede. */
  door?: DoorStyle;
}
const DOOR_STYLE: Partial<Record<MaterialId, DoorStyle>> = { plaster: 'office', plasterBlue: 'office', plasterClean: 'office', brickPale: 'wood', labSteel: 'lab', labWall: 'lab' };
export type Dir = '+x' | '-x' | '+z' | '-z';

const DEG = Math.PI / 180;

export class LevelBuilder {
  solids: Solid[] = [];
  props: PropInstance[] = [];
  lights: LevelLight[] = [];
  shafts: LightShaft[] = [];
  spawns: EnemySpawn[] = [];
  pickups: PickupDef[] = [];
  fixtures: FixtureDefs = { doors: [], panes: [], vehicles: [], belts: [] };
  private doorways = 0;

  box(p: V3, s: V3, mat: MaterialId, o: SolidOpts = {}): this {
    if (mat === 'glass' && o.shape !== 'cyl') return this.glazing(p, s, o.ry ?? 0);
    this.solids.push({
      shape: 'box', p, s, ry: 0, rx: 0, rz: 0, mat, tint: 0xffffff, collider: 'world', visible: true, unlit: false, castShadow: true, ...o,
    });
    return this;
  }

  /** Caixa por cantos opostos. */
  block(x0: number, y0: number, z0: number, x1: number, y1: number, z1: number, mat: MaterialId, o: SolidOpts = {}): this {
    return this.box([(x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2], [Math.abs(x1 - x0), Math.abs(y1 - y0), Math.abs(z1 - z0)], mat, o);
  }

  cyl(p: V3, d: number, h: number, mat: MaterialId, o: SolidOpts = {}): this {
    return this.box(p, [d, h, d], mat, { shape: 'cyl', ...o });
  }

  /** Detalhe decorativo, sem colisão. */
  deco(p: V3, s: V3, mat: MaterialId, o: SolidOpts = {}): this {
    return this.box(p, s, mat, { collider: 'none', ...o });
  }

  /** Só colisão, invisível. */
  clip(x0: number, y0: number, z0: number, x1: number, y1: number, z1: number, collider: 'world' | 'clip' = 'clip'): this {
    return this.block(x0, y0, z0, x1, y1, z1, 'flat', { visible: false, unlit: true, collider });
  }

  floor(x0: number, z0: number, x1: number, z1: number, mat: MaterialId, y = 0, thick = 0.3, o: SolidOpts = {}): this {
    return this.block(x0, y - thick, z0, x1, y, z1, mat, o);
  }

  /** Parede reta (alinhada a X ou Z) com aberturas. */
  wall(x0: number, z0: number, x1: number, z1: number, y: number, h: number, mat: MaterialId, o: SolidOpts & { t?: number; gaps?: Gap[] } = {}): this {
    const { t = 0.3, gaps = [], ...opts } = o;
    const alongX = Math.abs(x1 - x0) >= Math.abs(z1 - z0);
    const len = alongX ? Math.abs(x1 - x0) : Math.abs(z1 - z0);
    const start = alongX ? Math.min(x0, x1) : Math.min(z0, z1);
    const seg = (a: number, b: number, ya: number, yb: number): void => {
      if (b - a < 0.01 || yb - ya < 0.01) return;
      if (alongX) this.block(start + a, y + ya, z0 - t / 2, start + b, y + yb, z0 + t / 2, mat, opts);
      else this.block(x0 - t / 2, y + ya, start + a, x0 + t / 2, y + yb, start + b, mat, opts);
    };
    let cursor = 0;
    for (const g of [...gaps].sort((p, q) => p.a - q.a)) {
      seg(cursor, g.a, 0, h);
      seg(g.a, g.b, 0, g.y0 ?? 0);
      seg(g.a, g.b, g.y1 ?? h, h);
      cursor = g.b;
      if (!g.bare) this.opening(g, alongX, start, alongX ? z0 : x0, y, t, mat);
    }
    seg(cursor, len, 0, h);
    return this;
  }

  /** Vidro: chapa fina vira painéis de até 1,7 m; caixa vira quatro lados. */
  private glazing(p: V3, s: V3, ry: number): this {
    const [w, h, d] = s, side = (dx: number, dz: number, len: number, a: number): void => {
      const n = Math.max(1, Math.round(len / 1.5)), c = Math.cos(a), k = Math.sin(a);
      for (let i = 0; i < n; i++) { const o = ((i + 0.5) / n - 0.5) * len; this.fixtures.panes.push({ p: [p[0] + dx + c * o, p[1], p[2] + dz - k * o], s: [len / n, h, 0.02], ry: a }); }
    };
    if (d < 0.1) side(0, 0, w, ry); else if (w < 0.1) side(0, 0, d, ry + Math.PI / 2);
    else for (const k of [-1, 1]) { side(0, (k * d) / 2, w, 0); side((k * w) / 2, 0, d, Math.PI / 2); }
    return this;
  }

  /** Porta, portão de enrolar ou janela, com a moldura, conforme o tamanho do vão. */
  private opening(g: Gap, alongX: boolean, start: number, line: number, y: number, t: number, mat: MaterialId): void {
    const y0 = g.y0 ?? 0, y1 = g.y1 ?? 0, W = g.b - g.a, H = y1 - y0, mid = start + (g.a + g.b) / 2;
    const at = (o: number, yy: number, d = 0): V3 => (alongX ? [mid + o, y + yy, line + d] : [line + d, y + yy, mid - o]);
    const trim = (o: number, yy: number, w: number, h: number, th: number, tint: number, d = 0): void => { this.deco(at(o, yy, d), alongX ? [w, h, th] : [th, h, w], 'metalFlat', { tint, unlit: true }); };
    const ry = alongX ? 0 : Math.PI / 2, style = g.door ?? DOOR_STYLE[mat] ?? 'steel', group = this.doorways;
    if (g.shutter) {
      this.doorways++;
      this.fixtures.doors.push({ kind: 'lift', style: 'steel', p: at(0, 0), ry, w: W, h: H, group, hand: 1, open: g.shutter === 'open' });
      // Guias laterais, caixa do rolo e botoeira dos dois lados.
      for (const k of [-1, 1]) {
        trim(k * (W / 2 - 0.05), H / 2, 0.1, H, 0.2, 0x4a5052); trim(k * (W / 2 + 0.05), H / 2, 0.14, H, t + 0.05, 0xc79a22);
        const f = k * (t / 2 + 0.05); trim(W / 2 + 0.42, 1.3, 0.2, 0.34, 0.1, 0xc4c6bd, f);
        for (const [dy, c] of [[0.08, 0x2f9a4a], [-0.05, 0xc02818]] as const) trim(W / 2 + 0.42, 1.3 + dy, 0.07, 0.07, 0.13, c, f);
      }
      trim(0, H - 0.17, W, 0.36, t + 0.12, 0x5d6466);
      return;
    }
    if (y0 === 0 && y1 >= 2 && y1 <= 2.65 && W >= 0.9 && W <= 2.45) {
      this.doorways++;
      const J = 0.06, tint = { steel: 0x59626a, office: 0xb8b4a8, lab: 0xaab4b8, wood: 0x6b4a30 }[style], clear = W - J * 2, leaves = clear > 1.35 ? 2 : 1;
      for (const k of [-1, 1]) trim(k * (W / 2 - J / 2), y1 / 2, J, y1, t + 0.05, tint);
      trim(0, y1 - J / 2, clear, J, t + 0.05, tint);
      for (let i = 0; i < leaves; i++) {
        const right = i === 1;
        this.fixtures.doors.push({ kind: 'swing', style, p: at((right ? 1 : -1) * (clear / 2), 0), ry: ry + (right ? Math.PI : 0), w: clear / leaves - 0.006, h: y1 - J - 0.01, group, hand: right ? -1 : 1, open: g.ajar ?? false });
      }
      return;
    }
    if (y0 < 0.6 || y0 > 1.5 || y1 > 3.5) return;
    const F = 0.06, n = Math.max(1, Math.round(W / 1.5)), tint = style === 'wood' ? 0x5f4630 : style === 'steel' ? 0x4a5254 : 0xb4b9b8;
    for (const yy of [y0 + F / 2, y1 - F / 2]) trim(0, yy, W, F, 0.1, tint);
    for (let i = 0; i <= n; i++) trim((i / n - 0.5) * (W - F), (y0 + y1) / 2, F, H - F * 2, i % n ? 0.07 : 0.1, tint);
    this.glazing(at(0, (y0 + y1) / 2), alongX ? [W, H - F, 0.02] : [0.02, H - F, W], 0);
  }

  /** Quatro paredes em volta de um retângulo. */
  room(x0: number, z0: number, x1: number, z1: number, y: number, h: number, mat: MaterialId, gaps: { n?: Gap[]; s?: Gap[]; w?: Gap[]; e?: Gap[] } = {}, o: SolidOpts & { t?: number } = {}): this {
    const t = o.t ?? 0.3;
    this.wall(x0 - t / 2, z0, x1 + t / 2, z0, y, h, mat, { ...o, gaps: gaps.n?.map((g) => ({ ...g, a: g.a + t / 2, b: g.b + t / 2 })) });
    this.wall(x0 - t / 2, z1, x1 + t / 2, z1, y, h, mat, { ...o, gaps: gaps.s?.map((g) => ({ ...g, a: g.a + t / 2, b: g.b + t / 2 })) });
    this.wall(x0, z0 + t / 2, x0, z1 - t / 2, y, h, mat, { ...o, gaps: gaps.w?.map((g) => ({ ...g, a: g.a - t / 2, b: g.b - t / 2 })) });
    this.wall(x1, z0 + t / 2, x1, z1 - t / 2, y, h, mat, { ...o, gaps: gaps.e?.map((g) => ({ ...g, a: g.a - t / 2, b: g.b - t / 2 })) });
    return this;
  }

  /** Escada: (x,z) é o centro da base do primeiro degrau; sobe na direção `dir`. */
  stairs(x: number, z: number, dir: Dir, width: number, y0: number, y1: number, run: number, mat: MaterialId, o: { rail?: boolean; solid?: boolean; tint?: number } = {}): this {
    const n = Math.max(2, Math.round((y1 - y0) / 0.19));
    const dy = (y1 - y0) / n;
    const dz = run / n;
    const [ux, uz] = dir === '+x' ? [1, 0] : dir === '-x' ? [-1, 0] : dir === '+z' ? [0, 1] : [0, -1];
    const alongX = ux !== 0;
    for (let i = 0; i < n; i++) {
      const d = (i + 0.5) * dz;
      const top = y0 + (i + 1) * dy;
      const h = o.solid ? top - y0 : 0.07;
      this.deco([x + ux * d, top - h / 2, z + uz * d], alongX ? [dz + 0.02, h, width] : [width, h, dz + 0.02], mat, { tint: o.tint ?? 0xffffff });
    }
    // Rampa de colisão contínua sob os degraus: o topo passa pelas quinas.
    const ang = Math.atan2(y1 - y0, run);
    const len = Math.hypot(run, y1 - y0) + 0.12;
    const th = 0.16;
    const cx = x + (ux * run) / 2;
    const cz = z + (uz * run) / 2;
    const cy = (y0 + y1) / 2 - (th / 2) / Math.cos(ang);
    const ry = dir === '-z' ? 0 : dir === '+z' ? Math.PI : dir === '-x' ? Math.PI / 2 : -Math.PI / 2;
    this.box([cx, cy, cz], [width, th, len], 'flat', { rx: ang, ry, visible: false, unlit: true });
    if (o.rail) {
      for (const side of [-1, 1]) {
        const ox = alongX ? 0 : (side * (width - 0.06)) / 2;
        const oz = alongX ? (side * (width - 0.06)) / 2 : 0;
        this.deco([cx + ox, (y0 + y1) / 2 + 0.95, cz + oz], [0.05, 0.05, len], 'metalFlat', { rx: ang, ry, tint: 0x4a4d4c, unlit: true });
        for (let i = 0; i <= 4; i++) {
          const f = i / 4;
          this.deco([x + ux * run * f + ox, y0 + (y1 - y0) * f + 0.47, z + uz * run * f + oz], [0.04, 0.95, 0.04], 'metalFlat', { tint: 0x4a4d4c, unlit: true });
        }
        const w = 0.06;
        if (alongX) this.clip(Math.min(x, x + ux * run), y0, z + oz - w / 2, Math.max(x, x + ux * run), y1 + 1, z + oz + w / 2);
        else this.clip(x + ox - w / 2, y0, Math.min(z, z + uz * run), x + ox + w / 2, y1 + 1, Math.max(z, z + uz * run));
      }
    }
    return this;
  }

  /** Guarda-corpo reto com colisão só de movimento. */
  rail(x0: number, z0: number, x1: number, z1: number, y: number, tint = 0x4a4d4c): this {
    const alongX = Math.abs(x1 - x0) >= Math.abs(z1 - z0);
    const len = Math.hypot(x1 - x0, z1 - z0);
    const cx = (x0 + x1) / 2;
    const cz = (z0 + z1) / 2;
    for (const h of [1.05, 0.55]) this.deco([cx, y + h, cz], alongX ? [len, 0.05, 0.05] : [0.05, 0.05, len], 'metalFlat', { tint, unlit: true });
    const n = Math.max(1, Math.round(len / 1.6));
    for (let i = 0; i <= n; i++) {
      this.deco([x0 + ((x1 - x0) * i) / n, y + 0.52, z0 + ((z1 - z0) * i) / n], [0.05, 1.05, 0.05], 'metalFlat', { tint, unlit: true });
    }
    return alongX
      ? this.clip(Math.min(x0, x1), y, cz - 0.04, Math.max(x0, x1), y + 1.15, cz + 0.04)
      : this.clip(cx - 0.04, y, Math.min(z0, z1), cx + 0.04, y + 1.15, Math.max(z0, z1));
  }

  /** Caixote grande de madeira com travessas. */
  crate(x: number, y: number, z: number, s = 1.2, ry = 0, h = s): this {
    const fw = 0.1 * s;
    this.box([x, y + h / 2, z], [s * 0.96, h * 0.96, s * 0.96], 'crateWood', { ry });
    const c = Math.cos(ry);
    const n = Math.sin(ry);
    const at = (dx: number, dy: number, dz: number, sx: number, sy: number, sz: number): void => {
      this.deco([x + dx * c + dz * n, y + dy, z - dx * n + dz * c], [sx, sy, sz], 'crateFrame', { ry });
    };
    const e = s / 2 - fw / 2;
    for (const sx of [-1, 1]) for (const sz of [-1, 1]) at(sx * e, h / 2, sz * e, fw, h, fw);
    for (const yy of [fw / 2, h - fw / 2]) {
      for (const k of [-1, 1]) {
        at(0, yy, k * e, s - fw * 2, fw, fw);
        at(k * e, yy, 0, fw, fw, s - fw * 2);
      }
    }
    return this;
  }

  /** Contêiner marítimo de 6 m (comprimento em X quando ry=0). `open` deixa atravessar por dentro. */
  container(x: number, y: number, z: number, tint: number, o: { alongZ?: boolean; open?: boolean; len?: number } = {}): this {
    const L = o.len ?? 6.06;
    const W = 2.44;
    const H = 2.59;
    const ax = o.alongZ ?? false;
    const part = (lx: number, ly: number, lz: number, sx: number, sy: number, sz: number, mat: MaterialId, opt: SolidOpts = {}): void => {
      this.box(ax ? [x + lz, y + ly, z + lx] : [x + lx, y + ly, z + lz], ax ? [sz, sy, sx] : [sx, sy, sz], mat, { tint, ...opt });
    };
    if (o.open) {
      for (const k of [-1, 1]) part(0, H / 2, k * (W / 2 - 0.04), L, H, 0.08, 'container');
      part(0, H - 0.04, 0, L, 0.08, W, 'container');
      part(0, 0.05, 0, L, 0.1, W - 0.1, 'wood', { tint: 0xffffff });
    } else {
      part(0, H / 2, 0, L - 0.1, H - 0.1, W - 0.1, 'container');
      // Marca e código pintados: variam com a posição, sem sorteio.
      const v = Math.abs(Math.round(x * 7 + z * 13 + y * 5));
      const ink = [0xdcdad0, 0xd8c9a0, 0x23282a][v % 3]!;
      for (const k of [-1, 1]) {
        const w = k * (W / 2 - 0.045), m = ax ? -k : k;
        part(m * -1.9, H - 0.42, w, 0.95, 0.12, 0.012, 'flat', { collider: 'none', tint: 0xdcdad0 }); part(m * -2.05, H - 0.6, w, 0.6, 0.07, 0.012, 'flat', { collider: 'none', tint: 0xdcdad0 });
        if (v % 3 === 0) {
          // Letreiro em estêncil: hastes e travessas formam as letras H L T.
          const g = (lx: number, ly: number, sx: number, sy: number): void => part(m * (0.6 + lx), H * 0.56 + ly, w, sx, sy, 0.012, 'flat', { collider: 'none', tint: ink });
          g(-0.85, 0, 0.13, 0.7); g(-0.47, 0, 0.13, 0.7); g(-0.66, 0, 0.26, 0.13); g(-0.13, 0, 0.13, 0.7); g(0.08, -0.285, 0.3, 0.13); g(0.62, 0.09, 0.13, 0.26); g(0.62, -0.22, 0.13, 0.26); g(0.62, 0.285, 0.36, 0.13);
        } else if (v % 3 === 1) part(0, H * 0.3, w, L - 0.5, 0.16, 0.012, 'flat', { collider: 'none', tint: ink });
      }
      for (const k of [-1, 1]) {
        // Portas: barras de travamento.
        for (const bz of [-0.75, -0.3, 0.3, 0.75]) part((k * (L - 0.04)) / 2, H / 2, bz, 0.05, H - 0.4, 0.05, 'metalFlat', { collider: 'none', tint: 0x5d605f, unlit: true });
        for (const bz of [-0.52, 0.52]) part((k * (L - 0.02)) / 2, H * 0.42, bz, 0.05, 0.05, 0.42, 'metalFlat', { collider: 'none', tint: 0x55595a, unlit: true });
        part((k * (L - 0.05)) / 2, H / 2, 0, 0.05, H - 0.3, 0.04, 'flat', { collider: 'none', tint: 0x15181a, unlit: true });
      }
    }
    const e = 0.14;
    for (const kx of [-1, 1]) {
      for (const kz of [-1, 1]) part((kx * (L - e)) / 2, H / 2, (kz * (W - e)) / 2, e, H, e, 'paintedSteel', { collider: 'none' });
      for (const ky of [e / 2, H - e / 2]) if (!(o.open && ky < 1)) part((kx * (L - e)) / 2, ky, 0, e, e, W - e * 2, 'paintedSteel', { collider: 'none' });
    }
    for (const kz of [-1, 1]) for (const ky of [e / 2, H - e / 2]) part(0, ky, (kz * (W - e)) / 2, L - e * 2, e, e, 'paintedSteel', { collider: 'none' });
    return this;
  }

  /** Cano horizontal ou vertical. */
  pipe(p0: V3, p1: V3, d: number, tint = 0x7c807c, mat: MaterialId = 'paintedSteel'): this {
    const dx = p1[0] - p0[0];
    const dy = p1[1] - p0[1];
    const dz = p1[2] - p0[2];
    const len = Math.hypot(dx, dy, dz);
    const c: V3 = [(p0[0] + p1[0]) / 2, (p0[1] + p1[1]) / 2, (p0[2] + p1[2]) / 2];
    const rz = Math.abs(dx) > Math.max(Math.abs(dy), Math.abs(dz)) ? Math.PI / 2 : 0;
    const rx = Math.abs(dz) > Math.max(Math.abs(dy), Math.abs(dx)) ? Math.PI / 2 : 0;
    return this.cyl(c, d, len, mat, { collider: 'none', tint, rx, rz });
  }

  prop(id: PropId, x: number, y: number, z: number, ryDeg = 0, scale = 1): this {
    if (id === 'covered_car' || id === 'truck_cab' || id === 'trailer' || id === 'trailer_short') this.fixtures.vehicles.push({ prop: this.props.length, tow: null });
    this.props.push({ id, p: [x, y, z], ry: ryDeg * DEG, scale });
    return this;
  }

  light(p: V3, color: number, intensity: number, o: Partial<LevelLight> = {}): this {
    this.lights.push({ kind: 'point', p, dir: [0, -1, 0], color, intensity, range: 14, angle: 50, realtime: false, flicker: false, ...o });
    return this;
  }

  /** Luminária industrial pendente: prop + spot pré-calculado. */
  hangingLamp(x: number, ceiling: number, z: number, color = 0xffd9a0, intensity = 160, o: Partial<LevelLight> = {}): this {
    this.prop('hanging_industrial_lamp', x, ceiling - 1.36, z);
    this.light([x, ceiling - 0.95, z], color, intensity * 0.06); // luz que escapa para o teto
    return this.light([x, ceiling - 1.45, z], color, intensity, { kind: 'spot', angle: 68, range: 18, ...o });
  }

  /** Calha fluorescente no teto. */
  tube(x: number, y: number, z: number, alongX: boolean, color = 0xdcecff, intensity = 26, len = 1.8, o: Partial<LevelLight> = {}): this {
    this.deco([x, y - 0.04, z], alongX ? [len + 0.1, 0.08, 0.26] : [0.26, 0.08, len + 0.1], 'flat', { tint: 0xb9bdbd, unlit: true });
    const mat: MaterialId = color === 0xff3420 ? 'glowRed' : 'glowWhite';
    for (const k of [-0.06, 0.06]) this.deco([x + (alongX ? 0 : k), y - 0.1, z + (alongX ? k : 0)], alongX ? [len, 0.04, 0.04] : [0.04, 0.04, len], mat, { unlit: true, castShadow: false, tint: color === 0xff3420 ? 0xffffff : color });
    return this.light([x, y - 0.22, z], color, intensity, o);
  }

  shaft(p: V3, dir: V3, length: number, w0: number, w1: number, color = 0xffe2b0, opacity = 0.1): this {
    this.shafts.push({ p, dir, length, w0, w1, color, opacity });
    return this;
  }

  enemy(kind: EnemyKind, group: string, x: number, y: number, z: number, yawDeg: number, patrol: [number, number][] = [], alerted = false): this {
    this.spawns.push({ kind, group, p: [x, y, z], yaw: yawDeg * DEG, patrol: patrol.map(([px, pz]) => [px, y, pz] as const), alerted });
    return this;
  }

  pickup(kind: PickupDef['kind'], x: number, y: number, z: number): this {
    this.pickups.push({ kind, p: [x, y, z] });
    return this;
  }

  build(def: Omit<LevelDef, 'solids' | 'props' | 'lights' | 'shafts' | 'spawns' | 'pickups' | 'fixtures'>): LevelDef {
    return { ...def, solids: this.solids, props: this.props, lights: this.lights, shafts: this.shafts, spawns: this.spawns, pickups: this.pickups, fixtures: this.fixtures };
  }
}
