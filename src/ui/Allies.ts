import { Vector3, type PerspectiveCamera } from 'three';
import type { Simulation } from '../core/Simulation';
import { h } from './dom';

const v = new Vector3();

/** Marca discreta acima de cada aliado; o nome aparece perto da mira. */
export class Allies {
  readonly el = h('div', { class: 'mates' });
  private readonly marks: { el: HTMLElement; name: HTMLElement; text: string }[] = [];

  constructor(count: number) {
    for (let i = 0; i < count; i++) {
      const name = h('span'), el = h('i', {}, name);
      this.el.append(el);
      this.marks.push({ el, name, text: '' });
    }
  }

  /** `always`: quem mostra o nome em qualquer lugar da tela. */
  update(sim: Simulation, cam: PerspectiveCamera, nameOf: (id: number) => string, always = -1): void {
    let i = 0;
    for (const e of sim.enemies) {
      const m = this.marks[i];
      if (!m) break;
      if (!e.alive || e.team !== 0) continue;
      const d = Math.hypot(e.pos.x - cam.position.x, e.pos.z - cam.position.z);
      v.set(e.pos.x, e.pos.y + e.def.height + 0.22 + d * 0.006, e.pos.z).project(cam);
      if (v.z > 1 || Math.abs(v.x) > 1 || Math.abs(v.y) > 1) continue;
      i++;
      m.el.style.display = 'block';
      m.el.style.opacity = String(Math.max(0.4, 1 - d / 60));
      m.el.style.transform = `translate(${((v.x + 1) / 2) * window.innerWidth}px, ${((1 - v.y) / 2) * window.innerHeight}px)`;
      const text = e.id === always || (Math.hypot(v.x * cam.aspect, v.y) < 0.35 && d < 40) ? nameOf(e.id) : '';
      if (text !== m.text) { m.text = text; m.name.textContent = text; }
    }
    for (; i < this.marks.length; i++) if (this.marks[i]!.el.style.display !== 'none') this.marks[i]!.el.style.display = 'none';
  }
}
