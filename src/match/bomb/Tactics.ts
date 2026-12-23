import type { P3 } from '../../core/events';
import { SIGHT_MASK } from '../../core/physics';
import type { Lob } from '../../enemies/doctrine';
import type { Enemy, Orders, TargetView, Team } from '../../enemies/Enemy';
import type { BotSkill } from '../config';
import type { MatchWorld } from '../TeamMatch';
import { floorOf, grow, middle, routes, siteAt, type Arena } from './arenas';
import type { BombMatch, Side, Site } from './BombMatch';
import { DEFUSE_RANGE } from './rules';

/** Um bot em campo e o lugar dele na partida. */
export interface Bot { readonly id: number; readonly team: Team; readonly body: Enemy }

interface Task extends Orders { at: P3 }
/** Onde esperar, por onde passar (nulo depois de passar) e aonde chegar. Com estratégia, `stage` é onde o time se reúne antes de entrar (nulo depois), e `door`, a entrada que ele usa ou vigia; `hide`, como se esconde depois de plantar. */
interface Plan { wait: P3; via: P3 | null; spot: P3; delay: number; stage?: P3 | null; door?: P3; hide?: Orders['hide'] }
/** Os dois caminhos até um ponto: a metade de cada um, para separar o time, a entrada que ele usa e o último lugar fora da vista de quem está lá dentro. */
interface Approach { halves: P3[]; doors: P3[]; stages: P3[] }

const SITES: readonly Site[] = ['A', 'B'];
const other = (s: Site): Site => (s === 'A' ? 'B' : 'A');
const flat = (a: P3, b: P3): number => Math.hypot(a.x - b.x, a.z - b.z);
/** Segundos entre duas revisões das ordens. */
const REVIEW = 0.25;
/** Ritmo do ataque: segundos de rodada até entrar, da investida à espera longa. */
const PACES: readonly number[] = [3, 11, 16, 22];
/** Espera máxima da defesa para retomar o ponto junta. */
const REGROUP = 22;
/** Atraso de cada um ao sair, em segundos. Cinco juntos passariam por cima de qualquer defesa, tanto mais quanto pior a pontaria dela: por isso entram espalhados. */
const STAGGER: Record<BotSkill, number> = { easy: 18, normal: 11, hard: 2, extreme: 2 };
/** Chance de o ataque ler a defesa e entrar inteiro pelo lado fraco. Com pontaria boa, quem espera leva vantagem, e isto a compensa. */
const READ: Record<BotSkill, number> = { easy: 0, normal: 0, hard: 0.8, extreme: 1 };
/** Quem leva a bomba espera tanto tempo sem ninguém do time ver adversário, mas não mais que o limite. */
const CLEAR = 1.5;
const CLEAR_MAX = 9;
/** Quem corre para o objetivo só para por adversário mais perto que isto; quem abre caminho, por um pouco mais longe. */
const DRIVEN = 14;
const ESCORT = 26;
/** Com este tempo de rodada, o ataque entra do jeito que estiver. */
const HURRY = 45;
/** Com a bomba na mão do jogador, a esta distância o ponto escolhido fica claro. */
const LEAD = 20;
/** Perto do ponto: adversário visto aqui chama reforço. */
const ALARM = 26;
/** Segundos sem notícia até a defesa voltar a se dividir. */
const CALM = 12;

/** Distâncias em que as granadas de entrada saem: nem do outro lado do mapa, nem em cima do ponto. */
const ENTRY_MIN = 9;
const ENTRY_MAX = 24;
/** Quanto pesa, na escolha do esconderijo, ser visto de todos os lados. */
const EXPOSED = 24;
/** Espera máxima pelo time na reunião e, reunido, até as granadas fazerem efeito. */
const GATHER = 9;
const POP = 1.7;

/** O que cada bot faz pelo objetivo. Combate, mira e abrigo continuam com o próprio bot. */
export class Tactics {
  private readonly tasks = new Map<number, Task>();
  private readonly plans = new Map<number, Plan>();
  private readonly ways: Record<Side, Record<Site, Approach>>;
  private readonly area: Record<Site, P3[]>;
  private readonly mid: Record<Site, P3>;
  private readonly floor: Record<Site, P3[]>;
  /** Ponto que o ataque escolheu e que cada defensor guarda. */
  private target: Site = 'A';
  private readonly posts = new Map<number, { site: Site; spot: P3; look: P3; until: number; hide: Orders['hide'] }>();
  private readonly alarm: Record<Site, number> = { A: -99, B: -99 };
  /** Quem deixa o ponto calmo para ajudar no outro, e quando sai. */
  private readonly shift = new Map<number, number>();
  private clock = 0;
  private next = 0;
  private started = 0;
  private goAt = 0;
  private contactAt = 0;
  private pushing = false;
  private pushedAt = 0;
  private planted = false;
  /** Quando o primeiro chegou à reunião e quando o time entra. */
  private gathered = Infinity;
  private entered = Infinity;

  constructor(private readonly w: MatchWorld, private readonly m: BombMatch, private readonly arena: Arena, private readonly skill: BotSkill) {
    const { nav } = w, sites = arena.sites;
    // Longe da borda: quem para um pouco antes do lugar ainda está dentro do ponto.
    this.floor = { A: floorOf(nav, grow(sites.A, -1)), B: floorOf(nav, grow(sites.B, -1)) };
    this.mid = { A: middle(nav, sites.A), B: middle(nav, sites.B) };
    const around = (c: P3): P3[] => Array.from(nav.open, (n): P3 => ({ x: nav.px[n]!, y: nav.py[n]!, z: nav.pz[n]! })).filter((p) => flat(p, c) < 15 && Math.abs(p.y - c.y) < 1.5);
    this.area = { A: around(this.mid.A), B: around(this.mid.B) };
    const way = (side: Side, site: Site): Approach => {
      const paths = routes(nav, arena.bases[side], sites[site]).filter((p) => p.length);
      const inner = this.area[site].filter((p) => flat(p, this.mid[site]) < 9), watch = inner.filter((_, i) => i % Math.ceil(inner.length / 16) === 0);
      const stage = (p: P3[]): P3 => [...p.entries()].reverse().find(([i, q]) => i > p.length / 2 && flat(q, this.mid[site]) > ENTRY_MIN && !watch.some((o) => this.sees(o, q)))?.[1] ?? p[Math.floor(p.length / 2)]!;
      return { halves: paths.map((p) => p[Math.floor(p.length / 2)]!), doors: paths.map((p) => p[Math.max(0, p.length - 16)]!), stages: paths.map(stage) };
    };
    this.ways = { attack: { A: way('attack', 'A'), B: way('attack', 'B') }, defense: { A: way('defense', 'A'), B: way('defense', 'B') } };
  }

  private sees(a: P3, b: P3): boolean { return this.w.phys.clear(a.x, a.y + 1.5, a.z, b.x, b.y + 1.3, b.z, SIGHT_MASK); }

  /** Cerco: entra por dois lados com a arma apontada, cega a porta vigiada e luta de esconderijos. */
  private get siege(): boolean { return this.w.level.difficulty.doctrine?.siege === true; }

  /** Granadas para tomar um lugar: a luz cega quem o guarda e a fumaça fecha as portas por onde chega ajuda. */
  private entry(b: Bot, at: P3, doors: readonly P3[]): readonly Lob[] {
    const d = flat(b.body.pos, at);
    if (!this.w.level.difficulty.doctrine || d < ENTRY_MIN || d > ENTRY_MAX) return [];
    return [{ id: 'flash', at }, ...doors.map((p): Lob => ({ id: 'smoke', at: p }))];
  }

  /** Sorteia o plano da rodada para os dois lados. */
  plan(bots: readonly Bot[]): void {
    const { rng } = this.w, attack = bots.filter((b) => b.team === this.m.attacker), defense = bots.filter((b) => b.team !== this.m.attacker);
    this.tasks.clear(); this.plans.clear(); this.posts.clear(); this.shift.clear();
    this.alarm.A = this.alarm.B = -99;
    this.pushing = this.planted = false;
    this.clock = this.next = this.started = 0;
    this.gathered = this.entered = Infinity;
    // Dois defensores em cada ponto; o quinto reforça um deles. Os melhores atacantes escolhem quase sempre o outro.
    const extra = rng.pick(SITES), smart = rng.next() < READ[this.skill];
    this.target = smart ? other(extra) : rng.pick(SITES);
    this.goAt = rng.pick(PACES);
    const { halves, doors, stages } = this.ways.attack[this.target], regroup = this.w.level.difficulty.doctrine?.regroup === true, split = halves.length > 1 && (this.siege || (!smart && rng.next() < 0.5)), main = rng.int(0, halves.length - 1);
    const spots: P3[] = [];
    attack.forEach((b, i) => {
      // Dividido, dois vão pelo outro caminho; a bomba segue com o grupo maior.
      const minor = split && attack.length > 3 && i % 2 === 1 && !this.carries(b.id), way = minor ? (main + 1) % halves.length : main, via = halves[way]!;
      const spot = this.pick(this.area[this.target], this.mid[this.target], 3, 11, null, spots);
      spots.push(spot);
      this.plans.set(b.id, { wait: { ...b.body.pos }, via, spot, delay: rng.range(0, STAGGER[this.skill]), stage: regroup ? stages[way]! : null, door: doors[way]! });
    });
    rng.pick([defense, [...defense].reverse()]).forEach((b, i) => this.post(b.id, i === 4 ? extra : SITES[i % 2]!));
  }

  /** Começou a valer: todos saem da base. */
  go(bots: readonly Bot[]): void {
    this.started = this.clock;
    this.review(bots);
    for (const b of bots) b.body.reroute();
  }

  goal(e: Enemy, bot: Bot): P3 | null {
    const t = this.tasks.get(bot.id);
    return t && !t.hold && flat(e.pos, t.at) > 0.6 ? t.at : null;
  }

  update(dt: number, bots: readonly Bot[]): void {
    this.clock += dt;
    if (this.m.phase !== 'live' && this.m.phase !== 'planted') { this.rest(bots); return; }
    if (this.clock >= this.next) { this.next = this.clock + REVIEW; this.review(bots); }
    this.act(bots);
  }

  /** Fora da ação ninguém recebe ordem de andar. */
  private rest(bots: readonly Bot[]): void {
    this.tasks.clear();
    for (const b of bots) b.body.orders = { run: false, focus: this.m.phase === 'buy', hold: false, far: Infinity, stay: false, look: null };
  }

  private carries(id: number): boolean { return this.m.bomb.state === 'carried' && this.m.bomb.by === id; }

  /** Recolher, plantar e desarmar, a cada passo. */
  private act(bots: readonly Bot[]): void {
    const { m } = this;
    for (const b of bots) {
      const { body } = b, bomb = m.bomb, mine = b.team === m.attacker, calm = body.state === 'patrol' && body.stunned <= 0;
      if (mine && bomb.state === 'dropped' && Math.abs(bomb.at.y - body.pos.y) < 1) m.pickup(b.id, flat(body.pos, bomb.at));
      const t = this.tasks.get(b.id);
      if (!t) continue;
      if (mine && this.carries(b.id)) {
        const site = siteAt(this.arena, body.pos);
        t.hold = calm && this.pushing && site !== null && flat(body.pos, t.at) < 0.8;
        m.plant(b.id, site, body.pos, t.hold && body.speed < 0.2);
      } else if (!mine && bomb.state === 'planted') {
        const d = flat(body.pos, bomb.at), first = this.defuser(bots)?.id === b.id;
        t.hold = first && calm && d < DEFUSE_RANGE - 0.3;
        if (first) m.defuse(b.id, d, t.hold && body.speed < 0.2);
      }
    }
  }

  /** Quem desarma: já está nisso ou termina primeiro, somando corrida e desarme; quem tem kit compensa vir de mais longe. */
  private defuser(bots: readonly Bot[]): Bot | null {
    const { m } = this, now = m.action;
    if (m.bomb.state !== 'planted') return null;
    // O jogador já está nisso: os bots dão cobertura.
    if (now && !bots.some((b) => b.id === now.by)) return null;
    const at = m.bomb.at, side = bots.filter((b) => b.team !== m.attacker), needs = (b: Bot): number => this.travel(b, at) + m.defuseTime(b.id);
    return side.find((b) => now?.by === b.id) ?? side.reduce<Bot | null>((best, b) => (!best || needs(b) < needs(best) ? b : best), null);
  }
  /** Segundos de corrida, com folga para as curvas. */
  private travel(b: Bot, at: P3): number { return flat(b.body.pos, at) * 1.3 / b.body.def.runSpeed; }

  private review(bots: readonly Bot[]): void {
    const attack = bots.filter((b) => b.team === this.m.attacker), defense = bots.filter((b) => b.team !== this.m.attacker);
    if (this.m.phase === 'planted' && !this.planted) this.onPlant(attack, defense);
    if (this.planted) { this.guard(attack); this.retake(defense); return; }
    this.advance(attack);
    this.defend(defense);
  }

  private order(b: Bot, at: P3, o: Partial<Orders> = {}): void {
    const old = this.tasks.get(b.id), t: Task = { at, run: false, focus: false, hold: old?.hold ?? false, far: Infinity, stay: false, look: null, ...o };
    this.tasks.set(b.id, t);
    b.body.orders = t;
    if (!old || flat(old.at, at) > 1) b.body.reroute();
  }

  /** Ataque antes de plantar: reúne, entra junto, busca a bomba caída. */
  private advance(bots: readonly Bot[]): void {
    const { m } = this, { bomb } = m;
    if (bomb.state === 'dropped') {
      const first = bots.reduce<Bot | null>((best, b) => (!best || flat(b.body.pos, bomb.at) < flat(best.body.pos, bomb.at) ? b : best), null);
      for (const b of bots) this.order(b, b === first ? bomb.at : this.plans.get(b.id)!.spot, { run: true, focus: true, assault: this.siege, far: b === first ? DRIVEN : ESCORT });
      return;
    }
    if (this.carrier && !bots.some((b) => b.body === this.carrier)) this.follow(bots, this.carrier);
    if (!this.pushing) {
      if (this.clock - this.started > this.goAt || m.left < HURRY) { this.pushing = true; this.pushedAt = this.contactAt = this.clock; }
    }
    if (bots.some((b) => b.body.seesTarget)) this.contactAt = this.clock;
    if (this.pushing) this.gather(bots);
    const late = m.left < HURRY / 2, look = this.ways.defense[this.target].doors;
    for (const b of bots) {
      const p = this.plans.get(b.id)!;
      if (!this.pushing || (this.clock - this.pushedAt < p.delay && !late)) { this.order(b, p.wait, { focus: true, look: p.via }); continue; }
      if (p.via && flat(b.body.pos, p.via) < 3) p.via = null;
      if (p.via && !late) { this.order(b, p.via, { run: true, focus: true, assault: this.siege, far: ESCORT }); continue; }
      if (p.stage && !late) {
        if (this.clock < this.entered) { this.order(b, p.stage, { run: true, focus: true, assault: this.siege, far: ESCORT, look: p.door, lobs: this.entered < Infinity ? this.entry(b, p.door!, look) : [] }); continue; }
        p.stage = null;
      }
      if (!this.carries(b.id)) { this.order(b, p.spot, { run: true, focus: true, assault: this.siege, far: ESCORT, look: look[b.id % look.length]!, lobs: this.siege ? [...this.entry(b, p.door!, []), ...this.entry(b, this.mid[this.target], look)] : this.entry(b, this.mid[this.target], look) }); continue; }
      // Quem leva a bomba para no meio do caminho até os outros abrirem espaço.
      const wait = !late && bots.length > 1 && this.clock - this.contactAt < CLEAR && this.clock - this.pushedAt < CLEAR_MAX;
      this.order(b, wait ? { ...b.body.pos } : this.plantSpot(b), { run: true, focus: true, assault: this.siege, far: wait ? Infinity : late ? 6 : DRIVEN, look: this.mid[this.target] });
    }
  }

  /** Reunido o time, ou esgotada a espera, marca a hora de entrar. Contato antes disso adianta a entrada. */
  private gather(bots: readonly Bot[]): void {
    if (this.entered < Infinity) return;
    const there = bots.filter((b) => { const p = this.plans.get(b.id)!; return p.stage && !p.via && flat(b.body.pos, p.stage) < 4; });
    if (there.length && this.gathered === Infinity) this.gathered = this.clock;
    if (there.length === bots.length || this.clock - this.gathered > GATHER) this.entered = this.clock + POP;
  }

  /** O jogador leva a bomba: o time entra com ele no ponto de que ele se aproximar. */
  private follow(bots: readonly Bot[], lead: TargetView): void {
    const site = SITES.find((s) => flat(lead.pos, this.mid[s]) < LEAD);
    if (!site) return;
    if (!this.pushing) { this.pushing = true; this.pushedAt = this.contactAt = this.clock; }
    const moved = site !== this.target, spots: P3[] = [];
    this.target = site;
    for (const b of bots) {
      const p = this.plans.get(b.id)!;
      // Ninguém mais espera a vez nem dá a volta.
      p.delay = 0; p.via = p.stage = null;
      if (moved) p.spot = this.pick(this.area[site], this.mid[site], 3, 11, null, spots);
      spots.push(p.spot);
    }
  }

  private plantSpot(b: Bot): P3 {
    const old = this.tasks.get(b.id)?.at;
    return old && siteAt(this.arena, old) === this.target ? old : this.w.rng.pick(this.floor[this.target]);
  }

  private onPlant(attack: readonly Bot[], defense: readonly Bot[]): void {
    const { bomb } = this.m;
    if (bomb.state !== 'planted') return;
    this.planted = true;
    this.pushing = false;
    this.pushedAt = this.clock;
    this.target = bomb.site;
    const spots: P3[] = [], { halves } = this.ways.defense[bomb.site];
    for (const [i, b] of attack.entries()) { const doors = this.ways.defense[bomb.site].doors, door = doors[i % doors.length]!, hide = !this.siege ? null : i % 2 ? 'peek' : 'low', spot = hide ? this.nest(this.area[bomb.site], bomb.at, 4, 14, door, spots, hide) : this.pick(this.area[bomb.site], bomb.at, 4, 12, bomb.at, spots); spots.push(spot); this.plans.set(b.id, { wait: spot, via: null, spot, delay: 0, door, hide }); }
    for (const b of defense) {
      const spot = this.pick(this.area[bomb.site], bomb.at, 2, 8, bomb.at, spots), meet = halves.reduce((p, q) => (flat(q, b.body.pos) < flat(p, b.body.pos) ? q : p));
      spots.push(spot);
      this.plans.set(b.id, { wait: this.near(meet, 3), via: null, spot, delay: 0 });
    }
  }

  /** Ataque depois de plantar: vigia a bomba e corre até quem tenta desarmar. */
  private guard(bots: readonly Bot[]): void {
    const { bomb, action } = this.m, doors = this.ways.defense[this.target].doors;
    if (bomb.state !== 'planted') return;
    const rush = action?.kind === 'defuse';
    for (const b of bots) { const p = this.plans.get(b.id)!, watch = p.hide ? p.hide === 'low' : b.id % 2 === 1; this.order(b, rush ? bomb.at : p.spot, { run: true, focus: true, stay: !rush, hide: rush ? null : p.hide, look: rush || watch ? bomb.at : p.hide ? p.door! : doors[b.id % doors.length]!, lobs: rush && this.w.level.difficulty.doctrine ? [{ id: 'frag', at: bomb.at }, { id: 'flash', at: bomb.at }] : [] }); }
  }

  /** Defesa depois de plantada: junta quem sobrou, entra e desarma. Sem tempo para isso, vai embora. */
  private retake(bots: readonly Bot[]): void {
    const { bomb, left, action } = this.m;
    if (bomb.state !== 'planted') return;
    const first = this.defuser(bots), work = first ? this.m.defuseTime(first.id) : 0, travel = first ? this.travel(first, bomb.at) : 0;
    const close = (b: Bot): boolean => flat(b.body.pos, bomb.at) < 14 || flat(b.body.pos, this.plans.get(b.id)!.wait) < 4;
    if (!this.pushing && (bots.every(close) || this.clock - this.pushedAt > REGROUP || left < work + travel + 8)) this.pushing = true;
    const lost = action?.kind !== 'defuse' && left < work;
    for (const b of bots) {
      const p = this.plans.get(b.id)!;
      if (lost) this.order(b, middle(this.w.nav, this.arena.bases.defense), { run: true });
      else if (!this.pushing) this.order(b, p.wait, { run: true, focus: true, look: bomb.at });
      else this.order(b, b === first ? bomb.at : p.spot, { run: true, focus: true, far: b !== first ? Infinity : left < work + travel + 3 ? 0 : DRIVEN, look: this.ways.attack[this.target].doors[b.id % 2] ?? bomb.at, lobs: this.entry(b, bomb.at, [bomb.at]) });
    }
  }

  /** Defesa antes de plantar: segura os dois pontos e reforça o que for atacado. */
  private defend(bots: readonly Bot[]): void {
    for (const s of SITES) {
      const seen = new Set<number>();
      let bomb = false;
      for (const b of bots) { const t = b.body.seesTarget && b.body.awareness >= 1 ? b.body.target : null; if (t && flat(t.pos, this.mid[s]) < ALARM) { seen.add(t.id); bomb ||= this.hasBomb(t); } }
      if (seen.size >= 2 || bomb) this.alert(s);
    }
    for (const b of bots) {
      const p = this.posts.get(b.id)!, hot = SITES.find((s) => this.clock - this.alarm[s] < CALM), leave = this.shift.get(b.id);
      if (hot && leave !== undefined && this.clock >= leave) {
        this.shift.delete(b.id);
        this.post(b.id, hot);
      } else if (this.clock > p.until) this.post(b.id, p.site);
      const now = this.posts.get(b.id)!;
      this.order(b, now.spot, { run: hot === now.site || this.clock - this.started < 12, focus: true, stay: true, look: now.look, hide: hot === now.site ? null : now.hide });
    }
  }

  /** Caiu um bot: se era da defesa, o ponto que ele guardava está sob ataque. */
  fell(id: number): void {
    const post = this.posts.get(id);
    this.posts.delete(id);
    if (post && this.m.phase === 'live') this.alert(post.site);
  }

  /** Ponto sob ataque: chama quem guarda o outro. */
  private alert(site: Site): void {
    if (this.clock - this.alarm[site] > CALM) for (const [id, p] of this.posts) if (p.site === other(site)) this.shift.set(id, this.clock + this.w.rng.range(0.6, 1.8));
    this.alarm[site] = this.clock;
  }
  private hasBomb(t: TargetView): boolean { return this.carrier === t; }
  /** Corpo de quem leva a bomba, informado por quem conhece os lugares. */
  carrier: TargetView | null = null;

  /** Posto de guarda com vista para uma das entradas. */
  private post(id: number, site: Site): void {
    const { rng } = this.w, look = rng.pick(this.ways.attack[site].doors), taken = [...this.posts].filter(([k]) => k !== id).map(([, p]) => p.spot);
    // Escondidos, um vigia a entrada e o próximo espera quem passar por ela.
    const hide = !this.siege ? null : [...this.posts].some(([k, p]) => k !== id && p.site === site && p.hide === 'peek') ? 'low' : 'peek';
    const spot = hide ? this.nest(this.area[site], this.mid[site], 1, 11, look, taken, hide) : this.pick(this.area[site], this.mid[site], 1, 8, look, taken, this.ways.attack[site].halves);
    this.posts.set(id, { site, spot, look, until: this.clock + rng.range(18, 32), hide });
  }

  /** Lugar entre `min` e `max` metros de `c`, com vista para `view`, fora da vista de `hidden` e longe dos já ocupados. */
  private pick(from: readonly P3[], c: P3, min: number, max: number, view: P3 | null, taken: readonly P3[], hidden: readonly P3[] = []): P3 {
    let best = from[0] ?? c, top = -Infinity;
    for (let i = 0; i < 40; i++) {
      const p = this.w.rng.pick(from), d = flat(p, c), s = this.w.rng.range(0, 3) - (d < min || d > max ? 20 : 0) - (taken.some((q) => flat(p, q) < 3) ? 8 : 0) + (view && flat(p, view) > 5 && this.sees(p, view) ? 10 : 0) - (hidden.some((h) => this.sees(p, h)) ? 6 : 0);
      if (s > top) { top = s; best = p; }
    }
    return best;
  }

  private siteOf(p: P3): Site { return flat(p, this.mid.A) < flat(p, this.mid.B) ? 'A' : 'B'; }

  /** Esconderijo em volta de `c`. `peek`: vê `door` por cima ou ao lado da cobertura, com o corpo protegido. `low`: fora da vista de `door`, mas com tiro para `c`. */
  private nest(from: readonly P3[], c: P3, min: number, max: number, door: P3, taken: readonly P3[], hide: 'peek' | 'low'): P3 {
    const { rng, phys } = this.w, shows = (p: P3, h: number, q: P3): boolean => phys.clear(q.x, q.y + 1.55, q.z, p.x, p.y + h, p.z, SIGHT_MASK);
    // De onde alguém pode aparecer: as entradas dos dois lados e uma volta em torno do ponto.
    const threats = [...this.ways.attack[this.siteOf(c)].doors, ...this.ways.defense[this.siteOf(c)].doors, ...from.filter((q, i) => i % 5 === 0 && flat(q, c) > 11).slice(0, 14)];
    let best = from[0] ?? c, top = -Infinity;
    for (let i = 0; i < 60; i++) {
      const p = rng.pick(from), d = flat(p, c);
      let s = rng.range(0, 3) - (d < min || d > max ? 20 : 0) - (taken.some((q) => flat(p, q) < 3) ? 8 : 0);
      const aim = hide === 'peek' ? door : c;
      if (shows(p, 1.55, aim)) s += 10;
      if (!shows(p, 1, aim)) s += 7;
      if (hide === 'low' && !shows(p, 1.55, door)) s += 7;
      // Agachado no meio do salão não é esconderijo: conta quantos lados ainda o veem.
      s -= (EXPOSED * threats.filter((q) => shows(p, 0.7, q)).length) / threats.length;
      if (s > top) { top = s; best = p; }
    }
    return best;
  }

  private near(p: P3, r: number): P3 {
    const { rng, nav } = this.w;
    for (let i = 0; i < 8; i++) {
      const a = rng.range(0, Math.PI * 2), k = r * Math.sqrt(rng.next()), n = nav.nearest(p.x + Math.cos(a) * k, p.y, p.z + Math.sin(a) * k, 1, 1);
      if (n >= 0) { const q = nav.point(n); return { x: q[0], y: q[1], z: q[2] }; }
    }
    return p;
  }
}
