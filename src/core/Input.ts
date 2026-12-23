import { emptyInput, type PlayerInput } from './events';
import { actionOf, type Action } from './keys';
import type { Settings } from './settings';

const LIMIT = Math.PI / 2 - 0.02;

/** Teclado e mouse. Nunca deixa comando preso: perder foco ou cursor zera tudo. */
export class Input {
  readonly state: PlayerInput = emptyInput();
  active = false;
  /** Fator de sensibilidade ao mirar. */
  zoom = 1;
  onPause: (() => void) | null = null;
  private readonly keys = new Set<string>();
  private crouchToggle = false;

  constructor(private readonly canvas: HTMLElement, private settings: Settings, private readonly fakeLock: boolean) {
    document.addEventListener('keydown', this.down);
    document.addEventListener('keyup', this.up);
    document.addEventListener('mousemove', this.move);
    document.addEventListener('mousedown', this.button);
    document.addEventListener('mouseup', this.button);
    document.addEventListener('wheel', this.wheel, { passive: true });
    document.addEventListener('contextmenu', (e) => { if (this.active) e.preventDefault(); });
    document.addEventListener('pointerlockchange', () => { if (this.active && !this.locked) this.onPause?.(); });
    window.addEventListener('blur', () => { this.clear(); if (this.active) this.onPause?.(); });
    document.addEventListener('visibilitychange', () => { if (document.hidden && this.active) this.onPause?.(); });
  }

  apply(s: Settings): void { this.settings = s; }
  get locked(): boolean { return this.fakeLock || document.pointerLockElement === this.canvas; }

  /** Placar aberto enquanto a tecla dele está apertada. */
  get scores(): boolean { return this.active && this.on('scores'); }

  /** Pede o cursor. Rejeita quando o navegador recusa (por exemplo, logo após Esc). */
  async lock(): Promise<void> {
    if (this.locked) return;
    await new Promise<void>((resolve, reject) => {
      const end = (ok: boolean) => (): void => {
        clearTimeout(timer);
        document.removeEventListener('pointerlockchange', yes);
        document.removeEventListener('pointerlockerror', no);
        if (ok && this.locked) resolve(); else reject(new Error('cursor indisponível'));
      };
      const yes = end(true), no = end(false);
      const timer = setTimeout(no, 1500);
      document.addEventListener('pointerlockchange', yes);
      document.addEventListener('pointerlockerror', no);
      // Navegadores antigos não devolvem promessa aqui.
      const r = this.canvas.requestPointerLock() as Promise<void> | undefined;
      r?.catch(no);
    });
  }

  enable(on: boolean): void {
    this.active = on;
    this.clear();
    if (!on && document.pointerLockElement) document.exitPointerLock();
  }

  clear(): void {
    this.keys.clear();
    this.crouchToggle = false;
    const s = this.state;
    s.right = s.forward = 0;
    s.jump = s.sprint = s.crouch = s.fire = s.aim = s.interact = s.reload = s.inspect = s.quick = false;
    s.slot = 0;
  }

  private on(a: Action): boolean { return this.settings.keys[a].some((c) => c !== null && this.keys.has(c)); }

  private refresh(): void {
    const s = this.state;
    s.forward = (this.on('forward') ? 1 : 0) - (this.on('back') ? 1 : 0);
    s.right = (this.on('right') ? 1 : 0) - (this.on('left') ? 1 : 0);
    s.sprint = this.on('sprint');
    s.crouch = this.on('crouch') || this.crouchToggle;
    s.jump = this.on('jump');
    s.interact = this.on('interact');
    s.fire = this.on('fire');
    s.aim = this.on('aim');
  }

  /** Tecla ou botão apertado; as ações de um toque valem uma vez por aperto. */
  private press(code: string): void {
    const s = this.state;
    switch (actionOf(this.settings.keys, code)) {
      case 'reload': s.reload = true; break;
      case 'primary': s.slot = 1; break;
      case 'secondary': s.slot = 2; break;
      case 'knife': s.slot = 3; break;
      case 'grenade': s.slot = 4; break;
      case 'quick': s.quick = true; break;
      case 'last': s.slot = 'last'; break;
      case 'inspect': s.inspect = true; break;
      case 'crouchToggle': this.crouchToggle = !this.crouchToggle; break;
    }
    this.keys.add(code);
    this.refresh();
  }

  private readonly down = (e: KeyboardEvent): void => {
    if (!this.active) return;
    if (e.code === 'Escape') { this.onPause?.(); return; }
    if (['Space', 'Tab', 'ArrowUp', 'ArrowDown', 'F1'].includes(e.code) || e.ctrlKey || actionOf(this.settings.keys, e.code)) e.preventDefault();
    if (!e.repeat) this.press(e.code);
  };
  private readonly up = (e: KeyboardEvent): void => { this.keys.delete(e.code); if (this.active) this.refresh(); };
  private readonly move = (e: MouseEvent): void => {
    if (!this.active || !this.locked) return;
    // Alguns navegadores soltam saltos enormes ao travar o cursor.
    if (Math.abs(e.movementX) > 400 || Math.abs(e.movementY) > 400) return;
    const k = 0.0021 * this.settings.sensitivity * this.zoom;
    this.state.yaw -= e.movementX * k;
    this.state.pitch = Math.max(-LIMIT, Math.min(LIMIT, this.state.pitch - e.movementY * k * (this.settings.invertY ? -1 : 1)));
  };
  private readonly button = (e: MouseEvent): void => {
    if (!this.active || (e.type === 'mousedown' && !this.locked)) return;
    // Botões laterais e do meio não voltam a página nem ligam a rolagem.
    if (e.button !== 0) e.preventDefault();
    const code = `Mouse${e.button}`;
    if (e.type === 'mousedown') this.press(code); else { this.keys.delete(code); this.refresh(); }
  };
  private readonly wheel = (e: WheelEvent): void => { if (this.active && Math.abs(e.deltaY) > 5) this.state.slot = e.deltaY > 0 ? 'next' : 'prev'; };
}
