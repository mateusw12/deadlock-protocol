// Fotos das fases usadas no menu, na campanha e no carregamento. Uso: node tests/browser/shots.mjs <pasta> [qualidade]
import { mkdirSync } from 'node:fs';
import { open } from './lib.mjs';
const [out, quality = 'high'] = process.argv.slice(2);
if (!out) throw new Error('informe a pasta de saída');
mkdirSync(out, { recursive: true });
const CAMS = [
  ['warehouse', 0, 1.7, 26, 0], ['station', 22, 1.7, -9, 1.2], ['city', 2, 1.8, 40, 0.1], ['lab', 0, 1.7, 26, 0], ['port', 24, 1.8, 47, 0.2],
];
const { b, p, log } = await open({ w: 1920, h: 1080 });
for (const [i, [id, x, y, z, yaw]] of CAMS.entries()) {
  await p.evaluate(([l, q]) => { app.setSettings({ quality: q, autoResolution: false, resolution: 1 }); app.save = { ...app.save, completed: 4 }; app.play(l); }, [i, quality]);
  await p.waitForFunction(() => app.game.phase === 'ready', null, { timeout: 90000 });
  await p.evaluate(([x, y, z, yaw]) => { document.querySelector('.ui').style.display = 'none'; const g = app.game; g.freeCam = { p: [x, y, z], yaw, pitch: -0.04, fov: 72 }; for (let i = 0; i < 6; i++) g.draw(0.1); }, [x, y, z, yaw]);
  await p.screenshot({ path: `${out}/${id}.png`, timeout: 90000 });
  await p.evaluate(() => { document.querySelector('.ui').style.display = ''; app.quit(); });
}
console.log(log().join('\n')); await b.close();
