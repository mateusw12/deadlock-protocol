import { defaultMatch, type MatchConfig } from '../match/config';
import { parseSave, type SaveData } from '../persistence/save';
import { MAX_HUMANS, NET_VERSION, parseClient, type ClientMsg, type Guest, type Refusal, type ServerMsg, type Side, type Tick } from './protocol';

/** Uma conexão, seja WebSocket ou teste. */
export interface Peer { send(m: ServerMsg): void; close(): void }
export interface Line { message(raw: string): void; close(): void }
export interface Seat { id: number; name: string; side: Side; save: SaveData; peer: Peer }
/** A partida em andamento; a sala só repassa. */
export interface Session { ready(id: number): void; input(id: number, ticks: readonly Tick[]): void; leave(id: number): void; stop(): void }
export type StartSession = (match: MatchConfig, seed: number, seats: readonly Seat[], over: () => void) => Session;

/** Sala única do servidor: o primeiro a entrar é o dono, escolhe a partida e começa. */
export class Room {
  private readonly seats: Seat[] = [];
  private match: MatchConfig = defaultMatch();
  private session: Session | null = null;
  private next = 0;

  constructor(private readonly levels: number, private readonly start: StartSession, private readonly urls: () => string[] = () => []) {}

  /** Liga uma conexão; devolve como entregar o que chega dela e como avisar que caiu. */
  connect(peer: Peer): Line {
    let me: Seat | null = null;
    return {
      message: (raw) => {
        const m = parseClient(raw, this.levels);
        if (!m) return;
        if (me) this.handle(me, m); else if (m.t === 'enter') me = this.enter(peer, m);
      },
      close: () => { if (me) this.leave(me); me = null; },
    };
  }

  private enter(peer: Peer, m: Extract<ClientMsg, { t: 'enter' }>): Seat | null {
    const why: Refusal | null = m.v !== NET_VERSION ? 'version' : this.session ? 'playing' : this.seats.length >= MAX_HUMANS ? 'full' : null;
    if (why) { peer.send({ t: 'refused', why }); peer.close(); return null; }
    const seat: Seat = { id: this.next++, name: m.name, side: 'same', save: parseSave(m.save, this.levels), peer };
    this.seats.push(seat);
    this.tell('room');
    return seat;
  }

  private handle(s: Seat, m: ClientMsg): void {
    const host = s === this.seats[0];
    if (this.session) {
      if (m.t === 'input') this.session.input(s.id, m.ticks); else if (m.t === 'ready') this.session.ready(s.id);
      return;
    }
    if (m.t === 'side' && !host) s.side = m.side;
    else if (m.t === 'config' && host) this.match = this.roomy(m.match);
    else if (m.t === 'begin' && host) {
      this.match = this.roomy(this.match);
      const seed = (Math.random() * 1e9) | 0;
      this.tell('load', seed);
      this.session = this.start(this.match, seed, [...this.seats], () => this.end());
      return;
    } else return;
    this.tell('room');
  }

  /** O time precisa de lugar para todos os humanos que escolheram o mesmo lado. */
  private roomy(m: MatchConfig): MatchConfig { return { ...m, perTeam: Math.max(m.perTeam, this.seats.filter((s, i) => i === 0 || s.side === 'same').length) }; }

  private leave(s: Seat): void {
    const host = s === this.seats[0], i = this.seats.indexOf(s);
    if (i < 0) return;
    this.seats.splice(i, 1);
    if (!host) { if (this.session) this.session.leave(s.id); else this.tell('room'); return; }
    // Sem o dono não há quem escolha a próxima partida: a sala fecha para todos.
    this.session?.stop();
    this.session = null;
    this.match = defaultMatch();
    for (const q of this.seats.splice(0)) { q.peer.send({ t: 'closed' }); q.peer.close(); }
  }

  /** Fim da partida: todos voltam à sala. */
  private end(): void { this.session = null; this.tell('room'); }

  private tell(t: 'room' | 'load', seed = 0): void {
    const guests: Guest[] = this.seats.map((s, i) => ({ id: s.id, name: s.name, side: s.side, host: i === 0 }));
    for (const s of this.seats) s.peer.send(t === 'load' ? { t, you: s.id, guests, match: this.match, seed } : { t, you: s.id, guests, match: this.match, urls: this.urls() });
  }
}
