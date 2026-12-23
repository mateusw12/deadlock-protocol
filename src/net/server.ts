import type { IncomingMessage } from 'node:http';
import type { AddressInfo } from 'node:net';
import { networkInterfaces } from 'node:os';
import type { Duplex } from 'node:stream';
import { WebSocketServer, type WebSocket } from 'ws';
import { initPhysics } from '../core/physics';
import { LEVEL_COUNT } from '../levels';
import { pack } from './protocol';
import { Room } from './Room';
import { realClock, ServerMatch, type Clock } from './ServerMatch';

/** Sem resposta neste tempo, a conexão caiu mesmo que o sistema não avise. */
const PING_MS = 4000;
const wss = new WebSocketServer({ noServer: true, maxPayload: 64 * 1024 });
let bound: AddressInfo | null = null;

/** Endereços que o colega digita no navegador; vazio quando o servidor só atende este computador. */
function urls(): string[] {
  if (!bound || bound.address === '127.0.0.1' || bound.address === '::1') return [];
  const { port } = bound;
  return Object.values(networkInterfaces()).flatMap((l) => l ?? []).filter((a) => a.family === 'IPv4' && !a.internal && !a.address.startsWith('169.254.')).map((a) => `http://${a.address}:${port}`);
}

/** Um erro nas regras encerra a partida, não o servidor. */
const clock: Clock = (step) => {
  const halt = realClock(() => {
    try { step(); } catch (e) {
      console.error(e);
      halt();
      for (const c of wss.clients) c.terminate();
    }
  });
  return halt;
};

const room = new Room(LEVEL_COUNT, (match, seed, seats, over) => new ServerMatch(match, seed, seats, over, clock), urls);

function connect(ws: WebSocket): void {
  const line = room.connect({ send: (m) => { if (ws.readyState === ws.OPEN) ws.send(pack(m)); }, close: () => ws.close() });
  let alive = true;
  const beat = setInterval(() => { if (!alive) { ws.terminate(); return; } alive = false; ws.ping(); }, PING_MS);
  ws.on('pong', () => { alive = true; });
  ws.on('message', (d) => line.message(String(d)));
  ws.on('error', () => ws.terminate());
  ws.on('close', () => { clearInterval(beat); line.close(); });
}

/** Recebe um pedido de conexão em `NET_PATH`. Só vale para páginas servidas por este mesmo endereço. */
export async function join(req: IncomingMessage, socket: Duplex, head: Buffer, address: AddressInfo | null): Promise<void> {
  if (req.headers.origin !== `http://${req.headers.host}`) { socket.destroy(); return; }
  bound = address;
  await initPhysics();
  wss.handleUpgrade(req, socket, head, connect);
}
