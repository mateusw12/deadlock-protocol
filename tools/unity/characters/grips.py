"""Pegadas de tools/unity/game/handPoses.ts no esqueleto dos soldados: grips.py [arma...]. Sem arma, só confere as que já estão no arquivo. Só numpy.
As medidas da mão do soldado saem das pegadas da carabina já gravadas: o corpo de onde vieram não fica no repositório.
Espaço da arma no Unity: x direita, y cima, z cano. Nomes: <arma>.r, <arma>.l, <arma>.m (mão no carregador), <granada>.r/.l, shield.l"""
import sys, os, re, json, struct
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..')); BYTES = ROOT + '/deadlock/Assets/Deadlock/Characters/Resources/Characters/grips.bytes'; b = open(ROOT + '/tools/models/weapons/arms.glb', 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; J = json.loads(b[20:20 + n]); N = {x['name']: x for x in J['nodes'] if 'name' in x}
PAR = {J['nodes'][c].get('name'): x.get('name') for x in J['nodes'] for c in x.get('children', [])}
src = open(ROOT + '/tools/unity/game/handPoses.ts', encoding='utf-8').read()
FG = ('index', 'middle', 'ring', 'pinky'); nums = lambda s: [float(x) for x in re.findall(r'-?\d+\.?\d*', s)]
HINGE = dict((k, nums(v)) for k, v in re.findall(r'(\w+): \[([^\]]*)\]', re.search(r'const HINGE.*?= \{(.*?)\};', src).group(1))); SPREAD = dict(index=-9, middle=-2, ring=5, pinky=13); BEND = (32, 42, 26); RT = (14, 16)
unit = lambda v: v / np.linalg.norm(v)


def qm(q): x, y, z, w = unit(np.array(q, float)); return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def aa(ax, deg): a = np.radians(deg) / 2; return np.array([*(unit(np.array(ax, float)) * np.sin(a)), np.cos(a)])


def mul(a, b): return np.array([*(a[3] * b[:3] + b[3] * a[:3] + np.cross(a[:3], b[:3])), a[3] * b[3] - a[:3] @ b[:3]])


def vec(x, y, z): l = np.linalg.norm([x, y, z]); return np.array([0, 0, 0, 1.]) if l < 1e-6 else aa((x, y, z), l)


half = lambda q: unit(np.array([*(q if q[3] >= 0 else -q)[:3], abs(q[3]) + 1]))
ALL = sorted(set(N) & {f'{s}_{m}' for s in 'lr' for m in ['hand', 'forearm', 'wrist'] + [f'{f}{i}{h}' for f in FG + ('thumb',) for i in (1, 2, 3) for h in ('', 'h')]})


def joints(p, s):
    """posições das juntas da mão da web, no espaço da arma"""
    loc = {}; flip = lambda q: q * np.array([1, -1, -1, 1]) if s == 'l' else q
    def put(full, hf, q): q = flip(q); loc[full] = q; loc[hf] = half(q)
    put(f'{s}_forearm', f'{s}_wrist', vec(*p['wrist']))
    for f in FG:
        o = p[f]; put(f'{s}_{f}1', f'{s}_{f}1h', mul(aa((0, 0, 1), SPREAD[f] - o[0]), aa(HINGE[f], BEND[0] - o[1])))
        for i in (1, 2): put(f'{s}_{f}{i + 1}', f'{s}_{f}{i + 1}h', aa(HINGE[f], BEND[i] - o[1 + i]))
    t = p['thumb']; put(f'{s}_thumb1', f'{s}_thumb1h', vec(*t[:3]))
    for i in (0, 1): put(f'{s}_thumb{i + 2}', f'{s}_thumb{i + 2}h', aa(HINGE['thumb'], RT[i] - t[3 + i]))
    M = {}
    def g(nm):
        if nm in M: return M[nm]
        nd = N[nm]; T = np.eye(4)
        if nm == f'{s}_hand': T[:3, :3] = qm(p['turn']); T[:3, 3] = p['at']
        else: T[:3, :3] = qm(loc.get(nm, nd.get('rotation', (0, 0, 0, 1)))); T[:3, 3] = nd.get('translation', (0, 0, 0)); T = g(PAR[nm]) @ T
        M[nm] = T; return T
    r = {nm[2:]: g(nm)[:3, 3] for nm in ALL if nm[0] == s and not nm.endswith('h')}; dr = {f: g(f'{s}_{f}3')[:3, :3] for f in FG + ('thumb',)}
    return r, dr, M


def poses():
    for sec, tag in (('poses', 0), ('grenades', 0)):
        t = re.search(rf'// <{sec}>(.*?)// </{sec}>', src, re.S).group(1)
        for w, body in re.findall(r'^  (\w+): \{(.*?)^  \},', t, re.S | re.M):
            for k, v in re.findall(r'^    (\w+): \{(.*?)\},?$', body, re.M): yield w + '.' + dict(right='r', left='l', reload='m', spin='s')[k], v
    yield 'shield.l', re.search(r'SHIELD_POSE.*?= \{(.*?)\};', src).group(1)


Zm = np.diag([1, 1, -1.])


def arc(a, b): a, b = unit(a), unit(b); v = np.cross(a, b); K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]]); return np.eye(3) + K + K @ K / (1 + a @ b + 1e-9)


def frame(a, b): x = unit(a); z = unit(np.cross(x, b)); return np.stack([x, np.cross(z, x), z], 1)


def quat(m): w = np.sqrt(max(0, 1 + np.trace(m))) / 2; return np.array([m[2, 1] - m[1, 2], m[0, 2] - m[2, 0], m[1, 0] - m[0, 1], 4 * w * w]) / (4 * w) if w > .05 else quat_(m)


def quat_(m): w_, v = np.linalg.eigh(np.array([[m[0, 0] - m[1, 1] - m[2, 2], 0, 0, 0], [m[1, 0] + m[0, 1], m[1, 1] - m[0, 0] - m[2, 2], 0, 0], [m[2, 0] + m[0, 2], m[2, 1] + m[1, 2], m[2, 2] - m[0, 0] - m[1, 1], 0], [m[2, 1] - m[1, 2], m[0, 2] - m[2, 0], m[1, 0] - m[0, 1], np.trace(m)]]) / 3); return v[:, -1]


def rays(name, body):
    """Da pose: giro da palma, meio dos nós dos dedos, direção de cada falange e pulso, no espaço da arma."""
    p = {k: nums(v) for k, v in re.findall(r'(\w+): \[([^\]]*)\]', body)}; s = 'l' if name[-1] in 'lm' else 'r'; j, dr, M = joints(p, s); j = {k: Zm @ v for k, v in j.items()}; d = {}
    for f in ('thumb',) + FG:
        for i in (1, 2): d[f, i] = j[f'{f}{i + 1}'] - j[f'{f}{i}']
        # a ponta continua a dobra: gira a última falange com a junta 3; a malha já nasce com a ponta dobrada
        pm = Zm @ M[f'{s}_{f}2'][:3, :3] @ Zm; d3 = Zm @ M[f'{s}_{f}3'][:3, :3] @ Zm; rest = aa(HINGE[f], -(RT[1] if f == 'thumb' else BEND[2])); rest = qm(rest * np.array([1, -1, -1, 1]) if s == 'l' else rest)
        d[f, 3] = d3 @ Zm @ rest @ Zm @ pm.T @ (j[f'{f}3'] - j[f'{f}2'])
    return s, frame(j['middle1'] - j['hand'], j['index1'] - j['pinky1']), np.mean([j[f + '1'] for f in FG], 0), d


def read():
    b = open(BYTES, 'rb').read(); o = 8; r = {}
    for _ in range(struct.unpack_from('<i', b, 4)[0]): k = b[o]; nm = b[o + 1:o + 1 + k].decode(); o += 1 + k; r[nm] = (np.array(struct.unpack_from('<3f', b, o)), np.array(struct.unpack_from('<64f', b, o + 12)).reshape(16, 4)); o += 268
    return r


def body(have, name):
    """Medidas da mão do soldado, desfeitas de uma pegada pronta."""
    s, F, mid, d = rays(name, P[name]); at, q = have[name]; Rh = qm(q[0]); prev, k, dt = Rh, 0, {}
    for f in ('thumb',) + FG:
        prev = Rh
        for i in (1, 2, 3): k += 1; m = qm(q[k]); dt[f, i] = m.T @ prev.T @ unit(d[f, i]); prev = prev @ m
    return F.T @ Rh, Rh.T @ (mid - at), dt


def grip(name, hand):
    s, F, mid, d = rays(name, P[name]); turn, knob, dt = hand[s]; Rh = F @ turn; q = [quat(Rh)]
    for f in ('thumb',) + FG:
        prev = Rh
        for i in (1, 2, 3): cur = arc(prev @ dt[f, i], d[f, i]) @ prev; q.append(quat(prev.T @ cur)); prev = cur
    return mid - Rh @ knob, np.array(q)


P = dict(poses()); have = read(); hand = {s: body(have, 'carbine.' + s) for s in 'rl'}; far = [0, 0]
for nm, (at, q) in have.items():
    if nm in P and nm.split('.')[0] not in sys.argv[1:]: a, k = grip(nm, hand); e = np.abs(a - at).max() * 1000, 1 - np.abs((k * q).sum(1)).min(); far = [max(*v) for v in zip(far, e)]
print('conferência com as prontas: até %.3f mm e %.6f no giro' % tuple(far)); assert far[0] < .5 and far[1] < 1e-3
new = [k for k in P if k.split('.')[0] in sys.argv[1:]]; have.update({k: grip(k, hand) for k in new})
if new:
    with open(BYTES, 'wb') as w:
        w.write(struct.pack('<4si', b'DLG1', len(have)))
        for nm, (at, q) in have.items(): w.write(struct.pack('<B', len(nm)) + nm.encode() + struct.pack('<3f', *at) + np.asarray(q, '<f4').tobytes())
    print(len(have), 'pegadas; novas:', *new)
