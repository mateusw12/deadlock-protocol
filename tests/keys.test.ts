import { describe, expect, it } from 'vitest';
import { ACTIONS, actionOf, bind, codeName, defaultKeys, keyName, moveName, parseKeys } from '../src/core/keys';
import { defaultSettings, parseSettings } from '../src/core/settings';

describe('teclas', () => {
  it('no padrão toda ação tem tecla e nenhuma se repete', () => {
    const codes = Object.values(defaultKeys()).flat().filter((c) => c !== null);
    expect(new Set(codes).size).toBe(codes.length);
    for (const a of ACTIONS) expect(defaultKeys()[a][0]).not.toBeNull();
  });
  it('trocar a tecla vale para a ação nova e libera a antiga', () => {
    const { keys, from } = bind(defaultKeys(), 'jump', 0, 'KeyJ');
    expect([actionOf(keys, 'KeyJ'), actionOf(keys, 'Space'), from]).toEqual(['jump', null, null]);
  });
  it('tecla em uso muda de dono, sem mexer na outra do antigo', () => {
    const { keys, from } = bind(defaultKeys(), 'interact', 1, 'KeyW');
    expect([from, keys.interact, keys.forward]).toEqual(['forward', ['KeyE', 'KeyW'], [null, 'ArrowUp']]);
    expect(keyName(keys, 'forward')).toBe('↑');
  });
  it('mover a mesma tecla entre os campos da ação não a duplica nem acusa conflito', () => {
    const { keys, from } = bind(defaultKeys(), 'reload', 1, 'KeyR');
    expect([keys.reload, from]).toEqual([[null, 'KeyR'], null]);
  });
  it('limpar deixa a ação sem tecla, e as reservadas são recusadas', () => {
    expect(keyName(bind(defaultKeys(), 'jump', 0, null).keys, 'jump')).toBe('sem tecla');
    for (const c of ['Escape', 'F5', 'Mouse9']) expect(bind(defaultKeys(), 'jump', 0, c).keys).toEqual(defaultKeys());
  });
  it('não altera as teclas recebidas', () => { const k = defaultKeys(); bind(k, 'jump', 0, 'KeyW'); expect(k).toEqual(defaultKeys()); });
  it('nomes para mostrar', () => {
    expect([codeName('KeyK'), codeName('Digit7'), codeName('Numpad4'), codeName('Mouse3'), codeName('F2')]).toEqual(['K', '7', 'Num 4', 'Mouse 4', 'F2']);
    expect([moveName(defaultKeys()), moveName(bind(defaultKeys(), 'forward', 0, null).keys)]).toEqual(['WASD', '↑ A S D']);
  });
});

describe('teclas guardadas', () => {
  it('voltam iguais, inclusive ação sem tecla', () => {
    const keys = bind(bind(defaultKeys(), 'fire', 1, 'KeyW').keys, 'jump', 0, null).keys;
    expect(parseSettings(JSON.stringify({ ...defaultSettings(), keys })).keys).toEqual(keys);
  });
  it('configuração antiga, sem teclas, abre no padrão e mantém o resto', () => {
    const { keys: _, ...old } = { ...defaultSettings(), fov: 90 };
    expect(parseSettings(JSON.stringify(old))).toEqual({ ...defaultSettings(), fov: 90 });
  });
  it('conserta o que não serve, sem deixar tecla repetida', () => {
    const k = parseKeys({ jump: ['KeyW', null], reload: ['Escape', 5], sprint: 'x', interact: ['KeyW', 'KeyE'] });
    expect([k.jump, k.interact, k.forward, k.reload, k.sprint]).toEqual([['KeyW', null], [null, 'KeyE'], [null, 'ArrowUp'], ['KeyR', null], ['ShiftLeft', 'ShiftRight']]);
    for (const bad of [null, 3, 'a', []]) expect(parseKeys(bad)).toEqual(defaultKeys());
  });
});
