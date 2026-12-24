"""Chama de cano, 4 x 4 quadros de 256: R vista de lado (cano à esquerda), G vista de frente. Linhas: pistola, fuzil, espingarda, freio de boca. Arte própria."""
import pathlib
import numpy as np
import scipy.ndimage as nd
from PIL import Image
OUT = pathlib.Path(__file__).resolve().parents[3] / 'deadlock/Assets/Deadlock/Render/Textures/Fx'
N = 256; rng = np.random.default_rng(23)
Y, X = np.mgrid[0:N, 0:N]; X = (X + .5) / N; Y = 1 - (Y + .5) / N * 2


def fbm(sx, sy, oct=5):
    v = np.zeros((N, N)); a = 1; t = 0
    for o in range(oct):
        g = rng.random((int(sy * 2 ** o) + 3, int(sx * 2 ** o) + 3)); z = nd.zoom(g, (N / (g.shape[0] - 2), N / (g.shape[1] - 2)), order=3)[:N, :N]
        v += z * a; t += a; a *= .55
    v /= t; return np.clip((v - .5) * 2.2 + .5, 0, 1)


def tongue(ox, oy, ang, length, width, sharp=.75):
    """Língua que nasce em (ox, oy), abre e termina rasgada."""
    c, s = np.cos(ang), np.sin(ang); px, py = X - ox, Y * .5 - oy
    u = (px * c + py * s) / length; v = -px * s + py * c
    f, g = fbm(5, 9), fbm(9, 22)
    v = v + (f - .5) * width * 1.5 * np.clip(u, 0, 1); uu = u + (g - .5) * .55 * np.clip(u, 0, 1) + (f - .5) * .2 * np.clip(u, 0, 1)
    w = width * np.clip(uu * 6, 0, 1) ** .5 * (.35 + .65 * np.sin(np.clip(uu, 0, 1) * np.pi * .8 + .35)) * np.clip(1 - uu, 0, 1) ** sharp + 1e-4
    k = np.clip(1 - (np.abs(v) / w) ** 1.6, 0, 1) * (u > 0)
    return k * (1.15 - .75 * np.clip(uu, 0, 1)) * (.55 + .75 * g)


def star(arms, turn, reach, core):
    x, y = X * 2 - 1, Y; r = np.hypot(x, y); a = np.arctan2(y, x); f, g = fbm(6, 6), fbm(16, 16)
    v = np.zeros((N, N))
    for k in range(arms):
        t = turn + 2 * np.pi * k / arms + (rng.random() - .5) * .35; m = reach * (.7 + .5 * rng.random()); d = np.angle(np.exp(1j * (a - t + (f - .5) * .7)))
        v = np.maximum(v, np.clip(1 - np.abs(d) / (.34 * np.clip(1.25 - r / m, .05, 1)), 0, 1) ** .8 * np.clip(1 - r / m + (g - .5) * .35, 0, 1) * 1.1)
    # Coroa rasgada: raios finos de comprimento irregular em volta do miolo.
    ray = nd.gaussian_filter1d(rng.random(180), 1.3, mode='wrap'); ray = (ray - ray.min()) / np.ptp(ray); q = np.interp((a + np.pi) / 6.28319 * 180, np.arange(181), np.append(ray, ray[0]))
    v = np.maximum(v, np.clip(1 - r / (core * (1 + 1.5 * q)), 0, 1) ** 1.3 * (.6 + .6 * g))
    return np.maximum(v, np.exp(-(r / (core * .55)) ** 2) * 1.2)


kinds = [(.62, .085, 0, 5, .55, .26), (.80, .075, .5, 3, .80, .22), (.86, .15, 0, 7, .72, .34), (.55, .08, .9, 4, .92, .24)]
A = np.zeros((1024, 1024, 3))
for row, (L, W, side, arms, reach, core) in enumerate(kinds):
    for col in range(4):
        k = .85 + .3 * rng.random(); s = tongue(.02, 0, (rng.random() - .5) * .06, L * k, W)
        s = np.maximum(s, tongue(.02, 0, (rng.random() - .5) * .5, L * k * .5, W * .7) * .8)
        if side:
            for d in (1, -1): s = np.maximum(s, tongue(.03, 0, d * (1.0 + .2 * rng.random()), .42 * side * (.8 + .4 * rng.random()), .055))
        s = np.maximum(s, 1.2 * np.exp(-(((X - .05) / .05) ** 2 + (Y * .5 / .035) ** 2)))
        f = star(arms, np.pi / 2 if arms == 3 else np.pi / 4, reach, core)
        e = np.clip((1 - np.abs(Y)) * 10, 0, 1) * np.clip((1 - X) * 12, 0, 1); e2 = e * np.clip(X * 12, 0, 1)
        y0, x0 = row * N, col * N
        A[y0:y0 + N, x0:x0 + N, 0] = nd.gaussian_filter(s, .7) * e; A[y0:y0 + N, x0:x0 + N, 1] = nd.gaussian_filter(f, .7) * e2
Image.fromarray((np.clip(A, 0, 1) * 255 + .5).astype(np.uint8), 'RGB').save(OUT / 'muzzle.png'); print('ok')
