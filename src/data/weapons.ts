export type WeaponId = 'pistol' | 'smg' | 'carbine' | 'shotgun' | 'marksman' | 'revolver' | 'bullpup' | 'drum' | 'dmr' | 'lmg';
export type WeaponSlot = 'primary' | 'sidearm';

export interface WeaponDef {
  id: WeaponId;
  name: string;
  kind: string;
  slot: WeaponSlot;
  description: string;
  /** Dano por projétil a curta distância. */
  damage: number;
  /** Projéteis por disparo (escopeta > 1). */
  pellets: number;
  /** Disparos por minuto. */
  fireRate: number;
  automatic: boolean;
  capacity: number;
  /** Munição de reserva no início de cada fase. */
  reserve: number;
  /** Segundos. */
  reloadTime: number;
  /** Dispersão base e máxima, em graus. */
  spread: number;
  spreadMax: number;
  spreadPerShot: number;
  spreadRecovery: number;
  /** Multiplicador da dispersão ao mirar. */
  aimSpread: number;
  /** Dano cheio até `range`; cai linearmente até `minDamage` em `rangeMax`. */
  range: number;
  rangeMax: number;
  minDamage: number;
  headshot: number;
  /** Recuo visual, em graus por disparo. */
  recoil: number;
  recoilSide: number;
  /** FOV multiplicado ao mirar. */
  aimZoom: number;
  scope: boolean;
  /** Fator de velocidade de movimento com o item na mão. */
  mobility: number;
  /** Custo em créditos (0 = inicial). */
  cost: number;
  /** Fase que precisa estar concluída para liberar a compra (0 = nenhuma). */
  requiresLevel: number;
}

export const WEAPONS: Record<WeaponId, WeaponDef> = {
  pistol: {
    id: 'pistol', name: 'Faísca-7', kind: 'Pistola', slot: 'sidearm',
    description: 'Sua desde o começo. Saque rápido e precisa em tiros espaçados.',
    damage: 28, pellets: 1, fireRate: 360, automatic: false, capacity: 14, reserve: 70, reloadTime: 1.4,
    spread: 0.35, spreadMax: 3.2, spreadPerShot: 0.7, spreadRecovery: 6, aimSpread: 0.45,
    range: 18, rangeMax: 45, minDamage: 14, headshot: 2.2, recoil: 1.1, recoilSide: 0.35,
    aimZoom: 0.84, scope: false, mobility: 1.04, cost: 0, requiresLevel: 0,
  },
  smg: {
    id: 'smg', name: 'Marimbondo', kind: 'Submetralhadora', slot: 'primary',
    description: 'Cadência altíssima para limpar salas. Perde força à distância.',
    damage: 19, pellets: 1, fireRate: 900, automatic: true, capacity: 32, reserve: 160, reloadTime: 1.9,
    spread: 0.8, spreadMax: 4.2, spreadPerShot: 0.32, spreadRecovery: 8, aimSpread: 0.55,
    range: 14, rangeMax: 38, minDamage: 9, headshot: 1.7, recoil: 0.55, recoilSide: 0.4,
    aimZoom: 0.8, scope: false, mobility: 1.02, cost: 900, requiresLevel: 0,
  },
  carbine: {
    id: 'carbine', name: 'Arraia-44', kind: 'Carabina', slot: 'primary',
    description: 'Equilíbrio entre controle, dano e alcance. Serve em qualquer fase.',
    damage: 31, pellets: 1, fireRate: 640, automatic: true, capacity: 30, reserve: 120, reloadTime: 2.2,
    spread: 0.4, spreadMax: 3.4, spreadPerShot: 0.36, spreadRecovery: 7, aimSpread: 0.35,
    range: 32, rangeMax: 80, minDamage: 19, headshot: 2, recoil: 0.8, recoilSide: 0.42,
    aimZoom: 0.72, scope: false, mobility: 0.96, cost: 1800, requiresLevel: 1,
  },
  shotgun: {
    id: 'shotgun', name: 'Trovoada', kind: 'Escopeta', slot: 'primary',
    description: 'Nove projéteis por disparo. Decide encontros em corredores.',
    damage: 15, pellets: 9, fireRate: 85, automatic: false, capacity: 7, reserve: 35, reloadTime: 2.6,
    spread: 3.1, spreadMax: 5, spreadPerShot: 0.8, spreadRecovery: 4, aimSpread: 0.75,
    range: 9, rangeMax: 26, minDamage: 4, headshot: 1.4, recoil: 3.4, recoilSide: 0.6,
    aimZoom: 0.86, scope: false, mobility: 0.95, cost: 1500, requiresLevel: 1,
  },
  marksman: {
    id: 'marksman', name: 'Horizonte LR', kind: 'Precisão', slot: 'primary',
    description: 'Luneta de alta ampliação. Um tiro na cabeça encerra a conversa.',
    damage: 95, pellets: 1, fireRate: 52, automatic: false, capacity: 6, reserve: 30, reloadTime: 2.9,
    spread: 2.4, spreadMax: 5, spreadPerShot: 1.5, spreadRecovery: 4, aimSpread: 0.02,
    range: 90, rangeMax: 180, minDamage: 80, headshot: 2.5, recoil: 4.2, recoilSide: 0.7,
    aimZoom: 0.24, scope: true, mobility: 0.88, cost: 2600, requiresLevel: 2,
  },
  revolver: {
    id: 'revolver', name: 'Sentença', kind: 'Revólver', slot: 'sidearm',
    description: 'Seis tiros pesados. Substitui a pistola para quem não erra.',
    damage: 62, pellets: 1, fireRate: 170, automatic: false, capacity: 6, reserve: 36, reloadTime: 2.3,
    spread: 0.45, spreadMax: 4.5, spreadPerShot: 1.6, spreadRecovery: 5, aimSpread: 0.3,
    range: 26, rangeMax: 60, minDamage: 34, headshot: 2.4, recoil: 3.0, recoilSide: 0.6,
    aimZoom: 0.8, scope: false, mobility: 1.02, cost: 1200, requiresLevel: 1,
  },
  bullpup: {
    id: 'bullpup', name: 'Lince B3', kind: 'Fuzil compacto', slot: 'primary',
    description: 'Cano longo em corpo curto: rápido de girar e firme em rajadas.',
    damage: 25, pellets: 1, fireRate: 780, automatic: true, capacity: 34, reserve: 136, reloadTime: 2.5,
    spread: 0.45, spreadMax: 3.2, spreadPerShot: 0.3, spreadRecovery: 8, aimSpread: 0.38,
    range: 28, rangeMax: 70, minDamage: 15, headshot: 1.9, recoil: 0.62, recoilSide: 0.32,
    aimZoom: 0.74, scope: false, mobility: 1, cost: 2300, requiresLevel: 2,
  },
  drum: {
    id: 'drum', name: 'Temporal', kind: 'Escopeta automática', slot: 'primary',
    description: 'Tambor de dezesseis cartuchos. Menos força por disparo, sem pausa entre eles.',
    damage: 11, pellets: 8, fireRate: 230, automatic: true, capacity: 16, reserve: 64, reloadTime: 3.2,
    spread: 3.6, spreadMax: 6.5, spreadPerShot: 0.9, spreadRecovery: 5, aimSpread: 0.8,
    range: 8, rangeMax: 24, minDamage: 3, headshot: 1.4, recoil: 2.0, recoilSide: 0.8,
    aimZoom: 0.86, scope: false, mobility: 0.9, cost: 2700, requiresLevel: 3,
  },
  dmr: {
    id: 'dmr', name: 'Gavião SM', kind: 'Rifle semiautomático', slot: 'primary',
    description: 'Luneta curta e tiro rápido a média distância, sem fechar a visão.',
    damage: 54, pellets: 1, fireRate: 260, automatic: false, capacity: 14, reserve: 70, reloadTime: 2.4,
    spread: 0.7, spreadMax: 3.6, spreadPerShot: 0.8, spreadRecovery: 5.5, aimSpread: 0.08,
    range: 55, rangeMax: 120, minDamage: 40, headshot: 2.2, recoil: 1.7, recoilSide: 0.4,
    aimZoom: 0.5, scope: false, mobility: 0.93, cost: 3000, requiresLevel: 3,
  },
  lmg: {
    id: 'lmg', name: 'Colosso', kind: 'Metralhadora leve', slot: 'primary',
    description: 'Caixa de noventa tiros para segurar uma posição. Pesada e lenta para recarregar.',
    damage: 29, pellets: 1, fireRate: 700, automatic: true, capacity: 90, reserve: 270, reloadTime: 4.6,
    spread: 0.9, spreadMax: 4.4, spreadPerShot: 0.2, spreadRecovery: 5, aimSpread: 0.5,
    range: 30, rangeMax: 85, minDamage: 18, headshot: 1.8, recoil: 0.85, recoilSide: 0.6,
    aimZoom: 0.76, scope: false, mobility: 0.8, cost: 3600, requiresLevel: 4,
  },
};

export const WEAPON_LIST: WeaponDef[] = [WEAPONS.pistol, WEAPONS.revolver, WEAPONS.smg, WEAPONS.shotgun, WEAPONS.carbine, WEAPONS.bullpup, WEAPONS.marksman, WEAPONS.drum, WEAPONS.dmr, WEAPONS.lmg];
export const STARTING_WEAPONS: WeaponId[] = ['pistol'];
