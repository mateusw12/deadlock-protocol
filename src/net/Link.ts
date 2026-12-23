import type { SaveData } from '../persistence/save';
import { NET_PATH, NET_VERSION, pack, type ClientMsg, type Refusal, type ServerMsg, type Snap } from './protocol';

export type RoomState = Extract<ServerMsg, { t: 'room' }>;
export type LoadOrder = Extract<ServerMsg, { t: 'load' }>;
export interface LinkHooks {
  room(m: RoomState): void;
  load(m: LoadOrder): void;
  snap(m: Snap): void;
  /** Fim da conexão, por qualquer motivo que não seja `leave`. `never`: nem chegou a conectar. */
  lost(why: Refusal | 'closed' | 'dropped' | 'never'): void;
}

/** Conexão deste navegador com a sala do computador que serviu a página. */
export class Link {
  private readonly ws: WebSocket;
  private done = false;

  constructor(name: string, save: SaveData, private readonly on: LinkHooks) {
    let opened = false;
    this.ws = new WebSocket(`${location.protocol === 'https:' ? 'wss' : 'ws'}://${location.host}${NET_PATH}`);
    this.ws.onopen = () => { opened = true; this.send({ t: 'enter', v: NET_VERSION, name, save: JSON.stringify(save) }); };
    this.ws.onmessage = (e) => { if (!this.done) this.take(JSON.parse(String(e.data)) as ServerMsg); };
    this.ws.onclose = () => this.end(opened ? 'dropped' : 'never');
  }

  readonly send = (m: ClientMsg): void => { if (this.ws.readyState === WebSocket.OPEN) this.ws.send(pack(m)); };
  leave(): void { this.done = true; this.ws.close(); }

  private end(why: Parameters<LinkHooks['lost']>[0]): void { if (this.done) return; this.leave(); this.on.lost(why); }
  private take(m: ServerMsg): void {
    switch (m.t) {
      case 'room': this.on.room(m); break;
      case 'load': this.on.load(m); break;
      case 'snap': this.on.snap(m); break;
      case 'refused': this.end(m.why); break;
      case 'closed': this.end('closed'); break;
    }
  }
}
