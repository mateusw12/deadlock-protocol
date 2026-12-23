import { beforeAll, describe, expect, it } from 'vitest';
import { isBehind, MeleeState } from '../src/combat/melee';
import { WeaponState } from '../src/combat/weapon';
import { initPhysics } from '../src/core/physics';
import { FIXED_DT } from '../src/core/Simulation';
import { computeStats } from '../src/data/stats';
import { WEAPONS } from '../src/data/weapons';
import { Arena, foe } from './helpers/arena';

beforeAll(initPhysics);
const KNIFE = WEAPONS.knife.melee!, KARAMBIT = WEAPONS.karambit.melee!;
/** Inimigo a `d` metros, de frente para o jogador (yaw π olha para +Z) ou de costas. */
const FRONT = Math.PI, BACK = 0;

describe('ritmo da faca', () => {
  const swings = (m: MeleeState, seconds: number, slash: boolean, stab: boolean) => { const out = []; for (let i = 0; i < seconds * 60; i++) { const { start } = m.update(1 / 60, slash, stab); if (start) out.push(start); } return out; };
  it('segurar repete na cadência, alternando o lado e perdendo a força do primeiro corte', () => {
    const s = swings(new MeleeState(KNIFE), 2, true, false);
    expect(s).toHaveLength(5);
    expect(s.map((x) => x.side)).toEqual([1, -1, 1, -1, 1]);
    expect(s.map((x) => x.damage)).toEqual([40, 25, 25, 25, 25]);
    expect(swings(new MeleeState(KARAMBIT), 2, true, false).length).toBeGreaterThan(5);
  });
  it('a pausa devolve a força', () => {
    const m = new MeleeState(KNIFE);
    swings(m, 0.1, true, false); swings(m, 1, false, false);
    expect(swings(m, 0.1, true, false)[0]).toMatchObject({ damage: 40, side: 1 });
  });
  it('estocada sai uma por segundo', () => {
    expect(swings(new MeleeState(KNIFE), 2.9, false, true)).toHaveLength(3);
  });
  it('guardar a faca desfaz o golpe em andamento', () => {
    const m = new MeleeState(KNIFE);
    m.update(1 / 60, false, true); m.cancel();
    let landed = false;
    for (let i = 0; i < 60; i++) landed ||= m.update(1 / 60, false, false).land !== null;
    expect(landed).toBe(false);
  });
  it('clique dado antes da hora sai assim que a faca fica pronta, uma vez só', () => {
    for (const def of [KNIFE, KARAMBIT]) {
      const m = new MeleeState(def), tap = (): number => swings(m, 0.07, true, false).length;
      // Um toque é um golpe: segurar o botão por um instante não guarda outro.
      expect(tap() + swings(m, 1.5, false, false).length).toBe(1);
      tap(); swings(m, 0.1, false, false);
      expect(tap()).toBe(0);
      expect(swings(m, 1.5, false, false)).toHaveLength(1);
    }
  });
  it('clique cedo demais se perde', () => {
    const m = new MeleeState(KNIFE);
    swings(m, 0.1, false, true); swings(m, 0.07, true, false);
    expect(swings(m, 2, false, false)).toHaveLength(0);
  });
  it('reconhece as costas pela direção em que o alvo olha', () => {
    expect(isBehind(0, 0, 0, -1, BACK)).toBe(true);
    expect(isBehind(0, 0, 0, -1, FRONT)).toBe(false);
    expect(isBehind(0, 0, 0, -1, Math.PI / 2)).toBe(false);
  });
});

describe('golpes na partida', () => {
  const hurt = (a: Arena): number => { const e = a.sim.enemies[0]!; return e.def.health + e.def.armor - e.health - e.armor; };
  it('corte de frente tira 40 e a estocada, 65', () => {
    const a = new Arena([foe(0, -8, BACK)]).draw().face(1.5, FRONT); a.slash();
    expect(hurt(a)).toBeCloseTo(40);
    const b = new Arena([foe(0, -8, BACK)]).draw().face(1.4, FRONT); b.stab();
    expect(hurt(b)).toBeCloseTo(65);
  });
  it('a estocada alcança menos que o corte, e a garra menos que a reta', () => {
    const at = (d: number, act: 'slash' | 'stab', melee: 'knife' | 'karambit' = 'knife'): number => { const a = new Arena([foe(0, -8, BACK)], { melee }).draw().face(d, FRONT); a[act](); return hurt(a); };
    // O corpo tem 0,32 m de raio e a cabeça 0,17: a distância é até o centro.
    expect(at(1.8, 'slash')).toBeGreaterThan(0);
    expect(at(1.8, 'stab')).toBe(0);
    expect(at(2.4, 'slash')).toBe(0);
    expect(at(1.85, 'slash', 'karambit')).toBe(0);
  });
  /** Inimigo que não reage, a `d` metros, deslizando a `vx` para o lado e `vz` para longe, com a mira no peito. Devolve o dano. */
  const drift = (act: 'slash' | 'stab', d: number, vx = 0, vz = 0, off = 0): number => {
    const a = new Arena([foe(0, -8, BACK, 'heavy')]).draw(), e = a.sim.enemies[0]!, sync = (e as unknown as { sync(): void }).sync.bind(e);
    e.update = () => { e.pos.x += vx * FIXED_DT; e.pos.z -= vz * FIXED_DT; sync(); };
    a.face(d, FRONT); e.pos.x += off; sync(); a.sim.phys.step();
    a.input.pitch = Math.atan2(-0.4, d);
    a[act]();
    return hurt(a);
  };
  it('estocada na mira acerta quem anda de lado ou recua', () => {
    for (const v of [-4.6, -3, 3, 4.6]) for (const d of [0.9, 1.2, 1.5]) expect(drift('stab', d, v), `${v} m/s a ${d} m`).toBeCloseTo(65);
    expect(drift('stab', 1.2, 0, 3)).toBeCloseTo(65);
  });
  it('quem entra no arco com a lâmina ainda passando é ferido, e uma vez só', () => {
    expect(drift('slash', 1.4, -6, 0, 1.45)).toBeCloseTo(40);
    expect(drift('slash', 1.4, 0, 0, 1.45)).toBe(0);
  });
  it('continua sendo ataque de perto, mesmo com a mira no peito', () => {
    expect(drift('slash', 2.1)).toBeGreaterThan(0);
    expect(drift('slash', 2.4)).toBe(0);
    expect(drift('stab', 1.75)).toBeGreaterThan(0);
    expect(drift('stab', 2)).toBe(0);
  });
  it('segurar o corte não interrompe a corrida; com arma de fogo, interrompe', () => {
    const a = new Arena([]).draw();
    Object.assign(a.input, { forward: 1, sprint: true, fire: true }); a.run(0.5);
    expect(a.sim.player.sprinting).toBe(true);
    a.input.slot = 2; a.run(0.5);
    expect(a.sim.player.sprinting).toBe(false);
  });
  it('parede protege, faz barulho de lâmina e não gasta munição', () => {
    const a = new Arena([foe(0, -8, BACK)], {}, (b) => b.block(-2, 0, -7.2, 2, 3, -7.1, 'corrugated')).draw().face(1.5, FRONT);
    a.slash(); a.input.aim = false; a.run(1); a.stab();
    expect(hurt(a)).toBe(0);
    expect(a.of('impact')).toMatchObject([{ blade: true, surface: 'metal' }, { blade: true, surface: 'metal' }]);
    expect(a.sim.player.slots[1]!.ammo).toBe(14);
  });
  it('golpe no vazio não acerta nada', () => {
    const a = new Arena([foe(0, 5, FRONT)]).draw(); a.slash();
    expect([a.of('swing').length, a.of('impact').length, a.of('enemyHit').length]).toEqual([1, 0, 0]);
  });
  it('estocada pelas costas mata inimigo comum, mesmo com a vida da última fase; a Couraça resiste a uma', () => {
    for (const kind of ['scout', 'marksman'] as const) {
      const a = new Arena([foe(0, -8, BACK, kind)], {}, undefined, 1.2).draw().face(1.4, BACK); a.stab();
      expect(a.sim.enemies[0]!.alive, kind).toBe(false);
    }
    const h = new Arena([foe(0, -8, BACK, 'heavy')]).draw().face(1.4, BACK); h.stab();
    expect(h.sim.enemies[0]!.alive).toBe(true);
    expect(h.sim.enemies[0]!.health).toBeLessThan(50);
  });
  it('corte pelas costas dobra; o da garra passa disso', () => {
    const back = (melee: 'knife' | 'karambit'): number => { const a = new Arena([foe(0, -8, BACK, 'heavy')], { melee }).draw().face(1.4, BACK); a.slash(); return hurt(a); };
    expect(back('knife')).toBeCloseTo(80);
    expect(back('karambit')).toBeCloseTo(36 * 2.8);
  });
  it('mirar não abre a mira com a faca, e ela corre mais que a pistola', () => {
    const a = new Arena([]).draw();
    a.input.aim = true; a.run(0.5);
    expect(a.sim.player.aim).toBe(0);
    a.input.aim = false; a.input.forward = 1; a.run(1);
    const knife = Math.hypot(a.sim.player.vel.x, a.sim.player.vel.z);
    a.input.slot = 2; a.run(1);
    expect(knife).toBeGreaterThan(Math.hypot(a.sim.player.vel.x, a.sim.player.vel.z) * 1.05);
  });
});

describe('furtividade', () => {
  it('faca não alerta quem está longe; tiro alerta', () => {
    const spawns = [foe(0, -8, BACK), foe(6, -13, BACK)];
    const a = new Arena(spawns).draw().face(1.4, BACK); a.stab(); a.run(1);
    expect(a.sim.enemies.map((e) => [e.alive, e.state])).toEqual([[false, 'dead'], [true, 'patrol']]);
    const g = new Arena(spawns); g.input.fire = true; g.run(0.1);
    expect(g.sim.enemies[1]!.state).toBe('alert');
  });
  it('abate sem ser notado rende bônus; de frente e percebido, não', () => {
    const a = new Arena([foe(0, -8, BACK)]).draw().face(1.4, BACK); a.stab();
    expect(a.of('enemyDeath')).toMatchObject([{ bounty: 35, stealth: true }]);
    expect(a.sim.bounty).toBe(35);
    const b = new Arena([foe(0, -8, BACK, 'marksman')]).draw().face(1.1, FRONT);
    Object.assign(b.sim.enemies[0]!, { awareness: 1, health: 10, armor: 0 }); b.input.pitch = -0.3; b.slash();
    expect(b.of('enemyDeath')).toMatchObject([{ bounty: 45, stealth: false }]);
  });
  /** Segue agachado atrás de um guarda em patrulha até ficar ao alcance. */
  const sneak = (crouch: boolean, patrol: [number, number, number][]): Arena => {
    const a = new Arena([foe(0, -6, BACK, 'scout', patrol)]).draw(), p = a.sim.player, e = a.sim.enemies[0]!;
    a.input.crouch = crouch; a.input.forward = 1;
    a.run(14, () => {
      a.input.yaw = Math.atan2(-(e.pos.x - p.pos.x), -(e.pos.z - p.pos.z));
      a.input.pitch = Math.atan2(e.pos.y + 1.3 - p.eyeY, Math.hypot(e.pos.x - p.pos.x, e.pos.z - p.pos.z));
      return e.awareness > 0 || Math.hypot(e.pos.x - p.pos.x, e.pos.z - p.pos.z) < 1.35;
    });
    a.stab();
    return a;
  };
  it('dá para chegar agachado por trás e matar sem ser visto, parado ou em patrulha', () => {
    for (const patrol of [[], [[0, 0, -17]]] as [number, number, number][][]) {
      const a = sneak(true, patrol);
      expect(a.of('enemyDeath')).toMatchObject([{ stealth: true }]);
      expect(a.of('enemySpotted')).toEqual([]);
    }
  });
});

describe('troca de equipamento', () => {
  it('1, 2 e 3 escolhem o espaço, e espaço vazio não faz nada', () => {
    const a = new Arena([]), p = a.sim.player;
    a.input.slot = 1; a.run(0.1); expect(p.active).toBe(1);
    a.input.slot = 3; a.run(0.6); expect(p.weapon.def.id).toBe('knife');
    const b = new Arena([], { primary: 'smg', melee: 'karambit' });
    for (const [slot, id] of [[3, 'karambit'], [2, 'pistol'], [1, 'smg']] as const) { b.input.slot = slot; b.run(0.1); expect(b.sim.player.weapon.def.id).toBe(id); }
  });
  it('a roda dá a volta nos espaços ocupados e Q volta ao anterior', () => {
    const b = new Arena([], { primary: 'smg' }), p = b.sim.player, seen: number[] = [];
    for (const s of ['next', 'next', 'next', 'prev', 'last', 'last'] as const) { b.input.slot = s; b.run(0.05); seen.push(p.active); }
    expect(seen).toEqual([1, 2, 0, 2, 0, 2]);
    const a = new Arena([]); a.input.slot = 'next'; a.run(0.05); a.input.slot = 'next'; a.run(0.05);
    expect(a.sim.player.active).toBe(1);
  });
  it('clique no fim do saque sai quando a faca chega à mão', () => {
    const a = new Arena([]); a.input.slot = 3; a.run(0.3);
    a.input.fire = true; a.run(0.05); a.input.fire = false;
    expect(a.of('swing')).toHaveLength(0);
    a.run(0.5);
    expect(a.of('swing')).toHaveLength(1);
  });
  it('não golpeia durante o saque nem atira com a faca', () => {
    const a = new Arena([]); a.input.slot = 3; a.input.fire = true; a.run(0.3);
    expect(a.of('swing')).toHaveLength(0);
    a.run(0.5);
    expect(a.of('swing').length).toBeGreaterThan(0);
    expect(a.of('playerShot')).toHaveLength(0);
  });
});

describe('metralhadora rotativa e cadência', () => {
  const base = computeStats({});
  const shots = (id: 'rotary' | 'minigun' | 'smg' | 'lmg', seconds: number): number => { const w = new WeaponState(WEAPONS[id], base); let n = 0; for (let i = 0; i < seconds * 60; i++) { w.update(1 / 60); if (w.trigger(true) === 'fire') n++; } return n; };
  it('gira antes de atirar e perde o giro ao soltar', () => {
    const w = new WeaponState(WEAPONS.rotary, base);
    expect(w.trigger(true)).toBe('spin');
    for (let i = 0; i < 20; i++) { w.update(1 / 60); expect(w.trigger(true)).toBe('none'); }
    for (let i = 0; i < 20; i++) { w.update(1 / 60); w.trigger(true); }
    expect(w.ammo).toBeLessThan(150);
    for (let i = 0; i < 70; i++) { w.update(1 / 60); w.trigger(false); }
    expect(w.spin).toBe(0);
  });
  it('a cadência real é a da ficha', () => {
    expect(shots('rotary', 3.6)).toBeGreaterThanOrEqual(59);
    expect(shots('rotary', 3.6)).toBeLessThanOrEqual(61);
    expect(shots('minigun', 2.9)).toBeGreaterThanOrEqual(29);
    expect(shots('minigun', 2.9)).toBeLessThanOrEqual(31);
    expect(shots('smg', 2)).toBeGreaterThanOrEqual(29);
    expect(shots('lmg', 3)).toBeGreaterThanOrEqual(34);
    expect(shots('lmg', 3)).toBeLessThanOrEqual(36);
  });
});
