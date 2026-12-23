"""Fourth set, heavy: minigun and pump. Executed inside weapons.py after weapons3.py."""


# =====================================================================  MINIGUN
def minigun():
    wlib.PAL['accent'].update(col=(.088, .100, .052), col2=(.118, .130, .070), rough=.60, wear=.9, wear_col=(.05, .05, .048), dirt=.9)
    AZ, BR = 128, 31
    g.grip(top=46, mat='poly')
    g.guard(22, 80, 44, 11, 'metal', w=15, slope=8)
    g.trigger(47, 44, 25)
    # cradle under the housing
    g.prism([(-150, 86), (-154, 60), (-132, 43), (86, 43), (92, 40), (196, 40), (204, 48), (204, 90)], -31, 31, 'metal', 0, cham=5)
    for s in (1, -1):
        g.prism(fillet([(-136, 52), (4, 49), (16, 58), (6, 74), (-136, 76)], 5, 2), s * 30, s * 32.6, 'metal2', .8)
        g.prism(fillet([(24, 50), (80, 50), (80, 74), (24, 74)], 4, 2), s * 30, s * 32.4, 'accent', .8)
    [g.screw((s * 32.4, y, z), 3.4, s, n=8) for y, z in ((-124, 64), (-2, 60), (31, 62), (73, 62), (188, 52)) for s in (1, -1)]; selector(-26, 62, 32)
    # gear housing with cooling slots, stepped front bearing
    def hc():
        for i in range(10): g.rot(g.slot_cut((56, -72, AZ), 62, 9, 12, 'X'), 'Y', i * 36 + 18, (0, 0, AZ))
        g.prism(fillet([(66, 104), (136, 104), (136, 142), (66, 142)], 6, 2), 44, 90, 'dark', 0)
        g.prism(fillet([(62, 108), (140, 108), (140, 140), (62, 140)], 6, 2), -90, -44, 'dark', 0)
    g.lathe([(-140, 36), (-138, 48), (-128, 54), (-20, 54), (-17, 57.5), (148, 57.5), (151, 62), (186, 62), (190, 57), (200, 57), (202, 50)], 'metal', (0, AZ), 32, cuts=g.cutter(hc), sharp=28)
    for y, r in ((-122, 56.5), (-24, 59), (146, 60)): g.lathe([(y - 4, r), (y + 4, r)], 'metal2', (0, AZ), 32, sharp=28)
    for i in range(8):
        a = 2 * pi * (i + .5) / 8; g.cyl((56 * cos(a), 201.5, AZ + 56 * sin(a)), 2.8, 4, 'Y', 'steel', 6)
    g.lathe([(16, 58.3), (46, 58.3)], 'accent', (0, AZ), 32)
    # port frames
    for s, y0, y1, z0, z1 in ((1, 60, 142, 98, 148), (-1, 56, 146, 102, 146)):
        g.prism(fillet([(y0, z0), (y1, z0), (y1, z1), (y0, z1)], 6, 2), s * 44, s * 63, 'metal2', .9, cuts=g.cutter(lambda: g.prism(fillet([(y0 + 7, z0 + 7), (y1 - 7, z0 + 7), (y1 - 7, z1 - 7), (y0 + 7, z1 - 7)], 5, 2), s * 20, s * 90, 'dark', 0)))
    g.prism([(66, 97), (136, 97), (130, 88), (72, 88)], 50, 74, 'metal', 1)
    g.empty('eject', (64, 101, 120))
    # electric motor behind, finned
    g.lathe([(-136, 30), (-262, 30), (-268, 25)], 'metal', (0, AZ - 4), 16, sharp=28)
    for i in range(9): y = -152 - i * 11; g.lathe([(y - 2.6, 42), (y + 2.6, 42)], 'metal2', (0, AZ - 4), 22, sharp=28)
    g.lathe([(-250, 38), (-262, 38), (-272, 31), (-274, 18)], 'accent', (0, AZ - 4), 22, sharp=28)
    for i in range(4): a = i * pi / 2 + pi / 4; g.screw((28 * cos(a), -269.5, AZ - 4 + 28 * sin(a)), 3, -1, 'steel', 'Y', 8)
    g.box((0, -200, AZ + 40), (34, 62, 16), 'metal', 1.2); g.box((0, -200, AZ + 49), (26, 46, 4), 'stipple', 0)
    cab = [(-20, -176, AZ + 42), (-44, -158, AZ + 46), (-60, -128, AZ + 34), (-66, -96, AZ + 14), (-60, -70, AZ - 14), (-44, -56, AZ - 46)]
    cs = [Vector(p) for p in cab]
    for a, b in zip(cs, cs[1:]): g.rod(a, b, 5.4, 'rubber', 8)
    for p in cs[1:-1]: g.lathe([(-3, 6.8), (3, 6.8)], 'metal2', n=8, axis='Z', o=Matrix.Translation(p) @ (cs[-1] - cs[0]).to_track_quat('Z', 'Y').to_matrix().to_4x4())
    # support bar for the free hand, outrigger ring that steadies the barrels
    g.lathe([(196, 15), (376, 15)], 'metal', (0, 26), 18)
    g.lathe([(218, 15), (220, 18), (352, 18), (354, 15)], 'rubber', (0, 26), 20, sharp=28)
    for i in range(7): y = 234 + i * 17; g.lathe([(y - 4.4, 19.2), (y + 4.4, 19.2)], 'rubber', (0, 26), 14, sharp=28)
    g.prism([(188, 60), (188, 14), (194, 8), (212, 8), (214, 14), (214, 42), (206, 60)], -18, 18, 'metal', 0, cham=4)
    g.prism([(362, 78), (362, 12), (367, 7), (380, 7), (384, 12), (388, 78)], -14, 14, 'metal', 0, cham=3)
    [g.screw((s * x, y, 26), 3.4, s, n=8) for x, y in ((18, 203), (14, 374)) for s in (1, -1)]
    g.lathe([(362, 48), (362, 53.5), (365, 55), (385, 55), (388, 53.5), (388, 48)], 'metal', (0, AZ), 28, closed=True, sharp=28)
    for i in range(6): a = i * pi / 3 + pi / 6; g.box((55 * cos(a), 375, AZ + 55 * sin(a)), (8, 14, 8), 'steel', 0, rot=Matrix.Rotation(-a, 3, 'Y'))
    def sc():
        g.cyl((0, 282, AZ), 49, 200, 'Y', 'metal', 28); g.box((0, 282, AZ + 32), (140, 200, 90), 'metal', 0)
        for i in range(4):
            for a in (-36, 36): g.rot(g.slot_cut((0, 226 + i * 37, AZ - 50), 24, 8, 14, 'Z'), 'Y', a, (0, 0, AZ))
    g.lathe([(198, 51.5), (364, 51.5)], 'metal', (0, AZ), 28, cuts=g.cutter(sc), sharp=28)
    g.empty('hand_l', (0, 286, 7))
    # carry handle, leaning right so the sight picture stays open
    for y in (40, 150): g.rod((22, y, 176), (50, y, 212), 6.5, 'metal', 10); g.box((26, y, 181), (20, 18, 12), 'metal', 0, rot=Matrix.Rotation(radians(38), 3, 'Y'))
    g.lathe([(24, 7), (26, 10), (164, 10), (166, 7)], 'rubber', (51, 214), 14, sharp=40)
    for i in range(6): y = 40 + i * 22; g.lathe([(y - 5, 11), (y + 5, 11)], 'rubber', (51, 214), 10, sharp=40)
    # ring-and-bead sight on a post
    ZS = 226
    g.box((0, 0, 187), (22, 30, 10), 'metal', 1); g.prism([(-7, 190), (7, 190), (4, ZS - 23), (-4, ZS - 23)], -4, 4, 'metal', .8)
    g.lathe([(-3, 24.6), (3, 24.6), (3, 21.6), (-3, 21.6)], 'metal2', (0, ZS), 24, closed=True)
    g.lathe([(-2, 9.2), (2, 9.2), (2, 7.4), (-2, 7.4)], 'metal2', (0, ZS), 16, closed=True)
    for i in range(4): g.rot(g.box((15.2, 0, ZS), (13.6, 2.2, 1.6), 'metal2', 0), 'Y', i * 90 + 45, (0, 0, ZS))
    g.box((0, 172, 192), (16, 22, 8), 'metal', 1); g.prism([(166, 194), (180, 194), (175, ZS - 2), (171, ZS - 2)], -1.8, 1.8, 'metal2', 0); g.cyl((0, 173, ZS), 2.4, 4, 'Y', 'glow', 12)
    g.empty('sight', (0, 0, ZS))
    # ammunition box
    g.node = 'mag'
    y0, y1, z0, z1, hw = 94, 204, -112, 30, 52
    g.prism([(y0, z0 + 5), (y0 + 5, z0), (y1 - 5, z0), (y1, z0 + 5), (y1, z1), (y0, z1)], -hw, hw, 'accent', 1, cham=3)
    g.prism([(y0 - 4, z1 - 12), (y1 + 4, z1 - 12), (y1 + 4, z1 + 3), (y1, z1 + 7), (y0, z1 + 7), (y0 - 4, z1 + 3)], -hw - 4, hw + 4, 'accent', 1, cham=2)
    for s in (1, -1):
        for z in (-86, 4): g.prism([(y0 + 8, z - 4), (y1 - 8, z - 4), (y1 - 8, z + 4), (y0 + 8, z + 4)], s * (hw - 1), s * (hw + 2.4), 'accent', 0)
        for y in (y0 + 12, y1 - 12): g.prism([(y - 4, -84), (y + 4, -84), (y + 4, 2), (y - 4, 2)], s * (hw - 1), s * (hw + 2.2), 'accent', 0)
    g.box((0, y1 + 4, z1 - 10), (26, 6, 34), 'metal2', 1); g.box((0, y1 + 8, z1 - 22), (20, 5, 8), 'steel', 1)
    for x in (-34, 34): g.box((x, y0 - 4, z1 - 6), (14, 6, 18), 'metal2', 1)
    g.prism([(108, z1 + 4), (190, z1 + 4), (190, z1 + 16), (108, z1 + 16)], -30, 30, 'metal', 1)
    # linked belt from the box round the left side into the feed port
    P = spline([(-40, 24), (-62, 42), (-80, 66), (-85, 92), (-74, 114), (-52, 124)], 12)
    L = [0]
    for a, b in zip(P, P[1:]): L.append(L[-1] + (b - a).length)
    n = 8
    for i in range(n):
        d = L[-1] * (i + .5) / n; k = next(j for j in range(1, len(L)) if L[j] >= d); c = P[k - 1].lerp(P[k], (d - L[k - 1]) / max(1e-6, L[k] - L[k - 1])); t = (P[k] - P[k - 1]).normalized()
        g.lathe([(70, 6.4), (72, 6.6), (112, 6.4), (117, 4.4), (122, 4.2)], 'brass', (c.x, c.y), 10, sharp=35); g.lathe([(122, 4), (131, 2.6), (136, .8)], 'steel', (c.x, c.y), 8)
        rot = Matrix.Rotation(-math.atan2(t.y, t.x), 3, 'Y')
        for y in (82, 104): g.box((c.x, y, c.y), (15.5, 7, 14.6), 'metal', 0, rot=rot)
    # spinning cluster, origin on its axis
    g.node = 'barrels'; g.origins['barrels'] = (0, 200, AZ)
    lobe = lambda r, k, n=30: [((r + k * cos(6 * a)) * cos(a), AZ + (r + k * cos(6 * a)) * sin(a)) for a in [2 * pi * i / n for i in range(n)]]
    for i in range(6):
        a = i * pi / 3; x, z = BR * cos(a), AZ + BR * sin(a)
        g.lathe([(196, 11), (420, 10.4), (424, 9.2), (712, 8.6), (714, 11.4), (758, 11.4), (761, 10), (761, 5.8), (742, 5.6)], 'metal2', (x, z), 12, sharp=34); g.cyl((x, 743, z), 5.7, 1, 'Y', 'dark', 8)
        for y in (736,): g.lathe([(y - 5, 12.4), (y + 5, 12.4)], 'steel', (x, z), 12, sharp=34)
    g.lathe([(196, 13), (690, 13), (700, 8)], 'metal', (0, AZ), 14)
    for y, l, m in ((214, 16, 'steel'), (330, 10, 'metal'), (452, 10, 'metal'), (574, 10, 'metal'), (690, 18, 'steel')):
        g.xsec(lobe(40.5, 3.6), y - l / 2, y + l / 2, m, 0)
        for i in range(6): a = i * pi / 3 + pi / 6; g.cyl((27 * cos(a), y, AZ + 27 * sin(a)), 3.2, l + 3.4, 'Y', 'steel', 6)
    g.empty('muzzle', (0, 762, AZ))
    # charging handle on the right
    g.node = 'bolt'
    g.box((49, 101, 123), (12, 60, 32), 'steel', 0); g.box((66, 62, 158), (10, 26, 12), 'metal2', 1); g.lathe([(68, 5.6), (70, 7.8), (92, 7.8), (94, 5.6)], 'metal2', (62, 158), 12, 'X', sharp=40)
    g.node = 'body'
    w = (.55, .55, .53); y = (.40, .27, .03)
    return [(T('minigun'), -1, -128, 56, 58, 14.5, w), (T('minigun'), 1, -122, 56, 58, 14.5, w), (T('box100'), -1, 108, -46, 82, 15.4, w), (T('box100'), 1, 108, -46, 82, 15.4, w),
            (T('stripe'), -1, 104, -80, 90, 22, y), (T('stripe'), 1, 104, -80, 90, 22, y), (T('num'), -1, 38, 53, 22, 18.6, w), (T('num'), 1, 38, 53, 22, 18.6, w)]


# =====================================================================  PUMP
def pump():
    BZ, TZ, ZS = 94, 62, 128
    wlib.PAL['accent'].update(col=(.040, .043, .046), col2=(.054, .057, .060), rough=.60, metal=0, wear=.55, wear_col=(.15, .15, .15), scratch=.3, grain=.55, grain_scale=1900)
    g.grip(top=50, mat='accent')
    g.guard(22, 84, 46, 11, 'accent', w=15, t=4.2, slope=10)
    g.trigger(48, 45, 25)
    # rounded one-piece receiver
    def c():
        g.prism(fillet([(52, 84), (128, 84), (128, 106), (52, 106)], 5, 3), 8, 50, 'dark', 0)
        g.prism(fillet([(44, 36), (134, 36), (134, 52), (44, 52)], 2, 1), -11.5, 11.5, 'dark', 0)
    sec = fillet([(-15, 43), (15, 43), (20, 52), (20, 98), (11, 114), (-11, 114), (-20, 98), (-20, 52)], 7, 3)
    g.xsec(sec, -52, 158, 'metal', .9, cuts=g.cutter(c))
    g.xsec(fillet([(-16, 41), (16, 41), (21.6, 52), (21.6, 100), (12, 116), (-12, 116), (-21.6, 100), (-21.6, 52)], 7, 3), 150, 164, 'metal2', 1)
    for s in (1, -1):
        g.prism(fillet([(-46, 54), (26, 50), (40, 58), (34, 72), (-46, 78)], 5, 2), s * 19, s * 21.4, 'accent', .9)
        g.prism(ribbon([(-46, 84), (30, 79), (46, 66), (142, 66)], 2.2), s * 19, s * 20.9, 'metal2', 0)
    pins([(-34, 90), (142, 90)], 20.2, 3); pins([(-38, 62), (22, 59)], 21.6, 2.8)
    for s in (1, -1): g.cyl((s * 9, 19, 38), 4.6, 8, 'X', 'steel', 14, .8)      # cross-bolt safety behind the guard
    g.empty('eject', (22, 90, 95))
    # long barrel with ventilated rib, full-length tube
    g.lathe([(160, 16), (178, 15.4), (184, 13.2), (596, 12.4), (598, 11.4), (598, 9.4), (576, 9.2)], 'metal', (0, BZ), 24, sharp=28); g.cyl((0, 577, BZ), 9.3, 1, 'Y', 'dark', 16)
    g.lathe([(160, 14), (520, 14), (521, 15.6), (526, 16.4), (548, 16.4), (553, 14), (556, 8)], 'metal', (0, TZ), 24, sharp=28)
    for i in range(10): a = i * pi / 5; g.box((16 * cos(a), 538, TZ + 16 * sin(a)), (2.6, 16, 2.6), 'metal', 0, rot=Matrix.Rotation(-a, 3, 'Y'))
    g.xsec(rrect(9, 3.6, .8, 1, 0, 113.4), 160, 590, 'metal2', 0)
    for i in range(13): g.box((0, 176 + i * 33.5, 109), (5, 9, 7), 'metal2', 0)
    g.xsec(fillet([(-9, TZ - 18), (9, TZ - 18), (18, TZ - 8), (17, BZ + 6), (9, BZ + 15), (-9, BZ + 15), (-17, BZ + 6), (-18, TZ - 8)], 4, 2), 498, 514, 'metal2', 1); pins([(506, 78)], 17.6, 3)
    g.lathe([(-7, 6), (-7, 9), (7, 9), (7, 6)], 'steel', (506, TZ - 24), 14, 'X', closed=True, sharp=40)      # sling loop
    g.empty('muzzle', (0, 599, BZ))
    # stock in one sweep from the receiver to the butt
    st = [(-46, 37, 64, 79, 12), (-74, 36, 56, 83, 14), (-108, 36, 50, 83, 15), (-150, 38, 60, 76, 16), (-210, 41, 88, 61, 17), (-262, 43, 110, 49, 18), (-296, 44, 122, 42, 18)]
    g.loft([[(p[0], y, p[1]) for p in rrect(w, h, r, 4, 0, z)] for y, w, h, z, r in st][::-1], 'accent', 0, sharp=40)
    g.xsec(rrect(45, 124, 18, 4, 0, 42), -302, -295, 'metal2', .9)
    bt = [(-301, 45, 124, 42, 18), (-318, 45, 124, 42, 18), (-324, 38, 116, 42, 15)]
    g.loft([[(p[0], y, p[1]) for p in rrect(w, h, r, 4, 0, z)] for y, w, h, z, r in bt][::-1], 'rubber', 0, sharp=40)
    for i in range(8): g.box((0, -323, 0 + i * 12), (32, 5, 5), 'rubber', 0)
    for s in (1, -1):
        g.prism(fillet([(-276, 14), (-196, 38), (-184, 52), (-196, 60), (-276, 52)], 6, 3), s * 19.6, s * 22.8, 'stipple', .9)
        g.prism(ribbon([(-280, 76), (-190, 82), (-120, 90)], 3), s * 17.4, s * 22, 'accent', 0)
    g.lathe([(-6, 5.6), (-6, 8.6), (6, 8.6), (6, 5.6)], 'steel', (-250, -13), 14, 'X', closed=True, sharp=40)
    # notch and bead
    g.box((0, -14, 116), (22, 34, 6), 'metal2', .9)
    g.prism(fillet([(-22, 118), (-6, 118), (-8, ZS), (-16, ZS)], 1, 1), -8.5, 8.5, 'metal2', 0, cuts=g.cutter(lambda: g.box((0, -14, ZS), (9, 40, 13), 'dark', 0)))
    g.prism([(560, 114), (590, 114), (584, ZS - 1.6), (578, ZS - 1.6)], -1.8, 1.8, 'metal2', 0); g.cyl((0, 577, ZS - 2.4), 3, 3, 'Y', 'glow', 12)
    g.empty('sight', (0, -14, ZS))
    # shell on the lifter
    g.node = 'mag'
    g.lathe([(54, 10), (56, 10.6), (59, 10.6), (60, 9.8), (72, 9.8)], 'brass', (0, 50), 18, sharp=40); g.lathe([(72, 9.9), (116, 9.9), (120, 7.6), (120, 3)], 'shell', (0, 50), 18, sharp=40)
    # sliding fore-end with its two action bars
    g.node = 'pump'
    fe = [(222, 40, 44, 63, 13), (228, 46, 50, 62, 15), (262, 47, 51, 61.5, 15), (340, 47, 51, 61.5, 15), (384, 44, 47, 62, 14), (392, 38, 41, 63, 12)]
    def fc():
        g.cyl((0, 306, TZ), 14.4, 200, 'Y', 'dark', 24); g.cyl((0, 306, BZ), 16, 200, 'Y', 'dark', 24)
    g.loft([[(p[0], y, p[1]) for p in rrect(w, h, r, 4, 0, z)] for y, w, h, z, r in fe], 'accent', 0, sharp=40, cuts=g.cutter(fc))
    rib = fillet([(-14, 34.6), (14, 34.6), (25.4, 47), (25.4, 72), (21, 80), (-21, 80), (-25.4, 72), (-25.4, 47)], 6, 2)
    for i in range(10): g.xsec(rib, 236 + i * 14.5, 244 + i * 14.5, 'accent', 1, cuts=g.cutter(fc))
    for s in (1, -1): g.box((s * 16.6, 186, 66), (3, 84, 9), 'steel', 0)
    g.empty('hand_l', (0, 304, 35))
    # bolt behind the port
    g.node = 'bolt'
    g.xsec(rrect(30, 22, 6, 2, 0, 95), 53, 127, 'steel', .6); g.box((15.6, 112, 96), (1.8, 16, 12), 'metal2', 0)
    g.node = 'body'
    w = (.55, .55, .53)
    return [(T('pump'), -1, 48, 72, 50, 12.5, w), (T('pump'), 1, 62, 68, 50, 12.5, w), (T('num'), -1, -250, 60, 16, 13.6, (.40, .40, .39))]
