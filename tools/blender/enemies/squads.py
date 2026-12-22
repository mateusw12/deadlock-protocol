"""Match teams. squads.py -- <texdir> <out.glb> <res> <police|rust> <scout|heavy|marksman>
police: navy uniform, helmet and boxy vest with lettering. rust: orange civilian clothes, cap, beanie or hood, no armour.
Same skeleton, heights and budgets as scout.py, heavy.py and marksman.py: the role only changes build and accessories."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from sdf import *
from body import *
from pipeline import Part, build, cloth_chart
from gear import Kit

argv = sys.argv[sys.argv.index('--') + 1:]
TEX, OUT, RES, SQUAD, ROLE = argv[0], argv[1], int(argv[2]), argv[3], argv[4]
POLICE, HEAVY, MARKS = SQUAD == 'police', ROLE == 'heavy', ROLE == 'marksman'

B = Body(**(dict(shoulder=.216, limb=1.15, torso=1.19, arm=1.22, legsep=.024) if HEAVY else
            dict(shoulder=.181, limb=.96, torso=.965, arm=.95) if MARKS else dict(shoulder=.190, limb=1., torso=1., arm=.99)))
J = B.J
# per role offset of what sits over the torso
G = .012 if HEAVY else 0.

if POLICE:
    TOP, TOP2 = Mat('#2b4676', .9, linen=1.), Mat('#1f3258', .88, denim=1.)
    LEG = Mat('#24314b', .9, denim=1.)
    VEST, VEST2 = Mat('#23272f', .84, denim=.7, wear=.2), Mat('#2d323c', .84, denim=.9)
    MARK, MARK2 = Mat('#eceeea', .6, wear=.2), Mat('#6fb4f0', .6)
    SHELL = Mat('#222d45', .42, wear=.6)
    FACE = Mat('#23262c', .84, linen=.8)
    LENS, FRAME = Mat('#16304a', .08), Mat('#1d2025', .5, wear=.5)
    HARD, RUB = Mat('#2b2e34', .5, wear=.7), Mat('#222326', .8, wear=.3)
    BOOT, GLOVE = Mat('#26262a', .72, leather=1., wear=.3), Mat('#25282e', .8, leather=.9)
else:
    TOP, TOP2 = Mat('#b84e1a', .9, linen=1.), Mat('#7d3013', .88, denim=1.)
    LEG = Mat('#7a6242', .92, denim=1.)
    VEST, VEST2 = Mat('#5c3b22', .84, leather=.9, wear=.2), Mat('#74492a', .84, leather=.9)
    MARK, MARK2 = Mat('#ead9b0', .85, linen=.6, wear=.4), Mat('#e0a02c', .8, linen=.7)
    SHELL = Mat('#7a2415', .86, denim=1.)
    FACE = Mat('#3d2a20', .88, linen=1.)
    LENS, FRAME = Mat('#d9861a', .10, emis=.2), Mat('#4a3524', .5, wear=.7)
    HARD, RUB = Mat('#8c8172', .45, metal=.6, wear=.8), Mat('#3b2e24', .8, wear=.3)
    BOOT, GLOVE = Mat('#8a5f35', .8, leather=1., wear=.4), Mat('#6b4a2c', .8, leather=.9)

jacket = B.jacket(grow=.008, hem=.905 if POLICE else .925, seed=5 + 7 * HEAVY + 3 * MARKS, fold=1.0, collar=True, flare=.014 if POLICE else .022, pocket=None)
pants = B.pants(grow=.004 if POLICE else .008, seed=9, pocket=.30)
parts = []
K = Kit(B, parts, dict(cloth=VEST2, flap=VEST, hard=HARD, mag=HARD, tab=MARK2), VEST, RUB, HARD)
chart = cloth_chart(B)


def straps(P, grow, cx, w, z0):
    return smax(smax(B.d_torso(P, grow), np.abs(np.abs(P[:, 0]) - cx) - w, .006), z0 - P[:, 2], .004)


def stitch(P, z, w=.0022): return DET[0] * .0025 * np.exp(-((P[:, 2] - z) / w) ** 2)


def goggles(lens, under):
    def gog(P, g, hu, hv, r):
        e = ellipsoid(P, (0, -.010, 1.700), (.088 + g, .122 + g, .16 + g))
        reg = rrect(P[:, 0], P[:, 2], 0, 1.700, hu, hv, r)
        nose = np.hypot(P[:, 0] / .7, P[:, 2] - 1.658) - .020
        return smax(smax(smax(e, reg, .006), -nose, .008), .045 - P[:, 1], .01)
    fr = lambda P: smax(gog(P, .010, .074, .033, .024), -gog(P, .030, .061, .0225, .017), .003)
    le = lambda P: gog(P, .003, .064, .026, .019)
    st = lambda P: smax(ellipsoid(P, (0, -.012, 1.704), (.087, .109, .15)), np.abs(P[:, 2] - 1.704) - .013, .003)
    K.add('goggles', [(fr, FRAME), (le, lens), (st, RUB)], (-.12, -.14, 1.62), (.12, .16, 1.78), 620, vox=.0018, weight='head', uv=1.3,
          under=[lambda P: smax(B.head(P) + .004, .05 - P[:, 1], .001)] + under, margin=.0)


def sleeves(P, at, bands, cuff):
    """colour rings on the upper arm and a darker forearm"""
    for sd in 'lr':
        a = (B.d_arm(P, sd) < .06) & (np.abs(P[:, 0]) > J['upper_arm_r'][0])
        t = B.fore[sd].coords(P)[0]
        at['col'][a & (t > cuff) & (t < .95)] = TOP2['col']
        t = B.upper[sd].coords(P)[0]
        for lo, hi, m in bands:
            at['col'][a & (t > lo) & (t < hi)] = m['col']


# ============================================================ police
if POLICE:
    K.add('jacket', [(jacket, TOP)], (-.78, -.28, .87), (.78, .28, 1.62), 2900, vox=.0033, chart=chart, under=['vest', 'gloveL', 'gloveR'] + (['pauldL', 'pauldR'] if HEAVY else []), margin=.010,
          paint=lambda P, N, at: sleeves(P, at, [(.44, .56, MARK), (.56, .62, MARK2)], .20))
    K.add('pants', [(pants, LEG)], (-.42, -.28, .17), (.42, .28, 1.02), 2400, vox=.0033, chart=chart, under=['jacket', 'bootsL', 'bootsR'], margin=.010, weight='legs')
    K.add('head', [(B.head, FACE)], (-.12, -.14, 1.47), (.12, .16, 1.85), 700, vox=.0024, weight='torso', under=['helmet'] if HEAVY else ['goggles', 'helmet'], margin=.004)
    if not HEAVY: goggles(LENS, ['helmet'])

    # ---- vest: boxy panels, wide lettered plates and a reflective belt line
    def panel(P, grow, z0, z1, hx, cut, front):
        x, z = np.abs(P[:, 0]), P[:, 2]
        r = rrect(P[:, 0], z, 0, (z0 + z1) / 2, hx, (z1 - z0) / 2, .020)
        r = smax(r, .115 - np.hypot(x - hx - .055, (z - z1 + .055) * .8), .010)
        neck = np.hypot(P[:, 0], (z - z1 - .010) * .9) - cut
        d = smax(smax(B.torso(P, grow), r, .010), -neck, .010)
        return smax(d, -P[:, 1] if front else P[:, 1], .012)
    HX = .165 + (.024 if HEAVY else 0)
    front = lambda P: panel(P, .034 + G, 1.035, 1.485, HX, .092, True) - .003 * fbm(P, .07, 4) + stitch(P, 1.06)
    back = lambda P: panel(P, .034 + G, 1.030, 1.500, HX + .005, .070, False) - .003 * fbm(P, .07, 6) + stitch(P, 1.06)
    side = lambda P: smax(B.torso(P, .026 + G), np.abs(P[:, 2] - 1.15) - .105, .006)
    shl = lambda P: straps(P, .028 + G * .5, .108, .036, 1.36)
    ZF, ZB = 1.345, 1.365
    plF = lambda P: smax(smax(B.torso(P, .041 + G), rrect(P[:, 0], P[:, 2], 0, ZF, .116, .034, .005), .003), -P[:, 1], .01)
    plB = lambda P: smax(smax(B.torso(P, .041 + G), rrect(P[:, 0], P[:, 2], 0, ZB, .140, .043, .005), .003), P[:, 1], .01)
    K.add('vest', [(front, VEST2), (back, VEST2), (side, VEST), (shl, VEST), (plF, VEST), (plB, VEST)], (-.34, -.32, .98), (.34, .32, 1.62), 2500, lod=440, vox=.0025, weight='torso', under=[jacket], margin=.004)
    TXT = np.load(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'policia.npy'))

    def letter(P, N, at):
        z = P[:, 2]
        for lo, hi, m in ((1.238, 1.262, MARK), (1.226, 1.238, MARK2)):
            b = (z > lo) & (z < hi)
            at['col'][b] = m['col']; at['rough'][b] = .5; at['tex'][b] = 0
        for sg, cz, hw, hh in ((-1, ZF, .100, .0245), (1, ZB, .124, .0305)):
            u, v = P[:, 0] * sg / hw * .5 + .5, .5 - (z - cz) / hh * .5
            m = (P[:, 1] * sg < 0) & (u > 0) & (u < 1) & (v > 0) & (v < 1)
            i = np.nonzero(m)[0][TXT[(v[m] * TXT.shape[0]).astype(int), (u[m] * TXT.shape[1]).astype(int)] > 127]
            at['col'][i] = MARK['col']; at['rough'][i] = .55; at['tex'][i] = 0; at['wear'][i] = 0
    parts[-1].paint = letter
    p, n = raycast(lambda P: B.d_torso(P, .032), (-.105, .5, 1.420), (0, -1, 0))
    R = out_frame(norm(A(n[0], n[1], .25 * n[2])))
    rad = lambda P: box(P, p + n * .012, (.022, .015, .036), .006, R)
    ant = lambda P: capsule(P, p + n * .010 + A(-.014, 0, .03), p + n * .004 + A(-.026, -.014, .125), .0042, .003)
    K.add('radio', [(rad, HARD), (ant, HARD)], p - .1, p + .17, 200, lod=40, vox=.0018, weight=('at', (0, 0, 1.36), 'torso'), under=['vest'], margin=.003)
    K.mags((-.080, 0, .080) if not HEAVY else (-.110, -.037, .037, .110), 1.145, .034 + G, under=['vest'], size=(.070, .120, .034))

    # ---- helmet
    def dome0(P, g=0.):
        d = ellipsoid(P, (0, -.018, 1.728), (.113 + g, .138 + g, .119 + g))
        return smin(d, ellipsoid(P, (0, -.060, 1.695), (.104 + g, .105 + g, .103 + g)), .03)

    def brow(P):
        y = P[:, 1]
        if HEAVY: return 1.735 - .075 * smoothstep(.03, -.05, y)
        return 1.737 + .006 * smoothstep(.04, .0, y) - .062 * smoothstep(-.045, -.085, y)

    def dome(P):
        d = smax(dome0(P), brow(P) - P[:, 2], .005)
        d = smax(d, -dome0(P, -.012), .004)
        return d - .0035 * np.exp(-((P[:, 2] - brow(P) - .006) / .005) ** 2) + .0006 * fbm(P, .012, 8)

    def cups(P):
        Q = P * A(1, 1, 1); Q[:, 0] = np.abs(Q[:, 0])
        return np.minimum(cylinder(Q, (.106, -.022, 1.690), (1, 0, .05), .036, .016, .007), cylinder(Q, (.120, -.022, 1.690), (1, 0, .05), .018, .008, .003))
    chin = lambda P: smax(smax(B.head(P) - .006, np.abs(P[:, 1] + .010 - .62 * (P[:, 2] - 1.69) * np.sign(1.69 - P[:, 2]) * .25) - .009, .003), P[:, 2] - 1.735, .003)
    subs = [(dome, SHELL), (cups, HARD), (chin, RUB)]
    if HEAVY:
        # full face riot visor over a chin guard
        shield = lambda P: smax(smax(np.abs(ellipsoid(P, (0, -.004, 1.690), (.112, .150, .175))) - .004, smax(P[:, 2] - 1.752, 1.585 - P[:, 2], .006), .003), .010 - P[:, 1], .004)
        rim = lambda P: smax(smax(np.abs(ellipsoid(P, (0, -.004, 1.690), (.112, .150, .175))) - .007, np.minimum(np.abs(P[:, 2] - 1.752), np.abs(P[:, 2] - 1.588)) - .007, .003), .006 - P[:, 1], .004)
        subs += [(shield, LENS), (rim, HARD)]
    else:
        mount = lambda P: smax(smax(dome0(P, .011), rrect(P[:, 0], P[:, 2], 0, 1.790, .024, .026, .006), .003), -P[:, 1], .01)
        subs += [(mount, HARD)]
        if MARKS:
            # twin scope folded up on the brow: tells the marksman apart by outline
            def nods(P):
                Q = P * A(1, 1, 1); Q[:, 0] = np.abs(Q[:, 0])
                return union([cylinder(Q, (.027, .134, 1.826), (0, .55, .83), .021, .036, .004), box(P, (0, .126, 1.806), (.036, .018, .013), .004), box(P, (0, .116, 1.790), (.014, .014, .022), .004)])
            subs += [(nods, HARD)]

    def hpaint(P, N, at):
        z = P[:, 2] - .10 * (P[:, 1] + .02)
        s = (np.abs(at['col'][:, 0] - F(SHELL['col'][0])) < 1e-6)
        for lo, hi, m in ((1.775, 1.791, MARK), (1.767, 1.775, MARK2)):
            at['col'][s & (z > lo) & (z < hi)] = m['col']
    K.add('helmet', subs, (-.17, -.20, 1.56), (.17, .22, 1.90), 1900, lod=330, vox=.0019, weight='head', uv=1.25, under=[lambda P: B.head(P) + .003], margin=.0, paint=hpaint)

    if HEAVY:
        # stacked shoulder plates and neck guard
        for sd, sg in (('l', -1), ('r', 1)):
            up, sh, o = B.upper[sd], J['upper_arm_' + sd], norm(A(sg * .643, 0, .766))

            def pa(P, up=up, sh=sh, o=o):
                q = P - sh
                s, c, y = q @ up.d, q @ o, np.abs(q[:, 1])
                r = []
                for s0, s1, g in ((-.14, .045, .034), (.030, .115, .022)):
                    d = smax(up(P, 0.) - g - .16 * np.maximum(s - s1 + .05, 0), np.maximum(s0 - s, s - s1 + .10 * y), .005)
                    r.append(smax(d, -.012 - c + .25 * np.maximum(s - .05, 0), .010))
                return r
            c = sh + up.d * .02
            K.add('pauld' + sd.upper(), [(lambda P, pa=pa: pa(P)[0], VEST2), (lambda P, pa=pa: pa(P)[1], VEST)], c - .20, c + .20, 420, vox=.0028,
                  weight=lambda P, sd=sd: .82 * B.weights(P, 'upper_arm_' + sd) + .18 * B.weights(P, 'chest'), under=[lambda P, sd=sd: B.d_arm(P, sd, .008)], margin=.0)

        def guard(P):
            q = P - A(0, -.016, 0)
            th = np.arctan2(q[:, 0], q[:, 1])
            r = np.hypot(q[:, 0] / 1.10, q[:, 1]) - .122 + .15 * (P[:, 2] - 1.53)
            return smax(smax(np.abs(r) - .010, P[:, 2] - 1.585 + .050 * np.exp(-(th / .75) ** 2), .008), 1.455 - P[:, 2], .006)
        K.add('guard', [(guard, VEST2)], (-.17, -.17, 1.42), (.17, .15, 1.62), 380, vox=.0028, weight=lambda P: B.weights(P * A(1, 1, 0) + A(0, 0, 1.45), 'torso'), under=[jacket, 'vest'], margin=.005)
    if MARKS:
        def pack(P):
            d = smax(smax(B.torso(P, .085), rrect(P[:, 0], P[:, 2], 0, 1.175, .100, .115, .035), .022), P[:, 1], .01)
            return d + stitch(P, 1.20, .004) - .002 * fbm(P, .04, 5)
        K.add('pack', [(pack, VEST2)], (-.2, -.34, 1.0), (.2, .02, 1.4), 420, vox=.0026, weight='torso', under=['vest'], margin=.004)

# ============================================================== rust
else:
    def crossing(P, at, dy=0.):
        """painted emblem: broken rail crossing inside a ring"""
        x, z = P[:, 0], P[:, 2] - 1.295
        a, b, r = np.abs(x + z) * .7071, np.abs(x - z) * .7071, np.hypot(x, z)
        m = ((np.minimum(a, b) < .0135) & (r < .118) & ~((a < .0135) & (r > .035) & (r < .055) & (x > 0))) | (np.abs(r - .086) < .0085)
        m &= (P[:, 1] < -.05) & (noise(P, .016, 9) > -.42)
        at['col'][m] = MARK['col']

    def jpaint(P, N, at):
        sleeves(P, at, [(.40, .47, MARK), (.50, .57, MARK)] if not HEAVY else [], .55)
        body = B.torso(P) < np.minimum(B.d_arm(P, 'l'), B.d_arm(P, 'r')) + .02
        z = P[:, 2]
        at['col'][body & (z < .965)] = TOP2['col']                                        # knitted hem
        at['col'][body & (np.abs(P[:, 0]) < .006) & (P[:, 1] > 0)] = A(*TOP2['col']) * .5     # zip
        if not HEAVY:
            at['col'][body & (P[:, 1] > .02) & (np.abs(z - 1.365) < .022) & (np.abs(P[:, 0]) < .30)] = MARK['col']   # chest stripe
        crossing(P, at)
    under = ['gloveL', 'gloveR'] + ([] if MARKS else ['sling']) + (['pauldL', 'coat'] if HEAVY else [lambda P: jcull(P)] if MARKS else [])
    K.add('jacket', [(jacket, TOP)], (-.78, -.28, .87), (.78, .28, 1.62), 3000, vox=.0033, chart=chart, under=under, margin=.012, paint=jpaint)
    K.add('pants', [(pants, LEG)], (-.42, -.28, .17), (.42, .28, 1.02), 2500, vox=.0033, chart=chart, under=['jacket', 'bootsL', 'bootsR'], margin=.010, weight='legs')

    def fpaint(P, N, at):
        # balaclava: dark slot for the eyes
        m = (np.abs(P[:, 2] - 1.700) < .022 - .10 * np.abs(P[:, 0])) & (P[:, 1] > .02)
        at['col'][m] = A(*RUB['col']) * .5
    K.add('head', [(B.head, FACE)], (-.12, -.14, 1.47), (.12, .16, 1.85), 900, vox=.0024, weight='torso', under=['goggles'] + ([] if MARKS else ['hat']) + ([lambda P: smax(hood_outer(P, -.013), .035 - P[:, 1], .001)] if MARKS else []), margin=.004, paint=fpaint)
    goggles(LENS, [lambda P: smax(hood_outer(P, -.010), .05 - P[:, 1], .001)] if MARKS else ['hat'])

    # ---- crossed straps and bag, low pouches on the belly
    def sash(P, sg, w):
        u = ((P[:, 0] * sg + .11) * .87 + (P[:, 2] - 1.46) * .49)
        return smax(smax(B.d_torso(P, .024 + G * .5), np.abs(u) - w, .004), .99 - P[:, 2], .004)

    def shells(P):
        """cartridge belt across the chest"""
        u = ((P[:, 0] + .11) * .87 + (P[:, 2] - 1.46) * .49); v = ((-P[:, 0] + .11) * .49 + (P[:, 2] - 1.0) * .87) % .019 - .0095
        return smax(np.hypot(v, B.d_torso(P, .030 + G * .5) + .002) - .0070, np.maximum(np.abs(u) - .030, -P[:, 1] + .02), .003)
    sl = [(lambda P: sash(P, 1, .024), VEST)]
    if HEAVY: sl += [(lambda P: smax(sash(P, -1, .024), -P[:, 1] + .01, .004), VEST), (shells, Mat('#b98a3a', .35, metal=.8, wear=.4))]
    if not MARKS: K.add('sling', sl, (-.32, -.30, .95), (.32, .30, 1.62), 900 if HEAVY else 520, vox=.0024, weight='torso', under=[lambda P: B.torso(P, .008)], margin=.002)
    if not MARKS:
        K.side('bag', 128 if not HEAVY else 150, .965, .21, .17, .085, 320, o=.040)

    if MARKS:
        # ---- hood and ragged poncho
        def hood_outer(P, g=0.):
            d = ellipsoid(P, (0, -.024, 1.706), (.101 + g, .118 + g, .113 + g))
            d = smin(d, ellipsoid(P, (0, .070, 1.764), (.070 + g, .064 + g, .036 + g)), .05)
            d = smin(d, ellipsoid(P, (0, -.080, 1.625), (.085 + g, .085 + g, .125 + g)), .06)
            d = smin(d, ellipsoid(P, (0, .020, 1.608), (.096 + g, .094 + g, .072 + g)), .04)
            return smin(d, ellipsoid(P, (0, -.012, 1.525), (.146 + g, .126 + g, .055 + g)), .05)
        HF = [((.0, .09, 1.555), (.12, -.02, 1.600), .011, .011), ((-.02, .10, 1.540), (-.12, -.04, 1.590), .011, .012),
              ((.02, .11, 1.520), (.13, .02, 1.535), .011, .010), ((.08, .03, 1.66), (.03, -.16, 1.68), .011, .009),
              ((-.08, .03, 1.65), (-.02, -.16, 1.66), .011, .009), ((.09, -.05, 1.58), (.02, -.14, 1.61), .012, .012)]

        def hood(P):
            o = hood_outer(P) - drag_folds(P, HF) - .0035 * fbm(P, .05, 11)
            q = P - A(0, 0, 1.690)
            op = (np.sqrt((q[:, 0] / .074) ** 2 + (np.where(q[:, 2] > 0, q[:, 2] / .064, q[:, 2] / .080)) ** 2) - 1) * .072
            op = smax(op, .02 - P[:, 1], .02)
            d = smax(o - .005 * np.exp(-((op - .008) / .009) ** 2) * (P[:, 1] > .02), -hood_outer(P, -.013), .006)
            return smax(smax(d, -op, .006), 1.478 - P[:, 2] + .012 * noise(P, .05, 8), .008)

        def hoodw(P):
            W = B.weights(P, 'torso') * 0
            h, c = smoothstep(1.535, 1.64, P[:, 2]), smoothstep(1.575, 1.50, P[:, 2])
            W[:, IDX['head']], W[:, IDX['neck']], W[:, IDX['chest']] = h, np.clip(1 - h - c, 0, 1), c
            return W

        def base(P, g): return union([B.d_torso(P, g), B.upper['l'](P, g), B.upper['r'](P, g)], .06)

        def ragged(u, seed, depth, wid=.045):
            i = np.floor(u / wid); f = u / wid - i
            h = lambda k: np.modf(np.abs(np.sin((k + seed) * 127.1) * 43758.5))[0]
            return (depth * ((h(i) * .65 + .35 * h(np.floor(u / (wid * .5)) + 7)) * .8 + .55 * (1 - np.exp(-((f - .5) / .5) ** 8)))).astype(F)

        def mid(P):
            g = .016 + .042 * smoothstep(1.44, 1.18, P[:, 2])
            th = np.arctan2(P[:, 0], P[:, 1] + .01)
            fold = .010 * np.sin(th * 10 + 2.2 * noise(P, .16, 5)) * smoothstep(1.50, 1.26, P[:, 2]) + .004 * np.sin(th * 23 + 3 * noise(P, .10, 2)) * smoothstep(1.46, 1.30, P[:, 2])
            return base(P, 0.) - g - fold

        def poncho(P):
            b = mid(P); x = np.abs(P[:, 0])
            d = smax(b - .002 * fbm(P, .04, 6), -(b + .013), .003)
            th = np.arctan2(P[:, 0], P[:, 1] + .01)
            d = smax(d, (1.085 + ragged(np.where(x < .2, th * .20, P[:, 1] + 3), 3, .040) + .10 * smoothstep(.10, .22, x) - P[:, 2]) * .8, .003)
            for sd in 'lr':
                s = (P - B.upper[sd].a) @ B.upper[sd].d
                ar = np.arctan2(P[:, 1] + .015, 1.44 - P[:, 2] - .8 * (x - .18)) * .09
                d = smax(d, s - .205 + ragged(ar, 11 + (sd == 'l'), .05, .034), .003)
            return smax(d, .070 - np.hypot(x, P[:, 1] + .014), .004)

        def ppaint(P, N, at):
            z = P[:, 2]
            for lo, hi, m in ((1.155, 1.180, MARK), (1.128, 1.146, MARK2)):
                at['col'][(z > lo) & (z < hi)] = m['col']
            crossing(P, at)

        def jcull(P):
            d = np.maximum(base(P, .024), 1.240 - P[:, 2])
            for sd in 'lr': d = np.maximum(d, (P - B.upper[sd].a) @ B.upper[sd].d - .112)
            return d
        CLOAK = Mat('#94401a', .95, hessian=1.)
        K.add('hood', [(hood, CLOAK)], (-.20, -.25, 1.44), (.20, .20, 1.86), 1400, vox=.0028, weight=hoodw, under=[lambda P: np.maximum(base(P, .012), P[:, 2] - 1.53)], margin=.006,
              chart=lambda C, N: np.where(hood_outer(C.astype(F)) > -.0085, 0, 100) + (C[:, 0] > 0) * 1)
        K.add('poncho', [(poncho, CLOAK)], (-.46, -.30, 1.02), (.46, .30, 1.62), 1900, vox=.0030, weight='arms', paint=ppaint, under=['hood'], margin=.004, shell='single', lod=380,
              chart=lambda C, N: np.where(mid(C.astype(F)) > -.0065, 0, 100) + (C[:, 1] > -.01) * 2)
    elif HEAVY:
        # ---- beanie, long coat tails, one scrap shoulder plate
        def hat(P):
            th = np.arctan2(P[:, 0], P[:, 1] + .015)
            rib = .0022 * np.abs(np.sin(th * 26))
            d = ellipsoid(P, (0, -.020, 1.738), (.093, .115, .108)) - rib
            d = smin(d, ellipsoid(P, (0, -.075, 1.790), (.055, .055, .045)), .05)
            d = smax(d, 1.722 - .030 * smoothstep(.0, -.09, P[:, 1]) - P[:, 2], .006)
            t = P[:, 2] - 1.738 + .030 * smoothstep(.0, -.09, P[:, 1])
            return smin(d, smax(ellipsoid(P, (0, -.018, 1.735), (.101, .124, .15)) - rib, np.abs(t) - .021, .008), .004)
        K.add('hat', [(hat, MARK2)], (-.14, -.18, 1.66), (.14, .14, 1.88), 900, vox=.0022, weight='head', uv=1.1, under=[lambda P: B.head(P) + .003], margin=.0)
        TAIL = Column([(.40, -.030, .300, .24, .250), (.60, -.028, .278, .21, .225), (.86, -.012, .226, .165, .180), (1.02, -.004, .206, .150, .150), (1.10, 0, .196, .142, .138)], 2.4)

        def tmid(P):
            th = np.arctan2(P[:, 0], -(P[:, 1] + .02)); low = smoothstep(1.0, .60, P[:, 2])
            return TAIL(P, 0.) - (.003 + .015 * low) * np.sin(th * 7.5 + 1.3 * noise(P, (.3, .3, .5), 9) + .6)

        def tail(P):
            b = tmid(P)
            d = smax(b - .002 * fbm(P, .05, 6), -(b + .012), .003)
            d = smax(d, (.600 + .012 * noise(P * A(1, 1, 0), .06, 3) - P[:, 2]) * .8, .003)
            d = smax(d, P[:, 2] - .985, .004)
            return smax(d, P[:, 1] - .020 + .070 * smoothstep(.95, .60, P[:, 2]), .004)

        def tailw(P):
            W = B.weights(P, 'torso'); t = .34 * smoothstep(.92, .60, P[:, 2]); r = smoothstep(-.10, .10, P[:, 0])
            W *= (1 - t)[:, None]
            W[:, IDX['thigh_r']] += t * r; W[:, IDX['thigh_l']] += t * (1 - r)
            return W

        def tpaint(P, N, at): at['col'][(P[:, 2] < .660) & (P[:, 2] > .632)] = MARK['col']
        K.add('coat', [(tail, TOP)], (-.38, -.36, .52), (.38, .14, 1.02), 1500, vox=.0032, weight=tailw, under=[], paint=tpaint, shell='double', lod=420,
              chart=lambda C, N: np.where(tmid(C.astype(F)) > -.006, 0, 100))
        up, sh, o = B.upper['l'], J['upper_arm_l'], norm(A(-.643, 0, .766))

        def pa(P):
            q = P - sh
            s, c, y = q @ up.d, q @ o, np.abs(q[:, 1])
            r = []
            for s0, s1, g in ((-.14, .045, .036), (.030, .110, .024)):
                d = smax(up(P, 0.) - g - .16 * np.maximum(s - s1 + .05, 0), np.maximum(s0 - s, s - s1 + .10 * y), .005)
                r.append(smax(d, -.012 - c + .25 * np.maximum(s - .05, 0), .010))
            return r
        c = sh + up.d * .02
        K.add('pauldL', [(lambda P: pa(P)[0], HARD), (lambda P: pa(P)[1], HARD)], c - .20, c + .20, 420, vox=.0028,
              weight=lambda P: .82 * B.weights(P, 'upper_arm_l') + .18 * B.weights(P, 'chest'), under=[lambda P: B.d_arm(P, 'l', .008)], margin=.0)
    else:
        # ---- baseball cap
        def cap(P):
            d = smax(ellipsoid(P, (0, -.014, 1.732), (.091, .114, .098)), 1.736 - .020 * smoothstep(.02, -.09, P[:, 1]) - P[:, 2], .005)
            th = np.arctan2(P[:, 0], P[:, 1] + .014)
            d += DET[0] * .0018 * np.exp(-((np.abs(((th / np.pi * 3) % 1) - .5) - .5) / .02) ** 2) * (P[:, 2] > 1.75)
            return np.minimum(d, ellipsoid(P, (0, -.014, 1.830), (.008, .008, .005)))

        def brim(P):
            y = P[:, 1] - .070
            z = 1.752 - 6.5 * P[:, 0] ** 2 - .16 * y
            pl = (np.hypot(P[:, 0] / .080, np.maximum(y, 0) / .122) - 1) * .080
            return smax(smax(np.abs(P[:, 2] - z) - .0040, pl, .003), -y, .004)
        K.add('hat', [(cap, SHELL), (brim, MARK2)], (-.13, -.15, 1.68), (.13, .22, 1.86), 900, vox=.0019, weight='head', uv=1.1, under=[lambda P: B.head(P) + .003], margin=.0,
              paint=lambda P, N, at: at['col'].__setitem__((np.hypot(P[:, 0], P[:, 2] - 1.785) < .021) & (P[:, 1] > .05), MARK['col']))

        # ---- neck scarf
        def scarf(P):
            q = P - A(0, -.012, 0)
            th = np.arctan2(q[:, 0], q[:, 1])
            ring = np.hypot(np.hypot(q[:, 0] / 1.02, q[:, 1]) - .088, (P[:, 2] - 1.545 + .02 * np.cos(th)) * .75) - .024
            ring -= .005 * np.sin(th * 5 + P[:, 2] * 90) + .003 * fbm(P, .03, 4)
            knot = smax(np.abs(B.torso(P, .022)) - .007, np.maximum(np.abs(P[:, 0]) - (P[:, 2] - 1.385) * .75, P[:, 2] - 1.54), .006)      # folded triangle on the chest
            return smin(ring, smax(knot, -P[:, 1], .01), .01)
        K.add('scarf', [(scarf, MARK2)], (-.16, -.16, 1.36), (.16, .20, 1.62), 700, vox=.0026, weight='torso', under=[jacket], margin=.006)

K.belt(.958, .030 + G * .5, .023)
K.side('pouchA', -80, .930, .105, .125, .050, o=.030 + G * .5)
K.holster('r')
for sd in 'lr':
    if not (POLICE or sd == 'l'): continue
    k = J['shin_' + sd]

    def pad(P, k=k):
        d = smax(smax(ellipsoid(P, k + A(0, .012, .004), A(.078, .082, .100) * (1.17 if HEAVY else 1)), rrect(P[:, 0], P[:, 2], k[0], k[2] - .002, .054, .080, .03), .012), k[1] + .018 - P[:, 1], .01)
        return d + DET[0] * .003 * np.exp(-((np.abs(P[:, 2] - k[2]) - .026) / .003) ** 2)

    def kst(P, k=k, sd=sd):
        t = P[:, 2] - k[2]
        return smax(B.d_leg(P, sd, .011), np.minimum(np.abs(t - .050), np.abs(t + .055)) - .010, .003)
    K.add('knee' + sd.upper(), [(pad, HARD if POLICE else VEST), (kst, VEST)], k - .14, k + .14, 330, vox=.0024, weight=K.knee_w(sd), under=['pants'], margin=.004)
K.extremities(BOOT, RUB, VEST, GLOVE, HARD if POLICE else VEST, pants=pants, big=1.08 if HEAVY else 1.0)
build(f'{SQUAD}_{ROLE}', B, parts, dict(scout=1.76, heavy=1.90, marksman=1.80)[ROLE], OUT, TEX, res=RES, dirt=.45 if POLICE else .7)
