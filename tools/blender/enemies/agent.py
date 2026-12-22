"""The player's character. agent.py -- <texdir> <out.glb> <res> <vest|military>
vest: soft police vest over the jacket. military: plate carrier with pouches and ballistic helmet."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from sdf import *
from body import *
from pipeline import Part, build, cloth_chart
from gear import Kit

argv = sys.argv[sys.argv.index('--') + 1:]
TEX, OUT, RES, KIND = argv[0], argv[1], int(argv[2]), argv[3]
MIL = KIND == 'military'

B = Body(shoulder=.195, limb=1.02, torso=1.03, arm=1.02)
J = B.J
SHIRT = Mat('#39484c', .9, linen=1.)
SHIRT2 = Mat('#2e3a3e', .88, denim=1.)
PANTS = Mat('#4d4b45', .9, denim=1.)
NAVY = Mat('#23282c', .84, denim=.7, wear=.2)
NAVY2 = Mat('#2f363a', .84, denim=.9)
RANGER = Mat('#5c5a44', .86, denim=.9)
RANGER2 = Mat('#4b4a39', .86, denim=.9)
OCHRE = Mat('#d29a33', .72, linen=.6)
WHITE = Mat('#c9c8bf', .75, wear=.5)
BLACK = Mat('#35373a', .84, linen=.8)
RUB = Mat('#2c2c2b', .8, wear=.3)
HARD = Mat('#35383b', .5, wear=.8)
SHELL = Mat('#55543f', .62, wear=.8)
BOOT = Mat('#3a3632', .78, leather=1., wear=.3)
GLOVE = Mat('#3b3d3c', .8, leather=.9)
LENS = Mat('#20343a', .10)

jacket = B.jacket(grow=.008, hem=.905, seed=5, fold=1.0, collar=True, flare=.014, pocket=None)
pants = B.pants(grow=.004, seed=9, pocket=.30)
parts = []
C1, C2 = (RANGER, RANGER2) if MIL else (NAVY2, NAVY)
K = Kit(B, parts, dict(cloth=C1, flap=C2, hard=HARD, mag=HARD, tab=OCHRE), C2, RUB, HARD)
chart = cloth_chart(B)
K.add('jacket', [(jacket, SHIRT)], (-.72, -.26, .88), (.72, .26, 1.60), 3000, vox=.0033, chart=chart, under=['vest', 'gloveL', 'gloveR'], margin=.010)


def paint_jacket(P, N, at):
    for sd in 'lr':
        t = B.fore[sd].coords(P)
        a = (B.d_arm(P, sd) < .05) & (np.abs(P[:, 0]) > .2)
        at['col'][a & (t[0] > .16) & (t[0] < .93)] = SHIRT2['col']
        t = B.upper[sd].coords(P)[0]
        at['col'][(np.abs(P[:, 0]) > .2) & (np.abs(t - .50) < .045)] = OCHRE['col']


parts[-1].paint = paint_jacket
K.add('pants', [(pants, PANTS)], (-.38, -.26, .17), (.38, .26, 1.02), 2500, vox=.0033, chart=chart, under=['jacket', 'bootsL', 'bootsR'], margin=.010, weight='legs')
K.add('head', [(B.head, BLACK)], (-.12, -.14, 1.47), (.12, .16, 1.85), 900, vox=.0024, weight='torso', under=['goggles', 'helmet'] if MIL else ['goggles'], margin=.004)


# ----------------------------------------------------------------- goggles
def gog(P, g, hu, hv, r):
    e = ellipsoid(P, (0, -.010, 1.700), (.088 + g, .122 + g, .16 + g))
    reg = rrect(P[:, 0], P[:, 2], 0, 1.700, hu, hv, r)
    nose = np.hypot(P[:, 0] / .7, P[:, 2] - 1.658) - .020
    return smax(smax(smax(e, reg, .006), -nose, .008), .045 - P[:, 1], .01)


g_frame = lambda P: smax(gog(P, .010, .074, .033, .024), -gog(P, .030, .061, .0225, .017), .003)
g_lens = lambda P: gog(P, .003, .064, .026, .019)
g_strap = lambda P: smax(ellipsoid(P, (0, -.012, 1.704), (.087, .109, .15)), np.abs(P[:, 2] - 1.704) - .013, .003)
K.add('goggles', [(g_frame, HARD), (g_lens, LENS), (g_strap, RUB)], (-.12, -.14, 1.62), (.12, .16, 1.78), 620, vox=.0018, weight='head', uv=1.3,
      under=[lambda P: smax(B.head(P) + .004, .05 - P[:, 1], .001)], margin=.0)


# -------------------------------------------------------- vest, both kinds
def panel(P, grow, z0, z1, hx, cut, front):
    """one half of the vest: slab over the chest or back, with sloped shoulders and an arm opening"""
    x, z = np.abs(P[:, 0]), P[:, 2]
    r = rrect(P[:, 0], z, 0, (z0 + z1) / 2, hx, (z1 - z0) / 2, .020)
    r = smax(r, .115 - np.hypot(x - hx - .055, (z - z1 + .055) * .8), .010)          # arm opening
    neck = np.hypot(P[:, 0], (z - z1 - .010) * .9) - cut
    d = smax(smax(B.torso(P, grow), r, .010), -neck, .010)
    return smax(d, -P[:, 1] if front else P[:, 1], .012)


def straps(P, grow, cx, w, z0):
    x = np.abs(P[:, 0])
    return smax(smax(B.d_torso(P, grow), np.abs(x - cx) - w, .006), z0 - P[:, 2], .004)


def stitch(P, z, w=.0022): return DET[0] * .0025 * np.exp(-((P[:, 2] - z) / w) ** 2)


if not MIL:
    def front(P):
        d = panel(P, .030, 1.035, 1.485, .165, .092, True) - .003 * fbm(P, .07, 4)
        d += stitch(P, 1.20) + stitch(P, 1.06)
        return d + DET[0] * .003 * np.exp(-((np.abs(P[:, 0]) - .152) / .002) ** 2)
    back = lambda P: panel(P, .030, 1.030, 1.500, .170, .070, False) - .003 * fbm(P, .07, 6) + stitch(P, 1.06)
    side = lambda P: smax(B.torso(P, .024), np.abs(P[:, 2] - 1.15) - .105, .006)
    flap = lambda P: smax(smax(B.torso(P, .034), np.minimum(np.abs(P[:, 2] - 1.105), np.abs(P[:, 2] - 1.195)) - .021, .004), .105 - np.abs(P[:, 0]), .004)
    shl = lambda P: straps(P, .026, .108, .036, 1.36)
    patch = lambda P: smax(smax(B.torso(P, .034), rrect(P[:, 0], P[:, 2], .078, 1.335, .058, .021, .003), .003), -P[:, 1], .01)
    plate = lambda P: smax(smax(B.torso(P, .035), rrect(P[:, 0], P[:, 2], 0, 1.360, .126, .037, .004), .003), P[:, 1], .01)
    K.add('vest', [(front, NAVY2), (back, NAVY2), (side, NAVY), (flap, NAVY), (shl, NAVY), (patch, NAVY), (plate, NAVY)], (-.30, -.28, .98), (.30, .28, 1.62), 2600, lod=420, vox=.0025, k=.0, weight='torso',
          under=[jacket], margin=.004)
    TXT = np.load(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'police.npy'))

    def letter(P, N, at):
        for sg, cx, cz, hw, hh in ((-1, .078, 1.335, .050, .0135), (1, 0, 1.360, .112, .0265)):
            u, v = (P[:, 0] - cx) * sg / hw * .5 + .5, .5 - (P[:, 2] - cz) / hh * .5
            m = (P[:, 1] * sg < 0) & (u > 0) & (u < 1) & (v > 0) & (v < 1)
            hit = TXT[(v[m] * TXT.shape[0]).astype(int), (u[m] * TXT.shape[1]).astype(int)] > 127
            i = np.nonzero(m)[0][hit]
            at['col'][i] = WHITE['col']; at['rough'][i] = .7; at['tex'][i] = 0

    parts[-1].paint = letter
    # radio on the shoulder strap, one utility pouch
    p, n = raycast(lambda P: B.d_torso(P, .030), (-.105, .5, 1.395), (0, -1, 0))
    R = out_frame(norm(A(n[0], n[1], .25 * n[2])))
    rad = lambda P: box(P, p + n * .012, (.022, .015, .038), .006, R)
    ant = lambda P: capsule(P, p + n * .010 + A(-.014, 0, .03), p + n * .004 + A(-.026, -.014, .125), .0042, .003)
    knob = lambda P: box(P, p + n * .026 + A(0, 0, .010), (.010, .006, .010), .003, R)
    K.add('radio', [(rad, HARD), (ant, HARD), (knob, OCHRE)], p - .1, p + .17, 200, lod=40, vox=.0018, weight=('at', (0, 0, 1.36), 'torso'), under=['vest'], margin=.003)
    K.mags((.072,), 1.135, .034, under=['vest'], size=(.105, .110, .034))
else:
    def front(P):
        """hard plate in a carrier: thicker, chamfered shoulders"""
        x, z = np.abs(P[:, 0]), P[:, 2]
        r = smax(rrect(P[:, 0], z, 0, 1.275, .152, .185, .016), (x + (z - 1.460)) * .7071 - .062, .008)
        d = smax(smax(B.torso(P, .056), r, .012), -P[:, 1], .01)
        return d - webbing(P, 1.265, 1.40, .135, .0022) + stitch(P, 1.255)

    def back(P):
        x, z = np.abs(P[:, 0]), P[:, 2]
        r = smax(rrect(P[:, 0], z, 0, 1.285, .155, .195, .016), (x + (z - 1.480)) * .7071 - .066, .008)
        return smax(smax(B.torso(P, .052), r, .012), P[:, 1], .01) - webbing(P, 1.12, 1.42, .14, .0022)
    cummer = lambda P: smax(B.torso(P, .032), np.abs(P[:, 2] - 1.175) - .080, .008) - webbing(P, 1.105, 1.25, .5, .0022)
    shl = lambda P: straps(P, .030, .104, .034, 1.36)
    pads = lambda P: smax(straps(P, .040, .104, .029, 1.44), -.08 - P[:, 1], .01)
    collar = lambda P: smax(np.abs(np.hypot(P[:, 0] / 1.12, P[:, 1] + .014) - .106 + .20 * (P[:, 2] - 1.52)) - .008, smax(P[:, 2] - 1.560 + .035 * np.exp(-(np.arctan2(P[:, 0], P[:, 1]) / .8) ** 2), 1.46 - P[:, 2], .006), .006)
    tag = lambda P: smax(smax(B.torso(P, .061), rrect(P[:, 0], P[:, 2], 0, 1.418, .046, .015, .003), .003), -P[:, 1], .01)
    btag = lambda P: smax(smax(B.torso(P, .057), rrect(P[:, 0], P[:, 2], 0, 1.430, .060, .018, .003), .003), P[:, 1], .01)
    K.add('vest', [(front, RANGER), (back, RANGER), (cummer, RANGER2), (shl, RANGER2), (pads, RANGER), (collar, RANGER2), (tag, OCHRE), (btag, OCHRE)], (-.32, -.30, 1.02), (.32, .30, 1.62), 2700, lod=460, vox=.0025, weight='torso',
          under=[jacket], margin=.004)
    K.mags((-.092, 0, .092), 1.165, .056, under=['vest'])
    K.side('sideA', -92, 1.165, .105, .125, .050, o=.032, weight=('at', (-.17, 0, 1.17), 'torso'))
    K.side('sideB', 92, 1.165, .105, .125, .050, o=.032, weight=('at', (.17, 0, 1.17), 'torso'))
    K.side('med', 180, 1.165, .170, .115, .060, o=.052, weight=('at', (0, -.1, 1.17), 'torso'))

    # ------------------------------------------------- high cut helmet
    def dome0(P, g=0.):
        d = ellipsoid(P, (0, -.018, 1.728), (.112 + g, .137 + g, .118 + g))
        return smin(d, ellipsoid(P, (0, -.060, 1.695), (.103 + g, .104 + g, .102 + g)), .03)

    def brow(P):
        y = P[:, 1]
        return 1.737 + .006 * smoothstep(.04, .0, y) - .062 * smoothstep(-.045, -.085, y)

    def dome(P):
        d = smax(dome0(P), brow(P) - P[:, 2], .005)
        d = smax(d, -dome0(P, -.012), .004)
        d -= .0035 * np.exp(-((P[:, 2] - brow(P) - .006) / .005) ** 2)
        x = np.abs(P[:, 0])
        # hook-and-loop patches sunk in the shell
        d += DET[0] * .002 * np.exp(-((rrect(P[:, 0], P[:, 1], 0, -.02, .040, .055, .012)) / .0022) ** 2) * (P[:, 2] > 1.80)
        return d + .0006 * fbm(P, .012, 8)
    band = lambda P: smax(smax(dome0(P, -.004), np.abs(P[:, 2] - brow(P) + .010) - .012, .004), -dome0(P, -.016), .003)

    def rails(P):
        Q = P * A(1, 1, 1); Q[:, 0] = np.abs(Q[:, 0])
        d = smax(dome0(Q, .010), np.abs(P[:, 2] - 1.755 - .10 * (P[:, 1] + .02)) - .011, .003)
        d = smax(d, np.abs(P[:, 1] + .018) - .060, .004)
        return d + DET[0] * .003 * np.exp(-((np.abs(P[:, 1] + .018) - .030) / .004) ** 2)
    mount = lambda P: np.minimum(smax(smax(dome0(P, .011), rrect(P[:, 0], P[:, 2], 0, 1.790, .024, .026, .006), .003), -P[:, 1], .01),
                                 box(P, (0, .122, 1.783), (.013, .014, .011), .003))
    chin = lambda P: smax(smax(B.head(P) - .006, np.abs(P[:, 1] + .010 - .62 * (P[:, 2] - 1.69) * np.sign(1.69 - P[:, 2]) * .25) - .009, .003), P[:, 2] - 1.735, .003)
    K.add('helmet', [(dome, SHELL), (band, RUB), (rails, HARD), (mount, HARD), (chin, RANGER2)], (-.16, -.20, 1.56), (.16, .18, 1.88), 1700, lod=300, vox=.0019, weight='head', uv=1.25,
          under=[lambda P: B.head(P) + .003], margin=.0)

K.belt(.960, .032, .023)
K.side('pouchA', -82, .925, .105, .125, .050, o=.030)
K.side('pouchB', -146, .945, .095, .10, .045, o=.030)
K.holster('r')
for sd in 'lr':
    k = J['shin_' + sd]

    def pad(P, k=k):
        d = smax(smax(ellipsoid(P, k + A(0, .012, .004), (.074, .078, .098)), rrect(P[:, 0], P[:, 2], k[0], k[2] - .002, .052, .078, .03), .012), k[1] + .018 - P[:, 1], .01)
        return d + DET[0] * .003 * np.exp(-((np.abs(P[:, 2] - k[2]) - .026) / .003) ** 2)

    def kst(P, k=k, sd=sd):
        t = P[:, 2] - k[2]
        return smax(B.d_leg(P, sd, .009), np.minimum(np.abs(t - .050), np.abs(t + .055)) - .010, .003)
    K.add('knee' + sd.upper(), [(pad, HARD), (kst, C2)], k - .13, k + .13, 330, vox=.0024, weight=K.knee_w(sd), under=['pants'], margin=.004)
K.extremities(BOOT, RUB, C2, GLOVE, HARD, pants=pants)
build('agent_' + KIND, B, parts, 1.78, OUT, TEX, res=RES, dirt=.55)
