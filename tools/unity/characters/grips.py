"""Pegadas da versão web (tools/unity/game/handPoses.ts, ajustadas à mão por arma) no esqueleto dos soldados: grips.py <saida.bytes>. Só numpy.
Espaço da arma no Unity: x direita, y cima, z cano. Nomes: <arma>.r, <arma>.l, <arma>.m (mão no carregador), <granada>.r/.l, shield.l"""
import sys, os, re, json, struct
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
import mh
from builds import BUILDS
ROOT = os.path.normpath(os.path.join(mh.HERE, '..', '..', '..')); b = open(ROOT + '/tools/models/weapons/arms.glb', 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; J = json.loads(b[20:20 + n]); N = {x['name']: x for x in J['nodes'] if 'name' in x}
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


H = mh.Human(**BUILDS['scout']); C = np.array([[-1, 0, 0], [0, 0, 1], [0, 1, 0.]]) @ np.diag([-1, -1, 1.])       # MakeHuman (+Y frente) para o Unity (+Z frente), espelhando
C = np.array([[1, 0, 0], [0, 0, 1], [0, 1, 0.]]); HD = {k: C @ v for k, v in H.head.items()}; TL = {k: C @ v for k, v in H.tail.items()}; Zm = np.diag([1, 1, -1.])


def arc(a, b): a, b = unit(a), unit(b); v = np.cross(a, b); K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]]); return np.eye(3) + K + K @ K / (1 + a @ b + 1e-9)


def frame(a, b): x = unit(a); z = unit(np.cross(x, b)); return np.stack([x, np.cross(z, x), z], 1)


def quat(m): w = np.sqrt(max(0, 1 + np.trace(m))) / 2; return np.array([m[2, 1] - m[1, 2], m[0, 2] - m[2, 0], m[1, 0] - m[0, 1], 4 * w * w]) / (4 * w) if w > .05 else quat_(m)


def quat_(m): w_, v = np.linalg.eigh(np.array([[m[0, 0] - m[1, 1] - m[2, 2], 0, 0, 0], [m[1, 0] + m[0, 1], m[1, 1] - m[0, 0] - m[2, 2], 0, 0], [m[2, 0] + m[0, 2], m[2, 1] + m[1, 2], m[2, 2] - m[0, 0] - m[1, 1], 0], [m[2, 1] - m[1, 2], m[0, 2] - m[2, 0], m[1, 0] - m[0, 1], np.trace(m)]]) / 3); return v[:, -1]


R = []; tipd = {}
for name, body in poses():
    p = {k: nums(v) for k, v in re.findall(r'(\w+): \[([^\]]*)\]', body)}; s = name[-1] if name[-1] in 'lr' else 'l' if name[-1] == 'm' else 'r'; j, dr, M = joints(p, s); j = {k: Zm @ v for k, v in j.items()}
    kw = [f + '1' for f in FG]; km = [f'{f}_01_{s}' for f in FG]; Rh = frame(j['middle1'] - j['hand'], j['index1'] - j['pinky1']) @ frame(HD[f'middle_01_{s}'] - HD[f'hand_{s}'], HD[f'index_01_{s}'] - HD[f'pinky_01_{s}']).T
    at = np.mean([j[k] for k in kw], 0) - Rh @ (np.mean([HD[k] for k in km], 0) - HD[f'hand_{s}']); q = [quat(Rh)]
    for f in ('thumb',) + FG:
        prev = Rh
        for i in (1, 2, 3):
            a = f'{f}_0{i}_{s}'; dt = (HD[f'{f}_0{i + 1}_{s}'] if i < 3 else TL[a]) - HD[a]
            if i < 3: ds = j[f'{f}{i + 1}'] - j[f'{f}{i}']
            else:
                # a ponta continua a dobra: gira a última falange com a junta 3 da web
                pm = Zm @ M[f'{s}_{f}2'][:3, :3] @ Zm; d3 = Zm @ M[f'{s}_{f}3'][:3, :3] @ Zm; rest = aa(HINGE[f], -(RT[1] if f == 'thumb' else BEND[2])); rest = qm(rest * np.array([1, -1, -1, 1]) if s == 'l' else rest)
                seg = j[f'{f}3'] - j[f'{f}2']; ds = d3 @ Zm @ rest @ Zm @ pm.T @ seg          # a malha da web já nasce com a ponta dobrada
            cur = arc(prev @ dt, ds) @ prev; q.append(quat(prev.T @ cur)); prev = cur
    R.append((name, at, Rh.T @ (Zm @ (M[f'{s}_forearm'][:3, 3] - M[f'{s}_hand'][:3, 3])) if f'{s}_forearm' in M else np.zeros(3), q))
with open(sys.argv[1], 'wb') as w:
    w.write(struct.pack('<4si', b'DLG1', len(R)))
    for nm, at, fa, q in R: w.write(struct.pack('<B', len(nm)) + nm.encode() + struct.pack('<3f', *at) + np.array(q, '<f4').tobytes())
print(len(R), 'pegadas', os.path.getsize(sys.argv[1]), 'bytes', [r[0] for r in R][:8], R[0][1].round(3)); print('hierarquia', {k: PAR.get(k) for k in ('r_hand', 'r_wrist', 'r_forearm', 'r_index1', 'r_index1h', 'r_index2h', 'r_thumb1', 'r_thumb2')}, 'juntas', {k: v.round(3).tolist() for k, v in joints({k: nums(v) for k, v in re.findall(r'(\w+): \[([^\]]*)\]', dict(poses())['carbine.r'])}, 'r')[0].items() if k in ('hand', 'forearm', 'index1', 'index3', 'thumb3')})
