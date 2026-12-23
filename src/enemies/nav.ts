import { NAV_MASK, RAPIER, newHit, type PhysicsWorld } from '../core/physics';
import type { LevelDef, V3 } from '../levels/types';

export const CELL = 0.5;
const AGENT_RADIUS = 0.36;
const MAX_STEP = 0.42;
const DIRS: readonly (readonly [number, number])[] = [[1, 0], [-1, 0], [0, 1], [0, -1], [1, 1], [1, -1], [-1, 1], [-1, -1]];

export interface Point { x: number; y: number; z: number }

/**
 * Grade de navegação em camadas gerada a partir da física: cada célula pode ter vários pisos
 * (passarela sobre corredor). Só entram pontos onde uma pessoa em pé cabe.
 */
export class NavGrid {
  readonly nx: number;
  readonly nz: number;
  private readonly x0: number;
  private readonly z0: number;
  /** Primeiro nó e quantidade por célula. */
  private readonly first: Int32Array;
  private readonly count: Uint8Array;
  readonly px: Float32Array;
  readonly py: Float32Array;
  readonly pz: Float32Array;
  /** 8 vizinhos por nó; -1 = sem ligação. */
  readonly links: Int32Array;
  /** Índice do portão que cobre o nó, ou -1. */
  private readonly gate: Int8Array;
  private readonly gateOpen: boolean[];
  /** Região conectada de cada nó com os portões atuais; -1 = isolado da área jogável. */
  private readonly region: Int32Array;
  private readonly start: V3;
  readonly size: number;
  /** Penalidade de custo perto de obstáculos, para rotas mais naturais. */
  private readonly penalty: Float32Array;
  private isolated: Int32Array | null = null;

  // Memória reaproveitada do A*.
  private readonly g: Float32Array;
  private readonly from: Int32Array;
  private readonly stamp: Uint32Array;
  private readonly closed: Uint32Array;
  private round = 0;
  /** Nós ligados à entrada e afastados de paredes, bons para alguém nascer. */
  readonly open: Int32Array;
  private readonly heap: number[] = [];
  private readonly f: Float32Array;

  constructor(phys: PhysicsWorld, level: LevelDef) {
    const { min, max } = level.bounds;
    this.x0 = min[0]; this.z0 = min[2];
    this.nx = Math.ceil((max[0] - min[0]) / CELL);
    this.nz = Math.ceil((max[2] - min[2]) / CELL);
    this.first = new Int32Array(this.nx * this.nz).fill(-1);
    this.count = new Uint8Array(this.nx * this.nz);
    const xs: number[] = [], ys: number[] = [], zs: number[] = [];
    const hit = newHit();
    const probe = newHit();
    const top = max[1] + 1;
    const bottom = min[1] - 0.5;
    const shape = new RAPIER.Capsule(0.34, AGENT_RADIUS);
    for (let iz = 0; iz < this.nz; iz++) {
      for (let ix = 0; ix < this.nx; ix++) {
        const x = this.x0 + (ix + 0.5) * CELL;
        const z = this.z0 + (iz + 0.5) * CELL;
        const cell = iz * this.nx + ix;
        let y = top;
        for (let guard = 0; guard < 24 && y > bottom; guard++) {
          if (!phys.raycast(x, y, z, 0, -1, 0, y - bottom, NAV_MASK, hit, false)) break;
          y -= hit.dist;
          // Ao sair de um sólido por baixo a normal também vem para cima: só é piso se o ponto logo acima estiver fora dele.
          const ny = hit.ny;
          const under = phys.raycast(x, y + 0.012, z, 0, -1, 0, 0.006, NAV_MASK, probe);
          if (ny > 0.72 && !under && phys.clear(x, y + 0.02, z, x, y + 0.5, z, NAV_MASK) && phys.capsuleFree(x, y + 1.07, z, shape, NAV_MASK)) {
            if (this.count[cell] === 0) this.first[cell] = xs.length;
            this.count[cell]!++;
            xs.push(x); ys.push(y); zs.push(z);
          }
          y -= 0.02;
        }
      }
    }
    const n = xs.length;
    this.size = n;
    this.px = Float32Array.from(xs); this.py = Float32Array.from(ys); this.pz = Float32Array.from(zs);
    this.links = new Int32Array(n * 8).fill(-1);
    this.gate = new Int8Array(n).fill(-1);
    this.penalty = new Float32Array(n);
    this.g = new Float32Array(n); this.f = new Float32Array(n);
    this.from = new Int32Array(n); this.stamp = new Uint32Array(n); this.closed = new Uint32Array(n);
    this.gateOpen = level.gates.map(() => true);
    this.region = new Int32Array(n);
    this.start = level.start.p;
    for (let i = 0; i < n; i++) {
      for (let d = 0; d < 4; d++) this.links[i * 8 + d] = this.step(i, DIRS[d]![0], DIRS[d]![1]);
      level.gates.forEach((g, gi) => {
        const m = AGENT_RADIUS;
        if (Math.abs(xs[i]! - g.p[0]) < g.s[0] / 2 + m && Math.abs(zs[i]! - g.p[2]) < g.s[2] / 2 + m && ys[i]! < g.p[1] + g.s[1] / 2 && ys[i]! + 1.7 > g.p[1] - g.s[1] / 2) this.gate[i] = gi;
      });
    }
    // Diagonais só quando os dois lados ortogonais também passam.
    for (let i = 0; i < n; i++) {
      for (let d = 4; d < 8; d++) {
        const [dx, dz] = DIRS[d]!;
        const a = this.links[i * 8 + (dx > 0 ? 0 : 1)]!;
        const c = this.links[i * 8 + (dz > 0 ? 2 : 3)]!;
        if (a < 0 || c < 0) continue;
        const t = this.links[a * 8 + (dz > 0 ? 2 : 3)]!;
        if (t >= 0 && t === this.links[c * 8 + (dx > 0 ? 0 : 1)]) this.links[i * 8 + d] = t;
      }
      let open = 0;
      for (let d = 0; d < 4; d++) if (this.links[i * 8 + d]! >= 0) open++;
      this.penalty[i] = open < 4 ? 0.7 : 0;
    }
    // Topos de caixas e telhados ficam fora: só vale o que se liga à entrada com tudo aberto.
    this.label();
    const s = this.nearest(...this.start, 2.5);
    const main = s >= 0 ? this.region[s]! : -1;
    for (let i = 0; i < n; i++) if (this.region[i] !== main) this.links.fill(-1, i * 8, i * 8 + 8);
    this.isolated = this.region.map((r) => (r === main ? 0 : 1));
    this.open = Int32Array.from({ length: n }, (_, i) => i).filter((i) => this.region[i] === main && this.penalty[i] === 0);
    this.gateOpen.fill(false);
    this.label();
  }

  private step(i: number, dx: number, dz: number): number {
    const ix = Math.floor((this.px[i]! - this.x0) / CELL) + dx;
    const iz = Math.floor((this.pz[i]! - this.z0) / CELL) + dz;
    if (ix < 0 || iz < 0 || ix >= this.nx || iz >= this.nz) return -1;
    const cell = iz * this.nx + ix;
    const f = this.first[cell]!;
    for (let k = 0; k < this.count[cell]!; k++) if (Math.abs(this.py[f + k]! - this.py[i]!) <= MAX_STEP) return f + k;
    return -1;
  }

  openGate(i: number): void { this.gateOpen[i] = true; this.label(); }

  /** Numera as regiões conectadas para recusar rotas impossíveis sem varrer o mapa. */
  private label(): void {
    const { region, links } = this;
    region.fill(-1);
    const stack: number[] = [];
    let id = 0;
    for (let s = 0; s < this.size; s++) {
      if (region[s] !== -1 || this.blocked(s) || this.isolated?.[s]) continue;
      region[s] = id;
      stack.push(s);
      while (stack.length) {
        const c = stack.pop()!;
        for (let d = 0; d < 4; d++) {
          const m = links[c * 8 + d]!;
          if (m >= 0 && region[m] === -1 && !this.blocked(m)) { region[m] = id; stack.push(m); }
        }
      }
      id++;
    }
  }
  private blocked(n: number): boolean { const g = this.gate[n]!; return g >= 0 && !this.gateOpen[g]; }

  /** Nó mais próximo, ou -1. */
  nearest(x: number, y: number, z: number, radius = 1.5, maxDy = 1.2): number {
    const cx = Math.floor((x - this.x0) / CELL);
    const cz = Math.floor((z - this.z0) / CELL);
    const r = Math.ceil(radius / CELL);
    let best = -1;
    let bestD = Infinity;
    for (let iz = Math.max(0, cz - r); iz <= Math.min(this.nz - 1, cz + r); iz++) {
      for (let ix = Math.max(0, cx - r); ix <= Math.min(this.nx - 1, cx + r); ix++) {
        const cell = iz * this.nx + ix;
        const f = this.first[cell]!;
        for (let k = 0; k < this.count[cell]!; k++) {
          const i = f + k;
          const dy = Math.abs(this.py[i]! - y);
          if (dy > maxDy || this.blocked(i) || this.isolated?.[i]) continue;
          const d = (this.px[i]! - x) ** 2 + (this.pz[i]! - z) ** 2 + dy * dy * 4;
          if (d < bestD) { bestD = d; best = i; }
        }
      }
    }
    return best;
  }

  /** Caminho simplificado. Vazio quando não há rota. `avoid` soma custo perto de um caminho anterior. */
  findPath(from: Point, to: Point, avoid?: Pick<ReadonlySet<number>, 'has'>): Point[] {
    const a = this.nearest(from.x, from.y, from.z, 2);
    const b = this.nearest(to.x, to.y, to.z, 2.5);
    if (a < 0 || b < 0) return [];
    const nodes = this.search(a, b, avoid);
    return nodes.length ? this.smooth(nodes, from) : [];
  }

  /** A* bruto: lista de nós, ou vazia. */
  search(a: number, b: number, avoid?: Pick<ReadonlySet<number>, 'has'>): number[] {
    const { g, f, from, stamp, closed, heap, links } = this;
    if (this.region[a] !== this.region[b]) return [];
    const round = ++this.round;
    heap.length = 0;
    const tx = this.px[b]!, tz = this.pz[b]!, ty = this.py[b]!;
    const h = (i: number): number => {
      const dx = Math.abs(this.px[i]! - tx), dz = Math.abs(this.pz[i]! - tz);
      return Math.max(dx, dz) + 0.414 * Math.min(dx, dz) + Math.abs(this.py[i]! - ty) * 0.3;
    };
    g[a] = 0; f[a] = h(a); from[a] = -1; stamp[a] = round;
    this.push(a);
    while (heap.length) {
      const cur = this.pop();
      if (cur === b) {
        const out: number[] = [];
        for (let n = b; n >= 0; n = from[n]!) out.push(n);
        return out.reverse();
      }
      if (closed[cur] === round) continue;
      closed[cur] = round;
      for (let d = 0; d < 8; d++) {
        const n = links[cur * 8 + d]!;
        if (n < 0 || closed[n] === round || this.blocked(n)) continue;
        const cost = g[cur]! + (d < 4 ? CELL : CELL * 1.414) * (1 + this.penalty[n]!) + (avoid?.has(n) ? 6 : 0);
        if (stamp[n] !== round || cost < g[n]!) {
          stamp[n] = round; g[n] = cost; f[n] = cost + h(n); from[n] = cur;
          this.push(n);
        }
      }
    }
    return [];
  }

  private push(n: number): void {
    const { heap, f } = this;
    let i = heap.push(n) - 1;
    while (i > 0) {
      const p = (i - 1) >> 1;
      if (f[heap[p]!]! <= f[n]!) break;
      heap[i] = heap[p]!;
      i = p;
    }
    heap[i] = n;
  }

  private pop(): number {
    const { heap, f } = this;
    const top = heap[0]!;
    const last = heap.pop()!;
    if (heap.length) {
      let i = 0;
      for (;;) {
        let c = i * 2 + 1;
        if (c >= heap.length) break;
        if (c + 1 < heap.length && f[heap[c + 1]!]! < f[heap[c]!]!) c++;
        if (f[heap[c]!]! >= f[last]!) break;
        heap[i] = heap[c]!;
        i = c;
      }
      heap[i] = last;
    }
    return top;
  }

  /** Anda em linha reta de nó em nó; falso se algum trecho não é caminhável. */
  lineWalk(a: number, bx: number, bz: number, ox = 0, oz = 0): number {
    let cur = a;
    const ax = this.px[a]! + ox, az = this.pz[a]! + oz;
    bx += ox; bz += oz;
    const len = Math.hypot(bx - ax, bz - az);
    const steps = Math.ceil(len / 0.2);
    let cx = Math.floor((ax - this.x0) / CELL), cz = Math.floor((az - this.z0) / CELL);
    for (let s = 1; s <= steps; s++) {
      const x = ax + ((bx - ax) * s) / steps, z = az + ((bz - az) * s) / steps;
      const ix = Math.floor((x - this.x0) / CELL), iz = Math.floor((z - this.z0) / CELL);
      if (ix === cx && iz === cz) continue;
      const dx = ix - cx, dz = iz - cz;
      let d = -1;
      for (let k = 0; k < 8; k++) if (DIRS[k]![0] === dx && DIRS[k]![1] === dz) d = k;
      const n = d < 0 ? -1 : this.links[cur * 8 + d]!;
      if (n < 0 || this.blocked(n)) return -1;
      cur = n; cx = ix; cz = iz;
    }
    return cur;
  }

  /** Se dá para ir em linha reta de um ponto a outro, com folga para o corpo. */
  free(from: Point, to: Point): boolean {
    const a = this.nearest(from.x, from.y, from.z, 0.5, 0.6), b = this.nearest(to.x, to.y, to.z, 0.5, 0.6);
    return a >= 0 && b >= 0 && this.straight(a, b);
  }

  /** Se o ponto cai em piso caminhável. */
  walkable(x: number, y: number, z: number): boolean {
    const n = this.nearest(x, y, z, 0.5, 0.6);
    return n >= 0 && Math.max(Math.abs(this.px[n]! - x), Math.abs(this.pz[n]! - z)) <= 0.26;
  }

  /** Reta livre com folga lateral, para o corpo não raspar em quinas. */
  private straight(a: number, b: number): boolean {
    const bx = this.px[b]!, bz = this.pz[b]!;
    if (this.lineWalk(a, bx, bz) !== b) return false;
    const dx = bx - this.px[a]!, dz = bz - this.pz[a]!;
    const k = 0.21 / (Math.hypot(dx, dz) || 1);
    return this.lineWalk(a, bx, bz, -dz * k, dx * k) >= 0 && this.lineWalk(a, bx, bz, dz * k, -dx * k) >= 0;
  }

  private smooth(nodes: number[], from: Point): Point[] {
    const out: Point[] = [{ x: from.x, y: from.y, z: from.z }];
    // Quem está fora da célula de partida volta a ela antes, para não cortar quina.
    const s = nodes[0]!;
    if (Math.max(Math.abs(this.px[s]! - from.x), Math.abs(this.pz[s]! - from.z)) > CELL / 2 + 0.01) out.push({ x: this.px[s]!, y: this.py[s]!, z: this.pz[s]! });
    let i = 0;
    while (i < nodes.length - 1) {
      let j = Math.min(nodes.length - 1, i + 40);
      while (j > i + 1 && !this.straight(nodes[i]!, nodes[j]!)) j--;
      const n = nodes[j]!;
      out.push({ x: this.px[n]!, y: this.py[n]!, z: this.pz[n]! });
      i = j;
    }
    return out;
  }

  point(n: number): V3 { return [this.px[n]!, this.py[n]!, this.pz[n]!]; }
}
