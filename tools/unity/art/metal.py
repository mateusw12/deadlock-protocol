"""Acabamento das armas sobre os mapas gravados no GLB: riscos, digitais, lascas nas quinas e aspereza de foto, projetados pela posição da peça.
O GLB traz cor chapada, contorno claro em toda quina e brilho só com manchas; daqui saem cor, normal e máscara em resolução cheia.
Fotos em tons de cinza do ambientCG (CC0), em tools/unity/art/metal/. Usado por weapons.py nas armas de FINISH."""
import os
import numpy as np
from PIL import Image
from scipy.ndimage import distance_transform_edt, gaussian_filter, median_filter

HERE = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'metal')
# foto: centímetros por repetição
SPAN = {'Scratches003': 15, 'Scratches005': 11, 'SurfaceImperfections013': 13, 'Fingerprints002': 24, 'PaintedMetal002': 17}
lin = lambda a: np.where(a <= .04045, a / 12.92, ((a + .055) / 1.055) ** 2.4)
srgb = lambda a: np.where(a <= .0031308, a * 12.92, 1.055 * np.maximum(a, 0) ** (1 / 2.4) - .055)
ramp = lambda v, a, b: (lambda t: t * t * (3 - 2 * t))(np.clip((v - a) / (b - a), 0, 1))
mix = lambda k, a, b: a + (b - a) * (k[:, None] if a.ndim == 2 and k.ndim == 1 else k)


def spread(parts, side):
    """Posição (cm) e eixo da face em cada ponto da textura, e quantos pontos cabem num centímetro."""
    pos = np.zeros((side, side, 3), np.float32); axis = np.full((side, side), -1, np.int8); au = a3 = 0.
    for p in parts:
        P = p.pos * 100; U = p.uv * side
        for t in p.idx:
            q, u = P[t], U[t]; e1, e2 = u[1] - u[0], u[2] - u[0]; det = e1[0] * e2[1] - e1[1] * e2[0]
            if abs(det) < 1e-6: continue
            n = np.cross(q[1] - q[0], q[2] - q[0]); au += abs(det); a3 += np.linalg.norm(n)
            x0, y0 = np.maximum(np.floor(u.min(0)).astype(int) - 1, 0); x1, y1 = np.minimum(np.ceil(u.max(0)).astype(int) + 1, side)
            X, Y = np.meshgrid(np.arange(x0, x1) + .5 - u[0, 0], np.arange(y0, y1) + .5 - u[0, 1])
            b = (X * e2[1] - Y * e2[0]) / det; c = (Y * e1[0] - X * e1[1]) / det; k = (b > -.04) & (c > -.04) & (b + c < 1.04)
            if not k.any(): continue
            pos[y0:y1, x0:x1][k] = q[0] + b[k][:, None] * (q[1] - q[0]) + c[k][:, None] * (q[2] - q[0]); axis[y0:y1, x0:x1][k] = np.abs(n).argmax()
    return pos, axis.astype(np.int16), (au / a3) ** .5


def photo(name, pos, axis, dense, turn=0):
    """A foto na posição de cada ponto; o lado comprido dela acompanha o cano."""
    span = SPAN[name]; n = min(1024, max(64, int(span * dense))); im = np.asarray(Image.open(f'{HERE}/{name}.jpg').resize((n, n), Image.LANCZOS), np.float32) / 255
    a = np.where(axis == 2, pos[:, 1], pos[:, 2]); b = np.where(axis == 1, pos[:, 0], np.where(axis == 0, pos[:, 1], pos[:, 0]))
    if turn: a, b = a * .8 - b * .6 + 3.1, a * .6 + b * .8 + 7.7
    u, v = a / span * n + axis * 131, b / span * n + axis * 57; i, j = np.floor(u).astype(int), np.floor(v).astype(int); f, g = (u - i).astype(np.float32), (v - j).astype(np.float32)
    s = lambda y, x: im[y % n, x % n]
    return (s(j, i) * (1 - f) + s(j, i + 1) * f) * (1 - g) + (s(j + 1, i) * (1 - f) + s(j + 1, i + 1) * f) * g


def finish(parts, color, normal, orm):
    """Imagens RGB gravadas -> (cor, normal, máscara do shader), todas do tamanho da cor."""
    side = color.size[0]; pos, axis, dense = spread(parts, side); ok = axis >= 0; P, A = pos[ok], axis[ok]; del pos, axis
    C = lin(np.asarray(color, np.float32) / 255); lum = C @ np.array([.2126, .7152, .0722], np.float32); O = np.asarray(orm.resize((side, side)), np.float32) / 255
    # Cor de base da peça: o meio da vizinhança, sem o contorno claro gravado nas quinas.
    near = distance_transform_edt(~ok, return_distances=False, return_indices=True); k4 = lambda a: a[near[0], near[1]][::4, ::4]
    up = lambda a: np.asarray(Image.fromarray(a.astype(np.float32)).resize((side, side), Image.BILINEAR))[ok]
    base = np.stack([up(gaussian_filter(median_filter(k4(C[..., i]), 15), 1)) for i in range(3)], -1); rough0 = up(gaussian_filter(k4(O[..., 1]), 5))
    c, L, ao, r, m = C[ok], lum[ok], O[..., 0][ok], O[..., 1][ok], O[..., 2][ok]; del C, lum, O
    Lb = base @ np.array([.2126, .7152, .0722], np.float32); g = {n: photo(n, P, A, dense) for n in SPAN}; far = photo('Scratches003', P, A, dense, 1); rng = np.random.default_rng(7)
    fine = gaussian_filter(rng.standard_normal((side, side)).astype(np.float32), .8)[ok]; fine /= fine.std()
    sc = np.maximum(ramp(g['Scratches003'], .10, .42), .7 * ramp(far, .14, .5)); line = g['Scratches005']; line = (line - line.mean()) / line.std(); chip = ramp(g['SurfaceImperfections013'], .16, .5)
    oil = g['Fingerprints002']; oil = np.clip((oil - oil.mean()) / oil.std(), -2, 2.5); mott = g['PaintedMetal002']; mott = np.clip((mott - mott.mean()) / mott.std(), -2.5, 2.5)
    metal = ramp(m, .45, .75); dark = 1 - ramp(Lb, .10, .20); lit = ramp(L / np.maximum(Lb, 1e-3), 1.35, 2.2) * ramp(L, .06, .14)
    # Pintura e gravação claras sobre peça sem metal não são desgaste.
    print_ = lit * (1 - metal) * (m < .3); worn = lit * (1 - print_)
    # Metal escuro: quase preto e neutro. Claro: aço menos branco, com o esmeril ao longo do cano.
    grey = Lb[:, None] * np.array([1.0, 1.0, 1.03], np.float32); steel = mix(np.full_like(Lb, .88), base, grey)
    steel = steel * (np.where(dark > .5, .60, .66) * (1 + .09 * mott + .035 * fine + .05 * line * (1 - dark)))[:, None]
    other = base * (.86 * (1 + .10 * mott + .04 * fine))[:, None]; out = mix(metal, other, steel)
    # Quina: lascas onde a foto e a textura miúda deixam, em vez do contorno inteiro.
    bite = worn * ramp(chip + .22 * mott + .12 * fine + .55 * worn, .42, .86); rub = worn * .28 * (1 - bite); thin = sc * ramp(mott, -.6, .8)
    bare = np.array([.31, .305, .295], np.float32); out = mix(np.clip(bite * .85 + rub, 0, 1) * (.35 + .65 * metal), out, np.broadcast_to(bare, out.shape)); out = mix(thin * np.where(metal > .5, .34, .16), out, np.broadcast_to(bare * .8, out.shape)); out = mix(print_ * .8, out, c)
    # Graxa e pó nos cantos, e a sombra de contato na própria cor.
    pit = ramp(1 - ao + .06 * mott, .28, .85); out = mix(pit * .5, out, np.broadcast_to(np.array([.020, .018, .015], np.float32), out.shape)); out = out * (.72 + .28 * ao)[:, None]
    r = .35 * r + .65 * rough0; r = r + np.where(metal > .5, .07, .10) + .040 * mott - .062 * oil * (.4 + .6 * metal) + .022 * fine + .03 * line * (1 - dark) - .20 * bite - .17 * thin * metal + .10 * thin * (1 - metal) + .22 * pit
    r = np.clip(r, .2, .96); m = np.clip(np.maximum(m, bite * .9 * (m > .2)) - .5 * pit * metal, 0, 1)
    # Relevo miúdo: a altura vira inclinação na própria textura e soma à normal gravada.
    H = np.zeros((side, side), np.float32); H[ok] = -.55 * thin - .8 * bite + .10 * fine + .12 * mott + .10 * line * (1 - dark) * metal; H = H[near[0], near[1]]
    NM = np.asarray(normal.resize((side, side)), np.float32) / 127.5 - 1; gy, gx = np.gradient(H); NM[..., 0] -= .55 * gx; NM[..., 1] += .55 * gy; NM /= np.linalg.norm(NM, axis=-1, keepdims=True)
    full = lambda a, n: (lambda T: (T.__setitem__(ok, a), T[near[0], near[1]])[1])(np.zeros((side, side, n), np.float32)); im = lambda a: Image.fromarray(np.clip(a * 255 + .5, 0, 255).astype(np.uint8))
    return im(srgb(full(out, 3))), im(NM[near[0], near[1]] * .5 + .5), im(full(np.stack([m, ao, np.full_like(m, .5), 1 - r], -1), 4))
