import { Game } from '../core/Game';
import { loadSettings, storeSettings, type Settings } from '../core/settings';
import type { Simulation } from '../core/Simulation';
import { LEVEL_COUNT } from '../levels';
import { BOMB_LEVEL, loadBomb, storeBomb, type BombConfig } from '../match/bomb/config';
import { loadMatch, storeMatch, type MatchConfig } from '../match/config';
import { Link, type LoadOrder, type RoomState } from '../net/Link';
import type { ClientMsg } from '../net/protocol';
import { matchFor, Replica } from '../net/Replica';
import { completeLevel, isUnlocked, rewardFor, type LevelOutcome } from '../persistence/economy';
import { loadSave, storeSave, type SaveData } from '../persistence/save';
import { h } from './dom';
import type { Host, ScreenDef } from './host';
import { focusFirst, moveFocus, trapTab } from './nav';
import { button } from './parts';
import { creditsScreen } from './screens/credits';
import { bombLoading, bombResult, bombSetup } from './screens/bomb';
import { freeplayScreen, matchLoading, matchResult } from './screens/freeplay';
import { lanResult, lanScreen, roomScreen } from './screens/lan';
import { campaignScreen, menuScreen } from './screens/menu';
import { loadingScreen, loseScreen, pauseScreen, winScreen, type LoadingScreen } from './screens/session';
import { settingsScreen } from './screens/settings';
import { shopScreen } from './screens/shop';
import { ShopView } from './ShopView';

const ARROWS: Record<string, readonly [number, number]> = { ArrowUp: [0, -1], ArrowDown: [0, 1], ArrowLeft: [-1, 0], ArrowRight: [1, 0] };

const LOST = {
  never: ['Não há sala neste endereço', 'O jogo precisa ser iniciado com npm run lan no computador de quem cria a partida, e o colega abre o endereço que aparece na sala.'],
  dropped: ['A conexão caiu', 'O outro computador fechou o jogo ou o Wi-Fi falhou.'],
  closed: ['A sala fechou', 'Quem criou a sala saiu.'],
  full: ['A sala está cheia', 'Já há dois jogadores nela.'],
  playing: ['A partida já começou', 'Espere ela terminar e entre de novo.'],
  version: ['Versões diferentes', 'Recarregue a página para usar a mesma versão do jogo que o outro computador.'],
} as const;

/** Fluxo entre telas, progresso salvo e partida. */
export class App implements Host {
  readonly game: Game;
  readonly shopView: ShopView;
  save: SaveData;
  settings: Settings;
  private readonly stack: ScreenDef[] = [];
  private readonly ui = h('div', { class: 'ui' });
  private readonly toasts = h('div', { class: 'toasts', role: 'status' });
  private loading: LoadingScreen | null = null;
  private retry: () => void = () => this.menu();
  private storageWarned = false;
  private link: Link | null = null;
  /** Última notícia da sala; a tela só a mostra fora da partida. */
  private room: RoomState | null = null;
  private roomShown = false;

  constructor(root: HTMLElement, canvas: HTMLCanvasElement, debug: boolean) {
    const { settings, first } = loadSettings();
    this.settings = settings;
    this.save = loadSave(LEVEL_COUNT);
    const layer = h('div', { class: 'layer' });
    root.append(layer, this.ui, this.toasts);
    this.game = new Game(canvas, layer, settings, {
      paused: () => this.push(pauseScreen(this)),
      progress: (r, what) => this.loading?.progress(r, what),
      won: (o, sim) => this.won(o, sim),
      lost: (sim) => this.show(loseScreen(this, sim)),
      over: (sim) => { if (this.link) this.show(lanResult(this, sim)); else if (sim.match) this.show(matchResult(this, sim)); else if (sim.bomb) this.show(bombResult(this, sim)); else this.quit(); },
      contextLost: () => this.contextLost(),
    }, debug);
    if (first) {
      this.settings.quality = this.game.renderer.suggestQuality();
      this.settings.reduceEffects = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    }
    this.game.apply(this.settings);
    this.shopView = new ShopView(this.game.renderer, this.game.assets);
    document.addEventListener('keydown', this.key);
    // O navegador só libera áudio depois de um gesto.
    for (const t of ['pointerdown', 'keydown']) document.addEventListener(t, () => this.game.audio.unlock());
    this.ui.addEventListener('pointerover', (e) => this.sound(e, 'uiHover'));
    this.ui.addEventListener('click', (e) => this.sound(e, 'uiClick'));
  }

  private sound(e: Event, id: 'uiHover' | 'uiClick'): void {
    const b = (e.target as HTMLElement).closest('button');
    if (!b || b.disabled) return;
    if (id === 'uiHover' && b.contains((e as PointerEvent).relatedTarget as Node | null)) return;
    this.game.audio.play(id, { bus: 'ui', gain: id === 'uiHover' ? 0.35 : 0.7, minGap: 0.04 });
  }

  private readonly key = (e: KeyboardEvent): void => {
    const top = this.stack[this.stack.length - 1];
    if (!top || this.game.phase === 'playing') return;
    if (e.key === 'Escape') { if (!e.repeat && top.back) { e.preventDefault(); top.back(); } return; }
    if (e.key === 'Tab') { e.preventDefault(); trapTab(top.el, e.shiftKey); return; }
    const a = ARROWS[e.key];
    if (!a) return;
    // No controle deslizante e no campo de texto, as setas laterais são deles.
    if (document.activeElement instanceof HTMLInputElement && a[0]) return;
    e.preventDefault();
    if (moveFocus(top.el, a[0], a[1])) this.game.audio.play('uiHover', { bus: 'ui', gain: 0.35, minGap: 0.04 });
  };

  // ---- pilha de telas
  show(s: ScreenDef): void { while (this.stack.length) this.drop(); this.push(s); }
  push(s: ScreenDef): void {
    const below = this.stack[this.stack.length - 1];
    if (below) { below.el.inert = true; if (!s.overlay) below.el.hidden = true; }
    this.stack.push(s);
    this.ui.append(s.el);
    focusFirst(s.el);
  }
  pop(): void {
    this.drop();
    const t = this.stack[this.stack.length - 1];
    if (!t) return;
    t.el.inert = false;
    t.el.hidden = false;
    focusFirst(t.el);
  }
  private drop(): void { const s = this.stack.pop(); s?.leave?.(); s?.el.remove(); }

  toast(text: string, bad = false): void {
    const t = h('div', { class: bad ? 'bad' : '' }, text);
    this.toasts.replaceChildren(t);
    setTimeout(() => t.remove(), 2600);
  }

  confirm(o: { title: string; text: string; yes: string; run: () => void }): void {
    const close = (): void => this.pop();
    this.push({ overlay: true, back: close, el: h('div', { class: 'screen dialog', role: 'alertdialog', 'aria-label': o.title }, h('div', { class: 'box' }, h('h2', {}, o.title), h('p', {}, o.text), h('div', { class: 'actions' }, button('Cancelar', close, { first: true }), button(o.yes, () => { close(); o.run(); }, { cls: 'btn danger' })))) });
  }

  // ---- progresso e configurações
  commit(save: SaveData): void {
    this.save = save;
    if (!storeSave(save) && !this.storageWarned) { this.storageWarned = true; this.toast('O navegador bloqueou o armazenamento. O progresso só vale até fechar a página.', true); }
  }
  setSettings(patch: Partial<Settings>): void {
    this.settings = { ...this.settings, ...patch };
    storeSettings(this.settings);
    this.game.apply(this.settings);
  }

  // ---- telas
  menu(): void { this.show(menuScreen(this)); }
  campaign(index?: number): void { this.show(campaignScreen(this, index)); }
  shop(back: () => void): void { this.show(shopScreen(this, back)); }
  openSettings(): void { this.push(settingsScreen(this)); }
  openCredits(): void { this.push(creditsScreen(this)); }
  quit(): void { this.game.unload(); this.menu(); }

  // ---- partida
  play(index: number): void {
    if (!isUnlocked(this.save, index)) return;
    this.board(loadingScreen(this, index), index, () => this.play(index));
  }
  freeplay(): void { this.show(freeplayScreen(this, loadMatch(LEVEL_COUNT))); }
  playMatch(c: MatchConfig): void {
    storeMatch(c);
    this.board(matchLoading(this, c), c.level, () => this.playMatch(c), c);
  }
  bomb(): void { this.show(bombSetup(this, loadBomb())); }
  playBomb(c: BombConfig): void {
    storeBomb(c);
    this.board(bombLoading(this, c), BOMB_LEVEL, () => this.playBomb(c), c);
  }
  private board(screen: LoadingScreen, index: number, retry: () => void, mode?: MatchConfig | BombConfig, join?: () => Replica): void {
    this.retry = retry;
    this.show(screen);
    this.loading = screen;
    this.game.load(index, this.save, mode, join).then((ok) => { if (ok && this.loading === screen) screen.ready(); }, (e: unknown) => this.failed(e));
  }

  // ---- rede local
  lan(): void { this.show(lanScreen(this)); }
  joinRoom(name: string): void {
    this.link?.leave();
    this.link = new Link(name, this.save, {
      room: (m) => { const first = !this.room; this.room = m; if (first || this.roomShown) this.backToRoom(); },
      load: (m) => this.loadLan(m),
      snap: (m) => this.game.run?.net?.receive(m),
      lost: (why) => this.lostRoom(why),
    });
  }
  tellRoom(m: ClientMsg): void { this.link?.send(m); }
  setupRoom(c: MatchConfig): void {
    this.roomShown = false;
    this.show(freeplayScreen(this, c, { label: 'Usar esta partida', back: () => this.backToRoom(), run: (m) => { this.roomShown = true; this.tellRoom({ t: 'config', match: m }); } }));
  }
  backToRoom(): void {
    if (!this.room) return;
    if (this.game.run) this.game.unload();
    this.roomShown = true;
    this.show(roomScreen(this, this.room));
  }
  leaveRoom(): void { this.dropRoom(); this.quit(); }
  private dropRoom(): void { this.link?.leave(); this.link = this.room = null; this.roomShown = false; }
  private loadLan(m: LoadOrder): void {
    this.roomShown = false;
    this.board(matchLoading(this, matchFor(m), () => this.leaveRoom()), m.match.level, () => this.leaveRoom(), m.match, () => new Replica(m, this.save, (q) => this.tellRoom(q)));
  }
  private lostRoom(why: Parameters<ConstructorParameters<typeof Link>[2]['lost']>[0]): void {
    this.dropRoom();
    this.game.unload();
    const [title, text] = LOST[why];
    this.problem(title, text, () => this.lan());
  }

  async resume(): Promise<void> {
    const g = this.game;
    if (g.phase !== 'ready' && g.phase !== 'paused') return;
    // Depois de Esc o navegador recusa a captura por cerca de um segundo.
    for (let i = 0; i < 4; i++) {
      if (await g.start()) { while (this.stack.length) this.drop(); (document.activeElement as HTMLElement | null)?.blur(); return; }
      if (g.phase !== 'ready' && g.phase !== 'paused') return;
      if (i === 0) this.toast('Capturando o mouse…');
      await new Promise((r) => setTimeout(r, 450));
    }
    this.toast('O navegador não liberou o mouse. Clique de novo.', true);
  }

  private won(o: LevelOutcome, sim: Simulation): void {
    const before = this.save, reward = rewardFor(before, o);
    this.commit(completeLevel(before, o, LEVEL_COUNT));
    this.show(winScreen(this, sim, reward, before));
  }

  // ---- falhas recuperáveis
  private failed(e: unknown): void {
    console.error(e);
    this.game.unload();
    this.problem('A fase não carregou', 'Um arquivo do cenário falhou. Confira a conexão e tente de novo; seu progresso está salvo.', () => this.retry());
  }
  private contextLost(): void {
    this.problem('O vídeo parou', 'O navegador desligou a placa de vídeo, o que acontece quando falta memória ou o driver reinicia. Seu progresso está salvo.', () => window.location.reload(), 'Reabrir o jogo');
  }
  private problem(title: string, text: string, retry: () => void, label = 'Tentar de novo'): void {
    this.show({ el: h('div', { class: 'screen dialog solid', role: 'alertdialog', 'aria-label': title }, h('div', { class: 'box' }, h('h2', {}, title), h('p', {}, text), h('div', { class: 'actions' }, button(label, retry, { cls: 'btn primary', first: true }), button('Menu', () => this.menu())))) });
  }
}
