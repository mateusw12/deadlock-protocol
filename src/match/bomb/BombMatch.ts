import type { P3 } from '../../core/events';
import type { Rng } from '../../core/rng';
import type { Team } from '../../enemies/Enemy';
import type { SquadId } from '../squads';
import { BUY_TIME, DEFUSE_PRIZE, DEFUSE_RANGE, DEFUSE_TIME, END_TIME, FUSE_TIME, HALF_ROUNDS, KIT, KIT_TIME, LIVE_TIME, PER_TEAM, PICKUP_RANGE, PLANT_PRIZE, PLANT_TIME, WIN_ROUNDS } from './rules';
import { Wallet } from './Wallet';

export type Side = 'attack' | 'defense';
export type Phase = 'buy' | 'live' | 'planted' | 'ended' | 'over';
export type Site = 'A' | 'B';
export type EndReason = 'elimination' | 'explosion' | 'defuse' | 'time';

export type Bomb =
  | { readonly state: 'carried'; readonly by: number }
  | { readonly state: 'dropped'; readonly at: P3 }
  | { readonly state: 'planted'; readonly site: Site; readonly at: P3 };

export interface Fighter {
  /** Posição na lista: 0 a 4 são do time 0, 5 a 9 do time 1. */
  readonly id: number;
  readonly team: Team;
  readonly alive: boolean;
  /** O que comprou e ainda carrega. */
  readonly items: readonly string[];
}

export type BombEvent =
  | { type: 'phase'; phase: Phase; round: number }
  | { type: 'round'; round: number; attacker: Team; carrier: number }
  /** Troca de lado ou sorteio da decisiva: dinheiro e armas recomeçam. */
  | { type: 'sides'; attacker: Team; decisive: boolean }
  | { type: 'dropped'; by: number; at: P3 }
  | { type: 'picked'; by: number }
  | { type: 'planted'; by: number; site: Site; at: P3 }
  | { type: 'defused'; by: number }
  | { type: 'exploded'; site: Site; at: P3 }
  | { type: 'roundEnd'; round: number; winner: Team; side: Side; reason: EndReason }
  | { type: 'matchEnd'; winner: Team; score: readonly [number, number] };

/** Plantar ou desarmar em andamento. */
type Act = { by: number; left: number; total: number } & ({ kind: 'plant'; site: Site; at: P3 } | { kind: 'defuse' });
type Mutable<T> = { -readonly [K in keyof T]: T[K] };

/** Quem ataca é sempre a Ferrugem: na troca de lado, os jogadores trocam também de roupa. */
export const SQUAD_OF: Readonly<Record<Side, SquadId>> = { attack: 'rust', defense: 'police' };

/** Folga para somas de dt: passos pequenos e um passo grande precisam cair no mesmo instante. */
const EPS = 1e-6;
const rival = (t: Team): Team => (t === 0 ? 1 : 0);

/**
 * Partida de rodadas com bomba. Lógica pura: não conhece mapa, relógio nem personagens.
 * Quem chama avisa mortes e ações e depois avança o tempo; mortes avisadas entre dois `update` valem como simultâneas.
 */
export class BombMatch {
  phase: Phase = 'buy';
  /** Segundos que faltam na fase. */
  left = 0;
  /** Rodada atual, a partir de 1. */
  round = 0;
  attacker: Team;
  bomb: Bomb = { state: 'carried', by: 0 };
  /** O que cada time recebeu pelo fim da última rodada. */
  prizes: readonly [number, number] = [0, 0];
  /** Rodadas vencidas por time. */
  readonly score: [number, number] = [0, 0];
  private readonly crew: Mutable<Fighter>[] = [];
  private readonly wallet: Wallet;
  private act: Act | null = null;
  private events: BombEvent[] = [];

  /** `side` é o lado inicial do time 0. */
  constructor(private readonly rng: Rng, side: Side = 'attack') {
    for (const team of [0, 1] as const) for (let i = 0; i < PER_TEAM; i++) this.crew.push({ id: this.crew.length, team, alive: true, items: [] });
    this.wallet = new Wallet(this.crew.map((m) => m.team));
    this.attacker = side === 'attack' ? 0 : 1;
    this.startRound();
  }

  get members(): readonly Fighter[] { return this.crew; }
  /** Quem fechou a partida; já vale durante a pausa da última rodada. */
  get winner(): Team | null { return this.score[0] >= WIN_ROUNDS ? 0 : this.score[1] >= WIN_ROUNDS ? 1 : null; }
  /** Quem está plantando ou desarmando, com progresso de 0 a 1. */
  get action(): { kind: 'plant' | 'defuse'; by: number; progress: number } | null {
    const a = this.act;
    return a && { kind: a.kind, by: a.by, progress: Math.min(1, Math.max(0, 1 - a.left / a.total)) };
  }
  /** Chão onde a bomba está sendo posta. */
  get placing(): P3 | null { return this.act?.kind === 'plant' ? this.act.at : null; }
  /** Identidade atual de cada time. */
  get squads(): readonly [SquadId, SquadId] { return [SQUAD_OF[this.sideOf(0)], SQUAD_OF[this.sideOf(1)]]; }
  sideOf(team: Team): Side { return team === this.attacker ? 'attack' : 'defense'; }
  money(id: number): number { return this.wallet.of(id); }
  alive(team: Team): number { return this.crew.filter((m) => m.team === team && m.alive).length; }
  drain(): BombEvent[] { const out = this.events; this.events = []; return out; }

  /** Compra um item; falso fora da fase de compra, sem saldo ou se o item não é do lado dele. */
  buy(id: number, item: string, price: number): boolean {
    const m = this.crew[id];
    if (!m || this.phase !== 'buy' || (item === KIT && this.sideOf(m.team) !== 'defense') || !this.wallet.spend(id, price)) return false;
    m.items = [...m.items, item];
    return true;
  }

  /** Gasta um item de uso único, como granada. */
  use(id: number, item: string): void {
    const m = this.crew[id], i = m ? m.items.indexOf(item) : -1;
    if (m && i >= 0) m.items = m.items.filter((_, k) => k !== i);
  }

  /** Morte de `victim` em `at`; `by` nulo é queda sem autor. O fim por eliminação sai no próximo `update`. */
  kill(by: number | null, victim: number, at: P3): void {
    const v = this.crew[victim];
    // Entre o fim da rodada e a próxima não há prêmio, mas quem cai também perde o que levava.
    const over = this.phase === 'ended';
    if (!v?.alive || (!this.fighting && !over)) return;
    v.alive = false;
    v.items = [];
    if (over) return;
    if (by !== null) this.wallet.kill(by, victim);
    this.release(victim);
    if (this.bomb.state !== 'carried' || this.bomb.by !== victim) return;
    this.bomb = { state: 'dropped', at: { ...at } };
    this.events.push({ type: 'dropped', by: victim, at: { ...at } });
  }

  /** Atacante vivo recolhe a bomba do chão, se estiver perto. */
  pickup(id: number, distance: number): boolean {
    if (this.phase !== 'live' || this.bomb.state !== 'dropped' || !this.ready(id, 'attack') || !(distance <= PICKUP_RANGE)) return false;
    this.bomb = { state: 'carried', by: id };
    this.events.push({ type: 'picked', by: id });
    return true;
  }

  /** Começa ou continua a plantar; pode ser chamado a cada quadro. Sem ponto ou em movimento, interrompe. */
  plant(id: number, site: Site | null, at: P3, still = true): boolean {
    if (this.phase !== 'live' || this.bomb.state !== 'carried' || this.bomb.by !== id || !site || !still) { this.release(id); return false; }
    if (this.act?.kind !== 'plant' || this.act.site !== site) this.act = { kind: 'plant', by: id, left: PLANT_TIME, total: PLANT_TIME, site, at: { ...at } };
    return true;
  }

  /** Começa ou continua a desarmar; pode ser chamado a cada quadro. Longe ou em movimento, interrompe. */
  defuse(id: number, distance: number, still = true): boolean {
    if (this.phase !== 'planted' || !this.ready(id, 'defense') || !(distance <= DEFUSE_RANGE) || !still) { this.release(id); return false; }
    if (this.act) return this.act.by === id;
    const total = this.defuseTime(id);
    this.act = { kind: 'defuse', by: id, left: total, total };
    return true;
  }

  /** Segundos que este participante leva para desarmar. */
  defuseTime(id: number): number { return this.crew[id]?.items.includes(KIT) ? KIT_TIME : DEFUSE_TIME; }

  /** Mover, soltar o botão ou morrer: o progresso volta a zero. */
  release(id: number): void { if (this.act?.by === id) this.act = null; }

  /** Avança o tempo; o que sobra de uma fase é gasto nas seguintes. */
  update(dt: number): void {
    let rest = dt > 0 ? dt : 0;
    this.checkWipe();
    while (this.phase !== 'over') {
      // No empate com o relógio, plantar e desarmar valem.
      const act = this.act && this.act.left <= this.left + EPS ? this.act : null;
      const next = act ? act.left : this.left;
      if (rest < next - EPS) {
        this.left -= rest;
        if (this.act) this.act.left -= rest;
        return;
      }
      // Pode ficar um pouco negativo; a diferença volta para a fase seguinte.
      rest -= next;
      if (act) this.finish(act); else this.timeout();
    }
  }

  private get fighting(): boolean { return this.phase === 'live' || this.phase === 'planted'; }
  private ready(id: number, side: Side): boolean { const m = this.crew[id]; return !!m?.alive && this.sideOf(m.team) === side; }

  private enter(phase: Phase, left: number): void {
    this.phase = phase;
    this.left = left;
    this.act = null;
    this.events.push({ type: 'phase', phase, round: this.round });
  }

  private startRound(): void {
    this.round++;
    const decisive = this.round === HALF_ROUNDS * 2 + 1;
    if (decisive || this.round === HALF_ROUNDS + 1) {
      this.attacker = decisive ? this.rng.pick([0, 1] as const) : rival(this.attacker);
      this.wallet.reset();
      for (const m of this.crew) m.items = [];
      this.events.push({ type: 'sides', attacker: this.attacker, decisive });
    }
    for (const m of this.crew) m.alive = true;
    const carrier = this.rng.pick(this.crew.filter((m) => m.team === this.attacker)).id;
    this.bomb = { state: 'carried', by: carrier };
    this.events.push({ type: 'round', round: this.round, attacker: this.attacker, carrier });
    this.enter('buy', BUY_TIME);
  }

  /** Eliminação. Com a bomba plantada, só a queda da defesa encerra, e só se sobrou atacante. */
  private checkWipe(): void {
    if (!this.fighting) return;
    const attack = this.alive(this.attacker), defense = this.alive(rival(this.attacker));
    if (this.phase === 'live' && attack === 0) this.endRound('defense', 'elimination');
    else if (defense === 0 && attack > 0) this.endRound('attack', 'elimination');
  }

  private finish(act: Act): void {
    if (act.kind === 'plant') {
      this.bomb = { state: 'planted', site: act.site, at: act.at };
      this.wallet.earn(act.by, PLANT_PRIZE);
      this.events.push({ type: 'planted', by: act.by, site: act.site, at: { ...act.at } });
      this.enter('planted', FUSE_TIME);
    } else {
      this.wallet.earn(act.by, DEFUSE_PRIZE);
      this.events.push({ type: 'defused', by: act.by });
      this.endRound('defense', 'defuse');
    }
  }

  private timeout(): void {
    if (this.phase === 'buy') this.enter('live', LIVE_TIME);
    else if (this.phase === 'live') this.endRound('defense', 'time');
    else if (this.phase === 'planted') {
      if (this.bomb.state === 'planted') this.events.push({ type: 'exploded', site: this.bomb.site, at: { ...this.bomb.at } });
      this.endRound('attack', 'explosion');
    } else if (this.winner === null) this.startRound();
    else {
      this.enter('over', 0);
      this.events.push({ type: 'matchEnd', winner: this.winner, score: [...this.score] });
    }
  }

  private endRound(side: Side, reason: EndReason): void {
    const winner = side === 'attack' ? this.attacker : rival(this.attacker);
    this.score[winner]++;
    this.prizes = this.wallet.round(winner);
    this.events.push({ type: 'roundEnd', round: this.round, winner, side, reason });
    this.enter('ended', END_TIME);
  }
}
