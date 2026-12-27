"""Corpo humano a partir dos dados CC0 do MakeHuman (base.obj, targets, rig e pesos do MPFB). Só numpy: nenhum código do pacote é executado.
Espaço do Blender: +Z cima, personagem olha para +Y, direita = +X, metros, pés em z = 0."""
import gzip, json, os
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
CACHE = os.path.normpath(os.path.join(HERE, '..', '..', '_cache', 'chars'))
DATA = os.path.join(CACHE, 'mh', 'data')
F = np.float32


def load_obj(path):
    V, VT, groups, cur = [], [], {}, None
    for ln in open(path, encoding='utf-8'):
        if ln.startswith('v '): V.append([float(x) for x in ln.split()[1:4]])
        elif ln.startswith('vt '): VT.append([float(x) for x in ln.split()[1:3]])
        elif ln.startswith('g '): cur = groups.setdefault(ln.split()[1], [])
        elif ln.startswith('f '):
            f = [p.split('/') for p in ln.split()[1:]]
            if cur is None: cur = groups.setdefault('body', [])
            cur.append(([int(p[0]) - 1 for p in f], [int(p[1]) - 1 if len(p) > 1 and p[1] else 0 for p in f]))
    return np.array(V, F), np.array(VT, F), groups


def target(V, rel, w):
    if abs(w) < 1e-4: return
    p = os.path.join(DATA, 'targets', rel + '.target.gz')
    d = np.array([[float(x) for x in l.split()] for l in gzip.open(p, 'rt') if l.strip() and not l.startswith('#')])
    if not d.size: return
    i = d[:, 0].astype(int)
    V[i] += (d[:, 1:4] * w).astype(F)


def tri3(v, names):
    """valor de 0 a 1 repartido entre mínimo, médio e máximo"""
    return [(n, w) for n, w in zip(names, (max(0, 1 - 2 * v), 1 - abs(2 * v - 1), max(0, 2 * v - 1))) if w > 1e-3]


class Human:
    def __init__(self, muscle=.7, weight=.5, height=.5, age='young', proportions=.7, extra=(), race=(('caucasian', 1.),), head_race=None, stature=1.80):
        V, VT, G = load_obj(os.path.join(DATA, '3dobjs', 'base.obj'))
        M, W = ('minmuscle', 'averagemuscle', 'maxmuscle'), ('minweight', 'averageweight', 'maxweight')
        for r, w in race: target(V, f'macrodetails/{r}-male-{age}', w)
        for m, a in tri3(muscle, M):
            for k, b in tri3(weight, W):
                target(V, f'macrodetails/universal-male-{age}-{m}-{k}', a * b)
                if height != .5: target(V, f"macrodetails/height/male-{age}-{m}-{k}-{'max' if height > .5 else 'min'}height", a * b * abs(2 * height - 1))
                if proportions != .5: target(V, f"macrodetails/proportions/male-{age}-{m}-{k}-{'ideal' if proportions > .5 else 'uncommon'}proportions", a * b * abs(2 * proportions - 1))
        if head_race:                # só a cabeça muda; o corpo continua o da simulação de roupa
            D = np.zeros_like(V); target(D, f'macrodetails/{head_race}-male-{age}', 1.)
            for r, w in race: target(D, f'macrodetails/{r}-male-{age}', -w)
            y = V[np.unique([i for f in G['joint-neck'] for i in f[0]]), 1].mean(); k = np.clip((V[:, 1] - y - .1) / .7, 0, 1)[:, None]; near = np.abs(V[:, 1] - y - .1) < .25; V += (D - np.median(D[near], 0)) * k * k * (3 - 2 * k)
        for rel, w in extra: target(V, rel, w)
        body = [f for f in G['body']]
        vi = np.unique(np.concatenate([f[0] for f in body]))
        lo, hi = V[vi, 1].min(), V[vi, 1].max()
        self.S = stature / (hi - lo)
        V = V - np.array([0, lo, 0], F)
        self.V = np.stack([-V[:, 0], V[:, 2], V[:, 1]], 1) * self.S
        self.uv, self.groups = VT, G
        rig = json.load(open(os.path.join(DATA, 'rigs', 'standard', 'rig.game_engine.json')))
        self.rig = rig.get('bones', rig)
        w = json.load(open(os.path.join(DATA, 'rigs', 'standard', 'weights.game_engine.json')))['weights']
        self.bones = [b for b in self._order() if b != 'Root']
        self.parent = {b: (self.rig[b]['parent'] if self.rig[b]['parent'] != 'Root' else None) for b in self.bones}
        self.head = {b: self._joint(self.rig[b]['head']) for b in self.bones}
        self.tail = {b: self._joint(self.rig[b]['tail']) for b in self.bones}
        self.W = np.zeros((len(self.V), len(self.bones)), F)
        for i, b in enumerate(self.bones):
            for v, x in w.get(b, []): self.W[v, i] = x
        s = self.W.sum(1, keepdims=True); self.W /= np.where(s > 0, s, 1)

    def _order(self):
        out, todo = [], ['Root']
        while todo:
            b = todo.pop(0); out.append(b); todo += sorted(k for k, v in self.rig.items() if v['parent'] == b)
        return out

    def _joint(self, d):
        s = d.get('strategy')
        if s == 'CUBE': ix = sorted({i for f in self.groups[d['cube_name']] for i in f[0]})
        elif s == 'VERTEX': ix = [d['vertex_index']]
        elif s == 'MEAN': ix = d['vertex_indices']
        else: raise ValueError(d)
        return self.V[ix].mean(0)

    def mesh(self, group='body', keep=None):
        """malha de um grupo: V, triângulos, uv por canto, índice original"""
        T, U = [], []
        for f, t in self.groups[group]:
            for a, b in ((1, 2), (2, 3)):
                if b < len(f): T.append((f[0], f[a], f[b])); U.append((t[0], t[a], t[b]))
        T, U = np.array(T), np.array(U)
        if keep is not None:
            m = keep[T].all(1); T, U = T[m], U[m]
        ix, inv = np.unique(T, return_inverse=True)
        return self.V[ix], inv.reshape(T.shape), self.uv[U], ix


if __name__ == '__main__':
    h = Human()
    for b in h.bones: print(b, h.parent[b], h.head[b].round(3), h.tail[b].round(3))
    print({g: len(f) for g, f in h.groups.items() if not g.startswith('joint')})
