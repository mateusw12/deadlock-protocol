import { describe, expect, it } from 'vitest';
import { emptyInput } from '../src/core/events';
import { defaultMatch } from '../src/match/config';
import { cleanName, NET_VERSION, packInput, parseClient, unpackInput, type ServerMsg } from '../src/net/protocol';
import { Room, type Session } from '../src/net/Room';
import { newSave } from '../src/persistence/save';

const LEVELS = 5;

describe('mensagens', () => {
  it('a entrada vai e volta igual', () => {
    const i = { ...emptyInput(), right: -1, forward: 1, yaw: 7.25, pitch: -0.5, sprint: true, fireTap: true, quick: true, slot: 'prev' as const, buy: 7 };
    const out = emptyInput();
    unpackInput(packInput(9, i), out);
    expect(out).toEqual(i);
  });
  it('cada botão tem o seu bit', () => {
    for (const k of ['jump', 'sprint', 'crouch', 'fire', 'aim', 'interact', 'fireTap', 'aimTap', 'reload', 'inspect', 'quick'] as const) {
      const out = emptyInput();
      unpackInput(packInput(0, { ...emptyInput(), [k]: true }), out);
      expect(out).toEqual({ ...emptyInput(), [k]: true });
    }
  });
  it('descarta o que não é do jogo', () => {
    for (const raw of ['', '{', 'null', '[]', '{"t":"x"}', '{"t":"side","side":"x"}', '{"t":"input","ticks":[[1,2]]}', '{"t":"input","ticks":[[1,0,null,0,0,0]]}', '{"t":"input","ticks":[[1,0,0,9,0,0]]}', '{"t":"input","ticks":[[1,0,0,0,0,-1]]}', JSON.stringify({ t: 'input', ticks: Array(50).fill([1, 0, 0, 0, 0, 0]) })]) expect(parseClient(raw, LEVELS), raw).toBeNull();
  });
  it('limpa o nome', () => {
    expect(cleanName('  Ana\n\u0000Clara ')).toBe('Ana Clara');
    expect(cleanName('x'.repeat(80))).toHaveLength(14);
    expect(cleanName(undefined)).toBe('Jogador');
  });
});

function setup() {
  const calls: string[] = [];
  let over = (): void => {};
  const session: Session = { ready: (id) => calls.push(`ready ${id}`), input: (id, t) => calls.push(`input ${id} ${t.length}`), leave: (id) => calls.push(`leave ${id}`), stop: () => calls.push('stop') };
  const room = new Room(LEVELS, (m, _, seats, done) => { calls.push(`start ${m.level} ${m.perTeam} ${seats.map((s) => `${s.name}:${s.side}`).join()}`); over = done; return session; });
  const join = (name: string, v = NET_VERSION) => {
    const got: ServerMsg[] = [];
    let closed = false;
    const c = room.connect({ send: (m) => got.push(structuredClone(m)), close: () => { closed = true; } });
    const say = (m: unknown): void => c.message(JSON.stringify(m));
    say({ t: 'enter', v, name, save: JSON.stringify(newSave()) });
    return { got, say, close: () => c.close(), last: () => got.at(-1)!, shut: () => closed };
  };
  return { calls, join, over: () => over() };
}

describe('sala', () => {
  it('o primeiro é o dono, e só ele escolhe e começa', () => {
    const { calls, join } = setup(), a = join('Ana'), b = join('Bia');
    b.say({ t: 'config', match: { ...defaultMatch(), level: 3 } });
    b.say({ t: 'begin' });
    expect(calls).toEqual([]);
    b.say({ t: 'side', side: 'rival' });
    a.say({ t: 'config', match: { ...defaultMatch(), level: 2, perTeam: 4 } });
    expect(b.last()).toMatchObject({ t: 'room', you: 1, match: { level: 2 }, guests: [{ name: 'Ana', host: true }, { name: 'Bia', side: 'rival', host: false }] });
    a.say({ t: 'begin' });
    expect(calls).toEqual(['start 2 4 Ana:same,Bia:rival']);
    expect(a.last().t).toBe('load'); expect(b.last().t).toBe('load');
  });
  it('dois no mesmo lado não cabem num time de um', () => {
    const { calls, join } = setup(), a = join('Ana'); join('Bia');
    a.say({ t: 'config', match: { ...defaultMatch(), perTeam: 1 } });
    a.say({ t: 'begin' });
    expect(calls).toEqual(['start 0 2 Ana:same,Bia:same']);
  });
  it('recusa sala cheia, versão diferente e partida em andamento', () => {
    const { join } = setup(), a = join('Ana');
    expect(join('Velho', NET_VERSION + 1).last()).toEqual({ t: 'refused', why: 'version' });
    a.say({ t: 'begin' });
    expect(join('Tarde').last()).toEqual({ t: 'refused', why: 'playing' });
    const r = setup(); r.join('Ana'); r.join('Bia');
    const c = r.join('Caio');
    expect(c.last()).toEqual({ t: 'refused', why: 'full' }); expect(c.shut()).toBe(true);
  });
  it('repassa a partida e volta à sala no fim', () => {
    const { calls, join, over } = setup(), a = join('Ana'), b = join('Bia');
    a.say({ t: 'begin' });
    b.say({ t: 'ready' }); b.say({ t: 'input', ticks: [[0, 0, 0, 0, 0, 0], [1, 0, 0, 0, 0, 0]] });
    b.close();
    expect(calls.slice(1)).toEqual(['ready 1', 'input 1 2', 'leave 1']);
    over();
    expect(a.last()).toMatchObject({ t: 'room', guests: [{ name: 'Ana' }] });
  });
  it('sem o dono a sala fecha e aceita outro', () => {
    const { calls, join } = setup(), a = join('Ana'), b = join('Bia');
    a.say({ t: 'begin' });
    a.close();
    expect(calls.at(-1)).toBe('stop');
    expect(b.last()).toEqual({ t: 'closed' }); expect(b.shut()).toBe(true);
    b.close();
    expect(join('Caio').last()).toMatchObject({ t: 'room', guests: [{ name: 'Caio', host: true }] });
  });
});
