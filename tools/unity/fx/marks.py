"""Marcas (furos, riscos, queimado, sangue), ruídos e normal da água. Só contas: python tools/unity/fx/marks.py
marks_a: cor e alfa. marks_b: normal XY, lisura, calor. Folha de 2048: metade de cima, 2 queimados de 1024; metade de baixo, 8 x 4 células de 256."""
import pathlib, numpy as np
from PIL import Image
from scipy import ndimage as nd
OUT = pathlib.Path(__file__).resolve().parents[3] / 'deadlock/Assets/Deadlock/Render/Textures/Fx'
rng = np.random.default_rng(12)
sm = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))


def fbm(n, cells, oct=5, gain=0.5, wrap=False):
    out, amp, tot = np.zeros((n, n)), 1.0, 0
    for o in range(oct):
        c = cells * 2 ** o
        if c > n: break
        g = rng.random((c, c)); u = np.arange(n) * c / n
        if not wrap: u = u * (c - 1) / c
        i = u.astype(int); f = u - i; f = f * f * (3 - 2 * f); j = (i + 1) % c
        a = g[np.ix_(i, i)] * (1 - f)[None] + g[np.ix_(i, j)] * f[None]; b = g[np.ix_(j, i)] * (1 - f)[None] + g[np.ix_(j, j)] * f[None]
        out += amp * (a * (1 - f)[:, None] + b * f[:, None]); tot += amp; amp *= gain
    return out / tot


def polar(n):
    y, x = np.mgrid[0:n, 0:n]; x = (x + .5) / n * 2 - 1; y = 1 - (y + .5) / n * 2
    return x, y, np.hypot(x, y), np.arctan2(y, x)


def ring(a, k, amp, seed=None):
    """Raio que varia com o ângulo, sem emenda."""
    v = 0
    for i in range(1, k + 1): v = v + np.sin(a * i + rng.random() * 6.28) * rng.random() / i ** 0.7
    return 1 + amp * v / 1.6


def cracks(n, count, r0, r1, width, wob=0.25, branch=0.5):
    """Trincas que saem do centro, andando em zigue-zague."""
    from PIL import ImageDraw
    k = 3; im = Image.new('L', (n * k, n * k)); d = ImageDraw.Draw(im); c = n * k / 2
    def walk(x, y, a, L, w):
        while L > 0 and w > 0.35:
            s = rng.uniform(.02, .06); nx, ny = x + np.cos(a) * s, y + np.sin(a) * s
            d.line([(c + x * c, c - y * c), (c + nx * c, c - ny * c)], fill=255, width=max(1, int(round(w * k))))
            x, y, L = nx, ny, L - s; a += rng.normal(0, wob); w *= 0.93
            if rng.random() < branch * 0.12: walk(x, y, a + rng.choice([-1, 1]) * rng.uniform(.4, 1), L * .5, w * .7)
    base = rng.random() * 6.28
    for i in range(count):
        a = base + i / count * 6.28 + rng.normal(0, .25); walk(np.cos(a) * r0, np.sin(a) * r0, a, rng.uniform(.4, 1) * (r1 - r0), width)
    return np.asarray(im.resize((n, n), Image.LANCZOS), float) / 255


def pack(col, al, h, smooth, heat=None, k=6.0):
    n = al.shape[0]; gy, gx = np.gradient(h * n / 256)
    nx, ny = -gx * k, gy * k; l = np.sqrt(nx * nx + ny * ny + 1)
    A = np.dstack([np.clip(col, 0, 1), np.clip(al, 0, 1)])
    B = np.dstack([nx / l * .5 + .5, ny / l * .5 + .5, np.clip(smooth, 0, 1) * np.ones_like(al), np.zeros_like(al) if heat is None else np.clip(heat, 0, 1)])
    return A, B


C3 = lambda *c: np.array(c, float)[None, None]


def concrete(n):
    x, y, r, a = polar(n); f, g = fbm(n, 6), fbm(n, 24, 4)
    R = ring(a, 9, .42) * rng.uniform(.30, .40); q = r / R + (f - .5) * .55 + (g - .5) * .25
    pit = 1 - sm(.0, 1.0, q); hole = 1 - sm(.20, .34, r / R * 1.05 + (g - .5) * .2)
    facet = np.round((f * 5 + g * 1.5)) / 6
    h = -pit * .55 * (1 + .5 * facet) - hole * .8 + sm(1.35, 1.0, q) * sm(.8, 1.0, q) * .06
    cr = cracks(n, rng.integers(4, 7), R * .5 if np.isscalar(R) else .18, .85, 2.0)
    dust = np.exp(-np.clip(r - .22, 0, 9) * 5.0) * (.35 + .8 * f)
    al = np.maximum.reduce([sm(1.12, .95, q), cr * .75 * sm(.95, .3, r), dust * .42 * sm(1, .7, r)])
    raw = C3(.62, .60, .57) * (.72 + .5 * g)[..., None] * (.8 + .4 * facet)[..., None]
    col = np.where((q < 1.05)[..., None], raw, C3(.60, .58, .55)); col = col * (1 - .93 * hole)[..., None] * (1 - .35 * sm(.8, .2, q) * (1 - hole))[..., None]
    col = col * (1 - .85 * (cr * (q > .9)))[..., None]
    return pack(col, al, h - cr * .12, .12)


def metal(n):
    x, y, r, a = polar(n); f, g = fbm(n, 8), fbm(n, 32, 3)
    R = rng.uniform(.19, .24) * ring(a, 5, .13); q = r / R
    hole = 1 - sm(.80, .98, q); lip = np.exp(-((q - 1.22) / .24) ** 2); tears = np.clip(np.sin(a * rng.integers(5, 8) + f * 4), 0, 1) ** 3 * np.exp(-((q - 1.45) / .35) ** 2)
    chip = sm(2.55 * 1.0, 1.9, q * (1 + (f - .5) * 1.3) * (1 - .12 * tears))
    h = lip * .35 + tears * .2 - hole * 1.1 - .20 * sm(3.4, 1.2, q)
    scr = np.clip(np.sin(a * 60 + g * 9) * .5 + .5, 0, 1) * np.exp(-np.clip(q - 1.2, 0, 9) * 1.2)
    al = np.maximum.reduce([hole, chip * .95, sm(4.0, 1.5, q) * .30 * (.5 + f)])
    steel = C3(.47, .46, .45) * (.75 + .5 * g + .35 * scr)[..., None]; soot = sm(1.9, 1.0, q) * .35 + sm(4.5, 1.5, q) * .15
    burnt = C3(.20, .17, .22) * sm(1.7, 1.15, q)[..., None]
    col = np.where((chip > .5)[..., None], steel * (1 - soot)[..., None] + burnt * .25, C3(.10, .095, .09)); col = col * (1 - .97 * hole)[..., None]
    return pack(col, al, h, .15 + .55 * chip * (1 - hole), np.clip(np.exp(-((q - 1.02) / .16) ** 2), 0, 1) * .9)


def wood(n):
    x, y, r, a = polar(n); f, g = fbm(n, 7), fbm(n, 28, 3)
    grain = nd.zoom(rng.random((n, 9)), (1, n / 9), order=1)[:, :n]; grain = nd.gaussian_filter1d(grain, .8, axis=0)
    side = (f[0, 0] - .5) * 1.2; ell = np.hypot((x - side) * .42, y * 1.15); R = rng.uniform(.17, .21); spl = nd.gaussian_filter1d(rng.random((n, n)), 1.1, axis=0)[:, :1] * np.ones((1, n))
    spl = (spl - .5) * 5; q = ell / R + (f - .5) * .6 + spl * .32 * sm(.1, .5, np.abs(x)); hole = 1 - sm(.62, .8, r / R + (g - .5) * .3)
    torn = sm(1.15, .85, q); h = -torn * .35 * (.6 + grain) - hole * .9 + sm(1.6, 1.1, q) * sm(.8, 1.1, q) * .16 * (.5 + grain)
    al = np.maximum(torn, sm(2.0, 1.0, q) * .35)
    raw = C3(.42, .30, .18) * (.62 + .62 * grain)[..., None] * (.8 + .4 * g)[..., None]
    col = np.where((torn > .3)[..., None], raw, C3(.16, .11, .07)); col = col * (1 - .95 * hole)[..., None] * (1 - .4 * sm(1.3, .7, r / R))[..., None]
    return pack(col, al, h, .12, k=7)


def dirt(n):
    x, y, r, a = polar(n); f, g = fbm(n, 6), fbm(n, 30, 4)
    R = rng.uniform(.36, .44) * ring(a, 7, .25); q = r / R + (f - .5) * .5
    pit = 1 - sm(0, 1, q); clods = sm(.60, .72, g) * sm(2.1, 1.0, q)
    h = -pit * .7 + np.exp(-((q - 1.15) / .28) ** 2) * .3 + clods * .22
    al = np.maximum(sm(1.35, .85, q) * .92, clods * .85)
    col = C3(.15, .11, .075) * (.55 + .7 * g + .5 * clods)[..., None] * (1 - .55 * pit)[..., None]
    return pack(col, al, h, .10)


def glass(n):
    x, y, r, a = polar(n); g = fbm(n, 32, 3)
    rad = cracks(n, rng.integers(11, 16), .05, .98, 2.2, .10, .35)
    conc = np.zeros((n, n)); seg = rng.random(24)
    for R in (.15, .26, .41, .60):
        w = R * (1 + .06 * np.sin(a * 7 + R * 30) + .05 * np.sin(a * 13)); on = seg[((a + np.pi) / 6.2832 * 23.99).astype(int)] > (.25 + R * .5); conc = np.maximum(conc, sm(.012, .003, np.abs(r - w)) * on)
    frost = sm(.24, .06, r + (g - .5) * .16); hole = sm(.075, .055, r + (g - .5) * .03)
    al = np.maximum.reduce([rad * .85 * sm(1.0, .5, r), conc * .7, frost * .85, hole])
    col = C3(.80, .87, .88) * (.8 + .4 * g)[..., None] * (1 - .95 * hole)[..., None]
    return pack(col, al, rad * .2 + conc * .15 - hole * .6 + frost * g * .5, .72, k=5)


def blade(n):
    x, y, r, a = polar(n); f, g = fbm(n, 8), fbm(n, 48, 2)
    bend = .05 * np.sin(x * 2.2 + rng.random() * 6) + (f - .5) * .04; d = np.abs(y - bend); taper = sm(-.92, -.55, x) * sm(.94, .1, x)
    w = .035 * taper + 1e-4; core = sm(1.0, .5, d / w) * (taper > .02); edge = np.exp(-((d / w - 1.5) / .6) ** 2) * taper
    chips = sm(.60, .70, g) * sm(3.4, 1.2, d / w) * taper
    al = np.maximum.reduce([core, edge * .55, chips * .8])
    col = np.where((core > .4)[..., None], C3(.30, .29, .28), C3(.72, .70, .67)) * (.8 + .4 * g)[..., None]
    return pack(col, al, -core * .5 + edge * .18, .35)


def blood(n, kind):
    x, y, r, a = polar(n); f, g = fbm(n, 7), fbm(n, 26, 3); h = np.zeros((n, n))
    def drop(cx, cy, s, st=1.0, an=0.0):
        nonlocal h
        dx, dy = x - cx, y - cy; u, v = dx * np.cos(an) + dy * np.sin(an), -dx * np.sin(an) + dy * np.cos(an)
        u = np.where(u > 0, u / st, u); d = np.hypot(u, v) / s; h = np.maximum(h, np.clip(1 - d * d, 0, 1) ** .5 * min(1, s * 9 + .3))
    if kind < 5:   # espirro em volta
        R = rng.uniform(.18, .32) * ring(a, 8, .55); h = np.maximum(h, np.clip(1 - (r / R + (f - .5) * .5) ** 2, 0, 1) ** .5)
        lean = rng.random() * 6.28
        for _ in range(rng.integers(60, 110)):
            an = rng.normal(lean, 1.0); rr = min(.93, abs(rng.normal(.25, .32)) + .1); drop(np.cos(an) * rr, np.sin(an) * rr, abs(rng.normal(0, .020)) + .004, 1 + rr * 3.2 * rng.random(), an)
    elif kind < 7:  # névoa de saída
        for _ in range(420):
            an = rng.random() * 6.28; rr = abs(rng.normal(0, .40)); 
            if rr < .95: drop(np.cos(an) * rr, np.sin(an) * rr, abs(rng.normal(0, .010)) + .003, 1 + rr * rng.random() * 2, an)
    else:          # poça
        d = np.full((n, n), 9.0)
        for cx, cy, R in ((0, 0, .46), (.26, .14, .34), (-.24, .2, .30), (-.12, -.3, .32), (.3, -.22, .22), (-.5, -.02, .16)): d = -np.logaddexp(-d * 9, -np.hypot(x - cx, y - cy) / R * 9) / 9
        h = np.clip((1.05 - (d + (f - .5) * .55 + (g - .5) * .12)) * 4, 0, 1) ** .5
    al = sm(.03, .30, h); thick = sm(.2, .9, h)
    col = (C3(.30, .018, .014) * (1 - thick)[..., None] + C3(.115, .006, .006) * thick[..., None]) * (.85 + .3 * g)[..., None]
    return pack(col, al * (.72 + .28 * thick), h * .35, .55 + .3 * thick, k=5)


def scorch(n, seed):
    x, y, r, a = polar(n); f, g, k = fbm(n, 4, 7), fbm(n, 20, 5), fbm(n, 9, 5)
    # Raios de fuligem: ruído em ângulo, esticado no raio.
    m = 720; ang = nd.gaussian_filter1d(rng.random(m), 2.2, mode='wrap') * .5 + nd.gaussian_filter1d(rng.random(m), 7, mode='wrap') * .5; ang = (ang - ang.min()) / np.ptp(ang)
    ray = np.interp((a + np.pi) / 6.28319 * m, np.arange(m + 1), np.append(ang, ang[0]))
    ed = r * (1.0 + (f - .5) * .75) / (.50 + .50 * ray)
    soot = sm(1.0, .25, ed) ; core = sm(.42, .10, r + (f - .5) * .3)
    ash = sm(.55, .75, k) * core; spot = sm(.70, .76, g) * sm(1.0, .3, r) * .8
    al = np.clip(np.maximum(soot * (.55 + .5 * g) + core * .35, spot * .7), 0, .97) * sm(1.0, .90, r)
    cr = cracks(n, 9, .05, .55, 2.6, .3, .8) * core
    col = C3(.020, .018, .016) * (.6 + .9 * g)[..., None] + C3(.17, .16, .15) * (ash * .55)[..., None]; col = col * (1 - cr * .8)[..., None]
    heat = np.clip(core * sm(.50, .66, k * .5 + g * .5), 0, 1)
    return pack(col, al, (g - .5) * .10 * core - cr * .2 - core * .10, .06, heat)


def marks():
    A, B = np.zeros((2048, 2048, 4)), np.zeros((2048, 2048, 4)); B[..., :2] = .5
    def put(x, y, r): n = r[0].shape[0]; A[y:y + n, x:x + n], B[y:y + n, x:x + n] = r
    put(0, 0, scorch(1024, 1)); put(1024, 0, scorch(1024, 2))
    cells = [concrete] * 6 + [glass] * 2 + [metal] * 6 + [glass] * 2 + [wood] * 4 + [dirt] * 3 + [blade] + [None] * 8
    for i, f in enumerate(cells):
        r = blood(512, i - 24) if f is None else f(512)
        r = [np.asarray(nd.zoom(q, (.5, .5, 1), order=1)) if False else q.reshape(256, 2, 256, 2, 4).mean((1, 3)) for q in r]
        x = r[0]; edge = np.minimum.reduce(np.meshgrid(*[np.minimum(np.arange(256), 255 - np.arange(256))] * 2)); x[..., 3] *= np.clip(edge / 6, 0, 1)
        put((i % 8) * 256, 1024 + (i // 8) * 256, r)
    # Cor sangra para fora da marca, para o filtro não puxar preto.
    al = A[..., 3:]; w = al + 1e-4; c = A[..., :3] * w
    blur = lambda q, s: nd.gaussian_filter(q, (s, s, 0))
    fill = blur(c, 5) / blur(w, 5); A[..., :3] = np.where(al > .02, A[..., :3], fill)
    srgb = lambda c: np.where(c <= .0031308, c * 12.92, 1.055 * np.clip(c, 1e-6, 1) ** (1 / 2.4) - .055); A[..., :3] = srgb(np.clip(A[..., :3], 0, 1))
    for t, im in (('a', A), ('b', B)): Image.fromarray((np.clip(im, 0, 1) * 255 + .5).astype(np.uint8), 'RGBA').save(OUT / f'marks_{t}.png')


def noises():
    n = 256; con = lambda v, k: np.clip((v - .5) * k + .5, 0, 1)
    im = np.dstack([con(fbm(n, 4, 6, .55, True), 2.1), con(fbm(n, 8, 5, .55, True), 2.1), con(fbm(n, 16, 3, .55, True), 2), con(fbm(n, 64, 2, .55, True), 1.6)])
    Image.fromarray((im * 255 + .5).astype(np.uint8), 'RGBA').save(OUT / 'noise.png')
    # Volume 64³ que emenda, em tira de 8 x 8 fatias: nuvem arredondada (células invertidas) sobre ruído suave.
    N = 64; z, y, x = np.mgrid[0:N, 0:N, 0:N] / N; v = np.zeros((N,) * 3); tot = 0
    for c, amp in ((4, 1.0), (8, .5), (16, .25)):
        p = (np.stack(np.meshgrid(*[np.arange(c)] * 3, indexing='ij'), -1) + rng.random((c, c, c, 3))) / c
        P = p.reshape(-1, 3); T = np.concatenate([P + np.array(o) for o in np.ndindex(3, 3, 3)]) - 1
        from scipy.spatial import cKDTree
        d = cKDTree(T).query(np.stack((z, y, x), -1).reshape(-1, 3))[0].reshape((N,) * 3) * c; v += (1 - np.clip(d, 0, 1)) * amp; tot += amp
    v /= tot; v = (v - v.min()) / np.ptp(v); s = np.zeros((512, 512))
    for k in range(64): s[(k // 8) * 64:(k // 8 + 1) * 64, (k % 8) * 64:(k % 8 + 1) * 64] = v[k]
    Image.fromarray((s * 255 + .5).astype(np.uint8), 'L').save(OUT / 'cloud3d.png')


if __name__ == '__main__': OUT.mkdir(parents=True, exist_ok=True); marks(); noises(); print('ok')
