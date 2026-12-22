// Compra as três granadas na loja, saca com 4, arremessa com mouse e G e fotografa. Uso: node tests/browser/grenades.mjs <pasta das fotos> [qualidade] [reduzir]  (URL0 = endereço com ?debug)
import { mkdirSync } from 'node:fs';
import { open } from './lib.mjs';
const [out, quality = 'low', reduce] = process.argv.slice(2);
if (!out) throw new Error('informe a pasta de saída');
mkdirSync(out, { recursive: true });
const { b, p, log } = await open();
const ok = (n, v) => { console.log(v ? 'ok  ' : 'FALHA', n); if (!v) process.exitCode = 1; };
const until = async (f, ms = 40000) => { const t = Date.now(); while (Date.now() - t < ms) { if (await f()) return true; await p.waitForTimeout(60); } return false; };
const shot = (n) => p.screenshot({ path: `${out}/${n}.png`, timeout: 90000 });
const save = () => p.evaluate(() => JSON.parse(localStorage.getItem('linha-morta:save')));
const gun = () => p.locator('.gun-name').innerText();
await p.evaluate(({ quality, reduce }) => { app.setSettings({ quality, autoResolution: false, resolution: quality === 'low' ? 0.6 : 1, reduceEffects: reduce }); app.commit({ ...app.save, credits: 3000, completed: 5, primary: 'smg', weapons: [...app.save.weapons, 'smg'], grenades: { frag: 0, smoke: 0, flash: 0 } }); app.menu(); }, { quality, reduce: Boolean(reduce) });

// ---- loja
await p.getByRole('button', { name: 'Loja' }).click(); await p.waitForTimeout(1500);
for (const [name, times] of [['Caroço', 1], ['Cerração', 1], ['Vaga-Lume', 2]]) {
  await p.locator('.row', { hasText: name }).click();
  for (let i = 0; i < times; i++) { await p.waitForTimeout(500); await p.locator('.offer .primary').click(); }
  await p.waitForTimeout(1800); await shot(`loja-${name}`);
  ok(`${name}: cinto cheio trava a compra`, await p.locator('.offer .primary').isDisabled());
}
const bought = await save();
ok('créditos e granadas salvos', bought.credits === 3000 - 160 - 110 - 180 && JSON.stringify(bought.grenades) === '{"frag":1,"smoke":1,"flash":2}');

// ---- partida
await p.evaluate(() => app.play(0));
await p.waitForFunction(() => app.game.phase === 'ready', null, { timeout: 240000 });
await p.keyboard.press('Enter'); await p.waitForFunction(() => app.game.phase === 'playing');
await p.evaluate(() => {
  const g = app.game;
  g.run.sim.hurtPlayer = () => undefined;
  for (const e of g.run.sim.enemies) e.update = function () { if (this.alive) this.sync(); };
  /** Avança o jogo quadro a quadro com a entrada dada e para no instante pedido. */
  window.adv = (seconds, input = {}) => {
    g.phase = 'ready';
    const seen = [];
    for (let i = 0; i < Math.round(seconds * 60); i++) {
      g.run.sim.step({ ...g.input.state, fire: false, aim: false, slot: 0, quick: false, ...input, ...(i ? { slot: 0, quick: false } : {}) });
      for (const e of g.run.sim.drain()) { seen.push(e.type); g.on(g.run, e); }
      const me = g.run.sim.player; g.eye0.set(me.pos.x, me.eyeY, me.pos.z); g.eye1.copy(g.eye0);
      g.draw(1 / 60);
    }
    return seen;
  };
  window.play = () => { g.phase = 'playing'; };
});
const adv = (s, input) => p.evaluate(({ s, input }) => window.adv(s, input), { s, input });
const play = () => p.evaluate(() => window.play());

for (const name of ['Caroço', 'Cerração', 'Vaga-Lume', 'Caroço']) { await p.keyboard.press('Digit4'); ok(`4 → ${name}`, await until(async () => (await gun()) === name)); }
ok('contagem na tela', (await p.locator('.slots li').last().innerText()).replace(/\s+/g, ' ').trim() === '4 1 1 2');
await p.keyboard.press('KeyQ'); ok('Q devolve a arma', await until(async () => (await gun()) !== 'Caroço'));
await p.keyboard.press('Digit4'); await until(async () => (await gun()) === 'Caroço');

// Poses, com a explosiva: repouso, pino, armar e soltar. Mira baixa, para estourar à vista.
await p.evaluate(() => { app.game.input.state.yaw += 0.55; app.game.input.state.pitch = -0.3; });
await adv(1); await shot('mao-repouso');
await adv(0.13, { fire: true }); await shot('mao-pino-a'); await adv(0.1, { fire: true }); await shot('mao-pino-b');
await adv(0.6, { fire: true }); await shot('mao-armada');
await adv(0.1); await shot('mao-solta'); await adv(0.13); await shot('mao-depois');
await play();
// O voo e a volta da arma correm em tempo real.
await until(() => p.evaluate(() => app.game.run.sim.grenades.live.length === 0));
await adv(0.03); await shot('explosao-1'); await adv(0.12); await shot('explosao-2'); await adv(1.2); await shot('explosao-3'); await play();
ok('a arma de antes voltou', await until(async () => (await gun()) !== 'Caroço') && (await p.evaluate(() => app.game.run.sim.player.weapon.def.id)) === 'smg');

// Luz com G, sem sacar, antes da fumaça: a nuvem taparia o clarão. G usa a escolhida.
await p.keyboard.press('Digit4'); await until(async () => (await gun()) === 'Cerração'); await p.keyboard.press('Digit4'); ok('escolheu a de luz', await until(async () => (await gun()) === 'Vaga-Lume'));
await p.keyboard.press('Digit1'); await until(async () => (await gun()) !== 'Vaga-Lume');
await p.evaluate(() => { app.game.input.state.pitch = -0.2; });
await p.keyboard.press('KeyG');
ok('G arremessa e cega', await until(() => p.evaluate(() => Number(app.game.run.flash.el.style.opacity) > 0.3)));
await adv(0); await shot('luz-1'); await adv(0.7); await shot('luz-2'); await adv(1.4); await shot('luz-3'); await play();
await until(() => p.evaluate(() => !app.game.run.sim.player.holding));
await p.evaluate(() => { app.game.input.state.pitch = 0.9; });
await p.keyboard.press('KeyG'); await until(() => p.evaluate(() => app.game.run.sim.grenades.live.length === 1));
await p.evaluate(() => { app.game.input.state.yaw += Math.PI; app.game.input.state.pitch = 0; });
await until(() => p.evaluate(() => app.game.run.sim.grenades.live.length === 0));
await adv(0); await shot('luz-costas'); await play();
// Fumaça com o mouse, de verdade.
await p.evaluate(() => { app.game.input.state.yaw += Math.PI; });
await p.keyboard.press('Digit4'); await until(async () => (await gun()) === 'Cerração');
await p.evaluate(() => { app.game.input.state.pitch = -0.05; });
await until(() => p.evaluate(() => app.game.run.sim.player.switching === 0));
await p.mouse.down({ button: 'right' }); await until(() => p.evaluate(() => app.game.run.sim.player.hand.phase === 'ready')); await shot('mao-curta'); await p.mouse.up({ button: 'right' });
ok('fumaça abriu', await until(() => p.evaluate(() => app.game.run.sim.grenades.clouds.length === 1)));
await until(() => p.evaluate(() => !app.game.run.sim.player.holding));
await adv(3); await shot('fumaca');
// A borda esquerda da tela confere que a cena continua em volta da nuvem.
const around = () => p.evaluate(() => { const g = app.game, c = document.createElement('canvas'), x = c.getContext('2d'); c.width = 64; c.height = 36; g.draw(1 / 60); x.drawImage(g.renderer.canvas, 0, 0, 64, 36); const d = x.getImageData(0, 14, 5, 20).data; let s = 0; for (let i = 0; i < d.length; i += 4) s += d[i] + d[i + 1] + d[i + 2]; return s / (d.length / 4); });
ok('a cena aparece em volta da fumaça', (await around()) > 60);
await p.evaluate(() => { const s = app.game.run.sim, c = s.grenades.clouds[0], pos = s.player.pos; window.was = { ...pos }; pos.x = c.at.x; pos.z = c.at.z + 0.6; });
await adv(0.1); await shot('fumaca-dentro'); await p.evaluate(() => { Object.assign(app.game.run.sim.player.pos, window.was); }); await play();

ok('cinto vazio na tela', (await p.locator('.slots li').last().getAttribute('class')) === 'none');

// ---- gasto: desistir devolve, concluir consome
ok('durante a fase o salvo não muda', JSON.stringify((await save()).grenades) === JSON.stringify(bought.grenades));
await p.evaluate(() => { app.game.run.sim.status = 'won'; });
ok('concluir gasta as usadas', await until(async () => JSON.stringify((await save()).grenades) === '{"frag":0,"smoke":0,"flash":0}'));
console.log(log().filter((l) => !/deprecated/.test(l)).join('\n')); await b.close();
