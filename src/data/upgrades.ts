export type UpgradeId = 'reserve' | 'armor' | 'mobility' | 'reload' | 'vitality' | 'stability';

export interface UpgradeDef {
  id: UpgradeId;
  name: string;
  description: string;
  /** Custo de cada nível; o tamanho define o nível máximo. */
  costs: number[];
  /** Valor somado ao atributo base por nível. */
  perLevel: number;
  /** Como mostrar o valor para o jogador. */
  format: 'percent' | 'points';
  /** Atributo mostrado no antes/depois. */
  statLabel: string;
  base: number;
  requires?: { upgrade: UpgradeId; level: number };
}

export const UPGRADES: Record<UpgradeId, UpgradeDef> = {
  reserve: {
    id: 'reserve', name: 'Cinto estendido', description: 'Mais munição de reserva para todos os equipamentos.',
    costs: [400, 700, 1100], perLevel: 0.25, format: 'percent', statLabel: 'Reserva', base: 1,
  },
  armor: {
    id: 'armor', name: 'Placas compostas', description: 'Aumenta a proteção com que você entra em cada fase.',
    costs: [500, 900, 1400], perLevel: 25, format: 'points', statLabel: 'Proteção', base: 50,
  },
  mobility: {
    id: 'mobility', name: 'Exo-tornozeleiras', description: 'Velocidade de movimento maior em pé, correndo ou agachado.',
    costs: [600, 1000], perLevel: 0.06, format: 'percent', statLabel: 'Velocidade', base: 1,
  },
  reload: {
    id: 'reload', name: 'Luvas de precisão', description: 'Reduz o tempo de recarga de todos os equipamentos.',
    costs: [500, 850, 1300], perLevel: -0.1, format: 'percent', statLabel: 'Tempo de recarga', base: 1,
  },
  vitality: {
    id: 'vitality', name: 'Injetor de campo', description: 'Aumenta a vida máxima.',
    costs: [900, 1500], perLevel: 20, format: 'points', statLabel: 'Vida', base: 100,
    requires: { upgrade: 'armor', level: 1 },
  },
  stability: {
    id: 'stability', name: 'Estabilizador', description: 'Reduz recuo visual e dispersão acumulada.',
    costs: [700, 1200], perLevel: -0.15, format: 'percent', statLabel: 'Recuo', base: 1,
    requires: { upgrade: 'reload', level: 1 },
  },
};

export const UPGRADE_LIST: UpgradeDef[] = Object.values(UPGRADES);
