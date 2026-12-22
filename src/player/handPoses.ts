import { Group, MathUtils, Matrix4, Quaternion, Vector3, type Object3D } from 'three';
import type { GrenadeId } from '../data/grenades';
import type { WeaponId } from '../data/weapons';

type Triple = readonly [number, number, number];
type Quad = readonly [number, number, number, number];
type FingerName = 'index' | 'middle' | 'ring' | 'pinky';

/** Mão ajustada a uma arma. Metros e eixos da arma (origem na empunhadura); ângulos em graus. */
export interface HandPose {
  /** Pulso e giro da palma. */
  readonly at: Triple;
  readonly turn: Quad;
  /** Vetor de rotação do antebraço em relação à palma. */
  readonly wrist: Triple;
  /** Abertura lateral e dobra das três juntas. */
  readonly index: Quad;
  readonly middle: Quad;
  readonly ring: Quad;
  readonly pinky: Quad;
  /** Vetor de rotação da base e dobra das duas juntas. */
  readonly thumb: readonly [number, number, number, number, number];
}
export interface WeaponHands {
  readonly right: HandPose;
  /** Nas facas, relativa ao corpo e não à lâmina. */
  readonly left: HandPose;
  /** Mão esquerda no carregador em repouso. */
  readonly reload?: HandPose;
  /** Mão direita aberta com o indicador no anel, enquanto o karambit gira. */
  readonly spin?: HandPose;
}

/** O que a arma está fazendo neste quadro. */
export interface HandFrame {
  dt: number;
  /** 0 na empunhadura, 1 no carregador. */
  reach: number;
  /** Quanto o carregador saiu do repouso. */
  mag: Vector3;
  /** Abertura da alavanca, 0 a 1. */
  lever: number;
  /** Volta do karambit, 0 a 1. */
  spin: number;
  /** Só nas facas: transformação da arma sem o golpe e com ele, para a mão livre não acompanhar a lâmina. */
  body?: Matrix4;
  rig?: Matrix4;
  grenade?: { pull: number; open: number };
  /** Do espaço do escudo para o de `HandRig.root`: a mão esquerda larga a arma e segura a barra. */
  shield?: Matrix4;
}

// Gerado por tools/blender/weapons/pack_arms.py: não editar à mão entre as marcas.
// <rig>
/** Eixo de dobra de cada dedo e ângulos da pose de repouso da malha. */
const HINGE: Record<FingerName | 'thumb', Triple> = { index: [0.98033, 0.15527, 0.12187], middle: [0.99924, 0.03489, 0.01745], ring: [0.99240, -0.08682, -0.08716], pinky: [0.95647, -0.22082, -0.19081], thumb: [0.36881, 0.70146, 0.60986] };
const REST_SPREAD: Record<FingerName, number> = { index: -9, middle: -2, ring: 5, pinky: 13 };
const REST_BEND = [32, 42, 26] as const;
const REST_THUMB = [14, 16] as const;
// </rig>

export const HAND_POSES: Record<WeaponId, WeaponHands> = {
  // <poses>
  pistol: {
    right: { at: [0.0059, 0.0117, 0.066], turn: [-0.4148, 0.3853, -0.5633, 0.6018], wrist: [-28, 6, 36], index: [2, 26, 81, 46], middle: [3, 70, 67, 45], ring: [2, 78, 73, 40], pinky: [2, 72, 66, 38], thumb: [10, -3, -14, 13, 11] },
    left: { at: [-0.035, 0.0041, 0.0455], turn: [0.4683, 0.5229, -0.5817, -0.4109], wrist: [-35, 3, 36], index: [-4, 44, 61, 39], middle: [3, 58, 56, 33], ring: [3, 66, 53, 28], pinky: [3, 64, 47, 24], thumb: [19, -1, -17, 7, 8] },
    reload: { at: [-0.0422, -0.0786, 0.0672], turn: [-0.3044, -0.7375, 0.6017, -0.0376], wrist: [-33, 0, 5], index: [-4, 53, 35, 16], middle: [0, 61, 51, 25], ring: [-1, 70, 56, 30], pinky: [5, 76, 65, 36], thumb: [0, 0, 0, 42, 13] },
  },
  revolver: {
    right: { at: [0.0108, 0.0019, 0.0598], turn: [-0.419, 0.4218, -0.5249, 0.6092], wrist: [-22, 0, 35], index: [-1, 23, 88, 53], middle: [4, 69, 76, 49], ring: [2, 81, 75, 34], pinky: [-1, 79, 61, 33], thumb: [4, -7, -17, 13, 12] },
    left: { at: [-0.0342, -0.0002, 0.0445], turn: [0.467, 0.5095, -0.5943, -0.4112], wrist: [-38, 5, 36], index: [-5, 65, 64, 35], middle: [-1, 64, 58, 30], ring: [4, 67, 63, 34], pinky: [5, 61, 55, 34], thumb: [16, 0, -13, 6, 8] },
    reload: { at: [-0.0365, 0.0173, 0.0142], turn: [-0.2982, -0.7346, 0.5441, 0.2746], wrist: [-35, 0, 6], index: [-5, 48, 52, 30], middle: [1, 44, 65, 37], ring: [0, 55, 64, 34], pinky: [1, 51, 65, 36], thumb: [0, -10, -8, 28, 30] },
  },
  smg: {
    right: { at: [0.0119, -0.0089, 0.0715], turn: [-0.3829, 0.4526, -0.5277, 0.6083], wrist: [-25, 0, 32], index: [-3, 20, 68, 44], middle: [0, 67, 68, 40], ring: [4, 72, 76, 35], pinky: [4, 66, 63, 34], thumb: [2, -11, -19, 14, 12] },
    left: { at: [-0.0445, 0.0553, -0.126], turn: [0.3635, 0.6421, -0.6733, -0.0475], wrist: [-47, -1, 10], index: [-8, 31, 47, 28], middle: [5, 38, 72, 38], ring: [2, 57, 65, 35], pinky: [0, 62, 63, 36], thumb: [-12, -16, -11, 24, 24] },
    reload: { at: [-0.0341, -0.0731, -0.0283], turn: [-0.3667, -0.6777, 0.4444, 0.4568], wrist: [-29, 0, 15], index: [-4, 68, 91, 42], middle: [1, 65, 80, 51], ring: [7, 62, 92, 45], pinky: [4, 63, 81, 45], thumb: [0, 0, -10, 18, 28] },
  },
  carbine: {
    right: { at: [0.007, -0.0024, 0.0721], turn: [-0.3972, 0.4189, -0.518, 0.6312], wrist: [-24, 0, 34], index: [3, 17, 71, 46], middle: [5, 59, 74, 49], ring: [2, 73, 70, 38], pinky: [2, 67, 61, 35], thumb: [4, -10, -17, 18, 14] },
    left: { at: [-0.0577, 0.0541, -0.1389], turn: [0.2829, 0.6209, -0.7062, 0.1889], wrist: [-44, -1, -1], index: [0, 38, 26, 26], middle: [1, 24, 60, 28], ring: [1, 37, 12, 6], pinky: [-1, 40, 34, 25], thumb: [12, -5, -18, 14, 14] },
    reload: { at: [-0.0281, -0.0874, -0.0331], turn: [-0.4881, -0.4681, 0.3576, 0.6441], wrist: [-19, 1, 34], index: [-2, 70, 89, 46], middle: [0, 58, 90, 50], ring: [2, 63, 89, 46], pinky: [7, 50, 59, 35], thumb: [20, 7, 0, 24, 33] },
  },
  shotgun: {
    right: { at: [0.0108, -0.005, 0.0703], turn: [-0.3829, 0.4422, -0.5249, 0.6183], wrist: [-25, 0, 32], index: [4, 20, 70, 42], middle: [1, 67, 68, 37], ring: [5, 74, 75, 34], pinky: [2, 71, 59, 28], thumb: [3, -12, -17, 18, 17] },
    left: { at: [-0.0342, 0.0163, -0.2248], turn: [-0.192, -0.7062, 0.6462, -0.2166], wrist: [-32, -1, -9], index: [-4, 35, 47, 32], middle: [0, 48, 45, 23], ring: [2, 50, 44, 26], pinky: [0, 54, 43, 24], thumb: [6, -6, -8, 14, 16] },
    reload: { at: [-0.0637, 0.03, -0.0306], turn: [-0.3227, -0.6545, 0.2611, 0.6319], wrist: [-22, 0, 7], index: [-3, 44, 41, 26], middle: [1, 46, 44, 26], ring: [4, 46, 51, 31], pinky: [2, 45, 40, 21], thumb: [-2, 1, 1, 17, 17] },
  },
  marksman: {
    right: { at: [0.0127, -0.0038, 0.0694], turn: [-0.3891, 0.4541, -0.5347, 0.5971], wrist: [-25, 0, 32], index: [2, 20, 72, 43], middle: [1, 67, 70, 39], ring: [4, 74, 75, 34], pinky: [2, 72, 61, 30], thumb: [3, -11, -17, 18, 16] },
    left: { at: [-0.0339, 0.0325, -0.1673], turn: [-0.2308, -0.6907, 0.6607, -0.1819], wrist: [-36, 1, -6], index: [-5, 58, 62, 27], middle: [-2, 56, 62, 33], ring: [-1, 71, 54, 27], pinky: [1, 69, 53, 32], thumb: [0, 0, 0, 50, 25] },
    reload: { at: [-0.0375, -0.0634, -0.0524], turn: [-0.251, -0.7617, 0.5885, -0.1025], wrist: [-29, 1, -1], index: [-7, 56, 40, 18], middle: [2, 58, 47, 24], ring: [0, 70, 47, 23], pinky: [9, 82, 40, 21], thumb: [0, 0, 0, 46, 13] },
  },
  bullpup: {
    right: { at: [0.0106, -0.0056, 0.0721], turn: [-0.3877, 0.4562, -0.5248, 0.6052], wrist: [-24, 0, 31], index: [4, 16, 70, 45], middle: [0, 62, 73, 42], ring: [5, 63, 80, 37], pinky: [3, 66, 62, 35], thumb: [5, -13, -19, 15, 13] },
    left: { at: [-0.0448, 0.034, -0.1066], turn: [-0.2839, -0.6899, 0.6478, -0.1547], wrist: [-37, -1, 1], index: [-3, 37, 51, 31], middle: [0, 52, 55, 31], ring: [4, 59, 50, 28], pinky: [0, 66, 45, 27], thumb: [6, 0, -13, 12, 17] },
    reload: { at: [-0.0456, -0.0431, 0.2712], turn: [-0.2606, -0.741, 0.6117, -0.0936], wrist: [-32, 0, 0], index: [-3, 53, 40, 26], middle: [2, 51, 48, 25], ring: [2, 60, 46, 26], pinky: [1, 67, 47, 24], thumb: [0, -13, -21, 15, 13] },
  },
  drum: {
    right: { at: [0.0122, -0.0062, 0.0714], turn: [-0.407, 0.4409, -0.5169, 0.6106], wrist: [-23, 2, 33], index: [-4, 16, 72, 49], middle: [5, 60, 73, 49], ring: [4, 72, 74, 40], pinky: [4, 66, 63, 37], thumb: [4, -11, -16, 15, 14] },
    left: { at: [-0.0455, 0.0422, -0.2361], turn: [-0.2965, -0.6795, 0.659, -0.1266], wrist: [-39, -2, 1], index: [-3, 40, 40, 24], middle: [3, 45, 50, 28], ring: [2, 55, 49, 26], pinky: [-2, 59, 42, 24], thumb: [2, -5, -10, 14, 14] },
    reload: { at: [-0.0572, -0.0651, -0.0947], turn: [-0.3444, -0.7196, 0.5988, 0.0706], wrist: [-35, -1, 10], index: [-8, 32, 38, 24], middle: [-1, 35, 35, 20], ring: [3, 34, 33, 20], pinky: [8, 24, 32, 19], thumb: [1, -4, -7, 11, 14] },
  },
  dmr: {
    right: { at: [0.0117, -0.0035, 0.0715], turn: [-0.3752, 0.4541, -0.5467, 0.5951], wrist: [-28, 2, 31], index: [4, 23, 66, 42], middle: [-1, 67, 66, 36], ring: [5, 69, 73, 39], pinky: [3, 66, 58, 34], thumb: [2, -14, -18, 17, 13] },
    left: { at: [-0.0455, 0.0722, -0.1717], turn: [0.3849, 0.6252, -0.6731, -0.0887], wrist: [-46, -5, 17], index: [1, 29, 52, 34], middle: [3, 45, 71, 42], ring: [1, 59, 68, 38], pinky: [1, 61, 57, 32], thumb: [-4, -14, -14, 21, 14] },
    reload: { at: [-0.0301, -0.0627, -0.0433], turn: [-0.4924, -0.4874, 0.3728, 0.6173], wrist: [-19, 0, 34], index: [-1, 59, 97, 48], middle: [2, 59, 88, 51], ring: [5, 61, 91, 43], pinky: [3, 68, 65, 37], thumb: [12, 10, 3, 20, 30] },
  },
  lmg: {
    right: { at: [0.011, -0.0025, 0.072], turn: [-0.3781, 0.4551, -0.5617, 0.5783], wrist: [-28, 1, 33], index: [0, 23, 67, 42], middle: [3, 66, 66, 42], ring: [4, 73, 73, 37], pinky: [3, 68, 60, 36], thumb: [2, -13, -17, 18, 13] },
    left: { at: [-0.0512, 0.0401, -0.2222], turn: [-0.3353, -0.7195, 0.5992, -0.1044], wrist: [-33, 0, 6], index: [-1, 47, 41, 24], middle: [0, 44, 42, 26], ring: [1, 53, 34, 14], pinky: [-1, 52, 51, 32], thumb: [6, -4, -10, 16, 17] },
    reload: { at: [-0.0549, -0.0726, -0.0757], turn: [-0.3571, -0.6934, 0.6231, 0.0574], wrist: [-39, 0, 11], index: [-7, 43, 39, 19], middle: [0, 42, 37, 14], ring: [6, 34, 39, 24], pinky: [10, 33, 30, 19], thumb: [0, -1, -1, 10, 15] },
  },
  autopistol: {
    right: { at: [0.0061, 0.0186, 0.0655], turn: [-0.4412, 0.3593, -0.5624, 0.6], wrist: [-29, 12, 36], index: [1, 27, 82, 50], middle: [5, 62, 73, 52], ring: [2, 77, 73, 40], pinky: [1, 73, 64, 34], thumb: [11, -3, -13, 10, 14] },
    left: { at: [-0.0359, 0.0084, 0.0465], turn: [0.4615, 0.5268, -0.6056, -0.3778], wrist: [-38, 3, 35], index: [-4, 47, 51, 32], middle: [5, 53, 54, 28], ring: [3, 64, 56, 33], pinky: [3, 65, 44, 24], thumb: [17, -2, -18, 5, 8] },
    reload: { at: [-0.0294, -0.1086, 0.0917], turn: [-0.3798, -0.6287, 0.4574, 0.5013], wrist: [-32, 0, 20], index: [-4, 52, 75, 43], middle: [3, 45, 89, 46], ring: [1, 66, 85, 44], pinky: [4, 62, 78, 47], thumb: [4, -3, -8, 32, 36] },
  },
  pdw: {
    right: { at: [0.0069, -0.0025, 0.0722], turn: [-0.3958, 0.4137, -0.5266, 0.6283], wrist: [-24, 0, 34], index: [-1, 19, 71, 44], middle: [4, 60, 72, 48], ring: [2, 71, 73, 35], pinky: [4, 63, 62, 40], thumb: [2, -9, -18, 16, 15] },
    left: { at: [-0.0474, 0.0246, -0.1127], turn: [-0.2924, -0.7379, 0.5979, -0.1123], wrist: [-32, 0, 1], index: [-4, 43, 48, 31], middle: [1, 49, 51, 31], ring: [0, 57, 50, 24], pinky: [2, 58, 42, 22], thumb: [0, -8, -16, 13, 12] },
    reload: { at: [-0.0684, 0.116, 0.095], turn: [-0.5685, -0.4011, -0.0974, 0.7116], wrist: [17, 0, 8], index: [1, 66, 47, 26], middle: [-1, 56, 54, 30], ring: [5, 46, 49, 24], pinky: [6, 32, 31, 19], thumb: [23, 0, 0, 44, 36] },
  },
  battle: {
    right: { at: [0.0098, -0.003, 0.0718], turn: [-0.3865, 0.4482, -0.5386, 0.5997], wrist: [-26, 0, 32], index: [3, 18, 71, 43], middle: [2, 64, 69, 43], ring: [8, 63, 79, 37], pinky: [5, 66, 58, 27], thumb: [3, -14, -17, 17, 14] },
    left: { at: [-0.0456, 0.0395, -0.2058], turn: [-0.2925, -0.6945, 0.6457, -0.1228], wrist: [-37, 0, 1], index: [-5, 37, 44, 25], middle: [0, 50, 58, 30], ring: [2, 55, 54, 33], pinky: [2, 54, 49, 29], thumb: [3, -7, -11, 16, 16] },
    reload: { at: [-0.0281, -0.073, -0.0553], turn: [-0.421, -0.5507, 0.3919, 0.6049], wrist: [-26, 0, 26], index: [-4, 56, 90, 47], middle: [1, 58, 85, 50], ring: [4, 60, 91, 46], pinky: [8, 47, 63, 40], thumb: [12, 6, -3, 22, 31] },
  },
  scout: {
    right: { at: [0.0073, -0.0079, 0.0739], turn: [-0.3942, 0.4158, -0.5057, 0.645], wrist: [-23, 1, 33], index: [-2, 16, 68, 44], middle: [3, 60, 76, 37], ring: [5, 70, 77, 38], pinky: [5, 59, 66, 35], thumb: [5, -10, -17, 15, 12] },
    left: { at: [-0.0461, 0.0508, -0.2147], turn: [-0.2559, -0.6899, 0.6638, -0.1339], wrist: [-38, -1, -3], index: [-4, 29, 41, 25], middle: [-1, 48, 60, 34], ring: [2, 51, 62, 35], pinky: [1, 53, 47, 27], thumb: [0, -11, -18, 18, 16] },
    reload: { at: [-0.023, -0.0719, -0.035], turn: [-0.3445, -0.6196, 0.4715, 0.5245], wrist: [-35, -1, 18], index: [-3, 52, 88, 40], middle: [0, 54, 86, 53], ring: [3, 55, 91, 46], pinky: [4, 47, 81, 51], thumb: [4, 0, -4, 23, 30] },
  },
  lever: {
    right: { at: [0.0088, -0.0029, 0.0727], turn: [-0.3837, 0.4358, -0.5474, 0.6026], wrist: [-28, 5, 31], index: [-1, 21, 64, 41], middle: [-2, 67, 68, 40], ring: [3, 69, 78, 36], pinky: [2, 66, 63, 37], thumb: [1, -11, -19, 16, 13] },
    left: { at: [-0.0491, 0.0328, -0.1901], turn: [-0.2757, -0.697, 0.6345, -0.1886], wrist: [-34, -2, 1], index: [-3, 38, 44, 28], middle: [0, 53, 60, 33], ring: [3, 57, 58, 33], pinky: [2, 57, 45, 25], thumb: [0, -9, -15, 18, 16] },
    reload: { at: [-0.0326, 0.0298, -0.0303], turn: [-0.2181, -0.714, 0.6541, -0.1216], wrist: [-35, 0, -4], index: [2, 33, 34, 30], middle: [6, 44, 62, 40], ring: [1, 59, 56, 31], pinky: [0, 64, 59, 33], thumb: [0, -10, -16, 15, 15] },
  },
  rotary: {
    right: { at: [0.011, -0.0025, 0.072], turn: [-0.3781, 0.4551, -0.5617, 0.5783], wrist: [-28, 1, 33], index: [0, 23, 67, 42], middle: [3, 66, 66, 42], ring: [4, 73, 73, 37], pinky: [3, 68, 60, 36], thumb: [2, -13, -17, 18, 13] },
    left: { at: [-0.0512, 0.0401, -0.2222], turn: [-0.3353, -0.7195, 0.5992, -0.1044], wrist: [-33, 0, 6], index: [-1, 47, 41, 24], middle: [0, 44, 42, 26], ring: [1, 53, 34, 14], pinky: [-1, 52, 51, 32], thumb: [6, -4, -10, 16, 17] },
    reload: { at: [-0.0549, -0.0726, -0.0757], turn: [-0.3571, -0.6934, 0.6231, 0.0574], wrist: [-39, 0, 11], index: [-7, 43, 39, 19], middle: [0, 42, 37, 14], ring: [6, 34, 39, 24], pinky: [10, 33, 30, 19], thumb: [0, -1, -1, 10, 15] },
  },
  knife: {
    right: { at: [0.0161, 0.0177, 0.0626], turn: [0.4378, -0.4817, 0.5854, -0.4834], wrist: [-29, 0, 26], index: [-4, 52, 85, 55], middle: [0, 71, 88, 47], ring: [-2, 81, 87, 45], pinky: [-2, 78, 84, 44], thumb: [11, -1, -14, 23, 31] },
    left: { at: [-0.29, -0.05, 0.07], turn: [-0.4543, -0.6813, 0.0786, 0.5685], wrist: [14, 0, 20], index: [-3, 40, 52, 28], middle: [0, 50, 58, 30], ring: [1, 57, 60, 32], pinky: [4, 60, 58, 32], thumb: [4, 6, 8, 16, 22] },
  },
  karambit: {
    right: { at: [0.007, 0.0019, 0.0643], turn: [-0.3246, 0.5321, -0.5346, 0.5708], wrist: [-33, 0, 15], index: [-2, 66, 102, 54], middle: [2, 81, 85, 53], ring: [-2, 89, 86, 50], pinky: [-2, 85, 87, 44], thumb: [11, -1, -9, 23, 29] },
    left: { at: [-0.29, -0.05, 0.07], turn: [-0.4543, -0.6813, 0.0786, 0.5685], wrist: [14, 0, 20], index: [-3, 40, 52, 28], middle: [0, 50, 58, 30], ring: [1, 57, 60, 32], pinky: [4, 60, 58, 32], thumb: [4, 6, 8, 16, 22] },
    spin: { at: [0.1302, -0.1195, 0.0672], turn: [-0.5865, 0.7063, -0.0231, 0.3957], wrist: [26, 0, 9], index: [-8, 15, 13, 9], middle: [2, 53, 31, 16], ring: [4, 59, 47, 21], pinky: [9, 50, 40, 22], thumb: [-8, -12, 0, 4, 6] },
  },
  // </poses>
};

/**
 * Granada na mão. Mesma convenção das armas, com a origem no centro do corpo da granada (a origem do GLB): a alavanca fica
 * sob a palma e a argola do pino à esquerda. `right` envolve a granada; `left` tem o indicador na argola, pronta para puxar.
 *
 * Uso: `hands.holdGrenade(id)` no lugar de `setWeapon` e, a cada quadro, `update` com `grenade` preenchido. O modelo da
 * granada vai no mesmo grupo de `hands.root`, na origem. `pull` 0 a 1 puxa o pino: a mão esquerda anda `PIN_PULL` metros
 * para a esquerda e some do quadro; quem desenha o pino pode somar `hands.pin` à posição dele. `open` 0 a 1 abre a mão
 * direita na hora de soltar. O movimento do braço no arremesso é da transformação do grupo inteiro, como no golpe da faca.
 * `hands.setWeapon(id)` volta à arma.
 */
export const GRENADE_POSES: Record<GrenadeId, WeaponHands> = {
  // <grenades>
  frag: {
    right: { at: [0.0227, -0.0198, 0.0717], turn: [-0.3678, 0.5031, -0.4291, 0.6538], wrist: [-24, 0, 28], index: [-3, 64, 64, 32], middle: [0, 59, 64, 33], ring: [4, 61, 68, 30], pinky: [6, 53, 57, 36], thumb: [2, 6, -14, 25, 30] },
    left: { at: [-0.126, 0.0436, 0.0498], turn: [-0.5006, -0.4343, -0.1438, 0.7349], wrist: [5, 0, 3], index: [-1, 46, 59, 35], middle: [4, 62, 66, 35], ring: [2, 72, 66, 35], pinky: [3, 70, 65, 35], thumb: [3, -25, -19, 12, -7] },
  },
  smoke: {
    right: { at: [0.019, -0.0158, 0.0687], turn: [-0.325, 0.5234, -0.4583, 0.6406], wrist: [-29, 0, 26], index: [-8, 42, 70, 40], middle: [-1, 62, 61, 34], ring: [6, 59, 71, 30], pinky: [2, 60, 54, 29], thumb: [20, 6, -17, 18, 27] },
    left: { at: [-0.126, 0.0628, 0.052], turn: [-0.5203, -0.4251, -0.1422, 0.7268], wrist: [7, 0, 4], index: [1, 43, 58, 44], middle: [6, 58, 71, 37], ring: [3, 72, 67, 35], pinky: [3, 70, 65, 35], thumb: [2, -17, -25, 11, -7] },
  },
  flash: {
    right: { at: [0.0208, -0.0144, 0.0707], turn: [-0.3323, 0.5503, -0.4485, 0.621], wrist: [-28, 0, 24], index: [-9, 49, 76, 46], middle: [-1, 65, 67, 38], ring: [5, 64, 77, 41], pinky: [1, 66, 60, 32], thumb: [19, 2, -16, 17, 25] },
    left: { at: [-0.1227, 0.059, 0.0538], turn: [-0.5071, -0.404, -0.1551, 0.7454], wrist: [6, 0, 3], index: [0, 46, 59, 38], middle: [5, 62, 70, 38], ring: [3, 75, 68, 36], pinky: [3, 70, 65, 35], thumb: [4, -27, -16, 13, -4] },
  },
  // </grenades>
};
/**
 * Mão esquerda no escudo: punho fechado na barra vertical, antebraço vindo de baixo. Origem no centro da barra (30 mm de
 * diâmetro, 125 mm em Y), lado de fora em -Z. Use `HandFrame.shield` para dizer onde o escudo está.
 */
// <shield>
export const SHIELD_POSE: HandPose = { at: [-0.0554, -0.0058, 0.0395], turn: [-0.4798, -0.7308, 0.2787, 0.3976], wrist: [14, -1, 17], index: [1, 79, 91, 48], middle: [2, 74, 84, 42], ring: [-1, 84, 78, 40], pinky: [0, 82, 73, 38], thumb: [12, 0, 0, 36, 43] };
// </shield>
/** Distância que a argola anda até sair. */
const PIN_PULL = 0.07;

const FINGERS: readonly FingerName[] = ['index', 'middle', 'ring', 'pinky'];
const D = MathUtils.DEG2RAD;
const Z = new Vector3(0, 0, 1);
/** Punho 0-2, dedos 3-18, polegar 19-23. */
const SIZE = 24;
const THUMB = 19;

const v = new Vector3(), a = new Vector3(), q = new Quaternion(), q2 = new Quaternion(), m = new Matrix4(), held = new Matrix4(), one = new Vector3(1, 1, 1);

class Fit {
  readonly at = new Vector3();
  readonly turn = new Quaternion();
  readonly bend = new Float32Array(SIZE);

  set(p: HandPose): this {
    this.at.fromArray(p.at); this.turn.fromArray(p.turn).normalize();
    this.bend.set([...p.wrist, ...p.index, ...p.middle, ...p.ring, ...p.pinky, ...p.thumb]);
    return this;
  }
  copy(o: Fit): this { this.at.copy(o.at); this.turn.copy(o.turn); this.bend.set(o.bend); return this; }
  mix(o: Fit, k: number): this {
    this.at.lerp(o.at, k); this.turn.slerp(o.turn, k);
    for (let i = 0; i < SIZE; i++) this.bend[i]! += (o.bend[i]! - this.bend[i]!) * k;
    return this;
  }
  /** Dobra ou estica um dedo: base, meio e ponta. */
  curl(finger: number, base: number, mid: number, tip: number): void {
    const i = 3 + finger * 4;
    this.bend[i + 1]! += base; this.bend[i + 2]! += mid; this.bend[i + 3]! += tip;
  }
}

/** Uma mão: ossos pelo nome, com o osso auxiliar que gira metade para a junta não murchar. */
class Hand {
  private readonly bones: { full: Object3D; half: Object3D }[] = [];
  private readonly root: Object3D | undefined;
  private readonly wrist: { full: Object3D; half: Object3D } | null;
  readonly fit = new Fit();

  constructor(tree: Object3D, private readonly side: 'r' | 'l') {
    const get = (n: string): Object3D | undefined => tree.getObjectByName(`${side}_${n}`);
    this.root = get('hand');
    const pair = (full: string, half: string): { full: Object3D; half: Object3D } | null => { const f = get(full), h = get(half); return f && h ? { full: f, half: h } : null; };
    this.wrist = pair('forearm', 'wrist');
    for (const f of [...FINGERS, 'thumb']) for (let i = 1; i <= 3; i++) { const p = pair(`${f}${i}`, `${f}${i}h`); if (p) this.bones.push(p); }
  }

  private put(b: { full: Object3D; half: Object3D } | null | undefined): void {
    if (!b) return;
    if (this.side === 'l') { q.y = -q.y; q.z = -q.z; }
    b.full.quaternion.copy(q);
    if (q.w < 0) q.set(-q.x, -q.y, -q.z, -q.w);
    q.w += 1; b.half.quaternion.copy(q.normalize());
  }
  private vector(x: number, y: number, z: number): Quaternion {
    const n = v.set(x * D, y * D, z * D).length();
    return n < 1e-6 ? q.identity() : q.setFromAxisAngle(v.divideScalar(n), n);
  }

  apply(): void {
    if (!this.root) return;
    const { at, turn, bend: b } = this.fit;
    this.root.position.copy(at); this.root.quaternion.copy(turn);
    this.vector(b[0]!, b[1]!, b[2]!); this.put(this.wrist);
    FINGERS.forEach((f, k) => {
      const o = 3 + k * 4;
      a.fromArray(HINGE[f]);
      q.setFromAxisAngle(a, (REST_BEND[0] - b[o + 1]!) * D).premultiply(q2.setFromAxisAngle(Z, (REST_SPREAD[f] - b[o]!) * D)); this.put(this.bones[k * 3]);
      for (const i of [1, 2] as const) { q.setFromAxisAngle(a, (REST_BEND[i] - b[o + 1 + i]!) * D); this.put(this.bones[k * 3 + i]); }
    });
    this.vector(b[THUMB]!, b[THUMB + 1]!, b[THUMB + 2]!); this.put(this.bones[12]);
    a.fromArray(HINGE.thumb);
    for (const i of [0, 1] as const) { q.setFromAxisAngle(a, (REST_THUMB[i] - b[THUMB + 3 + i]!) * D); this.put(this.bones[13 + i]); }
  }
}

const TRIGGER_TIME = 0.11;
const SHIELD = new Fit().set(SHIELD_POSE);

/** Duas mãos com esqueleto que assumem a pose de cada arma e acompanham gatilho, recarga, alavanca e faca. */
export class HandRig {
  /** Fica no mesmo grupo da arma. */
  readonly root = new Group();
  private readonly right: Hand;
  private readonly left: Hand;
  /** Quanto o pino da granada já andou com a mão esquerda. */
  readonly pin = new Vector3();
  private readonly grip = { right: new Fit(), left: new Fit(), reload: new Fit(), spin: new Fit() };
  private melee = false;
  private hasReload = false;
  private hasSpin = false;
  private trigger = 0;

  /** `arms` é arms.glb clonado com SkeletonUtils.clone, já com os materiais da cena. */
  constructor(arms: Object3D) {
    for (const n of ['hand_r', 'hand_l', 'r_hand', 'l_hand']) { const o = arms.getObjectByName(n); if (o) this.root.add(o); }
    this.right = new Hand(this.root, 'r'); this.left = new Hand(this.root, 'l');
  }

  setWeapon(id: WeaponId): void { this.take(HAND_POSES[id], id === 'knife' || id === 'karambit'); }
  holdGrenade(id: GrenadeId): void { this.take(GRENADE_POSES[id], true); }
  private take(p: WeaponHands, melee: boolean): void {
    this.grip.right.set(p.right); this.grip.left.set(p.left);
    this.hasReload = p.reload !== undefined; this.hasSpin = p.spin !== undefined;
    if (p.reload) this.grip.reload.set(p.reload);
    if (p.spin) this.grip.spin.set(p.spin);
    this.melee = melee;
    this.trigger = 0;
  }
  /** Aperta o gatilho uma vez. */
  pull(): void { this.trigger = TRIGGER_TIME; }

  update(f: HandFrame): void {
    this.trigger = Math.max(0, this.trigger - f.dt);
    const r = this.right.fit.copy(this.grip.right), l = this.left.fit.copy(f.shield ? SHIELD : this.grip.left);
    if (f.shield) held.compose(l.at, l.turn, one).premultiply(f.shield).decompose(l.at, l.turn, v);
    const press = Math.sin((this.trigger / TRIGGER_TIME) * Math.PI);
    if (!this.melee) r.curl(0, 0, press * 7, press * 6);
    if (f.lever > 0) {
      // Os três dedos dentro da alça empurram a alavanca para a frente.
      for (let i = 1; i < 4; i++) r.curl(i, f.lever * -30, f.lever * -34, f.lever * -12);
      r.at.y -= f.lever * 0.012; r.at.z -= f.lever * 0.012;
    }
    if (this.hasSpin && f.spin > 0 && f.spin < 1) r.mix(this.grip.spin, MathUtils.smoothstep(f.spin, 0, 0.14) * (1 - MathUtils.smoothstep(f.spin, 0.84, 1)));
    if (this.hasReload && f.reach > 0) {
      l.mix(this.grip.reload, f.reach);
      l.at.addScaledVector(f.mag, f.reach);
      // Abre os dedos no caminho e desvia por baixo da arma.
      const mid = 4 * f.reach * (1 - f.reach);
      l.at.y -= mid * 0.035; l.at.x -= mid * 0.02;
      for (let i = 0; i < 4; i++) l.curl(i, mid * -14, mid * -20, mid * -8);
    }
    this.pin.set(0, 0, 0);
    if (f.grenade) {
      const { pull, open } = f.grenade, away = MathUtils.smoothstep(pull, 0.45, 1);
      this.pin.set(-PIN_PULL * MathUtils.smoothstep(pull, 0, 0.45), 0, 0);
      l.at.add(this.pin); l.at.x -= away * 0.22; l.at.y -= away * 0.3; l.at.z += away * 0.06;
      this.pin.x -= away * 0.22; this.pin.y -= away * 0.3; this.pin.z += away * 0.06;
      for (let i = 0; i < 4; i++) r.curl(i, open * -40, open * -44, open * -18);
      r.bend[THUMB + 1]! -= open * 18; r.bend[THUMB + 3]! -= open * 10;
    }
    if (f.body && f.rig && !f.shield) {
      m.copy(f.rig).invert().multiply(f.body).multiply(held.compose(l.at, l.turn, one)).decompose(l.at, l.turn, v);
    }
    this.right.apply(); this.left.apply();
  }
}
