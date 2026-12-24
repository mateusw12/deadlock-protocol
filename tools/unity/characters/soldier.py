"""Soldado completo: soldier.py -- <police|rust> <scout|heavy|marksman> <pasta com *_cloth.npz> <saída> <res> [preview]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from fit import *
import bpy, bmesh, forge
from forge import Part
from bl import mesh as bmesh_ob, freeze, reset
from body import Mat, rrect, webbing, pouch, mag_pouch, out_frame, lin
argv = sys.argv[sys.argv.index('--') + 1:]
TEAM, ROLE, CLOTH, OUT, RES = *argv[:4], int(argv[4]); PREVIEW = 'preview' in argv
POLICE, HEAVY, MARKS, SCOUT = TEAM == 'police', ROLE == 'heavy', ROLE == 'marksman', ROLE == 'scout'
reset(); B = Fit(ROLE); H, J, k, kh = B.H, B.J, B.k, B.kh
TEX = os.path.join(mh.CACHE, 'tex'); SYS = os.path.join(mh.CACHE, 'sys')

if POLICE:
    TOP, TOP2 = Mat('#1d2c50', .9, linen=1.), Mat('#131d36', .88, denim=1.)
    LEG = Mat('#1a2136', .9, denim=1.)
    VEST, VEST2 = Mat('#1f2229', .84, denim=.8, wear=.15), Mat('#282c35', .84, denim=.9)
    MARK, MARK2 = Mat('#e6e8e6', .5, wear=.15), Mat('#6fb4f0', .5)
    SHELL, HARD, RUB = Mat('#1e2b4a', .5, wear=.45), Mat('#26282d', .5, wear=.5), Mat('#1c1d20', .75, wear=.2)
    BOOT, GLOVE, LENS = Mat('#1d1d20', .6, leather=1., wear=.25), Mat('#212429', .8, linen=.6), Mat('#0f2438', .07)
    MASK = Mat('#1b1e25', .9, linen=.9)
else:
    TOP, TOP2 = Mat('#bf5518', .9, linen=1.), Mat('#7a3112', .88, denim=1.)
    LEG = Mat('#77603f', .92, denim=1.)
    VEST, VEST2 = Mat('#4a301c', .7, leather=.9, wear=.25), Mat('#5f4227', .8, leather=.7)
    MARK, MARK2 = Mat('#ead9b0', .85, linen=.6, wear=.4), Mat('#dc9a28', .85, linen=.8)
    SHELL, HARD, RUB = Mat('#8a3a18', .6, metal=.3, wear=.8), Mat('#3b3733', .5, metal=.4, wear=.8), Mat('#262321', .8, wear=.3)
    BOOT, GLOVE, LENS = Mat('#4a3120', .68, leather=1., wear=.35), Mat('#6b4c2e', .75, leather=.9), Mat('#5a2a08', .10)
    MASK = Mat('#3a2f27', .9, linen=.9)
TAG = dict(cloth=VEST2, flap=VEST, hard=HARD, mag=HARD if POLICE else RUB, tab=MARK2 if POLICE else RUB)
parts = []


def add(*a, **kw): parts.append(Part(*a, **kw)); return parts[-1]


def tag(s, **o): return [(f, {**TAG, **o}[t]) for f, t in s]


def subdiv(V, faces, lv, uv=None):
    ob = bmesh_ob('s', V, faces)
    if uv is not None: ob.data.uv_layers.new(name='u').data.foreach_set('uv', np.asarray(uv, F).ravel())
    m = ob.modifiers.new('s', 'SUBSURF'); m.levels = m.render_levels = lv; m.uv_smooth = 'NONE'; freeze(ob); me = ob.data
    v = np.empty(len(me.vertices) * 3, F); me.vertices.foreach_get('co', v); q = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', q)
    r = [v.reshape(-1, 3), q.reshape(-1, 4)]
    if uv is not None:
        u = np.empty(len(q) * 2, F); me.uv_layers[0].data.foreach_get('uv', u); X = np.zeros((len(r[0]), 2), F); X[q] = u.reshape(-1, 2); r.append(X)
    bpy.data.objects.remove(ob); return r


def image(path):
    im = bpy.data.images.load(path); im.colorspace_settings.name = 'Non-Color'; a = np.empty(im.size[0] * im.size[1] * 4, F); im.pixels.foreach_get(a); a = a.reshape(im.size[1], im.size[0], 4); bpy.data.images.remove(im); return a


def sample(a, uv):
    h, w = a.shape[:2]; x, y = uv[:, 0] * w - .5, uv[:, 1] * h - .5; i, j = np.floor(x).astype(int), np.floor(y).astype(int); f, g = (x - i)[:, None], (y - j)[:, None]
    c = lambda p, q: a[np.clip(q, 0, h - 1), np.clip(p, 0, w - 1)]
    return (c(i, j) * (1 - f) + c(i + 1, j) * f) * (1 - g) + (c(i, j + 1) * (1 - f) + c(i + 1, j + 1) * f) * g


def slin(c): return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)


# ============================================================ medidas do equipamento
G = .013 if HEAVY else 0.
ZT = J['clavicle_r'][2] - .012 * k                       # borda de cima do colete
ZB = J['spine_01'][2] + .010 * k                         # borda de baixo
ZW = J['pelvis'][2] + .062 * k                           # cinto
CX, torso = .112 * k, B.torso
band = lambda x, a, b, s=.012: smoothstep(a - s, a + s, x) * smoothstep(b + s, b - s, x)
armt = lambda P, sd: (P - J['upperarm_' + sd]) @ B.limbs['upperarm_' + sd].d
armside = lambda P: np.minimum(np.maximum(armt(P, 'l'), armt(P, 'r')), np.abs(P[:, 0]) - .160 * k)      # positivo no braço, negativo no tronco
belly = lambda P: np.abs(P[:, 0]) < .24 * k
d_up = lambda P, g: np.minimum(torso(P, g), B.vol(P, g))
SK = .10 * k                                              # bandoleira: desce do ombro esquerdo ao lado direito do cinto
sashu = lambda P, sg=1.: (P[:, 0] * sg + SK) * .82 + (P[:, 2] - ZT) * .57
near_ = lambda P, c, r_: np.exp(-(np.linalg.norm(P - c, axis=1) / r_) ** 2)
PIT = [J['upperarm_' + sd] + B.limbs['upperarm_' + sd].d * .035 * k - A(0, 0, .085 * k) for sd in 'lr']
pits = lambda P: np.maximum(near_(P, PIT[0], .085 * k), near_(P, PIT[1], .085 * k))
delts = lambda P: np.maximum(*(near_(P, J['upperarm_' + sd] + A(0, 0, .02), .12 * k) for sd in 'lr'))

# ============================================================ roupa
cl = np.load(os.path.join(CLOTH, f'{ROLE}_cloth.npz'))
Vj, Qj = cl['jacket_v'].astype(F), cl['jacket_q']; Vp, Qp = cl['pants_v'].astype(F), cl['pants_q']
tors = smoothstep(.03, -.03, armside(Vj))
Vj = ring_smooth(Vj, Qj, .5 * np.maximum(tors, .25 if POLICE else .05), 5 if POLICE else 28)
Vj = ring_smooth(Vj, Qj, .5 * np.clip(1.5 * np.maximum(pits(Vj), delts(Vj)), 0, 1), 45)          # ombro sem degrau, axila sem dobra funda
Vp = ring_smooth(Vp, Qp, .2, 2)
if POLICE or ROLE != 'marksman':
    m = band(Vj[:, 2], ZB - .01, ZT + .02, .02) * smoothstep(.03, -.05, armside(Vj)) if POLICE else np.zeros(len(Vj), F)
    Vj = B.press(Vj, m, .012)
Vj = B.press(Vj, band(Vj[:, 2], ZW - .026, ZW + .026, .02) * belly(Vj), .014); Vp = B.press(Vp, smoothstep(ZW - .075, ZW - .03, Vp[:, 2]) * belly(Vp), .012 if POLICE else .004)
for sd in 'lr':
    calf, kn, an = B.limbs['calf_' + sd], J['calf_' + sd], J['foot_' + sd]; s = (Vp[:, 0] > 0) == (sd == 'r')
    Vp = B.press(Vp, s * smoothstep(an[2] + .20, an[2] + .165, Vp[:, 2]), .008, lambda P: B.vol(P))                                    # para dentro da bota
    if POLICE: Vp = B.press(Vp, s * band(np.abs(Vp[:, 2] - kn[2] - .004), .044, .068, .034), .017, lambda P: B.vol(P))
if not POLICE and not MARKS:       # a bandoleira aperta a blusa
    Vj = B.press(Vj, smoothstep(.046, .024, np.abs(sashu(Vj))) * smoothstep(.02, -.02, armside(Vj)) * (Vj[:, 2] > ZW - .02), .014, lambda P: d_up(P, 0.))
if not POLICE:              # blusa por fora da calça
    z = smoothstep(ZW + .01, ZW - .03, Vj[:, 2]) * (np.abs(Vj[:, 0]) < .25 * k); d = sdf._chunk(lambda P: B.vol(P), Vj); i = np.nonzero((z > 0) & (d < .024))[0]; Vj[i] += grad(lambda P: B.vol(P), Vj[i], .004) * ((.024 - d[i]) * z[i])[:, None]
    Vp = B.press(Vp, smoothstep(J['pelvis'][2] - .125, J['pelvis'][2] - .075, Vp[:, 2]) * belly(Vp), .009, lambda P: B.vol(P))


def pocket(V, Q, limb, sg, ang, t0, w, h, amp=.009):
    """bolso com lapela por cima da dobra"""
    t, x, y = limb.coords(V); th = np.arctan2(x * np.sign(limb.s[0]) * sg, y); r = np.interp(np.clip(t, 0, 1), limb.pr[:, 0], limb.pr[:, 1]); u, v = (th - np.radians(ang)) * r, (t - t0) * limb.L
    a = rrect(u, v, 0, 0, w / 2, h / 2, .010); near = (V[:, 0] > 0) == (sg > 0); T = np.concatenate([Q[:, :3], Q[:, [0, 2, 3]]]); N = vnormals(V, T)
    in_ = near & (a < .004); S = ring_smooth(V, Q, .5 * (near & (a < .012)), 12); d = amp * smoothstep(.003, -.003, a) + .004 * smoothstep(.002, -.002, rrect(u, v, 0, -h * .33, w / 2 + .004, h * .17, .005)) - .0025 * np.exp(-(a / .0022) ** 2)
    V = np.where(in_[:, None], S, V) + N * (d * near)[:, None]; return V.astype(F), near & (a < .004)


for sg, sd in ((1, 'r'), (-1, 'l')):
    Vp, _ = pocket(Vp, Qp, B.limbs['thigh_' + sd], sg, 82, .62, .135 * k, .165 * k)
    if not HEAVY or not POLICE: Vj, _ = pocket(Vj, Qj, B.limbs['upperarm_' + sd], sg, 60, .47, .085 * k, .10 * k, .006)


def chart(C, N):
    """costuras: tronco, braços e pernas, cada um em frente e costas"""
    C = C.astype(F); W = B.near(C, 4); w = lambda n, s: sum(W[:, B.bi[b + '_' + s]] for b in n)
    lab = np.where(N[:, 1] > 0, 0, 1)
    for i, s in enumerate('lr'):
        for a, (lo, up) in enumerate((('upperarm', 'lowerarm'), ('thigh', 'calf'))):
            ref = np.where((B.limbs[lo + '_' + s].coords(C)[0] < 1), B.limbs[lo + '_' + s].coords(C)[2], B.limbs[up + '_' + s].coords(C)[2])
            lab = np.where(w((lo, up, 'hand' if a == 0 else 'foot'), s) > .5, 2 + i * 2 + a * 4 + (ref < 0), lab)
    return lab.astype(int)


def seam_line(at, d, w=.0022, k_=.55): at['col'] *= (1 - k_ * np.exp(-(d / w) ** 2))[:, None]


def tint(at, w, m, rough=None):
    w = np.clip(w, 0, 1)[:, None]; at['col'][:] = at['col'] * (1 - w) + A(*m['col']) * w
    if rough: at['rough'][:] = at['rough'] * (1 - w[:, 0]) + rough * w[:, 0]


def sleeve(P, sd):
    """altura ao longo do braço (0 a 1) e do antebraço, e onde a manga é daquele lado"""
    s = (P[:, 0] > 0) == (sd == 'r'); return B.limbs['upperarm_' + sd].coords(P)[0], B.limbs['lowerarm_' + sd].coords(P)[0], s & (armt(P, sd) > .02) & (np.minimum(B.limbs['upperarm_' + sd](P), B.limbs['lowerarm_' + sd](P)) < .075)


BANDS = ((.71, .80, MARK), (.80, .845, MARK2)) if POLICE else ((.30, .36, MARK), (.74, .80, MARK))
CUFF, YOKE, HEM = .86 if POLICE else .80, ZT - .060 * k, ZW - .045
step = lambda x, a: (x > a).astype(F)


def jpaint(P, N, at):
    z, a = P[:, 2], armside(P); at['ao'][:] = np.maximum(at['ao'], np.clip(.80 * pits(P) * 1.4, 0, .80))
    for sd in 'lr':
        t, f, on = sleeve(P, sd); tint(at, on * step(f, CUFF), TOP2)
        for lo, hi, m in BANDS: tint(at, on * step(t, lo) * step(hi, t), m, .5 if POLICE else None)
    b = a < .02; at['col'][(np.abs(P[:, 0]) < .27) & (z < HEM)] = TOP2['col']
    if not POLICE: tint(at, b * step(z, YOKE), TOP2); None if HEAVY else emblem(P, at)          # as duas bandoleiras do pesado já cruzam ali
    seam_line(at, np.where((P[:, 1] > 0) & b, np.abs(P[:, 0]) - .004, 1), .0025); at['col'][b & (np.abs(P[:, 0]) < .0028) & (P[:, 1] > 0)] = HARD['col']


def jlines():
    L_ = [lambda P: P[:, 2] - HEM, lambda P: np.abs(P[:, 0]) - .0028]
    for sd in 'lr':
        ll = lambda P, v, sd=sd: np.where(sleeve(P, sd)[2], v(P, sd), 1.); up, fo = B.limbs['upperarm_' + sd].L, B.limbs['lowerarm_' + sd].L
        L_.append(lambda P, ll=ll, fo=fo: ll(P, lambda P, s: (sleeve(P, s)[1] - CUFF) * fo))
        for t0 in sorted({b[0] for b in BANDS} | {b[1] for b in BANDS}): L_.append(lambda P, ll=ll, t0=t0, up=up: ll(P, lambda P, s: (sleeve(P, s)[0] - t0) * up))
    return L_ if POLICE else L_ + [lambda P: np.where(armside(P) < .06, P[:, 2] - YOKE, 1.), lambda P: np.where(P[:, 2] > YOKE - .02, armside(P) - .02, 1.)] + ([] if HEAVY else EMB)


ER = .088 * k; exz = lambda P: (P[:, 0], P[:, 2] - (ZT - .175 * k)); behind = lambda P, v: np.where((P[:, 1] < -.02) & (np.abs(P[:, 0]) < .15), v, 1.)
ebar = lambda P: (lambda x, z: np.minimum(np.abs(x + z), np.abs(x - z)) * .7071 - .0125 * k)(*exz(P)); erad = lambda P: np.hypot(*exz(P))
EMB = [lambda P: behind(P, erad(P) - ER), lambda P: behind(P, np.where(erad(P) < ER * .9, ebar(P), 1.)), lambda P: behind(P, erad(P) - ER * .78)]


def emblem(P, at):
    """X num disco, o mesmo do boné, nas costas"""
    d = behind(P, erad(P)); at['col'][d < ER] = MARK['col']; at['col'][(d < ER * .78) & (ebar(P) < 0)] = TOP2['col']


def ppaint(P, N, at):
    for sd in 'lr':
        s = (P[:, 0] > 0) == (sd == 'r'); t, x, y = B.limbs['thigh_' + sd].coords(P); side = np.abs(y) + 1e3 * (np.sign(x * np.sign(B.limbs['thigh_' + sd].s[0])) != (1 if sd == 'r' else -1))
        seam_line(at, np.where(s & (t > .08), side, 1), .002, .45)
        kz = J['calf_' + sd][2]
        if not POLICE: at['col'][s & (np.abs(P[:, 2] - kz) < .085) & (P[:, 1] > J['calf_' + sd][1] + .02)] = A(*LEG['col']) * .72   # reforço do joelho
    if POLICE: at['col'][(np.abs(P[:, 2] - ZW + .05) < .003)] *= .5


def jrig(V, T, W):
    """Axila com pesos bem espalhados; o pano debaixo de alça e bandoleira anda junto com elas."""
    m = np.clip(1.6 * pits(V), 0, 1)[:, None]; W = W * (1 - m) + smooth_w(W, T, 30) * m
    if MARKS: s = np.zeros(len(V), F)
    elif POLICE: s = band(np.abs(V[:, 0]), CX - .045, CX + .045, .015) * smoothstep(ZT - .09, ZT - .04, V[:, 2])
    else: s = smoothstep(.055, .025, np.abs(sashu(V))) * (V[:, 2] > ZW)
    s = (s * smoothstep(.02, -.03, armside(V)))[:, None]; return (W * (1 - s) + TW(V) * s) if s.any() else W


under_vest = lambda P: np.maximum(np.maximum(torso(P, .020), armside(P) + .055), np.maximum(ZB + .02 - P[:, 2], P[:, 2] - ZT + .105))
jw, pw = B.near, B.near
if not POLICE:       # barra reta, acima de onde a calça passa por cima; os punhos ficam mais altos
    ob = bmesh_ob('c', Vj, Qj); bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-5, plane_co=(0, 0, ZW - .098), plane_no=(0, 0, -1), clear_outer=True)
    bmesh.ops.triangulate(bm, faces=bm.faces); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS'); bm.verts.index_update()
    Vj, Qj = np.array([v.co for v in bm.verts], F), np.array([[v.index for v in f.verts] for f in bm.faces], np.int32); bm.free(); bpy.data.objects.remove(ob)
Wm = lambda V, T, it=3: smooth_w(B.near(V, 8), T, it)
add('jacket', mesh=(Vj, Qj), mat=TOP, tris=4600, chart=chart, paint=jpaint, lines=jlines(), rig=jrig, cull=[under_vest, lambda P: P[:, 2] - ZW + .012] if POLICE else [], margin=0., ws=3, cage=.016, uv=1.)
add('pants', mesh=(Vp, Qp), mat=LEG, tris=3600, chart=chart, paint=ppaint, ws=3, cage=.016)

# ============================================================ cabeça
skin = image(os.path.join(SYS, 'skins', *{('police', 'scout'): ('young_caucasian_male', 'young_lightskinned_male_diffuse.png'), ('police', 'heavy'): ('middleage_caucasian_male', 'middleage_lightskinned_male_diffuse.png'),
              ('police', 'marksman'): ('young_african_male', 'young_darkskinned_male_diffuse.png'), ('rust', 'scout'): ('young_african_male', 'young_darkskinned_male_diffuse.png'),
              ('rust', 'heavy'): ('middleage_caucasian_male', 'middleage_lightskinned_male_diffuse.png'), ('rust', 'marksman'): ('middleage_asian_male', 'middleage_lightskinned_male_diffuse2.png')}[TEAM, ROLE]))
wh = H.W[:, B.bi['head']] + H.W[:, B.bi['neck_01']]
fq = [f for f in H.groups['body'] if len(f[0]) == 4 and all(wh[i] > .25 for i in f[0])]
ix, inv = np.unique([f[0] for f in fq], return_inverse=True); Vh, Qh, Uh = subdiv(H.V[ix], inv.reshape(-1, 4), 2, H.uv[np.array([f[1] for f in fq])])
FACE = Mat((.5, .5, .5), .52)
GAITER = (POLICE and MARKS) or (not POLICE and SCOUT)     # tecido cobrindo nariz e boca
GAITZ = lambda q: -.026 - .020 * smoothstep(.06, -.02, q[:, 1])
BALA = POLICE and (MARKS or HEAVY)                        # touca inteira


def shut_mouth(V, Q, U):
    """Tira lábios e boca por dentro e fecha o vão com uma grade: o tecido passa reto."""
    q = B.hd(V); cz = -.072; dead = (np.hypot(q[:, 0] / .040, (q[:, 2] - cz) / .023) < 1) & (q[:, 1] > .02); Q = Q[~dead[Q].any(1)]
    lab = np.arange(len(V))
    while True:                # só a peça maior fica; a boca de dentro vai embora
        m = lab.copy(); np.minimum.at(m, Q.ravel(), np.repeat(lab[Q].min(1), 4)); m = m[m]
        if (m == lab).all(): break
        lab = m
    k_, n = np.unique(lab[Q[:, 0]], return_counts=True); Q = Q[lab[Q[:, 0]] == k_[n.argmax()]]
    E = np.concatenate([Q[:, [a, (a + 1) % 4]] for a in range(4)]); have = {(a, b) for a, b in E.tolist()}; nx = {b: a for a, b in have if (b, a) not in have}; best = None
    while nx:
        a = next(iter(nx)); loop = []
        while a in nx: loop.append(a); a = nx.pop(a)
        d = np.linalg.norm(q[loop].mean(0) - A(0, .09, cz)); best = min(best, (d, loop), key=lambda t: t[0]) if best else (d, loop)
    L = np.array(best[1]); n = len(L); assert n % 2 == 0 and best[0] < .04, (n, best[0])
    # grade entre os quatro lados do vão (Coons)
    u = q[L]; ang = np.arctan2(u[:, 2] - cz, u[:, 0] / 1.8); L = np.roll(L, -int(np.abs(ang + 2.4).argmin())); u = q[L]
    a = n // 4; b = n // 2 - a; id_ = np.zeros((b + 1, a + 1), np.int64); k_ = lambda t: np.asarray(t) % n
    id_[0] = k_(np.arange(a + 1)); id_[:, a] = k_(a + np.arange(b + 1)); id_[b] = k_(2 * a + b - np.arange(a + 1)); id_[:, 0] = k_(n - np.arange(b + 1)); T, R_ = np.meshgrid(np.linspace(0, 1, a + 1), np.linspace(0, 1, b + 1)); T, R_ = T[..., None], R_[..., None]
    e0, e1, f0, f1 = u[id_[0]][None], u[id_[b]][None], u[id_[:, 0]][:, None], u[id_[:, a]][:, None]
    w = (1 - R_) * e0 + R_ * e1 + (1 - T) * f0 + T * f1 - (1 - T) * (1 - R_) * u[id_[0, 0]] - T * (1 - R_) * u[id_[0, a]] - (1 - T) * R_ * u[id_[b, 0]] - T * R_ * u[id_[b, a]]; w = w[1:-1, 1:-1].reshape(-1, 3)
    G_ = L[id_]; G_[1:-1, 1:-1] = len(V) + np.arange((a - 1) * (b - 1)).reshape(b - 1, a - 1); V2 = [V, (w * B.kh + B.O).astype(F)]; Q2 = [Q, np.stack([G_[:-1, :-1], G_[:-1, 1:], G_[1:, 1:], G_[1:, :-1]], -1).reshape(-1, 4)]
    V, Q = np.concatenate(V2), np.concatenate(Q2).astype(np.int32); U = np.concatenate([U, np.repeat(U[L].mean(0)[None], len(V) - len(U), 0)]); ix, inv = np.unique(Q, return_inverse=True); return V[ix].astype(F), inv.reshape(-1, 4).astype(np.int32), U[ix]


def hpaint(P, N, at):
    q = B.hd(P); x, y, z = np.abs(q[:, 0]), q[:, 1], q[:, 2]; at['col'][:] = slin(sample(skin, at['X'][0])[:, :3]) * .88; at['rough'][:] = .50 + .06 * noise(P, .004, 2)
    # sobrancelha
    by = .0205 + .0045 * np.sin(np.clip((x - .012) / .040, 0, 1) * 2.4) - .002; hw_ = .0042 * np.sqrt(np.clip(1 - ((x - .030) / .023) ** 2, 0, 1)) + 1e-5
    hair = smoothstep(1.15, .55, np.abs(z - by) / hw_) * (np.abs(x - .030) < .023) * (y > .05) * (.72 + .5 * noise(q * A(1, 1, .35) + A(0, 0, 0), .0016, 4)); at['col'][:] = at['col'] * (1 - np.clip(hair, 0, .92))[:, None] + lin('#1d140e') * np.clip(hair, 0, .92)[:, None]
    if not POLICE and HEAVY:       # barba
        b = smoothstep(-.036, -.052, z - .35 * (x - .02)) * smoothstep(.02, .045, y + .4 * (z + .06) * 0) * (z > -.135) * (1 - np.exp(-((x / .024) ** 2 + ((z + .063) / .008) ** 2)) * 1.0); b = b * (.75 + .45 * noise(P * A(1, 1, .4), .0022, 6)); b = np.clip(b, 0, .93)[:, None]
        at['col'][:] = at['col'] * (1 - b) + lin('#2a1b12') * b; at['rough'][b[:, 0] > .4] = .85
    cov = np.zeros(len(P), bool)
    if BALA: cov = ~((np.abs(z - .003) < .024 - .18 * np.maximum(x - .042, 0)) & (x < .062) & (y > .03))
    elif GAITER: cov = z < GAITZ(q)
    m = MASK if POLICE else MARK2; at['col'][cov] = m['col']; at['rough'][cov] = .92; at['tex'][cov] = m['tex']
    at['dirt'][~cov] = .12 if POLICE else .40


if BALA or GAITER:         # tecido por cima do rosto: engrossa, alisa boca e narinas
    Vh, Qh, Uh = shut_mouth(Vh, Qh, Uh)
    q = B.hd(Vh); x, z = np.abs(q[:, 0]), q[:, 2]
    c = 1 - smoothstep(.030, .022, np.abs(z - .003)) * (q[:, 1] > .03) * smoothstep(.066, .058, x) if BALA else smoothstep(.004, -.004, z - GAITZ(q))
    S = ring_smooth(Vh, Qh, .5 * c, 260); T_ = np.concatenate([Qh[:, :3], Qh[:, [0, 2, 3]]]); N_ = vnormals(S, T_)
    fold = .0016 * fbm(Vh * A(1, 1, 2.2), .022, 3) + .0022 * np.sin(z * 260 + 3 * noise(Vh, .05, 2)) * smoothstep(-.09, -.12, z)
    Vh = (S + N_ * (c * (.0045 + fold))[:, None]).astype(F)
hcull = []
add('head', mesh=(Vh, Qh, Uh), mat=FACE, tris=2100 if not (POLICE and HEAVY) else 500, weight=B.only('head', 'neck_01', 'spine_03', 'clavicle_l', 'clavicle_r'), paint=hpaint, lines=[lambda P: B.hd(P)[:, 2] - GAITZ(B.hd(P))] if GAITER else (), uv=1.7, cage=.006, cull=hcull, margin=.002, smooth=80, ws=1,
    chart=lambda C, N: np.where(B.hd(C)[:, 1] > .012, 0, 100 + 1 * (C[:, 0] > 0)))
if not (POLICE and HEAVY):
    for s, sg in (('r', 1), ('l', -1)):
        ec = B.eye * A(sg, 1, 1); er = .0148 * kh
        fe = lambda P, ec=ec: np.linalg.norm(P - ec, axis=1) - er

        def epaint(P, N, at, ec=ec):
            r = np.hypot(P[:, 0] - ec[0], P[:, 2] - ec[2]) / kh * (1 + 0 * P[:, 1]); f = P[:, 1] > ec[1]; th = np.arctan2(P[:, 0] - ec[0], P[:, 2] - ec[2])
            at['col'][:] = lin('#cfc6bd'); i = f & (r < .0059); at['col'][i] = (A(*lin('#5b3a20')) * (.8 + .5 * noise(np.stack([th * 9, r * 300, 0 * r], 1), 1., 3))[:, None])[i]
            at['col'][f & (np.abs(r - .0059) < .0006)] = lin('#1c120b'); at['col'][f & (r < .0026)] = (.004, .004, .004); at['dirt'][:] = 0; at['ao'][:] = .55 + .45 * smoothstep(.0085, .002, np.abs(P[:, 2] - ec[2]) / kh)
            at['rough'][:] = .12; at['cav'][:] = .5
            hl = f & (np.hypot(P[:, 0] - ec[0] - .0016, P[:, 2] - ec[2] - .0022) < .0009); at['col'][hl] = (.7, .7, .7)
        add('eye' + s, [(fe, Mat('#ffffff', .12))], ec - .02, ec + .02, 90, vox=.0008, weight='head', paint=epaint, uv=1.4, cage=.003, cull=[lambda P, ec=ec: P[:, 1] - ec[1] - .001], margin=0.)

# ============================================================ mãos
wa = H.W; hidx = [i for b, i in B.bi.items() if b.split('_')[0] in ('hand',) + forge.FINGERS]
for sd, sg in (('l', -1), ('r', 1)):
    la = J['lowerarm_' + sd]; hd_ = J['hand_' + sd]; dl = norm(hd_ - la); s = (H.V - hd_) @ dl
    keep = (s > -.055) & (H.V[:, 0] * sg > .3) & (wa[:, [B.bi['hand_' + sd], B.bi['lowerarm_' + sd]] + [i for b, i in B.bi.items() if b.split('_')[0] in forge.FINGERS and b.endswith(sd)]].sum(1) > .5)
    fq = [f[0] for f in H.groups['body'] if len(f[0]) == 4 and keep[f[0]].all()]; ix, inv = np.unique(fq, return_inverse=True)
    Vg, Qg = subdiv(H.V[ix], inv.reshape(-1, 4), 2); Vg = ring_smooth(Vg, Qg, .4, 4); T_ = np.concatenate([Qg[:, :3], Qg[:, [0, 2, 3]]]); N_ = vnormals(Vg, T_)
    kn = [J[f'{f}_01_{sd}'] for f in forge.FINGERS[1:]]; mid = np.mean(kn, 0); palm = norm(np.cross(kn[0] - kn[3], mid - hd_)) * (1 if sd == 'r' else -1); back = palm if (N_[np.linalg.norm(Vg - mid, axis=1).argmin()] @ palm) * 0 + palm[2] > 0 else -palm
    up = N_ @ back; t = (Vg - hd_) @ dl
    kd = np.min([np.linalg.norm(Vg - c - back * .012, axis=1) for c in kn], 0); guard = smoothstep(.019, .015, kd) * smoothstep(.0, .5, up)
    cuff = smoothstep(-.012, -.020, t); wr = Vg + N_ * (.0024 + .0045 * guard + .0035 * cuff - .0012 * np.exp(-((t + .014) / .003) ** 2) + .0008 * fbm(Vg, .018, 5) - .0010 * np.exp(-((np.abs(up)) / .10) ** 2))[:, None]

    def gpaint(P, N, at, kn=kn, back=back, hd_=hd_, dl=dl):
        up = N @ back; kd = np.min([np.linalg.norm(P - c - back * .012, axis=1) for c in kn], 0); g = (kd < .0185) & (up > .2); m = HARD if POLICE else VEST2
        at['col'][g] = m['col']; at['rough'][g] = m['rough']; at['tex'][g] = m['tex']; at['wear'][g] = .5
        p = up < -.25; at['col'][p] = A(*GLOVE['col']) * .6; at['tex'][p] = (0, 0, 0, 1); at['rough'][p] = .62; t = (P - hd_) @ dl; at['col'][t < -.018] = VEST['col']; at['dirt'][:] *= .4
    add('glove' + sd.upper(), mesh=(wr.astype(F), Qg), mat=GLOVE, tris=1150, paint=gpaint, uv=1.35, cage=.005, ws=1, smooth=80, chart=lambda C, N, back=back: np.where(N @ back > 0, 0, 1))

# ============================================================ botas
old_b = old.Body.__new__(old.Body)
for sd, sg in (('l', -1), ('r', 1)):
    an, ba, kn = J['foot_' + sd], J['ball_' + sd], J['calf_' + sd]; dr = ba - an; yaw = -np.degrees(np.arctan2(dr[0], dr[1])); R = rot((0, 0, 1), yaw + 9 * sg)          # a bota antiga já vem 9 graus para fora
    old_b.J = {'foot_' + sd: A(0, -.012, .10), 'shin_' + sd: A(*((R.T @ (kn - an)))) + A(0, -.012, .10)}
    big = 1.06 * k; u, so, la = old_b.boot(sd, .235, 1.)
    to = lambda P, an=an, R=R, big=big: ((P - A(an[0], an[1] - .006, 0)) @ R / A(big, big, 1) + A(0, -.012, 0)).astype(F)
    c = A(an[0], an[1] + .07, .12)
    add('boot' + sd.upper(), [(lambda P, u=u, to=to: u(to(P)), BOOT), (lambda P, f=so, to=to: f(to(P)), RUB), (lambda P, f=la, to=to: f(to(P)), VEST)], c - A(.15, .24, .13), c + A(.15, .24, .16), 1150, vox=.0022, weight=B.boot_w(sd), cage=.007)

# ============================================================ equipamento
TW = B.only('pelvis', 'spine_01', 'spine_02', 'spine_03'); CH = B.only('spine_02', 'spine_03')
rc = lambda x, z, g: raycast(lambda P: torso(P, g), (x, .5, z), (0, -1, 0))
clothv = lambda P, g: B.vol(P, g)


def panel(P, grow, z0, z1, hx, cut, front):
    x, z = np.abs(P[:, 0]), P[:, 2]; r = rrect(P[:, 0], z, 0, (z0 + z1) / 2, hx, (z1 - z0) / 2, .022)
    r = smax(r, .125 * k - np.hypot(x - hx - .055, (z - z1 + .045) * .8), .012); neck = np.hypot(P[:, 0], (z - z1 - .012) * .9) - cut
    return smax(smax(smax(torso(P, grow), r, .012), -neck, .012), -P[:, 1] if front else P[:, 1], .012)


def shoulder_strap(P, g, w, z0): return smax(smax(smax(clothv(P, .012 + g), -clothv(P, .006), .003), np.abs(np.abs(P[:, 0]) - CX) - w, .005), z0 - P[:, 2], .005)


stitch = lambda P, z, w=.0022: DET[0] * .0022 * np.exp(-((P[:, 2] - z) / w) ** 2)
if POLICE:
    HX = (.150 + (.014 if HEAVY else 0)) * k; ZM = (ZT + ZB) / 2; ZF = ZT - .115 * k; ZK = ZT - .085 * k
    front = lambda P: panel(P, .034 + G, ZB, ZT, HX, .070 * k, True) - webbing(P, ZB + .02, ZF - .035, HX - .02) - .002 * fbm(P, .07, 4) + stitch(P, ZT - .02)
    back = lambda P: panel(P, .034 + G, ZB, ZT + .035, HX + .004, .066 * k, False) - webbing(P, ZB + .02, ZK - .05, HX - .02) - .002 * fbm(P, .07, 6)
    cum = lambda P: smax(smax(torso(P, .026 + G) - webbing(P, ZB + .035, ZM + .03, 1.), np.abs(P[:, 2] - ZB - .082 * k) - .068 * k, .006), armside(P) + .03, .01)
    shl = lambda P: shoulder_strap(P, .014 + G * .5, .027, ZT - .055)
    plF = lambda P: smax(smax(torso(P, .0405 + G), rrect(P[:, 0], P[:, 2], 0, ZF, .112, .030, .005), .003), -P[:, 1], .01)
    plB = lambda P: smax(smax(torso(P, .0405 + G), rrect(P[:, 0], P[:, 2], 0, ZK, .135, .040, .005), .003), P[:, 1], .01)
    TXT = np.load(os.path.join(HERE, '..', '..', 'blender', 'enemies', 'policia.npy'))

    def letter(P, N, at):
        for sg, cz, hw, hh in ((-1, ZF, .098, .0245), (1, ZK, .120, .0305)):
            u, v = P[:, 0] * sg / hw * .5 + .5, .5 - (P[:, 2] - cz) / hh * .5; m = (P[:, 1] * sg < 0) & (u > 0) & (u < 1) & (v > 0) & (v < 1) & (torso(P, .037 + G) > 0)
            i = np.nonzero(m)[0][TXT[(v[m] * TXT.shape[0]).astype(int), (u[m] * TXT.shape[1]).astype(int)] > 127]
            at['col'][i] = MARK['col']; at['rough'][i] = .55; at['tex'][i] = 0; at['wear'][i] = 0
        b = np.abs(P[:, 2] - (ZB + .024)) < .009; at['col'][b] = MARK['col']; at['rough'][b] = .45; at['tex'][b] = 0
    add('vest', [(front, VEST2), (back, VEST2), (cum, VEST), (shl, VEST), (plF, VEST), (plB, VEST)], (-.30 * k, -.30, ZB - .04), (.30 * k, .32, ZT + .13), 3300, vox=.0020, weight=TW, cull=[lambda P: B.vol(P, .004)], margin=0., paint=letter, lines=[lambda P: np.abs(P[:, 2] - (ZB + .024)) - .009], uv=1.1, cage=.008)
    p, n = raycast(lambda P: np.minimum(torso(P, .034 + G), clothv(P, .022)), (-.115 * k, .5, ZT - .020), (0, -1, 0)); R = out_frame(norm(A(n[0], n[1], .2 * n[2])))
    add('radio', [(lambda P, p=p, n=n, R=R: box(P, p + n * .012, (.022, .015, .034), .006, R), HARD), (lambda P, p=p, n=n: capsule(P, p + n * .010 + A(-.014, 0, .03), p + n * .004 + A(-.024, -.014, .125), .0040, .003), RUB), (lambda P, p=p, n=n: cylinder(P, p + n * .026 + A(.0, 0, .008), n, .010, .002, .001), RUB)], p - .1, p + .17, 330, vox=.0016, weight=CH, cage=.005)
    xs = (-.078, 0, .078) if not HEAVY else (-.114, -.038, .038, .114)
    for i, x in enumerate(xs):
        p, n = rc(x * k, ZB + .085 * k, .034 + G); n = norm(A(n[0] * .8, n[1], 0)); add(f'mag{i}', tag(mag_pouch(p + n * .012, out_frame(n), .070 * k, .125 * k, .032)), p - .13, p + .13, 300, vox=.0017, weight=TW, cage=.005)
else:
    # bandoleira cruzada, cinto de cartuchos no pesado, colete de couro aberto no batedor
    def sash(P, sg, w, g=.023): u = sashu(P, sg); return smax(smax(smax(d_up(P, g), -d_up(P, g - .009), .002), np.abs(u) - w, .004), np.maximum(ZW + .01 - P[:, 2], np.abs(P[:, 0]) - .20 * k), .004)
    if not MARKS:
        s = [(lambda P: sash(P, 1, .024), VEST)]
        if HEAVY:
            def shells(P): u = (-P[:, 0] + .10 * k) * .82 + (P[:, 2] - ZT) * .57; v = ((P[:, 0] + .10 * k) * .57 + (P[:, 2] - ZW) * .82) % .019 - .0095; return smax(np.hypot(v, d_up(P, .027) + .002) - .0072, np.maximum(np.abs(u) - .031, np.maximum(-P[:, 1] + .02, ZW + .03 - P[:, 2])), .003)
            s += [(lambda P: sash(P, -1, .026), VEST), (shells, Mat('#b98a3a', .35, metal=.85, wear=.4))]
        add('sling', s, (-.32, -.30, ZW - .05), (.32, .32, ZT + .14), 1500 if HEAVY else 900, vox=.0021, weight=TW, cage=.006)

belt = lambda P: smax(torso(P, .026) - .0012 * DET[0] * (np.abs(((P[:, 0] + 1) % .03) - .015) < .002), np.abs(P[:, 2] - ZW) - .022, .004)
by = float(raycast(belt, (0, .5, ZW), (0, -1, 0))[0][1])
add('belt', [(belt, VEST), (lambda P: box(P, (0, by + .002, ZW), (.028, .009, .021), .005), HARD)], (-.26 * k, -.26, ZW - .05), (.26 * k, .28, ZW + .05), 620, vox=.0022, weight=B.only('pelvis', 'spine_01'), cage=.006, cull=[lambda P: torso(P, .010)], margin=0.)


if POLICE:                 # cós: a camisa por dentro da calça deixava um vão embaixo do cinto
    add('waist', [(lambda P: smax(torso(P, .0195), np.abs(P[:, 2] - ZW + .034) - .034, .004), LEG)], (-.26 * k, -.26, ZW - .09), (.26 * k, .28, ZW + .02), 420, vox=.0024, weight=B.only('pelvis', 'spine_01'), cage=.006, cull=[lambda P: torso(P, .004)], margin=0.)


BW = B.only('pelvis', 'spine_01')


def stuck(p):
    """peça dura presa ao cinto: os pesos do ponto onde ela encosta, iguais na peça toda"""
    w = BW(A(*p)[None].astype(F)); return lambda P: np.repeat(w, len(P), 0)


def side(name, ang, z, w, h, d, o=.026, tris=330, **kw):
    a = np.radians(ang); dr = A(np.sin(a), np.cos(a), 0); p, n = raycast(lambda P: torso(P, o), dr * .5 + A(0, 0, z), -dr); n = norm(A(n[0], n[1], 0)); c = p + n * d * .42
    add(name, tag(pouch(c, out_frame(n), w, h, d, **kw)), c - .17, c + .17, tris, vox=.0019, weight=stuck(p), cage=.006)


side('pouchA', -78, ZW - .035, .105, .125, .050)
if POLICE or not HEAVY: side('pouchB', 150, ZW - .025, .12, .11, .050)          # a aba do casaco do pesado ocupa as costas
if not POLICE and SCOUT: side('bag', -125, ZW - .02, .19, .16, .075, .028, 420)
th = B.limbs['thigh_r']; hc = J['thigh_r'] + th.d * .19 * k + A(.112 * k, .012, 0); HR = out_frame(norm(A(1, .1, .1)), up=-th.d); vth = lambda P, g: smax(B.vol(P, g), -B.vol(P, g - .010), .002)
hol = lambda P: smin(box(P, hc, (.034, .020, .066), .012, HR), box(P, hc + th.d * .072 + A(0, .012, 0), (.021, .016, .038), .010, HR), .02)
grip = lambda P: box(P, hc - th.d * .088 + A(.002, -.016, 0), (.020, .013, .038), .009, HR @ rot((0, 1, 0), 16))
drop = lambda P: box(P, hc - th.d * .145 + A(-.014, 0, 0), (.020, .006, .095), .004, HR)
add('holster', [(hol, RUB if POLICE else VEST), (grip, TAG['mag']), (drop, VEST)], (.0, -.20, .52 * k), (.36, .20, 1.0 * k), 950, vox=.0021, weight='thigh_r', cage=.006)
Vp_ = next(p for p in parts if p.name == 'pants')


def wrap(name, c, d, hw=.0095, th_=.0045, n=40):
    """Correia em volta da perna: mede o contorno da calça na altura pedida, aperta o pano e fecha a volta inteira."""
    V = Vp_.mesh[0]; d = norm(A(*d)); e = norm(np.cross(d, A(0, 1, 0))); g = np.cross(e, d); pol = lambda P: ((P - c) @ d, np.hypot((P - c) @ e, (P - c) @ g), np.arctan2((P - c) @ g, (P - c) @ e))
    s, r_, a = pol(V); leg = ((V[:, 0] > 0) == (c[0] > 0)) & (r_ < .17); m = leg & (np.abs(s) < hw + .004); ac = (np.arange(n) + .5) / n * 2 * np.pi - np.pi; R_ = np.full(n, np.nan); i = np.clip(((a + np.pi) / (2 * np.pi) * n).astype(int), 0, n - 1)
    for j in range(n):
        q = r_[m & (i == j)]
        if len(q): R_[j] = np.percentile(q, 45)
    ok = ~np.isnan(R_); R_ = np.interp(ac, ac[ok], R_[ok], period=2 * np.pi)
    for _ in range(3): R_ = (np.roll(R_, 1) + 2 * R_ + np.roll(R_, -1)) / 4
    lim = np.interp(a, ac, R_, period=2 * np.pi) - .0025; w = leg * smoothstep(hw + .022, hw + .003, np.abs(s)) * (r_ > lim); f = ((lim / np.maximum(r_, 1e-4) - 1) * w + 1)[:, None]
    ax = c + s[:, None] * d; Vp_.mesh = ((ax + (V - ax) * f).astype(F), Vp_.mesh[1])
    prof = [(-hw, -.004), (-hw, th_ - .0012), (-hw + .0014, th_), (hw - .0014, th_), (hw, th_ - .0012), (hw, -.004)]; U = np.cos(ac)[:, None] * e + np.sin(ac)[:, None] * g
    X = np.concatenate([c + z * d + U * (R_ + o)[:, None] for z, o in prof]).astype(F); j = np.arange(n); k2 = (j + 1) % n
    Q = np.concatenate([np.stack([b * n + j, b * n + k2, (b + 1) * n + k2, (b + 1) * n + j], 1) for b in range(len(prof) - 1)]); T = np.concatenate([Q[:, :3], Q[:, [0, 2, 3]]])
    if (np.einsum('ij,ij->i', vnormals(X, T), X - c)).sum() < 0: Q = Q[:, ::-1]
    add(name, mesh=(X, Q), mat=VEST, tris=150, ws=2, cage=.005, chart=lambda C, N: (C[:, 1] > c[1]).astype(int))


for i, t_ in enumerate((.30, .45)): wrap(f'hol{i}', th.a + th.d * t_ * th.L, th.d)
for sd in 'lr':
    if not (POLICE or sd == 'l'): continue
    kn = J['calf_' + sd]; kc = A(kn[0], kn[1] + .010, kn[2] + .010); big = 1.12 if HEAVY else 1.

    def pad(P, kn=kc):
        d = smax(smax(ellipsoid(P, kn + A(0, .010, .004), A(.074, .082, .100) * big), rrect(P[:, 0], P[:, 2], kn[0], kn[2] - .002, .054 * big, .078 * big, .03), .012), kn[1] + .020 - P[:, 1], .01)
        return d + DET[0] * .003 * np.exp(-((np.abs(P[:, 2] - kn[2]) - .026) / .003) ** 2)
    for i, dz in enumerate((.052, -.058)): wrap(f'kst{sd}{i}', A(kn[0], kn[1] - .012, kc[2] + dz), A(0, 0, 1))
    add('knee' + sd.upper(), [(pad, HARD if POLICE else VEST)], kc - .15, kc + .15, 300, vox=.0021, cage=.006,
        weight=lambda P, kn=kc, sd=sd: (lambda W, m: (W.__setitem__((slice(None), B.bi['thigh_' + sd]), .45 * m + (1 - m) * smoothstep(-.03, .03, P[:, 2] - kn[2])), W.__setitem__((slice(None), B.bi['calf_' + sd]), 1 - W[:, B.bi['thigh_' + sd]]), W)[2])(np.zeros((len(P), len(B.bi)), F), smoothstep(.0, .035, P[:, 1] - kn[1])))

exec(open(os.path.join(HERE, 'headgear.py'), encoding='utf-8').read())

forge.build(f'{TEAM}_{ROLE}', H, lambda P: B.near(P, 8), parts, OUT, TEX, res=RES, dirt=.40 if POLICE else .75, total=24000, preview=PREVIEW)
if PREVIEW:
    from bl import shot
    shot(f'{OUT}/{TEAM}_{ROLE}_pv', ('front', 'q', 'side', 'back'), (0, .05, .92 * k), 1.95 * k, (430, 800), color='VERTEX')
    z = B.eye[2] - .12
    shot(f'{OUT}/{TEAM}_{ROLE}_pc', ('front', 'q', 'side'), (0, .08, z), .66, (640, 640), color='VERTEX')
