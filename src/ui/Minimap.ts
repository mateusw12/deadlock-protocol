import type { Simulation } from '../core/Simulation';
import type { LevelDef } from '../levels/types';
import { SQUADS } from '../match/squads';
import { h } from './dom';
import { Hud } from './Hud';

const SCALE = 5;
const SIZE = 168;

/** Planta gerada a partir das paredes da fase, girando com o jogador. */
export class Minimap {
  readonly el: HTMLCanvasElement;
  private readonly ctx: CanvasRenderingContext2D;
  private readonly plan: HTMLCanvasElement;
  private since = 1;

  constructor(private readonly level: LevelDef) {
    const dpr = Math.min(2, window.devicePixelRatio || 1);
    this.el = h('canvas', { class: 'minimap', width: SIZE * dpr, height: SIZE * dpr, 'aria-hidden': 'true' });
    this.ctx = this.el.getContext('2d')!;
    this.ctx.scale(dpr, dpr);
    const { min, max } = level.bounds;
    this.plan = document.createElement('canvas');
    this.plan.width = Math.ceil((max[0] - min[0]) * SCALE);
    this.plan.height = Math.ceil((max[2] - min[2]) * SCALE);
    const c = this.plan.getContext('2d')!;
    c.scale(SCALE, SCALE);
    c.translate(-min[0], -min[2]);
    for (const pass of [0, 1]) for (const s of level.solids) {
      if (s.collider !== 'world' || !s.visible) continue;
      const top = s.p[1] + s.s[1] / 2, low = s.p[1] - s.s[1] / 2;
      const floor = s.s[1] <= 0.6 && s.s[0] * s.s[2] > 12;
      if (pass === 0 ? !floor || top > 2 : floor || top < 0.9 || low > 2.4) continue;
      c.save();
      c.translate(s.p[0], s.p[2]);
      c.rotate(-s.ry);
      c.fillStyle = pass === 0 ? 'rgba(143,208,200,.13)' : top > 2 ? 'rgba(214,232,222,.85)' : 'rgba(214,232,222,.4)';
      c.fillRect(-s.s[0] / 2, -s.s[2] / 2, s.s[0], s.s[2]);
      c.restore();
    }
  }

  update(dt: number, sim: Simulation): void {
    this.since += dt;
    if (this.since < 0.05 || this.el.hidden) return;
    this.since = 0;
    const c = this.ctx, p = sim.bomb?.watching ?? sim.player, m = this.level.bounds.min;
    const zoom = 0.78;
    c.clearRect(0, 0, SIZE, SIZE);
    c.save();
    c.beginPath(); c.arc(SIZE / 2, SIZE / 2, SIZE / 2 - 1, 0, 7); c.clip();
    c.fillStyle = 'rgba(8,22,21,.62)'; c.fillRect(0, 0, SIZE, SIZE);
    c.translate(SIZE / 2, SIZE / 2);
    c.rotate(p.yaw);
    c.scale(zoom, zoom);
    c.drawImage(this.plan, (m[0] - p.pos.x) * SCALE, (m[2] - p.pos.z) * SCALE);
    const dot = (x: number, z: number, r: number, fill: string): void => { c.fillStyle = fill; c.beginPath(); c.arc((x - p.pos.x) * SCALE, (z - p.pos.z) * SCALE, r, 0, 7); c.fill(); };
    const [ours, theirs] = sim.match?.board.sides ?? sim.bomb?.rules.squads.map((s) => SQUADS[s]) ?? [];
    // Só aparecem inimigos que se revelaram atirando ou perseguindo à vista.
    // Aliados aparecem sempre.
    for (const e of sim.enemies) if (e.alive && e.team === 0) dot(e.pos.x, e.pos.z, 4.5, ours?.color ?? '#8fd0c8');
    for (const e of sim.enemies) if (e.alive && e.team === 1 && (e.firing > 0 || (e.seesPlayer && e.awareness >= 1))) dot(e.pos.x, e.pos.z, 5, theirs?.color ?? '#e2583a');
    c.restore();
    const g = Hud.goalPoint(sim);
    if (g) {
      // Objetivo fora do alcance fica preso à borda.
      const dx = (g[0] - p.pos.x) * SCALE * zoom, dz = (g[2] - p.pos.z) * SCALE * zoom;
      let x = dx * Math.cos(p.yaw) - dz * Math.sin(p.yaw), y = dx * Math.sin(p.yaw) + dz * Math.cos(p.yaw);
      const d = Math.hypot(x, y), R = SIZE / 2 - 10;
      if (d > R) { x *= R / d; y *= R / d; }
      c.fillStyle = '#e8bd45'; c.save(); c.translate(SIZE / 2 + x, SIZE / 2 + y); c.rotate(Math.PI / 4); c.fillRect(-4.5, -4.5, 9, 9); c.restore();
    }
    c.fillStyle = '#fff'; c.beginPath(); c.moveTo(SIZE / 2, SIZE / 2 - 7); c.lineTo(SIZE / 2 + 5, SIZE / 2 + 5); c.lineTo(SIZE / 2, SIZE / 2 + 2); c.lineTo(SIZE / 2 - 5, SIZE / 2 + 5); c.fill();
  }
}
