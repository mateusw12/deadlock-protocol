import type { Game } from '../core/Game';
import type { Settings } from '../core/settings';
import type { BombConfig } from '../match/bomb/config';
import type { MatchConfig } from '../match/config';
import type { ClientMsg } from '../net/protocol';
import type { SaveData } from '../persistence/save';
import type { ShopView } from './ShopView';

export interface ScreenDef {
  el: HTMLElement;
  /** Esc ou botão voltar. Sem ele, Esc não faz nada. */
  back?: () => void;
  /** Chamado quando a tela sai do ar. */
  leave?: () => void;
  /** Transparente: a tela de baixo (ou o jogo) continua visível. */
  overlay?: boolean;
}

/** O que as telas podem pedir ao aplicativo. */
export interface Host {
  readonly game: Game;
  readonly shopView: ShopView;
  save: SaveData;
  settings: Settings;
  commit(save: SaveData): void;
  setSettings(patch: Partial<Settings>): void;
  show(s: ScreenDef): void;
  push(s: ScreenDef): void;
  pop(): void;
  toast(text: string, bad?: boolean): void;
  confirm(o: { title: string; text: string; yes: string; run: () => void }): void;
  menu(): void;
  campaign(index?: number): void;
  shop(back: () => void): void;
  openSettings(): void;
  openCredits(): void;
  play(index: number): void;
  freeplay(): void;
  playMatch(c: MatchConfig): void;
  /** Modo com bomba. */
  bomb(): void;
  playBomb(c: BombConfig): void;
  /** Partida em rede local. */
  lan(): void;
  joinRoom(name: string): void;
  tellRoom(m: ClientMsg): void;
  /** Volta a montar a partida, já dentro da sala. */
  setupRoom(c: MatchConfig): void;
  backToRoom(): void;
  leaveRoom(): void;
  resume(): Promise<void>;
  quit(): void;
}
