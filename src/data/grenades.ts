export type GrenadeId = 'frag' | 'smoke' | 'flash';
export type GrenadeCounts = Record<GrenadeId, number>;

export interface GrenadeDef {
  id: GrenadeId;
  name: string;
  kind: string;
  description: string;
  /** Preço da unidade; granada é consumível. */
  cost: number;
  /** Quantas cabem no cinto. */
  max: number;
  requiresLevel: number;
  /** Segundos entre soltar e estourar. A de fumaça abre ao parar, e o pavio é só o limite. */
  fuse: number;
  /** Alcance do efeito, em metros. */
  radius: number;
  /** Segundos de fumaça ou da cegueira mais forte. */
  duration: number;
}

export const GRENADES: Record<GrenadeId, GrenadeDef> = {
  frag: {
    id: 'frag', name: 'Caroço', kind: 'Granada explosiva', cost: 160, max: 1, requiresLevel: 0, fuse: 1.6, radius: 7, duration: 0,
    description: 'Quica, rola e estoura em menos de dois segundos. Parede segura o estilhaço; você, não.',
  },
  smoke: {
    id: 'smoke', name: 'Cerração', kind: 'Granada de fumaça', cost: 110, max: 1, requiresLevel: 0, fuse: 5, radius: 4, duration: 15,
    description: 'Abre uma nuvem de quatro metros quando para. Ninguém enxerga através dela, nem eles, nem você.',
  },
  flash: {
    id: 'flash', name: 'Vaga-Lume', kind: 'Granada de luz', cost: 90, max: 2, requiresLevel: 0, fuse: 1.5, radius: 20, duration: 3.4,
    description: 'Cega e atordoa quem estiver olhando. Vire o rosto antes que ela acenda.',
  },
};
/** Ordem da tecla 4, da loja e da tela. */
export const GRENADE_LIST: GrenadeDef[] = [GRENADES.frag, GRENADES.smoke, GRENADES.flash];
export const noGrenades = (): GrenadeCounts => ({ frag: 0, smoke: 0, flash: 0 });
