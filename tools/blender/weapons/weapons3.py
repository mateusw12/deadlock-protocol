"""Third set: autopistol, pdw, battle, scout, lever, rotary and the blades knife, karambit. Executed inside weapons.py."""
wlib.DEFAULT['fine'] = 1.0
wlib.PAL['metal'].update(scratch=.5, wear=1.1, cloud=.55)
wlib.PAL['metal2'].update(scratch=.5, cloud=.55)
wlib.PAL.update(
    wood=dict(col=(.046, .020, .010), col2=(.150, .070, .032), rough=.50, metal=0, wear=.55, wear_col=(.33, .205, .115), scratch=.35, grain=.2, dirt=.7, dirt_col=(.028, .018, .011), wood=('natural_walnut_veneer_diff_2k.jpg', .30, False, .28, .80)),
    oldwood=dict(col=(.040, .017, .008), col2=(.20, .090, .036), rough=.60, metal=0, wear=.95, wear_col=(.34, .22, .13), scratch=.8, grain=.3, dirt=.9, dirt_col=(.025, .017, .011), wood=('fine_grained_wood_diff_2k.jpg', .26, True, .12, .34)),
    checker=dict(col=(.075, .033, .015), col2=(.13, .060, .028), rough=.62, metal=0, wear=.5, wear_col=(.25, .15, .08), scratch=0, grain=.2, diamond=2.6),
    gold=dict(col=(.46, .30, .11), col2=(.54, .37, .15), rough=.30, metal=1, wear=.4, wear_col=(.6, .58, .52), dirt=.7, brush=((60, 2200, 60), .35)),
    blade=dict(col=(.30, .305, .31), col2=(.37, .375, .38), rough=.44, metal=1, wear=.8, wear_col=(.70, .70, .70), scratch=.5, dirt=.12, grain=.12, bev=.35, fine=.2, cloud=.25, brush=((900, 30, 2600), .30, (.42, 0, 0))),
    ground=dict(col=(.62, .625, .63), col2=(.70, .70, .705), rough=.36, metal=1, wear=.4, wear_col=(.8, .8, .8), scratch=.4, dirt=.05, grain=.06, bev=.2, fine=.08, cloud=.15, brush=((900, 3000, 40), .35, (.42, 0, 0))),
    edge=dict(col=(.86, .86, .87), col2=(.90, .90, .90), rough=.22, metal=1, wear=0, scratch=.2, dirt=0, grain=.03, bev=.1, fine=0, cloud=.1, brush=((900, 3600, 40), .2)),
)


def paint_faces(ob, fn, mats):
    """Re-assign materials per face: fn(centre in mm, normal) -> index in mats."""
    for m in mats[1:]: ob.data.materials.append(M(m))
    for p in ob.data.polygons:
        p.material_index = fn(p.center / MM, p.normal)
    return ob


def spline(P, n):
    """Catmull-Rom through 2D points, n samples per span."""
    P = [Vector(p) for p in P]; Q = [2 * P[0] - P[1]] + P + [2 * P[-1] - P[-2]]; out = []
    for i in range(1, len(Q) - 2):
        for k in range(n):
            t = k / n; a, b, c, d = Q[i - 1:i + 3]
            out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return out + [P[-1]]


def blade(E, S, thick, grind, full, cuts=None, blunt=0):
    """Blade body between an edge curve E and a spine curve S in the (y, z) plane.
    thick(i): half thickness, grind(i): bevel height as a fraction of the width, full(i): fuller depth, blunt: rings without an edge."""
    n = len(E); rings = []; kinds = {}
    for i in range(n):
        e, s = Vector(E[i]), Vector(S[i]); w = max((s - e).length, .3); t = thick(i); g_ = max(grind(i), .02); f = full(i)
        te = t * .98 if i < blunt else min(.42, t * .9); me = min(1.1 / w, g_ * .6)
        f0 = g_ + (1 - g_) * .26; f1 = g_ + (1 - g_) * .72; ch = min(.5 / w, .1)
        half = [(t - min(.4, t * .3), 1.0), (t, 1 - ch), (t, f1), (t - f, f1 - .035), (t - f, f0 + .035), (t, f0), (t, g_), (te, me)]
        ring = half + [(0 if i >= blunt else te * .5, 0)] + ([(-te * .5, 0)] if False else []) + [(-x, v) for x, v in half[::-1]]
        rings.append([(x, *(e + (s - e) * v)) for x, v in ring])
    return g.loft(rings, 'blade', sharp=7, cuts=cuts), rings


def grind_faces(ob, E, S, grind, blunt):
    """bevel -> ground steel, micro bevel -> polished edge."""
    mid = [(Vector(E[i]) + Vector(E[i + 1])) / 2 for i in range(len(E) - 1)]
    def fn(c, nrm):
        p = Vector((c.y, c.z)); best = None
        for i in range(blunt, len(E) - 1):
            e0, e1 = Vector(E[i]), Vector(E[i + 1]); s0, s1 = Vector(S[i]), Vector(S[i + 1])
            a = (e0 + e1) / 2; b = (s0 + s1) / 2; d = b - a; v = (p - a).dot(d) / max(d.length_squared, .01); q = a + d * v
            k = (p - q).length
            if best is None or k < best[0]: best = (k, v, i, d.length)
        if best is None or best[0] > 4: return 0
        _, v, i, w = best; g_ = (grind(i) + grind(i + 1)) / 2
        if abs(nrm.x) > .998: return 0          # flats taper by up to 2 degrees, bevels lean 7 or more
        if v * w < .8 and i >= blunt: return 2
        return 1 if v < g_ + .01 else 0
    return paint_faces(ob, fn, ['blade', 'ground', 'edge'])


# =====================================================================  KNIFE
def knife():
    # the handle leans 45 deg inside the fist, the blade 24 deg above the horizon; the ricasso is cut out for the index finger
    a = radians(24); U, V = Vector((cos(a), sin(a))), Vector((-sin(a), cos(a))); O = Vector((35, 37))
    W = lambda u, v: tuple(O + U * u + V * v)
    L, nb = 216, 9
    us = [0, 6, 12, 20, 28, 36, 40, 44, 48, 50, 53, 57, 62] + [70 + i * 9 for i in range(8)] + [140, 148, 156, 164, 172, 180, 188, 195, 201, 206, 210, 213.5, L]
    sm = lambda t: max(0, min(1, t)) ** 2 * (3 - 2 * max(0, min(1, t)))
    def ve(u):
        v = -7.6 - 9.6 * sm((u - 36) / 11) - 3.0 * sm((7 - u) / 7)
        return v + (15.6 * ((u - 134) / 82) ** 2.1 if u > 134 else 0)
    def vs(u):
        v = 11.5 + 1.2 * sm((u - 30) / 14)
        return v - (13.8 * ((u - 150) / 66) ** 1.45 if u > 150 else 0)
    E, S = [W(u, ve(u)) for u in us], [W(u, vs(u)) for u in us]
    th = lambda i: 2.5 * (1 - .80 * max(0, (us[i] - 110) / 106) ** 1.6)
    gr = lambda i: .02 if us[i] < 48 else .02 + .50 * sm((us[i] - 47) / 11)
    fu = lambda i: .95 * sm((us[i] - 53) / 8) * sm((158 - us[i]) / 22) + .001
    def teeth():
        for i in range(11):
            u = 52 + i * 5.2
            g.prism([W(u - .3, 14.6), W(u + 3.9, 14.6), W(u + 1.2, 9.2)], -6, 6, 'ground', 0)
        for i in range(5): g.prism([W(6 + i * 4.2, 13), W(8.4 + i * 4.2, 13), W(7.2 + i * 4.2, 10.4)], -6, 6, 'blade', 0)
    b, _ = blade(E, S, th, gr, fu, g.cutter(teeth), nb)
    grind_faces(b, E, S, gr, nb)
    # guard: thumb ramp on top, short quillon in front of the middle finger
    gd = [W(-7, 17), W(-1, 18.5), W(1.5, 13), W(1.5, -12), W(-1, -17), W(-6, -16), W(-7, -10)]
    g.prism(fillet(gd, 2.4, 3), -9.5, 9.5, 'metal2', 1, cham=2.2)
    for s in (1, -1): g.screw((s * 9.2, *W(-2.8, 0)), 2.2, s, 'steel')
    # rubber handle: curved spine through the fist, oval section with ribs and palm swell
    C = spline([W(-5, 0), (22, 28), (9, 11), (-6, -5), (-21, -21), (-37, -38), (-44, -46)], 6)
    rings = []; n = len(C)
    for i, c in enumerate(C):
        t = i / (n - 1); d = (C[min(i + 1, n - 1)] - C[max(i - 1, 0)]).normalized(); nn = Vector((-d.y, d.x))
        hh = 11.4 + 1.5 * math.sin(t * math.pi * 1.0) - 1.2 * math.exp(-((t - .13) / .08) ** 2) + 2.2 * sm((t - .9) / .1)
        ww = 9.6 + 1.6 * math.sin(t * math.pi) + .8 * sm((t - .9) / .1)
        groove = .75 if (i % 3 == 1 and .15 < t < .88) else 0
        rings.append([((ww - groove) * cos(q) * (1 - .10 * abs(sin(2 * q))), *(c + nn * (hh - groove) * sin(q))) for q in [2 * pi * k / 22 for k in range(22)]])
    g.loft(rings, 'rubber', sharp=60)
    # flat textured scales
    for s in (1, -1):
        A = C[8:-8]; up = [c + Vector((-1, 1)).normalized() * 5.4 for c in A[::4]]; dn = [c - Vector((-1, 1)).normalized() * 5.4 for c in A[::4]]
        g.prism([tuple(p) for p in up + dn[::-1]], s * 7, s * 11.7, 'stipple', .8)
        for k in (0, -1):
            c = (up[k] + dn[k]) / 2 + (A[4] - A[0]) * (.55 if k == 0 else -.55); g.screw((s * 11.6, c.x, c.y), 2.5, s, 'steel')
    # pommel with a lanyard hole
    e = (C[-1] - C[-3]).normalized(); q = Vector((-e.y, e.x)); B = C[-1]
    pm = [B - e * 3 + q * 13, B + e * 5 + q * 13.4, B + e * 13 + q * 8, B + e * 14 - q * 7, B + e * 5 - q * 13, B - e * 3 - q * 13]
    hole = B + e * 6.5 + q * 1
    g.prism(fillet([tuple(p) for p in pm], 3, 3), -8.4, 8.4, 'metal2', 1, cham=2.4, cuts=g.cutter(lambda: g.cyl((0, hole.x, hole.y), 3.2, 40, 'X', 'dark', 14)))
    g.empty('muzzle', (0, *W(L, (ve(L) + vs(L)) / 2)))
    p = W(17, -3.6)
    return [(T('knife'), -1, p[0] - 6, p[1] + 2, 13, 4.8, (.03, .03, .03), 1), (T('knife'), 1, p[0] - 6, p[1] + 2, 13, 4.8, (.03, .03, .03), 1)]


# =====================================================================  KARAMBIT
def karambit():
    wlib.PAL['accent'].update(col=(.10, .055, .020), col2=(.145, .082, .032), rough=.55)
    # the claw leaves the top of the fist, clears the index finger and hooks forward and down
    k = 9
    E = spline([(24, 37), (31, 49), (44, 57), (61, 58), (78, 50), (92, 34), (101, 14), (104, -8)], k)
    S = spline([(-1, 45), (7, 63), (24, 79), (49, 87), (76, 81), (97, 62), (108, 32), (104.4, -8.6)], k)
    n = len(E); sm = lambda t: max(0, min(1, t)) ** 2 * (3 - 2 * max(0, min(1, t))); nb = 13
    th = lambda i: 2.9 * (1 - .78 * (i / (n - 1)) ** 2.4)
    gr = lambda i: .02 + .50 * sm((i - nb + 1) / 7) if i >= nb - 1 else .02
    fu = lambda i: .001
    def holes():
        for y, z, r in ((22, 62, 4.6), (37, 70.5, 3.6), (51, 73.6, 2.7)): g.cyl((0, y, z), r, 30, 'X', 'ground', 20)
        for i in range(6):
            p, q = Vector(S[3 + i * 2]), Vector(S[4 + i * 2]); d = (q - p).normalized(); m = Vector((-d.y, d.x)); p = p + m * .6
            g.prism([tuple(p - d * 1.1), tuple(p + d * 1.1), tuple(p - m * 2.6)], -8, 8, 'blade', 0)
    b, _ = blade(E, S, th, gr, fu, g.cutter(holes), nb); grind_faces(b, E, S, gr, nb)
    # full tang handle along the fist, ring under the little finger
    R = Vector((-23, -63))
    tang = [(-1, 46), (25, 38), (22, 22), (14, 2), (6, -18), (-3, -40), (-8, -49), (-37, -49), (-31, -34), (-22, -12), (-14, 10), (-9, 30)]
    g.prism(fillet(tang, 5, 3), -2.9, 2.9, 'blade', .8)
    prof = [(12.6, -3.2), (12.6, 3.2), (13.8, 4.4), (17.4, 4.4), (18.8, 3), (18.8, -3), (17.4, -4.4), (13.8, -4.4)]
    bm_ = [[(x, R.x + r * cos(q), R.y + r * sin(q)) for r, x in prof] for q in [2 * pi * i / 40 for i in range(40)]]
    bm = bmesh.new(); vs = [[bm.verts.new(p) for p in r] for r in bm_]
    g._skin(bm, vs + [vs[0]], caps=False); g._obj(bm, 'blade', 0, sharp=28)
    # contoured scales with finger grooves
    cen = spline([(7, 34), (4, 16), (-3, -4), (-10, -23), (-19, -42)], 7)
    for s in (1, -1):
        rings = []; m = len(cen)
        for i, c in enumerate(cen):
            t = i / (m - 1); d = (cen[min(i + 1, m - 1)] - cen[max(i - 1, 0)]).normalized(); nn = Vector((-d.y, d.x))
            if nn.x < 0: nn = -nn
            z = c.y; fg = 1.9 * (cos((z - 7) / 18 * 2 * pi) * .5 + .5) * (1 if t > .06 else 0)
            hf, hb = 11.6 - fg, 11.4; w_ = 8.6 + 1.8 * math.sin(t * pi); en = min(1, .55 + 3.5 * min(t, 1 - t))
            sec = [(2.6, hf), (w_ * .72, hf - .4), (w_, hf - 3.4), (w_ + .5, 2), (w_ + .5, -4), (w_ - .2, -hb + 3.2), (w_ * .70, -hb + .3), (2.6, -hb)]
            r_ = [(s * (2.6 + (x - 2.6) * en), *(c + nn * v)) for x, v in sec]
            rings.append(r_)
        g.loft(rings, 'accent', sharp=50)
        for j in (3, 13, 24):
            c = cen[j]; g.screw((s * (8.9 + 1.6 * math.sin(j / (m - 1) * pi)), c.x, c.y), 2.7, s, 'steel', n=12)
        for j in range(6):
            c = cen[5 + j * 3]; g.prism(ribbon([(c.x - 5, c.y - 3.4), (c.x + 5, c.y + .6)], 1.5), s * 8.6, s * 11.3, 'stipple', 0) if j not in (2, 3) else None
    g.empty('muzzle', (0, 104.2, -8.4))
    return [(T('karambit'), -1, 58, 71, 13, 5.4, (.03, .03, .03), 1), (T('karambit'), 1, 58, 71, 13, 5.4, (.03, .03, .03), 1)]


# =====================================================================  MACHINE PISTOL
def autopistol():
    wlib.PAL['accent'].update(col=(.088, .070, .046), col2=(.115, .092, .062), rough=.60)
    BZ, zs = 65, 92
    g.grip(top=40, bot=-52, mat='accent', w=31, d=49, flare=2)
    g.guard(20, 82, 36, 11, 'accent', w=14, slope=16)
    g.trigger(46, 38, 21, w=7)
    fr = [(-58, 49), (-62, 41), (-54, 35), (-30, 33), (26, 31), (74, 31), (80, 25), (126, 25), (130, 30), (130, 49)]
    g.prism(fr, -14.6, 14.6, 'accent', .9, cham=2)
    for s in (1, -1):
        g.prism(fillet([(-24, 36), (8, 36), (14, 46), (-24, 46)], 2, 2), s * 14, s * 16, 'metal2', .8)
        g.cyl((s * 16, 4, 41), 4.2, 3, 'X', 'steel', 14); g.box((s * 17.6, 9, 42), (2, 13, 3.4), 'steel', .8, rot=Matrix.Rotation(radians(14), 3, 'X'))
        g.prism([(84, 29), (122, 29), (122, 42), (92, 42)], s * 14, s * 16, 'accent', .8)
        for i in range(4): g.box((s * 16, 97 + i * 7, 35), (1.6, 3, 9), 'accent', 0)
        g.cyl((s * 15, 62, 40), 3.6, 2.4, 'X', 'metal2', 12, .4)
    pins([(20, 40), (-40, 41)], 15, 2)
    for i in range(4): g.box((0, 90 + i * 9, 25), (19, 4.4, 3), 'accent', 0)
    # stub at the rear for a folding brace, below the travel of the slide
    g.prism(fillet([(-58, 47), (-58, 36), (-92, 34), (-98, 37), (-98, 45), (-94, 47)], 2, 2), -9.5, 9.5, 'metal2', .9, cham=1.6)
    g.cyl((0, -88, 40.5), 4.2, 24, 'X', 'steel', 14, .8); g.box((0, -76, 34.6), (12, 14, 3), 'rubber', 0)
    # golden barrel and slotted compensator that stay with the frame
    g.lathe([(18, 9.2), (70, 9.2), (71, 7.8), (132, 7.8)], 'gold', (0, BZ), 20, sharp=28); g.xsec(octo(18, 22, 3, 0, BZ + 1), 18, 56, 'gold', 0)
    def cc():
        for i in range(3):
            g.box((0, 146 + i * 11, 84), (13, 5, 14), 'dark', 0)
            for s in (1, -1): g.prism(ribbon([(142 + i * 11, 58), (148 + i * 11, 73)], 5), s * 9, s * 30, 'dark', 0)
        g.cyl((0, 180, BZ), 5.4, 30, 'Y', 'dark', 16)
    g.xsec(octo(28.6, 34, 6, 0, 63.6, 3), 134.5, 178, 'metal2', 1, cuts=g.cutter(cc))
    for s in (1, -1): g.screw((s * 14.4, 139, 58), 2.2, s)
    g.empty('muzzle', (0, 179, BZ)); g.empty('eject', (15, 38, 74))
    # skeletonised slide
    g.node = 'bolt'
    def c():
        g.xsec(rrect(19.4, 26, 3, 2, 0, 63), 16, 160, 'dark', 0)
        g.prism(fillet([(18, 68), (58, 68), (58, 94), (18, 94)], 1.5, 1), -6, 40, 'dark', 0)
        for s in (1, -1):
            g.prism(fillet([(72, 60), (98, 60), (106, 76), (80, 76)], 2, 1), s * 6, s * 30, 'dark', 0)
            g.prism(fillet([(104, 60), (116, 60), (122, 76), (112, 76)], 2, 1), s * 6, s * 30, 'dark', 0)
            for i in range(7): g.prism(ribbon([(-60 + i * 6, 53), (-55 + i * 6, 76)], 2.7), s * 13.6, s * 20, 'metal', 0)
        g.prism(fillet([(70, 77), (118, 77), (118, 92), (70, 92)], 1, 1), -4.5, 4.5, 'dark', 0)
    g.xsec(octo(29.4, 32.6, 6, 0, 65.6, 1), -66, 133, 'metal', .9, cuts=g.cutter(c))
    g.xsec(octo(13, 3, 1, 0, 82), -36, 12, 'metal2', 0); g.box((0, -66.6, 64), (16, 2.6, 19), 'metal2', .8); g.box((0, -68, 70), (7, 2, 4), 'steel', 0)
    g.prism([(-62, 80), (-62, zs - 1), (-60, zs), (-52, zs), (-42, 82), (-42, 80)], -11.4, 11.4, 'metal2', 0, cuts=g.cutter(lambda: g.box((0, -54, zs + .5), (4.6, 34, 8), 'dark', 0)))
    g.prism([(121, 80), (124, zs), (129, zs), (132, 80)], -1.9, 1.9, 'metal2', 0)
    for s in (1, -1): g.cyl((s * 6.3, -62.1, zs - 3.6), 1.3, .8, 'Y', 'glow', 10)
    g.cyl((0, 122.3, zs - 2.8), 1.35, 2.8, 'Y', 'glow', 10)
    g.empty('sight', (0, -62, zs + .3)); g.empty('hand_l', (0, 0, 0))
    # long magazine, half of it below the grip
    g.node = 'mag'; k = math.tan(radians(15))
    sec = lambda w, d, r, z: [(p[0], p[1] + z * k, z) for p in rrect(w, d, r, 3)]
    g.loft([sec(22, 34, 4, z) for z in (26, -54)], 'metal2', sharp=40)
    g.loft([sec(w, d, 6, z) for w, d, z in ((26, 40, -121), (26, 40, -58), (31, 48, -56), (31, 48, -52.4))], 'metal2', 0, sharp=30)
    g.loft([sec(w, d, 7, z) for w, d, z in ((27, 42, -131), (31, 47, -128), (31, 47, -120), (28, 43, -118))], 'poly', 0, sharp=30)
    for s in (1, -1):
        for i in range(5):
            z = -66 - i * 11; g.cyl((s * 12.6, z * k + 4, z), 2.6, 1.4, 'X', 'brass', 10)
        g.prism(ribbon([(-64 * k - 9, -64), (-116 * k - 9, -116)], 3), s * 12.4, s * 13.8, 'metal2', 0)
    g.node = 'body'
    return [(T('autopistol'), -1, -12, 57, 44, 11, (.55, .55, .53)), (T('autopistol'), 1, -14, 53, 32, 8, (.55, .55, .53)), (T('stripe'), -1, 40, 26.5, 1, .25, (.6, .4, .05))][:2]


# =====================================================================  PDW
def pdw():
    wlib.PAL['accent'].update(col=(.070, .074, .080), col2=(.094, .098, .105), rough=.60, metal=0)
    BZ, ZC = 82, 160
    g.grip(top=46, mat='poly', bot=-54)
    g.trigger(47, 44, 25)
    shell = [(-212, 98), (-216, 34), (-206, 24), (-176, 24), (-150, 44), (-104, 50), (-60, 44), (84, 44), (110, 38), (186, 40), (206, 58), (206, 88), (190, 107), (-204, 107)]
    def c():
        g.prism(fillet([(-150, 72), (-96, 72), (-96, 92), (-150, 92)], 3, 2), 13, 60, 'dark', 0)
        g.prism(fillet([(60, 90), (146, 90), (146, 97), (60, 97)], 3.4, 2), -60, -14, 'dark', 0)
        for i in range(3):
            for s in (1, -1): g.prism(ribbon([(154 + i * 15, 62), (162 + i * 15, 82)], 7), s * 15, s * 40, 'dark', 0)
    g.prism(shell, -22, 22, 'accent', 1, cham=6.5, cuts=g.cutter(c))
    # one-piece hand hole: the grip runs into a bow in front of the fingers
    g.prism(ribbon([(88, 48), (89, 10), (84, -28), (66, -54), (34, -64), (4, -62), (-12, -54)], 9), -9, 9, 'accent', 1.2, cham=2)
    g.prism(ribbon([(20, 13), (32, 10.5), (88, 10.5)], 4), -6.5, 6.5, 'accent', 1)
    for s in (1, -1):
        g.prism(fillet([(-90, 54), (70, 52), (80, 62), (70, 78), (-90, 78)], 6, 2), s * 21, s * 23.6, 'poly', .9)
        g.prism(fillet([(-204, 40), (-172, 40), (-156, 56), (-156, 92), (-204, 92)], 5, 2), s * 21, s * 23.4, 'poly', .9)
        for i in range(5): g.box((s * 23.6, -196 + i * 8, 66), (1.6, 3.4, 34), 'poly', 0)
        g.prism(fillet([(112, 46), (150, 46), (150, 58), (120, 58)], 3, 2), s * 21, s * 23, 'poly', .8)
    pins([(-82, 66), (64, 65), (-164, 60), (178, 52)], 23.4, 2.8); selector(4, 62, 23.4)
    g.empty('eject', (24, -122, 82))
    g.prism(fillet([(-214, 20), (-228, 20), (-233, 30), (-233, 100), (-227, 108), (-214, 108)], 4, 2), -20, 20, 'rubber', 1.6, cham=3)
    for i in range(6): g.box((0, -232, 34 + i * 12), (32, 4, 5), 'rubber', 0)
    # muzzle
    g.lathe([(200, 14), (214, 14), (216, 9), (226, 9)], 'steel', (0, BZ), 18, sharp=28)
    mc = g.cutter(lambda: [g.rot(g.slot_cut((13, 246, BZ), 24, 5, 10, 'X'), 'Y', a * 60 + 30, (0, 0, BZ)) for a in range(6)] + [g.cyl((0, 268, BZ), 6, 22, 'Y', 'dark', 14)])
    g.lathe([(222, 12), (224, 14), (264, 14), (267, 12)], 'metal2', (0, BZ), 24, cuts=mc, sharp=28)
    g.empty('muzzle', (0, 268, BZ))
    # magazine cradle and rear latch
    g.box((0, -204, 113), (30, 12, 14), 'metal', 1.2); g.box((0, -208, 121), (16, 8, 5), 'metal2', 0)
    for s in (1, -1): g.xsec([(s * 17.5, 106), (s * 21, 106), (s * 21, 112), (s * 17.5, 112)][::s], -196, 64, 'metal', 0)
    # reflex in front of the magazine, on its own bridge
    g.prism([(66, 104), (70, 132), (76, 138), (112, 138), (124, 126), (138, 104)], -17, 17, 'metal', 1, cham=4)
    fr = g.cutter(lambda: g.xsec(rrect(31, 28, 6, 4, 0, ZC), 40, 160, 'dark', 0))
    g.prism([(84, 134), (84, ZC + 15), (89, ZC + 19), (104, ZC + 19), (110, ZC + 12), (114, 134)], -20, 20, 'metal', 1, cham=4, cuts=fr)
    for s in (1, -1): g.screw((s * 20, 98, ZC), 2.6, s); g.cyl((s * 18, 104, 124), 4.6, 6, 'X', 'metal2', 12, .6)
    g.node = 'lens'; g.xsec(rrect(31.6, 28.6, 6.2, 4, 0, ZC), 98, 99, 'glass', 0); g.node = 'body'
    g.empty('sight', (0, 84, ZC)); g.empty('hand_l', (0, 156, 39))
    # translucent magazine lying on the receiver
    g.node = 'mag'
    g.xsec(rrect(33, 4, 1.5, 2, 0, 109.4), -194, 62, 'poly', 0)
    for y, l in ((-192, 12), (-64, 5), (52, 26)): g.xsec(rrect(37.4, 25.4, 5, 3, 0, 120), y - l / 2, y + l / 2, 'poly', 1)
    for i in range(27):
        y = -180 + i * 8.05
        if abs(y + 64) < 5: continue
        s = 1 if i % 2 else -1
        g.lathe([(s * -14.5, 3.7), (s * 3, 3.7), (s * 6, 2.6), (s * 8, 2.6)], 'brass', (y, 119.5), 10, 'X', sharp=42); g.lathe([(s * 8, 2.5), (s * 12, 1.7), (s * 14.5, .5)], 'steel', (y, 119.5), 10, 'X', sharp=42)
    g.node = 'shell'
    g.xsec(rrect(36, 24, 4.4, 3, 0, 120), -187, 41, 'smoke', 0)
    g.node = 'bolt'
    g.xsec(rrect(30, 18, 4, 2, 3, 82), -149, -98, 'steel', .5)
    for i in range(3): g.box((18.4, -140 + i * 5, 82), (1.6, 2.4, 14), 'steel', 0)
    g.box((-21, 138, 93.5), (16, 9, 5.4), 'metal2', .8); g.box((-31, 138, 93.5), (8, 15, 11), 'metal2', 1.4)
    g.node = 'body'
    return [(T('pdw'), -1, -58, 60, 46, 11.5, (.55, .55, .53)), (T('pdw'), 1, -58, 60, 46, 11.5, (.55, .55, .53)), (T('arrow'), -1, 126, 49, 6, 6, (.6, .4, .05))]


# =====================================================================  BATTLE RIFLE
def battle():
    BZ, ZS = 84, 142
    g.grip(top=46, mat='oldwood', side='checker')
    g.guard(22, 80, 44, 11, 'metal', w=15, slope=12)
    g.trigger(47, 44, 25)
    rec = [(-80, 98), (-84, 56), (-66, 43), (76, 43), (82, 30), (90, 28), (138, 34), (146, 44), (154, 52), (154, 100)]
    def c():
        g.prism(fillet([(38, 78), (112, 78), (112, 104), (38, 104)], 3, 2), 12, 60, 'dark', 0)
        g.prism(fillet([(30, 82), (128, 82), (128, 90), (30, 90)], 3.8, 2), 12, 60, 'dark', 0)
    g.prism(rec, -21, 21, 'metal', .9, cham=2.4, cuts=g.cutter(c))
    for s in (1, -1):
        g.prism(fillet([(84, 38), (136, 42), (138, 66), (84, 66)], 5, 2), s * 20, s * 22.6, 'metal', .9)
        g.prism(ribbon([(92, 46), (128, 49), (130, 60)], 3), s * 22, s * 23.8, 'metal', 0)
        g.prism(fillet([(-70, 52), (12, 50), (20, 58), (12, 68), (-70, 70)], 4, 2), s * 20, s * 22, 'metal2', .8)
        for y, z in ((-62, 93), (-26, 93), (10, 93), (146, 64), (146, 90)): g.cyl((s * 21.2, y, z), 2.6, 2.4, 'X', 'steel', 10, .6)
    pins([(-62, 60), (6, 57), (76, 52)], 22.2, 3); selector(-20, 60, 22)
    # pressed top cover with ribs
    tc = [(-20, 98), (20, 98), (20, 108), (13, 118), (-13, 118), (-20, 108)]
    g.xsec(tc, -78, 30, 'metal', 1.4, cuts=g.cutter(lambda: g.box((20, 90, 104), (30, 100, 22), 'dark', 0))); g.xsec(tc, 30, 150, 'metal', 1.4, cuts=g.cutter(lambda: g.prism([(38, 90), (112, 90), (112, 107), (38, 107)], 6, 50, 'dark', 0)))
    for y in (-62, -48, 124, 138): g.xsec([(p[0] * 1.05, 108 + (p[1] - 108) * 1.10) for p in tc], y - 3, y + 3, 'metal', 0)
    g.empty('eject', (23, 75, 92))
    # wood: rounded lower handguard with grooves, upper heat cover, straight stock
    hg = [rrect(w, h, r, 4, 0, z) for w, h, r, z in ((48, 40, 13, 70), (54, 46, 16, 72), (54, 45, 16, 73), (50, 41, 14, 74), (46, 38, 13, 75))]
    def gr():
        for s in (1, -1):
            for i in range(3): g.slot_cut((s * 28.5, 250, 60 + i * 10), 120, 4.4, 7, 'X', 'oldwood')
    g.loft([[(p[0], y, p[1]) for p in r] for r, y in zip(hg, (158, 172, 250, 320, 336))], 'oldwood', 0, sharp=40, cuts=g.cutter(gr))
    g.loft([[(p[0], y, p[1]) for p in rrect(w, h, 9, 4, 0, z)] for w, h, z, y in ((30, 24, 104, 160), (34, 28, 105, 172), (34, 28, 105, 300), (28, 23, 105, 314))], 'oldwood', 0, sharp=40)
    for y, l in ((156, 8), (339, 9)): g.xsec(fillet([(-22, 50), (22, 50), (27, 62), (25, 92), (17, 121 if y < 200 else 116), (-17, 121 if y < 200 else 116), (-25, 92), (-27, 62)], 4, 2), y - l / 2, y + l / 2, 'metal', 1)
    g.empty('hand_l', (0, 246, 50))
    # barrel, gas tube, block and sight tower
    g.lathe([(150, 11), (470, 10), (612, 9)], 'metal2', (0, BZ), 20, sharp=28); g.lathe([(312, 7.4), (452, 7.4)], 'metal', (0, 106), 14)
    for i in range(5): g.lathe([(352 + i * 12, 8.6), (358 + i * 12, 8.6)], 'metal', (0, 106), 14)
    g.xsec(fillet([(-10, 70), (10, 70), (14, 80), (13, 108), (8, 117), (-8, 117), (-13, 108), (-14, 80)], 2, 2), 444, 484, 'metal', 1); pins([(464, 78), (464, 98)], 13.6, 2.6)
    g.prism([(448, 114), (480, 114), (474, 128), (456, 128)], -7, 7, 'metal', .9)
    for s in (1, -1): g.prism([(454, 124), (476, 124), (472, ZS + 4), (460, ZS + 4)], s * 8.4, s * 11, 'metal', .8); g.prism([(454, 120), (476, 120), (476, 127), (454, 127)], s * 5, s * 11, 'metal', 0)
    g.box((0, 465, 134), (2.8, 5, 14), 'metal2', 0); g.cyl((0, 462.2, ZS - 3.4), 1.7, 1.2, 'Y', 'glow', 10)
    g.lathe([(338, 3.4), (596, 3.4), (598, 5)], 'steel', (0, 66), 10); g.box((0, 590, 72), (7, 12, 14), 'metal', 0)
    mc = g.cutter(lambda: [g.prism(fillet([(622 + i * 17, BZ - 8), (631 + i * 17, BZ - 8), (635 + i * 17, BZ + 8), (626 + i * 17, BZ + 8)], 1.5, 1), -40, 40, 'dark', 0) for i in range(3)] + [g.cyl((0, 682, BZ), 6.4, 26, 'Y', 'dark', 14)])
    g.lathe([(606, 11), (608, 14), (614, 14), (616, 13), (674, 15.4), (678, 14)], 'metal2', (0, BZ), 22, cuts=mc, sharp=28)
    g.empty('muzzle', (0, 679, BZ))
    # rear aperture
    g.box((0, -30, 120), (26, 34, 6), 'metal2', 1); g.prism([(-42, 121), (-20, 121), (-26, 134), (-36, 134)], -4, 4, 'metal2', 0)
    g.lathe([(-35, 9), (-29, 9), (-29, 6.2), (-35, 6.2)], 'metal2', (0, ZS), 28, closed=True); [g.cyl((s * 14, -24, 124), 5, 5, 'X', 'steel', 12, .6) for s in (1, -1)]
    g.empty('sight', (0, -35, ZS))
    # stock
    st = [(-76, 40, 46, 74, 10), (-100, 38, 46, 75, 12), (-126, 40, 54, 73, 14), (-170, 43, 80, 62, 16), (-240, 45, 102, 50, 17), (-296, 45, 114, 43, 17)]
    g.loft([[(p[0], y, p[1]) for p in rrect(w, h, r, 4, 0, z)] for y, w, h, z, r in st][::-1], 'oldwood', 0, sharp=40)
    g.loft([[(p[0], y, p[1]) for p in rrect(w, h, 17, 4, 0, 43)] for y, w, h in ((-303, 44, 112), (-301, 46.4, 116), (-294, 46.4, 116))], 'metal2', 0, sharp=30)
    for z in (6, 82): g.screw((0, -303, z), 3.4, -1, 'steel', 'Y')
    for s in (1, -1): g.cyl((s * 22, -262, 30), 6, 2.4, 'X', 'steel', 16, .6); g.cyl((s * 21, -90, 74), 3, 3, 'X', 'steel', 10, .6)
    # curved pressed-steel magazine
    g.node = 'mag'
    def yo(z): t = (46 - z) / 170; return 42 * t * t
    zz = [46 - 170 * i / 9 for i in range(10)]
    g.prism([(136 + yo(z), z) for z in zz] + [(90 + yo(z), z) for z in zz[::-1]], -13.5, 13.5, 'metal', .8, cham=2.4)
    for s in (1, -1):
        for o in (-13, 0, 13): g.prism(ribbon([(113 + o + yo(z), z) for z in zz[2:-1]], 4), s * 13, s * 14.8, 'metal', 0)
    y = yo(-124); g.prism([(86 + y, -120), (139 + y, -122), (141 + y, -130), (88 + y, -128)], -15.5, 15.5, 'metal2', .9, cham=1.5)
    g.node = 'bolt'
    g.xsec(rrect(28, 24, 4, 2, 3, 91), 40, 110, 'steel', .5)
    g.rod((14, 98, 86), (42, 100, 90), 4, 'steel', 10); g.lathe([(38, 4), (40, 6.4), (50, 7), (53, 5)], 'steel', (100, 90), 14, 'X', sharp=40)
    g.node = 'body'
    return [(T('battle'), -1, -44, 73, 50, 12.5, (.55, .55, .53)), (T('battle'), 1, -74, 73, 44, 11, (.55, .55, .53)), (T('num'), -1, -226, 40, 20, 17, (.02, .012, .008), 1), (T('num'), 1, -226, 40, 20, 17, (.02, .012, .008), 1)]


# =====================================================================  SCOUT
def scout():
    wlib.PAL['accent'].update(col=(.150, .098, .058), col2=(.195, .130, .080), rough=.42, metal=.9, wear=1.0, wear_col=(.50, .47, .42), dirt=.6)
    BZ, ZC = 85, 156
    g.grip(top=46, mat='poly')
    g.guard(22, 78, 44, 13, 'metal', w=11, slope=4, t=3)
    g.trigger(47, 44, 25)
    low = [(-60, 66), (-62, 54), (-48, 43), (72, 43), (75, 30), (80, 27), (124, 31), (128, 36), (128, 66)]
    g.prism(low, -16.5, 16.5, 'metal', .9, cham=2)
    c = g.cutter(lambda: (g.prism(fillet([(26, 76), (88, 76), (88, 94), (26, 94)], 3, 2), 11, 40, 'dark', 0), g.prism(fillet([(-46, 90), (40, 90), (40, 96), (-46, 96)], 2.9, 2), -40, -13, 'dark', 0)))
    g.xsec(octo(38, 45, 10, 0, 87.5, 3), -68, 132, 'metal', .9, cuts=c)
    for s in (1, -1):
        g.prism(fillet([(-50, 50), (16, 48), (22, 54), (16, 62), (-50, 62)], 3, 2), s * 16, s * 18, 'metal2', .8)
        g.prism([(82, 34), (118, 37), (114, 58), (88, 58)], s * 16, s * 18.4, 'accent', .8)
        for i in range(3): g.prism(ribbon([(90 + i * 8, 40), (94 + i * 8, 54)], 2.4), s * 18, s * 19.5, 'accent', 0)
    pins([(-40, 56), (56, 57), (122, 74), (-58, 80)], 18.4, 2.5); selector(-4, 55, 18)
    g.box((-18.4, 66, 52), (4, 8, 12), 'metal2', 1); g.empty('eject', (21, 57, 86))
    g.xsec(octo(18, 8, 2, 0, 112), -64, 404, 'metal', 0); g.rail(-64, 126, 113, 'metal')
    # skeleton handguard
    def hc():
        for i in range(5):
            y = 156 + i * 44
            for s in (1, -1):
                g.prism(fillet([(y, 68), (y + 34, 68), (y + 24, 98), (y + 8, 98)] if i % 2 else [(y + 10, 68), (y + 24, 68), (y + 34, 98), (y, 98)], 3, 2), s * 15, s * 40, 'dark', 0)
            g.slot_cut((0, y + 18, 58), 26, 9, 12, 'Z')
        g.cyl((0, 270, BZ), 16.5, 300, 'Y', 'dark', 20)
        g.prism([(392, 50), (420, 50), (420, 96)], -60, 60, 'dark', 0)
    g.xsec(octo(42, 52, 12, 0, 85, 12), 134, 404, 'accent', .9, cuts=g.cutter(hc)); g.xsec(octo(45, 54, 12.6, 0, 85, 12.6), 130, 146, 'metal', 1)
    pins([(138, 78), (138, 92)], 22.4, 2.4)
    for i in range(17): g.box((0, 146 + i * 15, 116.5), (9, 8, 1.8), 'metal', 0)
    # pencil barrel and three-prong tip
    g.lathe([(130, 9), (430, 8.4), (560, 7.6)], 'metal2', (0, BZ), 18, sharp=28); g.lathe([(404, 3.4), (438, 3.4)], 'steel', (0, 98), 10); g.xsec(octo(20, 26, 5, 0, 91), 430, 452, 'metal', .8)
    mc = g.cutter(lambda: [g.rot(g.box((13, 602, BZ), (18, 54, 7), 'dark', 0), 'Y', a * 120 + 30, (0, 0, BZ)) for a in range(3)] + [g.cyl((0, 610, BZ), 6, 60, 'Y', 'dark', 14)])
    g.lathe([(548, 10), (550, 11.6), (562, 11.6), (564, 10), (568, 11.4), (616, 11.4), (618, 10.4)], 'steel', (0, BZ), 24, cuts=mc, sharp=28)
    g.empty('muzzle', (0, 619, BZ))
    # skeleton stock
    g.lathe([(-62, 17), (-70, 17), (-72, 14.4), (-196, 14.4)], 'metal', (0, 86), 18, sharp=28)
    g.prism(fillet([(-140, 106), (-146, 66), (-166, 62), (-234, 14), (-246, 12), (-246, 104), (-238, 108)], 4, 2), -13, 13, 'accent', 1, cham=4, cuts=g.cutter(lambda: (g.prism(fillet([(-184, 62), (-230, 30), (-232, 62)], 5, 2), -40, 40, 'metal2', 0), g.prism(fillet([(-160, 104), (-160, 96), (-228, 96), (-228, 104)], 1, 1), 9, 40, 'dark', 0), g.prism(fillet([(-160, 104), (-160, 96), (-228, 96), (-228, 104)], 1, 1), -40, -9, 'dark', 0))))
    g.xsec(fillet([(-11, 106), (11, 106), (13, 111), (8, 117), (-8, 117), (-13, 111)], 3, 2), -236, -150, 'rubber', 1.2)
    for i in range(5): g.box((0, -226 + i * 16.5, 117), (13, 9, 1.6), 'stipple', 0)
    g.prism(fillet([(-245, 8), (-258, 8), (-263, 18), (-263, 98), (-257, 108), (-245, 108)], 4, 2), -16, 16, 'rubber', 1.6, cham=3)
    for i in range(7): g.box((0, -262, 22 + i * 11.6), (26, 4, 4.4), 'rubber', 0)
    # low power tube optic, hollow
    y0, y1 = -26, 112
    out = [(y0, 21.4), (y0 + 3, 23.4), (y0 + 30, 23.4), (y0 + 33, 21.4), (y0 + 42, 19.6), (y0 + 92, 19.6), (y0 + 104, 21.6), (y1 - 3, 21.6), (y1, 20.8)]
    g.lathe(out + [(y1, 19.4), (y0 + 60, 18), (y0, 18.6)], 'metal', (0, ZC), 32, closed=True, sharp=28)
    bf = []                                       # matt baffles keep the inside of the tube dark at grazing angles
    for i in range(7): bf += [(y0 + 10 + i * 18, 17.7), (y0 + 11 + i * 18, 16.6)]
    g.lathe([(y0 + 1.5, 18.5), (y0 + 60, 17.95), (y1 - 2, 19.3), (y1 - 2, 18.9)] + bf[::-1] + [(y0 + 1.5, 18.1)], 'lining', (0, ZC), 28, closed=True, sharp=28)
    wlib.PAL['lining'] = dict(col=(.006, .006, .007), rough=.95, metal=0, wear=0, scratch=0, fine=0, dirt=0)
    for i in range(4): a = y0 + 6 + i * 6; g.lathe([(a, 24.2), (a + 3, 24.2), (a + 3, 22.4), (a, 22.4)], 'rubber', (0, ZC), 28, closed=True)
    g.lathe([(y1 - 12, 22.6), (y1 - 8, 22.6), (y1 - 8, 20.6), (y1 - 12, 20.6)], 'accent', (0, ZC), 28, closed=True)
    yt = y0 + 67
    for ax, s in (('Z', 1), ('X', 1), ('X', -1)):
        o = ZC if ax == 'Z' else 0; cc = (0, yt) if ax == 'Z' else (yt, ZC)
        g.lathe([(o + s * 19, 9.4), (o + s * 23, 9.4), (o + s * 23, 10.6), (o + s * 31, 10.6), (o + s * 32.4, 9.4)], 'metal2', cc, 16, ax, sharp=28)
    g.prism([(y0 + 40, 120), (y0 + 128, 120), (y0 + 128, 128), (y0 + 96, ZC - 18.8), (y0 + 40, ZC - 18.8)], -10, 10, 'metal', 1, cham=2, cuts=g.cutter(lambda: g.prism(fillet([(y0 + 54, 126), (y0 + 100, 126), (y0 + 88, 133), (y0 + 54, 133)], 2, 2), -30, 30, 'metal', 0)))
    g.box((0, y0 + 84, 121), (27, 84, 6), 'metal', 1)
    for y in (y0 + 62, y0 + 106): g.cyl((15.6, y, 121), 4.4, 7, 'X', 'steel', 6)
    g.node = 'lens'; g.lathe([(y0 + 4, 18.6), (y0 + 5, 18.6)], 'glass', (0, ZC), 28); g.lathe([(y1 - 8, 19.2), (y1 - 7, 19.2)], 'glass', (0, ZC), 28); g.node = 'body'
    g.empty('sight', (0, y0, ZC)); g.empty('hand_l', (0, 246, 60))
    # light polymer magazine
    g.node = 'mag'; mag_box(80, 121, 42, -112, 22, 26, 'poly', 5, 'accent', 6)
    g.node = 'bolt'
    g.xsec(rrect(25, 17, 4, 2, 3, 85), 27, 92, 'steel', .5); g.box((16, 82, 85), (1.4, 10, 11), 'metal2', 0)
    g.box((-20, 32, 93), (14, 8, 4.8), 'metal2', .8); g.box((-28, 32, 93), (7, 16, 10), 'accent', 1.4)
    g.node = 'body'
    return [(T('scout'), 1, -46, 67.5, 48, 12, (.5, .5, .48)), (T('scout'), -1, 14, 67.5, 48, 12, (.5, .5, .48)), (T('num'), -1, -200, 68, 14, 12, (.05, .035, .025)), (T('num'), 1, -200, 68, 14, 12, (.05, .035, .025))]


# =====================================================================  LEVER ACTION
def lever():
    wlib.PAL['accent'].update(col=(.36, .33, .29), col2=(.17, .185, .25), rough=.34, metal=1, wear=.9, wear_col=(.56, .55, .53), dirt=.8, scratch=.6)   # colour case hardened steel
    wlib.PAL['metal'].update(col=(.050, .055, .072), col2=(.075, .082, .104), rough=.34)                                                             # deep blued
    BZ, TZ, ZS = 93, 64, 124
    g.grip(top=52, mat='wood', side='checker')
    g.trigger(49, 46, 25, w=6)
    rec = [(-58, 106), (-62, 56), (-50, 45), (100, 45), (114, 52), (114, 108), (106, 112), (-46, 112)]
    def c():
        g.prism(fillet([(18, 88), (80, 88), (80, 118), (18, 118)], 3, 2), -7, 40, 'dark', 0)
        g.prism(fillet([(64, 53), (100, 53), (100, 69), (64, 69)], 7.5, 4), 10, 40, 'dark', 0)
        g.box((0, -40, 112), (9, 40, 22), 'dark', 0)
    g.prism(rec, -17, 17, 'accent', .9, cham=2.2, cuts=g.cutter(c))
    pins([(96, 78), (-50, 62), (28, 50)], 17.2, 3)
    g.prism(fillet([(67, 56), (90, 56), (90, 66), (67, 66)], 4.5, 3), 11, 14.4, 'steel', .8)    # loading gate
    g.empty('eject', (18, 49, 104))
    # octagonal barrel, magazine tube, bands
    ob_ = [(12 * cos(pi / 8 + i * pi / 4), BZ + 12 * sin(pi / 8 + i * pi / 4)) for i in range(8)]
    g.xsec(ob_, 112, 604, 'metal', .8, scale1=.9, cuts=g.cutter(lambda: g.cyl((0, 604, BZ), 5.8, 30, 'Y', 'dark', 16)))
    g.lathe([(112, 10.4), (344, 10.4), (362, 10.4), (450, 10.4), (532, 10.4), (560, 10.4), (562, 11.4), (572, 11.4), (574, 9)], 'metal', (0, TZ), 20, sharp=28)
    for y, l in ((352, 12), (540, 9)): g.xsec(fillet([(-9, 50), (9, 50), (14, 60), (15, 92), (10, 106), (-10, 106), (-15, 92), (-14, 60)], 4, 2), y - l / 2, y + l / 2, 'accent' if l > 10 else 'metal', .9)
    pins([(352, 78)], 14.6, 2.6)
    g.empty('muzzle', (0, 605, BZ))
    # walnut fore-end with checkered sides
    fe = [(114, 40, 42, 70, 12), (126, 46, 50, 70, 15), (230, 47, 50, 70, 15), (322, 42, 45, 71, 14), (346, 36, 38, 72, 12)]
    g.loft([[(p[0], y, p[1]) for p in rrect(w, h, r, 4, 0, z)] for y, w, h, z, r in fe], 'wood', 0, sharp=40)
    for s in (1, -1): g.prism([(160, 58), (170, 82), (284, 82), (298, 70), (284, 58)], s * 21, s * 24.2, 'checker', .8)
    g.empty('hand_l', (0, 232, 45))
    # stock above the hand, curved steel butt
    st = [(-54, 33, 58, 77, 9), (-84, 34, 52, 80, 12), (-112, 36, 52, 80, 14), (-150, 40, 68, 72, 16), (-210, 43, 90, 60, 17), (-290, 44, 112, 47, 17)]
    g.loft([[(p[0], y, p[1]) for p in rrect(w, h, r, 4, 0, z)] for y, w, h, z, r in st][::-1], 'wood', 0, sharp=40)
    g.prism([(-286, 102), (-298, 105), (-303, 103), (-299, 78), (-297, 48), (-300, 16), (-306, -10), (-301, -12), (-286, -8)], -21.8, 21.8, 'accent', 1.2, cham=1.6)
    for s in (1, -1): g.prism(fillet([(-236, 40), (-196, 46), (-196, 68), (-236, 68)], 6, 3), s * 20, s * 22.6, 'accent', .8); g.screw((s * 22.6, -228, 54), 2.4, s); g.screw((s * 22.6, -204, 57), 2.4, s)
    # hammer, sights
    g.prism(fillet([(-42, 96), (-32, 96), (-31, 110), (-36, 113), (-52, 117), (-54, 113), (-44, 107)], 1.4, 2), -3.6, 3.6, 'steel', .8)
    g.box((0, 142, 107), (13, 26, 5), 'metal', .9)
    g.prism(fillet([(134, 108), (140, 108), (140, ZS - .4), (134, ZS - .4)], 1, 1), -11, 11, 'metal', 0, cuts=g.cutter(lambda: (g.box((0, 137, ZS), (3.6, 20, 8), 'dark', 0), g.cyl((0, 137, ZS + 2), 7, 20, 'Y', 'dark', 16))))
    g.box((0, 584, 105), (8, 26, 7), 'metal', .9); g.prism([(574, 108), (594, 108), (589, ZS - 1), (582, ZS - 1)], -1.5, 1.5, 'metal', 0); g.cyl((0, 581.6, ZS - 3), 1.8, 1.6, 'Y', 'glow', 12)
    g.empty('sight', (0, 134, ZS))
    # one cartridge entering the loading gate
    g.node = 'mag'
    o = Matrix.Translation((16.5, 58, 61)) @ Matrix.Rotation(radians(-9), 4, 'Z')
    g.lathe([(0, 6), (1.6, 6), (2.2, 5.2), (28, 5.2), (31, 4.4), (36, 4.2)], 'brass', n=16, axis='Y', o=o, sharp=35); g.lathe([(36, 4), (42, 3), (45, 1.6)], 'steel', n=16, axis='Y', o=o)
    # lever with trigger guard and finger loop, hinge in front of the trigger
    g.node = 'lever'; g.origins['lever'] = (0, 90, 45)
    g.prism(ribbon([(90, 48), (88, 30), (80, 15), (66, 11), (24, 11), (17, 15)], 5), -5.5, 5.5, 'accent', 1)
    lp = spline([(80, 16), (76, -4), (68, -28), (52, -50), (28, -62), (4, -62), (-13, -53)], 4)
    g.prism(ribbon([tuple(p) for p in lp], 6), -6, 6, 'accent', 1.2); g.cyl((0, 90, 45), 7, 13, 'X', 'accent', 18, 1); g.box((0, 72, 46), (8, 40, 6), 'accent', .8)
    for s in (1, -1): g.screw((s * 6.4, 90, 45), 3.4, s)
    g.node = 'bolt'
    g.xsec(rrect(20, 20, 6, 3, 1, 101.4), 16, 82, 'steel', .5); g.box((5, 70, 111.6), (4, 20, 1.6), 'metal', 0); g.xsec(rrect(8, 12, 3, 2, 0, 100), -30, 18, 'steel', 0)
    g.node = 'body'
    d = (.022, .021, .02)
    return [(T('engrave'), -1, -44, 54, 134, 55, d, 1), (T('engrave'), 1, -46, 54, 108, 44.3, d, 1)]


# =====================================================================  ROTARY
def rotary():
    wlib.PAL['accent'].update(col=(.150, .118, .040), col2=(.195, .155, .058), rough=.58, wear=.9, wear_col=(.07, .07, .07), dirt=.9)
    AZ, ZC = 102, 178
    g.grip(top=46, mat='poly')
    g.guard(22, 80, 44, 11, 'metal', w=15, slope=8)
    g.trigger(47, 44, 25)
    # lower frame and motor housing
    fr = [(-112, 84), (-116, 56), (-96, 43), (84, 43), (160, 36), (166, 42), (166, 84)]
    g.prism(fr, -25, 25, 'metal', 1, cham=4)
    for s in (1, -1):
        g.prism(fillet([(-100, 52), (10, 50), (18, 58), (10, 70), (-100, 72)], 4, 2), s * 24, s * 26.4, 'metal2', .8); g.prism(fillet([(30, 52), (74, 52), (74, 72), (30, 72)], 4, 2), s * 24, s * 26, 'accent', .8)
    pins([(-88, 61), (4, 59), (36, 62), (68, 62)], 26.4, 3.2); selector(-20, 60, 26)
    def hc():
        for i in range(10): g.rot(g.slot_cut((40, -58, AZ), 44, 7, 10, 'X'), 'Y', i * 36 + 18, (0, 0, AZ))
        g.prism(fillet([(76, 84), (128, 84), (128, 112), (76, 112)], 4, 2), 28, 70, 'dark', 0)
    g.lathe([(-114, 20), (-112, 30), (-100, 36), (-96, 38.5), (-22, 38.5), (-20, 41), (142, 41), (146, 38), (150, 38)], 'metal', (0, AZ), 32, cuts=g.cutter(hc), sharp=28)
    for y in (-16, 60, 138): g.lathe([(y - 4, 42.6), (y + 4, 42.6)], 'metal2', (0, AZ), 36, sharp=28)
    for i in range(10):
        a = 2 * pi * i / 10; g.cyl((36 * cos(a), 150.5, AZ + 36 * sin(a)), 2.4, 3, 'Y', 'steel', 6)
    g.lathe([(20, 41.6), (48, 41.6)], 'accent', (0, AZ), 36)
    g.empty('eject', (42, 102, 98))
    # battery pack as fore-end, tied to the housing
    g.prism([(160, 40), (164, 56), (214, 62), (214, 40)], -20, 20, 'metal', 1, cham=3)
    def bc():
        for i in range(6):
            for s in (1, -1): g.slot_cut((s * 26, 236 + i * 26, 38), 16, 26, 7, 'X', 'poly')
    g.xsec(octo(50, 54, 9, 0, 37, 12), 204, 388, 'poly', 1.2, cuts=g.cutter(bc))
    for y in (208, 384): g.xsec(octo(53, 57, 10, 0, 37, 13), y - 6, y + 6, 'metal', 1)
    g.box((0, 392, 38), (22, 8, 22), 'metal2', 1); g.cyl((0, 397, 38), 7, 5, 'Y', 'steel', 14, .8); g.prism([(330, 60), (376, 60), (372, 70), (336, 70)], -9, 9, 'metal', 1)
    g.empty('hand_l', (0, 292, 9))
    # cable from the pack into the motor
    cab = [(-20, 208, 24), (-30, 186, 30), (-36, 160, 48), (-43, 128, 66), (-43, 106, 80), (-34, 92, 88)]
    for a, b in zip(cab, cab[1:]): g.rod(a, b, 5, 'rubber', 14)
    g.lathe([(0, 6.6), (1.2, 7.8), (9, 7.8), (16, 9.6), (22, 9.6)], 'metal2', n=16, o=Matrix.Translation((-43, 106, 80)) @ (Vector((-26, 80, 98)) - Vector((-43, 106, 80))).to_track_quat('Z', 'Y').to_matrix().to_4x4(), axis='Z', sharp=40)      # gland where it enters the housing
    for p in cab[1:-1]: g.lathe([(-3, 6.4), (3, 6.4)], 'metal2', n=10, axis='Z', o=Matrix.Translation(p) @ (Vector(cab[-1]) - Vector(cab[1])).to_track_quat('Z', 'Y').to_matrix().to_4x4())
    # short shoulder pad
    g.lathe([(-110, 16), (-190, 16)], 'metal', (0, AZ - 6), 18)
    g.prism(fillet([(-160, 122), (-166, 62), (-196, 40), (-226, 36), (-230, 42), (-230, 124), (-224, 130), (-168, 130)], 5, 2), -20, 20, 'poly', 1, cham=6)
    g.prism(fillet([(-229, 30), (-248, 30), (-253, 40), (-253, 122), (-247, 132), (-229, 132)], 4, 2), -22, 22, 'rubber', 1.8, cham=3)
    for i in range(7): g.box((0, -252, 46 + i * 12), (36, 4, 5), 'rubber', 0)
    # carry handle, shifted right so that it stays out of the sight picture
    for y in (24, 132): g.rod((14, y, 138), (38, y, 178), 6, 'metal', 10)
    g.lathe([(8, 7), (10, 9.4), (146, 9.4), (148, 7)], 'rubber', (39, 180), 14, sharp=40)
    for i in range(8): g.lathe([(26 + i * 14, 10.4), (32 + i * 14, 10.4)], 'rubber', (39, 180), 12, sharp=40)
    # small reflex
    g.xsec(octo(24, 12, 2, 0, 147), -34, 56, 'metal', .8); g.box((0, 6, 156), (26, 54, 8), 'metal', 1)
    fr = g.cutter(lambda: g.xsec(rrect(29, 27, 7, 4, 0, ZC), -40, 60, 'dark', 0))
    g.prism([(4, 156), (6, ZC + 14), (10, ZC + 17.4), (22, ZC + 17.4), (27, ZC + 12), (30, 156)], -18.5, 18.5, 'metal', 1, cham=4, cuts=fr)
    for s in (1, -1): g.screw((s * 18.5, 17, ZC), 2.4, s)
    g.cyl((0, -10, 160.6), 4.6, 3, 'Z', 'rubber', 12, .8); g.cyl((14, 6, 155), 4.6, 8, 'X', 'steel', 12, .8)
    g.node = 'lens'; g.xsec(rrect(29.6, 27.6, 7, 4, 0, ZC), 16, 17, 'glass', 0); g.node = 'body'
    g.empty('sight', (0, 6, ZC))
    # drum
    g.node = 'mag'; DX, DZ, DR = 20, -40, 70
    cb = g.cutter(lambda: [g.cyl((DX + 44 * cos(a * pi / 4 + pi / 8), y, DZ + 44 * sin(a * pi / 4 + pi / 8)), 9.5, 8, 'Y', 'dark', 14) for a in range(8) for y in (84, 158)])
    g.lathe([(84, 22), (84, DR - 9), (88, DR - 2), (92, DR), (150, DR), (154, DR - 2), (158, DR - 9), (158, 22)], 'accent', (DX, DZ), 38, cuts=cb, sharp=24)
    for y in (104, 138): g.lathe([(y - 5, DR + 2.6), (y + 5, DR + 2.6)], 'metal', (DX, DZ), 38)
    for y, s in ((84, -1), (158, 1)):
        g.lathe([(y - s, 20), (y + s * 5, 20), (y + s * 7, 17), (y + s * 7, 9), (y + s * 3, 8)], 'metal2', (DX, DZ), 22, sharp=28)
        for a in range(8): g.screw((DX + 59 * cos(a * pi / 4), y, DZ + 59 * sin(a * pi / 4)), 3, s, 'steel', 'Y', 8)
    g.prism([(94, 20), (148, 20), (148, 44), (94, 44)], 2, 34, 'metal', 1.2)
    # spinning cluster, origin on its axis
    g.node = 'barrels'; g.origins['barrels'] = (0, 150, AZ); BR = 21.5
    for i in range(6):
        a = i * pi / 3; x, z = BR * cos(a), AZ + BR * sin(a)
        g.lathe([(146, 7.8), (600, 7), (602, 8.4), (640, 8.4), (641.5, 7.4), (641.5, 4.6), (626, 4.4)], 'metal2', (x, z), 12, sharp=34); g.cyl((x, 627, z), 4.5, 1, 'Y', 'dark', 8)
    g.lathe([(146, 9), (600, 9)], 'metal', (0, AZ), 12)
    for y, l in ((166, 14), (306, 10), (452, 10), (596, 14)):
        g.lathe([(y - l / 2, 29.4), (y - l / 2 + 1.4, 31.6), (y + l / 2 - 1.4, 31.6), (y + l / 2, 29.4)], 'steel' if l > 10 else 'metal', (0, AZ), 26, sharp=28)
        for i in range(6): a = i * pi / 3 + pi / 6; g.cyl((25 * cos(a), y, AZ + 25 * sin(a)), 2.6, l + 2.4, 'Y', 'steel', 6)
    g.empty('muzzle', (0, 642, AZ))
    # charging slide on the left, port cover on the right
    g.node = 'bolt'
    g.box((32, 102, 98), (10, 50, 26), 'steel', .8); g.box((-41, 74, 104), (8, 24, 10), 'metal2', 1); g.lathe([(-62, 5.4), (-60.6, 7.4), (-46, 7.4), (-44, 5.4)], 'metal2', (74, 104), 12, 'X', sharp=40)
    g.node = 'body'
    return [(T('rotary'), -1, -94, 55.5, 46, 11.5, (.55, .55, .53)), (T('rotary'), 1, -82, 55.5, 46, 11.5, (.55, .55, .53)), (T('num'), -1, 42, 53.5, 20, 17, (.04, .035, .02)), (T('num'), 1, 42, 53.5, 20, 17, (.04, .035, .02))]
