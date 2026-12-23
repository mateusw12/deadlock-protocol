import type { EnemyKind } from '../data/enemies';

export type SquadId = 'police' | 'rust';

/** Um dos lados de qualquer modo por equipes: nome, cor e aparência. As regras de cada modo ficam fora daqui. */
export interface SquadDef {
  readonly id: SquadId;
  readonly name: string;
  /** "da Polícia", "pela Ferrugem". */
  readonly of: string;
  readonly by: string;
  /** Como reconhecer de longe. */
  readonly look: string;
  /** Cor na interface, no minimapa e nos marcadores. */
  readonly color: string;
  /** Cor da manga em primeira pessoa. */
  readonly sleeve: string;
  /** Um por lugar no time; o jogador ocupa o primeiro do time dele. */
  readonly names: readonly string[];
}

export const SQUADS: Record<SquadId, SquadDef> = {
  police: {
    id: 'police', name: 'Polícia', of: 'da Polícia', by: 'pela Polícia', color: '#6db4ff', sleeve: '#23427c',
    look: 'Farda azul-marinho, capacete e colete com letreiro',
    names: ['Moura', 'Siqueira', 'Valença', 'Prado', 'Quintela', 'Bastos', 'Arruda', 'Tavares'],
  },
  rust: {
    id: 'rust', name: 'Ferrugem', of: 'da Ferrugem', by: 'pela Ferrugem', color: '#ff9440', sleeve: '#cf5a1c',
    look: 'Roupa laranja, boné, gorro ou capuz, sem colete',
    names: ['Lastro', 'Fagulha', 'Bitola', 'Manivela', 'Dormente', 'Apito', 'Brita', 'Vagonete'],
  },
};
export const SQUAD_IDS: readonly SquadId[] = ['police', 'rust'];

/** Os dois lados de uma partida, na ordem dos times da simulação: o do jogador e o rival. */
export type Sides = readonly [SquadDef, SquadDef];
export const sidesOf = (mine: SquadId): Sides => [SQUADS[mine], SQUADS[mine === 'police' ? 'rust' : 'police']];
/** Todos os corpos de um time usam a roupa dele, seja qual for a função. */
export const bodyOf = (squad: SquadId, kind: EnemyKind): string => `${squad}_${kind}`;
