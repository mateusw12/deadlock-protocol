// Sangue de verdade no jogo: acerto, cabeça, colete, abate, poça, desligar pela pausa e custo por quadro. Uso: URL0='http://localhost:<porta>/?debug' node tests/browser/blood.mjs <pasta das fotos> [qualidade]
import { mkdirSync } from 'node:fs';
import { open } from './lib.mjs';
const [out, quality = 'low'] = process.argv.slice(2);
if (!out) throw new Error('informe a pasta de saída');
mkdirSync(out, { recursive: true });
const { b, p, log } = await open({ w: 1366, h: 768 });
const ok = (n, v) => { console.log(v ? 'ok  ' : 'FALHA', n); if (!v) process.exitCode = 1; };
const shot = (n) => p.screenshot({ path: `${out}/${n}.png`, timeout: 90000 });
const ready = async () => { await p.waitForFunction(() => app.game.phase === 'ready', null, { timeout: 120000 }); await p.keyboard.press('Enter'); await p.waitForFunction(() => app.game.phase === 'playing'); };
/** Avança o jogo quadro a quadro, com a partida congelada para a foto. */
const step = (frames, fire = false) => p.evaluate(({ frames, fire }) => { const g = app.game, r = g.run; g.phase = 'ready'; for (let i = 0; i < frames; i++) { r.sim.step({ ...g.input.state, fire: fire && i === 0, aim: false, slot: 0 }); for (const e of r.sim.drain()) g.on(r, e); g.acc = 0; g.eye0.set(r.sim.player.pos.x, r.sim.player.eyeY, r.sim.player.pos.z); g.eye1.copy(g.eye0); g.draw(1 / 60); } }, { frames, fire });
const count = () => p.evaluate(() => { const { stains, limits } = app.game.run.blood, a = stains.instanceMatrix.array; let pools = 0, splats = 0; for (let i = 0; i < stains.count; i++) if (Math.hypot(a[i * 16], a[i * 16 + 1], a[i * 16 + 2]) > 0) { if (i < limits.pools) pools++; else splats++; } return { pools, splats, seen: stains.visible, limits }; });
/** Põe um inimigo parado a `d` metros, com parede a `behind` metros dele, e aponta a mira para ele. */
const target = (d, behind, up = 1.2, team = null) => p.evaluate(({ d, behind, up, team }) => {
  const g = app.game, s = g.run.sim, pl = s.player, e = s.enemies.find((q) => q.alive && !q.posed && (team === null || q.team === team)), h = { tag: null }, W = (0xffff << 16 | 1) >>> 0;
  e.posed = true; e.safe = false;
  let spot = null;
  for (let i = 0; i < 4000 && !spot; i++) {
    const a = s.nav.nearest((Math.sin(i * 12.9) * 0.5) * 44, 0, Math.cos(i * 78.2) * 30, 3); if (a < 0) continue;
    const [x, y, z] = s.nav.point(a), yaw = Math.floor(i % 4) * Math.PI / 2, dx = -Math.sin(yaw), dz = -Math.cos(yaw);
    if (!s.phys.raycast(x, y + 1.5, z, dx, 0, dz, 30, W, h) || Math.abs(h.dist - d - behind) > 0.35 || !h.tag.flat) continue;
    if (!s.phys.raycast(x, y + 0.5, z, dx, 0, dz, 30, W, h) || Math.abs(h.dist - d - behind) > 0.35) continue;
    if (!s.phys.clear(x, y + 1.5, z, x + dx * (d + 0.5), y + 1.5, z + dz * (d + 0.5), (0xffff << 16 | 0xfff) >>> 0) ) continue;
    spot = { x, y, z, yaw, dx, dz };
  }
  if (!spot) return null;
  Object.assign(pl.pos, { x: spot.x, y: spot.y, z: spot.z }); pl.respawn(pl.pos, spot.yaw);
  Object.assign(e.pos, { x: spot.x + spot.dx * d, y: spot.y, z: spot.z + spot.dz * d }); Object.assign(e.vel, { x: 0, y: 0, z: 0 });
  e.yaw = spot.yaw + Math.PI; e.health = 100; e.armor = 0; e.update = function () { if (this.alive) this.sync(); }; e.sync();
  g.input.state.yaw = spot.yaw; g.input.state.pitch = Math.atan2(up - (pl.eyeY - pl.pos.y), d);
  for (const w of pl.slots) if (w) { w.ammo = w.capacity; }
  return { id: e.id, ...spot };
}, { d, behind, up, team });
const look = (t, d, h, side, pitch) => p.evaluate(({ t, d, h, side, pitch }) => { app.game.freeCam = t && { p: [t.x + t.dx * d - t.dz * side, t.y + h, t.z + t.dz * d + t.dx * side], yaw: t.yaw + (side > 0 ? 0.55 : 0), pitch, fov: 65 }; app.game.draw(0); }, { t, d, h, side, pitch });

await p.evaluate((q) => { app.setSettings({ quality: q, autoResolution: false, resolution: 1, blood: true }); app.play(0); }, quality);
await ready();
await p.evaluate(() => { app.game.run.sim.hurtPlayer = () => undefined; });
let t = await target(3, 1.1);
ok('achou lugar com parede atrás', !!t);
await step(60); await shot('1-antes');
await step(3, true); await shot('2-tiro-corpo-3-quadros'); await step(5); await shot('2-tiro-corpo-8-quadros');
const first = await count(); ok('tiro no corpo mancha', first.splats >= 1 && first.seen);
await p.evaluate((id) => { const e = app.game.run.sim.enemies[id]; e.health = 20; app.game.input.state.pitch = Math.atan2(e.def.height - 0.14 - (app.game.run.sim.player.eyeY - app.game.run.sim.player.pos.y), 3); }, t.id);
await step(40); await step(2, true); await shot('3-cabeca-2-quadros'); await step(3); await shot('3-cabeca-5-quadros');
ok('tiro na cabeça matou', await p.evaluate((id) => !app.game.run.sim.enemies[id].alive, t.id));
await step(90); await shot('4-caindo'); await step(330); ok('poça', (await count()).pools === 1);
await step(400); await shot('5-poca'); await look(t, 1.2, 1.7, 1.2, -0.7); await shot('6-poca-de-perto'); await look(t, 2.2, 1.4, 0, -0.1); await shot('7-parede'); await look(null);
// Colete: quase nada.
const before = (await count()).splats;
t = await target(3, 6); await p.evaluate((id) => { app.game.run.sim.enemies[id].armor = 90; }, t.id); await step(40); await step(4, true); await shot('8-colete'); ok('colete não mancha', (await count()).splats === before);
// Sem parede: mancha no chão adiante.
await p.evaluate((id) => { const e = app.game.run.sim.enemies[id]; e.armor = 0; e.health = 300; }, t.id);
for (let i = 0; i < 4; i++) await step(30, true);
ok('sem parede perto mancha o chão', (await count()).splats > before); await look(t, 1.8, 1.7, 0.6, -0.5); await shot('9-chao'); await step(4, true); await shot('9-jato-de-lado'); await look(null);

// Desliga pela tela de Configurações, com a partida em pausa.
const pause = async () => { await p.evaluate(() => { app.game.phase = 'playing'; app.game.pause(); }); await p.locator('.pause').waitFor(); await p.getByRole('button', { name: 'Configurações' }).click(); };
await pause();
const sw = p.getByRole('switch', { name: 'Sangue' });
ok('ligado de início', (await sw.getAttribute('aria-checked')) === 'true'); await shot('10-configuracoes');
await sw.click(); const off = await count();
ok('desligar apaga na hora', off.pools + off.splats === 0 && !off.seen && await p.evaluate(() => JSON.parse(localStorage.getItem('linha-morta:config')).blood === false));
await p.getByRole('button', { name: 'Voltar' }).click(); await p.getByRole('button', { name: 'Continuar' }).click(); await p.waitForFunction(() => app.game.phase === 'playing');
t = await target(3, 1.1); await step(40); await step(3, true); await shot('11-desligado-3-quadros');
await p.evaluate((id) => { app.game.run.sim.enemies[id].health = 1; }, t.id); await step(30); await step(4, true); await step(500); await shot('12-desligado-corpo');
const none = await count(); ok('desligado: abate sem sangue', none.pools + none.splats === 0 && await p.evaluate((id) => !app.game.run.sim.enemies[id].alive, t.id));

// Custo: mesma cena com e sem sangue, esperando a placa terminar cada quadro.
const cost = (on) => p.evaluate((on) => {
  const g = app.game, r = g.run, gl = g.renderer.gl.getContext(), px = new Uint8Array(4), e = r.sim.player, ms = [], yaw = g.input.state.yaw, dir = { x: -Math.sin(yaw), y: 0, z: -Math.cos(yaw) };
  r.blood.enable(on);
  if (on) for (let i = 0; i < r.blood.limits.pools; i++) { r.blood.body({ lying: (o) => { Object.assign(o, { x: e.pos.x + dir.x * 2, y: e.pos.y + 0.2, z: e.pos.z + dir.z * 2 }); return true; } }); }
  for (let i = 0; i < 240; i++) {
    const at = { x: e.pos.x + dir.x * 2.5, y: e.pos.y + 1.3, z: e.pos.z + dir.z * 2.5 }, t0 = performance.now();
    if (i % 6 === 0) r.blood.hit(at, dir, { dealt: 60, head: true, killed: false, armored: false });
    g.draw(1 / 60); gl.readPixels(0, 0, 1, 1, gl.RGBA, gl.UNSIGNED_BYTE, px);
    if (i > 30) ms.push(performance.now() - t0);
  }
  ms.sort((a, b) => a - b); return { media: +(ms.reduce((a, b) => a + b) / ms.length).toFixed(2), p95: +ms[Math.floor(ms.length * 0.95)].toFixed(2) };
}, on);
await cost(false);
for (let i = 0; i < 2; i++) { console.log('    ms por quadro sem', JSON.stringify(await cost(false))); console.log('    ms por quadro com', JSON.stringify(await cost(true))); }
await shot('13-carga-maxima');
console.log('    placa', await p.evaluate(() => { const gl = app.game.renderer.gl.getContext(), x = gl.getExtension('WEBGL_debug_renderer_info'); return gl.getParameter(x.UNMASKED_RENDERER_WEBGL); }));
console.log(log().filter((l) => !/deprecated/.test(l)).join('\n')); await b.close();
