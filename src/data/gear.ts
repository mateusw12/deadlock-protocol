export type VestId = 'vest' | 'military';
export type GearId = VestId | 'shield';

export interface GearDef {
  id: GearId;
  name: string;
  kind: string;
  description: string;
  cost: number;
  requiresLevel: number;
  /** Proteção somada à inicial. */
  armor: number;
  /** Parte do dano que a proteção segura enquanto existir. */
  absorb: number;
  /** Capacete: tiro na cabeça vale como tiro no corpo. */
  helmet: boolean;
  /** Multiplicador da velocidade. No escudo, com ele abaixado. */
  mobility: number;
}

export const GEAR: Record<GearId, GearDef> = {
  vest: {
    id: 'vest', name: 'Tatu', kind: 'Colete policial', cost: 650, requiresLevel: 0, armor: 40, absorb: 0.66, helmet: false, mobility: 1,
    description: 'Veste por cima da roupa e não pesa. Cobre o tronco; a cabeça continua por sua conta.',
  },
  military: {
    id: 'military', name: 'Jabuti', kind: 'Colete militar e capacete', cost: 2100, requiresLevel: 2, armor: 90, absorb: 0.75, helmet: true, mobility: 0.95,
    description: 'Placas rígidas na frente e nas costas e capacete balístico. Aguenta muito mais e deixa você um pouco mais lento.',
  },
  shield: {
    id: 'shield', name: 'Paredão', kind: 'Escudo policial', cost: 1500, requiresLevel: 1, armor: 0, absorb: 0, helmet: false, mobility: 0.84,
    description: 'Levantado, repele qualquer tiro que bater nele. Ocupa uma mão inteira: só dá para usar pistola, faca e granada.',
  },
};
/** Ordem da loja. */
export const GEAR_LIST: GearDef[] = [GEAR.vest, GEAR.military, GEAR.shield];
export const isVest = (id: GearId): id is VestId => id !== 'shield';
