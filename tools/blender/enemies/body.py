"""Human proportions, skeleton, analytic skin weights and reusable clothing / gear shapes.

Everything is authored for a 1.80 m figure; the pipeline scales the finished character.
"""
import numpy as np
from sdf import (A, F, DET, Limb, Column, RingFolds, box, capsule, cylinder, drag_folds, ellipsoid, fbm,
                 noise, norm, rot, smax, smin, smoothstep, union)

BONES = ['hips', 'spine', 'chest', 'neck', 'head',
         'shoulder_l', 'upper_arm_l', 'forearm_l', 'hand_l', 'shoulder_r', 'upper_arm_r', 'forearm_r', 'hand_r',
         'thigh_l', 'shin_l', 'foot_l', 'thigh_r', 'shin_r', 'foot_r']
PARENT = {'hips': None, 'spine': 'hips', 'chest': 'spine', 'neck': 'chest', 'head': 'neck'}
for _s in 'lr':
    PARENT.update({f'shoulder_{_s}': 'chest', f'upper_arm_{_s}': f'shoulder_{_s}', f'forearm_{_s}': f'upper_arm_{_s}',
                   f'hand_{_s}': f'forearm_{_s}', f'thigh_{_s}': 'hips', f'shin_{_s}': f'thigh_{_s}',
                   f'foot_{_s}': f'shin_{_s}'})
IDX = {b: i for i, b in enumerate(BONES)}


def lin(h):
    """'#rrggbb' -> linear RGB"""
    c = np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)])
    return tuple(np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4))


def Mat(col, rough=.85, metal=0., wear=0., emis=0., linen=0., denim=0., hessian=0., leather=0., dirt=0.):
    return dict(col=lin(col) if isinstance(col, str) else col, rough=rough, metal=metal, wear=wear, emis=emis,
                tex=(linen, denim, hessian, leather), dirt=dirt)


def mir(f):
    return lambda P: f(P * A(-1, 1, 1))


class Body:
    def __init__(self, shoulder=0.185, limb=1.0, torso=1.0, legsep=0.0, arm=1.0):
        self.limb, self.arm = limb, arm
        c, s = np.cos(np.radians(40)), np.sin(np.radians(40))
        J = {'hips': (0, 0, .985), 'spine': (0, -.008, 1.085), 'chest': (0, -.012, 1.235),
             'neck': (0, -.018, 1.505), 'head': (0, -.004, 1.585)}
        up = np.array([shoulder, -.015, 1.462])
        d1 = np.array([c, -.035, -s]); d1 /= np.linalg.norm(d1)
        el = up + d1 * .300
        d2 = np.array([c, .075, -s]); d2 /= np.linalg.norm(d2)
        wr = el + d2 * .262
        J.update({'shoulder_r': (.035, -.005, 1.462), 'upper_arm_r': up, 'forearm_r': el, 'hand_r': wr,
                  'thigh_r': (.095 + legsep * .6, 0, .955), 'shin_r': (.125 + legsep, .014, .530),
                  'foot_r': (.142 + legsep, -.012, .102)})
        for b in list(J):
            J[b] = np.array(J[b], dtype=F)
            if b.endswith('_r'):
                J[b[:-1] + 'l'] = J[b] * A(-1, 1, 1)
        self.J = J
        self.d1, self.d2 = A(*d1), A(*d2)
        k = torso
        self.torso = Column([
            (.86, 0, .158 * k, .108 * k, .115 * k), (.95, -.004, .170 * k, .112 * k, .124 * k),
            (1.06, 0, .153 * k, .108 * k, .106 * k), (1.16, 0, .155 * k, .116 * k, .104 * k),
            (1.28, 0, .172 * k, .130 * k, .118 * k), (1.38, -.005, .180 * k, .122 * k, .128 * k),
            (1.45, -.012, .152 * k, .092 * k, .112 * k), (1.51, -.016, .098, .070, .084),
            (1.56, -.012, .066, .062, .066)])
        a, g = arm, limb
        self.upper, self.fore, self.thigh, self.shin = {}, {}, {}, {}
        for sd in 'lr':
            self.upper[sd] = Limb(J['upper_arm_' + sd], J['forearm_' + sd], (0, 1, 0), [
                (0, .066 * a, .072 * a, .070 * a), (.3, .060 * a, .064 * a, .062 * a), (.65, .054 * a, .058 * a, .056 * a),
                (1, .049 * a, .050 * a, .052 * a)])
            self.fore[sd] = Limb(J['forearm_' + sd], J['hand_' + sd], (0, 1, 0), [
                (0, .049 * a, .050 * a, .052 * a), (.25, .050 * a, .053 * a, .051 * a), (.65, .042 * a, .044 * a, .043 * a),
                (.9, .036 * a, .039 * a, .038 * a), (1, .035 * a, .038 * a, .037 * a)])
            self.thigh[sd] = Limb(J['thigh_' + sd], J['shin_' + sd], (0, 1, 0), [
                (0, .094 * g, .100 * g, .112 * g), (.25, .092 * g, .098 * g, .100 * g), (.6, .079 * g, .084 * g, .081 * g),
                (.9, .067 * g, .070 * g, .066 * g), (1, .064 * g, .069 * g, .062 * g)])
            self.shin[sd] = Limb(J['shin_' + sd], J['foot_' + sd], (0, 1, 0), [
                (0, .064 * g, .069 * g, .062 * g), (.12, .062 * g, .062 * g, .068 * g), (.35, .064 * g, .056 * g, .076 * g),
                (.62, .058 * g, .052 * g, .064 * g), (.78, .061 * g, .057 * g, .064 * g), (.88, .052, .052, .054),
                (1, .044, .046, .046)])

    # ---- raw volumes
    def d_arm(self, P, sd, grow=0.):
        return smin(self.upper[sd](P, grow), self.fore[sd](P, grow), .03)

    def d_leg(self, P, sd, grow=0.):
        return smin(self.thigh[sd](P, grow), self.shin[sd](P, grow), .03)

    def d_trap(self, P, grow=0.):
        Q = P * A(1, 1, 1)
        Q[:, 0] = np.abs(Q[:, 0])
        sx = self.J['upper_arm_r'][0]
        return capsule(Q, (.035, -.02, 1.545), (sx - .015, -.018, 1.472), .040 + grow, .054 + grow)

    def d_torso(self, P, grow=0.):
        return smin(self.torso(P, grow), self.d_trap(P, grow), .05)

    def d_up(self, P, grow=0.):
        """torso + arms, no folds (for straps lying on the shoulders)"""
        return union([self.d_torso(P, grow), self.d_arm(P, 'l', grow), self.d_arm(P, 'r', grow)], .05)

    # ---- weights
    def torso_w(self, P):
        z = P[:, 2]
        W = np.zeros((len(P), len(BONES)), F)
        a = smoothstep(.98, 1.13, z); b = smoothstep(1.14, 1.31, z)
        c = smoothstep(1.475, 1.55, z); d = smoothstep(1.555, 1.625, z)
        W[:, 0] = 1 - a
        W[:, 1] = a * (1 - b)
        W[:, 2] = a * b * (1 - c)
        W[:, 3] = a * b * c * (1 - d)
        W[:, 4] = a * b * c * d
        return W

    def weights(self, P, mode='body'):
        P = np.asarray(P, F)
        if mode in BONES:
            W = np.zeros((len(P), len(BONES)), F)
            W[:, IDX[mode]] = 1
            return W
        W = self.torso_w(P)
        if mode == 'torso':
            return W
        z = P[:, 2]
        if mode in ('body', 'legs'):
            for sd, sg in (('r', 1), ('l', -1)):
                J = self.J
                x = P[:, 0] * sg
                hip, kn, an = J['thigh_' + sd], J['shin_' + sd], J['foot_' + sd]
                m = smoothstep(-.055, .10, hip[2] - z + .25 * (x - .09)) * smoothstep(-.022, .022, x)
                m = m * (self.d_arm(P, sd) > .05)          # hands hang near the thighs
                dk = norm(an - hip)
                e = (P - kn) @ dk
                k = smoothstep(-.05, .055, e)
                f = smoothstep(-.045, .02, an[2] - z + .3 * (P[:, 1] - an[1] - .03))
                W *= (1 - m)[:, None]
                W[:, IDX['thigh_' + sd]] += m * (1 - k)
                W[:, IDX['shin_' + sd]] += m * k * (1 - f)
                W[:, IDX['foot_' + sd]] += m * k * f
        if mode in ('body', 'arms'):
            dt = self.torso(P)
            for sd, sg in (('r', 1), ('l', -1)):
                J = self.J
                x = P[:, 0] * sg
                sh, el, wr = J['upper_arm_' + sd], J['forearm_' + sd], J['hand_' + sd]
                d1, d2 = self.upper[sd].d, self.fore[sd].d
                a = (P - sh) @ d1
                ws = .65 * smoothstep(.06, .17, x) * smoothstep(1.36, 1.45, z) * smoothstep(1.56, 1.50, z)
                t = W[:, IDX['chest']] * ws
                W[:, IDX['chest']] -= t
                W[:, IDX['shoulder_' + sd]] += t
                m = smoothstep(-.055, .085, a) * smoothstep(-.035, .04, dt - self.d_arm(P, sd)) * (x > 0)
                k = smoothstep(-.05, .05, (P - el) @ d2)
                h = smoothstep(-.022, .016, (P - wr) @ d2)
                W *= (1 - m)[:, None]
                W[:, IDX['upper_arm_' + sd]] += m * (1 - k)
                W[:, IDX['forearm_' + sd]] += m * k * (1 - h)
                W[:, IDX['hand_' + sd]] += m * k * h
        return W

    # ---- clothing
    def jacket(self, grow=.004, hem=.945, seed=1, fold=1.0, cuff=.965, flare=.006, collar=True, pocket=None, waist=.014):
        """Sleeves + torso with compression folds, tension folds, hem and cuffs."""
        rf = {}
        for i, sd in enumerate('lr'):
            rf[sd] = (RingFolds(self.upper[sd], [(.18, .62, 3, .004, None), (.70, 1.02, 5, .0072, 0.)], seed + i),
                      RingFolds(self.fore[sd], [(-.02, .30, 4, .0068, 0.), (.45, .97, 6, .0052, None)], seed + 10 + i))
        lines = []
        for sg in (1, -1):
            sx = self.J['upper_arm_r'][0]
            lines += [((sg * (sx - .035), .10, 1.40), (sg * .05, .135, 1.24), .011, .008),
                      ((sg * (sx - .02), .095, 1.37), (sg * .09, .13, 1.17), .010, .007),
                      ((sg * (sx - .03), -.115, 1.41), (sg * .03, -.115, 1.28), .012, .008),
                      ((sg * (sx - .02), -.105, 1.37), (sg * .06, -.10, 1.14), .011, .007),
                      ((sg * .158, .02, 1.02), (sg * .05, .11, 1.12), .010, .007),
                      ((sg * .158, -.03, 1.04), (sg * .03, -.108, 1.10), .010, .007),
                      ((sg * .15, .05, 1.08), (sg * .02, .115, 1.05), .009, .006),
                      ((sg * .15, -.05, 1.09), (sg * .04, -.10, 1.16), .009, .006)]

        def f(P):
            z = P[:, 2]
            fl = grow + flare * smoothstep(1.06, hem, z) + waist * np.exp(-((z - 1.075) / .075) ** 2)
            d = self.d_torso(P, fl) - drag_folds(P, lines) * fold
            # blousing above the belt
            d -= .007 * fold * np.exp(-((z - hem - .055) / .022) ** 2) * (1 + .6 * noise(P, .06, seed + 3))
            for sd in 'lr':
                u, v = rf[sd]
                arm = self.d_arm(P, sd, grow) - (u(P) + v(P)) * fold
                sg = 1 if sd == 'r' else -1
                arm -= seam(P, self.fore[sd], sg, 90)
                if pocket:
                    arm -= limb_pocket(P, self.upper[sd], sg, 70, pocket, .080, .105, .004)[0]
                wr, dd = self.J['hand_' + sd], self.fore[sd].d
                s = (P - wr) @ dd
                arm -= .003 * np.exp(-((s + .018) / .012) ** 2)      # cuff hem
                arm = smax(arm, s + (1 - cuff) * .262, .005)
                d = smin(d, arm, .045)
            d -= fold * (.0028 * fbm(P, (.05, .05, .075), seed + 5))
            if collar:
                d = smin(d, _collar(P, grow), .012)
            wob = .004 * noise(P * A(1, 1, 0), .07, seed + 9)
            return smax(d, hem + wob - z, .006)
        return f

    def pants(self, grow=.004, seed=5, fold=1.0, end=.20, pocket=.27):
        rf = {}
        for i, sd in enumerate('lr'):
            rf[sd] = (RingFolds(self.thigh[sd], [(.04, .30, 3, .006, 0.), (.35, .70, 3, .0045, None), (.80, 1.0, 4, .007, np.pi)], seed + i),
                      RingFolds(self.shin[sd], [(-.02, .22, 4, .0065, np.pi), (.28, .52, 3, .005, None), (.58, .80, 5, .0085, None)], seed + 20 + i))
        lines = []
        for sg in (1, -1):
            lines += [((sg * .03, .085, .875), (sg * .13, .10, .80), .011, .009), ((sg * .03, .09, .895), (sg * .15, .075, .87), .010, .007),
                      ((sg * .04, -.10, .87), (sg * .15, -.075, .80), .012, .009), ((sg * .05, -.12, .90), (sg * .16, -.05, .88), .011, .007),
                      ((sg * .045, .06, .84), (sg * .11, .085, .69), .010, .007)]

        def f(P):
            z = P[:, 2]
            d = smax(self.torso(P, grow - .003), z - .955, .01)
            legs = []
            for sd in 'lr':
                a, b = rf[sd]
                sg = 1 if sd == 'r' else -1
                disp = limb_pocket(P, self.thigh[sd], sg, 78, pocket, .125, .145)[0] if pocket else 0
                legs.append(self.d_leg(P, sd, grow) - (a(P) + b(P)) * fold - disp - seam(P, self.thigh[sd], sg) - seam(P, self.shin[sd], sg))
            d = union([d] + legs, .035)
            d -= drag_folds(P, lines) * fold
            d -= fold * (.0028 * fbm(P, (.05, .05, .08), seed + 5))
            return smax(d, end + .006 * noise(P * A(1, 1, 0), .05, seed) - z, .008)
        return f

    def boot(self, sd, shaft=.27, big=1.0):
        """returns (upper, sole, laces) for one side"""
        an = self.J['foot_' + sd]
        sg = 1 if sd == 'r' else -1
        R = rot((0, 0, 1), -9 * sg)
        c = A(an[0], an[1], 0)
        top = self.J['shin_' + sd]
        dd = norm(top - an)
        foot = Limb((0, -.040, .060), (0, .168, .050), (0, 0, 1), [
            (0, .040, .050, .05), (.25, .041, .066, .05), (.5, .046, .060, .045), (.75, .051, .044, .045), (1, .044, .030, .04)])
        sh = Limb((0, -.006, .10), (0, -.006, shaft), (0, 1, 0), [
            (0, .043, .050, .050), (.35, .042, .045, .046), (.7, .049, .050, .052), (1, .053, .053, .057)])
        T = R

        def loc(P):
            q = (P - c) @ T
            q[:, :2] /= big
            # lean the shaft along the shin
            q[:, 0] -= sg * 0 * q[:, 2]
            return q

        def lean(P):
            q = (P - c) @ T
            h = np.maximum(P[:, 2] - an[2], 0)
            off = (A(dd[0] / dd[2], dd[1] / dd[2], 0) @ T)
            q = q - h[:, None] * off
            q[:, :2] /= big
            return q

        def upper(P):
            q, ql = loc(P), lean(P)
            d = smin(foot(q), sh(ql), .045)
            d = smax(d, ql[:, 2] - shaft, .006)
            # padded collar, heel counter, toe cap seams and creases at the ball
            d -= .003 * np.exp(-((ql[:, 2] - shaft + .015) / .010) ** 2)
            raw = d.copy()
            d += .0016 * np.exp(-((q[:, 1] - .125 + .25 * np.abs(q[:, 0])) / .003) ** 2) * (q[:, 2] > .03)
            d += .0016 * np.exp(-((q[:, 1] + .012 - .3 * (q[:, 2] - .05)) / .003) ** 2) * (q[:, 2] < .11)
            d += .0014 * np.sin(q[:, 1] * 420) * np.exp(-((q[:, 1] - .095) / .016) ** 2) * (q[:, 2] > .05)
            d -= .0012 * fbm(P, .03, 4)
            d = raw + (d - raw) * DET[0]
            return smax(d, .020 - P[:, 2], .003)

        def outline(q, g=0.):
            y = q[:, 1]
            r = np.interp(y, [-.045, .02, .115, .172], [.043, .043, .055, .046]).astype(F)
            yc = np.clip(y, -.045, .172)
            return np.hypot(q[:, 0], y - yc) - r - g

        def sole(P):
            q = loc(P)
            o = outline(q, .002)
            zt = .030 + .006 * smoothstep(.12, .20, q[:, 1]) + .004 * smoothstep(-.02, -.07, q[:, 1])
            d = smax(o, P[:, 2] - zt, .005)
            d = smax(d, .006 * smoothstep(.15, .21, q[:, 1]) - P[:, 2], .003)
            arch = box(q, (0, .018, 0), (.1, .017, .011), .003)
            d = smax(d, -arch, .003)
            lug = np.abs(((q[:, 1] + .2) % .022) - .011) - .003
            g = np.maximum(np.maximum(lug, P[:, 2] - .010), -(o + .012))
            return np.maximum(d, -g)

        def laces(P):
            q = lean(P)
            r = []
            for i in range(6):
                zz = .118 + i * (shaft - .155) / 5
                yy = .047 + .012 * max(0, 1 - i / 1.6)
                r.append(capsule(q, (-.017, yy - .004, zz), (.017, yy - .004, zz + .010 * (-1) ** i), .0042))
            return union(r)
        return upper, sole, laces

    def glove(self, sd):
        """right/left glove; half curled fingers around a grip whose axis is +Y (thumb side)."""
        wr = self.J['hand_r']
        d = self.fore['r'].d
        t = norm(A(0, 1, 0) - d * d[1])
        p = norm(np.cross(t, d))        # palm normal: down / inwards
        R = np.stack([d, t, p], 1).astype(F)
        segs = []
        for off, sc, curls, sp in ((.0315, .98, (24, 40, 28), 3), (.0105, 1.06, (46, 68, 42), 1), (-.0105, 1.0, (50, 70, 44), -1), (-.0305, .82, (54, 70, 44), -4)):
            pos = np.array([.094 - .004 * abs(off) / .03, off, -.004])
            ang, pts, rr = 0, [pos], [.0134, .0126, .0118, .0102]
            for L, c in zip((.046, .030, .023), curls):
                ang += np.radians(c)
                pos = pos + L * sc * np.array([np.cos(ang), np.tan(np.radians(sp)) * np.cos(ang), np.sin(ang)])
                pts.append(pos)
            segs.append([(pts[i], pts[i + 1], rr[i] * (.92 if sc < .9 else 1), rr[i + 1] * (.92 if sc < .9 else 1)) for i in range(3)])
        th = [np.array([.022, .026, .006])]
        for v, L in (((.62, .55, .45), .046), ((.80, .10, .52), .034), ((.80, -.22, .55), .026)):
            v = np.array(v); th.append(th[-1] + v / np.linalg.norm(v) * L)
        thumb = [(th[0], th[1], .0175, .0150), (th[1], th[2], .0145, .0132), (th[2], th[3], .0132, .0108)]

        def f(P):
            q = (P - wr) @ R
            palm = box(q, (.050, 0, -.002), (.047, .041, .0155), .015)
            palm = smin(palm, ellipsoid(q, (.040, .020, .010), (.034, .022, .017)), .012)
            palm = smin(palm, ellipsoid(q, (.045, -.026, .008), (.036, .017, .015)), .012)
            wrist = Limb((-.045, 0, 0), (.02, 0, 0), (0, 1, 0), [(0, .0305, .0345, .0335), (.6, .026, .031, .031), (1, .024, .034, .034)])(q)
            h = smin(palm, wrist, .02)
            for s in segs:
                fg = union([capsule(q, *x) for x in s], .004)
                # knuckle creases
                h = smin(h, fg, .007)
            h = smin(h, union([capsule(q, *x) for x in thumb], .006), .012)
            h = smax(h, -.040 - q[:, 0], .004)
            h -= .0009 * fbm(P, .02, 2) * DET[0]
            return h

        def guard(P):
            q = (P - wr) @ R
            g = box(q, (.080, .0, -.0185), (.016, .040, .0055), .005)
            for off in (.0315, .0105, -.0105, -.0305):
                g = smin(g, ellipsoid(q, (.088, off, -.020), (.017, .0098, .008)), .003)
            return g

        def strap(P):
            q = (P - wr) @ R
            w = Limb((-.045, 0, 0), (.02, 0, 0), (0, 1, 0), [(0, .0345, .0385, .0375), (.6, .030, .035, .035), (1, .028, .038, .038)])(q)
            return smax(w, np.abs(q[:, 0] + .014) - .011, .003)
        if sd == 'l':
            return mir(f), mir(guard), mir(strap)
        return f, guard, strap

    def head(self, P):
        """balaclava-covered head"""
        d = ellipsoid(P, (0, -.012, 1.708), (.076, .098, .098))
        d = smin(d, ellipsoid(P, (0, .026, 1.640), (.058, .068, .070)), .04)      # jaw / face
        d = smin(d, ellipsoid(P, (0, .078, 1.606), (.026, .022, .020)), .03)      # chin
        d = smin(d, capsule(P, (0, .080, 1.700), (0, .098, 1.662), .009, .013), .034)   # nose under the cloth
        d = smin(d, ellipsoid(P, (0, .074, 1.712), (.055, .018, .012)), .02)      # brow
        for sg in (1, -1):
            d = smax(d, -ellipsoid(P, (sg * .031, .108, 1.692), (.020, .018, .012)), .018)
            d = smin(d, ellipsoid(P, (sg * .076, -.010, 1.690), (.012, .022, .030)), .012)
        d = smin(d, capsule(P, (0, -.022, 1.50), (0, -.012, 1.62), .064, .060), .03)
        f = .0022 * np.sin(P[:, 2] * 260 + 5 * noise(P, .05, 3)) * smoothstep(1.60, 1.55, P[:, 2])
        return d - f - .0010 * fbm(P, .03, 8)


def _collar(P, grow):
    q = P - A(0, -.012, 0)
    r = np.hypot(q[:, 0] / 1.02, q[:, 1] / 1.0) - (.074 + grow)
    d = np.abs(r + .35 * (P[:, 2] - 1.53) * .3) - .007
    return smax(d, np.abs(P[:, 2] - 1.535 + .25 * q[:, 1]) - .030, .006)


def limb_pocket(P, limb, sg, ang, s0, w, h, amp=.007):
    """bellows pocket + flap on a limb; ang measured from the front towards the outside"""
    t, x, y = limb.coords(P)
    out = (P - limb.a - (P - limb.a) @ limb.d[:, None] * limb.d) @ norm(A(sg, 0, 0) - limb.d * limb.d[0] * sg)
    th = np.arctan2(out, y)
    rad = np.interp(np.clip(t, 0, 1), limb.pr[:, 0], limb.pr[:, 1]).astype(F)
    u = (th - np.radians(ang)) * rad
    v = t * limb.L - s0
    r = rrect(u, v, 0, 0, w / 2, h / 2, .010)
    d = amp * smoothstep(.004, -.004, r)
    d += .0035 * smoothstep(.0035, -.0025, rrect(u, v, 0, -h * .32, w / 2 + .003, h * .17, .006))
    d -= DET[0] * .0018 * np.exp(-((np.abs(u)) / .003) ** 2) * (r < 0) * (v > -h * .15)
    return d, th, u


def seam(P, limb, sg, ang=90):
    t, x, y = limb.coords(P)
    out = (P - limb.a) @ A(sg, 0, 0) - (P - limb.a) @ limb.d * limb.d[0] * sg
    th = np.arctan2(out, y) - np.radians(ang)
    return -DET[0] * .0022 * np.exp(-(th * .07 / .0032) ** 2) * (t > 0) * (t < 1)


# ---------------------------------------------------------------- 2D regions
def rrect(u, v, cu, cv, hu, hv, r):
    a, b = np.abs(u - cu) - (hu - r), np.abs(v - cv) - (hv - r)
    return np.hypot(np.maximum(a, 0), np.maximum(b, 0)) + np.minimum(np.maximum(a, b), 0) - r


def webbing(P, z0, z1, x1, amp=.0022, step=.034):
    """MOLLE-like rows, positive = out"""
    z = P[:, 2]
    v = ((z - z0) % step) / step
    row = smoothstep(.12, .20, v) * smoothstep(.80, .72, v)
    st = ((P[:, 0] + .5) % .038) / .038
    st = 1 - .7 * np.exp(-((st - .5) / .07) ** 2)
    m = (z > z0) & (z < z1) & (np.abs(P[:, 0]) < x1)
    return amp * row * st * m * DET[0]


# ------------------------------------------------------------------ pouches
def pouch(c, R, w, h, d, flap=.45, buckle=True):
    """c = centre, R columns = (right, out, up). returns subs [(sdf, tag)]."""
    R = np.asarray(R, F)
    c = A(*c)

    def body(P):
        q = (P - c) @ R
        b = box(q, (0, 0, 0), (w / 2, d / 2, h / 2), .010)
        b -= .004 * np.exp(-((q[:, 0] / (w * .35)) ** 2 + (q[:, 2] / (h * .4)) ** 2)) * (q[:, 1] > 0)
        b += DET[0] * .0012 * np.exp(-((np.abs(q[:, 0]) - w / 2 + .012) / .002) ** 2) * (q[:, 1] > 0)
        return b - DET[0] * .0012 * fbm(P, .03, 3)

    def fl(P):
        q = (P - c) @ R
        zc = h / 2 - h * flap / 2 + .004
        b = box(q, (0, .003, zc), (w / 2 + .003, d / 2 + .003, h * flap / 2), .008)
        return b - DET[0] * .0008 * fbm(P, .03, 5)

    def bk(P):
        q = (P - c) @ R
        s = box(q, (0, d / 2 + .004, h / 2 - h * flap), (.011, .005, h * .20), .003)
        return np.minimum(s, box(q, (0, d / 2 + .008, h / 2 - h * flap - .004), (.0145, .0055, .010), .003))
    subs = [(body, 'cloth'), (fl, 'flap')]
    if buckle:
        subs.append((bk, 'hard'))
    return subs


def mag_pouch(c, R, w, h, d, n=1):
    R = np.asarray(R, F)
    c = A(*c)

    def body(P):
        q = (P - c) @ R
        b = box(q, (0, 0, -h * .1), (w / 2, d / 2, h * .4), .008)
        b -= .002 * np.exp(-((q[:, 2] - h * .22) / .010) ** 2)
        return b - DET[0] * .001 * fbm(P, .03, 3)

    def mags(P):
        q = (P - c) @ R
        b = box(q, (0, 0, h * .18), (w / 2 - .008, d / 2 - .006, h * .32), .005)
        b += DET[0] * .0015 * (np.abs(((q[:, 0] + 1) % .012) - .006) < .0018) * (q[:, 1] > 0)
        return b

    def tab(P):
        q = (P - c) @ R
        return box(q, (0, d / 2 + .002, h * .12), (.008, .004, h * .22), .003)
    return [(body, 'cloth'), (mags, 'mag'), (tab, 'tab')]


def out_frame(n, up=(0, 0, 1)):
    """columns (right, out, up) with 'out' horizontal-ish along n"""
    n = norm(n)
    u = norm(np.asarray(up, F) - n * (np.asarray(up, F) @ n))
    r = np.cross(n, u)
    return np.stack([r, n, u], 1).astype(F)
