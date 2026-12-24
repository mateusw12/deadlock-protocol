"""Caimento da roupa por simulação: garment.py -- <função> <pasta de saída>. Grava <função>_cloth.npz com jaqueta e calça já dobradas."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bl import *
import mh
from builds import BUILDS
role, out = sys.argv[-2], sys.argv[-1]
H = mh.Human(**BUILDS[role])
sc = reset(); sc.frame_start, sc.frame_end = 1, 60
np.random.seed(dict(scout=3, heavy=5, marksman=8)[role])


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


Vb, Tb, _, _ = H.mesh('body')
body = mesh('body', Vb, Tb)
m = body.modifiers.new('s', 'SMOOTH'); m.factor = .5; m.iterations = 6       # apaga mamilo, umbigo e virilha
freeze(body)
body.modifiers.new('c', 'COLLISION'); body.collision.thickness_outer = .004; body.collision.cloth_friction = 8

# faces de quatro lados da camada auxiliar que o MakeHuman deixa para roupa
Q = np.array([f[0] for f in H.groups['helper-tights'] if len(f[0]) == 4])
V = H.V; W = {b: H.W[:, i] for i, b in enumerate(H.bones)}
print('pesos da camada', float(H.W[np.unique(Q)].sum(1).min()))


def along(P, a, b):
    a, b = H.head[a], H.head[b]; d = b - a; L = np.linalg.norm(d); return ((P - a) @ d) / (L * L)


arm = sum(W[b + s] for b in ('upperarm', 'lowerarm', 'hand') for s in ('_l', '_r'))
hand = np.maximum(along(V, 'lowerarm_l', 'hand_l') * (V[:, 0] < -.3), along(V, 'lowerarm_r', 'hand_r') * (V[:, 0] > .3))
hipz, anz, nkz = H.head['pelvis'][2], H.head['foot_l'][2], H.head['neck_01'][2]
hem, boot = hipz - .075, anz + .145


def cloth(name, keep, pin, grow, slack, frames, gravity=1., bend=.4):
    q = Q[keep[Q].all(1)]; ix, inv = np.unique(q, return_inverse=True)
    ob = mesh(name, V[ix], inv.reshape(q.shape)); me = ob.data
    vg = ob.vertex_groups.new(name='pin'); w = pin(V[ix])
    for i, x in enumerate(w):
        if x > .01: vg.add([i], float(x), 'REPLACE')
    s = ob.modifiers.new('s', 'SUBSURF'); s.levels = s.render_levels = 2
    d = ob.modifiers.new('d', 'DISPLACE'); d.strength = grow; d.mid_level = 0
    # irregularidade de alguns milímetros: sem ela as dobras saem em anéis perfeitos
    t = bpy.data.textures.new(name, 'CLOUDS'); t.noise_scale = .07; n = ob.modifiers.new('n', 'DISPLACE'); n.texture = t; n.strength = .010; n.mid_level = .5
    freeze(ob); ob.data.shade_smooth()
    c = ob.modifiers.new('cloth', 'CLOTH'); st, cs = c.settings, c.collision_settings
    st.quality = 7; st.mass = .25; st.air_damping = 2.
    st.tension_stiffness = st.compression_stiffness = 22; st.shear_stiffness = 9; st.bending_stiffness = bend; st.bending_damping = .6
    st.tension_damping = st.compression_damping = 6
    st.vertex_group_mass = 'pin'; st.pin_stiffness = 1.; st.shrink_min = -slack
    st.effector_weights.gravity = gravity
    cs.collision_quality = 3; cs.distance_min = .004; cs.use_self_collision = True; cs.self_distance_min = .003
    c.point_cache.frame_start, c.point_cache.frame_end = 1, frames
    for f in range(1, frames + 1): sc.frame_set(f)
    freeze(ob)
    s = ob.modifiers.new('sm', 'SMOOTH'); s.factor = .35; s.iterations = 2
    s = ob.modifiers.new('s', 'SUBSURF'); s.levels = 1
    freeze(ob); print(name, len(ob.data.vertices)); return ob


ringed = lambda x, a, b: 1 - smooth(a, b, x)
jk = (V[:, 2] > hem) & (hand < 1.02) & (V[:, 2] < nkz + .06)
pin_j = lambda P: np.clip(ringed(P[:, 2], hem + .015, hem + .05) * (np.abs(P[:, 0]) < .3) + smooth(nkz - .02, nkz + .01, P[:, 2])
                          + smooth(.93, .99, np.maximum(along(P, 'lowerarm_l', 'hand_l') * (P[:, 0] < -.3), along(P, 'lowerarm_r', 'hand_r') * (P[:, 0] > .3))), 0, 1)
pt = (V[:, 2] < hipz + .06) & (V[:, 2] > boot - .03) & (arm < .3) & (np.abs(V[:, 0]) < .34)
pin_p = lambda P: np.clip(smooth(hipz + .0, hipz + .035, P[:, 2]) + ringed(P[:, 2], boot, boot + .035), 0, 1)
FR = int(os.environ.get('FRAMES', 34))
B = BUILDS[role]
J = cloth('jacket', jk, pin_j, .010, .110 if role == 'scout' else .075, FR, bend=.25 if role == 'scout' else .4)
P = cloth('pants', pt, pin_p, .012, .110 if role == 'scout' else .085, FR, bend=.25 if role == 'scout' else .4)
r = {}
for n, o in (('jacket', J), ('pants', P)):
    v, t = arrays(o); q = np.array([p.vertices[:] for p in o.data.polygons]); r[n + '_v'], r[n + '_q'] = v, q
np.savez_compressed(f'{out}/{role}_cloth.npz', **r)
if '--shot' in sys.argv:
    shot(f'{out}/{role}_cloth', ('front', 'back', 'side', 'q'), (0, .05, .9), 1.9, (520, 760))
    shot(f'{out}/{role}_close', ('front', 'back', 'q'), (0, .05, 1.2), .9, (700, 700))
