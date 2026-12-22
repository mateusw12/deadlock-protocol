import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from sdf import *
from body import *
from pipeline import Part, build, cloth_chart, HERE
from gear import Kit

argv = sys.argv[sys.argv.index('--') + 1:]
TEX, OUT = argv[0], argv[1]
RES = int(argv[2]) if len(argv) > 2 and argv[2].isdigit() else 2048

B = Body(shoulder=.187, limb=.98, torso=.98, arm=.97)
J = B.J
GREY = Mat('#7f8278', .88, linen=1.)
GREY2 = Mat('#62665e', .86, denim=1.)
OLIVE = Mat('#6d6d52', .9, denim=1.)
OLIVE2 = Mat('#5a5b45', .88, denim=1.)
RIG = Mat('#4c4d47', .85, denim=.8, linen=.3)
RIG2 = Mat('#5b5c54', .85, denim=.8, linen=.3)
MAG = Mat('#34363a', .5, wear=.8)
AMBER = Mat('#d98a1e', .75, linen=.6)
BLACK = Mat('#3a3b3c', .82, linen=.8)
RUB = Mat('#33322f', .8, wear=.3)
BOOT = Mat('#574c3e', .8, leather=1., wear=.3)
GLOVE = Mat('#45453f', .8, leather=.9)
LENS = Mat('#c9791a', .10, emis=.25)
FRAME = Mat('#3b3d3f', .5, wear=.7)

jacket = B.jacket(grow=.010, hem=.905, seed=3, fold=1.0, collar=False, flare=.020, pocket=None)
pants = B.pants(grow=.004, seed=8, pocket=.30)


# ---- hood up over the head
def hood_outer(P, g=0.):
    d = ellipsoid(P, (0, -.024, 1.706), (.093 + g, .114 + g, .110 + g))
    d = smin(d, ellipsoid(P, (0, .052, 1.764), (.066 + g, .055 + g, .036 + g)), .04)       # peak over the brow
    d = smin(d, ellipsoid(P, (0, -.070, 1.630), (.078 + g, .080 + g, .115 + g)), .05)     # slack at the back
    d = smin(d, ellipsoid(P, (0, .018, 1.612), (.080 + g, .082 + g, .070 + g)), .04)
    d = smin(d, ellipsoid(P, (0, -.014, 1.522), (.118 + g, .104 + g, .044 + g)), .04)      # cowl around the neck
    return d


HF = [((0, .10, 1.795), (0, .02, 1.80), .01, .0),
      ((.02, .10, 1.560), (.12, -.02, 1.600), .010, .010), ((-.03, .10, 1.545), (-.12, -.04, 1.585), .010, .010),
      ((.0, .11, 1.525), (.12, .02, 1.530), .010, .010), ((-.01, .11, 1.520), (-.12, .03, 1.535), .010, .008),
      ((.07, .05, 1.79), (.05, -.12, 1.74), .009, .006), ((-.07, .05, 1.79), (-.06, -.12, 1.72), .009, .006),
      ((.09, -.06, 1.58), (.02, -.15, 1.62), .012, .010), ((-.09, -.06, 1.57), (-.01, -.15, 1.60), .012, .010),
      ((.0, .06, 1.832), (.0, -.13, 1.77), .003, .004)]


def hood(P):
    o = hood_outer(P) - drag_folds(P, HF) - .003 * fbm(P, .05, 11)
    inner = hood_outer(P, -.013)
    # face opening: tall oval facing +Y
    q = P - A(0, 0, 1.690)
    op = np.sqrt((q[:, 0] / .072) ** 2 + (np.where(q[:, 2] > 0, q[:, 2] / .066, q[:, 2] / .082)) ** 2) - 1
    op = op * .075
    op = smax(op, .015 - P[:, 1], .02)
    rim = np.exp(-((op - .008) / .009) ** 2) * (P[:, 1] > .02)
    d = smax(o - .005 * rim, -inner, .006)
    d = smax(d, -op, .008)
    return smax(d, 1.485 + .02 * np.cos(P[:, 0] * 12) - P[:, 2], .008)


# ---- goggles
def gog(P, g, hu, hv, r):
    """slab following a head-sized ellipse, cut by a rounded rectangle"""
    e = ellipsoid(P, (0, -.010, 1.700), (.088 + g, .122 + g, .16 + g))
    reg = rrect(P[:, 0], P[:, 2], 0, 1.700, hu, hv, r)
    nose = np.hypot(P[:, 0] / .7, P[:, 2] - 1.658) - .020
    return smax(smax(smax(e, reg, .006), -nose, .008), .045 - P[:, 1], .01)


g_frame = lambda P: smax(gog(P, .012, .078, .036, .026), -gog(P, .030, .064, .0245, .018), .003)
g_lens = lambda P: gog(P, .005, .068, .028, .020)
g_strap = lambda P: smax(ellipsoid(P, (0, -.012, 1.704), (.083, .103, .15)), np.abs(P[:, 2] - 1.704) - .016, .003)


# ---- slim chest rig
def belt_panel(P):
    s = B.torso(P, .020)
    return smax(s, rrect(P[:, 0], P[:, 2], 0, 1.215, .5, .062, .015), .006)


def rig_front(P):
    s = B.torso(P, .027)
    d = smax(smax(s, rrect(P[:, 0], P[:, 2], 0, 1.225, .140, .082, .02), .006), -P[:, 1], .01)
    return d - webbing(P, 1.155, 1.30, .13, .0015)


def straps(P):
    x = np.abs(P[:, 0])
    s = B.d_torso(P, .019)
    cx = .098 + .03 * smoothstep(1.36, 1.48, P[:, 2]) - .02 * smoothstep(1.3, 1.36, P[:, 2]) * (P[:, 1] > 0)
    d = smax(s, np.abs(x - cx) - .021, .004)
    return smax(d, 1.26 - P[:, 2], .004)


def surf(x, z, back=False):
    y = -1 if back else 1
    return raycast(lambda P: B.torso(P, .027 if not back else .020), (x, .5 * y, z), (0, -y, 0))


tag = dict(cloth=RIG2, flap=RIG, hard=MAG, mag=MAG, tab=AMBER)
SUBS = lambda s, **o: [(f, {**tag, **o}[t]) for f, t in s]
parts = []
TB = ((-.30, -.30, 0), (.30, .30, 1.6))
chart = cloth_chart(B)

parts.append(Part('jacket', [(jacket, GREY)], (-.72, -.24, .88), (.72, .24, 1.60), 3300, vox=.0033, chart=chart, under=['hood', 'rig', 'gloveL', 'gloveR'], margin=.012))


def paint_jacket(P, N, at):
    # darker yoke / forearm reinforcement + amber arm band on the left arm
    for sd in 'lr':
        t = B.fore[sd].coords(P)
        a = (B.d_arm(P, sd) < .05) & (np.abs(P[:, 0]) > .2)
        at['col'][a & (t[0] > .22) & (t[0] < .93) & (t[2] < .012)] = GREY2['col']
    t = B.upper['l'].coords(P)[0]
    band = (P[:, 0] < -.2) & (np.abs(t - .52) < .085)
    at['col'][band] = AMBER['col']
    y = (P[:, 2] > 1.40 - .05 * np.abs(P[:, 0]) / .2) & (np.abs(P[:, 0]) < .23) & (B.torso(P) < B.d_arm(P, 'r') + .1)
    at['col'][y] = GREY2['col']
    zip_ = (np.abs(P[:, 0]) < .006) & (P[:, 1] > 0)
    at['col'][zip_] = A(*GREY2['col']) * .6


parts[-1].paint = paint_jacket
parts.append(Part('pants', [(pants, OLIVE)], (-.36, -.24, .17), (.36, .24, 1.02), 2700, vox=.0033, chart=chart, under=['jacket', 'bootsL', 'bootsR'], margin=.010, weight='legs'))
def cords(P):
    x = np.abs(P[:, 0])
    Q = np.stack([x, P[:, 1], P[:, 2]], 1)
    return union([capsule(Q, (.030, .088, 1.545), (.034, .112, 1.500), .0032), capsule(Q, (.034, .112, 1.500), (.036, .128, 1.435), .0032),
                  capsule(Q, (.036, .128, 1.440), (.036, .129, 1.418), .0052)])


parts.append(Part('hood', [(hood, GREY), (cords, AMBER)], (-.17, -.25, 1.44), (.17, .18, 1.87), 1500, vox=.0028, under=[],
                  chart=lambda C, N: np.where(hood_outer(C.astype(F)) > -.0085, 0, 100) + (C[:, 0] > 0), weight=lambda P: _hoodw(P)))
parts.append(Part('head', [(B.head, BLACK)], (-.11, -.13, 1.50), (.11, .15, 1.83), 420, vox=.0025, weight='torso',
                  under=[lambda P: smax(hood_outer(P, -.013), .035 - P[:, 1], .001) + .0, 'goggles'], margin=.004))
parts.append(Part('goggles', [(g_frame, FRAME), (g_lens, LENS), (g_strap, RIG)], (-.12, -.13, 1.62), (.12, .16, 1.78), 620, vox=.0018, weight='head', uv=1.35,
                  under=[lambda P: smax(hood_outer(P, -.010), .05 - P[:, 1], .001)], margin=.0))


def _hoodw(P):
    W = B.weights(P, 'torso')
    z = P[:, 2]
    W[:] = 0
    h = smoothstep(1.535, 1.64, z)
    c = smoothstep(1.575, 1.50, z)
    n = np.clip(1 - h - c, 0, 1)
    W[:, IDX['head']], W[:, IDX['neck']], W[:, IDX['chest']] = h, n, c
    return W


# rig
parts.append(Part('rig', [(belt_panel, RIG), (rig_front, RIG2), (straps, RIG)], (-.26, -.24, 1.10), (.26, .24, 1.60), 1100, vox=.0026, k=.004, weight='torso',
                  under=[jacket], margin=.004))
K = Kit(B, parts, tag, RIG, RUB, FRAME)
K.mags((-.092, 0, .092), 1.215, .027, under=['rig'])
# radio on the left strap, dump pouch and hip pouch
p, n = raycast(lambda P: B.d_torso(P, .019), (-.105, .5, 1.375), (0, -1, 0))
R = out_frame(norm(A(n[0], n[1], .25 * n[2])))
rad = lambda P: box(P, p + n * .012, (.024, .016, .044), .006, R)
ant = lambda P: capsule(P, p + n * .010 + A(-.016, 0, .03), p + n * .006 + A(-.030, -.012, .150), .0042, .003)
knob = lambda P: box(P, p + n * .026 + A(0, 0, .010), (.012, .006, .012), .003, R)
parts.append(Part('radio', [(rad, MAG), (ant, MAG), (knob, AMBER)], p - .1, p + .19, 200, lod=40, vox=.0018, weight=('at', (0, 0, 1.36), 'torso'), under=['rig'], margin=.003))


K.belt(grow=.040)
K.side('pouchA', -78, .925, .115, .135, .055, o=.036)
K.side('pouchB', -140, .945, .10, .10, .05, o=.036)
K.side('pouchC', 140, .945, .13, .11, .055, o=.036)
K.holster('r')


# back: flat hydration pack
def pack(P):
    s = B.torso(P, .055)
    d = smax(smax(s, rrect(P[:, 0], P[:, 2], 0, 1.295, .105 - .02 * smoothstep(1.3, 1.45, P[:, 2]) * 1, .145, .045), .022), P[:, 1], .01)
    d -= .006 * np.exp(-((P[:, 2] - 1.23) / .05) ** 2) * (np.abs(P[:, 0]) < .08)
    for z in (1.20, 1.36):
        d += DET[0] * .003 * np.exp(-((P[:, 2] - z) / .004) ** 2)
    return d - .002 * fbm(P, .04, 5)


pstr = lambda P: smax(smax(B.torso(P, .061), P[:, 1], .01), smax(np.abs(np.abs(P[:, 0]) - .055) - .0095, np.abs(P[:, 2] - 1.29) - .15, .003), .003)
ptab = lambda P: smax(smax(B.torso(P, .066), P[:, 1], .01), rrect(P[:, 0], P[:, 2], 0, 1.385, .022, .010, .004), .003)
parts.append(Part('pack', [(pack, OLIVE2), (pstr, RIG), (ptab, AMBER)], (-.2, -.3, 1.1), (.2, .02, 1.5), 620, vox=.0026, weight='torso', under=['rig', jacket], margin=.004))

# soft knee pads
for sd, sg in (('l', -1), ('r', 1)):
    k = J['shin_' + sd]

    def pad(P, k=k, sd=sd):
        e = ellipsoid(P, k + A(0, .012, .004), (.074, .078, .098))
        r = rrect(P[:, 0], P[:, 2], k[0], k[2] - .002, .052, .078, .03)
        d = smax(smax(e, r, .012), k[1] + .018 - P[:, 1], .01)
        d += DET[0] * .003 * np.exp(-((np.abs(P[:, 2] - k[2]) - .026) / .003) ** 2)
        return d

    def kst(P, k=k, sd=sd):
        t = P[:, 2] - k[2]
        return smax(B.d_leg(P, sd, .009), np.minimum(np.abs(t - .050), np.abs(t + .055)) - .010, .003)
    parts.append(Part('knee' + sd.upper(), [(pad, RUB), (kst, RIG)], k - .13, k + .13, 330, vox=.0024, weight=K.knee_w(sd), under=['pants'], margin=.004))
K.extremities(BOOT, RUB, RIG, GLOVE, RUB, pants=pants)
build('scout', B, parts, 1.76, OUT, TEX, res=RES, dirt=.8)
