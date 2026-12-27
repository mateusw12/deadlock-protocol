"""Medidas do corpo do MakeHuman no formato que as peças usam: coluna do tronco, membros, cabeça, volume, pesos."""
import sys, os
HERE = os.path.dirname(os.path.abspath(__file__))
for p in (os.path.normpath(os.path.join(HERE, '..', '..', 'blender', 'enemies')), HERE):
    if p not in sys.path: sys.path.insert(0, p)
import numpy as np
import sdf
from sdf import *
import body as old
import mh
from builds import BUILDS
from forge import Vol, Near, smooth_w
from pipeline import vnormals

ARM = ('clavicle', 'upperarm', 'lowerarm', 'hand') + ('thumb', 'index', 'middle', 'ring', 'pinky')


class Fit:
    def __init__(self, role, team=None):
        import face
        H = self.H = mh.Human(**BUILDS[role], extra=face.extra(team, role), head_race=face.FACES.get((team, role), {}).get('race')); self.role = role
        self.k = BUILDS[role]['stature'] / 1.74
        V, T, uv, ix = H.mesh('body'); self.V, self.T, self.uvs, self.ix = V, T, uv, ix
        W = H.W[ix]; self.W = W; self.bi = {b: i for i, b in enumerate(H.bones)}
        J = self.J = {b: H.head[b].astype(F) for b in H.bones}
        self.vol = Vol(V, T, .006, .12).blur(3)
        self.near = Near(V, W)
        g = self.group = lambda *n: W[:, [i for b, i in self.bi.items() if b.rsplit('_', 1)[0] in n or b in n or b.split('_')[0] in n]].sum(1)
        arm = g('upperarm', 'lowerarm', 'hand', 'thumb', 'index', 'middle', 'ring', 'pinky')
        rows = []
        for z in np.linspace(J['thigh_r'][2] - .02, J['neck_01'][2] + .02, 15):
            s = V[(np.abs(V[:, 2] - z) < .014) & (arm < .35)]; c = s[np.abs(s[:, 0]) < .10]
            y0, y1 = np.percentile(c[:, 1], 2), np.percentile(c[:, 1], 98); cy = (y0 + y1) / 2
            rows.append((z, cy, min(np.abs(s[:, 0]).max(), .185 * self.k), y1 - cy, cy - y0))
        R = np.array(rows); R[1:-1, 1:] = (R[:-2, 1:] + 2 * R[1:-1, 1:] + R[2:, 1:]) / 4
        self.torso = Column([tuple(r) for r in R], 2.5)
        self.limbs = {}
        for sd in 'lr':
            for a, b in (('thigh', 'calf'), ('calf', 'foot'), ('upperarm', 'lowerarm'), ('lowerarm', 'hand')):
                self.limbs[a + '_' + sd] = self.limb(a + '_' + sd, b + '_' + sd)
        ee = [V_.mean(0) for V_ in (H.V[np.unique([i for f in H.groups[f'helper-{s}-eye'] for i in f[0]])] for s in 'rl')]
        self.eye = ee[0]; self.kh = float((ee[0][0]) / .0292)
        self.O = A(0, self.eye[1] - .073 * self.kh, self.eye[2])

    def limb(self, a, b):
        p, q = self.J[a], self.J[b]; L = np.linalg.norm(q - p); d = (q - p) / L; t = (self.V - p) @ d / L
        r = np.linalg.norm(self.V - p - (t * L)[:, None] * d, axis=1); w = self.W[:, self.bi[a]]; pr = []
        for x in np.linspace(.12, .95, 5):
            m = (np.abs(t - x) < .06) & (w > .5); R = float(np.median(r[m])) if m.any() else .05; pr.append((x, R, R, R))
        return Limb(p, q, (0, 1, 0), pr)

    # cabeça: coordenadas relativas ao centro do crânio, na escala do scout
    def hd(self, P): return (P - self.O) / self.kh

    def hw(self, c): return A(*c) * self.kh + self.O

    def head(self, f): return lambda P: f((P - self.O) / self.kh) * self.kh

    # pesos
    def only(self, *bones):
        """pesos do corpo só entre os ossos dados"""
        ix = [self.bi[b] for b in bones]; m = self.W[:, ix].sum(1) > .6; W = np.zeros((m.sum(), len(self.bi)), F); W[:, ix] = self.W[m][:, ix]; n = Near(self.V[m], W / W.sum(1, keepdims=True))
        return lambda P: n(P, 10)

    def boot_w(self, sd):
        def f(P):
            W = np.zeros((len(P), len(self.bi)), F); an, ba = self.J['foot_' + sd], self.J['ball_' + sd]
            c = smoothstep(an[2] + .02, an[2] + .10, P[:, 2]); b = smoothstep(ba[1] - .02, ba[1] + .02, P[:, 1]) * (1 - c)
            W[:, self.bi['calf_' + sd]] = c; W[:, self.bi['ball_' + sd]] = b; W[:, self.bi['foot_' + sd]] = 1 - b - c; return W
        return f

    # tecido comprimido por baixo do equipamento
    def press(self, V, m, g, f=None):
        f = f or self.torso; d = sdf._chunk(f, V); G = np.zeros_like(V); i = np.nonzero((m > 0) & (d > g))[0]
        G[i] = grad(f, V[i], .004); V[i] -= G[i] * ((d[i] - g) * m[i])[:, None]; return V


def ring_smooth(V, Q, w, it):
    """suaviza V (faces de n lados) com força w por vértice"""
    e = np.concatenate([Q[:, [i, (i + 1) % Q.shape[1]]] for i in range(Q.shape[1])]); a = np.concatenate([e[:, 0], e[:, 1]]); b = np.concatenate([e[:, 1], e[:, 0]])
    n = np.bincount(a, minlength=len(V)) + 1e-6; w = np.broadcast_to(w, (len(V),))[:, None]
    for _ in range(it): V = V * (1 - w) + w * np.stack([np.bincount(a, V[b, c], len(V)) / n for c in range(3)], 1)
    return V.astype(F)
