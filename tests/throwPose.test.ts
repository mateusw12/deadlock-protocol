import { describe, expect, it } from 'vitest';
import { RELEASE_TIME, THROW_TIME } from '../src/combat/grenades';
import { PoseTrack, type PoseKey } from '../src/combat/PoseTrack';
import { HURL, THROW_REST, WIND } from '../src/enemies/throwPose';
import { CameraMotion, STILL, type Walker } from '../src/player/CameraMotion';

const KEYS: readonly PoseKey[] = [{ t: 0.1, pose: [1, -2] }, { t: 0.3, pose: [3, 0] }];

describe('trilha de poses', () => {
  it('passa pelos quadros-chave e para no último', () => {
    const p = new PoseTrack([0, 0]);
    p.play(KEYS);
    p.update(0.1); p.at.forEach((x, i) => expect(x).toBeCloseTo(KEYS[0]!.pose[i]!, 6));
    p.update(5); expect(p.at).toEqual([3, 0]);
  });
  it('troca de trilha sem salto, e repetir a mesma não reinicia', () => {
    const p = new PoseTrack([0, 0]);
    p.play(KEYS); p.update(0.15);
    const was = [...p.at];
    p.play(KEYS); p.update(0); expect(p.at).toEqual(was);
    p.play([{ t: 0.2, pose: [9, 9] }]); p.update(0); expect(p.at).toEqual(was);
  });
  it('dá o mesmo em qualquer taxa de quadros', () => {
    const at = (hz: number): number[] => { const p = new PoseTrack([0, 0]); p.play(KEYS); for (let i = 0; i < hz / 5; i++) p.update(1 / hz); return p.at; };
    at(30).forEach((x, i) => expect(x).toBeCloseTo(at(120)[i]!, 6));
  });
});

describe('corpo no arremesso', () => {
  it('o tronco vira para trás ao armar e atravessa para a frente ao soltar', () => {
    for (const how of ['long', 'short'] as const) {
      const p = new PoseTrack(THROW_REST);
      p.play(WIND[how]); p.update(1); expect(p.at[7]).toBeLessThan(-0.3); expect(p.at[2]).toBeGreaterThan(0.1);
      p.play(HURL[how]); p.update(RELEASE_TIME); expect(p.at[7]).toBeGreaterThan(0.1); expect(p.at[2]).toBeLessThan(-0.3);
    }
  });
  it('a câmera recua ao armar, avança ao soltar e volta ao lugar; efeitos reduzidos quase não mexem', () => {
    const run = (reduce: boolean): { back: number; front: number; end: number } => {
      const m = new CameraMotion(), hz = 120;
      const go = (phase: 'ready' | 'throw' | 'idle', seconds: number): number[] => Array.from({ length: seconds * hz }, (_, i) => { const p: Walker = { ...STILL, hand: { phase, how: 'long', t: i / hz } }; m.update(1 / hz, p, reduce); return m.z; });
      return { back: Math.max(...go('ready', 1)), front: Math.min(...go('throw', THROW_TIME)), end: Math.abs(go('idle', 1).at(-1)!) };
    };
    const full = run(false), soft = run(true);
    expect(full.back).toBeGreaterThan(0.03); expect(full.front).toBeLessThan(-0.02); expect(full.end).toBeLessThan(1e-3);
    expect(soft.back).toBeLessThan(full.back * 0.2);
  });
});
