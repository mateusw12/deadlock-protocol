"""python poses.py [ids...]   (needs scipy)
Fits the gloved hand of hand_rig.py to every weapon: starts from the grip described in SPEC and minimises gaps, penetration, awkward joints and trigger miss
against a distance field of the exported model. Results go to $WPN_SCRATCH/poses.json; pack_arms.py turns them into arms.glb and src/player/handPoses.ts.
Units: cm, game axes (x right, y up, z back), origin at the grip. Left hands are solved as right hands in a world mirrored in X."""
import sys, os, json, time
for _v in ('OMP_NUM_THREADS', 'OPENBLAS_NUM_THREADS', 'MKL_NUM_THREADS'): os.environ[_v] = '1'
import numpy as np
from scipy.ndimage import binary_closing, distance_transform_edt, label, map_coordinates
from scipy.optimize import least_squares
from scipy.spatial import cKDTree
import hand_rig as rig
from hand_rig import FING, NAMES, BI, unit, rad, rotvec
from pose_specs import right, left, reload_, spin, shield, ORDER, GRENADES, EXTRA, KNIVES

HERE = os.path.dirname(os.path.abspath(__file__))
MODELS = os.path.normpath(os.path.join(HERE, '../../../public/assets/models/weapons'))
model = lambda g: os.path.join(MODELS, '../grenades' if g in GRENADES else '', g + '.glb')
SCR = os.environ['WPN_SCRATCH']
A = lambda *p: np.array(p, float)
MIR = A(-1, 1, 1)


# ---------------------------------------------------------------- distance field
def soup(gid, skip=('lens',), only=None):
    ms, emp, *_ = rig.meshes(model(gid))
    V, I, o = [], [], 0
    for n, m in ms.items():
        if n in skip or (only and n not in only): continue
        V.append(m[0] * 100); I.append(m[3] + o); o += len(m[0])
    return np.concatenate(V), np.concatenate(I), {k: v * 100 for k, v in emp.items()}


def sample(V, I, step=.09):
    a, b, c = V[I[:, 0]], V[I[:, 1]], V[I[:, 2]]; n = np.cross(b - a, c - a); ar = np.linalg.norm(n, axis=1) / 2; k = ar > 1e-7
    a, b, c, n, ar = a[k], b[k], c[k], n[k], ar[k]; rng = np.random.default_rng(1)
    r = np.repeat(np.arange(len(a)), np.maximum(3, np.ceil(ar / step ** 2)).astype(int)); u, v = rng.random((2, len(r))); f = u + v > 1; u[f], v[f] = 1 - u[f], 1 - v[f]
    P = a[r] + (b - a)[r] * u[:, None] + (c - a)[r] * v[:, None]
    # edges too, so thin parts stay closed
    return np.concatenate([P, a, b, c]), np.concatenate([unit(n)[r], unit(n), unit(n), unit(n)])


class Field:
    """Signed distance on a grid around a point, trilinear."""
    H = .15

    def __init__(s, V, I, c, ext=(13, 13, 13), extra=None, solid=False):
        P, N = sample(V, I); s.lo = np.asarray(c, float) - ext; hi = np.asarray(c, float) + ext; gun = P
        if extra is not None: P, N = np.concatenate([P, extra[0]]), np.concatenate([N, extra[1]])
        k = ((P > s.lo - 3) & (P < hi + 3)).all(1); P, N = P[k], N[k]
        n = np.ceil((hi - s.lo) / s.H).astype(int); G = np.stack(np.meshgrid(*[s.lo[i] + np.arange(n[i]) * s.H for i in range(3)], indexing='ij'), -1)
        d, ix = cKDTree(P).query(G.reshape(-1, 3), workers=2, distance_upper_bound=4)
        ok = ix < len(P); d = np.where(ok, d, 4.); sg = np.ones(len(d)); q = np.where(ok)[0]
        sg[q] = np.sign(((G.reshape(-1, 3)[q] - P[ix[q]]) * N[ix[q]]).sum(1) + 1e-9)
        d, sg = d.reshape(n), sg.reshape(n); shell = d < s.H * .87
        lab, _ = label(~shell); out = np.unique(np.concatenate([f.ravel() for f in (lab[0], lab[-1], lab[:, 0], lab[:, -1], lab[:, :, 0], lab[:, :, -1])]))
        s.d = np.where(shell, d * sg, np.where(np.isin(lab, out[out > 0]), d, -d)).astype(np.float32)
        if solid:      # a slide is a hollow shell with openings: whatever lies between its two sides is inside
            q = np.round((gun - s.lo) / s.H).astype(int); q = q[((q >= 0) & (q < n)).all(1)]; w = np.zeros(n, bool); w[tuple(q.T)] = True
            w = np.logical_or.accumulate(w, 0) & np.logical_or.accumulate(w[::-1], 0)[::-1]; w |= binary_closing(np.pad(w, 3), np.ones((3, 3, 3), bool))[3:-3, 3:-3, 3:-3]
            lab, _ = label(~w); w |= (np.bincount(lab.ravel()) < 300)[lab]      # specks the samples missed
            s.d = np.where(w, np.minimum(s.d, -distance_transform_edt(w) * s.H + s.H), s.d).astype(np.float32)

    def __call__(s, P):
        q = (P - s.lo) / s.H; hi = np.array(s.d.shape) - 1.001; e = np.linalg.norm((q - np.clip(q, 0, hi)) * s.H, axis=1)
        return map_coordinates(s.d, np.clip(q, 0, hi).T, order=1) + e


# ---------------------------------------------------------------- hand samples
_m = rig.meshes(os.path.join(SCR, 'arms_rest.glb'))[0]['hand']
RP = np.stack([_m[0][:, 0], -_m[0][:, 2], _m[0][:, 1]], 1) * 100; RN = np.stack([_m[1][:, 0], -_m[1][:, 2], _m[1][:, 1]], 1); RI = _m[3]
RW = rig.weights(RP)
_, _u = np.unique(np.round(RP, 3), axis=0, return_index=True)
_u = _u[(RP[_u, 1] > -7.2)]
# thin out: one vertex per 4 mm cell
_, _k = np.unique(np.floor(RP[_u] / .42), axis=0, return_index=True); S = _u[_k]
SP, SN, SW = RP[S], RN[S], RW[S]
SEG = {}      # pad vertices per finger segment, and palm areas
for f in NAMES:
    for i in range(3):
        a, b = rig.REST[f][i], rig.REST[f][i + 1]; up = rig.REST_UP[f][i]; L = np.linalg.norm(b - a); ax = (b - a) / L
        t = (SP - a) @ ax; near = rig.seg_dist(SP, a, b, rig.RAD[f][i], rig.RAD[f][i + 1]) < .3
        SEG[f'{f}{i + 1}'] = np.where(near & (t > .15 * L) & (t < (1.1 if i == 2 else .85) * L) & ((SN @ up) < -.45))[0]
pal = (SN[:, 2] < -.5) & (SP[:, 1] > .5) & (SP[:, 1] < 8.4)
SEG['heel'] = np.where(pal & (SP[:, 0] > .6) & (SP[:, 1] < 4.8))[0]; SEG['mid'] = np.where(pal & (np.abs(SP[:, 0]) < 1.6) & (SP[:, 1] > 3.2) & (SP[:, 1] < 6.4))[0]; SEG['base'] = np.where(pal & (SP[:, 1] > 6.2))[0]
SEG['web'] = np.where((SP[:, 0] < -2.4) & (SP[:, 1] > 4.4) & (SP[:, 1] < 8.4) & (SP[:, 2] > -3.2) & (rig.weights(SP)[:, BI['thumb2']] < .3) & (rig.weights(SP)[:, BI['index1']] < .6))[0]
SG = {k: v for k, v in SEG.items()}
assert all(len(v) for v in SG.values()), {k: len(v) for k, v in SG.items()}

KEYS = [('pos', 3), ('rot', 3)] + [(f, 4) for f in FING] + [('thumb', 5), ('fore', 3)]
LIM = dict(index=((-14, 12), (-12, 88), (2, 102), (0, 62)), middle=((-7, 7), (-8, 90), (2, 104), (0, 64)), ring=((-7, 9), (-8, 90), (2, 104), (0, 64)), pinky=((-6, 18), (-8, 92), (2, 102), (0, 64)),
           thumb=((-38, 45), (-45, 50), (-45, 45), (-8, 58), (-12, 78)), fore=((-58, 62), (-75, 75), (-22, 36)))
SCALE = dict(pos=1., rot=.12, fore=12., **{f: 10. for f in NAMES})
RELAX = dict(index=(-3, 40, 45, 25), middle=(0, 45, 50, 28), ring=(2, 48, 52, 30), pinky=(5, 50, 50, 30), thumb=(0, 0, 0, 14, 18))


def pack(p): return np.concatenate([np.asarray(p[k], float) / SCALE[k] for k, _ in KEYS])


def unpack(x):
    p, o = {}, 0
    for k, n in KEYS: p[k] = x[o:o + n] * SCALE[k]; o += n
    return p


def frame(fwd, dorsal):
    """Hand rotation from the finger direction and the back of the hand."""
    z = unit(A(*dorsal)); y = A(*fwd); y = unit(y - z * (y @ z)); return np.stack([np.cross(y, z), y, z], 1)


def posed(p, R0, P=SP, W=SW):
    G, T = rig.globals_(p); O = T - np.einsum('bij,bj->bi', G, rig.ORG)
    v = np.einsum('vb,bij,vj->vi', W, G, P, optimize=True) + W @ O; R = rotvec(p['rot']) @ R0
    return v @ R.T + p['pos'], G, T, R


def solve(field, s, log=''):
    """s: fwd, back (finger direction / dorsal), at (where the palm point `hold` goes), touch {part: weight}, elbow (direction from wrist), aim {part: (target, weight)}, start {finger: angles}, keep weights."""
    R0 = frame(s['fwd'], s['back']); hold = A(*s.get('hold', (0, 5.2, -1.7)))
    p0 = {**{k: A(*v) for k, v in RELAX.items()}, 'rot': A(0, 0, 0), 'fore': A(*s.get('fore', (0, 0, 0)))}
    for k, v in s.get('start', {}).items(): p0[k] = A(*v)
    p0['pos'] = A(*s['at']) - R0 @ hold
    lo, hi = {}, {}
    for k, n in KEYS:
        if k == 'pos': lo[k], hi[k] = p0[k] - 6, p0[k] + 6
        elif k == 'rot': r = s.get('turn', .6); lo[k], hi[k] = A(-r, -r, -r), A(r, r, r)
        else: lo[k], hi[k] = A(*[a for a, _ in LIM[k]]), A(*[b for _, b in LIM[k]])
    lo, hi = pack(lo), pack(hi); x0 = np.clip(pack(p0), lo + 1e-3, hi - 1e-3)
    touch = s['touch']; aim = {k: (A(*t), w) for k, (t, w) in s.get('aim', {}).items()}; elbow = unit(A(*s['elbow'])); squash = s.get('squash', .12)
    kr, kp = s.get('keep_rot', 1.2), s.get('keep_pos', .15); kj = s.get('keep', .12)
    ref = np.concatenate([np.zeros(6)] + [np.full(4, 1.) for _ in FING] + [np.ones(8)])

    def res(x, stage=1.):
        p = unpack(x); v, G, T, R = posed(p, R0); d = field(v); r = []
        r.append(3.0 * stage * np.minimum(0, d + squash))
        for k, w in touch.items():
            q = np.sort(d[SG[k]])[:3].mean() + squash; r.append([w * min(q, 4.0)])
        for k, (t, w) in aim.items(): r.append(w * (v[SG[k]].mean(0) - t))
        r.append(kp * (x[:3] - x0[:3])); r.append(kr * p['rot'])
        for f in FING:
            a = p[f]; b = s.get('start', {}).get(f, RELAX[f])
            r.append(kj * (a - b) / 10 * (1.6, 1, .8, .5)); r.append([.10 * (a[3] - .55 * a[2]) / 10])
        r.append(kj * 1.3 * (p['thumb'] - s.get('start', {}).get('thumb', RELAX['thumb'])) / 10)
        # neighbours stay side by side
        J = {f: np.array([T[BI[f'{f}{i}']] for i in (1, 2, 3)] + [T[BI[f + '3']] + G[BI[f + '3']] @ (rig.REST[f][3] - rig.REST[f][2])]) for f in NAMES}
        for a, b in (('index', 'middle'), ('middle', 'ring'), ('ring', 'pinky'), ('thumb', 'index'), ('thumb', 'middle')):
            M = np.concatenate([J[a][1:], (J[a][:-1] + J[a][1:]) / 2]) if a != 'thumb' else np.concatenate([J[a][2:], (J[a][1:-1] + J[a][2:]) / 2]); ra = rig.RAD[a]; rm = np.array([*ra[1:], *[(ra[i] + ra[i + 1]) / 2 for i in range(3)]]) if a != 'thumb' else np.array([*ra[2:], (ra[1] + ra[2]) / 2, (ra[2] + ra[3]) / 2])
            e = np.min([rig.seg_dist(M, J[b][i], J[b][i + 1], rig.RAD[b][i], rig.RAD[b][i + 1]) for i in range(3)], 0) - rm
            r.append(1.6 * np.minimum(0, e + .12))
            if a != 'thumb' and (a, b) != ('index', 'middle') and s.get('together', 1): r.append(.25 * np.maximum(0, e[:2] - .25))
        fd = R @ G[BI['forearm']] @ A(0, -1, 0)
        r.append(s.get('kelbow', 3.4) * (fd - elbow)); r.append(.45 * p['fore'] / 20 * (1, .8, 1.))
        return np.concatenate([np.atleast_1d(q).ravel() for q in r])
    x = x0
    for st in (.25, 1., 1.):
        x = least_squares(res, x, args=(st,), bounds=(lo, hi), method='trf', max_nfev=40, diff_step=2e-3).x
    p = unpack(x); v, G, T, R = posed(p, R0); d = field(v)
    rep = {k: round(float(np.sort(d[SG[k]])[:3].mean()), 2) for k in touch}
    pen = float(d.min()); fd = R @ G[BI['forearm']] @ A(0, -1, 0)
    miss = {k: round(float(np.linalg.norm(v[SG[k]].mean(0) - t)), 2) for k, (t, _) in aim.items()}
    print(f"{log:22s} cost {least_squares.__name__ and round(float((res(x) ** 2).sum()), 2)} pen {pen:.2f} at {np.round(v[d.argmin()], 1)} gaps {rep} miss {miss} fore {np.round(p['fore'])} elbow {np.round(fd, 2)}", flush=True)
    q = {k: np.round(p[k], 2).tolist() for k in NAMES + ('fore',)}; q['pos'] = np.round(p['pos'], 3).tolist(); q['R'] = R.tolist(); q['cost'] = float((res(x) ** 2).sum()); return q


def free(s):
    """Pose in the air: forearm turned the short way towards the elbow."""
    R = frame(s['fwd'], s['back']); d = R.T @ unit(A(*s['elbow'])); y = A(0, -1, 0); a = np.cross(y, d); n = np.linalg.norm(a)
    q = {f: list(s['start'][f]) for f in NAMES}; q['fore'] = np.round(np.degrees(a / n * np.arctan2(n, y @ d)), 1).tolist(); q['pos'] = list(s['at']); q['R'] = R.tolist(); return q


def hand_soup(p, k=1.0):
    """Posed skin of a hand as points and normals for the other hand to avoid."""
    G = {**p, 'rot': A(0, 0, 0), 'pos': A(0, 0, 0)}; v, n = rig.skin(RP, RN, RW, G); R = np.array(p['R']); keep = RP[:, 1] > -7
    V = v @ R.T + p['pos']; N = n @ R.T; tri = RI[keep[RI].all(1)]
    return sample(V, tri, .12)



def run(g):
    gid, _, part = g.partition(':'); t = time.time(); o = {}
    if gid == 'shield':      # the bar with its two ends and the panel behind it
        c = lambda r, y0, y1, n=24: (np.array([(r * np.cos(a), y, r * np.sin(a)) for y in (y0, y1) for a in np.arange(n) * 2 * np.pi / n]), np.array([t for i in range(n) for t in ((i, i + n, (i + 1) % n), ((i + 1) % n, i + n, (i + 1) % n + n))]))
        V, I = c(1.5, -6.25, 6.25); w = A((-20, -25, -6.2), (20, -25, -6.2), (20, 25, -6.2), (-20, 25, -6.2)); I = np.concatenate([I, np.array(((0, 1, 2), (0, 2, 3))) + len(V)]); V = np.concatenate([V, w])
        return gid, dict(l=solve(Field(V, I, (0, 0, 0), (12, 12, 12)), shield(), 'shield left'))
    if not os.path.exists(model(gid)): print(gid, 'missing', flush=True); return gid, o
    hollow = gid not in GRENADES + list(KNIVES)
    V, I, E = soup(gid); f = os.path.join(SCR, 'poses.json')
    if part in ('', 'r', 'rl'): o['r'] = solve(Field(V, I, (0, 0, -1), (11, 12, 12), solid=hollow), right(gid, V, I, E), gid + ' right')
    if part in ('', 'l', 'rl'):
        s = left(gid, E); ex = None
        if s.pop('other', False): P, N = hand_soup(o['r'] if 'r' in o else json.load(open(f))[gid]['r']); ex = (P * MIR, N * MIR)
        o['l'] = free(s) if s.pop('free', False) else solve(Field(V * MIR, I[:, ::-1], s['at'], (13, 13, 13), ex, hollow), s, gid + ' left')
    if part in ('', 's') and gid == 'karambit':      # everything the knife sweeps while it turns around the finger
        s, ring = spin(); W = [(V - ring) @ rig.rot(rig.X, a).T + ring for a in np.arange(0, 2 * np.pi, .16)]
        o['s'] = solve(Field(np.concatenate(W), np.concatenate([I + k * len(V) for k in range(len(W))]), ring, (13, 13, 13)), s, gid + ' spin')
    if part in ('', 'm'):
        s = reload_(gid, E)
        if s:
            # the revolver's window opens as the cylinder swings out, so there the hollow is real; elsewhere several starts, best one wins
            V, I, E = soup(gid, only=s.pop('only', None)); F = Field(V * MIR, I[:, ::-1], s['at'], (13, 13, 13), solid=gid != 'revolver')
            o['m'] = min((solve(F, {**s, 'at': A(*s['at']) + d, 'start': {**s['start'], 'thumb': th}}, gid + ' reload') for d, th in s.pop('tries', [((0, 0, 0), s['start']['thumb'])])), key=lambda q: q['cost'])
    print('   ', g, round(time.time() - t, 1), 's', flush=True); return gid, o


if __name__ == '__main__':
    from multiprocessing import Pool
    f = os.path.join(SCR, 'poses.json')
    with Pool(int(os.environ.get('WPN_THREADS', 6))) as pool:
        for gid, o in pool.imap_unordered(run, sys.argv[1:] or ORDER + GRENADES + EXTRA):
            out = json.load(open(f)) if os.path.exists(f) else {}
            out.setdefault(gid, {}).update(o); json.dump(out, open(f, 'w'))
