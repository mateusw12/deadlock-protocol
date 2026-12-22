import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from sdf import *
from body import *
from pipeline import Part, build, cloth_chart
from gear import Kit

argv = sys.argv[sys.argv.index('--') + 1:]
TEX, OUT, RES = argv[0], argv[1], int(argv[2])

B = Body(shoulder=.216, limb=1.17, torso=1.20, arm=1.24, legsep=.026)
J = B.J
SUIT = Mat('#4d5156', .9, denim=1.)
SUIT2 = Mat('#43464a', .9, linen=1.)
ARM = Mat('#4c5258', .50, wear=1., metal=.0)
ARM2 = Mat('#3e4348', .56, wear=.9)
RUST = Mat('#7a2a12', .55, wear=.9)
WEB = Mat('#45474a', .85, denim=.8)
POU = Mat('#55585a', .86, denim=.9)
RUB = Mat('#3a3a3b', .78, wear=.3)
BOOT = Mat('#403e3c', .75, leather=1., wear=.4)
GLOVE = Mat('#434548', .8, leather=.8)
STEEL = Mat('#8b8d90', .38, metal=.85, wear=.6)
VISOR = Mat('#b8300c', .10, emis=.45)
DARK = Mat('#2b2d30', .6)

jacket = B.jacket(grow=.008, hem=.915, seed=21, fold=1.05, collar=False, flare=.012)
pants = B.pants(grow=.006, seed=31, fold=1.1, pocket=None)
parts = []
K = Kit(B, parts, dict(cloth=POU, flap=WEB, hard=STEEL, mag=ARM2, tab=RUST), WEB, RUB, STEEL)
chart = cloth_chart(B)
K.add('jacket', [(jacket, SUIT)], (-.78, -.28, .87), (.78, .28, 1.62), 2300, vox=.0035, chart=chart, under=['vest', 'plates', 'gloveL', 'gloveR', 'collar', 'pauldL', 'pauldR'], margin=.010)
K.add('pants', [(pants, SUIT2)], (-.42, -.28, .17), (.42, .28, 1.02), 2000, vox=.0035, chart=chart, under=['jacket', 'bootsL', 'bootsR', 'shinL', 'shinR'], margin=.010, weight='legs')


# ------------------------------------------------------------------- helmet
def dome0(P, g=0.):
    d = ellipsoid(P, (0, -.018, 1.722), (.112 + g, .136 + g, .122 + g))
    return smin(d, ellipsoid(P, (0, -.055, 1.690), (.104 + g, .105 + g, .105 + g)), .03)


def jaw0(P, g=0.):
    d = ellipsoid(P, (0, .004, 1.655), (.104 + g, .134 + g, .112 + g))
    # faceted front
    x = np.abs(P[:, 0])
    d = smax(d, x * .62 + P[:, 1] * .785 - .1165 - g, .012)
    d = smax(d, -P[:, 2] * .80 + P[:, 1] * .60 + 1.2045 - g, .012)
    return d


def brow(P):
    """height of the dome's lower edge"""
    y = P[:, 1]
    return 1.722 - .050 * smoothstep(.02, -.03, y) - .035 * smoothstep(-.03, -.09, y)


def dome(P):
    d = smax(dome0(P), brow(P) - P[:, 2], .004)
    rim = np.exp(-((P[:, 2] - brow(P) - .007) / .006) ** 2)
    d -= .004 * rim
    # seam lines
    d += DET[0] * .0028 * np.exp(-((np.abs(P[:, 0]) - .060 + .02 * smoothstep(1.76, 1.84, P[:, 2])) / .0022) ** 2) * (P[:, 2] > 1.74)
    return d


def crest(P):
    s = dome0(P, .010)
    return smax(smax(s, np.abs(P[:, 0]) - .021, .005), np.where(P[:, 1] > 0, 1.758, 1.668) - P[:, 2], .004)


def mask(P):
    d = smax(jaw0(P), P[:, 2] - 1.683, .004)
    d = smax(d, 1.560 + .012 * smoothstep(.05, -.05, P[:, 1]) - P[:, 2], .006)
    d = smax(d, -.045 - P[:, 1], .004)
    # breathing slots
    x = np.abs(P[:, 0])
    for zz in (1.606, 1.622, 1.638):
        d += DET[0] * .005 * smoothstep(.0045, .002, np.abs(P[:, 2] - zz - .12 * (x - .04))) * (x > .018) * (x < .060) * (P[:, 1] > .05)
    d += DET[0] * .0025 * np.exp(-((x - .078) / .0022) ** 2)
    return d


def visor(P):
    d = np.minimum(jaw0(P, -.006), dome0(P, -.007))
    d = smax(d, np.abs(P[:, 2] - 1.705) - .030, .003)
    return smax(d, .0 - P[:, 1], .003)


def cups(P):
    Q = P * A(1, 1, 1); Q[:, 0] = np.abs(Q[:, 0])
    d = cylinder(Q, (.112, -.022, 1.690), (1, 0, .05), .034, .014, .006)
    return np.minimum(d, cylinder(Q, (.124, -.022, 1.690), (1, 0, .05), .017, .008, .003))


def cupbolt(P):
    Q = P * A(1, 1, 1); Q[:, 0] = np.abs(Q[:, 0])
    return cylinder(Q, (.131, -.022, 1.690), (1, 0, .05), .010, .004, .001)


K.add('helmet', [(dome, ARM), (mask, ARM2), (visor, VISOR), (cups, ARM2), (cupbolt, STEEL), (crest, RUST)], (-.16, -.19, 1.53), (.16, .17, 1.87), 1500, vox=.0019,
      weight='head', uv=1.2, under=[lambda P: ellipsoid(P, (0, -.015, 1.70), (.094, .118, .105))], margin=.0)
K.add('neck', [(lambda P: capsule(P, (0, -.022, 1.48), (0, -.012, 1.63), .078, .074) - .003 * np.sin(P[:, 2] * 330), DARK)], (-.1, -.12, 1.45), (.1, .1, 1.66), 130, lod=24, vox=.003, weight='torso', under=['helmet'], margin=.0)


def collar(P):
    q = P - A(0, -.016, 0)
    th = np.arctan2(q[:, 0], q[:, 1])
    r = np.hypot(q[:, 0] / 1.10, q[:, 1]) - .118 + .15 * (P[:, 2] - 1.53)
    top = 1.572 - .034 * np.exp(-(th / .75) ** 2)
    d = smax(np.abs(r) - .009, P[:, 2] - top, .008)
    d = smax(d, 1.455 - P[:, 2], .006)
    d = np.minimum(d, smax(np.hypot(q[:, 0] / 1.10, q[:, 1]) - .115, np.abs(P[:, 2] - 1.485) - .032, .004))
    return d - .003 * np.exp(-((P[:, 2] - top + .010) / .006) ** 2)


K.add('collar', [(collar, SUIT2)], (-.17, -.17, 1.42), (.17, .15, 1.62), 420, vox=.0028, weight=lambda P: B.weights(P * A(1, 1, 0) + A(0, 0, 1.45), 'torso'), under=[jacket, 'vest', 'plates'], margin=.005)


# --------------------------------------------------------------------- vest
def tz(P, g): return B.torso(P, g)


def cummer(P):
    d = smax(tz(P, .034), np.abs(P[:, 2] - 1.175) - .115, .008)
    return d - webbing(P, 1.075, 1.28, .5, .002) - .001 * fbm(P, .04, 2)


def vstraps(P):
    x = np.abs(P[:, 0])
    d = smax(B.d_torso(P, .032), np.abs(x - .115) - .034, .006)
    return smax(d, 1.33 - P[:, 2], .004)


def region(P, cz, hz, hx, cut):
    x, z = np.abs(P[:, 0]), P[:, 2]
    r = rrect(P[:, 0], z, 0, cz, hx, hz, .014)
    return smax(r, (x + (z - cz - hz)) * .7071 - (hx - cut) * .7071, .006)


def chest(P):
    d = smax(smax(tz(P, .062), region(P, 1.315, .125, .172, .070), .007), -P[:, 1], .01)
    x, z = np.abs(P[:, 0]), P[:, 2]
    # raised centre and seams
    d += DET[0] * .004 * np.exp(-((z - 1.262) / .0028) ** 2)
    d += DET[0] * .004 * np.exp(-((x - .062 - .25 * (z - 1.262)) / .0028) ** 2) * (z > 1.262)
    return d


def chest2(P):
    x, z = np.abs(P[:, 0]), P[:, 2]
    return smax(smax(tz(P, .070), rrect(P[:, 0], z, 0, 1.352, .046, .052, .008), .006), -P[:, 1], .01)


def rchip(P):
    return smax(smax(tz(P, .069), rrect(P[:, 0], P[:, 2], -.115, 1.335, .022, .045, .005), .004), -P[:, 1], .01)


def lames(P):
    r = []
    for i, z in enumerate((1.178, 1.118, 1.058)):
        g = .054 - .004 * i + .10 * (z - P[:, 2] + .03)
        d = smax(tz(P, 0) - g, rrect(P[:, 0], P[:, 2], 0, z, .150 - .014 * i, .036, .012), .006)
        r.append(smax(d, -P[:, 1], .01))
    return union(r)


def backpl(P):
    d = smax(smax(tz(P, .050), region(P, 1.30, .135, .165, .06), .007), P[:, 1], .01)
    return d


K.add('vest', [(cummer, POU), (vstraps, WEB)], (-.32, -.30, 1.04), (.32, .30, 1.62), 800, vox=.003, weight='torso', under=[jacket, 'plates'], margin=.004)
K.add('plates', [(chest, ARM), (chest2, ARM2), (rchip, RUST), (lames, ARM2), (backpl, ARM2)], (-.22, -.28, 1.0), (.22, .30, 1.48), 1150, vox=.0025,
      weight=lambda P: platew(P), under=[lambda P: tz(P, .008)], margin=.002)


def platew(P):
    """chest plates rigid, abdominal lames follow the waist"""
    Q = P.copy(); Q[:, 2] = np.where(P[:, 2] > 1.20, 1.31, P[:, 2])
    return B.weights(Q, 'torso')


# ---------------------------------------------------------------- back unit
def bk_box(P):
    d = box(P, (0, -.218, 1.335), (.115, .062, .150), .022)
    d = smax(d, (-P[:, 1] * .8 + P[:, 2] * .6) - 1.055, .012)
    for z in (1.24, 1.26, 1.28, 1.30):
        d += DET[0] * .004 * smoothstep(.005, .003, np.abs(P[:, 2] - z)) * (np.abs(P[:, 0]) < .07) * (P[:, 1] < -.25)
    return d


def bk_can(P):
    Q = P * A(1, 1, 1); Q[:, 0] = np.abs(Q[:, 0])
    d = capsule(Q, (.128, -.205, 1.24), (.128, -.200, 1.42), .034)
    return d - .003 * np.exp(-((np.abs(Q[:, 2] - 1.33) - .06) / .006) ** 2)


bk_str = lambda P: box(P, (0, -.262, 1.375), (.119, .030, .016), .004)
hose = lambda P: union([capsule(P, a, b, .0115) - .0015 * np.sin((P[:, 2] + P[:, 1]) * 500) for a, b in
                        (((-.10, -.215, 1.45), (-.115, -.175, 1.535)), ((-.115, -.175, 1.535), (-.105, -.10, 1.595)), ((-.105, -.10, 1.595), (-.095, -.045, 1.625)))], .01)
K.add('back', [(bk_box, ARM), (bk_can, ARM2), (bk_str, RUST)], (-.19, -.31, 1.15), (.19, -.10, 1.52), 620, vox=.0026, weight='chest', under=['plates', jacket], margin=.004)

# --------------------------------------------------------------- limb armour
for sd, sg in (('l', -1), ('r', 1)):
    up, fo, th, sn = B.upper[sd], B.fore[sd], B.thigh[sd], B.shin[sd]
    sh = J['upper_arm_' + sd]
    o = norm(A(sg * .643, 0, .766))

    def pa(P, up=up, sh=sh, o=o, sel=None):
        q = P - sh
        s, c, y = q @ up.d, q @ o, np.abs(q[:, 1])
        r = []
        for s0, s1, g in ((-.14, .045, .036), (.030, .100, .024), (.085, .150, .016)):
            d = up(P, 0.) - g - .16 * np.maximum(s - s1 + .05, 0)
            d = smax(d, np.maximum(s0 - s, s - s1 + .10 * y), .005)
            r.append(smax(d, -.012 - c + .25 * np.maximum(s - .05, 0), .010))
        return r
    p0 = lambda P, pa=pa: pa(P)[0]
    p1 = lambda P, pa=pa: np.minimum(*pa(P)[1:])
    c = sh + up.d * .02

    def ppaint(P, N, at, up=up, sh=sh):
        s = (P - sh) @ up.d; y = np.abs(P[:, 1] - sh[1])
        m = (s + .10 * y > .012) & (s + .10 * y < .034) & (at['col'][:, 0] == F(ARM['col'][0]))
        at['col'][m] = RUST['col']
    K.add('pauld' + sd.upper(), [(p0, ARM), (p1, ARM2)], c - .20, c + .20, 420, vox=.0028, weight=lambda P, sd=sd: .82 * B.weights(P, 'upper_arm_' + sd) + .18 * B.weights(P, 'chest'),
          under=[lambda P, sd=sd: B.d_arm(P, sd, .008)], margin=.0, paint=ppaint)

    # forearm guard (outer side) + elbow cop
    def br(P, fo=fo, o=o, sd=sd):
        t, _, _ = fo.coords(P)
        q = P - fo.a
        d = smax(fo(P, .020), (np.abs(t - .52) - .31) * fo.L, .008)
        d = smax(d, -.012 - q @ o, .010)
        return d + DET[0] * .003 * np.exp(-((np.abs(t - .52) - .20) / .012) ** 2)
    el = J['forearm_' + sd]

    def ec(P, el=el, o=o):
        c = el + o * .012 + A(0, -.028, 0)
        return smax(ellipsoid(P, c, (.060, .056, .064)), -((P - el) @ norm(o * .55 + A(0, -.85, 0))) + .022, .008)
    m = (el + J['hand_' + sd]) / 2
    K.add('brace' + sd.upper(), [(br, ARM2)], m - .19, m + .19, 230, vox=.0026, weight='forearm_' + sd, under=[lambda P, sd=sd: B.d_arm(P, sd, .008)], margin=.0)
    K.add('elbow' + sd.upper(), [(ec, ARM)], el - .1, el + .1, 90, vox=.0024, weight=('at', el, 'body'), under=[lambda P, sd=sd: B.d_arm(P, sd, .008)], margin=.0)

    # thigh plate: front/outer
    def tp(P, th=th, sg=sg):
        t, x, y = th.coords(P)
        x = (P - th.a) @ A(1, 0, 0) * sg - (th.d[0] * sg) * t * th.L
        ang = np.arctan2(x - .0, y)
        u = (ang - .62) * .105
        reg = rrect(u, t * th.L, 0, .205, .092, .118, .025)
        d = smax(th(P, .030), reg, .010)
        d += DET[0] * .0035 * np.exp(-((t * th.L - .235) / .0028) ** 2)
        return d

    def ts(P, th=th):
        t = th.coords(P)[0]
        return smax(th(P, .014), np.minimum(np.abs(t - .34), np.abs(t - .60)) * th.L - .013, .003)

    def tpaint(P, N, at, th=th):
        t = th.coords(P)[0] * th.L
        m = (t > .275) & (t < .295) & (at['col'][:, 0] == F(ARM['col'][0]))
        at['col'][m] = RUST['col']
    hx = J['thigh_' + sd][0]
    K.add('thighp' + sd.upper(), [(tp, ARM), (ts, WEB)], (hx - .16, -.17, .55), (hx + .18, .19, .93), 430, vox=.0028, weight='thigh_' + sd, under=['pants', 'belt'], margin=.004, paint=tpaint)

    # knee cop + shin guard
    k = J['shin_' + sd]

    def kn(P, k=k):
        d = ellipsoid(P, k + A(0, .014, .008), (.088, .100, .100))
        d = smax(d, k[1] + .030 - P[:, 1], .01)
        x, z = np.abs(P[:, 0] - k[0]), P[:, 2] - k[2]
        d = smax(d, x * .80 + np.abs(z - .008) * .60 - .092, .008)
        return d + DET[0] * .004 * np.exp(-((np.abs(z - .008) - .032) / .003) ** 2)

    def kst(P, k=k, sd=sd):
        t = P[:, 2] - k[2]
        return smax(B.d_leg(P, sd, .012), np.abs(t + .040) - .012, .003)
    K.add('knee' + sd.upper(), [(kn, ARM), (kst, WEB)], k - .15, k + .15, 330, vox=.0026, weight=K.knee_w(sd), under=['pants'], margin=.004)

    def sg_(P, sn=sn):
        t, x, y = sn.coords(P)
        d = smax(sn(P, .024 + .010 * smoothstep(.30, .05, np.abs(x) * 6)), (np.abs(t - .50) - .335) * sn.L, .010)
        d = smax(d, .002 - y, .010)
        return d + DET[0] * .0035 * np.exp(-((np.abs(t - .5) - .20) / .008) ** 2)
    ms = (k + J['foot_' + sd]) / 2
    K.add('shin' + sd.upper(), [(sg_, ARM2)], ms - .23, ms + .23, 260, vox=.0028, weight='shin_' + sd, under=[lambda P, sd=sd: B.d_leg(P, sd, .008)], margin=.0)

K.belt(.955, .028, .026)
K.side('pouchA', -88, .925, .13, .15, .065)
K.side('pouchB', 88, .925, .13, .15, .065)
K.side('pouchC', 180, .935, .20, .12, .065)
K.side('pouchD', -34, .945, .085, .10, .045, 170)
K.side('pouchE', 34, .945, .085, .10, .045, 170)
K.extremities(BOOT, RUB, WEB, GLOVE, ARM2, big=1.09, shaft=.27, pants=pants, boot_tris=620, glove_tris=800)

build('heavy', B, parts, 1.90, OUT, TEX, res=RES, dirt=.75, emissive=True)
