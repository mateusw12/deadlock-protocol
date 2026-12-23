"""Clipes do Mesh2Motion no esqueleto dos soldados: anims.py <m2m.npz> <clips.bytes> [poses.npz]. Só numpy.
Cada osso guarda a rotação em relação ao pai com os eixos do personagem (repouso = identidade), já no sistema do Unity; assim o mesmo dado serve aos três portes."""
import sys, os, struct
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
import mh
from builds import BUILDS
FPS = 30
D = np.load(sys.argv[1]); SN = [str(x) for x in D['names']]; S0 = D['rest'].astype(float)
for i in range(len(S0)): S0[i, :3, :3] /= np.linalg.norm(S0[i, :3, :3], axis=0)
H = mh.Human(**BUILDS['scout']); Z = np.array([-1, -1, 1.]); BN = H.bones; PAR = [BN.index(H.parent[b]) if H.parent[b] else -1 for b in BN]
HEAD = {b: H.head[b] * Z for b in BN}; TAIL = {b: H.tail[b] * Z for b in BN}; sh = lambda b: S0[SN.index(b), :3, 3]
unit = lambda v: v / np.linalg.norm(v, axis=-1, keepdims=True)


def arc(a, b):
    a, b = unit(a), unit(b); v = np.cross(a, b); c = a @ b; K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]]); return np.eye(3) + K + K @ K / (1 + c)


def frame(a, b): x = unit(a); z = unit(np.cross(x, b)); return np.stack([x, np.cross(z, x), z], 1)


def rz(deg): a = np.radians(deg); return np.array([[np.cos(a), -np.sin(a), 0], [np.sin(a), np.cos(a), 0], [0, 0, 1]])


# alinhamento do repouso: o nosso (braços a 45 graus) até o deles (em T)
ALIGN = {b: np.eye(3) for b in BN}
for s in 'lr':
    for a, b in (('thigh', 'calf'), ('calf', 'foot'), ('upperarm', 'lowerarm'), ('lowerarm', 'hand')):
        prev = ALIGN[{'calf': 'thigh', 'lowerarm': 'upperarm'}.get(a, a) + '_' + s]; a, b = a + '_' + s, b + '_' + s; ALIGN[a] = arc(prev @ (HEAD[b] - HEAD[a]), sh(b) - sh(a)) @ prev
    f = lambda g: frame(g(f'middle_01_{s}') - g(f'hand_{s}'), g(f'index_01_{s}') - g(f'pinky_01_{s}'))
    ALIGN['hand_' + s] = f(sh) @ f(lambda b: HEAD[b]).T
    for n in ('thumb', 'index', 'middle', 'ring', 'pinky'):
        prev = ALIGN['hand_' + s]
        for i in (1, 2, 3):
            b = f'{n}_0{i}_{s}'; nx = f'{n}_0{i + 1}_{s}'; dt = (HEAD[nx] if i < 3 else TAIL[b]) - HEAD[b]; ds = (sh(nx) if i < 3 else S0[SN.index(f'{n}_04_leaf_{s}'), :3, 3]) - sh(b); prev = ALIGN[b] = arc(prev @ dt, ds) @ prev
LEG = lambda g: np.linalg.norm(g('thigh_l') - g('calf_l')) + np.linalg.norm(g('calf_l') - g('foot_l'))
RATIO = LEG(lambda b: HEAD[b]) / LEG(sh)
LEGS = ('pelvis', 'thigh', 'calf', 'foot', 'ball')


def retarget(src, rev=False, warp=0.):
    M = D[src].astype(float); M = M[::-1] if rev else M; R = M[:, :, :3, :3]; R = R / np.linalg.norm(R, axis=2, keepdims=True)
    G = {}
    for b in BN:
        i = SN.index(b); d = R[:, i] @ S0[i, :3, :3].T; G[b] = d @ ALIGN[b]
        if warp:
            k = 1. if b.rsplit('_', 1)[0] in LEGS or b in LEGS else dict(spine_01=.66, spine_02=.33).get(b, 0.); G[b] = rz(warp * k) @ G[b]
    p = SN.index('pelvis'); off = (M[:, p, :3, 3] - S0[p, :3, 3]) * RATIO
    return G, off


def fk(G, off):
    P = {}
    for b, q in zip(BN, PAR): P[b] = HEAD[b] + off if q < 0 else P[BN[q]] + np.einsum('fij,j->fi', G[BN[q]], HEAD[b] - HEAD[BN[q]])
    return P


def feet(G, off):
    """altura da sola de cada pé (calcanhar e ponta) e posição da ponta"""
    P = fk(G, off); r = {}
    for s in 'lr':
        heel = P['foot_' + s] + np.einsum('fij,j->fi', G['foot_' + s], np.array([0, .055, -HEAD['foot_' + s][2]])); toe = P['ball_' + s] + np.einsum('fij,j->fi', G['ball_' + s], np.array([0, -.06, -HEAD['ball_' + s][2]])); ball = P['ball_' + s] - [0, 0, HEAD['ball_' + s][2]]
        r[s] = heel, ball, toe
    return r


ROLL = {}
def clip(name, src, loop=False, rev=False, warp=0., move=False, cut=None, ground=True, twist=0.):
    G, off = retarget(src, rev, warp); F = len(off)
    if cut: a, b = cut; G = {k: v[a:b] for k, v in G.items()}; off = off[a:b]; F = len(off)
    f = feet(G, off); low = min(min(x[:, 2].min() for x in f[s]) for s in 'lr')
    if ground: off = off - [0, 0, low]; f = feet(G, off)
    sp, st, ang = 0., [-1., -1.], 0.
    if move:
        # a perna no chão anda para trás na velocidade do corpo
        vs = []; con = {}
        for s in 'lr':
            h = np.minimum(np.minimum(f[s][0][:-1, 2], f[s][1][:-1, 2]), f[s][2][:-1, 2]); c = h < .035
            for x in f[s][:2]: v = np.gradient(np.concatenate([x[-2:-1], x[:-1], x[:1]]), axis=0)[1:-1] * FPS; m = x[:-1, 2] < .03; vs += [v[m][:, :2]] if m.any() else []
            con[s] = c
        v = np.concatenate(vs); v = v[np.linalg.norm(v, axis=1) > .4 * np.percentile(np.linalg.norm(v, axis=1), 90)]; v = np.median(v, 0); sp = float(np.hypot(*v)); ang = np.degrees(np.arctan2(v[0], v[1]))
        n = F - 1
        strikes = {s: [i for i in range(n) if con[s][i] and not con[s][i - 1]] for s in 'lr'}; first = strikes['l'][0] if strikes['l'] else 0
        idx = (np.arange(n) + first) % n; idx = np.append(idx, idx[0]); G = {k: v_[idx] for k, v_ in G.items()}; off = off[idx]; st = [0., ((strikes['r'][0] - first) % n) / n if strikes['r'] else .5]
        print('%-10s %-15s %2d quadros  %.2f m/s  direção %4.0f  batidas %s' % (name, src, n, sp, ang, strikes))
    OUT.append(dict(name=name, loop=loop, speed=sp, dir=float(ang), steps=st, G=G, off=off))


OUT = []
clip('idle', 'rifle-idle', True); clip('idle_pistol', 'pistol-idle-aim', True); clip('idle_relax', 'idle-subtle', True)
W, L_, R_, Bk, Rn, Cr = 'rifle-walk', 'strafe-left', 'strafe-right', 'walk-backwards', 'rifle-run', 'crouch-walk'
kw = dict(loop=True, move=True)
for n, a in (('f', 0), ('fl', 45), ('fr', -45)): clip('walk_' + n, W, warp=a, **kw); clip('run_' + n, 'rifle-run', warp=a, **kw); clip('sprint_' + n, 'sprint', warp=a, **kw); clip('crouch_' + n, Cr, warp=a, **kw)
clip('walk_l', R_, **kw); clip('walk_r', L_, **kw)          # os nomes deles são de quem olha de frente
for n, a in (('b', 0), ('bl', -45), ('br', 45)): clip('walk_' + n, Bk, warp=a, **kw); clip('run_' + n, 'rifle-run', rev=True, warp=a, **kw); clip('crouch_' + n, Cr, rev=True, warp=a, **kw)
for n, a in (('l', 75), ('r', -75)): clip('run_' + n, 'rifle-run', warp=a, **kw); clip('sprint_' + n, 'sprint', warp=a, **kw); clip('crouch_' + n, Cr, warp=a, **kw)
clip('crouch_idle', 'crouch-idle', True)
clip('jump', 'jump-start'); clip('air', 'jump-air', True); clip('fall', 'freefall', True); clip('land', 'jump-land')
clip('fire', 'rifle-fire'); clip('reload', 'rifle-reload'); clip('reload_pistol', 'pistol-reload'); clip('draw', 'weapon-draw')
clip('slash', 'one-hand-slash-combo'); clip('stab', 'dagger-stab'); clip('throw', 'grenade-throw'); clip('throw_low', 'throw-ball'); clip('shield', 'idle-shield', True)
clip('work', 'fixing-kneeling'); clip('hit', 'hit-chest'); clip('hit_head', 'hit-head'); clip('dizzy', 'dizzy', True); clip('hurt', 'idle-hurt', True)
for n in 'abcd': clip('death_' + n, 'death-' + n)
clip('death_spin', 'death-spin-rm')


def quat(R):
    """matrizes (F,3,3) para quaternions xyzw"""
    m = R; t = np.stack([1 + m[:, 0, 0] - m[:, 1, 1] - m[:, 2, 2], 1 - m[:, 0, 0] + m[:, 1, 1] - m[:, 2, 2], 1 - m[:, 0, 0] - m[:, 1, 1] + m[:, 2, 2], 1 + m[:, 0, 0] + m[:, 1, 1] + m[:, 2, 2]], 1); i = t.argmax(1)
    a = np.stack([t[:, 0], m[:, 0, 1] + m[:, 1, 0], m[:, 0, 2] + m[:, 2, 0], m[:, 2, 1] - m[:, 1, 2]], 1); b = np.stack([m[:, 0, 1] + m[:, 1, 0], t[:, 1], m[:, 1, 2] + m[:, 2, 1], m[:, 0, 2] - m[:, 2, 0]], 1)
    c = np.stack([m[:, 0, 2] + m[:, 2, 0], m[:, 1, 2] + m[:, 2, 1], t[:, 2], m[:, 1, 0] - m[:, 0, 1]], 1); d = np.stack([m[:, 2, 1] - m[:, 1, 2], m[:, 0, 2] - m[:, 2, 0], m[:, 1, 0] - m[:, 0, 1], t[:, 3]], 1)
    q = np.stack([a, b, c, d])[i, np.arange(len(R))]; return unit(q)


# Blender (-Y frente, Z cima) para Unity (Z frente, Y cima): posição (-x, z, -y), rotação (x, -z, y, w)
w = open(sys.argv[2], 'wb'); s_ = lambda t: struct.pack('<B', len(t)) + t.encode()
w.write(struct.pack('<4sii', b'DLC1', len(BN), len(OUT))); poses = {}
for b, p in zip(BN, PAR): h = HEAD[b]; w.write(s_(b) + struct.pack('<h3f', p, -h[0], h[2], -h[1]))
for c in OUT: w.write(s_(c['name']) + struct.pack('<i?ffff', len(c['off']), c['loop'], c['speed'], c['dir'], *c['steps']))
tot = 0
for c in OUT:
    G, off = c['G'], c['off']; Q = np.zeros((len(off), len(BN), 4))
    for i, (b, p) in enumerate(zip(BN, PAR)):
        q = quat(G[b] if p < 0 else np.einsum('fji,fjk->fik', G[BN[p]], G[b])); q = np.stack([q[:, 0], -q[:, 2], q[:, 1], q[:, 3]], 1)
        for f in range(1, len(q)): q[f] *= 1 if q[f] @ q[f - 1] >= 0 else -1
        Q[:, i] = q
    o = np.stack([-off[:, 0], off[:, 2], -off[:, 1]], 1); w.write((np.clip(o, -3.9, 3.9) * 8192).round().astype('<i2').tobytes()); w.write((Q * 32767).round().astype('<i2').tobytes()); tot += len(off); poses[c['name']] = np.concatenate([np.concatenate([G[b][:, None] for b in BN], 1).reshape(len(off), -1), off], 1).astype(np.float32)
w.close(); print(len(OUT), 'clipes', tot, 'quadros', os.path.getsize(sys.argv[2]) // 1024, 'KB')
if len(sys.argv) > 3: np.savez_compressed(sys.argv[3], bones=np.array(BN), **poses)
