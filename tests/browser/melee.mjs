// Compra arma e faca na loja, troca com 1/2/3/roda/Q e golpeia. Uso: node tests/browser/melee.mjs <pasta das fotos>  (URL0 = endereço com ?debug)
import { mkdirSync } from 'node:fs';
import { open } from './lib.mjs';
const out = process.argv[2];
if (!out) throw new Error('informe a pasta de saída');
mkdirSync(out, { recursive: true });
const { b, p, log } = await open();
const ok = (n, v) => { console.log(v ? 'ok  ' : 'FALHA', n); if (!v) process.exitCode = 1; };
const until = async (f, ms = 40000) => { const t = Date.now(); while (Date.now() - t < ms) { if (await f()) return true; await p.waitForTimeout(60); } return false; };
const shot = (n) => p.screenshot({ path: `${out}/${n}.png`, timeout: 90000 });
const save = () => p.evaluate(() => JSON.parse(localStorage.getItem('linha-morta:save')));
const gun = () => p.locator('.gun-name').innerText();
await p.evaluate(() => { app.setSettings({ quality: 'low', autoResolution: false, resolution: 0.6 }); app.commit({ ...app.save, credits: 9000, completed: 5 }); app.menu(); });

await p.getByRole('button', { name: 'Loja' }).click(); await p.waitForTimeout(1500);
ok('vinte e oito itens de combate em seis grupos', (await p.locator('.stock .row').count()) === 34 && (await p.locator('.stock h2').allInnerTexts()).length === 7);
await p.locator('.row', { hasText: 'Mandacaru' }).click(); await p.locator('.offer .primary:focus').waitFor(); await p.keyboard.press('Enter');
ok('comprou a Mandacaru', await until(async () => (await save()).primary === 'lever'));
await p.waitForTimeout(2500); await shot('loja-arma');
// Só com o teclado até a última faca: a lista precisa rolar sozinha.
await p.locator('.row', { hasText: 'Mandacaru' }).focus();
for (let i = 0; i < 24 && !(await p.evaluate(() => document.activeElement.textContent.includes('Unha-de-Gato'))); i++) await p.keyboard.press('ArrowDown');
ok('setas chegam à faca e ela fica visível', await p.evaluate(() => { const r = document.activeElement.getBoundingClientRect(); return document.activeElement.textContent.includes('Unha-de-Gato') && r.top > 0 && r.bottom <= innerHeight; }));
await p.keyboard.press('Enter'); await p.locator('.offer .primary:focus').waitFor(); await p.keyboard.press('Enter');
ok('comprou a karambit', await until(async () => (await save()).melee === 'karambit'));
await p.waitForTimeout(2500); await shot('loja-faca');
await p.evaluate(() => app.play(0));
await p.waitForFunction(() => app.game.phase === 'ready', null, { timeout: 180000 });
await p.keyboard.press('Enter'); await p.waitForFunction(() => app.game.phase === 'playing');
for (const [k, name] of [['Digit3', 'Unha-de-Gato'], ['Digit2', 'Faísca-7'], ['Digit1', 'Mandacaru'], ['KeyQ', 'Faísca-7']]) { await p.keyboard.press(k); ok(`${k} → ${name}`, await until(async () => (await gun()) === name)); }
await p.mouse.wheel(0, 120); ok('roda → faca', await until(async () => (await gun()) === 'Unha-de-Gato'));
ok('faca sem munição na tela', !(await p.locator('div.ammo').isVisible()));
await until(() => p.evaluate(() => app.game.run.sim.player.switching === 0));

// Ninguém fere o jogador durante as fotos.
await p.evaluate(() => { app.game.run.sim.hurtPlayer = () => undefined; });

/** Congela o jogo num instante do golpe, contado em segundos de jogo, e fotografa. */
const pose = async (name, button, at) => {
  await p.evaluate(({ button, at }) => {
    const g = app.game, { sim } = g.run;
    g.phase = 'ready';
    for (let i = 0; i < 90; i++) { sim.step({ ...g.input.state, fire: false, aim: false, slot: 0 }); for (const e of sim.drain()) g.on(g.run, e); g.draw(1 / 60); }
    for (let i = 0; i < Math.round(at * 60); i++) { sim.step({ ...g.input.state, fire: button === 0 && at > 0, aim: button === 2, slot: 0 }); for (const e of sim.drain()) g.on(g.run, e); g.draw(1 / 60); }
  }, { button, at });
  await shot(name);
  await p.evaluate(() => { app.game.phase = 'playing'; });
};
await pose('repouso', 1, 0);
await pose('corte-preparo', 0, 0.05); await pose('corte-contato', 0, 0.1); await pose('corte-fim', 0, 0.2); await pose('corte-volta', 0, 0.42);
await pose('estocada', 2, 0.22);

// Guarda de costas a 1,5 m: um corte de verdade, com o mouse, e uma estocada.
const target = (z) => p.evaluate((d) => {
  const s = app.game.run.sim, e = s.enemies.find((q) => q.alive), pl = s.player;
  Object.assign(e.pos, { x: pl.pos.x, y: pl.pos.y, z: pl.pos.z - d }); e.yaw = 0; e.state = 'patrol'; e.awareness = 0; e.health = 200;
  // Parado: a IA reagiria antes de a máquina lenta entregar o clique.
  e.update = function () { if (this.alive) this.sync(); };
  app.game.input.state.yaw = 0; app.game.input.state.pitch = -0.05;
  return e.id;
}, z);
let id = await target(1.5);
await p.mouse.down(); ok('corte com o botão esquerdo fere', await until(() => p.evaluate((i) => app.game.run.sim.enemies[i].health < 200, id))); await shot('corte-inimigo'); await p.mouse.up();
await p.waitForTimeout(1500);
id = await target(1.3); await p.evaluate((i) => { app.game.run.sim.enemies[i].health = 80; }, id);
await p.mouse.down({ button: 'right' }); ok('estocada pelas costas mata', await until(() => p.evaluate((i) => !app.game.run.sim.enemies[i].alive, id))); await shot('estocada-inimigo'); await p.mouse.up({ button: 'right' });
ok('mira não abriu', await p.evaluate(() => app.game.run.sim.player.aim === 0));
console.log(log().filter((l) => !/deprecated/.test(l)).join('\n')); await b.close();
