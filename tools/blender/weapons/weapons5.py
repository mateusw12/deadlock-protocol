"""Fifth set: antimat (heavy bolt sniper) and precision (wooden semi-automatic). Executed inside weapons.py."""


# =====================================================================  ANTI-MATERIEL
def antimat():
    wlib.PAL['accent'].update(col=(.070, .082, .048), col2=(.098, .112, .066), rough=.60, wear=.8, wear_col=(.30, .30, .29))
    BZ, ZS = 90, 163
    g.grip(top=46, mat='poly'); g.guard(22, 82, 44, 12, 'metal', w=14, slope=9); g.trigger(48, 44, 25)
    # deep slab-sided receiver
    low = [(-96, 74), (-98, 50), (-70, 42), (84, 42), (88, 30), (172, 30), (178, 38), (210, 54), (210, 74)]
    g.prism(low, -23, 23, 'accent', .9, cham=3)
    port = g.cutter(lambda: g.prism(fillet([(56, 80), (158, 80), (158, 106), (56, 106)], 4, 3), 8, 60, 'dark', 0))
    g.xsec(octo(54, 56, 12, 0, BZ, 4), -96, 214, 'metal', 1, cuts=port)
    for s in (1, -1):
        g.prism(fillet([(-82, 50), (24, 49), (40, 58), (40, 72), (-82, 72)], 4, 2), s * 22.4, s * 25.4, 'metal', .8)
        g.prism([(94, 36), (166, 36), (172, 60), (150, 70), (94, 70)], s * 22.4, s * 25.6, 'accent', .9)
        for i in range(4): g.prism(ribbon([(104 + i * 15, 42), (112 + i * 15, 64)], 3), s * 25, s * 27, 'accent', 0)
    pins([(-70, 62), (30, 64), (186, 62), (200, 91)], 25.6, 3.2); selector(-2, 60, 25)
    g.empty('eject', (27, 104, 94))
    g.rail(-88, 212, 117, 'metal', pitch=13.6, slot=6.6)
    # ventilated shroud
    def hc():
        for i in range(5):
            for s in (1, -1): g.prism(fillet([(236 + i * 46, 82), (262 + i * 46, 82), (272 + i * 46, 102), (246 + i * 46, 102)], 4, 2), s * 16, s * 60, 'dark', 0)
            g.slot_cut((0, 254 + i * 46, 118), 28, 10, 20, 'Z')
        g.cyl((0, 360, BZ), 20, 340, 'Y', 'dark', 16)
    g.xsec(octo(54, 58, 13, 0, BZ - 1, 13), 214, 476, 'accent', 1, cuts=g.cutter(hc)); g.xsec(octo(58, 61, 14, 0, BZ - 1, 14), 208, 226, 'metal', 1); g.xsec(octo(57, 60, 14, 0, BZ - 1, 14), 466, 480, 'metal', 1)
    # heavy fluted barrel and arrowhead brake
    fl = g.cutter(lambda: [g.rot(g.slot_cut((17.4, 640, BZ), 250, 5.4, 6, 'X'), 'Y', a * 60, (0, 0, BZ)) for a in range(6)])
    g.lathe([(476, 17.4), (505, 16.6), (850, 15.2)], 'metal2', (0, BZ), 24, cuts=fl, sharp=28)
    g.lathe([(838, 16), (840, 19), (858, 19), (860, 17)], 'steel', (0, BZ), 24, sharp=28)
    def mc():
        for s in (1, -1):
            for y in (884, 922): g.plan([(s * 13, y), (s * 13, y + 17), (s * 70, y - 5), (s * 70, y - 26)], BZ - 11, BZ + 11, 'dark', 0)
        g.cyl((0, 950, BZ), 8.5, 60, 'Y', 'dark', 16)
    g.plan([(-17, 858), (17, 858), (37, 868), (37, 882), (24, 902), (37, 908), (37, 922), (20, 948), (-20, 948), (-37, 922), (-37, 908), (-24, 902), (-37, 882), (-37, 868)], BZ - 18, BZ + 18, 'metal', 1.2, cuts=g.cutter(mc))
    g.empty('muzzle', (0, 949, BZ))
    # carry handle folded over the shroud, left side
    for y in (252, 392): g.box((-30, y, 100), (9, 16, 16), 'metal', 1.2)
    g.rod((-37, 246, 100), (-37, 398, 100), 5, 'steel', 12); g.lathe([(266, 7), (268, 9), (376, 9), (378, 7)], 'rubber', (-37, 100), 12, sharp=40)
    # bipod folded back under the shroud
    g.box((0, 458, 54), (42, 30, 18), 'metal', 1.6)
    for s in (1, -1):
        g.cyl((s * 25, 458, 51), 10, 11, 'X', 'metal2', 16, 1)
        g.rod((s * 25, 458, 49), (s * 23, 356, 45), 7, 'metal', 10); g.rod((s * 23, 356, 45), (s * 22, 314, 43), 5, 'steel', 8)
        g.cyl((s * 23, 360, 45), 9, 13, 'Y', 'metal2', 12, 1); g.prism([(298, 34), (318, 34), (322, 52), (298, 52)], s * 14, s * 30, 'rubber', 2)
    # twin-tube recoil stock
    g.box((0, -104, 80), (46, 20, 62), 'metal', 1.6)
    for z, r in ((98, 13), (62, 9.5)): g.lathe([(-98, r + 2.5), (-122, r + 2.5), (-124, r), (-280, r)], 'metal2', (0, z), 18, sharp=28)
    for i in range(8): g.lathe([(-130 - i * 8.6, 12.6), (-131.6 - i * 8.6, 15.4), (-134 - i * 8.6, 15.4), (-135.6 - i * 8.6, 12.6)], 'steel', (0, 98), 11)
    g.prism(fillet([(-206, 116), (-206, 48), (-256, 4), (-292, -8), (-298, -4), (-298, 116)], 6, 3), -17, 17, 'accent', 1.2, cham=4, cuts=g.cutter(lambda: g.prism(fillet([(-228, 50), (-276, 14), (-276, 50)], 6, 3), -50, 50, 'accent', 0)))
    g.xsec(fillet([(-17, 110), (17, 110), (20, 119), (12, 131), (-12, 131), (-20, 119)], 5, 3), -290, -138, 'poly', 1.6)
    for i in range(5): g.xsec([(-11, 130), (11, 130), (10, 132.6), (-10, 132.6)], -284 + i * 29, -262 + i * 29, 'stipple', 0)
    g.prism(fillet([(-297, 120), (-297, -14), (-318, -18), (-327, -8), (-327, 112), (-318, 122)], 6, 3), -23, 23, 'rubber', 2, cham=4)
    for i in range(8): g.box((0, -326, 2 + i * 14), (38, 4, 5.6), 'rubber', 0)
    # rear monopod
    g.lathe([(16, 9), (12, 9), (10, 6.5), (-34, 6.5), (-36, 11), (-44, 11), (-46, 9)], 'metal2', (0, -262), 12, 'Z', sharp=28)
    # five-round box, fat cartridges
    g.node = 'mag'; mag_box(97, 163, 40, -72, 37, 3, 'metal', 4, 'poly', 2)
    # bolt with a big ball handle
    g.node = 'bolt'
    g.lathe([(57, 19), (157, 19)], 'steel', (0, BZ), 24); g.box((18.5, 142, 95), (7, 24, 13), 'metal2', .8)
    g.rod((18, 68, BZ + 2), (52, 62, BZ - 14), 5.6, 'steel', 12, 4.8)
    g.lathe([(0, 4.4), (2, 8), (11, 12), (21, 11), (26, 5)], 'poly', n=18, axis='Z', o=Matrix.Translation((49, 62.5, BZ - 12.6)) @ Vector((34, -6, -16)).to_track_quat('Z', 'Y').to_matrix().to_4x4(), sharp=40)
    g.node = 'body'
    scope(-66, ZS, 26)
    # sunshade in front of the objective
    g.lathe([(276, 30.6), (278, 32), (340, 32), (342, 30.8), (342, 29), (276, 29)], 'metal', (0, ZS), 28, closed=True, sharp=28)
    g.empty('hand_l', (0, 238, 60))
    k = (.62, .60, .50)
    return [(T('antimat'), -1, -76, 80, 76, 19, (.60, .60, .56)), (T('antimat'), 1, -76, 80, 76, 19, (.60, .60, .56)), (T('num'), -1, 150, 80, 24, 20, k)]


# =====================================================================  WOODEN SEMI-AUTOMATIC
def precision():
    wlib.PAL['wood'].update(col=(.085, .030, .012), col2=(.270, .110, .040), wear_col=(.42, .26, .14))
    wlib.PAL['checker'].update(col=(.10, .038, .015), col2=(.19, .078, .031))
    wlib.PAL['metal'].update(col=(.062, .064, .070), col2=(.090, .093, .102), rough=.40)
    BZ, ZS = 86, 152
    g.grip(top=50, mat='wood', side='checker', w=33); g.guard(22, 80, 46, 13, 'metal', w=11, slope=6, t=3); g.trigger(48, 46, 25, w=6)
    # milled receiver with stamped top cover
    rec = [(-66, 76), (-66, 58), (-54, 45), (136, 45), (142, 54), (142, 76)]
    g.prism(rec, -17, 17, 'metal', .9, cham=1.6)
    port = g.cutter(lambda: g.prism(fillet([(30, 80), (100, 80), (100, 98), (30, 98)], 3, 2), 9, 40, 'dark', 0))
    g.xsec(fillet([(-17, 72), (17, 72), (17, 92, 5), (12, 107, 8), (-12, 107, 8), (-17, 92, 5)], 5, 4), -66, 142, 'metal', .9, cuts=port)
    for i in range(4): g.xsec(fillet([(-16, 88), (16, 88), (13, 108.6, 8), (-13, 108.6, 8)], 4, 3), -52 + i * 18, -45 + i * 18, 'metal', 0)
    for s in (1, -1):
        g.prism(fillet([(84, 50), (132, 50), (132, 68), (84, 68)], 4, 2), s * 16.4, s * 18.2, 'metal', .8)
    pins([(-54, 60), (22, 58), (70, 58), (134, 78)], 17.2, 2.8)
    # long safety lever on the right
    g.cyl((18.6, -20, 72), 6, 4, 'X', 'metal2', 16, .8); g.prism([(-22, 67), (56, 60), (64, 63), (64, 68), (52, 69), (-22, 77)], 17, 19.6, 'metal2', .8); g.prism([(54, 60), (64, 62), (64, 69), (54, 69)], 19, 24, 'metal2', 1)
    g.empty('eject', (20, 64, 92))
    # two-piece slotted wooden handguard
    def hc():
        for i in range(6):
            for s in (1, -1): g.prism(fillet([(182 + i * 33, 84), (204 + i * 33, 84), (204 + i * 33, 92), (182 + i * 33, 92)], 3.9, 3), s * 12, s * 40, 'dark', 0)
        g.cyl((0, 280, 86), 12.5, 340, 'Y', 'dark', 20)
    fh = [(150, 40, 48, 82, 15), (166, 45, 54, 82, 17), (290, 44, 52, 83, 17), (384, 37, 44, 85, 14)]
    g.loft([[(p[0], y, p[1]) for p in rrect(w, h, r, 4, 0, z)] for y, w, h, z, r in fh], 'wood', 0, sharp=40, cuts=g.cutter(hc))
    g.xsec(rrect(43, 51, 15, 4, 0, 82), 140, 153, 'metal', 1); g.xsec(rrect(39, 46, 14, 4, 0, 85), 382, 396, 'metal', 1)
    pins([(389, 84)], 19.4, 2.6)
    # barrel, gas tube, block with regulator, bayonet-less front sight tower
    g.lathe([(142, 11), (420, 9.6), (690, 8.4)], 'metal2', (0, BZ), 20, sharp=28); g.lathe([(394, 6.6), (452, 6.6)], 'metal2', (0, 106), 14)
    g.xsec(fillet([(-10, 74), (10, 74), (12, 86), (10, 114), (-10, 114), (-12, 86)], 3, 2), 446, 482, 'metal', .9); g.lathe([(482, 5.4), (492, 5.4), (493, 7), (499, 7), (500, 6)], 'steel', (0, 106), 14, sharp=28)
    g.lathe([(604, 12), (606, 13), (640, 13), (642, 12)], 'metal', (0, BZ), 20, sharp=28)
    g.prism([(608, 94), (638, 94), (632, 122), (616, 122)], -5, 5, 'metal', 1); g.cyl((0, 624, 124), 1.6, 10, 'Z', 'steel', 8)
    g.lathe([(616, 9.4), (632, 9.4), (632, 7.6), (616, 7.6)], 'metal', (0, 127), 18, closed=True)
    # long slotted flash hider
    mc = g.cutter(lambda: [g.rot(g.slot_cut((12, 728, BZ), 50, 4.6, 10, 'X'), 'Y', a * 72 + 18, (0, 0, BZ)) for a in range(5)] + [g.cyl((0, 764, BZ), 6.4, 26, 'Y', 'dark', 16)])
    g.lathe([(684, 10), (686, 12.4), (694, 12.4), (697, 10.8), (758, 10.8), (770, 13.2), (772, 12)], 'steel', (0, BZ), 24, cuts=mc, sharp=28)
    g.empty('muzzle', (0, 773, BZ))
    # skeleton stock cut from one plank
    st = [(-60, 92), (-60, 48), (-92, 34), (-128, -14), (-262, -38), (-268, 84), (-110, 92)]
    hole = g.cutter(lambda: g.prism(fillet([(-104, 62), (-140, 10), (-240, -10), (-240, 46), (-150, 62)], 13, 4), -50, 50, 'wood', 0))
    g.prism(st, -15, 15, 'wood', 1.4, cham=4, cuts=hole)
    g.prism([(-58, 96), (-58, 46), (-68, 48), (-68, 94)], -16.4, 16.4, 'metal', .9)
    # leather-look cheek rest strapped to the comb
    g.xsec(fillet([(-15, 82), (15, 82), (17, 94), (11, 108), (-11, 108), (-17, 94)], 5, 4), -238, -128, 'rubber', 1.6)
    for y in (-216, -150): g.xsec(fillet([(-16.2, 58), (16.2, 58), (18.4, 94), (12, 109.4), (-12, 109.4), (-18.4, 94)], 4, 3), y - 5, y + 5, 'poly', .8); g.box((-18.6, y, 78), (3, 13, 9), 'steel', .8)
    g.prism(fillet([(-262, 88), (-257, -40), (-278, -44), (-284, -36), (-289, 78), (-282, 88)], 4, 2), -17, 17, 'rubber', 1.6, cham=3)
    for i in range(9): g.box((0, -286.5 + i * -.35, -28 + i * 12), (28, 4, 4.4), 'rubber', 0)
    # curved ten-round magazine with pressed ribs
    g.node = 'mag'; mag_box(78, 128, 46, -46, 27, 11, 'metal', 4, 'metal', 5)
    g.node = 'bolt'
    g.xsec(rrect(24, 17, 4, 2, 2, 89), 31, 104, 'steel', .5); g.rod((14, 92, 90), (36, 92, 92), 4.2, 'steel', 10, 3.6); g.cyl((37, 92, 92), 5.4, 6, 'X', 'steel', 14, 1.2)
    g.node = 'body'
    # compact scope on a side bracket, rubber eyecup
    y0 = -58
    out = [(y0, 23), (y0 + 34, 20.4), (y0 + 36, 19), (y0 + 60, 17), (y0 + 150, 17), (y0 + 176, 23), (y0 + 226, 23), (y0 + 228, 24.4), (y0 + 236, 24.4), (y0 + 237, 23.4)]
    g.lathe(out + [(y0 + 237, 21.6), (y0 + 178, 20.6), (y0 + 150, 15.4), (y0 + 60, 15.4), (y0 + 36, 17), (y0, 20.6)], 'metal', (0, ZS), 32, closed=True, sharp=28)
    for i in range(6): a = y0 - 2 + i * 6; r = 24.4 - i * .5; g.lathe([(a, r), (a + 3.6, r - .3), (a + 3.6, r - 3), (a, r - 3)], 'rubber', (0, ZS), 32, closed=True)
    yt = y0 + 104
    g.lathe([(yt - 20, 18), (yt - 18, 20), (yt + 18, 20), (yt + 20, 18), (yt + 20, 16), (yt - 20, 16)], 'metal', (0, ZS), 28, closed=True, sharp=28)
    for ax, s in (('Z', 1), ('X', 1)):
        o = ZS if ax == 'Z' else 0; cc = (0, yt) if ax == 'Z' else (yt, ZS)
        g.lathe([(o + s * 18, 12), (o + s * 25, 12), (o + s * 25, 14.4), (o + s * 35, 14.4), (o + s * 36.6, 13)], 'metal2', cc, 22, ax, sharp=28)
        for k in range(11):
            a = 2 * pi * k / 11; q = (13.9 * cos(a), 13.9 * sin(a)); p = (q[0], yt + q[1], o + 30) if ax == 'Z' else (o + 30, yt + q[0], ZS + q[1]); g.cyl(p, 1.4, 8, ax, 'metal2', 5)
    g.cyl((-22, yt, ZS), 8.6, 14, 'X', 'metal2', 18, 1)                                 # battery cap of the lit reticle
    g.prism([(yt - 34, 60), (yt + 40, 60), (yt + 40, 78), (yt + 24, 96), (yt + 24, 134), (yt - 22, 134), (yt - 22, 96), (yt - 34, 78)], -23.4, -17, 'metal', 1, cuts=g.cutter(lambda: g.prism(fillet([(yt - 10, 98), (yt + 12, 98), (yt + 12, 122), (yt - 10, 122)], 4, 3), -40, 0, 'metal', 0)))
    g.xsec([(-23.4, 124), (-17, 118), (10, 128), (12, 137), (-14, 138), (-23.4, 134)], yt - 22, yt + 24, 'metal', .9)
    g.cyl((-25.4, yt + 26, 69), 6, 6, 'X', 'steel', 14, 1); g.prism([(yt - 16, 66), (yt + 26, 64), (yt + 26, 74), (yt - 16, 71)], -27, -23, 'metal2', .8)
    g.node = 'lens'; g.lathe([(y0 + 38, 17), (y0 + 39, 17)], 'glass', (0, ZS), 24); g.lathe([(y0 + 228, 21.8), (y0 + 229, 21.8)], 'glass', (0, ZS), 24); g.node = 'body'
    g.empty('sight', (0, y0, ZS)); g.empty('hand_l', (0, 236, 56))
    return [(T('precision'), 1, 86, 52.5, 44, 11, (.5, .5, .48)), (T('num'), -1, -256, 48, 16, 13.6, (.75, .72, .64))]
