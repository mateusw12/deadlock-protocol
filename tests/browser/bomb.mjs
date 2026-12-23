// Jogador no modo com bomba: compra, plantio pela tecla, queda, câmera de quem assiste, rodada nova e troca de lado. Uso: URL0='http://localhost:<porta>/?debug' node tests/browser/bomb.mjs <pasta das fotos> [qualidade] [cenário]
import { mkdirSync } from 'node:fs';
import { open } from './lib.mjs';
const [out, quality = 'low', map = 'Galpão 12'] = process.argv.slice(2);
if (!out) throw new Error('informe a pasta de saída');
mkdirSync(out, { recursive: true });
const { b, p, log } = await open({ w: 1366, h: 768 });
p.on('crash', () => { console.log('FALHA a aba caiu'); process.exit(1); });
const ok = (n, v) => { console.log(v ? 'ok  ' : 'FALHA', n); if (!v) process.exitCode = 1; };
const shot = (n) => p.screenshot({ path: `${out}/${n}.png`, timeout: 90000 });
const on = (f, ...a) => p.evaluate(`(${f})(app.game, app.game.run, app.game.run.sim, app.game.run.sim.bomb, ${a.map((x) => JSON.stringify(x)).join()})`);
const until = async (f, ms = 20000) => { const t = Date.now(); while (Date.now() - t < ms) { if (await on(f)) return true; await p.waitForTimeout(60); } return false; };
/** Bots sem reação, para a cena não depender da sorte. */
const calm = () => on('(g, r, s) => { for (const e of s.enemies) { e.stun(600); e.def = { ...e.def, sightRange: 0, hearing: 0 }; } }');

await p.evaluate((q) => { app.setSettings({ quality: q, autoResolution: false, resolution: 1 }); }, quality);
await shot('0-menu');
await p.getByRole('button', { name: /^Modo bomba/ }).click();
await p.getByRole('radio', { name: /^Polícia/ }).click(); await p.getByRole('radio', { name: 'Difícil', exact: true }).click(); await p.getByRole('radio', { name: map, exact: true }).click(); await shot('0b-montar');
await p.getByRole('button', { name: 'Começar partida' }).click(); await p.locator('.loading.ready').waitFor({ timeout: 120000 }); await p.keyboard.press('Escape');
ok('o cenário escolhido fica guardado', await p.getByRole('radio', { name: map, exact: true }).getAttribute('aria-checked') === 'true' && await p.locator('.plate h2').textContent() === map);
ok('a escolha fica guardada', await p.getByRole('radio', { name: /^Polícia/ }).getAttribute('aria-checked') === 'true' && await p.getByRole('radio', { name: 'Difícil', exact: true }).getAttribute('aria-checked') === 'true');
await p.getByRole('radio', { name: /^Ferrugem/ }).click(); await p.getByRole('radio', { name: 'Normal', exact: true }).click();
await p.getByRole('button', { name: 'Começar partida' }).click();
await p.locator('.loading.ready').waitFor({ timeout: 120000 });
await p.getByRole('button', { name: 'Começar' }).click();
await p.waitForFunction(() => app.game.phase === 'playing');
await calm();
ok('joga no cenário escolhido', await p.evaluate(() => app.game.run.sim.level.name) === map);

// ---- compra
ok('começa de pistola e sem colete', await on('(g, r, s) => s.player.weapon.def.id === "pistol" && s.player.armor === 0'));
const x0 = await on('(g, r, s) => s.player.pos.x + s.player.pos.z');
await p.keyboard.down('KeyW'); await p.waitForTimeout(600); await p.keyboard.up('KeyW');
ok('na compra não anda', Math.abs(await on('(g, r, s) => s.player.pos.x + s.player.pos.z') - x0) < 0.05);
await on('(g, r, s, m) => m.rules.wallet.earn(0, 8000)');
ok('comprou', await on('(g, r, s, m) => ["carbine", "military", "frag"].every((i) => m.purchase(i))'));
ok('a arma comprada aparece na mão', await until('(g, r) => r.vm.current === "carbine" && r.vm.guns.get("carbine")?.root.visible'));
const cls = (id) => p.locator(`.buy-item[data-id=${id}]`).getAttribute('class');
ok('loja aberta na compra, com motivo de recusa', await p.locator('.buy').isVisible() && /owned/.test(await cls('carbine')) && /side/.test(await cls('kit')));
await p.keyboard.press('Digit2'); await p.keyboard.press('Digit1'); await p.waitForTimeout(200);
ok('dois números compram', await on('(g, r, s) => s.player.slots[0].def.id === "smg"'));
const box = await p.locator('.buy-item[data-id=flash]').boundingBox(), from = await on('(g, r) => ({ x: r.hud.rounds.shop.x, y: r.hud.rounds.shop.y })'), yaw = await on('(g) => g.input.state.yaw');
await p.evaluate(([x, y]) => document.dispatchEvent(new MouseEvent('mousemove', { movementX: x, movementY: y })), [Math.max(-390, Math.min(390, box.x + 40 - from.x)), box.y + 10 - from.y]);
await p.evaluate(([x]) => document.dispatchEvent(new MouseEvent('mousemove', { movementX: x, movementY: 0 })), [box.x + 40 - from.x - Math.max(-390, Math.min(390, box.x + 40 - from.x))]);
await p.waitForTimeout(150); await shot('1-compra');
await p.mouse.down(); await p.mouse.up(); await p.waitForTimeout(150);
ok('o mouse compra e não gira a câmera', await on(`(g, r, s) => s.player.belt.count.flash === 1 && g.input.state.yaw === ${yaw}`));
await p.keyboard.press('KeyB'); await p.waitForTimeout(150);
ok('B fecha a loja', await p.locator('.buy').isHidden());
await on('(g, r, s, m) => m.purchase("carbine")'); await p.waitForTimeout(900);
await on('(g, r, s, m) => { m.rules.left = 0.1; }');
await p.waitForTimeout(400); await shot('1b-rodada');
ok('a rodada começou', await until('(g, r, s, m) => m.rules.phase === "live"'));

// ---- plantar
await on('(g, r, s, m) => { m.rules.bomb = { state: "carried", by: 0 }; const c = m.sites.B, q = [c.x, c.y, c.z]; Object.assign(s.player.pos, { x: q[0], y: q[1] + 0.02, z: q[2] }); g.input.state.pitch = -0.3; }');
await p.waitForTimeout(400);
ok('aviso de plantar', (await p.locator('.prompt-text').textContent()) === 'Segure para plantar a bomba' && await p.locator('.prompt').isVisible());
await p.keyboard.down('KeyE'); await p.waitForTimeout(1500); await shot('2-plantando');
ok('aviso de quanto falta', await p.locator('.act').isVisible() && /s$/.test(await p.locator('.act .work b').textContent()));
ok('barra andando', await on('(g, r, s, m) => m.rules.action?.kind === "plant" && m.rules.action.progress > 0.2'));
ok('plantou em B', await until('(g, r, s, m) => m.rules.phase === "planted" && m.rules.bomb.site === "B"'));
await p.keyboard.up('KeyE'); await p.waitForTimeout(700);
await on('(g) => { g.input.state.pitch = -0.75; }'); await p.waitForTimeout(300); await shot('2b-plantada');
ok('contagem no placar', Number(await p.locator('.rounds time').textContent()) > 30);

// ---- cair e assistir
await on('(g, r, s) => { const e = s.enemies.find((q) => q.alive && q.team === 1); s.hurtPlayer(s.humans[0], 9999, e.pos, undefined, { x: 0, y: 0, z: 1 }, { who: e, weapon: "smg" }); }');
await p.waitForTimeout(800); await shot('3-caido');
ok('passou a um aliado', await until('(g, r, s, m) => m.watching?.team === 0'));
await p.waitForTimeout(500); await shot('4-assistindo');
const one = await on('(g, r, s, m) => m.watching.id');
await p.mouse.down(); await p.waitForTimeout(150); await p.mouse.up(); await p.waitForTimeout(400); await shot('5-proximo');
ok('atirar passa ao próximo', (await on('(g, r, s, m) => m.watching.id')) !== one);
ok('câmera perto do assistido e fora da parede', await on('(g, r, s, m) => { const c = g.renderer.camera.position, e = m.watching.pos; return Math.hypot(c.x - e.x, c.z - e.z) < 3.2 && s.phys.clear(e.x, e.y + 1.6, e.z, c.x, c.y, c.z, ((0xffff << 16) | 1) >>> 0); }'));

// ---- rodada nova
const old = await on('(g, r, s) => s.enemies.length');
await on('(g, r, s, m) => { const b = m.rules.bomb.at; g.freeCam = { p: [b.x + 9, b.y + 3, b.z + 7], yaw: 0.9, pitch: -0.2 }; m.rules.left = 0.4; }');
await until('(g, r, s, m) => m.rules.phase === "ended"');
await p.waitForTimeout(150); await shot('5b-explosao'); await p.locator('.round-end').waitFor(); await shot('5c-fim-da-rodada');
await on('(g) => { g.freeCam = null; }');
ok('as 13 rodadas cabem no quadro', await p.evaluate(() => { const q = document.querySelector('.round-end .plate').getBoundingClientRect(), l = [...document.querySelectorAll('.round-end .trail-line li')].map((e) => e.getBoundingClientRect()); return l.length === 13 && l.every((e) => e.top === l[0].top && e.right <= q.right); }));
ok('fim da rodada na tela', /explodiu em B/.test(await p.locator('.round-end').textContent()));
await on('(g, r, s, m) => { m.rules.left = 0.1; }');
ok('voltou na rodada 2, só de pistola', await until('(g, r, s, m) => m.rules.round === 2 && s.player.alive && s.player.weapon.def.id === "pistol" && s.player.armor === 0 && m.watching === null'));
ok('corpos da rodada passada saíram', await until(`(g, r) => r.enemies.size === 9 && [...r.enemies.keys()].every((id) => id >= ${old})`));
await p.waitForTimeout(500); await shot('6-rodada-2');

// ---- troca de lado
await on('(g, r, s, m) => { const w = m.rules; w.round = 6; w.enter("ended", 2.5); }');
await p.waitForTimeout(700); await shot('6b-troca');
ok('aviso da troca de lado', /Agora você defende/.test(await p.locator('.round-end').textContent()));
ok('virou defesa', await until('(g, r, s, m) => m.rules.round === 7 && m.rules.sideOf(0) === "defense"'));
await calm(); await p.waitForTimeout(700); await p.keyboard.down('Tab'); await p.waitForTimeout(200); await shot('6c-placar'); await p.keyboard.up('Tab'); await p.keyboard.press('KeyB'); await p.waitForTimeout(200); await shot('7-defesa');
ok('kit à venda só agora', await on('(g, r, s, m) => m.offers.find((o) => o.id === "kit").refused === null && m.purchase("kit")'));
await on(`(g, r, s, m) => { const w = m.rules; w.left = 0.05; }`); await until('(g, r, s, m) => m.rules.phase === "live"');
await on(`(g, r, s, m) => { const w = m.rules, q = [...s.nav.open].map((n) => s.nav.point(n)).filter(([x, y, z]) => y < 0.5 && x > 38 && x < 42 && z > -4 && z < 0)[0], at = { x: q[0], y: q[1], z: q[2] }; w.bomb = { state: "planted", site: "B", at }; w.enter("planted", 30); Object.assign(s.player.pos, { x: at.x, y: at.y + 0.02, z: at.z }); }`);
await p.keyboard.down('KeyE'); await p.waitForTimeout(3500); await shot('8-desarmando');
ok('desarmou com kit', await until('(g, r, s, m) => m.rules.phase === "ended" && m.rules.score.reduce((a, b) => a + b) === 2', 9000));
await p.keyboard.up('KeyE');

// ---- pausa e quadros por segundo com todos em ação
await on('(g, r, s, m) => { m.rules.enter("buy", 0.1); m.rules.left = 0; }');
const fps = await p.evaluate(async () => { let n = 0; const t = performance.now(); while (performance.now() - t < 5000) { await new Promise(requestAnimationFrame); n++; } return n / 5; });
console.log(`quadros por segundo: ${fps.toFixed(0)}`);
await p.evaluate(() => app.game.pause()); await p.locator('.pause').waitFor(); ok('pausa', await p.getByRole('button', { name: 'Reiniciar partida' }).isVisible()); await shot('9-pausa');
await p.evaluate(() => app.resume()); await p.waitForFunction(() => app.game.phase === 'playing');
await on('(g, r, s, m) => { const w = m.rules; w.score[0] = 7; w.enter("ended", 0.1); }');
await p.locator('.bomb-result').waitFor({ timeout: 15000 }); await p.waitForTimeout(400); await shot('10-resultado');
ok('resultado da partida', /Vitória do seu time/.test(await p.locator('.bomb-result').textContent()));
await p.getByRole('button', { name: 'Mudar a partida' }).click(); ok('volta a montar a partida', await p.getByRole('button', { name: 'Começar partida' }).isVisible());
await p.getByRole('button', { name: 'Voltar' }).click(); ok('volta ao menu', await p.locator('.menu').isVisible());
console.log(log().filter((l) => !/deprecated/.test(l)).join('\n')); await b.close();
