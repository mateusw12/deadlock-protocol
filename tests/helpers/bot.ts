import { emptyInput, type P3 } from '../../src/core/events';
import { FIXED_DT, Simulation } from '../../src/core/Simulation';
import { initPhysics, SIGHT_MASK } from '../../src/core/physics';
import { computeStats, type UpgradeLevels } from '../../src/data/stats';
import type { WeaponId } from '../../src/data/weapons';
import type { Point } from '../../src/enemies/nav';
import { getLevel } from '../../src/levels';

export interface BotResult { status: string; time: number; kills: number; health: number; at: string; objective: number; wallViolations: number; bounty: number }

/** Joga a fase pelas mesmas entradas de um humano. `immortal` isola "dá para concluir" de "o bot é bom". */
export async function playLevel(index: number, o: { primary: WeaponId | null; upgrades?: UpgradeLevels; immortal?: boolean; seed?: number; maxSeconds?: number; aimSpeed?: number }): Promise<BotResult> {
  await initPhysics();
  const level = getLevel(index);
  const sim = new Simulation(level, { primary: o.primary, stats: computeStats(o.upgrades ?? {}) }, o.seed ?? 5);
  const input = emptyInput();
  input.yaw = level.start.yaw;
  let path: Point[] = [];
  let pi = 0;
  let repath = 0;
  let stuck = 0;
  let wallViolations = 0;
  const last = { x: 0, z: 0 };
  const p = sim.player;
  const steps = (o.maxSeconds ?? 800) / FIXED_DT;
  for (let i = 0; i < steps && sim.status === 'running'; i++) {
    sim.drain();
    if (o.immortal) p.health = p.loadout.stats.maxHealth;
    // Alvo visível mais próximo.
    let foe: (typeof sim.enemies)[number] | null = null;
    let fd = 70;
    for (const e of sim.enemies) {
      if (!e.alive) continue;
      const d = Math.hypot(e.pos.x - p.pos.x, e.pos.z - p.pos.z);
      if (d < fd && sim.phys.clear(p.pos.x, p.eyeY, p.pos.z, e.pos.x, e.eyeY, e.pos.z, SIGHT_MASK)) { fd = d; foe = e; }
    }
    // Destino pelo objetivo atual.
    const ob = sim.objectives.current;
    let goal: P3 | null = null;
    if (ob?.type === 'eliminate') {
      const alive = sim.enemies.filter((e) => e.alive && ob.groups.includes(e.spawn.group));
      goal = alive.sort((a, b) => Math.hypot(a.pos.x - p.pos.x, a.pos.z - p.pos.z) - Math.hypot(b.pos.x - p.pos.x, b.pos.z - p.pos.z))[0]?.pos ?? null;
    } else if (ob?.type === 'activate') {
      const t = level.terminals.find((q) => q.id === sim.objectives.activeTerminals()[0]);
      if (t) goal = { x: t.p[0] - Math.sin(t.yaw) * 0.95, y: t.p[1], z: t.p[2] - Math.cos(t.yaw) * 0.95 };
    } else if (ob?.type === 'reach' || ob?.type === 'defend') goal = { x: ob.zone.p[0], y: ob.zone.p[1], z: ob.zone.p[2] };
    if (p.weapon.reserve === 0 && p.weapon.ammo === 0 && p.active === 0) input.slot = 2;

    repath -= FIXED_DT;
    if (goal && (repath <= 0 || pi >= path.length)) { path = sim.nav.findPath(p.pos, goal); pi = 1; repath = 1; }
    let mx = 0, mz = 0;
    const wp = path[pi];
    if (wp) {
      mx = wp.x - p.pos.x; mz = wp.z - p.pos.z;
      const d = Math.hypot(mx, mz);
      if (d < 0.3) { pi++; mx = mz = 0; } else { mx /= d; mz /= d; }
    }
    let wantYaw = mx || mz ? Math.atan2(-mx, -mz) : input.yaw;
    let wantPitch = 0;
    if (foe) {
      wantYaw = Math.atan2(-(foe.pos.x - p.pos.x), -(foe.pos.z - p.pos.z));
      wantPitch = Math.atan2(foe.pos.y + foe.def.headY - 0.06 - (foe.crouched ? 0.45 : 0) - p.eyeY, fd);
      if (fd < 25) { mx *= 0.25; mz *= 0.25; }
    }
    let a = wantYaw - input.yaw;
    a = Math.atan2(Math.sin(a), Math.cos(a));
    const k = Math.min(1, FIXED_DT * (o.aimSpeed ?? 9));
    input.yaw += a * k;
    input.pitch += (wantPitch - p.kickPitch * 0.7 - input.pitch) * k;
    const s = Math.sin(input.yaw), c = Math.cos(input.yaw);
    input.right = c * mx - s * mz;
    input.forward = -s * mx - c * mz;
    input.sprint = !foe;
    input.aim = !!foe && fd > 6;
    const onTarget = !!foe && Math.abs(a) < 0.03;
    input.fire = onTarget && (p.weapon.def.automatic || i % 12 < 6);
    input.interact = sim.nearTerminal !== null || (/^(Abrir|Levantar)/.test(sim.nearUse ?? '') && i % 20 < 3);
    if (!foe && p.weapon.ammo < p.weapon.capacity * 0.5) input.reload = true;
    // Destrava pulando caso encoste em algo.
    stuck = (mx || mz) && Math.hypot(p.pos.x - last.x, p.pos.z - last.z) < 0.01 ? stuck + 1 : 0;
    input.jump = stuck > 40 && stuck % 40 < 5;
    last.x = p.pos.x; last.z = p.pos.z;
    sim.step(input);
    if (i % 15 === 0) for (const e of sim.enemies) if (e.alive && sim.nav.nearest(e.pos.x, e.pos.y, e.pos.z, 0.5, 0.7) < 0) wallViolations++;
  }
  const r: BotResult = { status: sim.status, time: Math.round(sim.time), kills: sim.kills, health: Math.round(p.health), at: [p.pos.x, p.pos.y, p.pos.z].map((v) => v.toFixed(1)).join(','), objective: sim.objectives.index, wallViolations, bounty: sim.bounty };
  sim.dispose();
  return r;
}
