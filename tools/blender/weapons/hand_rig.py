"""Skeleton shared by arms.py (sculpt), poses.py (solver) and tools/unity/game/handPoses.ts. Pure numpy.
Canonical right hand, in cm: wrist at the origin, +Y fingers, +Z back of the hand, +X little finger side. The left hand is its mirror in X.
All bones are at identity in the rest pose, so a bone rotation is directly a turn in these axes."""
import json, struct
import numpy as np

FING = ('index', 'middle', 'ring', 'pinky')
NAMES = FING + ('thumb',)
MCP = dict(index=(-2.75, 8.9, .05), middle=(-.85, 9.3, .35), ring=(1.0, 8.85, .2), pinky=(2.7, 8.0, -.2))
LEN = dict(index=(4.3, 2.7, 2.0), middle=(4.7, 3.0, 2.1), ring=(4.4, 2.8, 2.05), pinky=(3.5, 2.2, 1.8), thumb=(4.3, 3.3, 2.5))
RAD = dict(index=(1.02, .92, .83, .70), middle=(1.04, .94, .84, .71), ring=(1.0, .90, .81, .69), pinky=(.90, .81, .73, .63), thumb=(1.55, 1.22, 1.0, .82))
ROLL = dict(index=-7., middle=-1., ring=5., pinky=11.)
SPREAD0 = dict(index=-9., middle=-2., ring=5., pinky=13.)
FLEX0 = (32., 42., 26.)
CMC = np.array((-2.0, 1.9, -.9)); TD0 = np.array((-.66, .66, -.36)); TPAD = np.array((.62, .30, -.72)); TFLEX0 = (14., 16.)
FOREARM = 35.

rad = np.radians
unit = lambda v: v / np.linalg.norm(v, axis=-1, keepdims=True)


def rot(ax, a):
    """Rotation matrix about a unit axis, angle in radians."""
    x, y, z = ax; c, s = np.cos(a), np.sin(a); C = 1 - c
    return np.array(((c + x * x * C, x * y * C - z * s, x * z * C + y * s), (y * x * C + z * s, c + y * y * C, y * z * C - x * s), (z * x * C - y * s, z * y * C + x * s, c + z * z * C)))


def rotvec(v):
    a = float(np.linalg.norm(v))
    return np.eye(3) if a < 1e-9 else rot(np.asarray(v) / a, a)


X, Y, Z = np.eye(3)
base = lambda f, s, p: rot(Z, -rad(s)) @ rot(Y, rad(ROLL[f])) @ rot(X, -rad(p))
AXIS = {f: rot(Z, -rad(SPREAD0[f])) @ rot(Y, rad(ROLL[f])) @ X for f in FING}     # hinge; bending = negative turn
TD0 = unit(TD0); TPAD = unit(TPAD - TD0 * (TPAD @ TD0)); AXIS['thumb'] = -np.cross(TD0, TPAD)


def rest_joints():
    J, up = {}, {}
    for f in FING:
        p = [np.array(MCP[f], float)]; a = 0; u = []
        for l, x in zip(LEN[f], FLEX0):
            a += x; R = base(f, SPREAD0[f], a); p.append(p[-1] + R @ Y * l); u.append(R @ Z)
        J[f] = np.array(p); up[f] = np.array(u)
    p = [CMC]; d, n = TD0, -TPAD; u = []
    for l, x in zip(LEN['thumb'], (0,) + TFLEX0):
        R = rot(AXIS['thumb'], -rad(x)); d, n = R @ d, R @ n; p.append(p[-1] + d * l); u.append(n)
    J['thumb'] = np.array(p); up['thumb'] = np.array(u)
    return J, up


REST, REST_UP = rest_joints()
# bone order: 0 hand, 1 forearm half, 2 forearm, then per finger: (half, full) x 3
BONES = ['hand', 'wrist', 'forearm'] + [f'{f}{i}{h}' for f in NAMES for i in (1, 2, 3) for h in ('h', '')]
BI = {n: i for i, n in enumerate(BONES)}
ORG = np.zeros((len(BONES), 3)); PAR = [-1, 0, 0] + [0] * (len(BONES) - 3)
for f in NAMES:
    for i in (1, 2, 3):
        for h in ('h', ''):
            k = BI[f'{f}{i}{h}']; ORG[k] = REST[f][i - 1]; PAR[k] = 0 if i == 1 else BI[f'{f}{i - 1}']


def half(R):
    """Rotation by half the angle."""
    w = np.sqrt(max(1e-12, 1 + np.trace(R))) / 2
    q = np.array((w, (R[2, 1] - R[1, 2]) / (4 * w), (R[0, 2] - R[2, 0]) / (4 * w), (R[1, 0] - R[0, 1]) / (4 * w))); q[0] += 1; q /= np.linalg.norm(q)
    a = 2 * np.arccos(min(1, q[0])); s = np.linalg.norm(q[1:])
    return np.eye(3) if s < 1e-9 else rot(q[1:] / s, a)


def locals_(p):
    """Pose dict -> local rotation per bone. index..pinky: (spread, mcp, pip, dip) in degrees; thumb: (rx, ry, rz, mcp, ip) in degrees; fore: rotation vector of the forearm in the hand, degrees."""
    L = {'hand': np.eye(3)}; F = rotvec(rad(np.asarray(p['fore'], float))); L['forearm'] = F; L['wrist'] = half(F)
    for f in NAMES:
        v = p[f]; a = AXIS[f]
        if f == 'thumb': R = [rotvec(rad(np.asarray(v[:3], float))), rot(a, -rad(v[3] - TFLEX0[0])), rot(a, -rad(v[4] - TFLEX0[1]))]
        else: R = [rot(Z, -rad(v[0] - SPREAD0[f])) @ rot(a, -rad(v[1] - FLEX0[0]))] + [rot(a, -rad(v[i] - FLEX0[i - 1])) for i in (2, 3)]
        for i, r in enumerate(R): L[f'{f}{i + 1}'] = r; L[f'{f}{i + 1}h'] = half(r)
    return L


def globals_(p):
    """Bone rotations and origins in hand space."""
    L = locals_(p); G = np.zeros((len(BONES), 3, 3)); T = np.zeros((len(BONES), 3))
    for i, n in enumerate(BONES):
        if PAR[i] < 0: G[i] = L[n]; continue
        q = PAR[i]; G[i] = G[q] @ L[n]; T[i] = T[q] + G[q] @ (ORG[i] - ORG[q])
    return G, T


def joints(p):
    """Posed joint positions per finger (4 x 3), wrist end of the forearm."""
    G, T = globals_(p); J = {}
    for f in NAMES:
        k = BI[f'{f}3']; J[f] = np.array([T[BI[f'{f}{i}']] for i in (1, 2, 3)] + [T[k] + G[k] @ (REST[f][3] - REST[f][2])])
    return J, G, T


def skin(P, N, W, p):
    """Linear blend skinning of rest positions / normals."""
    G, T = globals_(p); O = T - np.einsum('bij,bj->bi', G, ORG)
    M = np.einsum('vb,bij->vij', W, G)
    return np.einsum('vij,vj->vi', M, P) + W @ O, unit(np.einsum('vij,vj->vi', M, N))


def seg_dist(P, a, b, r1, r2):
    ab = b - a; h = np.clip(((P - a) @ ab) / (ab @ ab), 0, 1); d = P - a - h[:, None] * ab
    return np.sqrt((d * d).sum(1)) - (r1 + (r2 - r1) * h)


def weights(P):
    """Bone weights as a function of the rest position (cm)."""
    W = np.zeros((len(P), len(BONES)))
    sm = lambda x: np.clip(x, 0, 1) ** 2 * (3 - 2 * np.clip(x, 0, 1))

    def tent(t, w):
        """t<-w parent, 0 half, t>w child."""
        u = np.clip(t / w, -1, 1); u = np.sin(u * np.pi / 2) * .5 + u * .5
        return np.clip(-u, 0, 1), 1 - np.abs(u), np.clip(u, 0, 1)
    # which finger owns the point
    D = np.stack([np.min([seg_dist(P, REST[f][i], REST[f][i + 1], RAD[f][i], RAD[f][i + 1]) for i in range(3)], 0) for f in FING], 1)
    m = np.exp(-(D - D.min(1, keepdims=True)) / .16); m /= m.sum(1, keepdims=True)
    chain = np.zeros_like(W)
    for k, f in enumerate(FING):
        J = REST[f]; r = RAD[f]; C = np.zeros_like(W)
        d = [unit(J[i + 1] - J[i]) for i in range(3)]
        m0 = unit(np.array((0, 1., 0)) + d[0]); t = (P - J[0]) @ m0
        p0, h0, c0 = tent(t - .1, 1.25)
        C[:, 0] += p0; C[:, BI[f + '1h']] += h0
        run = c0
        for i in (1, 2):
            t = (P - J[i]) @ unit(d[i - 1] + d[i]); a, h, c = tent(t, r[i] * .85)
            C[:, BI[f'{f}{i}']] += run * a; C[:, BI[f'{f}{i + 1}h']] += run * h; run = run * c
        C[:, BI[f + '3']] += run; chain += m[:, k:k + 1] * C
    # thumb against the palm
    J = REST['thumb']; r = RAD['thumb']; T = np.zeros_like(W); d = [unit(J[i + 1] - J[i]) for i in range(3)]
    t = (P - J[0]) @ d[0]; p0, h0, c0 = tent(t - 1.1, 2.0); T[:, 0] += p0; T[:, BI['thumb1h']] += h0; run = c0
    for i in (1, 2):
        t = (P - J[i]) @ unit(d[i - 1] + d[i]); a, h, c = tent(t, r[i] * .9)
        T[:, BI[f'thumb{i}']] += run * a; T[:, BI[f'thumb{i + 1}h']] += run * h; run = run * c
    T[:, BI['thumb3']] += run
    dt = np.min([seg_dist(P, J[i], J[i + 1], r[i], r[i + 1]) for i in range(3)], 0)
    dp = np.minimum(np.min([seg_dist(P, np.array((x * .45, .6, -.1)), np.array(MCP[f]), 1.35, 1.1) for f, x in zip(FING, (-1.6, -.5, .6, 1.6))], 0), D.min(1))
    k = sm(((dp - dt) / 1.5 + .75) / 1.5)[:, None]; W = chain * (1 - k) + T * k
    # wrist
    t = -P[:, 1]; a, h, c = tent(t - .4, 2.6)
    W = W * a[:, None]; W[:, BI['wrist']] += h; W[:, BI['forearm']] += c
    # four strongest
    o = np.sort(W, 1)[:, -4][:, None]; W = np.where(W >= o - 1e-12, W, 0); return W / W.sum(1, keepdims=True)


# ---------------------------------------------------------------- glb io
CT = {5121: np.uint8, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}; NC = dict(SCALAR=1, VEC2=2, VEC3=3, VEC4=4, MAT4=16)


def read_glb(path):
    b = open(path, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; return json.loads(b[20:20 + n]), b[28 + n:]


def accessor(j, bn, i):
    a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]; t, c = CT[a['componentType']], NC[a['type']]
    o = v.get('byteOffset', 0) + a.get('byteOffset', 0)
    return np.frombuffer(bn, t, a['count'] * c, o).reshape(-1, c) if c > 1 else np.frombuffer(bn, t, a['count'], o)


def meshes(path):
    """name -> (positions, normals, uv, triangles, material name) with node translations applied, metres, glTF axes."""
    j, bn = read_glb(path); r = {}
    for nd in j['nodes']:
        if 'mesh' not in nd or 'skin' in nd: continue
        ps = j['meshes'][nd['mesh']]['primitives']; V, N, U, I, o = [], [], [], [], 0
        for p in ps:
            at = p['attributes']; v = accessor(j, bn, at['POSITION']); V.append(v + np.array(nd.get('translation', (0, 0, 0)))); N.append(accessor(j, bn, at['NORMAL'])); U.append(accessor(j, bn, at['TEXCOORD_0']) if 'TEXCOORD_0' in at else np.zeros((len(v), 2)))
            I.append(accessor(j, bn, p['indices']).astype(np.int64).reshape(-1, 3) + o); o += len(v)
        r[nd['name']] = (np.concatenate(V), np.concatenate(N), np.concatenate(U), np.concatenate(I), j['materials'][ps[0]['material']]['name'])
    return r, {nd['name']: np.array(nd.get('translation', (0, 0, 0)), float) for nd in j['nodes']}, j, bn
