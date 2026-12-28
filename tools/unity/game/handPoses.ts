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
  /** Quanto a telha da escopeta recuou, em metros. */
  pump: number;
  /** Volta do karambit, 0 a 1. */
  spin: number;
  /** Só nas facas: transformação da arma sem o golpe e com ele, para a mão livre não acompanhar a lâmina. */
  body?: Matrix4;
  rig?: Matrix4;
  /** `free`: a mão esquerda, já sem o pino, na guarda da faca com este desvio; pede `body` e `rig`. */
  grenade?: { pull: number; open: number; free: Vector3 | null };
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
    right: { at: [-0.0073, -0.0191, 0.0798], turn: [-0.344, 0.3606, -0.4961, 0.711], wrist: [-27, 0, 32], index: [8, 20, 56, 25], middle: [5, 53, 74, 42], ring: [9, 57, 71, 45], pinky: [7, 55, 54, 38], thumb: [6, -32, -4, 13, 5] },
    left: { at: [-0.0438, 0.0101, 0.0449], turn: [0.4754, 0.5276, -0.6088, -0.3536], wrist: [-38, 4, 36], index: [-2, 48, 61, 31], middle: [2, 53, 54, 39], ring: [-1, 64, 49, 24], pinky: [7, 55, 39, 21], thumb: [16, -1, -16, 10, 10] },
    reload: { at: [-0.0464, -0.0909, 0.0548], turn: [-0.3435, -0.7565, 0.5501, -0.0837], wrist: [-27, 0, 10], index: [-6, 60, 28, 18], middle: [-1, 69, 47, 20], ring: [2, 73, 53, 20], pinky: [5, 84, 49, 26], thumb: [0, 0, 0, 30, 9] },
  },
  revolver: {
    right: { at: [-0.0041, -0.0212, 0.0777], turn: [-0.3453, 0.3689, -0.4863, 0.7129], wrist: [-26, 0, 31], index: [8, 21, 56, 26], middle: [5, 56, 73, 40], ring: [7, 61, 71, 38], pinky: [5, 58, 55, 37], thumb: [8, -33, 0, 16, 6] },
    left: { at: [-0.036, 0.008, 0.0463], turn: [0.4543, 0.489, -0.6282, -0.3998], wrist: [-43, 7, 36], index: [-1, 55, 63, 35], middle: [2, 55, 59, 37], ring: [0, 66, 57, 30], pinky: [3, 63, 50, 26], thumb: [13, -2, -13, 9, 10] },
    reload: { at: [-0.0365, 0.0173, 0.0142], turn: [-0.2982, -0.7346, 0.5441, 0.2746], wrist: [-35, 0, 6], index: [-5, 48, 52, 30], middle: [1, 44, 65, 37], ring: [0, 55, 64, 34], pinky: [1, 51, 65, 36], thumb: [0, -10, -8, 28, 30] },
  },
  smg: {
    right: { at: [-0.0049, -0.0194, 0.0774], turn: [-0.3314, 0.3648, -0.4761, 0.7283], wrist: [-27, 0, 30], index: [8, 22, 56, 24], middle: [6, 55, 69, 41], ring: [9, 59, 67, 39], pinky: [6, 58, 50, 34], thumb: [5, -34, -1, 17, 6] },
    left: { at: [-0.0532, 0.0536, -0.1168], turn: [0.3937, 0.6072, -0.6733, 0.1515], wrist: [-45, 0, 11], index: [2, 26, 72, 44], middle: [4, 64, 58, 20], ring: [-1, 75, 48, 15], pinky: [-4, 70, 53, 23], thumb: [4, 2, -6, -2, 3] },
    reload: { at: [-0.0334, -0.0776, -0.0259], turn: [-0.3697, -0.6621, 0.413, 0.5043], wrist: [-28, 0, 16], index: [-4, 41, 80, 54], middle: [2, 60, 85, 51], ring: [5, 59, 92, 37], pinky: [6, 51, 84, 47], thumb: [32, -15, -16, 11, 8] },
  },
  carbine: {
    right: { at: [-0.0032, -0.0189, 0.0771], turn: [-0.3341, 0.381, -0.4787, 0.717], wrist: [-27, 0, 29], index: [9, 21, 56, 25], middle: [6, 54, 69, 42], ring: [9, 58, 69, 39], pinky: [6, 57, 52, 34], thumb: [6, -36, 0, 17, 6] },
    left: { at: [-0.0445, 0.045, -0.1373], turn: [0.2957, 0.6493, -0.6716, 0.1997], wrist: [-40, 0, 1], index: [3, 18, 56, 45], middle: [0, 48, 59, 30], ring: [-1, 62, 48, 28], pinky: [-4, 65, 39, 14], thumb: [-6, -7, -4, 11, 16] },
    reload: { at: [-0.0321, -0.069, -0.0433], turn: [-0.3408, -0.6794, 0.3869, 0.5221], wrist: [-27, 0, 12], index: [-4, 43, 81, 50], middle: [1, 59, 86, 45], ring: [4, 60, 91, 36], pinky: [4, 55, 83, 47], thumb: [31, -8, -5, 3, 5] },
  },
  shotgun: {
    right: { at: [-0.0044, -0.0196, 0.0763], turn: [-0.3276, 0.3665, -0.4741, 0.7305], wrist: [-27, 0, 30], index: [7, 23, 55, 25], middle: [6, 55, 69, 37], ring: [9, 60, 67, 38], pinky: [6, 59, 50, 34], thumb: [6, -34, 1, 19, 6] },
    left: { at: [-0.032, 0.0139, -0.223], turn: [-0.2277, -0.6836, 0.6536, -0.2316], wrist: [-34, -1, -6], index: [-3, 11, 52, 34], middle: [0, 43, 68, 38], ring: [-1, 56, 63, 32], pinky: [-1, 68, 40, 23], thumb: [0, 0, -1, 15, 16] },
    reload: { at: [-0.066, 0.0266, -0.0405], turn: [-0.3306, -0.7033, 0.3488, 0.5239], wrist: [-24, 0, 8], index: [-3, 40, 39, 23], middle: [-4, 33, 42, 30], ring: [-3, 21, 16, 6], pinky: [12, 7, 41, 44], thumb: [-9, 19, 1, 40, 28] },
  },
  marksman: {
    right: { at: [-0.0043, -0.0184, 0.0769], turn: [-0.3317, 0.3703, -0.4801, 0.7227], wrist: [-27, 0, 30], index: [8, 22, 55, 26], middle: [6, 55, 69, 39], ring: [9, 59, 68, 40], pinky: [6, 58, 51, 35], thumb: [6, -35, 1, 19, 6] },
    left: { at: [-0.0351, 0.0266, -0.1851], turn: [-0.197, -0.6606, 0.6208, -0.3733], wrist: [-28, 0, -5], index: [1, 29, 67, 36], middle: [2, 58, 61, 28], ring: [-1, 72, 48, 21], pinky: [-1, 73, 39, 19], thumb: [0, 0, 0, 19, 14] },
    reload: { at: [-0.0451, -0.0655, -0.0613], turn: [-0.3453, -0.7116, 0.6064, -0.0813], wrist: [-34, 0, 10], index: [-10, 68, 34, 12], middle: [-3, 68, 58, 12], ring: [-7, 77, 56, 13], pinky: [7, 91, 42, 24], thumb: [0, 0, 0, 36, 16] },
  },
  bullpup: {
    right: { at: [-0.0044, -0.0204, 0.0767], turn: [-0.3286, 0.3655, -0.4697, 0.7334], wrist: [-27, 0, 29], index: [8, 23, 55, 25], middle: [6, 53, 70, 38], ring: [9, 60, 68, 38], pinky: [6, 59, 50, 34], thumb: [6, -34, 0, 18, 6] },
    left: { at: [-0.045, 0.0346, -0.1095], turn: [-0.29, -0.6662, 0.6656, -0.1701], wrist: [-39, 0, 0], index: [-2, 36, 50, 37], middle: [1, 45, 63, 29], ring: [4, 58, 52, 24], pinky: [-5, 66, 31, 12], thumb: [0, 0, -12, 11, 16] },
    reload: { at: [-0.038, -0.0518, 0.2623], turn: [-0.3059, -0.7588, 0.5728, 0.05], wrist: [-31, 0, 5], index: [-2, 58, 37, 16], middle: [4, 65, 57, 27], ring: [8, 68, 67, 21], pinky: [13, 91, 52, 26], thumb: [0, 0, 0, 28, -3] },
  },
  drum: {
    right: { at: [-0.0022, -0.0206, 0.0765], turn: [-0.3354, 0.3776, -0.4692, 0.7244], wrist: [-26, 0, 29], index: [7, 21, 56, 27], middle: [4, 56, 68, 41], ring: [8, 60, 68, 38], pinky: [5, 59, 51, 34], thumb: [6, -35, 0, 18, 6] },
    left: { at: [-0.0446, 0.0416, -0.2406], turn: [0.3459, 0.6529, -0.6623, 0.1245], wrist: [-41, 4, 3], index: [4, 23, 61, 47], middle: [3, 59, 52, 24], ring: [-1, 71, 42, 18], pinky: [-6, 70, 44, 25], thumb: [3, -5, 3, 10, 6] },
    reload: { at: [-0.0623, -0.0786, -0.0977], turn: [-0.3368, -0.7297, 0.5903, 0.0748], wrist: [-34, 0, 9], index: [-9, 32, 37, 18], middle: [-1, 36, 32, 17], ring: [6, 33, 29, 16], pinky: [10, 29, 23, 12], thumb: [-6, -8, -6, 9, 8] },
  },
  dmr: {
    right: { at: [-0.0033, -0.0204, 0.0764], turn: [-0.3303, 0.3735, -0.4702, 0.7283], wrist: [-26, 0, 29], index: [8, 22, 55, 26], middle: [6, 54, 69, 43], ring: [9, 60, 68, 40], pinky: [5, 59, 51, 34], thumb: [6, -35, 1, 18, 6] },
    left: { at: [-0.0387, 0.055, -0.1822], turn: [0.2819, 0.6621, -0.6781, 0.1494], wrist: [-41, 0, -1], index: [3, 13, 62, 44], middle: [2, 52, 73, 44], ring: [-2, 65, 70, 32], pinky: [-1, 76, 51, 26], thumb: [7, 1, -10, 7, 12] },
    reload: { at: [-0.0274, -0.0522, -0.0478], turn: [-0.3335, -0.636, 0.4116, 0.5612], wrist: [-31, 0, 15], index: [-5, 42, 74, 43], middle: [2, 56, 82, 51], ring: [5, 55, 89, 41], pinky: [4, 50, 74, 43], thumb: [34, -9, -5, 4, 6] },
  },
  lmg: {
    right: { at: [-0.0033, -0.0154, 0.0779], turn: [-0.3404, 0.3826, -0.4936, 0.7029], wrist: [-27, 0, 31], index: [8, 20, 59, 24], middle: [6, 54, 70, 40], ring: [9, 58, 69, 40], pinky: [6, 56, 53, 35], thumb: [6, -37, 2, 21, 5] },
    left: { at: [-0.05, 0.0399, -0.2186], turn: [0.309, 0.6244, -0.6605, 0.2799], wrist: [-39, 0, 1], index: [-1, 26, 61, 33], middle: [-1, 53, 58, 30], ring: [1, 60, 56, 27], pinky: [0, 63, 40, 21], thumb: [-3, -3, -3, 4, 11] },
    reload: { at: [-0.0531, -0.0902, -0.0808], turn: [-0.322, -0.6817, 0.6568, -0.013], wrist: [-41, 0, 7], index: [-2, 50, 36, 5], middle: [1, 52, 29, 12], ring: [5, 35, 43, 29], pinky: [7, 35, 27, 18], thumb: [-6, 0, -3, 10, 14] },
  },
  autopistol: {
    right: { at: [-0.0044, -0.0209, 0.0797], turn: [-0.3506, 0.3714, -0.4874, 0.7082], wrist: [-26, 0, 32], index: [8, 18, 58, 25], middle: [4, 55, 74, 37], ring: [9, 58, 72, 44], pinky: [7, 56, 54, 36], thumb: [8, -34, -3, 10, 5] },
    left: { at: [-0.0421, 0.0105, 0.0465], turn: [0.486, 0.5057, -0.5978, -0.3882], wrist: [-39, 8, 36], index: [3, 58, 56, 33], middle: [3, 54, 59, 34], ring: [2, 66, 51, 28], pinky: [3, 62, 51, 28], thumb: [16, 0, -17, 8, 9] },
    reload: { at: [-0.0346, -0.1339, 0.092], turn: [-0.3846, -0.6451, 0.4309, 0.5003], wrist: [-29, 0, 19], index: [-1, 31, 72, 45], middle: [2, 54, 83, 51], ring: [5, 55, 88, 40], pinky: [5, 55, 77, 41], thumb: [5, -16, 3, 34, 34] },
  },
  pdw: {
    right: { at: [-0.0034, -0.0214, 0.0769], turn: [-0.3326, 0.3699, -0.4659, 0.7318], wrist: [-26, 0, 29], index: [6, 22, 54, 27], middle: [5, 54, 68, 47], ring: [8, 58, 68, 42], pinky: [7, 57, 52, 36], thumb: [6, -32, -1, 19, 5] },
    left: { at: [-0.0457, 0.0296, -0.1131], turn: [-0.305, -0.669, 0.6664, -0.1238], wrist: [-41, 0, 2], index: [-5, 46, 44, 26], middle: [0, 55, 50, 24], ring: [1, 58, 49, 20], pinky: [-2, 61, 45, 21], thumb: [0, 0, -15, 12, 17] },
    reload: { at: [-0.0601, 0.1315, 0.1001], turn: [-0.5957, -0.472, 0.0211, 0.6496], wrist: [14, 0, 18], index: [12, 86, 51, 22], middle: [3, 80, 48, 22], ring: [-2, 46, 62, 49], pinky: [-5, 14, 35, 34], thumb: [-33, 15, -1, 58, 46] },
  },
  battle: {
    right: { at: [-0.0069, -0.0225, 0.0769], turn: [-0.3202, 0.3505, -0.4615, 0.7494], wrist: [-27, 0, 29], index: [7, 24, 52, 23], middle: [6, 52, 70, 38], ring: [8, 59, 67, 38], pinky: [5, 58, 50, 36], thumb: [5, -31, -4, 14, 6] },
    left: { at: [-0.0388, 0.0348, -0.2064], turn: [-0.2998, -0.6731, 0.656, -0.1632], wrist: [-39, 0, 1], index: [3, 20, 63, 44], middle: [-1, 52, 67, 33], ring: [-3, 63, 62, 24], pinky: [-2, 72, 42, 22], thumb: [2, 1, -2, 15, 15] },
    reload: { at: [-0.0374, -0.07, -0.0708], turn: [-0.3523, -0.688, 0.3569, 0.5246], wrist: [-24, 0, 11], index: [-4, 45, 80, 49], middle: [2, 58, 84, 43], ring: [5, 61, 86, 36], pinky: [4, 56, 74, 45], thumb: [29, -6, -16, 10, 11] },
  },
  scout: {
    right: { at: [-0.0054, -0.019, 0.0773], turn: [-0.3297, 0.3641, -0.4783, 0.728], wrist: [-27, 0, 30], index: [6, 23, 54, 26], middle: [5, 54, 69, 37], ring: [9, 59, 68, 40], pinky: [6, 58, 51, 34], thumb: [5, -33, -2, 17, 6] },
    left: { at: [-0.0416, 0.0467, -0.1956], turn: [0.2594, 0.6619, -0.6663, 0.2252], wrist: [-37, 0, -3], index: [-6, 13, 58, 36], middle: [2, 52, 63, 34], ring: [1, 68, 51, 30], pinky: [-2, 66, 47, 25], thumb: [0, -8, -8, 8, 9] },
    reload: { at: [-0.025, -0.072, -0.0369], turn: [-0.3557, -0.6118, 0.4294, 0.561], wrist: [-32, 0, 18], index: [-5, 42, 83, 49], middle: [1, 56, 87, 55], ring: [5, 50, 94, 43], pinky: [6, 37, 83, 42], thumb: [32, -11, -8, 11, 9] },
  },
  lever: {
    right: { at: [-0.002, -0.0186, 0.0773], turn: [-0.3412, 0.3815, -0.4753, 0.7156], wrist: [-26, 0, 30], index: [7, 21, 52, 25], middle: [5, 55, 69, 38], ring: [9, 59, 69, 40], pinky: [6, 58, 52, 34], thumb: [6, -36, 0, 18, 6] },
    left: { at: [-0.0411, 0.0308, -0.1927], turn: [-0.2581, -0.6609, 0.6559, -0.2575], wrist: [-36, 0, -3], index: [-1, 23, 62, 37], middle: [-2, 49, 65, 35], ring: [2, 61, 59, 29], pinky: [0, 67, 42, 22], thumb: [0, -4, -5, 10, 15] },
    reload: { at: [-0.0386, 0.0184, -0.0461], turn: [-0.277, -0.6953, 0.6454, -0.1528], wrist: [-36, 0, 2], index: [8, 20, 55, 45], middle: [6, 54, 54, 29], ring: [-6, 70, 40, 20], pinky: [-4, 66, 53, 32], thumb: [5, -15, -2, 8, 7] },
  },
  rotary: {
    right: { at: [-0.0043, -0.0192, 0.077], turn: [-0.3306, 0.3717, -0.4764, 0.725], wrist: [-27, 0, 30], index: [7, 22, 56, 24], middle: [5, 54, 70, 37], ring: [9, 59, 68, 39], pinky: [6, 58, 51, 35], thumb: [6, -35, 0, 18, 6] },
    left: { at: [-0.0301, -0.0107, -0.244], turn: [-0.1887, -0.686, 0.636, -0.2989], wrist: [-29, -1, -8], index: [-3, 14, 55, 33], middle: [-2, 46, 58, 36], ring: [-1, 54, 56, 39], pinky: [0, 65, 36, 22], thumb: [0, -2, -5, 10, 15] },
    reload: { at: [-0.0526, -0.1035, -0.0661], turn: [-0.2943, -0.6781, 0.6686, 0.0809], wrist: [-44, 0, 5], index: [-14, 68, 20, 0], middle: [1, 62, 26, 5], ring: [9, 43, 50, 0], pinky: [13, 24, 51, 29], thumb: [-1, -2, -1, 14, 16] },
  },
  minigun: {
    right: { at: [-0.0006, -0.0185, 0.0772], turn: [-0.3431, 0.3932, -0.4779, 0.7067], wrist: [-26, 0, 29], index: [8, 20, 55, 30], middle: [6, 54, 70, 42], ring: [9, 58, 69, 40], pinky: [5, 58, 53, 33], thumb: [7, -34, 3, 23, 5] },
    left: { at: [-0.041, -0.0086, -0.2686], turn: [0.2665, 0.637, -0.64, 0.337], wrist: [-33, 3, -7], index: [-6, 49, 76, 47], middle: [1, 72, 71, 42], ring: [-2, 82, 67, 29], pinky: [-2, 83, 56, 27], thumb: [0, 0, 0, 39, 31] },
    reload: { at: [-0.0784, -0.1155, -0.1061], turn: [0.3218, 0.6374, -0.7, 0.0118], wrist: [-47, -3, 8], index: [-6, 50, 51, 1], middle: [5, 53, 40, 8], ring: [7, 38, 43, 24], pinky: [7, 33, 15, 6], thumb: [-2, -8, -11, 12, 16] },
  },
  pump: {
    right: { at: [-0.0041, -0.0203, 0.0769], turn: [-0.3306, 0.3685, -0.4706, 0.7304], wrist: [-26, 0, 29], index: [7, 23, 53, 24], middle: [7, 53, 70, 39], ring: [9, 59, 68, 38], pinky: [5, 59, 51, 34], thumb: [7, -33, 0, 20, 5] },
    left: { at: [-0.0334, 0.0164, -0.2698], turn: [-0.2024, -0.6874, 0.6444, -0.267], wrist: [-31, 0, -8], index: [-4, 13, 59, 34], middle: [-2, 41, 66, 33], ring: [1, 60, 48, 19], pinky: [0, 64, 42, 24], thumb: [0, -1, -8, 10, 17] },
    reload: { at: [-0.0531, 0.0293, -0.029], turn: [0.2252, 0.4868, -0.6876, 0.4894], wrist: [-42, 0, -4], index: [-3, 64, 71, 34], middle: [2, 83, 79, 47], ring: [1, 90, 85, 45], pinky: [5, 92, 84, 43], thumb: [0, 0, 0, 39, 22] },
  },
  antimat: {
    right: { at: [-0.0028, -0.0191, 0.0766], turn: [-0.3354, 0.3754, -0.4757, 0.7213], wrist: [-26, 0, 30], index: [8, 22, 54, 26], middle: [6, 55, 69, 43], ring: [9, 60, 68, 40], pinky: [6, 59, 51, 34], thumb: [6, -35, 1, 19, 7] },
    left: { at: [-0.0369, 0.0281, -0.2131], turn: [-0.215, -0.678, 0.5538, -0.4329], wrist: [-22, -1, 1], index: [-12, 20, 57, 28], middle: [-1, 51, 53, 35], ring: [3, 52, 53, 33], pinky: [5, 57, 34, 21], thumb: [-19, -13, 6, 8, 14] },
    reload: { at: [-0.0312, -0.1013, -0.0803], turn: [-0.2653, -0.7031, 0.6594, 0.0213], wrist: [-41, 0, 1], index: [-12, 73, 22, 3], middle: [2, 64, 49, 14], ring: [8, 60, 66, 19], pinky: [1, 77, 54, 25], thumb: [0, -7, -12, 14, 17] },
  },
  precision: {
    right: { at: [-0.0047, -0.0216, 0.0767], turn: [-0.3277, 0.3652, -0.4667, 0.7358], wrist: [-26, 0, 29], index: [7, 23, 52, 24], middle: [5, 55, 68, 46], ring: [8, 59, 69, 42], pinky: [6, 59, 51, 34], thumb: [7, -32, -1, 19, 4] },
    left: { at: [-0.0443, 0.0497, -0.1935], turn: [0.3232, 0.6436, -0.6793, 0.1408], wrist: [-43, 0, 3], index: [4, 21, 65, 42], middle: [2, 55, 65, 31], ring: [-6, 71, 51, 28], pinky: [-5, 64, 59, 37], thumb: [-3, -6, -6, 11, 14] },
    reload: { at: [-0.0311, -0.0607, -0.0434], turn: [-0.4173, -0.5722, 0.4243, 0.5643], wrist: [-28, 0, 25], index: [-5, 45, 84, 40], middle: [0, 57, 82, 53], ring: [4, 48, 86, 42], pinky: [10, 42, 60, 37], thumb: [34, -2, 0, 14, 7] },
  },
  knife: {
    right: { at: [0.0161, 0.0177, 0.0626], turn: [0.4378, -0.4817, 0.5854, -0.4834], wrist: [-29, 0, 26], index: [-4, 52, 85, 55], middle: [0, 71, 88, 47], ring: [-2, 81, 87, 45], pinky: [-2, 78, 84, 44], thumb: [11, -1, -14, 23, 31] },
    left: { at: [-0.29, -0.05, 0.07], turn: [-0.4543, -0.6813, 0.0786, 0.5685], wrist: [14, 0, 20], index: [-3, 40, 52, 28], middle: [0, 50, 58, 30], ring: [1, 57, 60, 32], pinky: [4, 60, 58, 32], thumb: [4, 6, 8, 16, 22] },
  },
  karambit: {
    right: { at: [0.0105, 0.0032, 0.0686], turn: [-0.361, 0.5049, -0.5647, 0.5439], wrist: [-34, 0, 21], index: [1, 87, 87, 49], middle: [0, 81, 83, 45], ring: [-2, 88, 85, 47], pinky: [3, 82, 92, 54], thumb: [8, -2, -7, 22, 28] },
    left: { at: [-0.29, -0.05, 0.07], turn: [-0.4543, -0.6813, 0.0786, 0.5685], wrist: [14, 0, 20], index: [-3, 40, 52, 28], middle: [0, 50, 58, 30], ring: [1, 57, 60, 32], pinky: [4, 60, 58, 32], thumb: [4, 6, 8, 16, 22] },
    spin: { at: [0.132, -0.1172, 0.0689], turn: [-0.5827, 0.7007, -0.0118, 0.4114], wrist: [26, 0, 8], index: [-5, 17, 2, 2], middle: [3, 56, 29, 3], ring: [9, 64, 39, 14], pinky: [13, 52, 41, 23], thumb: [-8, -12, 0, 4, 6] },
  },
  magnum: {
    right: { at: [-0.0053, -0.0208, 0.0799], turn: [-0.3439, 0.3569, -0.4916, 0.716], wrist: [-26, 0, 32], index: [6, 24, 51, 23], middle: [4, 53, 69, 38], ring: [9, 57, 67, 42], pinky: [8, 55, 49, 33], thumb: [7, -32, 1, 16, 5] },
    left: { at: [-0.0407, 0.0096, 0.0471], turn: [0.4944, 0.5056, -0.5884, -0.3922], wrist: [-38, 10, 36], index: [-3, 50, 60, 34], middle: [3, 54, 57, 32], ring: [2, 63, 57, 33], pinky: [3, 66, 57, 34], thumb: [18, 1, -17, 6, 8] },
    reload: { at: [-0.0442, -0.095, 0.0654], turn: [-0.3179, -0.7341, 0.5919, -0.0986], wrist: [-31, 0, 7], index: [-7, 58, 26, 12], middle: [-2, 61, 51, 17], ring: [4, 67, 56, 14], pinky: [6, 80, 52, 27], thumb: [0, 0, 0, 32, 8] },
  },
  grease: {
    right: { at: [-0.0044, -0.0222, 0.0783], turn: [-0.3345, 0.3672, -0.4638, 0.7336], wrist: [-26, 0, 29], index: [6, 21, 53, 25], middle: [4, 51, 71, 42], ring: [9, 56, 69, 44], pinky: [8, 56, 51, 37], thumb: [7, -33, -2, 17, 4] },
    left: { at: [-0.0416, 0.04, -0.1738], turn: [-0.2573, -0.6677, 0.6653, -0.2129], wrist: [-37, 0, -3], index: [0, 32, 59, 41], middle: [2, 52, 75, 33], ring: [-2, 67, 66, 31], pinky: [1, 73, 53, 27], thumb: [0, -2, -16, 9, 13] },
    reload: { at: [-0.0317, -0.0714, -0.0332], turn: [-0.3551, -0.6589, 0.4175, 0.5152], wrist: [-29, 0, 15], index: [-5, 40, 75, 47], middle: [2, 55, 85, 49], ring: [5, 55, 90, 42], pinky: [5, 51, 81, 46], thumb: [27, -12, -9, 2, -3] },
  },
  sawnoff: {
    right: { at: [-0.0039, -0.019, 0.0794], turn: [-0.3541, 0.3661, -0.4921, 0.706], wrist: [-26, 0, 32], index: [6, 29, 34, 10], middle: [6, 54, 70, 47], ring: [9, 58, 70, 43], pinky: [6, 57, 53, 35], thumb: [8, -34, 1, 17, 5] },
    left: { at: [-0.0391, 0.0015, 0.0442], turn: [0.466, 0.5387, -0.5937, -0.3744], wrist: [-36, 0, 36], index: [-5, 40, 57, 35], middle: [-1, 60, 56, 33], ring: [4, 61, 61, 32], pinky: [1, 59, 53, 29], thumb: [16, 8, -18, 11, 7] },
    reload: { at: [-0.0445, 0.0398, 0.0044], turn: [-0.4372, -0.4622, 0.2332, 0.7354], wrist: [-14, 0, 25], index: [-3, 53, 46, 41], middle: [-2, 43, 45, 30], ring: [1, 31, 58, 31], pinky: [0, 23, 50, 34], thumb: [0, 0, 0, 47, 27] },
  },
  support: {
    right: { at: [-0.0051, -0.0193, 0.0764], turn: [-0.3268, 0.3662, -0.4803, 0.7269], wrist: [-27, 0, 30], index: [7, 24, 55, 25], middle: [6, 54, 70, 39], ring: [9, 60, 67, 37], pinky: [5, 59, 50, 33], thumb: [6, -35, 1, 19, 6] },
    left: { at: [-0.0404, 0.0356, -0.2005], turn: [0.2858, 0.6465, -0.6764, 0.207], wrist: [-40, 0, -1], index: [1, 31, 50, 35], middle: [0, 60, 43, 24], ring: [-1, 68, 37, 19], pinky: [-3, 65, 51, 25], thumb: [-2, -4, -3, 8, 11] },
    reload: { at: [-0.0302, -0.0682, -0.0503], turn: [-0.3831, -0.6045, 0.4153, 0.5616], wrist: [-29, 0, 21], index: [-5, 45, 83, 44], middle: [1, 57, 83, 42], ring: [6, 54, 88, 41], pinky: [6, 46, 75, 37], thumb: [33, -6, -8, 2, 3] },
  },
  silent: {
    right: { at: [-0.0048, -0.0195, 0.077], turn: [-0.3282, 0.3714, -0.4768, 0.726], wrist: [-27, 0, 30], index: [9, 22, 56, 25], middle: [6, 54, 70, 38], ring: [9, 59, 68, 38], pinky: [6, 58, 51, 35], thumb: [6, -34, -1, 18, 6] },
    left: { at: [-0.0403, 0.0228, -0.1596], turn: [-0.2656, -0.6721, 0.6603, -0.2044], wrist: [-37, 0, -2], index: [-3, 25, 45, 21], middle: [2, 45, 57, 32], ring: [1, 58, 48, 27], pinky: [-2, 61, 39, 18], thumb: [0, -3, -5, 9, 12] },
    reload: { at: [-0.0281, -0.0726, -0.0352], turn: [-0.4501, -0.5539, 0.4246, 0.557], wrist: [-26, 0, 29], index: [-3, 58, 101, 30], middle: [2, 69, 90, 44], ring: [7, 58, 98, 32], pinky: [7, 47, 83, 47], thumb: [39, -3, -1, -2, 3] },
  },
  machete: {
    right: { at: [0.0166, 0.0173, 0.0625], turn: [-0.5159, 0.4297, -0.5445, 0.5027], wrist: [-22, 0, 34], index: [1, 68, 102, 46], middle: [3, 84, 94, 43], ring: [-1, 90, 87, 35], pinky: [-2, 91, 74, 33], thumb: [24, 0, -8, 36, 18] },
    left: { at: [-0.29, -0.05, 0.07], turn: [-0.4543, -0.6813, 0.0786, 0.5685], wrist: [14, 0, 20], index: [-3, 40, 52, 28], middle: [0, 50, 58, 30], ring: [1, 57, 60, 32], pinky: [4, 60, 58, 32], thumb: [4, 6, 8, 16, 22] },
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
export const SHIELD_POSE: HandPose = { at: [-0.0575, -0.0153, 0.0394], turn: [-0.5507, -0.6771, 0.2939, 0.3897], wrist: [16, -1, 24], index: [-1, 85, 96, 49], middle: [4, 81, 80, 39], ring: [5, 89, 90, 46], pinky: [2, 78, 66, 37], thumb: [10, 3, -2, 50, 47] };
// </shield>
/** Distância que a argola anda até sair. */
const PIN_PULL = 0.07;

const FINGERS: readonly FingerName[] = ['index', 'middle', 'ring', 'pinky'];
const D = MathUtils.DEG2RAD;
const Z = new Vector3(0, 0, 1);
/** Punho 0-2, dedos 3-18, polegar 19-23. */
const SIZE = 24;
const THUMB = 19;
/** Torção da base do polegar, em graus, a partir da qual a luva dobra sobre a costura. */
const THUMB_TWIST = 16;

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
  /** Alivia a base do polegar quando a pose torce demais, na mesma direção. */
  easeThumb(): void {
    const b = this.bend, k = THUMB_TWIST / Math.max(THUMB_TWIST, b[THUMB]!);
    for (let i = 0; i < 3; i++) b[THUMB + i]! *= k;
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
/** Mão livre erguida diante do corpo. */
const GUARD = new Fit().set(HAND_POSES.knife.left);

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
    if (p.reload) this.grip.reload.set(p.reload).easeThumb();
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
    l.at.z += f.pump;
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
      const { pull, open, free } = f.grenade, away = MathUtils.smoothstep(pull, 0.45, 1);
      this.pin.set(-PIN_PULL * MathUtils.smoothstep(pull, 0, 0.45), 0, 0);
      l.at.add(this.pin); l.at.x -= away * 0.22; l.at.y -= away * 0.3; l.at.z += away * 0.06;
      this.pin.x -= away * 0.22; this.pin.y -= away * 0.3; this.pin.z += away * 0.06;
      if (free) { l.copy(GUARD); l.at.add(free); }
      for (let i = 0; i < 4; i++) r.curl(i, open * -40, open * -44, open * -18);
      r.bend[THUMB + 1]! -= open * 18; r.bend[THUMB + 3]! -= open * 10;
    }
    if (f.body && f.rig && !f.shield && (!f.grenade || f.grenade.free)) {
      m.copy(f.rig).invert().multiply(f.body).multiply(held.compose(l.at, l.turn, one)).decompose(l.at, l.turn, v);
    }
    this.right.apply(); this.left.apply();
  }
}
