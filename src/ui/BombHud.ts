import { Vector3, type PerspectiveCamera } from 'three';
import type { P3, SimEvent } from '../core/events';
import { type Bindings } from '../core/keys';
import type { Simulation } from '../core/Simulation';
import { WEAPONS } from '../data/weapons';
import type { BombEvent, Site } from '../match/bomb/BombMatch';
import { HUMAN, type BombPlay } from '../match/bomb/BombPlay';
import { DEFUSE_TIME, END_TIME, FUSE_TIME, HALF_ROUNDS, KIT, KIT_TIME, MAX_MONEY, PER_TEAM, PLANT_TIME, START_MONEY, WIN_ROUNDS } from '../match/bomb/rules';
import { nameOf } from '../match/bomb/Tally';
import { SQUADS } from '../match/squads';
import { Allies } from './Allies';
import { bombTable, cash, icon, legend, paintOf, trail } from './bombMarks';
import { BuyMenu } from './BuyMenu';
import { clock, fmt, h } from './dom';
import { KillFeed } from './KillFeed';
import { photo } from './parts';

const v = new Vector3();
/** Dentro deste raio o ponto já está à vista e a placa dele só atrapalha. */
const NEAR = 6;
/** Segundos finais da última rodada antes da troca em que entra o aviso de troca. */
const TURN = 2.6;
const GAIN = { kill: ['Abate', 'abates'], ally: ['Aliado abatido', 'aliados abatidos'], plant: ['Bomba plantada', ''], defuse: ['Bomba desarmada', ''] } as const;

/** Placa de um ponto no mundo; fora da tela, fica presa à borda com uma seta. */
class Post {
  readonly el: HTMLElement;
  private readonly far = h('span');
  private text = '';
  constructor(face: Node, cls = '') { this.el = h('div', { class: `post ${cls}`, hidden: true }, h('i', {}), h('b', {}, face), this.far); }
  hide(): void { this.el.hidden = true; }
  put(at: P3, up: number, cam: PerspectiveCamera, hot = false): void {
    v.set(at.x, at.y + up, at.z);
    const d = v.distanceTo(cam.position);
    v.project(cam);
    let { x, y } = v;
    if (v.z > 1) { x = -x; y = -Math.abs(y) - 0.4; }
    const k = Math.max(Math.abs(x) / 0.94, Math.abs(y) / 0.72, 1);
    this.el.hidden = false;
    this.el.classList.toggle('hot', hot);
    this.el.classList.toggle('edge', k > 1);
    this.el.style.setProperty('--a', `${Math.atan2(-y, x)}rad`);
    this.el.style.transform = `translate(${((x / k + 1) / 2) * window.innerWidth}px, ${((1 - y / k) / 2) * window.innerHeight}px)`;
    const s = `${Math.round(d)} m`;
    if (s !== this.text) { this.text = s; this.far.textContent = s; }
  }
}

/** Modo com bomba na tela: rodadas, dinheiro, pontos, bomba, compra, quem assiste e o fim de cada rodada. */
export class BombHud {
  readonly parts: HTMLElement[];
  readonly shop: BuyMenu;
  private readonly score = [h('b', {}, '0'), h('b', {}, '0')] as const;
  private readonly names = [h('span'), h('span')] as const;
  private readonly alive = [h('div', { class: 'pips' }), h('div', { class: 'pips' })] as const;
  private readonly time = h('span');
  private readonly round = h('span', { class: 'round' });
  private readonly bar: HTMLElement;
  private readonly kills = new KillFeed();
  private readonly mates = new Allies(PER_TEAM - 1);
  private readonly posts: Record<Site | 'bomb', Post> = { A: new Post(document.createTextNode('A')), B: new Post(document.createTextNode('B')), bomb: new Post(icon('bomb'), 'loose') };
  private readonly purse = h('div', { class: 'bomb-cash' });
  private readonly act = h('div', { class: 'act', hidden: true });
  private readonly seen = h('div', { class: 'seen', hidden: true });
  private readonly fell = h('div', { class: 'fell', hidden: true });
  private readonly table = h('div', { class: 'scores bomb-scores', hidden: true });
  private readonly end = h('div', { class: 'round-end', hidden: true });
  private readonly risk = h('p', { class: 'risk', hidden: true }, 'Fogo amigo ligado');
  private readonly cache = new Map<string, string>();
  private readonly human: number | null;
  private fireKey = '';

  constructor(private readonly bomb: BombPlay, private readonly say: (title: string, sub: string, seconds?: number) => void, play: (id: 'uiBuy' | 'uiDeny' | 'uiHover') => void) {
    this.human = bomb.config.watch ? null : HUMAN;
    const { rules } = bomb;
    this.shop = new BuyMenu({
      get allowed() { return rules.phase === 'buy' && !bomb.config.watch; },
      get title() { return `Rodada ${rules.round}, você ${rules.sideOf(rules.members[HUMAN]!.team) === 'defense' ? 'defende' : 'ataca'}`; },
      get money() { return rules.money(HUMAN); }, get items() { return rules.members[HUMAN]!.items; }, get offers() { return bomb.offers; },
      get mates() { return rules.members.filter((m) => m.team === 0 && m.id !== HUMAN).map((m) => ({ name: nameOf(m.id, rules, HUMAN), items: m.items })); },
      purchase: (id) => bomb.purchase(id),
    }, play);
    this.bar = h('div', { class: 'versus rounds' }, h('div', { class: 'ours' }, this.names[0], this.score[0]), h('time', {}, icon('bomb'), this.time), h('div', { class: 'theirs' }, this.score[1], this.names[1]), h('div', { class: 'ours pips-side' }, this.alive[0]), this.round, h('div', { class: 'theirs pips-side' }, this.alive[1]), this.risk);
    for (const p of this.alive) for (let i = 0; i < PER_TEAM; i++) p.append(h('i'));
    this.parts = [this.mates.el, ...Object.values(this.posts).map((p) => p.el), this.purse, this.act, this.seen, this.fell, this.kills.el, this.shop.el, this.end, this.bar, this.table];
  }

  keys(k: Bindings): void { this.shop.keys(k); this.fireKey = k.fire[0] === 'Mouse0' ? 'Clique' : 'Atirar'; }

  kill(e: Extract<SimEvent, { type: 'kill' }>): void {
    const who = (id: number): { name: string; team: 0 | 1; human: boolean } => ({ name: nameOf(id, this.bomb.rules, this.human), team: id < PER_TEAM ? 0 : 1, human: id === this.human });
    this.kills.add(e, e.by === null ? null : who(e.by), who(e.victim));
  }

  /** Avisos no alto da tela. */
  on(e: BombEvent): void {
    const { rules } = this.bomb, attack = rules.sideOf(0) === 'attack';
    if (e.type === 'round') { this.say('', '', 0); this.shop.toggle(true); } else if (e.type === 'phase' && e.phase === 'live') {
      const mine = rules.bomb.state === 'carried' && rules.bomb.by === this.human;
      this.say(`Rodada ${rules.round}`, !attack ? 'Defenda os pontos A e B' : mine ? 'Você leva a bomba até A ou B' : 'Leve a bomba até A ou B');
    } else if (e.type === 'planted') this.say(`Bomba plantada em ${e.site}`, attack ? 'Segure até a explosão' : 'Desarme antes da explosão');
    else if (e.type === 'dropped' && attack) this.say('A bomba caiu', 'Passe por cima para recolher', 2.4);
    else if (e.type === 'picked' && e.by === this.human) this.say('Você pegou a bomba', '', 2.4);
  }

  /** Refaz a parte só quando o que ela mostra muda. */
  private when(part: string, key: string, draw: () => void): void { if (this.cache.get(part) !== key) { this.cache.set(part, key); draw(); } }

  update(sim: Simulation, cam: PerspectiveCamera, scores: boolean): void {
    const { rules, tally, config } = this.bomb, { phase, bomb } = rules, down = !sim.player.alive && !config.watch, ended = phase === 'ended' || phase === 'over';
    this.when('sides', rules.squads.join(), () => {
      const [ours, theirs] = paintOf(rules), root = this.bar.parentElement!;
      root.style.setProperty('--ours', ours); root.style.setProperty('--theirs', theirs);
      rules.squads.forEach((s, i) => { this.names[i as 0 | 1].textContent = SQUADS[s].name; });
    });
    this.when('score', rules.score.join(), () => rules.score.forEach((n, i) => { this.score[i as 0 | 1].textContent = String(n); }));
    this.when('round', String(rules.round), () => { this.round.textContent = `Rodada ${rules.round}`; });
    const up = [rules.alive(0), rules.alive(1)] as const;
    this.when('alive', up.join(), () => this.alive.forEach((p, t) => [...p.children].forEach((c, i) => c.classList.toggle('on', i < up[t as 0 | 1]))));
    const planted = phase === 'planted', left = Math.max(0, Math.ceil(rules.left)), text = planted ? String(left) : ended ? '0:00' : clock(left);
    this.when('time', `${text}${phase}`, () => { this.time.textContent = text; this.bar.classList.toggle('planted', planted); this.bar.classList.toggle('late', phase === 'buy' || (phase === 'live' && left <= 20)); });
    if (this.risk.hidden === config.friendlyFire) this.risk.hidden = !config.friendlyFire;

    const watched = this.bomb.watching;
    this.mates.update(sim, cam, (id) => { const m = this.bomb.memberOf(id); return m === null ? '' : nameOf(m, rules, this.human); }, watched?.id);
    this.places(sim, cam, ended);
    this.shop.update();

    const me = rules.members[HUMAN]!, holds = bomb.state === 'carried' && bomb.by === this.human;
    const money = rules.money(HUMAN), kit = me.items.includes(KIT);
    this.purse.hidden = config.watch || down || this.shop.open;
    this.when('purse', `${money}${kit}${holds}`, () => this.purse.replaceChildren(cash(money), ...(holds ? [h('span', { class: 'chip hot' }, icon('bomb'), 'Você leva a bomba')] : []), ...(kit ? [h('span', { class: 'chip' }, icon('defuse'), 'Kit')] : [])));
    this.working();

    const ally = down || config.watch ? watched : null, seat = ally ? this.bomb.memberOf(ally.id) : null;
    this.seen.hidden = !ally || ended;
    if (ally && seat !== null) {
      const hp = Math.max(0, Math.ceil(ally.health)), armor = Math.ceil(ally.armor), carries = bomb.state === 'carried' && bomb.by === seat;
      this.when('seen', `${seat}${rules.squads[0]}|${hp}|${armor}|${carries}|${ally.def.weapon}`, () => this.seen.replaceChildren(
        h('p', { class: 'seen-name' }, 'Assistindo', h('b', {}, nameOf(seat, rules, this.human))),
        h('p', { class: 'seen-body' }, h('span', {}, h('b', {}, String(hp)), ' Vida'), h('span', {}, h('b', {}, String(armor)), ' Proteção'), h('strong', {}, WEAPONS[ally.def.weapon].name)),
        h('p', { class: 'seen-foot' }, h('span', {}, h('kbd', {}, this.fireKey), 'Próximo aliado'), carries ? h('span', { class: 'chip hot' }, icon('bomb'), 'Leva a bomba') : null)));
    }
    this.fell.hidden = !down || ended;
    if (down) this.when('fell', String(money), () => this.fell.replaceChildren(h('strong', {}, 'Você caiu'), h('p', {}, 'Volta na próxima rodada'), cash(money)));

    this.table.hidden = !scores;
    if (scores) this.when('table', `${rules.round}${phase}|${tally.marks.map((m) => `${m.kills}.${m.deaths}`).join()}|${rules.members.map((m) => `${m.alive}${rules.money(m.id)}`).join()}|${bomb.state === 'carried' ? bomb.by : bomb.state}`, () => this.table.replaceChildren(bombTable(rules, tally, this.human, true), trail(tally.rounds, ended ? null : rules.round)));

    // A queda ou a explosão que decidiu aparece antes do resultado.
    const show = phase === 'ended' && rules.left < END_TIME - (tally.rounds[tally.rounds.length - 1]?.reason === 'explosion' ? 1.7 : 0.6);
    this.end.hidden = !show || scores;
    if (show) this.finish(left);
    const root = this.bar.parentElement!;
    root.classList.toggle('between', show);
    root.classList.toggle('shopping', this.shop.open);
    root.classList.toggle('scoring', scores);
    this.shop.el.classList.toggle('away', scores);
  }

  /** Placas de A e B; depois de plantada, só o ponto dela. A bomba no chão só o ataque vê. */
  private places(sim: Simulation, cam: PerspectiveCamera, ended: boolean): void {
    const { rules, sites } = this.bomb, { bomb } = rules, eye = this.bomb.watching?.pos ?? sim.player.pos, hide = ended || this.shop.open;
    for (const s of ['A', 'B'] as const) {
      const planted = bomb.state === 'planted', at = planted && bomb.site === s ? bomb.at : sites[s];
      if (hide || (planted && bomb.site !== s) || Math.hypot(at.x - eye.x, at.z - eye.z) < (planted ? 2.5 : NEAR)) this.posts[s].hide(); else this.posts[s].put(at, planted ? 0.9 : 2.2, cam, planted);
    }
    if (hide || bomb.state !== 'dropped' || rules.sideOf(0) !== 'attack') this.posts.bomb.hide(); else this.posts.bomb.put(bomb.at, 0.7, cam, true);
  }

  /** Plantando: quanto falta. Desarmando: duas barras na mesma escala, para ver se dá tempo. */
  private working(): void {
    const { rules } = this.bomb, a = rules.action, mine = a !== null && a.by === this.human;
    this.act.hidden = !mine;
    this.bar.parentElement!.classList.toggle('acting', mine);
    if (!mine) { this.cache.delete('act'); return; }
    const kit = rules.members[HUMAN]!.items.includes(KIT), total = a.kind === 'plant' ? PLANT_TIME : kit ? KIT_TIME : DEFUSE_TIME, left = total * (1 - a.progress);
    const row = (name: string, cls: string): HTMLElement => h('div', { class: `act-row ${cls}` }, h('span', {}, name), h('div', { class: 'bar' }, h('i', { class: 'fill' })), h('b', {}));
    this.when('act', `${a.kind}${kit}`, () => this.act.replaceChildren(h('strong', {}, a.kind === 'plant' ? 'Plantando a bomba' : kit ? 'Desarmando com kit' : 'Desarmando sem kit'), ...(a.kind === 'plant' ? [row('Falta', 'work')] : [row('Desarme', 'work'), row('Explosão', 'boom')])));
    const set = (cls: string, k: number, s: string): void => { const r = this.act.querySelector(`.${cls}`)!; r.querySelector<HTMLElement>('.fill')!.style.transform = `scaleX(${k.toFixed(3)})`; const b = r.querySelector('b')!; if (b.textContent !== s) b.textContent = s; };
    if (a.kind === 'plant') { set('work', a.progress, `${left.toFixed(1).replace('.', ',')} s`); return; }
    const scale = Math.max(DEFUSE_TIME, Math.min(FUSE_TIME, rules.left + total * a.progress));
    set('work', Math.min(1, left / scale), `${Math.ceil(left)} s`);
    set('boom', Math.min(1, rules.left / scale), `${Math.ceil(rules.left)} s`);
    this.act.classList.toggle('lost', left > rules.left);
  }

  private finish(left: number): void {
    const { rules, tally, config } = this.bomb, last = tally.rounds[tally.rounds.length - 1];
    if (!last) return;
    const over = rules.winner !== null, turn = !over && rules.left < TURN && (rules.round === HALF_ROUNDS || rules.round === HALF_ROUNDS * 2);
    this.when('end', `${rules.round}${turn}`, () => { this.end.classList.toggle('turning', turn); this.end.replaceChildren(...(turn ? this.turning() : this.verdict(last.winner === 0, over, config.watch))); });
    const wait = this.end.querySelector('.wait');
    const s = over ? 'Fim da partida' : `Próxima rodada em ${Math.max(1, left)}`;
    if (wait && wait.textContent !== s) wait.textContent = s;
  }

  private verdict(won: boolean, over: boolean, watch: boolean): HTMLElement[] {
    const { rules, tally } = this.bomb, { reason } = tally.rounds[tally.rounds.length - 1]!, site = rules.bomb.state === 'planted' ? rules.bomb.site : '';
    const hero = tally.hero === null ? '' : nameOf(tally.hero, rules, this.human);
    const why = reason === 'defuse' ? `${hero} desarmou a bomba em ${site}` : reason === 'explosion' ? `A bomba explodiu em ${site}` : reason === 'time' ? 'O tempo acabou sem bomba plantada' : won ? 'Time rival eliminado' : 'Seu time foi eliminado';
    const money = rules.money(HUMAN), row = (name: string, n: number): HTMLElement => h('li', {}, h('span', {}, name), h('b', {}, `${n < 0 ? '−' : '+'}${fmt(Math.abs(n))}`));
    return [
      h('header', {}, h('div', { class: `sign ${won ? 'ours' : 'theirs'}` }, h('h2', {}, won ? 'Rodada vencida' : 'Rodada perdida'), h('p', {}, why)), h('p', { class: 'big-score' }, h('b', { class: 'ours' }, String(rules.score[0])), h('i'), h('b', { class: 'theirs' }, String(rules.score[1])))),
      h('div', { class: 'plate' }, trail(tally.rounds, over ? null : rules.round), h('div', { class: 'under' }, legend(), h('strong', { class: 'wait' }))),
      ...(watch ? [] : [h('ul', { class: 'plate gains' }, row(won ? 'Rodada vencida' : 'Rodada perdida', rules.prizes[0]), ...tally.gains(HUMAN).map((g) => row(g.times > 1 ? `${g.times} ${GAIN[g.what][1]}` : GAIN[g.what][0], g.total)), h('li', { class: 'sum' }, h('span', {}, money >= MAX_MONEY ? 'Seu dinheiro, no máximo' : 'Seu dinheiro'), cash(money)))]),
    ];
  }

  private turning(): HTMLElement[] {
    const { rules, tally } = this.bomb, decisive = rules.round === HALF_ROUNDS * 2, attack = rules.sideOf(0) !== 'attack', squad = SQUADS[attack ? 'rust' : 'police'];
    const [mine, rival] = rules.score, need = WIN_ROUNDS - mine;
    const line = (i: Parameters<typeof icon>[0] | null, text: string): HTMLElement => h('li', {}, i ? icon(i) : h('span', { class: 'coins' }, h('i')), text);
    const start = line(null, `Todos recomeçam com ${fmt(START_MONEY)} e só a pistola`);
    if (decisive) return [photo('warehouse'), h('div', { class: 'turn' }, h('div', { class: 'sign' }, h('h2', {}, 'Rodada decisiva'), h('p', {}, 'Quem vencer leva a partida')), h('div', { class: 'plate' }, trail(tally.rounds, rules.round + 1)), h('ul', {}, line('time', 'Os lados serão sorteados agora'), start))];
    return [photo('warehouse'), h('img', { class: 'turn-team', src: `${import.meta.env.BASE_URL}assets/shots/team_${squad.id}.webp`, alt: '' }),
      h('div', { class: 'turn', style: `--ours:${squad.color};--theirs:${SQUADS[rules.squads[0]].color}` }, h('div', { class: 'sign ours' }, h('h2', {}, attack ? 'Agora você ataca' : 'Agora você defende'), h('p', {}, `Troca de lado, seu time veste a ${squad.name}`)),
        h('div', { class: 'turn-score' }, h('p', { class: 'big-score' }, h('b', { class: 'ours' }, String(mine)), h('i'), h('b', { class: 'theirs' }, String(rival))), h('p', {}, 'As rodadas ganhas continuam valendo.', h('br'), need === 1 ? 'Falta 1 para vencer.' : `Faltam ${need} para vencer.`)),
        h('ul', {}, ...(attack ? [line('bomb', 'Leve a bomba até A ou B e plante'), line('time', `Depois de plantar, segure por ${FUSE_TIME} segundos`)] : [line('elimination', 'Impeça a bomba de ser plantada em A ou B'), line('defuse', `Desarmar leva ${DEFUSE_TIME} s, ou ${KIT_TIME} s com o kit`)]), start))];
  }
}
