import type { Server } from 'node:http';
import type { AddressInfo } from 'node:net';
import { createServer, type Plugin } from 'vite';
import { defineConfig } from 'vitest/config';

/** Partida em rede local: o mesmo servidor que entrega o jogo atende a sala. As regras só são carregadas quando alguém entra. */
function lan(): Plugin {
  type Room = typeof import('./src/net/server');
  const listen = (http: Server, load: () => Promise<unknown>): void => {
    http.on('upgrade', (req, socket, head) => {
      if (req.url !== '/sala') return;
      load().then((m) => (m as Room).join(req, socket, head, http.address() as AddressInfo | null)).catch((e: unknown) => { console.error(e); socket.destroy(); });
    });
  };
  return {
    name: 'rede-local',
    configureServer(s) { if (s.httpServer) listen(s.httpServer as Server, () => s.ssrLoadModule('/src/net/server.ts')); },
    configurePreviewServer(s) {
      let rules: ReturnType<typeof createServer> | null = null;
      listen(s.httpServer as Server, async () => (await (rules ??= createServer({ configFile: false, appType: 'custom', logLevel: 'error', server: { middlewareMode: true, hmr: false, ws: false, watch: null }, optimizeDeps: { noDiscovery: true, include: [] } }))).ssrLoadModule('/src/net/server.ts'));
    },
  };
}

export default defineConfig({
  base: './',
  plugins: [lan()],
  build: {
    target: 'es2022',
    chunkSizeWarningLimit: 3500,
    rollupOptions: {
      output: {
        manualChunks: { three: ['three'], rapier: ['@dimforge/rapier3d-compat'] },
      },
    },
  },
  test: { include: ['tests/**/*.test.ts'], environment: 'node' },
});
