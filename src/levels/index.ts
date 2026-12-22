import { city } from './city';
import { lab } from './lab';
import { port } from './port';
import { station } from './station';
import type { LevelDef } from './types';
import { warehouse } from './warehouse';

const FACTORIES: readonly (() => LevelDef)[] = [warehouse, station, city, lab, port];
export const LEVEL_COUNT = FACTORIES.length;

const cache = new Map<number, LevelDef>();
/** Mapas são gerados sob demanda e idênticos a cada chamada. */
export function getLevel(index: number): LevelDef {
  const hit = cache.get(index);
  if (hit) return hit;
  const make = FACTORIES[index];
  if (!make) throw new Error(`Fase inexistente: ${index}`);
  const def = make();
  cache.set(index, def);
  return def;
}
export function allLevels(): LevelDef[] { return FACTORIES.map((_, i) => getLevel(i)); }
