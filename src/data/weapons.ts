export type GunId = 'pistol' | 'smg' | 'carbine' | 'shotgun' | 'marksman' | 'revolver' | 'bullpup' | 'drum' | 'dmr' | 'lmg' | 'autopistol' | 'pdw' | 'battle' | 'scout' | 'lever' | 'rotary' | 'minigun' | 'pump' | 'antimat' | 'precision';
export type KnifeId = 'knife' | 'karambit';
export type WeaponId = GunId | KnifeId;
/** Também é o nome do campo do save que guarda a escolha do espaço. */
export type WeaponSlot = 'primary' | 'sidearm' | 'melee';
export type WeaponWeight = 'light' | 'medium' | 'heavy';

export const WEIGHT_LABEL: Record<WeaponWeight, string> = { light: 'Leve', medium: 'Média', heavy: 'Pesada' };

export interface MeleeAttack {
  /** Dano do golpe solto e dos encadeados sem pausa. */
  damage: number;
  chained: number;
  /** Segundos entre golpes e do comando até a lâmina chegar. */
  interval: number;
  windup: number;
  /** Alcance a partir dos olhos, em metros. */
  reach: number;
  /** Meia-abertura do golpe, em graus. */
  arc: number;
  /** Multiplicador ao acertar pelas costas. */
  back: number;
}
export interface MeleeDef { slash: MeleeAttack; stab: MeleeAttack }

export interface WeaponDef {
  id: WeaponId;
  name: string;
  kind: string;
  slot: WeaponSlot;
  weight: WeaponWeight;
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
  /** Segundos; com `perShell`, por cartucho. */
  reloadTime: number;
  /** Recarrega um cartucho por vez, e um disparo interrompe. */
  perShell?: boolean;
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
  /** Segundos que os canos levam para girar antes do primeiro disparo. */
  spinUp?: number;
  /** Só facas: golpes no lugar de tiros. */
  melee?: MeleeDef;
  /** Fator de velocidade de movimento com o item na mão. */
  mobility: number;
  /** Custo em créditos (0 = inicial). */
  cost: number;
  /** Fase que precisa estar concluída para liberar a compra (0 = nenhuma). */
  requiresLevel: number;
}

/** Faca: campos de arma de fogo neutros, para compartilhar loja, save e troca de equipamento. */
function knife(o: Pick<WeaponDef, 'id' | 'name' | 'kind' | 'description' | 'cost' | 'requiresLevel'> & { melee: MeleeDef }): WeaponDef {
  const { slash } = o.melee;
  return {
    slot: 'melee', weight: 'light', damage: slash.damage, pellets: 1, fireRate: Math.round(60 / slash.interval), automatic: true, capacity: 0, reserve: 0, reloadTime: 0,
    spread: 0, spreadMax: 0, spreadPerShot: 0, spreadRecovery: 0, aimSpread: 1, range: slash.reach, rangeMax: slash.reach, minDamage: slash.damage, headshot: 1,
    recoil: 0, recoilSide: 0, aimZoom: 1, scope: false, mobility: 1.12, ...o,
  };
}

export const WEAPONS: Record<WeaponId, WeaponDef> = {
  pistol: {
    id: 'pistol', name: 'Faísca-7', kind: 'Pistola', slot: 'sidearm', weight: 'light',
    description: 'Sua desde o começo. Saque rápido e precisa em tiros espaçados.',
    damage: 28, pellets: 1, fireRate: 360, automatic: false, capacity: 14, reserve: 70, reloadTime: 1.4,
    spread: 0.35, spreadMax: 3.2, spreadPerShot: 0.7, spreadRecovery: 6, aimSpread: 0.45,
    range: 18, rangeMax: 45, minDamage: 14, headshot: 2.2, recoil: 1.1, recoilSide: 0.35,
    aimZoom: 0.84, scope: false, mobility: 1.04, cost: 0, requiresLevel: 0,
  },
  smg: {
    id: 'smg', name: 'Marimbondo', kind: 'Submetralhadora', slot: 'primary', weight: 'light',
    description: 'Cadência altíssima para limpar salas. Perde força à distância.',
    damage: 19, pellets: 1, fireRate: 900, automatic: true, capacity: 32, reserve: 160, reloadTime: 1.9,
    spread: 0.8, spreadMax: 4.2, spreadPerShot: 0.32, spreadRecovery: 8, aimSpread: 0.55,
    range: 14, rangeMax: 38, minDamage: 9, headshot: 1.7, recoil: 0.55, recoilSide: 0.4,
    aimZoom: 0.8, scope: false, mobility: 1.02, cost: 900, requiresLevel: 0,
  },
  carbine: {
    id: 'carbine', name: 'Arraia-44', kind: 'Carabina', slot: 'primary', weight: 'medium',
    description: 'Equilíbrio entre controle, dano e alcance. Serve em qualquer fase.',
    damage: 31, pellets: 1, fireRate: 640, automatic: true, capacity: 30, reserve: 120, reloadTime: 2.2,
    spread: 0.4, spreadMax: 3.4, spreadPerShot: 0.36, spreadRecovery: 7, aimSpread: 0.35,
    range: 32, rangeMax: 80, minDamage: 19, headshot: 2, recoil: 0.8, recoilSide: 0.42,
    aimZoom: 0.72, scope: false, mobility: 0.96, cost: 1800, requiresLevel: 1,
  },
  shotgun: {
    id: 'shotgun', name: 'Trovoada', kind: 'Escopeta', slot: 'primary', weight: 'medium',
    description: 'Nove projéteis por disparo. Decide encontros em corredores.',
    damage: 15, pellets: 9, fireRate: 85, automatic: false, capacity: 7, reserve: 35, reloadTime: 2.6,
    spread: 3.1, spreadMax: 5, spreadPerShot: 0.8, spreadRecovery: 4, aimSpread: 0.75,
    range: 9, rangeMax: 26, minDamage: 4, headshot: 1.4, recoil: 3.4, recoilSide: 0.6,
    aimZoom: 0.86, scope: false, mobility: 0.95, cost: 1500, requiresLevel: 1,
  },
  marksman: {
    id: 'marksman', name: 'Horizonte LR', kind: 'Precisão', slot: 'primary', weight: 'heavy',
    description: 'Luneta de alta ampliação. Um tiro na cabeça encerra a conversa.',
    damage: 95, pellets: 1, fireRate: 52, automatic: false, capacity: 6, reserve: 30, reloadTime: 2.9,
    spread: 2.4, spreadMax: 5, spreadPerShot: 1.5, spreadRecovery: 4, aimSpread: 0.02,
    range: 90, rangeMax: 180, minDamage: 80, headshot: 2.5, recoil: 4.2, recoilSide: 0.7,
    aimZoom: 0.24, scope: true, mobility: 0.88, cost: 2600, requiresLevel: 2,
  },
  revolver: {
    id: 'revolver', name: 'Sentença', kind: 'Revólver', slot: 'sidearm', weight: 'light',
    description: 'Seis tiros pesados. Substitui a pistola para quem não erra.',
    damage: 62, pellets: 1, fireRate: 170, automatic: false, capacity: 6, reserve: 36, reloadTime: 2.3,
    spread: 0.45, spreadMax: 4.5, spreadPerShot: 1.6, spreadRecovery: 5, aimSpread: 0.3,
    range: 26, rangeMax: 60, minDamage: 34, headshot: 2.4, recoil: 3.0, recoilSide: 0.6,
    aimZoom: 0.8, scope: false, mobility: 1.02, cost: 1200, requiresLevel: 1,
  },
  bullpup: {
    id: 'bullpup', name: 'Lince B3', kind: 'Fuzil compacto', slot: 'primary', weight: 'medium',
    description: 'Cano longo em corpo curto: rápido de girar e firme em rajadas.',
    damage: 25, pellets: 1, fireRate: 780, automatic: true, capacity: 34, reserve: 136, reloadTime: 2.5,
    spread: 0.45, spreadMax: 3.2, spreadPerShot: 0.3, spreadRecovery: 8, aimSpread: 0.38,
    range: 28, rangeMax: 70, minDamage: 15, headshot: 1.9, recoil: 0.62, recoilSide: 0.32,
    aimZoom: 0.74, scope: false, mobility: 1, cost: 2300, requiresLevel: 2,
  },
  drum: {
    id: 'drum', name: 'Temporal', kind: 'Escopeta automática', slot: 'primary', weight: 'heavy',
    description: 'Tambor de dezesseis cartuchos. Menos força por disparo, sem pausa entre eles.',
    damage: 11, pellets: 8, fireRate: 230, automatic: true, capacity: 16, reserve: 64, reloadTime: 3.2,
    spread: 3.6, spreadMax: 6.5, spreadPerShot: 0.9, spreadRecovery: 5, aimSpread: 0.8,
    range: 8, rangeMax: 24, minDamage: 3, headshot: 1.4, recoil: 2.0, recoilSide: 0.8,
    aimZoom: 0.86, scope: false, mobility: 0.9, cost: 2700, requiresLevel: 3,
  },
  dmr: {
    id: 'dmr', name: 'Gavião SM', kind: 'Rifle semiautomático', slot: 'primary', weight: 'medium',
    description: 'Luneta curta e tiro rápido a média distância, sem fechar a visão.',
    damage: 54, pellets: 1, fireRate: 260, automatic: false, capacity: 14, reserve: 70, reloadTime: 2.4,
    spread: 0.7, spreadMax: 3.6, spreadPerShot: 0.8, spreadRecovery: 5.5, aimSpread: 0.08,
    range: 55, rangeMax: 120, minDamage: 40, headshot: 2.2, recoil: 1.7, recoilSide: 0.4,
    aimZoom: 0.5, scope: false, mobility: 0.93, cost: 3000, requiresLevel: 3,
  },
  lmg: {
    id: 'lmg', name: 'Colosso', kind: 'Metralhadora leve', slot: 'primary', weight: 'heavy',
    description: 'Caixa de noventa tiros para segurar uma posição. Pesada e lenta para recarregar.',
    damage: 29, pellets: 1, fireRate: 700, automatic: true, capacity: 90, reserve: 270, reloadTime: 4.6,
    spread: 0.9, spreadMax: 4.4, spreadPerShot: 0.2, spreadRecovery: 5, aimSpread: 0.5,
    range: 30, rangeMax: 85, minDamage: 18, headshot: 1.8, recoil: 0.85, recoilSide: 0.6,
    aimZoom: 0.76, scope: false, mobility: 0.8, cost: 3600, requiresLevel: 4,
  },
  autopistol: {
    id: 'autopistol', name: 'Agulhão', kind: 'Pistola automática', slot: 'sidearm', weight: 'light',
    description: 'Esvazia o pente em um segundo. Salva quando a arma principal seca de perto.',
    damage: 17, pellets: 1, fireRate: 950, automatic: true, capacity: 18, reserve: 108, reloadTime: 1.6,
    spread: 0.9, spreadMax: 5, spreadPerShot: 0.42, spreadRecovery: 7, aimSpread: 0.6,
    range: 10, rangeMax: 30, minDamage: 8, headshot: 1.7, recoil: 0.8, recoilSide: 0.55,
    aimZoom: 0.84, scope: false, mobility: 1.04, cost: 1000, requiresLevel: 1,
  },
  pdw: {
    id: 'pdw', name: 'Caburé', kind: 'Defesa pessoal', slot: 'primary', weight: 'light',
    description: 'Cinquenta tiros no carregador de cima. Alcança mais que a Marimbondo e quase não recarrega.',
    damage: 18, pellets: 1, fireRate: 850, automatic: true, capacity: 50, reserve: 200, reloadTime: 2.6,
    spread: 0.6, spreadMax: 3.6, spreadPerShot: 0.24, spreadRecovery: 8, aimSpread: 0.45,
    range: 20, rangeMax: 48, minDamage: 11, headshot: 1.8, recoil: 0.45, recoilSide: 0.3,
    aimZoom: 0.78, scope: false, mobility: 1.03, cost: 2000, requiresLevel: 2,
  },
  battle: {
    id: 'battle', name: 'Sucuri', kind: 'Fuzil pesado', slot: 'primary', weight: 'medium',
    description: 'Derruba com dois tiros o que a carabina derruba com três. Cobra isso no recuo.',
    damage: 41, pellets: 1, fireRate: 510, automatic: true, capacity: 30, reserve: 120, reloadTime: 2.7,
    spread: 0.5, spreadMax: 4.6, spreadPerShot: 0.62, spreadRecovery: 5.5, aimSpread: 0.35,
    range: 34, rangeMax: 90, minDamage: 27, headshot: 2, recoil: 1.5, recoilSide: 0.7,
    aimZoom: 0.74, scope: false, mobility: 0.91, cost: 2900, requiresLevel: 3,
  },
  scout: {
    id: 'scout', name: 'Carcará', kind: 'Fuzil de precisão curta', slot: 'primary', weight: 'medium',
    description: 'Automático com luneta de baixa ampliação. Rajadas curtas que chegam longe.',
    damage: 32, pellets: 1, fireRate: 560, automatic: true, capacity: 25, reserve: 125, reloadTime: 2.4,
    spread: 0.6, spreadMax: 3.4, spreadPerShot: 0.34, spreadRecovery: 7, aimSpread: 0.15,
    range: 48, rangeMax: 110, minDamage: 24, headshot: 2.1, recoil: 0.7, recoilSide: 0.3,
    aimZoom: 0.5, scope: false, mobility: 0.94, cost: 3300, requiresLevel: 3,
  },
  lever: {
    id: 'lever', name: 'Mandacaru', kind: 'Rifle de alavanca', slot: 'primary', weight: 'medium',
    description: 'Oito tiros fortes, um por vez. Barata e certeira para quem escolhe o alvo.',
    damage: 82, pellets: 1, fireRate: 90, automatic: false, capacity: 8, reserve: 40, reloadTime: 3.4,
    spread: 0.5, spreadMax: 4, spreadPerShot: 1.4, spreadRecovery: 4.5, aimSpread: 0.15,
    range: 26, rangeMax: 75, minDamage: 46, headshot: 2.3, recoil: 2.8, recoilSide: 0.5,
    aimZoom: 0.72, scope: false, mobility: 0.98, cost: 1600, requiresLevel: 1,
  },
  rotary: {
    id: 'rotary', name: 'Furacão', kind: 'Metralhadora rotativa', slot: 'primary', weight: 'heavy',
    description: 'Seis canos e cento e cinquenta tiros. Demora a girar, depois nada fica de pé na frente dela.',
    damage: 21, pellets: 1, fireRate: 1200, automatic: true, capacity: 150, reserve: 300, reloadTime: 6,
    spread: 1.5, spreadMax: 4, spreadPerShot: 0.12, spreadRecovery: 5, aimSpread: 0.6,
    range: 24, rangeMax: 70, minDamage: 12, headshot: 1.5, recoil: 0.5, recoilSide: 0.5,
    aimZoom: 0.85, scope: false, spinUp: 0.6, mobility: 0.68, cost: 4300, requiresLevel: 4,
  },
  minigun: {
    id: 'minigun', name: 'Tormenta', kind: 'Metralhadora giratória', slot: 'primary', weight: 'heavy',
    description: 'Caixa de cem tiros e canos grossos. Bate mais forte que a Furacão, mas pesa e demora mais a girar.',
    damage: 32, pellets: 1, fireRate: 900, automatic: true, capacity: 100, reserve: 200, reloadTime: 6.4,
    spread: 1.4, spreadMax: 4.4, spreadPerShot: 0.16, spreadRecovery: 5, aimSpread: 0.6,
    range: 30, rangeMax: 80, minDamage: 19, headshot: 1.5, recoil: 0.8, recoilSide: 0.7,
    aimZoom: 0.85, scope: false, spinUp: 0.9, mobility: 0.62, cost: 5200, requiresLevel: 4,
  },
  pump: {
    id: 'pump', name: 'Cascavel', kind: 'Escopeta de bombear', slot: 'primary', weight: 'heavy',
    description: 'Um disparo resolve de perto. Bombeia a cada tiro e recarrega cartucho a cartucho, sem travar quem precisa atirar.',
    damage: 22, pellets: 9, fireRate: 68, automatic: false, capacity: 8, reserve: 32, reloadTime: 0.55, perShell: true,
    spread: 2.9, spreadMax: 5, spreadPerShot: 0.9, spreadRecovery: 4, aimSpread: 0.75,
    range: 10, rangeMax: 28, minDamage: 5, headshot: 1.4, recoil: 4.2, recoilSide: 0.7,
    aimZoom: 0.86, scope: false, mobility: 0.9, cost: 2200, requiresLevel: 2,
  },
  antimat: {
    id: 'antimat', name: 'Harpia', kind: 'Fuzil antimaterial', slot: 'primary', weight: 'heavy',
    description: 'Calibre .50 de ferrolho. Um tiro no corpo basta, mesmo contra colete leve. Errar custa caro.',
    damage: 160, pellets: 1, fireRate: 36, automatic: false, capacity: 5, reserve: 20, reloadTime: 3.8,
    spread: 3.2, spreadMax: 6, spreadPerShot: 2, spreadRecovery: 3.5, aimSpread: 0.012,
    range: 120, rangeMax: 240, minDamage: 140, headshot: 2, recoil: 6, recoilSide: 0.9,
    aimZoom: 0.18, scope: true, mobility: 0.74, cost: 4500, requiresLevel: 4,
  },
  precision: {
    id: 'precision', name: 'Tocaia', kind: 'Rifle de precisão', slot: 'primary', weight: 'medium',
    description: 'Semiautomático de madeira com luneta média. Dois tiros no corpo, e o segundo não demora.',
    damage: 72, pellets: 1, fireRate: 150, automatic: false, capacity: 10, reserve: 50, reloadTime: 2.7,
    spread: 1.6, spreadMax: 4.4, spreadPerShot: 1.1, spreadRecovery: 4.8, aimSpread: 0.035,
    range: 75, rangeMax: 160, minDamage: 58, headshot: 2.3, recoil: 2.5, recoilSide: 0.5,
    aimZoom: 0.34, scope: true, mobility: 0.92, cost: 3400, requiresLevel: 3,
  },
  knife: knife({
    id: 'knife', name: 'Ferrão', kind: 'Faca de combate', description: 'Sempre no cinto. Silenciosa, e fatal na estocada pelas costas.', cost: 0, requiresLevel: 0,
    melee: {
      slash: { damage: 40, chained: 25, interval: 0.4, windup: 0.07, reach: 1.9, arc: 22, back: 2 },
      stab: { damage: 65, chained: 65, interval: 1, windup: 0.12, reach: 1.55, arc: 14, back: 3.4 },
    },
  }),
  karambit: knife({
    id: 'karambit', name: 'Unha-de-Gato', kind: 'Lâmina em garra', description: 'Cortes mais rápidos e cruéis pelas costas, em troca de chegar mais perto.', cost: 1300, requiresLevel: 1,
    melee: {
      slash: { damage: 36, chained: 24, interval: 0.32, windup: 0.06, reach: 1.6, arc: 24, back: 2.8 },
      stab: { damage: 62, chained: 62, interval: 1, windup: 0.12, reach: 1.45, arc: 14, back: 3.6 },
    },
  }),
};

const ORDER: WeaponSlot[] = ['sidearm', 'primary', 'melee'];
/** Ordem da loja: por espaço e preço. */
export const WEAPON_LIST: WeaponDef[] = Object.values(WEAPONS).sort((a, b) => ORDER.indexOf(a.slot) - ORDER.indexOf(b.slot) || a.cost - b.cost);
export const STARTING_WEAPONS: WeaponId[] = ['pistol', 'knife'];
