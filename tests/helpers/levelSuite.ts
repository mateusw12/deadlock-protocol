import { beforeAll, describe, expect, it } from 'vitest';
import { initPhysics, PhysicsWorld, SIGHT_MASK } from '../../src/core/physics';
import type { UpgradeLevels } from '../../src/data/stats';
import type { WeaponId } from '../../src/data/weapons';
import { NavGrid } from '../../src/enemies/nav';
import { getLevel } from '../../src/levels';
import { playLevel } from './bot';

export function levelSuite(index: number, loadout: { primary: WeaponId | null; upgrades?: UpgradeLevels }): void {
  const level = getLevel(index);
  describe(`fase ${index + 1}: ${level.name}`, () => {
    let phys: PhysicsWorld;
    let nav: NavGrid;
    const P = (p: readonly [number, number, number]) => ({ x: p[0], y: p[1], z: p[2] });
    beforeAll(async () => {
      await initPhysics();
      phys = new PhysicsWorld(level);
      nav = new NavGrid(phys, level);
      level.gates.forEach((_, i) => nav.openGate(i));
    });

    it('entrada, saída, terminais e itens são alcançáveis', () => {
      const bad: string[] = [];
      const check = (name: string, p: readonly [number, number, number]): void => { if (!nav.findPath(P(level.start.p), P(p)).length) bad.push(name); };
      check('saída', level.exit.p);
      for (const t of level.terminals) check(`terminal ${t.id}`, [t.p[0] - Math.sin(t.yaw) * 0.95, t.p[1], t.p[2] - Math.cos(t.yaw) * 0.95]);
      level.pickups.forEach((k, i) => check(`item ${i} ${k.kind} ${k.p.join(',')}`, k.p));
      expect(bad).toEqual([]);
    });

    it('todo inimigo nasce em piso válido e alcança o jogador', () => {
      const bad: string[] = [];
      for (const s of level.spawns) {
        const n = nav.nearest(...s.p, 1, 0.8);
        if (n < 0 || !nav.findPath(P(s.p), P(level.start.p)).length) bad.push(`${s.group}/${s.kind} ${s.p.join(',')}`);
        for (const q of s.patrol) if (nav.nearest(...q, 1, 0.8) < 0) bad.push(`patrulha ${s.kind} ${q.join(',')}`);
      }
      expect(bad).toEqual([]);
    });

    it('nenhum inimigo enxerga o ponto de entrada ao começar', () => {
      const s = level.start.p;
      const seen = level.spawns.filter((e) => e.group === 'start' && phys.clear(e.p[0], e.p[1] + 1.6, e.p[2], s[0], s[1] + 1.6, s[2], SIGHT_MASK) && Math.hypot(e.p[0] - s[0], e.p[2] - s[2]) < 18);
      expect(seen.map((e) => e.p)).toEqual([]);
    });

    it('nenhum ponto de navegação fica dentro ou embaixo de um piso', () => {
      let bad = 0;
      for (let i = 0; i < nav.size; i++) if (!phys.clear(nav.px[i]!, nav.py[i]! + 0.02, nav.pz[i]!, nav.px[i]!, nav.py[i]! + 1.6, nav.pz[i]!, SIGHT_MASK)) bad++;
      expect(bad).toBe(0);
    });

    it('existe rota alternativa entre pontos-chave', () => {
      const o = level.objectives.map((q) => (q.type === 'activate' ? level.terminals.find((t) => t.id === q.terminals[0])!.p : q.type === 'reach' || q.type === 'defend' ? q.zone.p : null)).filter((q) => q !== null);
      const pts = [level.start.p, ...o];
      let best = 0;
      for (let i = 0; i + 1 < pts.length; i++) {
        const a = nav.nearest(...pts[i]!, 2.5), b = nav.nearest(...pts[i + 1]!, 2.5);
        const main = nav.search(a, b);
        const near = new Set<number>();
        for (const n of main) for (let dx = -3; dx <= 3; dx++) for (let dz = -3; dz <= 3; dz++) { const m = nav.nearest(nav.px[n]! + dx * 0.5, nav.py[n]!, nav.pz[n]! + dz * 0.5, 0.3, 0.6); if (m >= 0) near.add(m); }
        const alt = nav.search(a, b, near);
        best = Math.max(best, alt.filter((n) => !near.has(n)).length / Math.max(1, alt.length));
      }
      expect(best).toBeGreaterThan(0.3);
    });

    it('é concluível do início ao fim e os inimigos nunca saem da área caminhável', async () => {
      const r = await playLevel(index, { ...loadout, immortal: true });
      expect(r).toMatchObject({ status: 'won', objective: level.objectives.length, wallViolations: 0 });
    }, 60_000);

    it('é possível perder', async () => {
      const r = await playLevel(index, { primary: null, aimSpeed: 0, maxSeconds: 240 });
      expect(r.status).toBe('lost');
    }, 60_000);
  });
}
