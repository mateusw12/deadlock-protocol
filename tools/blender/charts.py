"""Trata cada face do atlas de luz isolada das vizinhas: texels enterrados em paredes, bordas e peças finas."""
import numpy as np

PAD = 2           # igual a PAD em src/levels/lightmap.ts
THIN, WIDE = 10, 16  # até THIN texels a face usa filtro próprio; a partir de WIDE, só o OIDN


def _kernel(n, sigma):
    d = np.arange(n)[:, None]-np.arange(n)[None]
    return np.exp(-d*d/(2*sigma*sigma)).astype(np.float32)


def _smooth(c, v, sigma):
    """Gaussiana normalizada só com os texels válidos."""
    ky, kx = _kernel(c.shape[0], sigma), _kernel(c.shape[1], sigma); w = v.astype(np.float32)
    den = ky@w@kx.T
    num = np.stack([ky@(c[..., k]*w)@kx.T for k in range(3)], 2)
    return num/np.maximum(den, 1e-6)[..., None], den > 1e-3


def _fill(c, v):
    if v.all() or not v.any(): return c
    c = c.copy(); todo = ~v
    for sigma in (2, 8):
        f, ok = _smooth(c, v, sigma); m = todo & ok; c[m] = f[m]; todo &= ~ok
    c[todo] = c[v].mean(0)
    return c


def _put(img, r, c):
    x, y, w, h = r
    img[y:y+h, x:x+w] = np.pad(c, ((PAD, PAD), (PAD, PAD), (0, 0)), mode='edge')


def _inner(a, r):
    x, y, w, h = r
    return a[y+PAD:y+h-PAD, x+PAD:x+w-PAD]


def repair(raw, valid, rects, sigma):
    out, mask = np.zeros_like(raw), np.zeros(valid.shape, bool)
    for r in rects:
        v = _inner(valid, r); c = _inner(raw, r)
        if sigma and v.any():
            # Pontos muito acima da vizinhança são ruído do traçado, não luz.
            top = _smooth(c, v, 7)[0].sum(2)*2.5+1e-4; s = c.sum(2); c = c*np.minimum(1, top/np.maximum(s, 1e-6))[..., None]
            c = _smooth(c, v, sigma)[0]
        _put(out, r, _fill(c, v)); _inner(mask, r)[:] = v.any()
    return out, mask


def restore(img, raw, valid, rects):
    for r in rects:
        c = _inner(img, r).copy(); v = _inner(valid, r); n = min(c.shape[:2])
        if n < WIDE and v.any():
            own = _fill(_smooth(_inner(raw, r), v, 3)[0], v); k = np.clip((n-THIN)/(WIDE-THIN), 0, 1); c = own*(1-k)+c*k
        _put(img, r, c)
