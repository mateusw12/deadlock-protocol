"""Soldado completo: soldier.py -- <police|rust> <scout|heavy|marksman> <pasta com *_cloth.npz> <saída> <res> [preview]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from fit import *
import bpy, bmesh, forge
from forge import Part
from bl import mesh as bmesh_ob, freeze, reset
from body import Mat, rrect, webbing, pouch, out_frame, lin
import kit, face
from kit import bind, molle, tape, step2, gs, cloth_pouch, buckle
argv = sys.argv[sys.argv.index('--') + 1:]
TEAM, ROLE, CLOTH, OUT, RES = *argv[:4], int(argv[4]); PREVIEW = 'preview' in argv
POLICE, HEAVY, MARKS, SCOUT = TEAM == 'police', ROLE == 'heavy', ROLE == 'marksman', ROLE == 'scout'
reset(); B = Fit(ROLE, TEAM); H, J, k, kh = B.H, B.J, B.k, B.kh
TEX = os.path.join(mh.CACHE, 'tex'); SYS = os.path.join(mh.CACHE, 'sys')

if POLICE:
    TOP, TOP2 = Mat('#182033', .88, linen=.45), Mat('#111726', .86, denim=.55)
    LEG = Mat('#131824', .88, denim=.5)
    VEST, VEST2 = Mat('#17191d', .78, denim=.35), Mat('#1d2025', .80, denim=.45)
    MARK, MARK2 = Mat('#c9cdcf', .55, wear=.1), Mat('#8fa9bd', .5)
    SHELL, HARD, RUB = Mat('#151c2c', .62, wear=.10, linen=.10), Mat('#1b1c1f', .48, wear=.22), Mat('#131416', .72, wear=.06)
    BOOT, GLOVE, LENS = Mat('#161617', .66, leather=.8, wear=.10), Mat('#191b1f', .80, linen=.4), Mat('#0b1016', .15)
    MASK = Mat('#171a20', .9, linen=.6)
else:
    TOP, TOP2 = Mat('#a8440f', .90, denim=.55), Mat('#6a2b0e', .88, denim=.6)
    LEG = Mat('#5d4d36', .92, denim=.6)
    VEST, VEST2 = Mat('#2f2419', .80, denim=.5), Mat('#45412a', .86, denim=.55)
    MARK, MARK2 = Mat('#cfbf9b', .85, linen=.4, wear=.1), Mat('#b07a22', .90, linen=.9)
    SHELL, HARD, RUB = Mat('#8a3a18', .6, metal=.3, wear=.4), Mat('#2a2724', .5, metal=.2, wear=.35), Mat('#1d1b19', .8, wear=.1)
    BOOT, GLOVE, LENS = Mat('#3a271a', .68, leather=.9, wear=.2), Mat('#4b3724', .75, leather=.8), Mat('#5a2a08', .10)
    MASK = Mat('#3a2f27', .9, linen=.9)
TAG = dict(cloth=VEST2, flap=VEST, hard=HARD, mag=HARD if POLICE else RUB, tab=RUB, web=VEST)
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
G = .013 if HEAVY else -.006 if MARKS else 0.          # espessura das placas: pesado grosso, atirador fino
ZT = J['clavicle_r'][2] - .012 * k                       # borda de cima do colete
ZB = J['spine_01'][2] + .010 * k                         # borda de baixo
ZW = J['pelvis'][2] + .062 * k                           # cinto
CX, torso = .089 * k, B.torso
band = lambda x, a, b, s=.012: smoothstep(a - s, a + s, x) * smoothstep(b + s, b - s, x)
armt = lambda P, sd: (P - J['upperarm_' + sd]) @ B.limbs['upperarm_' + sd].d
armside = lambda P: np.minimum(np.maximum(armt(P, 'l'), armt(P, 'r')), np.abs(P[:, 0]) - .160 * k)      # positivo no braço, negativo no tronco
belly = lambda P: np.abs(P[:, 0]) < .24 * k
d_up = lambda P, g: np.minimum(torso(P, g) + 2.5 * np.maximum(P[:, 2] - ZT + .070 * k, 0), B.vol(P, g))          # no ombro só o corpo manda
SK = .10 * k                                              # bandoleira: desce do ombro esquerdo ao lado direito do cinto
hx = lambda P: CX + (0. if POLICE else .040 * k) * smoothstep(ZT - .02 * k, ZT - .13 * k, P[:, 2]) * (P[:, 1] < 0)      # eixo das alças; nas costas da Ferrugem elas abrem e deixam o emblema livre
sashu = lambda P, sg=1.: (P[:, 0] * sg + SK) * .82 + (P[:, 2] - ZT) * .57
near_ = lambda P, c, r_: np.exp(-(np.linalg.norm(P - c, axis=1) / r_) ** 2)
PIT = [J['upperarm_' + sd] + B.limbs['upperarm_' + sd].d * .035 * k - A(0, 0, .085 * k) for sd in 'lr']
pits = lambda P: np.maximum(near_(P, PIT[0], .085 * k), near_(P, PIT[1], .085 * k))
delts = lambda P: np.maximum(*(near_(P, J['upperarm_' + sd] + A(0, 0, .02), .12 * k) for sd in 'lr'))

# ============================================================ roupa
cl = np.load(os.path.join(CLOTH, f'{ROLE}_cloth.npz'))
Vj, Qj = cl['jacket_v'].astype(F), cl['jacket_q']; Vp, Qp = cl['pants_v'].astype(F), cl['pants_q']
tors = smoothstep(.03, -.03, armside(Vj))
Vj = ring_smooth(Vj, Qj, .5 * tors, 6)
Vj = ring_smooth(Vj, Qj, .5 * np.clip(1.5 * np.maximum(pits(Vj), delts(Vj) * .12), 0, 1), 16)          # ombro sem degrau, axila sem dobra funda
Vp = ring_smooth(Vp, Qp, .2, 1)
Vj = B.press(Vj, band(Vj[:, 2], ZB - .01, ZT + .02 if POLICE or HEAVY else ZB + .165 * k, .02) * smoothstep(.0, -.03, armside(Vj)), .012)
if True:
    for sd in 'lr':           # a ponta da manga entra no punho de malha
        l = B.limbs['lowerarm_' + sd]; t = l.coords(Vj)[0]; Vj = B.press(Vj, ((Vj[:, 0] > 0) == (sd == 'r')) * smoothstep(.84, .90, t) * (np.abs(Vj[:, 0]) > .3), .0075, lambda P: B.vol(P))
       # a alça do colete aperta a camisa
    Vj = B.press(Vj, band(np.abs(Vj[:, 0]) - hx(Vj), -.030, .030, .014) * smoothstep(ZT - .10, ZT - .06, Vj[:, 2]), .0085, lambda P: B.vol(P)) if POLICE else B.press(Vj, band(np.abs(Vj[:, 0]) - hx(Vj), -.026, .026, .016) * smoothstep(ZB + .02, ZB + .06, Vj[:, 2]) * smoothstep(.03, .0, armside(Vj)), .008, lambda P: d_up(P, 0.))
Vj = B.press(Vj, band(Vj[:, 2], ZW - .026, ZW + .026, .02) * belly(Vj), .014); Vp = B.press(Vp, smoothstep(ZW - .075, ZW - .03, Vp[:, 2]) * belly(Vp), .012 if POLICE else .004)
for sd in 'lr':
    calf, kn, an = B.limbs['calf_' + sd], J['calf_' + sd], J['foot_' + sd]; s = (Vp[:, 0] > 0) == (sd == 'r')
    Vp = B.press(Vp, s * smoothstep(an[2] + .20, an[2] + .165, Vp[:, 2]), .008, lambda P: B.vol(P))                                    # para dentro da bota
    if POLICE or sd == 'l': Vp = B.press(Vp, s * band(np.abs(Vp[:, 2] - kn[2] - .004), .044, .068, .034), .017, lambda P: B.vol(P))
if not POLICE:              # blusa por fora da calça
    z = smoothstep(ZW + .01, ZW - .03, Vj[:, 2]) * (np.abs(Vj[:, 0]) < .25 * k); d = sdf._chunk(lambda P: B.vol(P), Vj); i = np.nonzero((z > 0) & (d < .024))[0]; Vj[i] += grad(lambda P: B.vol(P), Vj[i], .004) * ((.024 - d[i]) * z[i])[:, None]
    hull = lambda P: np.minimum(B.vol(P), torso(P, -.004)); z = smoothstep(J['pelvis'][2] - .135, J['pelvis'][2] - .085, Vp[:, 2]) * belly(Vp); Vp = B.press(Vp, z, .009, hull)
    for _ in range(3): d = hull(Vp); i = np.nonzero((z > 0) & (d < .007))[0]; Vp[i] += grad(hull, Vp[i], .006) * ((.007 - d[i]) * z[i])[:, None]; Vp = ring_smooth(Vp, Qp, .5 * z * (np.abs(Vp[:, 0]) < .05), 4)          # o pano não entra no vão entre as nádegas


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


if POLICE:
    TXT = np.load(os.path.join(HERE, '..', '..', 'blender', 'enemies', 'policia.npy')).astype(F)
    for _ in range(3): TXT = (TXT + np.roll(TXT, 1, 0) + np.roll(TXT, -1, 0) + np.roll(TXT, 1, 1) + np.roll(TXT, -1, 1)) / 5


def glyph(u, v, hw, hh):
    """negativo dentro da letra; u para a direita de quem lê, v para cima, em metros"""
    g = sample(TXT[..., None], np.stack([u / hw * .5 + .5, .5 - v / hh * .5], 1))[:, 0]
    o = np.maximum(np.abs(u) - hw, np.abs(v) - hh); return np.where(o < 0, (127 - g) / 127 * hh * .06, np.maximum(o, 1e-3)).astype(F)


def patch_uv(P, sd):
    """emblema do braço: coordenadas em metros sobre o bolso da manga"""
    l = B.limbs['upperarm_' + sd]; sg = 1 if sd == 'r' else -1; t, x, y = l.coords(P); th = np.arctan2(x * np.sign(l.s[0]) * sg, y); rr = np.interp(np.clip(t, 0, 1), l.pr[:, 0], l.pr[:, 1]); return (th - np.radians(60)) * rr * -sg, -(t - .47) * l.L


def sleeve(P, sd):
    """altura ao longo do braço (0 a 1) e do antebraço, e onde a manga é daquele lado"""
    s = (P[:, 0] > 0) == (sd == 'r'); return B.limbs['upperarm_' + sd].coords(P)[0], B.limbs['lowerarm_' + sd].coords(P)[0], s & (armt(P, sd) > .02) & (np.minimum(B.limbs['upperarm_' + sd](P), B.limbs['lowerarm_' + sd](P)) < .075)


BANDS = ((.715, .805, MARK),) if POLICE else ()
CUFF, HEM = .86, ZW - .045 if POLICE else ZW - .066
step = lambda x, a: (x > a).astype(F)


ARMH = .02


def elbow(P, sd):
    """reforço do cotovelo: distância até a borda, negativa dentro"""
    u, l = B.limbs['upperarm_' + sd], B.limbs['lowerarm_' + sd]; s = np.where(u.coords(P)[0] < 1, (u.coords(P)[0] - 1) * u.L, np.maximum(l.coords(P)[0], 0) * l.L); q = np.where((s < 0)[:, None], np.stack(u.coords(P)[1:], 1), np.stack(l.coords(P)[1:], 1)); a = np.arctan2(q[:, 0], -q[:, 1])
    return rrect(a * .047, s, .0, .035, .044, .085, .020)


def inseam(P, sd):
    l = B.limbs['lowerarm_' + sd]; t, x, y = l.coords(P); return np.where((x * (1 if sd == 'r' else -1) * np.sign(l.s[0]) < 0) & (t > .05), y, 1.)


def jpaint(P, N, at):
    z, a = P[:, 2], armside(P); at['ao'][:] = np.maximum(at['ao'], np.clip(.80 * pits(P) * 1.4, 0, .80))
    for sd in 'lr':
        t, f, on = sleeve(P, sd); tint(at, on * step(f, CUFF), TOP2)
        for lo, hi, m in BANDS: tint(at, on * step(t, lo) * step(hi, t), m, .5 if POLICE else None)
        if True:
            up_, fo_ = B.limbs['upperarm_' + sd].L, B.limbs['lowerarm_' + sd].L; tint(at, on * step(-elbow(P, sd), 0), TOP2)
            if POLICE: u, v = patch_uv(P, sd); pt = on & (rrect(u, v, 0, -.004, .036, .017, .004) < 0); tint(at, pt.astype(F), VEST, .9); tint(at, (pt & (glyph(u, v + .004, .031, .0095) < 0)).astype(F), MARK, .7)
            for d_ in ((t - ARMH) * up_, np.abs(elbow(P, sd)), (f - CUFF) * fo_, inseam(P, sd)): seam_line(at, np.where(on, d_, 1), .0016, .35)
    b = a < .02; at['col'][(np.abs(P[:, 0]) < .27) & (z < HEM)] = TOP2['col']
    if not POLICE: emblem(P, at)
    seam_line(at, np.where((P[:, 1] > 0) & b, np.abs(P[:, 0]) - .004, 1), .0025); at['col'][b & (np.abs(P[:, 0]) < .0028) & (P[:, 1] > 0)] = HARD['col']


def jlines():
    L_ = [lambda P: P[:, 2] - HEM, lambda P: np.abs(P[:, 0]) - .0028]
    for sd in 'lr':
        ll = lambda P, v, sd=sd: np.where(sleeve(P, sd)[2], v(P, sd), 1.); up, fo = B.limbs['upperarm_' + sd].L, B.limbs['lowerarm_' + sd].L
        L_.append(lambda P, ll=ll, fo=fo: ll(P, lambda P, s: (sleeve(P, s)[1] - CUFF) * fo))
        L_.append(lambda P, sd=sd: np.where(sleeve(P, sd)[2], elbow(P, sd), 1.))
        if POLICE:
            L_ += [lambda P, sd=sd: (lambda u, v: np.where(sleeve(P, sd)[2] & (np.abs(u) < .06), rrect(u, v, 0, -.004, .036, .017, .004), 1.))(*patch_uv(P, sd)), lambda P, sd=sd: (lambda u, v: np.where(sleeve(P, sd)[2] & (np.abs(u) < .06), glyph(u, v + .004, .031, .0095), 1.))(*patch_uv(P, sd))]
        for t0 in sorted({b[0] for b in BANDS} | {b[1] for b in BANDS}): L_.append(lambda P, ll=ll, t0=t0, up=up: ll(P, lambda P, s: (sleeve(P, s)[0] - t0) * up))
    return L_ if POLICE else L_ + EMB


ER = .080 * k; exz = lambda P: (P[:, 0], P[:, 2] - (ZT - .145 * k)); behind = lambda P, v: np.where((P[:, 1] < -.02) & (np.abs(P[:, 0]) < .15), v, 1.)
ebar = lambda P: (lambda x, z: np.minimum(np.abs(x + z), np.abs(x - z)) * .7071 - .0115 * k)(*exz(P)); erad = lambda P: np.hypot(*exz(P))
EMB = [lambda P: behind(P, erad(P) - ER), lambda P: behind(P, np.where(erad(P) < ER * .9, ebar(P), 1.)), lambda P: behind(P, erad(P) - ER * .78)]


def emblem(P, at):
    """X num disco, o mesmo do boné, nas costas"""
    d = behind(P, erad(P)); at['col'][d < ER] = MARK['col']; at['col'][(d < ER * .78) & (ebar(P) < 0)] = TOP2['col']


def ppaint(P, N, at):
    for sd in 'lr':
        s = (P[:, 0] > 0) == (sd == 'r'); t, x, y = B.limbs['thigh_' + sd].coords(P); side = np.abs(y) + 1e3 * (np.sign(x * np.sign(B.limbs['thigh_' + sd].s[0])) != (1 if sd == 'r' else -1))
        seam_line(at, np.where(s & (t > .08), side, 1), .002, .45)
        kz = J['calf_' + sd][2]
    if POLICE: at['col'][(np.abs(P[:, 2] - ZW + .05) < .003)] *= .5


def jrig(V, T, W):
    """Axila com pesos bem espalhados; o pano debaixo de alça e bandoleira anda junto com elas."""
    m = np.clip(1.6 * pits(V), 0, 1)[:, None]; W = W * (1 - m) + smooth_w(W, T, 30) * m
    s = band(np.abs(V[:, 0]) - hx(V), -.045, .045, .015) * (smoothstep(ZT - .09, ZT - .04, V[:, 2]) if POLICE else (V[:, 2] > ZB))
    s = (s * smoothstep(.02, -.03, armside(V)))[:, None]; return (W * (1 - s) + TW(V) * s) if s.any() else W


under_vest = lambda P: np.maximum(np.maximum(torso(P, .020), armside(P) + .092), np.maximum(ZB + .02 - P[:, 2], P[:, 2] - ZT + .105))
jw, pw = B.near, B.near
def trim(V, Q):
    """barra reta, acima de onde a calça passa por cima"""
    ob = bmesh_ob('c', V, Q); bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-5, plane_co=(0, 0, ZW - .098), plane_no=(0, 0, -1), clear_outer=True)
    bmesh.ops.triangulate(bm, faces=bm.faces); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS'); bm.verts.index_update()
    r = np.array([v.co for v in bm.verts], F), np.array([[v.index for v in f.verts] for f in bm.faces], np.int32); bm.free(); bpy.data.objects.remove(ob); return r


Wm = lambda V, T, it=3: smooth_w(B.near(V, 8), T, it)
jbase = pbase = None


def crease(P, seed, amp):
    """vincos de pano usado: cristas finas quebradas, em duas escalas"""
    rg = lambda n_: np.clip(1 - np.abs(n_) * 2.2, 0, 1); w_ = .010 * np.stack([noise(P, .06, seed + 5 + i) for i in range(3)], 1); a = rg(noise((P + w_) * A(1, 1, 1.5), .040, seed)); b_ = rg(noise((P + w_) * A(1.4, 1, 1), .019, seed + 1)); m = smoothstep(-.25, .45, noise(P, .11, seed + 2)); return amp * (m * a ** 2 + .35 * b_ ** 2 * (.3 + .7 * m) - .35)


def drape(P, limb, seed, amp, t0, t1, slope, wide=.024, long=.13):
    """dobras largas de caimento, em diagonal pelo membro, onde a simulação deixou o pano liso"""
    t, x, y = limb.coords(P); a = np.arctan2(x, y); r = np.hypot(x, y); s = t * limb.L; m = smoothstep(t0 - .10, t0 + .10, t) * smoothstep(t1 + .10, t1 - .10, t); v = np.zeros(len(P), F)
    for i, sg in enumerate((1, -1)):          # duas famílias que se cruzam, cada uma mais forte num lado
        u_ = a * r * np.cos(slope) + sg * s * np.sin(slope); w_ = s * np.cos(slope) - sg * a * r * np.sin(slope); q = np.stack([u_ / wide, w_ / long, np.cos(a) * .35 + 7 * i], 1).astype(F); q[:, 0] += .5 * noise(P, .05, seed + 7); n_ = noise(q, 1., seed + i); v += (np.clip(1 - np.abs(n_) * 1.9, 0, 1) ** 1.5 - .3) * (.5 + .5 * np.cos(a * 1.0 + i * np.pi + .6))
    return amp * m * v


lap = lambda d: -.0013 * gs(d, .0013) + .0008 * step2(d, .0015, .0085, .0012) - .0005 * gs(d - .0095, .0010)
if not POLICE: Vj = ring_smooth(Vj, Qj, .5 * smoothstep(ER + .025, ER - .005, behind(Vj, erad(Vj))), 45)          # o emblema fica esticado
if True:
    jbase, pbase = (Vj, Qj), (Vp, Qp)
    Vj, Qj = subdiv(Vj, Qj, 1); N_ = vnormals(Vj, np.concatenate([Qj[:, :3], Qj[:, [0, 2, 3]]])); d = crease(Vj, 31, .0022); a_ = armside(Vj)
    for sd in 'lr':
        t, f, on = sleeve(Vj, sd); d += on * drape(Vj, B.limbs['upperarm_' + sd], 61 if sd == 'l' else 67, .0055, .05, .85, .75); up_, fo_ = B.limbs['upperarm_' + sd].L, B.limbs['lowerarm_' + sd].L; u, v = patch_uv(Vj, sd)
        d += on * (lap((t - ARMH) * up_) + lap(elbow(Vj, sd)) + .0006 * (elbow(Vj, sd) < 0) + lap((f - CUFF) * fo_) + lap(inseam(Vj, sd)) + .0012 * step2((t - .76) * up_, -.0125, .0125) * POLICE); e = rrect(u, v, 0, -.004, .036, .017, .004); d = d if not POLICE else np.where(on & (e < .004), d * smoothstep(-.001, .003, e) + .0016 * smoothstep(.0008, -.0008, e), d)
    zp = (np.abs(Vj[:, 0]) < .03) & (Vj[:, 1] > 0) & (a_ < .0); d += zp * (.0018 * step2(Vj[:, 0], -.014, .014) - .0028 * gs(Vj[:, 0], .0024))
    if not POLICE: d *= 1 - .80 * smoothstep(ER + .012, ER - .004, behind(Vj, erad(Vj))); hem_ = (np.abs(Vj[:, 0]) < .27); d += hem_ * (lap(Vj[:, 2] - HEM) + (Vj[:, 2] < HEM) * .0010 * np.sin(np.arctan2(Vj[:, 0], Vj[:, 1]) * 150))
    Vj = (Vj + N_ * d[:, None]).astype(F)
    Vp, Qp = subdiv(Vp, Qp, 1); N_ = vnormals(Vp, np.concatenate([Qp[:, :3], Qp[:, [0, 2, 3]]])); d = crease(Vp, 47, .0030)
    for sd in 'lr':
        l = B.limbs['thigh_' + sd]; s_ = (Vp[:, 0] > 0) == (sd == 'r'); t, x, y = l.coords(Vp); sx = x * np.sign(l.s[0]) * (1 if sd == 'r' else -1); d += s_ * drape(Vp, l, 71 if sd == 'l' else 77, .0070, .12, .85, .55, .034, .20); d += s_ * (t > .06) * (lap(np.where(sx > 0, y, 1.)) + lap(np.where(sx < 0, y, 1.)))
    Vp = (Vp + N_ * d[:, None]).astype(F)
if not POLICE: jbase, (Vj, Qj) = trim(*jbase), trim(Vj, Qj)
add('jacket', mesh=(Vj, Qj), mat=TOP, tris=4600, chart=chart, paint=jpaint, lines=jlines(), rig=jrig, cull=[under_vest, lambda P: P[:, 2] - ZW + .012] if POLICE else [], margin=0., ws=3, cage=.016, uv=1., base=jbase, detail=1.)
add('pants', mesh=(Vp, Qp), mat=LEG, tris=3600, chart=chart, paint=ppaint, ws=3, cage=.016, base=pbase, detail=1.)

# ============================================================ cabeça
skin = image(os.path.join(SYS, 'skins', *{('police', 'scout'): ('young_caucasian_male', 'young_lightskinned_male_diffuse.png'), ('police', 'heavy'): ('middleage_caucasian_male', 'middleage_lightskinned_male_diffuse.png'),
              ('police', 'marksman'): ('young_african_male', 'young_darkskinned_male_diffuse.png'), ('rust', 'scout'): ('young_african_male', 'young_darkskinned_male_diffuse.png'),
              ('rust', 'heavy'): ('middleage_caucasian_male', 'middleage_lightskinned_male_diffuse.png'), ('rust', 'marksman'): ('middleage_asian_male', 'middleage_lightskinned_male_diffuse2.png')}[TEAM, ROLE]))
wh = H.W[:, B.bi['head']] + H.W[:, B.bi['neck_01']]
fq = [f for f in H.groups['body'] if len(f[0]) == 4 and all(wh[i] > .25 for i in f[0])]
ix, inv = np.unique([f[0] for f in fq], return_inverse=True); Vh, Qh, Uh = subdiv(H.V[ix], inv.reshape(-1, 4), 3, face.to01(H.uv[np.array([f[1] for f in fq])]))
FACE = Mat((.5, .5, .5), .52)
GAITER = False     # tecido cobrindo nariz e boca
GAITZ = lambda q: -.026 - .020 * smoothstep(.06, -.02, q[:, 1])
BALA = False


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


EYES = [(B.eye * A(sg, 1, 1), .0148 * kh) for sg in (1, -1)]; sc_, sh_ = face.paint(H, B.hd, TEAM, ROLE, EYES); SKIN = (face.as_image('skin_c', sc_, True), face.as_image('skin_h', sh_, False))


def hpaint(P, N, at):
    q = B.hd(P); cov = np.zeros(len(P), bool)
    if BALA: cov = ~((np.abs(q[:, 2] - .003) < .024 - .18 * np.maximum(np.abs(q[:, 0]) - .042, 0)) & (np.abs(q[:, 0]) < .062) & (q[:, 1] > .03))
    elif GAITER: cov = q[:, 2] < GAITZ(q)
    m = MASK if POLICE else MARK2; at['col'][:] = m['col'] if BALA or GAITER else slin(A(.62, .46, .38)); at['rough'][cov] = .92; at['tex'][cov] = m['tex']; at['tex'][~cov] = 0; at['dirt'][~cov] = .0; at['skin'] = (~cov).astype(F)


def hpaint_old(P, N, at):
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
add('head', mesh=(Vh, Qh, Uh), mat=FACE, tris=2100, weight=B.only('head', 'neck_01', 'spine_03', 'clavicle_l', 'clavicle_r'), paint=hpaint, lines=[lambda P: B.hd(P)[:, 2] - GAITZ(B.hd(P))] if GAITER else (), uv=2.3, cage=.006, cull=hcull, margin=.002, smooth=80, ws=1,
    chart=lambda C, N: np.where(B.hd(C)[:, 1] > .012, 0, 100 + 1 * (C[:, 0] > 0)))
if True:
    for s, sg in (('r', 1), ('l', -1)):
        ec = B.eye * A(sg, 1, 1); er = .0148 * kh
        fe = lambda P, ec=ec: np.linalg.norm(P - ec, axis=1) - er

        def epaint(P, N, at, ec=ec):
            r = np.hypot(P[:, 0] - ec[0], P[:, 2] - ec[2]) / kh * (1 + 0 * P[:, 1]); f = P[:, 1] > ec[1]; th = np.arctan2(P[:, 0] - ec[0], P[:, 2] - ec[2])
            at['col'][:] = lin('#cfc6bd'); i = f & (r < .0059); at['col'][i] = (A(*lin(face.FACES.get((TEAM, ROLE), {}).get('iris', '#5b3a20'))) * (.8 + .5 * noise(np.stack([th * 9, r * 300, 0 * r], 1), 1., 3))[:, None])[i]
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
        up = N @ back; kd = np.min([np.linalg.norm(P - c - back * .012, axis=1) for c in kn], 0); g = (kd < .0185) & (up > .2); m = HARD if POLICE else VEST
        at['col'][g] = m['col']; at['rough'][g] = m['rough']; at['tex'][g] = m['tex']; at['wear'][g] = .5
        p = up < -.25; at['col'][p] = A(*GLOVE['col']) * .6; at['tex'][p] = (0, 0, 0, 1); at['rough'][p] = .62; t = (P - hd_) @ dl; at['col'][t < -.018] = VEST['col']; at['dirt'][:] *= .4
    add('glove' + sd.upper(), mesh=(wr.astype(F), Qg), mat=GLOVE, tris=1150, paint=gpaint, uv=1.35, cage=.005, ws=1, smooth=80, chart=lambda C, N, back=back: np.where(N @ back > 0, 0, 1))

if True:            # punho de malha: fecha o vão entre a manga e a luva
    for sd in 'lr':
        l = B.limbs['lowerarm_' + sd]; hd_ = J['hand_' + sd]
        def cuf(P, l=l, hd_=hd_):
            t, x, y = l.coords(P); s = (t - .955) * l.L; rib = DET[0] * .0007 * np.sin(np.arctan2(x, y) * 44); return smax(smax(B.vol(P, .0125) - .0015 * gs(s, .02) - rib, np.abs(s) - .026, .005), np.linalg.norm(P - hd_, axis=1) - .075, .003)
        add('cuff' + sd.upper(), [(cuf, TOP2)], hd_ - .075, hd_ + .075, 190, vox=.0014, weight=B.only('lowerarm_' + sd, 'hand_' + sd), cage=.005, uv=1.1, cull=[lambda P: B.vol(P, .003)], margin=0.)

# ============================================================ botas
old_b = old.Body.__new__(old.Body)
for sd, sg in (('l', -1), ('r', 1)):
    an, ba, kn = J['foot_' + sd], J['ball_' + sd], J['calf_' + sd]; dr = ba - an; yaw = -np.degrees(np.arctan2(dr[0], dr[1])); R = rot((0, 0, 1), yaw + 9 * sg)          # a bota antiga já vem 9 graus para fora
    old_b.J = {'foot_' + sd: A(0, -.012, .10), 'shin_' + sd: A(*((R.T @ (kn - an)))) + A(0, -.012, .10)}
    big = k; u, so, la = old_b.boot(sd, .235, 1.)
    u, so, la = kit.boot_parts(u, la, sg)
    to = lambda P, an=an, R=R, big=big: ((P - A(an[0], an[1] - .006, 0)) @ R / A(big, big, 1) + A(0, -.012, 0)).astype(F)
    c = A(an[0], an[1] + .07, .12)
    add('boot' + sd.upper(), [(lambda P, u=u, to=to: u(to(P)), BOOT), (lambda P, f=so, to=to: f(to(P)), RUB), (lambda P, f=la, to=to: f(to(P)), Mat('#26272a', .85, denim=.3) if POLICE else VEST)], c - A(.15, .24, .13), c + A(.15, .24, .16), 1150, vox=.0018, weight=B.boot_w(sd), cage=.007)

# ============================================================ equipamento
TW = B.only('pelvis', 'spine_01', 'spine_02', 'spine_03'); CH = B.only('spine_02', 'spine_03')
rc = lambda x, z, g: raycast(lambda P: torso(P, g), (x, .5, z), (0, -1, 0))
clothv = lambda P, g: B.vol(P, g)


def panel(P, grow, z0, z1, hx, cut, front):
    x, z = np.abs(P[:, 0]), P[:, 2]; r = rrect(P[:, 0], z, 0, (z0 + z1) / 2, hx, (z1 - z0) / 2, .022)
    r = smax(r, .125 * k - np.hypot(x - hx - .055, (z - z1 + .045) * .8), .012); neck = np.hypot(P[:, 0], (z - z1 - .012) * .9) - cut
    return smax(smax(smax(torso(P, grow), r, .012), -neck, .012), -P[:, 1] if front else P[:, 1], .012)


def shoulder_strap(P, g, w, z0): return smax(smax(smax(clothv(P, .012 + g), -clothv(P, .006), .003), np.abs(np.abs(P[:, 0]) - CX) - w, .005), z0 - P[:, 2], .005)


def stuck_to(p, w):
    """peça dura: um só peso, o do ponto onde ela encosta"""
    v = w(A(*p)[None].astype(F)); return lambda P: np.repeat(v, len(P), 0)


stitch = lambda P, z, w=.0022: DET[0] * .0022 * np.exp(-((P[:, 2] - z) / w) ** 2)
if POLICE:
    HX = (.146 + (.014 if HEAVY else 0)) * k; ZF, ZK = ZT - .078 * k, ZT - .050 * k; YF = float(raycast(lambda P: torso(P, .036 + G), (0, .5, ZT - .10 * k), (0, -1, 0))[0][1]); CW = .120 * k          # largura do topo da placa

    def plate(P, grow, z0, z1, neck, front):
        """bolsa da placa: cantos cortados, decote e borda com fita; devolve a distância e o contorno"""
        x, z = np.abs(P[:, 0]), P[:, 2]; o = rrect(P[:, 0], z, 0, (z0 + z1) / 2, HX, (z1 - z0) / 2, .020); o = smax(o, ((x - CW) + .72 * (z - z1)) * .81, .010); o = smax(o, neck - np.hypot(P[:, 0], (z - z1 - .010) * .9), .008); b = torso(P, grow)
        if front: b = smax(b, P[:, 1] - YF - (grow - .036 - G), .030)
        return b, o, (-P[:, 1] if front else P[:, 1])

    def front(P):
        b, o, y = plate(P, .036 + G, ZB, ZT, .060 * k, True); b = b - bind(o) - molle(P[:, 0], P[:, 2] - ZB - .16 * k, (o < -.012) & (P[:, 2] > ZB + .16 * k) & (P[:, 2] < ZF - .036)) - DET[0] * .0016 * fbm(P, .05, 4); return smax(smax(b, o, .008), y, .012)

    def flap(P):          # segunda camada, onde vão os carregadores
        o = rrect(P[:, 0], P[:, 2], 0, ZB + .079 * k, HX - .016, .077 * k, .012); b = smax(torso(P, .0435 + G), P[:, 1] - YF - .0075, .030) - bind(o) - molle(P[:, 0], P[:, 2] - ZB - .014, o < -.012) - DET[0] * .0014 * fbm(P, .05, 9); return smax(smax(b, o, .005), .02 - P[:, 1], .01)

    def back(P):
        b, o, y = plate(P, .036 + G, ZB, ZT + .030, .062 * k, False); b = b - bind(o) - molle(P[:, 0], P[:, 2] - ZB - .020, (o < -.014) & (P[:, 2] < ZK - .048)) - DET[0] * .0016 * fbm(P, .05, 6); return smax(smax(b, o, .008), y, .012)

    def cum(P):           # laterais
        z = P[:, 2] - ZB; o = np.abs(z - .078 * k) - .066 * k; b = torso(P, .031 + G) - bind(o, .008) - molle(P[:, 1], z - .022, (o < -.010) & (np.abs(P[:, 0]) > .08)); return smax(smax(b, o, .005), armside(P) + .03, .01)

    def shl(P):
        x = np.abs(P[:, 0]) - CX - .020 * smoothstep(ZT + .01, ZT + .08, P[:, 2]); o = np.abs(x) - .026; b = np.minimum(clothv(P, .013 + G * .5), torso(P, .032 + G) + 2.5 * np.maximum(P[:, 2] - ZT + .030, 0)) - bind(o, .007) - tape(x, .0125, .0026); return smax(smax(smax(b, -clothv(P, .004), .003), o, .004), np.maximum(np.where(P[:, 1] > 0, ZT - .050, ZT - .02) - P[:, 2], P[:, 2] - B.hw((0, 0, -.108))[2]), .005)

    def letra(P, front): return glyph(P[:, 0] * (-1 if front else 1), P[:, 2] - (ZF if front else ZK - .0), *((.094, .0235) if front else (.112, .0285)))

    def badge(front):
        zc, hx, hz = (ZF, .106, .0315) if front else (ZK, .126, .0375)
        def f(P):
            o = rrect(P[:, 0], P[:, 2], 0, zc, hx, hz, .004); b = smax(torso(P, .0395 + G), P[:, 1] - YF - .0035, .030) if front else torso(P, .0395 + G); b = b - DET[0] * (.0008 * smoothstep(-.0035, -.0025, o) + .0007 * smoothstep(.0004, -.0004, letra(P, front))); return smax(smax(b, o, .002), -P[:, 1] if front else P[:, 1], .01)
        return f

    def letter(P, N, at):
        m = letra(P, P[:, 1].mean() > 0) < 0; at['col'][m] = MARK['col']; at['rough'][m] = .6; at['tex'][m] = 0
    bk = dict(weight=TW, cull=[lambda P: B.vol(P, .004)], margin=0., cage=.007)
    add('vestF', [(front, VEST2), (flap, VEST2)], (-.20 * k, -.02, ZB - .03), (.20 * k, .32, ZT + .03), 1150, vox=.0016, uv=1.15, detail=.8, **bk)
    add('vestB', [(back, VEST2)], (-.20 * k, -.30, ZB - .03), (.20 * k, .02, ZT + .06), 850, vox=.0016, uv=1.05, detail=.8, **bk)
    add('cum', [(cum, VEST)], (-.30 * k, -.26, ZB - .02), (.30 * k, .28, ZB + .18 * k), 560, vox=.0018, uv=1., detail=.8, **bk)
    zb = ZT + .004; pb = [raycast(shl, (sg * CX, .5, zb), (0, -1, 0)) for sg in (-1, 1)]; Rb = [out_frame(norm(A(0, n[1], n[2]))) for _, n in pb]
    add('strap', [(shl, VEST)] + [(lambda P, p=p, R=R: buckle(P, p + R[:, 1] * .0035, R), HARD) for (p, _), R in zip(pb, Rb)], (-.17 * k, -.22, ZT - .08), (.17 * k, .26, ZT + .14), 900, vox=.0017, uv=1.1, detail=.5, **bk)
    for nm, fr in (('patchF', True), ('patchB', False)): add(nm, [(badge(fr), VEST)], (-.14, -.02 if fr else -.30, (ZF if fr else ZK) - .05), (.14, .32 if fr else .02, (ZF if fr else ZK) + .05), 180, vox=.0013, uv=1.9, paint=letter, lines=[lambda P, fr=fr: letra(P, fr)], detail=.4, **bk)
    p, n = rc(-.128 * k, ZT - .060 * k, .036 + G); n = norm(A(n[0] - .35, n[1], 0)); R = out_frame(n); c = p + n * .012
    add('radio', tag(cloth_pouch(c - A(0, 0, .018), R, .056, .080, .036, strap=False), cloth=VEST) + [(lambda P, c=c, R=R: box((P - c) @ R, (0, 0, .032), (.0235, .0140, .036), .0035) + DET[0] * .001 * step2(np.abs((((P - c) @ R)[:, 2]) - .045), .0, .004), HARD), (lambda P, c=c, R=R: union([cylinder((P - c) @ R, (.011, 0, .072), (0, 0, 1), .0062, .008, .0015), capsule((P - c) @ R, (-.012, 0, .066), (-.012, 0, .088), .0055), capsule((P - c) @ R, (-.012, 0, .085), (-.016, -.006, .185), .0036, .0026)]), RUB),
                 (lambda P, c=c, R=R: tape((P - c) @ R @ A(0, 0, 1), .0, 0) + smax(box((P - c) @ R, (0, 0, .030), (.0250, .0155, .0055), .002), -box((P - c) @ R, (0, 0, .030), (.0225, .0130, .02), .002), .001), VEST)], c - .10, c + A(.10, .10, .21), 460, vox=.0013, weight=stuck_to(p, TW), cage=.004)
    xs = (-.082, 0, .082) if SCOUT else (-.114, -.038, .038, .114) if HEAVY else (-.042, .042)
    for i, x in enumerate(xs):
        p, n = raycast(flap, (x * k, .5, ZB + .070 * k), (0, -1, 0)); n = norm(A(n[0] * .6, n[1], 0)); add(f'mag{i}', tag(kit.mag_pouch(p + n * .0125, out_frame(n), .074 * k, .118 * k, .029, i), web=RUB), p - .13, p + .13, 420, vox=.0013, weight=stuck_to(p, TW), cage=.004, uv=1.05)
    # torniquete na alça direita: tira enrolada com a ponta laranja
    p, n = raycast(shl, (CX, .5, ZT + .030), (0, -1, 0)); Rt = out_frame(n); ct = p + n * .011
    add('torn', [(lambda P: box((P - ct) @ Rt, (0, 0, 0), (.019, .0075, .034), .006) - DET[0] * .0012 * step2(((P - ct) @ Rt)[:, 0] % .012, .001, .0105) * (np.abs(((P - ct) @ Rt)[:, 2]) < .032), VEST), (lambda P: capsule((P - ct) @ Rt, (.004, .0095, -.030), (.004, .0095, .026), .0042), HARD), (lambda P: box((P - ct) @ Rt, (-.010, .006, .036), (.008, .0025, .009), .0015), Mat('#b04a1c', .7, linen=.4))], p - .06, p + .06, 200, vox=.0012, weight=stuck_to(p, TW), cage=.004)
else:
    # colete de peito de lona: painel baixo com porta-carregadores, alças em H que deixam o emblema livre e cinta pelas costas
    if not MARKS:
        RG = .024; HX = .152 * k; bk = dict(weight=TW, cull=[lambda P: B.vol(P, .004)], margin=0., cage=.007)

        def rig_(P):
            o = rrect(P[:, 0], P[:, 2], 0, ZB + .083 * k, HX, .078 * k, .012); b = torso(P, RG) - bind(o) - molle(P[:, 0], P[:, 2] - ZB - .012, o < -.012) - DET[0] * .0014 * fbm(P, .05, 9); return smax(smax(b, o, .005), .01 - P[:, 1], .01)

        def cinta(P):         # volta inteira, por baixo do painel
            z = P[:, 2] - ZB - .062 * k; o = np.abs(z) - .021; return smax(smax(torso(P, RG - .006) - bind(o, .005) - tape(z, .011, .0012), o, .003), armside(P) + .03, .01)

        def shl(P):
            x = np.abs(P[:, 0]) - hx(P); o = np.abs(x) - .0195; b = d_up(P, .0145) - bind(o, .0045) - tape(x, .0085, .0016); return smax(smax(smax(b, -d_up(P, .004), .003), o, .003), np.maximum(ZB + np.where(P[:, 1] > 0, .135 * k, .050 * k) - P[:, 2], P[:, 2] - B.hw((0, 0, -.108))[2]), .004)
        add('vestF', [(rig_, VEST2)], (-.20 * k, -.02, ZB - .03), (.20 * k, .32, ZB + .19 * k), 700, vox=.0016, uv=1.1, detail=.8, **bk)
        add('cum', [(cinta, VEST)], (-.30 * k, -.26, ZB + .02), (.30 * k, .28, ZB + .11 * k), 420, vox=.0018, uv=1., detail=.8, **bk)
        fv = []
        for sg in (-1, 1):
            for z_, fy in ((ZT - .100 * k, 1), (ZT - .150 * k, -1))[sg < 0:]: x_ = float(hx(A(0, fy, z_)[None])[0]); p, n = raycast(shl, (sg * x_, .5 * fy, z_), (0, -fy, 0)); fv.append((p, out_frame(norm(A(0, n[1], n[2])))))
        add('strap', [(shl, VEST)] + [(lambda P, p=p, R=R: buckle(P, p + R[:, 1] * .003, R, .026, .034, .005), HARD) for p, R in fv], (-.21 * k, -.24, ZB + .02), (.21 * k, .28, ZT + .14), 1100, vox=.0017, uv=1.1, detail=.5, **bk)
        for i, x in enumerate((-.110, -.036, .038)):
            p, n = raycast(rig_, (x * k, .5, ZB + .072 * k), (0, -1, 0)); n = norm(A(n[0] * .7, n[1], 0)); add(f'mag{i}', tag(kit.mag_pouch(p + n * .0125, out_frame(n), .070 * k, .118 * k, .029, i + 4), web=RUB), p - .13, p + .13, 420, vox=.0013, weight=stuck_to(p, TW), cage=.004, uv=1.05)
        p, n = raycast(rig_, (.114 * k, .5, ZB + .070 * k), (0, -1, 0)); n = norm(A(n[0] * .8, n[1], 0)); add('util', tag(cloth_pouch(p + n * .017, out_frame(n), .074 * k, .108 * k, .036, .45, seed=7)), p - .12, p + .12, 360, vox=.0014, weight=stuck_to(p, TW), cage=.005, uv=1.05)
        if SCOUT:       # faca na alça esquerda, cabo para baixo
            p, n = raycast(shl, (-CX, .5, ZT - .098 * k), (0, -1, 0)); Rk = out_frame(n); ck = p + n * .010
            def bainha(P): q = (P - ck) @ Rk; w = .0165 - .10 * np.maximum(q[:, 2] - .020, 0); return smax(smax(np.abs(q[:, 0]) - w, np.abs(q[:, 1]) - .0062, .004), np.abs(q[:, 2] - .010) - .052, .003) + DET[0] * (.0009 * gs(np.abs(q[:, 0]) - w + .004, .0010) - .0010 * step2(q[:, 2], -.034, -.022)) * (q[:, 1] > 0)
            def cabo(P): q = (P - ck) @ Rk; return np.minimum(box(q, (0, .0005, -.078), (.0105, .0078, .036), .0045) + DET[0] * .0009 * (np.abs(((q[:, 2] + 1) % .0085) - .00425) < .0013), box(q, (0, 0, -.0435), (.019, .0062, .0034), .002))
            add('faca', [(bainha, TAG['tab']), (cabo, HARD)], p - .15, p + .15, 260, vox=.0012, weight=stuck_to(p, TW), cage=.004)
        else:               # chapa de aço no peito, amassada e rebitada, com a cartucheira por cima
            zc, hz = ZT - .100 * k, .098 * k
            def chapa(P):
                x, z = np.abs(P[:, 0]), P[:, 2] - zc; o = smax(rrect(P[:, 0], z, 0, 0, .142 * k, hz, .012), (x * .70 + z * .72) - .148 * k, .006); o = smax(o, .070 * k - np.hypot(P[:, 0], z - hz - .012), .006); b = torso(P, .036) + .0030 * np.abs(noise(P, .07, 3))
                rv = np.hypot(np.minimum(np.abs(x - .118 * k), np.abs(x - .040 * k)), np.abs(np.abs(z + .010) - hz + .024)); b = b - DET[0] * (.0032 * smoothstep(.0055, .0035, rv) + .0012 * gs(o + .008, .003) - .0010 * fbm(P, .02, 8)); return smax(smax(smax(b, -(torso(P, .029)), .001), o, .003), .02 - P[:, 1], .01)
            def cinto(P): return smax(smax(smax(torso(P, .0425), -torso(P, .037), .001), np.abs(sashu(P)) - .024, .002), np.maximum(np.maximum(ZB + .15 * k - P[:, 2], P[:, 2] - ZT + .012), .02 - P[:, 1]), .003)
            def balas(P): v = ((P[:, 0] + SK) * -.57 + (P[:, 2] - ZW) * .82) % .0175 - .00875; u = sashu(P); return smax(np.hypot(v, torso(P, .0465)) - .0064 + .0022 * smoothstep(.020, .030, u), np.maximum(np.abs(u - .003) - .031, np.maximum(np.maximum(ZB + .165 * k - P[:, 2], P[:, 2] - ZT + .022), .02 - P[:, 1])), .002)
            add('chapa', [(chapa, SHELL)], (-.20 * k, 0, ZT - .23 * k), (.20 * k, .34, ZT + .03), 700, vox=.0016, uv=1.15, weight=TW, cage=.006)
            add('balas', [(cinto, VEST), (balas, Mat('#a87c34', .38, metal=.85, wear=.3))], (-.20 * k, 0, ZT - .22 * k), (.20 * k, .36, ZT + .01), 900, vox=.0013, uv=1.1, weight=TW, cage=.004)

BH = .024
belt = (lambda P: smax(torso(P, .0265) - bind(np.abs(P[:, 2] - ZW) - BH, .005) - DET[0] * .0016 * step2(P[:, 2] - ZW, -.013, .013) * (.5 + .5 * np.sqrt(np.clip(1 - np.abs(((np.arctan2(P[:, 0], P[:, 1]) * .16 / .038) % 1) * 2 - 1) ** 8, 0, 1))), np.abs(P[:, 2] - ZW) - BH, .003))
by = float(raycast(belt, (0, .5, ZW), (0, -1, 0))[0][1])
add('belt', [(belt, VEST), (lambda P: buckle(P, (0, by, ZW), np.stack([A(0, 0, 1), A(0, 1, 0), A(1, 0, 0)], 1), .044, .064, .006), HARD)], (-.26 * k, -.26, ZW - .05), (.26 * k, .28, ZW + .05), 620, vox=.0022, weight=B.only('pelvis', 'spine_01'), cage=.006, cull=[lambda P: torso(P, .010)], margin=0.)


if POLICE:                 # cós: a camisa por dentro da calça deixava um vão embaixo do cinto
    add('waist', [(lambda P: smax(torso(P, .0195), np.abs(P[:, 2] - ZW + .034) - .034, .004), LEG)], (-.26 * k, -.26, ZW - .09), (.26 * k, .28, ZW + .02), 420, vox=.0024, weight=B.only('pelvis', 'spine_01'), cage=.006, cull=[lambda P: torso(P, .004)], margin=0., detail=1.)


BW = B.only('pelvis', 'spine_01')
if POLICE and HEAVY:       # proteção da virilha, pendurada no cinto
    def virilha(P):
        z = P[:, 2] - ZW + .085; w = .085 - .22 * np.maximum(-z, 0); o = rrect(P[:, 0], z, 0, 0, 1, .068, .02); o = smax(o, np.abs(P[:, 0]) - w, .015); y = P[:, 1] - by + .010 + 1.6 * P[:, 0] ** 2 + .10 * np.maximum(-z, 0); return smax(np.abs(y) - .0085 - bind(o) - DET[0] * .0014 * fbm(P, .05, 3) - molle(P[:, 0], z + .068 - .030, o < -.014), o, .004)
    add('groin', [(virilha, VEST2)], (-.12, by - .09, ZW - .18), (.12, by + .05, ZW), 420, vox=.0016, weight='pelvis', cage=.006, uv=1., detail=.8)


def stuck(p):
    """peça dura presa ao cinto: os pesos do ponto onde ela encosta, iguais na peça toda"""
    w = BW(A(*p)[None].astype(F)); return lambda P: np.repeat(w, len(P), 0)


def side(name, ang, z, w, h, d, o=.026, tris=330, **kw):
    a = np.radians(ang); dr = A(np.sin(a), np.cos(a), 0); p, n = raycast(lambda P: torso(P, o), dr * .5 + A(0, 0, z), -dr); n = norm(A(n[0], n[1], 0)); c = p + n * d * .42
    add(name, tag(cloth_pouch(c, out_frame(n), w, h, d, .42, seed=int(ang))), c - .13, c + .13, tris, vox=.0014, weight=stuck(p), cage=.005, detail=.6)


side('pouchA', -78, ZW - .035, .105, .125, .050)
if POLICE or not HEAVY: side('pouchB', 150, ZW - .025, .12, .11, .050)          # a aba do casaco do pesado ocupa as costas
if not POLICE and SCOUT: side('bag', -125, ZW - .02, .165, .135, .064, .028, 420)
th = B.limbs['thigh_r']; hc = J['thigh_r'] + th.d * .19 * k + A(.112 * k, .012, 0); HR = out_frame(norm(A(1, .1, .1)), up=-th.d); vth = lambda P, g: smax(B.vol(P, g), -B.vol(P, g - .010), .002)
hol = lambda P: smin(box(P, hc, (.034, .020, .066), .012, HR), box(P, hc + th.d * .072 + A(0, .012, 0), (.021, .016, .038), .010, HR), .02)
grip = lambda P: box(P, hc - th.d * .088 + A(.002, -.016, 0), (.020, .013, .038), .009, HR @ rot((0, 1, 0), 16))
drop = lambda P: box(P, hc - th.d * .145 + A(-.014, 0, 0), (.020, .006, .095), .004, HR)
if True:            # coldre rígido em placa de perna, com a pistola aparecendo; local: trás, fora, cima
    lq = lambda P: (P - hc) @ HR
    def hol(P):
        q = lq(P); w = .026 - .10 * np.maximum(-q[:, 2] - .010, 0); b = smax(smax(np.abs(q[:, 0] + .10 * np.maximum(-q[:, 2], 0) * 0) - w, np.abs(q[:, 1]) - .0155, .006), np.abs(q[:, 2] + .012) - .066, .004); return b + DET[0] * (.0010 * gs(np.abs(q[:, 0]) - w + .008, .0012) - .0012 * step2(q[:, 2], .036, .050)) * (q[:, 1] > 0)
    def grip(P):
        q = lq(P); sl = box(q, (-.004, 0, .074), (.0165, .0125, .026), .003) + DET[0] * .0011 * (np.abs(((q[:, 2] + 1) % .0044) - .0022) < .0011) * (np.abs(q[:, 1]) > .008) * (q[:, 2] > .082); g_ = box(q, (.042, 0, .070), (.040, .0140, .0180), .006, rot((0, 1, 0), 16)) + DET[0] * .0007 * (np.abs(((q[:, 0] + q[:, 2] + 1) % .0042) - .0021) < .0009) * (q[:, 0] > .02); bs_ = box(q, (.083, 0, .0585), (.0045, .0152, .0205), .003, rot((0, 1, 0), 16)); return union([sl, g_, bs_], .002)
    def drop(P):
        q = lq(P); pl = smax(box(q, (0, -.021, -.004), (.043, .0042, .058), .003), -(np.hypot(q[:, 0] - .030, q[:, 2] - .036) - .006), .001); st_ = box(q, (.004, -.0205, .115), (.019, .0024, .062), .001) - tape(q[:, 0] - .004, .0175, .0008); hd_ = smax(smax(box(q, (-.006, 0, .062), (.0215, .0165, .0055), .003), -box(q, (-.006, 0, .062), (.0180, .0132, .03), .002), .001), 0 * q[:, 0] - 1, .001); return union([pl, st_, hd_])
add('holster', [(hol, RUB if POLICE else VEST), (grip, HARD), (drop, VEST)], (.0, -.20, .52 * k), (.36, .20, 1.0 * k), 950, vox=.0021, weight='thigh_r', cage=.006)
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
    def aperta(V):          # a malha densa e a leve apertam igual, senão o pano leve fura a correia
        s, r_, a = pol(V); leg = ((V[:, 0] > 0) == (c[0] > 0)) & (r_ < .17); lim = np.interp(a, ac, R_, period=2 * np.pi) - .0025; w = leg * smoothstep(hw + .022, hw + .003, np.abs(s)) * (r_ > lim); ax = c + s[:, None] * d; return (ax + (V - ax) * ((lim / np.maximum(r_, 1e-4) - 1) * w + 1)[:, None]).astype(F)
    Vp_.mesh = (aperta(V), Vp_.mesh[1]); Vp_.base = (aperta(Vp_.base[0]), Vp_.base[1])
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
        d = smax(smax(ellipsoid(P, kn + A(0, .010, .004), A(.070, .076, .096) * big), rrect(P[:, 0], P[:, 2], kn[0], kn[2] - .002, .054 * big, .078 * big, .03), .012), kn[1] + .020 - P[:, 1], .01)
        return d + DET[0] * .003 * np.exp(-((np.abs(P[:, 2] - kn[2]) - .026) / .003) ** 2)
    for i, dz in enumerate((.052, -.058)): wrap(f'kst{sd}{i}', A(kn[0], kn[1] - .012, kc[2] + dz), A(0, 0, 1))
    add('knee' + sd.upper(), [(pad, HARD)], kc - .15, kc + .15, 300, vox=.0021, cage=.006,
        weight=lambda P, kn=kc, sd=sd: (lambda W, m: (W.__setitem__((slice(None), B.bi['thigh_' + sd]), .45 * m + (1 - m) * smoothstep(-.03, .03, P[:, 2] - kn[2])), W.__setitem__((slice(None), B.bi['calf_' + sd]), 1 - W[:, B.bi['thigh_' + sd]]), W)[2])(np.zeros((len(P), len(B.bi)), F), smoothstep(.0, .035, P[:, 1] - kn[1])))

exec(open(os.path.join(HERE, 'headgear.py'), encoding='utf-8').read())

forge.build(f'{TEAM}_{ROLE}', H, lambda P: B.near(P, 8), parts, OUT, TEX, res=RES, dirt=.40 if POLICE else .52, total=24000, preview=PREVIEW, lods=(1., .42, .18, .04), skin=SKIN, shell=(900, chart),
            far=dict(patchF=2.6, patchB=2.6, head=1.7, helmet=1.5, goggles=1.7, belt=1.6, waist=1.3, eyer=.9, eyel=.9, lace=.6, torn=0, hol0=.5, hol1=.5, bootL=.8, bootR=.8, cuffL=.8, cuffR=.8))
if PREVIEW:
    from bl import shot
    shot(f'{OUT}/{TEAM}_{ROLE}_pv', ('front', 'q', 'side', 'back'), (0, .05, .92 * k), 1.95 * k, (430, 800), color='VERTEX')
    z = B.eye[2] - .12
    shot(f'{OUT}/{TEAM}_{ROLE}_pc', ('front', 'q', 'side'), (0, .08, z), .66, (640, 640), color='VERTEX')
