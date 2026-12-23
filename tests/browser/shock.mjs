// Granada perto de bots, perto do jogador e atrás de parede: confere arremesso, empurrão e atordoamento, e fotografa. Uso: node tests/browser/shock.mjs <pasta das fotos> [qualidade] [reduzir] [fase]  (URL0 = endereço com ?debug)
import { mkdirSync } from 'node:fs';
import { open } from './lib.mjs';
const [out, quality = 'low', reduce, level = '4'] = process.argv.slice(2);
if (!out) throw new Error('informe a pasta de saída');
mkdirSync(out, { recursive: true });
const { b, p, log } = await open({ w: 1280, h: 720 });
const ok = (n, v) => { console.log(v ? 'ok  ' : 'FALHA', n); if (!v) process.exitCode = 1; };
const shot = (n) => p.screenshot({ path: `${out}/${n}.png`, timeout: 90000 });
await p.evaluate(({ quality, reduce, level }) => { app.setSettings({ quality, autoResolution: false, resolution: 1, reduceEffects: reduce }); app.commit({ ...app.save, completed: 5, primary: 'smg', weapons: [...app.save.weapons, 'smg'] }); app.play(Number(level)); }, { quality, reduce: Boolean(reduce), level });
await p.waitForFunction(() => app.game.phase === 'ready', null, { timeout: 240000 });
await p.keyboard.press('Enter'); await p.waitForFunction(() => app.game.phase === 'playing');

await p.evaluate(() => {
  const g = app.game, r = g.run, s = r.sim, me = s.player;
  g.phase = 'ready';
  for (const e of s.enemies) e.def = { ...e.def, sightRange: 0, hearing: 0, runSpeed: 0, walkSpeed: 0 };
  // Ponto aberto: piso livre em volta, com vista para -Z.
  const SIGHT = ((0xffff << 16) | 1 | 16 | 256) >>> 0;
  const free = (x, z) => { for (let i = -5; i <= 5; i++) for (let k = -12; k <= 1; k++) if (!s.nav.walkable(x + i, 0, z + k) || !s.phys.clear(x, 2.2, z + 1, x + i, 1, z + k, SIGHT) || !s.phys.clear(x, 0.3, z - 6.2, x + i, 0.4, z + k, SIGHT)) return false; return true; };
  let at = null;
  for (let z = 60; z > -60 && !at; z -= 0.5) for (let x = -60; x < 60 && !at; x += 0.5) if (free(x, z)) at = { x, z };
  if (!at) throw new Error('sem lugar aberto');
  window.lab = {
    at, seen: [],
    me(x, z) { Object.assign(me.pos, { x: at.x + x, y: 0.02, z: at.z + z }); me.vel.x = me.vel.y = me.vel.z = 0; g.input.state.yaw = 0; g.input.state.pitch = 0; },
    bot(i, x, z, hp) { const e = s.enemies[i]; Object.assign(e.pos, { x: at.x + x, y: 0, z: at.z + z }); e.health = hp; e.armor = 0; e.yaw = Math.PI; e.path.length = 0; return e; },
    boom(x, z, y = 0.1) { const q = { x: at.x + x, y, z: at.z + z }; s.grenades.throw('frag', { ...q, y: 1 }, q, { x: 0, y: 0, z: 0 }).fuse = 0; },
    cam(c) { g.freeCam = c ? { p: [at.x + c[0], c[1], at.z + c[2]], yaw: c[3], pitch: c[4], fov: 60 } : null; },
    /** Avança quadro a quadro, com o balanço na mira como no laço de verdade. */
    adv(seconds) {
      for (let i = 0; i < Math.round(seconds * 60); i++) {
        const o = g.input.state, { yaw, pitch } = o; o.yaw += g.daze.yaw; o.pitch += g.daze.pitch;
        g.eye0.copy(g.eye1); s.step(o); o.yaw = yaw; o.pitch = pitch; g.eye1.set(me.pos.x, me.eyeY, me.pos.z);
        for (const e of s.drain()) { this.seen.push(e.type); g.on(r, e); }
        g.draw(1 / 60);
      }
    },
    look() { const d = g.daze; return { sway: Math.abs(d.pitch) + Math.abs(d.yaw) + Math.abs(d.roll), haze: d.haze, blur: d.blur, muffle: d.muffle, active: d.active, x: me.pos.x - at.x, z: me.pos.z - at.z, y: me.pos.y, health: me.health }; },
    hips(i) { const v = r.enemies.get(i).ragdoll?.at('hips', { x: 0, y: 0, z: 0 }); return v && { x: v.x - at.x, y: v.y, z: v.z - at.z }; },
  };
});
// Em fatias: centenas de quadros numa tarefa só enchem a fila da placa.
const adv = async (s) => { for (let n = Math.round(s * 60); n > 0; n -= 10) { await p.evaluate((s) => lab.adv(s), Math.min(10, n) / 60); await p.evaluate(() => new Promise(requestAnimationFrame)); } }, look = () => p.evaluate(() => lab.look());
const strip = async (name, times) => { let t = 0; for (const [label, at] of times) { await adv(at - t); t = at; await shot(`${name}-${label}`); } };
const TIMES = [['b-0.1s', 0.1], ['c-0.5s', 0.5], ['d-1.5s', 1.5]];

// ---- bots: dois morrem, um sobrevive
await p.evaluate(() => { lab.bot(0, -1.4, -6.4, 1); lab.bot(1, 1.5, -5.6, 1); lab.bot(2, 0.3, -9, 1e4); for (const i of [0, 1, 2]) app.game.run.sim.enemies[i].stun(0.3); lab.cam([0, 2.2, 1, 0, -0.16]); lab.adv(0.5); });
await shot('bots-a-antes');
await p.evaluate(() => lab.boom(0, -6.2));
await strip('bots', TIMES);
const hips = await p.evaluate(() => [lab.hips(0), lab.hips(1)]);
ok(`corpos voaram para fora: ${JSON.stringify(hips)}`, hips[0].x < -2.5 && hips[1].x > 2.3);
await adv(2.5); await shot('bots-e-depois');
const low = await p.evaluate(() => [lab.hips(0).y, lab.hips(1).y, app.game.run.sim.enemies[2].stunned, app.game.run.sim.enemies[2].reel]);
ok(`corpos no chão e o vivo recuperado: ${low}`, low[0] < 0.6 && low[1] < 0.6 && low[2] === 0 && low[3] === 0);

// ---- dois sobreviventes, um de cada lado: empurrão e cambaleio
await p.evaluate(() => { lab.bot(2, -2, -6.2, 1e4); lab.bot(3, 2, -6.2, 1e4); for (const i of [2, 3]) { const e = app.game.run.sim.enemies[i]; e.speed = 0; e.stun(0.6); } lab.adv(0.6); });
await shot('vivos-a-antes');
await p.evaluate(() => lab.boom(0, -6.2));
await strip('vivos', TIMES);
const alive = await p.evaluate(() => [2, 3].map((i) => { const e = app.game.run.sim.enemies[i]; return { x: e.pos.x - lab.at.x, alive: e.alive, ok: app.game.run.sim.nav.walkable(e.pos.x, e.pos.y, e.pos.z) }; }));
ok(`sobreviventes empurrados sem sair do piso: ${JSON.stringify(alive)}`, alive[0].x < -2.5 && alive[1].x > 2.5 && alive.every((e) => e.alive && e.ok));

// ---- corpo caído leva outro sopro
const was = await p.evaluate(() => { const h = lab.hips(0); lab.boom(h.x + 0.9, h.z); lab.adv(0.2); return h; });
await shot('corpo-0.2s'); await adv(2);
const now = await p.evaluate(() => lab.hips(0));
ok('corpo caído reage ao segundo sopro', Math.hypot(now.x - was.x, now.z - was.z) > 0.5);

// ---- jogador, de frente e a três metros
await p.evaluate(() => { app.game.run.sim.player.health = 1e4; lab.cam(null); lab.me(0, -2); }); await adv(5);
await p.evaluate(() => { lab.me(0, -2); lab.adv(0.2); });
await shot('jogador-a-antes');
const start = await look();
await p.evaluate(() => lab.boom(0.8, -4.8));
await adv(0.1); await shot('jogador-b-0.1s'); const hit = await look();
await adv(0.4); await shot('jogador-c-0.5s'); await adv(1); await shot('jogador-d-1.5s'); const mid = await look();
await adv(1); await shot('jogador-e-2.5s'); await adv(3); await shot('jogador-f-depois'); const end = await look();
ok(`empurrado ${(end.z - start.z).toFixed(2)} m`, end.z - start.z > 0.6);
ok(`atordoado: ${JSON.stringify(hit)}`, hit.haze > 0.2 && hit.sway > 0.01 && (reduce ? hit.blur === 0 : hit.blur > 0.5) && mid.active);
ok('passou sozinho', !end.active && end.sway === 0 && end.haze === 0);

// ---- longe: só um tremor leve
await p.evaluate(() => { lab.me(0, 0); lab.adv(0.2); lab.boom(0, -11); lab.adv(0.1); }); await shot('longe-0.1s');
ok(`longe quase não atordoa: ${JSON.stringify(await look())}`, (await look()).haze < 0.12);

// ---- partida correndo de verdade, para o laço e o som passarem pelo caminho normal
await adv(3); await p.evaluate(() => { lab.me(0, 0); app.game.phase = 'playing'; lab.boom(-1, -2.5); });
await p.waitForFunction(() => app.game.daze.active); await p.waitForTimeout(150);
// O abafado mais fundo dentro de um segundo: em máquina lenta, contar quadros passaria do fim do efeito.
const duck = await p.evaluate(async () => { let low = Infinity; const end = performance.now() + 1000; while (performance.now() < end) { low = Math.min(low, app.game.audio.duck?.frequency.value ?? Infinity); await new Promise(requestAnimationFrame); } return low; });
ok(`no laço real o som abafa: ${duck.toFixed(0)} Hz`, duck < 6000);
await p.waitForTimeout(6000);
ok('e volta', await p.evaluate(() => !app.game.daze.active && app.game.audio.duck.frequency.value > 15000));
// Custo do embaçado: mesma cena com e sem ele, esperando a placa terminar cada quadro.
const cost = await p.evaluate(() => {
  const g = app.game, gl = g.renderer.gl.getContext(), px = new Uint8Array(4), sum = [0, 0];
  g.phase = 'ready';
  for (let i = 0; i < 120; i++) { const on = i % 2; g.renderer.daze(on, on); const t = performance.now(); g.renderer.render(0); gl.readPixels(0, 0, 1, 1, gl.RGBA, gl.UNSIGNED_BYTE, px); if (i > 19) sum[on] += performance.now() - t; }
  g.renderer.daze(0, 0);
  return sum.map((x) => (x / 50).toFixed(2));
});
console.log(`quadro sem / com atordoamento: ${cost.join(' / ')} ms`);
console.log(log().filter((l) => !/deprecated/.test(l)).join('\n')); await b.close();
