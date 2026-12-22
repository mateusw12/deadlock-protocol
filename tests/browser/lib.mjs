/** Abre o jogo num navegador de verdade e junta erros de console e rede. */
import pw from 'playwright-core';
export const URL0 = process.env.URL0 ?? 'http://localhost:5173/?debug';
export async function open({ w = 1600, h = 900, browser = 'chrome', url = URL0, args = [] } = {}) {
  const b = browser === 'firefox' ? await pw.firefox.launch({ channel: 'moz-firefox', headless: true }) : await pw.chromium.launch({ channel: 'chrome', headless: true, args: ['--use-angle=d3d11', '--enable-gpu', '--ignore-gpu-blocklist', '--autoplay-policy=no-user-gesture-required', ...args] });
  const p = await b.newPage({ viewport: { width: w, height: h } });
  const log = [];
  p.on('console', (m) => { if (m.type() !== 'log' && m.type() !== 'debug' && m.type() !== 'info') log.push(`${m.type()}: ${m.text().slice(0, 400)}`); });
  p.on('pageerror', (e) => log.push('PAGEERROR ' + (e.stack ?? e.message).slice(0, 700)));
  p.on('requestfailed', (r) => log.push('FAILED ' + r.url()));
  p.on('response', (r) => { if (r.status() >= 400) log.push(r.status() + ' ' + r.url()); });
  await p.goto(url);
  return { b, p, log: () => [...new Set(log)] };
}
