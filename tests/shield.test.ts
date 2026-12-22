import { describe, expect, it } from 'vitest';
import { GUARD_UP, ricochet, shieldHit, type Bearer } from '../src/combat/shield';
import type { P3 } from '../src/core/events';

const at = (x: number, y: number, z: number): P3 => ({ x, y, z });
const bearer = (o: Partial<Bearer> = {}): Bearer => ({ pos: at(0, 0, 0), yaw: 0, pitch: 0, crouched: false, guard: 1, ...o });
/** Tiro de `from` até `to`, no eixo do mundo: frente é -Z. */
const shot = (b: Bearer, from: P3, to: P3): ReturnType<typeof shieldHit> => {
  const d = at(to.x - from.x, to.y - from.y, to.z - from.z), l = Math.hypot(d.x, d.y, d.z);
  return shieldHit(b, from, at(d.x / l, d.y / l, d.z / l), l);
};

describe('escudo', () => {
  it('levantado, para o tiro que vem de frente antes de chegar ao corpo', () => {
    const h = shot(bearer(), at(0, 1.4, -10), at(0, 1.2, 0));
    expect(h).not.toBeNull();
    expect(h!.dist).toBeLessThan(10 - 0.34);
    expect(h!.n.z).toBeCloseTo(-1, 5);
  });
  it('não protege as costas nem os lados', () => {
    expect(shot(bearer(), at(0, 1.4, 10), at(0, 1.2, 0))).toBeNull();
    expect(shot(bearer(), at(10, 1.4, 0), at(0, 1.2, 0))).toBeNull();
    expect(shot(bearer(), at(-10, 1.4, 0.2), at(0, 1.2, 0))).toBeNull();
  });
  it('acompanha o giro de quem carrega', () => {
    const b = bearer({ yaw: Math.PI / 2 });
    expect(shot(b, at(-10, 1.4, 0), at(0, 1.2, 0))).not.toBeNull();
    expect(shot(b, at(0, 1.4, -10), at(0, 1.2, 0))).toBeNull();
  });
  it('em pé deixa as canelas de fora; agachado cobre até o chão', () => {
    expect(shot(bearer(), at(0, 0.3, -10), at(0, 0.3, 0))).toBeNull();
    expect(shot(bearer({ crouched: true }), at(0, 0.3, -10), at(0, 0.3, 0))).not.toBeNull();
    expect(shot(bearer({ crouched: true }), at(0, 1.1, -10), at(0, 1.0, 0))).not.toBeNull();
  });
  it('abaixado, a frente fica livre e só o flanco esquerdo tem cobertura', () => {
    const b = bearer({ guard: 0 });
    expect(shot(b, at(0, 1.3, -10), at(0, 1.2, 0))).toBeNull();
    expect(shot(b, at(-10, 0.9, 0), at(0, 0.8, 0))).not.toBeNull();
    expect(shot(b, at(10, 0.9, 0), at(0, 0.8, 0))).toBeNull();
  });
  it('só conta como levantado depois de boa parte do movimento', () => { expect(GUARD_UP).toBeGreaterThan(0.5); });
  it('diz em que ponto da placa o tiro bateu', () => {
    const h = shot(bearer(), at(0.2, 1.6, -10), at(0.2, 1.6, 0))!;
    expect(h.u).toBeGreaterThan(0.4);
    expect(h.v).toBeGreaterThan(0.5);
  });
  it('o ricochete volta para o lado de fora', () => {
    const r = ricochet(at(0, 0, 1), at(0, 0, -1), 0.5, 1, -0.5);
    expect(r.z).toBeLessThan(-0.8);
    expect(Math.hypot(r.x, r.y, r.z)).toBeCloseTo(1, 6);
  });
});
