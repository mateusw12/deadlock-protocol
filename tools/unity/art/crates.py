"""Jogo de madeiras do caixote grande: 7 faces de 1,2 m e 8 ripas num atlas de 4 x 2 células (MeshKit.Crate lê esta ordem).
Fotos CC0 do Poly Haven. Uso: chamado por surfaces.py."""
import numpy as np
from PIL import Image
import ph

CELL, SIDE = 1024, 1.2
# foto, metros da foto, canto do recorte (0 a 1), saturação, ganho por canal
FACES = [
    ('brown_planks_03', 1.0, (0, 0), .9, (1.05, 1.0, .94)), ('weathered_brown_planks', 1.8, (.05, .3), .75, (1.0, 1.0, .98)), ('wood_planks', 1.5, (.1, .1), .7, (1.12, 1.1, 1.08)), ('old_planks_02', 2.0, (.2, .4), 1, (1.12, 1.06, .98)),
    ('green_rough_planks', 1.5, (0, .15), .55, (1.0, .86, .7)), ('brown_planks_09', 1.0, (0, 0), .85, (.92, .92, .92)), ('wood_planks_dirt', 2.0, (.3, .1), .7, (1.0, 1.0, 1.0)),
]
# foto, metros, deitada, meio da tábua e altura dela na foto (0 a 1), saturação, ganho
STRIPS = [
    ('brown_planks_03', 1.0, True, .275, .085, .9, (1.0, .96, .9)), ('weathered_brown_planks', 1.8, False, .62, .065, .75, (.95, .95, .93)), ('wood_planks', 1.5, False, .305, .1, .7, (1.05, 1.03, 1.0)), ('old_planks_02', 2.0, True, .53, .11, 1, (1.05, 1.0, .92)),
    ('green_rough_planks', 1.5, False, .65, .15, .55, (.95, .82, .66)), ('brown_planks_09', 1.0, False, .69, .1, .85, (.85, .85, .85)), ('wood_planks_dirt', 2.0, True, .33, .11, .7, (.95, .95, .95)), ('rough_wood', 1.0, True, .8, .15, .8, (1.0, .97, .92)),
]


def load(slug, turn=False):
    """Cor, normal e arm de 0 a 1. `turn`: tábua em pé fica deitada."""
    t = ph.tex(slug, '2k'); c, n, a = (np.asarray(Image.open(t[k]).convert('RGB')).astype(np.float32) / 255 for k in ('c', 'n', 'arm'))
    if turn: c, n, a = (np.rot90(x, -1).copy() for x in (c, n, a)); n = np.stack([n[..., 1], 1 - n[..., 0], n[..., 2]], -1)
    return c, n, a


def cut(im, x0, y0, wx, wy, w, h):
    """Recorte que dá a volta na foto, em frações dela."""
    H, W = im.shape[:2]; ys, xs = (np.arange(int(H * wy)) + int(H * y0)) % H, (np.arange(int(W * wx)) + int(W * x0)) % W
    return np.asarray(Image.fromarray((im[np.ix_(ys, xs)] * 255).astype(np.uint8)).resize((w, h), Image.LANCZOS)).astype(np.float32) / 255


def dye(c, sat, gain):
    l = (c @ np.array([.299, .587, .114], np.float32))[..., None]; return np.clip((l + (c - l) * sat) * np.array(gain, np.float32), 0, 1)


def build(out):
    names = [f'crate_set_{k}' for k in ('c.jpg', 'n.jpg', 'm.png')]
    if all((out / n).exists() for n in names): return names
    C, N, A = (np.zeros((CELL * 2, CELL * 4, 3), np.float32) for _ in range(3))
    for i, (slug, m, (x, y), sat, gain) in enumerate(FACES):
        k = min(1, SIDE / m); r, q = i // 4 * CELL, i % 4 * CELL; s = np.s_[r:r + CELL, q:q + CELL]; c, n, a = (cut(t, x, y, k, k, CELL, CELL) for t in load(slug)); C[s], N[s], A[s] = dye(c, sat, gain), n, a
        # Umidade que sobe do chão e poeira nos cantos, só um tom.
        e = np.linspace(0, 1, CELL)[:, None, None]; C[s] *= 1 - .22 * e ** 6
    h = CELL // 8
    for i, (slug, m, turn, mid, high, sat, gain) in enumerate(STRIPS):
        s = np.s_[CELL + i * h:CELL + (i + 1) * h, CELL * 3:]; c, n, a = (cut(t, .1, mid - high / 2, min(1, SIDE / m), high, CELL, h) for t in load(slug, turn)); C[s], N[s], A[s] = dye(c, sat, gain), n, a
        # Quina gasta: a borda da ripa clareia um pouco.
        e = np.abs(np.linspace(-1, 1, h))[:, None, None]; C[s] = np.clip(C[s] * (1 + .25 * e ** 8), 0, 1)
    def im(a): return Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8))
    im(C).save(out / names[0], quality=94, subsampling=0); im(N).save(out / names[1], quality=94, subsampling=0)
    M = np.stack([np.zeros_like(A[..., 0]), A[..., 0], np.zeros_like(A[..., 0]), 1 - A[..., 1]], -1); im(M).resize((CELL * 2, CELL), Image.LANCZOS).save(out / names[2]); return names
