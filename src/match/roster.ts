import { ENEMIES, type EnemyDef, type EnemyKind } from '../data/enemies';
import type { GunId } from '../data/weapons';
import { bodyOf, type SquadId } from './squads';

const make = (kind: EnemyKind, o: Partial<EnemyDef>): EnemyDef => ({ ...ENEMIES[kind], health: 100, armor: 0, holdsPosition: false, roams: true, sightHalfAngle: 70, reaction: 0.45, ...o });

/** Jeitos de jogar: arma, distância preferida, pressa e paciência. */
const PROFILES = {
  rifle: make('scout', { name: 'Fuzileiro', weapon: 'carbine', walkSpeed: 3.3, runSpeed: 4.7, sightRange: 55, damage: 14, burst: [3, 5], shotInterval: 0.1, burstPause: [0.45, 0.95], aimError: 1.9, preferred: [9, 22], aggression: 0.5 }),
  rush: make('scout', { name: 'Invasor', weapon: 'smg', walkSpeed: 3.5, runSpeed: 5.1, sightRange: 45, damage: 10, burst: [5, 8], shotInterval: 0.07, burstPause: [0.35, 0.75], aimError: 2.6, preferred: [4, 12], aggression: 0.95 }),
  sniper: make('marksman', { name: 'Vigia', weapon: 'marksman', walkSpeed: 3.1, runSpeed: 4.4, damage: 62, burstPause: [1.7, 2.6], aimError: 0.8, reaction: 0.8, preferred: [16, 48], aggression: 0.1, linger: [4, 9] }),
  flank: make('scout', { name: 'Rondante', weapon: 'pdw', walkSpeed: 3.4, runSpeed: 4.9, sightRange: 45, damage: 10, burst: [4, 9], shotInterval: 0.075, burstPause: [0.4, 0.9], aimError: 2.3, preferred: [6, 16], aggression: 0.7, linger: [0.8, 2.5] }),
  tank: make('heavy', { name: 'Couraça', weapon: 'lmg', health: 120, armor: 60, walkSpeed: 2.9, runSpeed: 3.5, sightRange: 45, damage: 12, burst: [8, 14], shotInterval: 0.09, burstPause: [0.8, 1.4], aimError: 2.7, preferred: [6, 18], aggression: 0.7, reaction: 0.6, linger: [1, 3] }),
  breach: make('scout', { name: 'Arrombador', weapon: 'shotgun', walkSpeed: 3.5, runSpeed: 5.1, sightRange: 40, damage: 46, burst: [1, 2], shotInterval: 0.7, burstPause: [0.8, 1.2], aimError: 3.2, preferred: [2, 7], aggression: 1 }),
  gatling: make('heavy', { name: 'Devastador', weapon: 'minigun', health: 120, armor: 60, walkSpeed: 2.6, runSpeed: 3.2, sightRange: 45, damage: 11, burst: [16, 28], shotInterval: 0.067, burstPause: [1.1, 1.8], aimError: 3, preferred: [6, 20], aggression: 0.55, reaction: 0.8, linger: [1.5, 4] }),
  pumper: make('scout', { name: 'Arrombador', weapon: 'pump', walkSpeed: 3.4, runSpeed: 5, sightRange: 40, damage: 70, burst: [1, 2], shotInterval: 0.9, burstPause: [1, 1.5], aimError: 2.2, preferred: [2, 10], aggression: 0.95, reaction: 0.4 }),
  compact: make('scout', { name: 'Fuzileiro', weapon: 'bullpup', walkSpeed: 3.4, runSpeed: 4.8, sightRange: 50, damage: 12, burst: [3, 6], shotInterval: 0.077, burstPause: [0.4, 0.9], aimError: 2.1, preferred: [7, 18], aggression: 0.6 }),
  spotter: make('marksman', { name: 'Vigia', weapon: 'dmr', walkSpeed: 3.2, runSpeed: 4.6, sightRange: 65, damage: 27, burst: [1, 3], shotInterval: 0.25, burstPause: [0.8, 1.4], aimError: 1.2, reaction: 0.6, preferred: [12, 34], aggression: 0.3, linger: [2, 5] }),
  sidearm: make('scout', { name: 'Atirador', weapon: 'pistol', walkSpeed: 3.5, runSpeed: 5, sightRange: 40, damage: 16, burst: [2, 3], shotInterval: 0.22, burstPause: [0.4, 0.9], aimError: 2.2, preferred: [5, 14], aggression: 0.6 }),
} satisfies Record<string, EnemyDef>;

const ORDER: readonly (keyof typeof PROFILES)[] = ['rifle', 'rush', 'sniper', 'flank', 'tank', 'breach', 'compact', 'spotter'];
/** Lugar em que cada time troca a arma da mistura pela sua. */
const OWN: Record<SquadId, Partial<Record<number, keyof typeof PROFILES>>> = { police: { 4: 'gatling' }, rust: { 1: 'pumper' } };
/** Mesma mistura nos dois times, fora a arma própria de cada um; o resto da diferença é a roupa. */
export function profileOf(seat: number, squad: SquadId): EnemyDef {
  const at = seat % ORDER.length, def = PROFILES[OWN[squad][at] ?? ORDER[at]!];
  return { ...def, body: bodyOf(squad, def.kind) };
}
/** Quem luta com esta arma; sem jeito próprio, vale o do fuzileiro. */
export function gunner(weapon: GunId, squad: SquadId): EnemyDef {
  const def: EnemyDef = Object.values(PROFILES).find((p) => p.weapon === weapon) ?? { ...PROFILES.rifle, weapon };
  return { ...def, body: bodyOf(squad, def.kind) };
}
