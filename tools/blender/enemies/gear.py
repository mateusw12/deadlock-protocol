"""Reusable equipment builders shared by the characters."""
from sdf import *
from body import *
from pipeline import Part


class Kit:
    def __init__(self, B, parts, tag, web, rub, frame):
        self.B, self.parts, self.tag, self.web, self.rub, self.frame = B, parts, tag, web, rub, frame

    def subs(self, s, **o):
        return [(f, {**self.tag, **o}[t]) for f, t in s]

    def add(self, *a, **k):
        self.parts.append(Part(*a, **k)); return self.parts[-1]

    def mags(self, xs, z, base, size=(.078, .150, .034), under=(), tris=210):
        """front magazine pouches; base = grow of the panel they sit on"""
        for i, x in enumerate(xs):
            p, n = raycast(lambda P: self.B.torso(P, base), (x, .5, z), (0, -1, 0))
            n = norm(A(n[0] * .8, n[1], 0))
            self.add(f'mag{i}', self.subs(mag_pouch(p + n * .012, out_frame(n), *size)), p - .13, p + .13, tris, lod=36, vox=.0018,
                     weight=('at', (x, .1, z + .02), 'torso'), under=list(under), margin=.003)

    def knee_w(self, sd):
        """pad stays rigid, the straps behind it follow the cloth"""
        B, k = self.B, self.B.J['shin_' + sd]
        r = B.weights((k + A(0, .05, -.025))[None], 'legs')

        def f(P):
            m = smoothstep(.0, .035, P[:, 1] - k[1])[:, None]
            return B.weights(P, 'legs') * (1 - m) + r * m
        return f

    def belt(self, z=.962, grow=.026, h=.021):
        B = self.B
        f = lambda P: smax(B.torso(P, grow), np.abs(P[:, 2] - z - .02 * P[:, 1]) - h, .004)
        y = raycast(f, (0, .5, z), (0, -1, 0))[0][1]
        bk = lambda P: box(P, (0, y + .002, z + .003), (.027, .010, h * .92), .005)
        self.add('belt', [(f, self.web), (bk, self.frame)], (-.32, -.30, z - .06), (.32, .30, z + .06), 420, vox=.0026, weight='hips',
                 under=[lambda P: B.torso(P, .008)], margin=.0)

    def side(self, name, ang, z, w, h, d, tris=210, o=.024, weight='hips', **kw):
        B = self.B
        a = np.radians(ang)
        dr = A(np.sin(a), np.cos(a), 0)
        p, n = raycast(lambda P: B.torso(P, o), dr * .5 + A(0, 0, z), -dr)
        n = norm(A(n[0], n[1], 0))
        c = p + n * d * .42
        self.add(name, self.subs(pouch(c, out_frame(n), w, h, d, **kw)), c - .17, c + .17, tris, lod=40, vox=.0022, weight=weight,
                 under=['belt', lambda P: B.torso(P, .008)], margin=.003)

    def holster(self, sd='r', out=.108):
        B, sg = self.B, (1 if sd == 'r' else -1)
        th = B.thigh[sd]
        hc = B.J['thigh_' + sd] + th.d * .20 + A(sg * out, .010, 0)
        HR = out_frame(norm(A(sg, .1, .1)), up=-th.d)
        hol = lambda P: smin(box(P, hc, (.036, .021, .070), .012, HR), box(P, hc + th.d * .075 + A(0, .012, 0), (.022, .017, .040), .010, HR), .02)
        grip = lambda P: box(P, hc - th.d * .092 + A(sg * .002, -.018, 0), (.021, .014, .040), .009, HR @ rot((0, 1, 0), 16 * sg))
        hstr = lambda P: smax(th(P, .012), np.minimum(np.abs(th.coords(P)[0] - .36), np.abs(th.coords(P)[0] - .54)) * th.L - .012, .003)
        hdrop = lambda P: box(P, hc - th.d * .15 + A(-sg * .010, 0, 0), (.02, .008, .10), .004, HR)
        lo, hi = ((.0, -.18, .55), (.33, .18, .98)) if sg > 0 else ((-.33, -.18, .55), (.0, .18, .98))
        self.add('holster', [(hol, self.rub), (grip, self.tag['mag']), (hdrop, self.web), (hstr, self.web)], lo, hi, 600, lod=90, vox=.0024,
                 weight='thigh_' + sd, under=['pants', 'belt'], margin=.003)

    def extremities(self, boot, sole, lace, glove, guard, big=1.0, shaft=.27, pants=None, boot_tris=740, glove_tris=900, gscale=None):
        B = self.B
        for sd, sg in (('l', -1), ('r', 1)):
            u, s, l = B.boot(sd, shaft, big)
            a = B.J['foot_' + sd]
            self.add('boots' + sd.upper(), [(u, boot), (s, sole), (l, lace)], (a[0] - .14, -.14, -.01), (a[0] + .14, .29, shaft + .03), boot_tris, vox=.0024,
                     weight='legs', under=[pants] if pants else [], margin=.008)
            g, gu, st = B.glove(sd)
            h = B.J['hand_' + sd] + B.fore['r'].d * A(sg, 1, 1) * .08
            self.add('glove' + sd.upper(), [(g, glove), (gu, guard), (st, self.web)], h - .17, h + .17, glove_tris, lod=130, vox=.0018, weight='body', uv=1.15)
