import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from sdf import *
from body import *
from pipeline import Part, build, cloth_chart
from gear import Kit

argv = sys.argv[sys.argv.index('--') + 1:]
TEX, OUT, RES = argv[0], argv[1], int(argv[2])

B = Body(shoulder=.180, limb=.95, torso=.955, arm=.94)
J = B.J
CLOAK = Mat('#928a75', .95, hessian=1.)
CLOAK2 = Mat('#7d7664', .95, hessian=1.)
STRIP = Mat('#7b7f74', .95, hessian=.8)
BLUE = Mat('#5f686e', .9, denim=1.)
BLUE2 = Mat('#50575e', .9, linen=1.)
WEB = Mat('#5a5a50', .85, denim=.8)
POU = Mat('#6b6a5b', .86, denim=.9)
RUB = Mat('#37383a', .78, wear=.3)
BOOT = Mat('#544d44', .8, leather=1., wear=.3)
GLOVE = Mat('#4d4f4e', .8, leather=.8)
MET = Mat('#4a4e53', .45, wear=.9)
MASK = Mat('#43474b', .88, linen=.8)
CYAN = Mat('#0cb6e2', .10, emis=1.)

jacket = B.jacket(grow=.006, hem=.915, seed=41, fold=1.0, collar=False, flare=.012)
pants = B.pants(grow=.003, seed=51, fold=1.0, pocket=.30)
parts = []
K = Kit(B, parts, dict(cloth=POU, flap=WEB, hard=MET, mag=MET, tab=BLUE), WEB, RUB, MET)
chart = cloth_chart(B)


# --------------------------------------------------------------------- hood
def hood_outer(P, g=0.):
    d = ellipsoid(P, (0, -.024, 1.704), (.103 + g, .118 + g, .114 + g))
    d = smin(d, ellipsoid(P, (0, .078, 1.760), (.070 + g, .068 + g, .034 + g)), .055)         # long drooping peak
    d = smin(d, ellipsoid(P, (0, -.080, 1.625), (.085 + g, .085 + g, .125 + g)), .06)         # slack falling on the back
    d = smin(d, ellipsoid(P, (0, .020, 1.608), (.098 + g, .096 + g, .072 + g)), .04)
    return smin(d, ellipsoid(P, (0, -.012, 1.525), (.150 + g, .130 + g, .055 + g)), .05)


HF = [((.0, .09, 1.555), (.12, -.02, 1.600), .011, .011), ((-.02, .10, 1.540), (-.12, -.04, 1.590), .011, .012),
      ((.02, .11, 1.520), (.13, .02, 1.535), .011, .010), ((-.03, .11, 1.515), (-.13, .03, 1.530), .010, .010),
      ((.055, .08, 1.780), (.06, -.10, 1.72), .009, .008), ((-.055, .08, 1.780), (-.065, -.10, 1.71), .009, .008),
      ((.08, .03, 1.66), (.03, -.16, 1.68), .011, .009), ((-.08, .03, 1.65), (-.02, -.16, 1.66), .011, .009),
      ((.09, -.05, 1.58), (.02, -.14, 1.61), .012, .012), ((-.09, -.05, 1.57), (-.01, -.14, 1.59), .012, .012)]


def hood(P):
    o = hood_outer(P) - drag_folds(P, HF) - .0045 * fbm(P, .05, 11)
    inner = hood_outer(P, -.013)
    q = P - A(0, 0, 1.690)
    op = (np.sqrt((q[:, 0] / .074) ** 2 + (np.where(q[:, 2] > 0, q[:, 2] / .064, q[:, 2] / .078)) ** 2) - 1) * .072
    op += .004 * noise(P, .022, 3)
    op = smax(op, .02 - P[:, 1], .02)
    d = smax(o - .005 * np.exp(-((op - .008) / .009) ** 2) * (P[:, 1] > .02), -inner, .006)
    d = smax(d, -op, .006)
    return smax(d, 1.478 - P[:, 2] + .012 * noise(P, .05, 8), .008)


def hoodw(P):
    W = B.weights(P, 'torso') * 0
    z = P[:, 2]
    h, c = smoothstep(1.535, 1.64, z), smoothstep(1.575, 1.50, z)
    W[:, IDX['head']], W[:, IDX['neck']], W[:, IDX['chest']] = h, np.clip(1 - h - c, 0, 1), c
    return W


# ------------------------------------------------------------------- mantle
def ragged(u, seed, depth, wid=.045):
    """torn hem: strips of different length; u = arc coordinate in metres"""
    i = np.floor(u / wid)
    f = u / wid - i
    h = lambda k: np.modf(np.abs(np.sin((k + seed) * 127.1) * 43758.5))[0]
    base = h(i) * .65 + .35 * h(np.floor(u / (wid * .5)) + 7)
    cut = np.exp(-((f - .5 + .0) / .5) ** 8)
    return (depth * (base * .8 + .55 * (1 - cut))).astype(F)


def mantle_base(P, g):
    d = union([B.d_torso(P, g), B.upper['l'](P, g), B.upper['r'](P, g)], .06)
    return d


def strips(P, seed=0):
    """overlapping cloth strips used as displacement and colour mask"""
    Q = P * A(1, 1, .16) + (.012 * noise(P, .07, 31))[:, None]
    n = noise(Q, .017, seed) + .5 * noise(Q, .009, seed + 4)
    return smoothstep(.10, .32, n)


def mantle_mid(P):
    """outer face of the mantle sheet without the strips"""
    g = .016 + .042 * smoothstep(1.44, 1.18, P[:, 2])
    th = np.arctan2(P[:, 0], P[:, 1] + .01)
    fold = .010 * np.sin(th * 10 + 2.2 * noise(P, .16, 5)) * smoothstep(1.50, 1.26, P[:, 2]) + .005 * np.sin(th * 23 + 3 * noise(P, .10, 2)) * smoothstep(1.46, 1.30, P[:, 2])
    return mantle_base(P, 0.) - g - fold


def mantle(P):
    b = mantle_mid(P)
    th = np.arctan2(P[:, 0], P[:, 1] + .01)
    o = b - DET[0] * .0055 * strips(P, 2) - .002 * fbm(P, .04, 6)
    d = smax(o, -(b + .013), .003)
    x = np.abs(P[:, 0])
    arc = np.where(x < .2, th * .20, P[:, 1] + 3)
    z0 = 1.165 + ragged(arc, 3, .055) + .05 * smoothstep(.10, .22, x)
    d = smax(d, (z0 - P[:, 2]) * .8, .003)
    for sd in 'lr':
        s = (P - B.upper[sd].a) @ B.upper[sd].d
        ar = np.arctan2(P[:, 1] + .015, 1.44 - P[:, 2] - .8 * (x - .18)) * .09
        d = smax(d, s - .205 + ragged(ar, 11 + (sd == 'l'), .06, .034), .003)
    return smax(d, .070 - np.hypot(x, P[:, 1] + .014), .004)


# ---------------------------------------------------------------- long cape
CAPE = Column([(.40, -.030, .285, .22, .270), (.62, -.028, .262, .20, .240), (.95, -.020, .232, .17, .200), (1.18, -.014, .205, .15, .160),
               (1.36, -.012, .185, .13, .136), (1.47, -.014, .150, .09, .112)], 2.3)


def cape_mid(P):
    z = P[:, 2]
    th = np.arctan2(P[:, 0], -(P[:, 1] + .02))         # 0 at the back
    low = smoothstep(1.40, .60, z)
    fold = (.004 + .020 * low) * np.sin(th * 7.5 + 1.3 * noise(P, (.3, .3, .5), 9) + .6)
    fold += .005 * low * np.sin(th * 17 + 3)
    return CAPE(P, 0.) - fold


def cape(P):
    z = P[:, 2]
    th = np.arctan2(P[:, 0], -(P[:, 1] + .02))
    low = smoothstep(1.40, .60, z)
    b = cape_mid(P)
    o = b - DET[0] * .0045 * strips(P, 8) - .002 * fbm(P, .05, 6)
    d = smax(o, -(b + .012), .003)
    hem = .565 + ragged(th * .25, 5, .13, .052) - .02 * np.cos(th * 2)
    d = smax(d, (hem - z) * .8, .003)
    d = smax(d, z - 1.43, .004)
    edge = -.035 + .055 * low + .010 * np.sin(z * 23)
    return smax(d, P[:, 1] - edge, .004)


def capew(P):
    W = B.weights(P, 'torso')
    z, x = P[:, 2], P[:, 0]
    t = .30 * smoothstep(.92, .60, z)
    r = smoothstep(-.10, .10, x)
    W *= (1 - t)[:, None]
    W[:, IDX['thigh_r']] += t * r
    W[:, IDX['thigh_l']] += t * (1 - r)
    return W


def cpaint(seed):
    def f(P, N, at):
        s = strips(P, seed)[:, None]
        c = np.array(CLOAK['col'], F) * (1 - s) + np.array(STRIP['col'], F) * s
        e = smoothstep(.10, .45, noise(P * A(1, 1, .5), .09, 21))[:, None]
        at['col'][:] = c * (1 - .7 * e) + np.array(CLOAK2['col'], F) * .7 * e
    return f


def jcull(P):
    """jacket hidden by the mantle"""
    d = np.maximum(mantle_base(P, .024), 1.285 - P[:, 2])
    for sd in 'lr':
        d = np.maximum(d, (P - B.upper[sd].a) @ B.upper[sd].d - .112)
    return d


K.add('jacket', [(jacket, BLUE)], (-.72, -.24, .87), (.72, .24, 1.60), 2300, vox=.0033, chart=chart,
      under=[lambda P: jcull(P), 'gloveL', 'gloveR', 'rig'], margin=.012)
K.add('pants', [(pants, BLUE2)], (-.36, -.24, .17), (.36, .24, 1.02), 2300, vox=.0033, chart=chart, under=['jacket', 'bootsL', 'bootsR'], margin=.010, weight='legs')
K.add('hood', [(hood, CLOAK)], (-.20, -.25, 1.44), (.20, .20, 1.86), 1300, vox=.0028, weight=hoodw, paint=cpaint(4), chart=lambda C, N: _hchart(C, N), under=[lambda P: np.maximum(mantle_base(P, .012), P[:, 2] - 1.53)], margin=.006)
K.add('mantle', [(mantle, CLOAK)], (-.46, -.30, 1.10), (.46, .30, 1.62), 1900, vox=.0030, weight='arms', paint=cpaint(2), under=['hood'], margin=.004, chart=lambda C, N: _mchart(C, N), shell='single', lod=330)
K.add('cape', [(cape, CLOAK)], (-.36, -.36, .48), (.36, .12, 1.46), 1700, vox=.0032, weight=capew, paint=cpaint(8), under=[], chart=lambda C, N: _cchart(C, N), shell='double', lod=440)


def _mchart(C, N):
    out = mantle_mid(C.astype(F)) > -.0065
    return np.where(out, 0, 100) + (C[:, 1] > -.01) * 2 


def _hchart(C, N):
    out = (hood_outer(C.astype(F)) > -.0085)
    return np.where(out, 0, 100) + (C[:, 0] > 0) * 1


def _cchart(C, N):
    return np.where(cape_mid(C.astype(F)) > -.006, 0, 100)


K.add('head', [(B.head, MASK)], (-.11, -.13, 1.50), (.11, .15, 1.83), 420, vox=.0025, weight='torso',
      under=[lambda P: np.maximum(hood_outer(P, -.013), .035 - P[:, 1])], margin=.004)

# ------------------------------------------------- monocular on the right eye
ey = A(.032, .0, 1.697)
tube = lambda P: np.minimum(cylinder(P, ey + A(0, .128, 0), (0, 1, 0), .0205, .036, .003), cylinder(P, ey + A(0, .160, 0), (0, 1, 0), .0265, .012, .003))
lens = lambda P: ellipsoid(P, ey + A(0, .170, 0), (.0225, .0075, .0225))
ring = lambda P: np.minimum(cylinder(P, ey + A(0, .112, 0), (0, 1, 0), .0235, .006, .002), box(P, ey + A(.024, .130, .008), (.010, .018, .007), .003))
plate = lambda P: smax(smax(ellipsoid(P, (0, -.010, 1.700), (.092, .126, .16)), rrect(P[:, 0], P[:, 2], 0, 1.697, .068, .026, .012), .005), .05 - P[:, 1], .01)
K.add('optic', [(tube, MET), (lens, CYAN), (ring, RUB), (plate, MET)], (-.09, .03, 1.62), (.09, .20, 1.77), 560, lod=80, vox=.0016, weight='head', uv=1.4, under=['head'], margin=.002)


# ---------------------------------------------------------------- chest rig
def rig(P):
    d = smax(B.torso(P, .028), rrect(P[:, 0], P[:, 2], 0, 1.125, .5, .060, .012), .006)
    return d - webbing(P, 1.07, 1.18, .15, .0018)


K.add('rig', [(rig, WEB)], (-.26, -.24, 1.03), (.26, .24, 1.22), 420, vox=.0026, weight='torso', under=[jacket], margin=.004)
K.mags((-.095, 0, .095), 1.115, .028, (.080, .125, .036), under=['rig'])
K.belt(.958, .032)
K.side('pouchA', -70, .925, .105, .13, .05, o=.030)
K.side('pouchB', 62, .935, .09, .10, .045, o=.030)
K.holster('l', .104)
for sd in 'lr':
    k = J['shin_' + sd]

    def wrap(P, sd=sd):
        """cloth wraps on the shins"""
        t = B.shin[sd].coords(P)[0]
        z = P[:, 2] + .25 * P[:, 1] * (1 if sd == 'r' else -1)
        d = B.shin[sd](P, .016 + .004 * np.abs(np.modf(z / .034)[0]))
        return smax(d, (np.abs(t - .50) - .23) * .4, .004)
    m = (k + J['foot_' + sd]) / 2
    K.add('wrap' + sd.upper(), [(wrap, CLOAK2)], m - .16, m + .16, 220, lod=64, vox=.0026, weight='shin_' + sd, under=['pants'], margin=.004)
K.extremities(BOOT, RUB, WEB, GLOVE, RUB, pants=pants)

build('marksman', B, parts, 1.80, OUT, TEX, res=RES, dirt=.9, emissive=True)
