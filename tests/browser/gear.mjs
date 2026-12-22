// Compra coletes e escudo, joga com o escudo e fotografa. Uso: node tests/browser/gear.mjs <pasta das fotos> [qualidade]  (URL0 = endereço com ?debug)
import { mkdirSync } from 'node:fs';
import { open } from './lib.mjs';
const [out, quality = 'low'] = process.argv.slice(2);
if (!out) throw new Error('informe a pasta de saída');
mkdirSync(out, { recursive: true });
const { b, p, log } = await open();
const ok = (n, v) => { console.log(v ? 'ok  ' : 'FALHA', n); if (!v) process.exitCode = 1; };
const shot = (n) => p.screenshot({ path: `${out}/${n}.png`, timeout: 90000 });
const save = () => p.evaluate(() => JSON.parse(localStorage.getItem('linha-morta:save')));
await p.evaluate((quality) => { app.setSettings({ quality, autoResolution: false, resolution: 1 }); app.commit({ ...app.save, credits: 9000, completed: 5, primary: 'smg', weapons: [...app.save.weapons, 'smg'] }); app.menu(); }, quality);

// ---- loja
await p.getByRole('button', { name: 'Loja' }).click(); await p.waitForTimeout(1000);
for (const name of ['Tatu', 'Jabuti', 'Paredão']) {
  await p.locator('.row', { hasText: name }).click(); await p.waitForTimeout(1800); await shot(`loja-${name}`);
  await p.locator('.offer .primary').click(); await p.waitForTimeout(300);
}
const s = await save();
ok('compras salvas e escudo no lugar da principal', JSON.stringify([s.gear, s.vest, s.shield, s.primary, s.credits]) === JSON.stringify([['vest', 'military', 'shield'], 'military', true, null, 9000 - 650 - 2100 - 1500]));
await shot('loja-em-uso');

// ---- partida
await p.evaluate(() => app.play(0));
await p.waitForFunction(() => app.game.phase === 'ready', null, { timeout: 90000 });
await shot('carregamento');
await p.keyboard.press('Enter'); await p.waitForFunction(() => app.game.phase === 'playing');
await p.evaluate(() => {
  const g = app.game;
  for (const e of g.run.sim.enemies) e.update = function () { if (this.alive) this.sync(); };
  g.phase = 'ready';
  /** Avança o jogo quadro a quadro com a entrada dada e para no instante pedido. */
  window.adv = (seconds, input = {}) => {
    const seen = [];
    for (let i = 0; i < Math.round(seconds * 60); i++) {
      g.run.sim.step({ ...g.input.state, fire: false, aim: false, slot: 0, quick: false, reload: false, ...input, ...(i ? { slot: 0, reload: false } : {}) });
      for (const e of g.run.sim.drain()) { seen.push(e.type); g.on(g.run, e); }
      g.draw(1 / 60);
    }
    return seen;
  };
  /** Tiro de frente, a `side` m à direita e `up` m acima da altura do visor. */
  window.shotAt = (side, up) => {
    const { sim } = g.run, q = sim.player, c = Math.cos(q.yaw), n = Math.sin(q.yaw);
    return sim.deflect({ x: q.pos.x - n * 8 + c * side, y: q.eyeY + up, z: q.pos.z - c * 8 - n * side }, { x: n, y: 0, z: c }, 8);
  };
});
const adv = (t, input) => p.evaluate(({ t, input }) => window.adv(t, input), { t, input });
const guard = () => p.evaluate(() => app.game.run.sim.player.guard);
ok('começa com a pistola', (await p.locator('.gun-name').innerText()) === 'Cobra' || (await p.evaluate(() => app.game.run.sim.player.weapon.def.id)) === 'pistol');
await adv(1.2); await shot('abaixado');
await adv(0.1, { fire: true }); await shot('atirando');
await adv(0.5); await adv(0.1, { aim: true }); await shot('subindo');
await adv(0.8, { aim: true }); await shot('levantado'); ok('levantado', (await guard()) === 1);
await p.evaluate(() => { for (const [x, y] of [[0.05, 0.04], [-0.1, -0.02], [0.2, -0.3]]) window.shotAt(x, y); });
const seen = await adv(1 / 60, { aim: true }); ok('tiros repelidos', seen.filter((t) => t === 'shieldHit').length === 3 && !seen.includes('playerHit')); await adv(0.03, { aim: true }); await shot('impacto');
await adv(0.7, { aim: true }); await shot('trincado');
await adv(0.5, { aim: true, crouch: true, forward: 1 }); await shot('agachado');
await adv(0.5); await adv(0.7, { reload: true }); await shot('recarga'); await adv(2.5);
await adv(0.8, { slot: 3 }); await shot('faca'); await adv(0.7, { aim: true }); ok('com a faca também levanta', (await guard()) === 1); await shot('faca-levantado');
await adv(0.8, { sprint: true, forward: 1 }); await shot('correndo');
console.log(log().filter((l) => !/deprecated/.test(l)).join('\n')); await b.close();
