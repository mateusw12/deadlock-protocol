"""Signed-distance modelling helpers (numpy only) + sparse meshing through OpenVDB.

Every shape is a function f(P: (N,3) float32) -> (N,) distance in metres.
Blender space: +Z up, character faces +Y, right side = +X.
"""
import numpy as np

F = np.float32
DET = [1.0]      # 1 = high poly, 0 = drop the small details (low poly source)


def A(*v):
    return np.array(v, dtype=F)


def norm(v):
    v = np.asarray(v, dtype=F)
    return v / (np.linalg.norm(v) + 1e-9)


def smoothstep(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


# ------------------------------------------------------------------ booleans
def smin(a, b, k):
    h = np.maximum(k - np.abs(a - b), 0) / k
    return np.minimum(a, b) - h * h * k * 0.25


def smax(a, b, k):
    return -smin(-a, -b, k)


def union(ds, k=0.0):
    r = ds[0]
    for d in ds[1:]:
        r = smin(r, d, k) if k > 0 else np.minimum(r, d)
    return r


# --------------------------------------------------------------------- noise
_rng = np.random.default_rng(7)
_LAT = _rng.random((64, 64, 64)).astype(F) * 2 - 1


def noise(P, scale, seed=0):
    """Smooth value noise in [-1, 1]; scale = feature size in metres (scalar or 3)."""
    Q = P / np.asarray(scale, dtype=F) + F(seed * 17.31 + 200)
    i = np.floor(Q).astype(np.int32)
    f = (Q - i).astype(F)
    f = f * f * f * (f * (f * 6 - 15) + 10)
    x0, y0, z0 = (i[:, 0] & 63), (i[:, 1] & 63), (i[:, 2] & 63)
    x1, y1, z1 = (x0 + 1) & 63, (y0 + 1) & 63, (z0 + 1) & 63
    fx, fy, fz = f[:, 0], f[:, 1], f[:, 2]
    L = _LAT
    a = L[x0, y0, z0] * (1 - fx) + L[x1, y0, z0] * fx
    b = L[x0, y1, z0] * (1 - fx) + L[x1, y1, z0] * fx
    c = L[x0, y0, z1] * (1 - fx) + L[x1, y0, z1] * fx
    d = L[x0, y1, z1] * (1 - fx) + L[x1, y1, z1] * fx
    return (a * (1 - fy) + b * fy) * (1 - fz) + (c * (1 - fy) + d * fy) * fz


def fbm(P, scale, seed=0, octaves=3):
    s, amp, tot = 0, 1.0, 0
    for o in range(octaves):
        s = s + noise(P, np.asarray(scale, dtype=F) / 2 ** o, seed + o * 3) * amp
        tot += amp
        amp *= 0.5
    return s / tot


# ---------------------------------------------------------------- primitives
def sphere(P, c, r):
    return np.linalg.norm(P - A(*c), axis=1) - r


def ellipsoid(P, c, r, R=None):
    q = P - A(*c)
    if R is not None:
        q = q @ R
    r = A(*r)
    k0 = np.linalg.norm(q / r, axis=1)
    k1 = np.linalg.norm(q / (r * r), axis=1)
    return k0 * (k0 - 1) / (k1 + 1e-6)


def capsule(P, a, b, ra, rb=None):
    rb = ra if rb is None else rb
    a, b = A(*a), A(*b)
    ab = b - a
    t = np.clip(((P - a) @ ab) / (ab @ ab), 0, 1)
    return np.linalg.norm(P - a - t[:, None] * ab, axis=1) - (ra + (rb - ra) * t)


def frame(z, x_hint):
    """Rotation matrix with columns (x, y, z), z exact, x as close as possible to the hint."""
    z = norm(z)
    x = np.asarray(x_hint, dtype=F)
    x = norm(x - z * (x @ z))
    y = np.cross(z, x)
    return np.stack([x, y, z], axis=1).astype(F)


def rot(axis, deg):
    axis = norm(axis)
    a = np.radians(deg)
    K = np.array([[0, -axis[2], axis[1]], [axis[2], 0, -axis[0]], [-axis[1], axis[0], 0]])
    return (np.eye(3) + np.sin(a) * K + (1 - np.cos(a)) * K @ K).astype(F)


def box(P, c, half, r=0.0, R=None):
    q = P - A(*c)
    if R is not None:
        q = q @ R
    q = np.abs(q) - (A(*half) - r)
    return np.linalg.norm(np.maximum(q, 0), axis=1) + np.minimum(q.max(axis=1), 0) - r


def cylinder(P, c, axis, radius, half, r=0.0):
    axis = norm(axis)
    q = P - A(*c)
    h = q @ axis
    rad = np.linalg.norm(q - h[:, None] * axis, axis=1) - (radius - r)
    v = np.abs(h) - (half - r)
    return np.minimum(np.maximum(rad, v), 0) + np.hypot(np.maximum(rad, 0), np.maximum(v, 0)) - r


class Limb:
    """Swept elliptical limb a->b. profile rows: (t, r_side, r_front, r_back)."""

    def __init__(self, a, b, front, profile):
        self.a, self.b = A(*a), A(*b)
        self.L = float(np.linalg.norm(self.b - self.a))
        self.d = (self.b - self.a) / self.L
        f = np.asarray(front, dtype=F)
        self.f = norm(f - self.d * (f @ self.d))
        self.s = np.cross(self.d, self.f).astype(F)
        self.pr = np.array(profile, dtype=F)

    def coords(self, P):
        q = P - self.a
        return (q @ self.d) / self.L, q @ self.s, q @ self.f

    def __call__(self, P, grow=0.0):
        t, x, y = self.coords(P)
        tc = np.clip(t, 0, 1)
        e = (t - tc) * self.L
        p = self.pr
        # smooth interpolation between the profile keys
        rs = _sinterp(tc, p[:, 0], p[:, 1]) + grow
        rf = _sinterp(tc, p[:, 0], p[:, 2]) + grow
        rb = _sinterp(tc, p[:, 0], p[:, 3]) + grow
        ry = np.where(y > 0, rf, rb)
        re = (rs + ry) * 0.5
        k0 = np.sqrt((x / rs) ** 2 + (y / ry) ** 2 + (e / re) ** 2)
        k1 = np.sqrt((x / rs ** 2) ** 2 + (y / ry ** 2) ** 2 + (e / re ** 2) ** 2)
        return k0 * (k0 - 1) / (k1 + 1e-3)


def _sinterp(x, xp, fp):
    """Catmull-Rom style monotone-ish interpolation."""
    i = np.clip(np.searchsorted(xp, x, side='right') - 1, 0, len(xp) - 2)
    h = xp[i + 1] - xp[i]
    t = np.clip((x - xp[i]) / h, 0, 1)
    m = np.gradient(fp, xp).astype(F)
    t2, t3 = t * t, t * t * t
    return ((2 * t3 - 3 * t2 + 1) * fp[i] + (t3 - 2 * t2 + t) * h * m[i]
            + (-2 * t3 + 3 * t2) * fp[i + 1] + (t3 - t2) * h * m[i + 1]).astype(F)


class Column:
    """Vertical superelliptic body (torso/pelvis/hood). rows: (z, cy, rx, r_front, r_back)."""

    def __init__(self, rows, power=2.4):
        self.r = np.array(sorted(rows), dtype=F)
        self.p = power

    def params(self, z):
        r = self.r
        zc = np.clip(z, r[0, 0], r[-1, 0])
        return zc, [_sinterp(zc, r[:, 0], r[:, i]) for i in range(1, 5)]

    def __call__(self, P, grow=0.0):
        zc, (cy, rx, rf, rb) = self.params(P[:, 2])
        e = P[:, 2] - zc
        x, y = np.abs(P[:, 0]), P[:, 1] - cy
        rx = rx + grow
        ry = np.where(y > 0, rf, rb) + grow
        p = self.p
        k = ((x / rx) ** p + (np.abs(y) / ry) ** p + 1e-9) ** (1 / p)
        q = np.hypot(x, y)
        d = np.where(k > .25, q - q / np.maximum(k, .25), -.75 * np.minimum(rx, ry))
        return np.where(e == 0, d, np.hypot(np.maximum(d, 0), np.abs(e)))


# --------------------------------------------------------------- cloth folds
class RingFolds:
    """Hand-drawn style compression folds around a limb: slanted, wobbling, partial rings."""

    def __init__(self, limb, zones, seed=0):
        rng = np.random.default_rng(seed)
        self.limb = limb
        self.f = []
        for t0, t1, n, amp, side in zones:
            for i in range(n):
                self.f.append((t0 + (t1 - t0) * (i + rng.uniform(0.15, 0.85)) / n,  # position
                               (side if side is not None else rng.uniform(-np.pi, np.pi)) + rng.normal(0, .7),
                               rng.uniform(0.7, 1.7),       # angular half width
                               rng.uniform(-.055, .055),    # slope (m)
                               rng.uniform(.0065, .0125),   # thickness (m)
                               amp * rng.uniform(.6, 1.25),
                               rng.uniform(0, 6.28), rng.uniform(.004, .010)))

    def __call__(self, P):
        t, x, y = self.limb.coords(P)
        th = np.arctan2(x, y)
        s = t * self.limb.L
        out = np.zeros(len(P), F)
        for t0, th0, w, slope, sig, amp, ph, wob in self.f:
            dth = (th - th0 + np.pi) % (2 * np.pi) - np.pi
            m = np.exp(-(dth / w) ** 2 * 1.4)
            c = s - t0 * self.limb.L - slope * np.sin(dth) - wob * np.sin(3 * dth + ph)
            u = c / sig
            # sharp crest with a trough on both sides
            out += (amp * m * (np.exp(-u * u) - .45 * np.exp(-((np.abs(u) - 2.0) ** 2)))).astype(F)
        return np.where((t > -.2) & (t < 1.2), out, 0) * (.55 + .45 * DET[0])


def drag_folds(P, lines):
    """Tension folds: lines = [(p0, p1, width, amp)], ridge that fades along its length."""
    out = np.zeros(len(P), F)
    for a, b, w, amp in lines:
        a, b = A(*a), A(*b)
        ab = b - a
        t = ((P - a) @ ab) / (ab @ ab)
        tc = np.clip(t, 0, 1)
        d = np.linalg.norm(P - a - tc[:, None] * ab, axis=1)
        u = d / (w * (0.7 + 0.6 * tc))
        out += (amp * (1 - tc * .75) * smoothstep(-.02, .22, t) * (np.exp(-u * u) - .3 * np.exp(-(u - 2) ** 2))).astype(F)
    return out * (.4 + .6 * DET[0])


# ------------------------------------------------------------------- meshing
def mesh(f, lo, hi, vox):
    """Sparse evaluation in 8^3 blocks then OpenVDB meshing. Returns verts, quads."""
    import openvdb as vdb
    lo, hi = np.array(lo, float), np.array(hi, float)
    B = 8
    n = np.ceil((hi - lo) / vox / B).astype(int)
    band = vox * 3.0
    g = np.stack(np.meshgrid(*[np.arange(k) for k in n], indexing='ij'), -1).reshape(-1, 3)
    cen = (lo + (g * B + (B - 1) / 2) * vox).astype(F)
    d = _chunk(f, cen)
    rad = vox * B * .87 * 1.35 + 0.006
    act = g[np.abs(d) < rad]
    # coarse sign fill
    sign = np.where(d.reshape(n) < 0, -band, band).astype(F)
    arr = np.repeat(np.repeat(np.repeat(sign, B, 0), B, 1), B, 2)
    o = np.stack(np.meshgrid(*[np.arange(B)] * 3, indexing='ij'), -1).reshape(-1, 3)
    for s in range(0, len(act), 1500):
        a = act[s:s + 1500]
        idx = (a[:, None, :] * B + o[None]).reshape(-1, 3)
        v = np.clip(f((lo + idx * vox).astype(F)), -band, band)
        arr[idx[:, 0], idx[:, 1], idx[:, 2]] = v
    grid = vdb.FloatGrid(band)
    grid.copyFromArray(arr, tolerance=0.0)
    pts, quads = grid.convertToQuads(isovalue=0.0)
    return np.asarray(pts, dtype=F) * F(vox) + lo.astype(F), np.asarray(quads)


def _chunk(f, P, n=400000):
    return np.concatenate([f(P[i:i + n]) for i in range(0, len(P), n)]) if len(P) > n else f(P)


def grad(f, P, h=0.002):
    g = np.stack([f(P + A(*(np.eye(3)[i] * h))) - f(P - A(*(np.eye(3)[i] * h))) for i in range(3)], 1)
    return g / (np.linalg.norm(g, axis=1, keepdims=True) + 1e-9)


def raycast(f, o, d, tmax=.6):
    """March from outside point o along d to the surface; returns (point, outward normal)."""
    o, d = A(*o), norm(d)
    t = 0.0
    for _ in range(120):
        v = float(f((o + d * t)[None])[0])
        if abs(v) < 2e-4 or t > tmax:
            break
        t += v * .7
    p = o + d * t
    return p, grad(f, p[None], .004)[0]
