import { emptyInput, type PlayerInput } from './events';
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

  /** Placar aberto enquanto Tab está apertado. */
  get scores(): boolean { return this.active && this.keys.has('Tab'); }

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

  private refresh(): void {
    const k = this.keys, s = this.state;
    s.forward = (k.has('KeyW') || k.has('ArrowUp') ? 1 : 0) - (k.has('KeyS') || k.has('ArrowDown') ? 1 : 0);
    s.right = (k.has('KeyD') || k.has('ArrowRight') ? 1 : 0) - (k.has('KeyA') || k.has('ArrowLeft') ? 1 : 0);
    s.sprint = k.has('ShiftLeft') || k.has('ShiftRight');
    s.crouch = k.has('ControlLeft') || k.has('ControlRight') || this.crouchToggle;
    s.jump = k.has('Space');
    s.interact = k.has('KeyE');
  }

  private readonly down = (e: KeyboardEvent): void => {
    if (!this.active) return;
    if (e.code === 'Escape') { this.onPause?.(); return; }
    if (['Space', 'Tab', 'ArrowUp', 'ArrowDown', 'F1'].includes(e.code) || e.ctrlKey) e.preventDefault();
    if (!e.repeat) {
      if (e.code === 'KeyR') this.state.reload = true;
      if (e.code === 'Digit1') this.state.slot = 1;
      if (e.code === 'Digit2') this.state.slot = 2;
      if (e.code === 'Digit3') this.state.slot = 3;
      if (e.code === 'Digit4') this.state.slot = 4;
      if (e.code === 'KeyG') this.state.quick = true;
      if (e.code === 'KeyQ') this.state.slot = 'last';
      if (e.code === 'KeyF') this.state.inspect = true;
      if (e.code === 'KeyC') this.crouchToggle = !this.crouchToggle;
    }
    this.keys.add(e.code);
    this.refresh();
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
    const on = e.type === 'mousedown';
    if (e.button === 0) this.state.fire = on;
    if (e.button === 2) this.state.aim = on;
  };
  private readonly wheel = (e: WheelEvent): void => { if (this.active && Math.abs(e.deltaY) > 5) this.state.slot = e.deltaY > 0 ? 'next' : 'prev'; };
}
