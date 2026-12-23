import { describe, expect, it } from 'vitest';
import { CUTS, FLOOR, Governor, type Cut } from '../src/core/governor';

/** Custo da placa em ms na resolução cheia: o que depende dos pixels, o que não depende, e cada efeito. */
interface Load { px: number; base: number; ao: number; bloom: number; shadows: number }
const GPU: Load = { px: 20, base: 6, ao: 5, bloom: 3, shadows: 4 };

class Machine {
  readonly g = new Governor();
  readonly log: string[] = [];
  readonly at: number[] = [];
  t = 0;
  private n = 0;
  constructor(public load: Load, public cpu = 0, steps: readonly Cut[] = CUTS, on = true) { this.g.reset(on, steps); }
  get ms(): number {
    const { load: l, g } = this, on = (c: Cut): number => (g.cuts.has(c) ? 0 : l[c]);
    return Math.max(1000 / 60, this.cpu, l.base + l.px * g.scale ** 2 + on('ao') + on('bloom') + on('shadows'));
  }
  run(seconds: number): this {
    for (const end = this.t + seconds; this.t < end;) {
      // Quadros nunca saem iguais: 6% para cada lado, sem sorteio.
      const dt = (this.ms * (1 + 0.06 * Math.sin(this.n++ * 1.7))) / 1000, before = [...this.g.cuts];
      this.t += dt;
      const what = this.g.update(dt), { cuts, scale } = this.g;
      if (!what) continue;
      this.at.push(this.t);
      this.log.push(what === 'scale' ? `res ${scale.toFixed(2)}` : cuts.size > before.length ? `-${[...cuts].pop()}` : `+${before.find((c) => !cuts.has(c))}`);
    }
    return this;
  }
  get effects(): string[] { return this.log.filter((l) => !l.startsWith('res')); }
}

describe('ajuste automático', () => {
  it('não mexe em nada quando o quadro cabe', () => {
    expect(new Machine({ px: 6, base: 4, ao: 1, bloom: 1, shadows: 1 }).run(300).log).toEqual([]);
  });

  it('só corta efeitos com a resolução no piso, um de cada vez e na ordem', () => {
    const m = new Machine({ ...GPU, base: 14 }).run(25);
    const first = m.log.findIndex((l) => !l.startsWith('res'));
    expect(m.log[first - 1]).toBe(`res ${FLOOR.toFixed(2)}`);
    expect(m.log.slice(first)).toEqual(['-ao', '-bloom', '-shadows']);
    for (let i = first + 1; i < m.at.length; i++) expect(m.at[i]! - m.at[i - 1]!).toBeGreaterThan(2.4);
  });

  it('para assim que o quadro cabe', () => {
    const m = new Machine({ px: 20, base: 4, ao: 6, bloom: 3, shadows: 3 }).run(28);
    expect(m.effects).toEqual(['-ao']);
    expect(m.ms).toBeLessThan(19.5);
  });

  it('com folga, devolve na ordem inversa e só depois sobe a resolução', () => {
    const m = new Machine({ ...GPU, base: 14 }).run(25);
    m.log.length = 0;
    m.load = { px: 6, base: 4, ao: 1, bloom: 1, shadows: 1 };
    m.run(20);
    expect(m.log).toEqual([]);
    m.run(400);
    expect(m.log.slice(0, 3)).toEqual(['+shadows', '+bloom', '+ao']);
    expect(m.log.slice(3).every((l) => l.startsWith('res'))).toBe(true);
    expect(m.g.scale).toBeGreaterThan(0.97);
  });

  it('não oscila perto do limite: cada devolução que não cabe espera mais', () => {
    // Sem AO cabe; com ele, passa pouco do limite.
    const m = new Machine({ px: 10, base: 9, ao: 5, bloom: 2, shadows: 2 }).run(1800);
    const back = m.at.filter((_, i) => m.log[i] === '+ao');
    expect(back.length).toBeGreaterThan(1);
    expect(back.length).toBeLessThan(11);
    expect(back.at(-1)! - back.at(-2)!).toBeGreaterThan(230);
    expect(new Set(m.effects)).toEqual(new Set(['-ao', '+ao']));
  });

  it('entre os dois limites fica parado', () => {
    expect(new Machine({ px: 0, base: 0, ao: 0, bloom: 0, shadows: 0 }, 18.3).run(300).log).toEqual([]);
  });

  it('gargalo na CPU: devolve cada corte inútil e não insiste', () => {
    const m = new Machine(GPU, 30).run(60);
    expect(m.effects).toEqual(['-ao', '+ao', '-bloom', '+bloom', '-shadows', '+shadows']);
    expect(m.g.cuts.size).toBe(0);
    // Muito depois tenta de novo: o gargalo pode ter mudado.
    expect(m.run(90).effects).toHaveLength(6);
    expect(m.run(120).effects.length).toBeGreaterThan(6);
  });

  it('um corte inútil não impede o seguinte, que ajuda', () => {
    const m = new Machine({ px: 5, base: 17, ao: 0, bloom: 0, shadows: 4 }).run(28);
    expect([...m.g.cuts]).toEqual(['shadows']);
  });

  it('só corta o que a cena oferece', () => {
    expect(new Machine({ ...GPU, base: 30 }, 0, ['shadows']).run(60).effects).toEqual(['-shadows']);
  });

  it('desligado, não faz nada; desligar devolve tudo', () => {
    expect(new Machine({ ...GPU, base: 30 }, 0, CUTS, false).run(60).log).toEqual([]);
    const m = new Machine({ ...GPU, base: 30 }).run(30);
    expect(m.g.cuts.size).toBe(3);
    m.g.reset(false, CUTS, true);
    expect([m.g.scale, m.g.cuts.size]).toEqual([1, 0]);
  });

  it('recomeçar devolve os efeitos, e a resolução só quando se pede', () => {
    const m = new Machine({ ...GPU, base: 30 }).run(30);
    m.g.reset(true, CUTS, true);
    expect([m.g.scale, m.g.cuts.size]).toEqual([FLOOR, 0]);
    m.g.reset(true, CUTS);
    expect(m.g.scale).toBe(1);
  });

  it('ignora pausas e quadros sem tempo, e um tranco isolado não corta efeito', () => {
    const g = new Governor();
    g.reset(true, CUTS);
    for (let i = 0; i < 100; i++) for (const dt of [0, 0.25, 0.4]) expect(g.update(dt)).toBeNull();
    const m = new Machine({ ...GPU, base: 30 }).run(6);
    m.g.reset(true, CUTS, true);
    expect(m.g.scale).toBe(FLOOR);
    m.load = { px: 6, base: 4, ao: 1, bloom: 1, shadows: 1 };
    m.run(1);
    for (let i = 0; i < 3; i++) m.g.update(0.2);
    m.log.length = 0;
    expect(m.run(10).effects).toEqual([]);
  });
});
