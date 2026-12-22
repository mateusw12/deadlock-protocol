"""Second set: revolver, lmg, bullpup, dmr, drum. Executed inside weapons.py (shares g, T, pins, mag_box, ...)."""


# =====================================================================  REVOLVER
def revolver():
    wlib.PAL['accent'].update(col=(.095, .042, .024), col2=(.135, .062, .034), rough=.50, wear=.45, wear_col=(.26, .14, .08))
    CZ, BZ, R = 64, 77, 21.5     # cylinder axis, bore, cylinder radius
    g.grip(top=40, bot=-56, mat='accent', side='stipple', w=31, d=49, flare=4)
    g.guard(20, 79, 38, 12, 'metal', w=12, slope=9)
    g.trigger(47, 38, 21, w=7)
    k = math.tan(radians(15))
    for s in (1, -1): g.screw((s * 15.7, 2, 29), 2.8, s, 'steel')
    # frame with the cylinder window and a slot for the hammer
    fr = [(-50, 42), (-46, 37), (-30, 34), (72, 34), (80, 40), (80, 95), (74, 97), (-8, 97), (-22, 92), (-34, 74), (-44, 54)]
    def c():
        g.prism(fillet([(16, 43), (65, 43), (65, 86.8), (16, 86.8)], 2.5, 2), -40, 40, 'dark', 0)
        g.box((0, -34, 88), (9.4, 40, 44), 'dark', 0)
    g.prism(fr, -13, 13, 'metal', .9, cham=3.6, cuts=g.cutter(c))
    # recoil shield
    g.lathe([(4, 17), (8, 20.5), (15.2, 20.5), (15.2, 19)], 'metal', (0, CZ), 24, sharp=28)
    for s in (1, -1):
        g.prism(fillet([(-30, 42), (10, 40), (12, 58), (-24, 60)], 5, 3), s * 12, s * 14.6, 'metal2', .8)
        g.prism(ribbon([(-18, 47), (-8, 55)], 3), s * 14, s * 15.4, 'metal', 0)
    g.box((-15.6, 1, 66), (4, 12, 9), 'metal2', 1); [g.box((-17.8, -3 + i * 4, 66), (1.4, 1.8, 8), 'metal2', 0) for i in range(3)]
    pins([(24, 38.6), (70, 39)], 13.2, 2)
    for s in (1, -1):
        g.prism(fillet([(-26, 66), (0, 66), (0, 88), (-14, 88)], 3, 2), s * 12.4, s * 13.9, 'metal2', 0)
        for i in range(3): g.prism(ribbon([(-14 + i * 5, 70), (-9 + i * 5, 84)], 2), s * 13, s * 14.7, 'metal2', 0)
    # crane and front lug
    g.cyl((0, 68, CZ - 13), 6, 10, 'Y', 'steel', 14)
    # heavy vented barrel shroud
    sh = [(78, 46), (84, 42), (140, 46), (166, 56), (168, 62), (168, 92), (164, 96), (78, 96)]
    def c2():
        for i in range(4): g.prism(ribbon([(97 + i * 15, 86), (102 + i * 15, 93.5)], 7), -40, 40, 'dark', 0)
        g.cyl((0, 170, BZ), 7.6, 12, 'Y', 'dark', 18)
        g.prism(fillet([(90, 50), (134, 53), (148, 59), (90, 59)], 2, 1), 7.4, 30, 'dark', 0); g.prism(fillet([(90, 50), (134, 53), (148, 59), (90, 59)], 2, 1), -30, -7.4, 'dark', 0)
    g.prism(sh, -11.5, 11.5, 'metal', .9, cham=3.4, cuts=g.cutter(c2))
    g.lathe([(150, 10.4), (171, 10.4), (173, 9), (173, 5.6), (160, 5.4)], 'steel', (0, BZ), 20, sharp=28)
    g.cyl((0, 160.5, BZ), 5.6, 1, 'Y', 'dark', 12)
    g.lathe([(70, 3), (138, 3), (139, 2)], 'steel', (0, CZ - 13), 10)
    # sights: adjustable notch and a glowing blade
    zs = 106
    g.box((0, 2, 99), (15, 24, 6), 'metal2', .9)
    g.prism([(-10, 98), (-10, zs), (-6, zs), (4, 100), (4, 98)], -10, 10, 'metal2', .5, cuts=g.cutter(lambda: g.box((0, -8, zs + .5), (4.2, 26, 7), 'dark', 0)))
    g.screw((0, 9, 102), 2, 1, 'steel', 'Z')
    g.prism([(136, 95), (150, zs), (156, zs), (160, 95)], -1.8, 1.8, 'metal2', 0)
    for s in (1, -1): g.cyl((s * 6, -10.1, zs - 3.6), 1.3, .8, 'Y', 'glow', 10)
    g.cyl((0, 149, zs - 2.8), 1.35, 3, 'Y', 'glow', 10)
    g.empty('sight', (0, -10, zs + .3)); g.empty('muzzle', (0, 174, BZ)); g.empty('eject', (22, 40, CZ)); g.empty('hand_l', (0, 0, 0))
    # cylinder: separate node whose origin is on its own axis
    g.node = 'mag'; g.origins['mag'] = (0, 40, CZ)
    def cc():
        for i in range(6):
            a = i * pi / 3 + pi / 2; b = a + pi / 6
            g.cyl((13 * cos(a), 58, CZ + 13 * sin(a)), 5.4, 30, 'Y', 'dark', 12)
            g.cyl((24.6 * cos(b), 53, CZ + 24.6 * sin(b)), 5.6, 34, 'Y', 'metal2', 12)
            g.box((20.9 * cos(a + .22), 24, CZ + 20.9 * sin(a + .22)), (4, 5, 3), 'dark', 0, rot=Matrix.Rotation(-a - .22 + pi / 2, 3, 'Y'))
    g.lathe([(18, 18), (18, R - .8), (19, R), (62, R), (63.4, R - 1.4), (63.4, 8)], 'metal2', (0, CZ), 36, cuts=g.cutter(cc), sharp=32)
    for i in range(6):
        a = i * pi / 3 + pi / 2
        g.lathe([(16.4, 6.2), (18.4, 6.2)], 'brass', (13 * cos(a), CZ + 13 * sin(a)), 14); g.cyl((13 * cos(a), 16.3, CZ + 13 * sin(a)), 2, .6, 'Y', 'steel', 8)
        g.lathe([(50, 5), (54, 3.6), (55.5, 1.6)], 'brass', (13 * cos(a), CZ + 13 * sin(a)), 10)
    g.cyl((0, 17, CZ), 6, 2, 'Y', 'steel', 12)
    # hammer
    g.node = 'bolt'
    g.prism(fillet([(-20, 66), (-13, 70), (-13, 90), (-20, 95), (-32, 95.5), (-45, 101), (-49, 98), (-41, 91), (-31, 82), (-30, 66)], 1.6, 2), -3.8, 3.8, 'steel', .8)
    for i in range(4): g.box((0, -47 + i * 3, 99.6 - i * 1.1), (8.4, 1.3, 2), 'steel', 0, rot=Matrix.Rotation(radians(-22), 3, 'X'))
    g.node = 'body'
    return [(T('revolver'), -1, 88, 62, 52, 11.9, (.6, .6, .58)), (T('revolver'), 1, 88, 62, 52, 11.9, (.6, .6, .58))]


# =====================================================================  LMG
def lmg():
    wlib.PAL['accent'].update(col=(.075, .088, .055), col2=(.10, .115, .072))
    BZ, ZS = 88, 150
    g.grip(top=46, mat='poly')
    g.guard(22, 80, 44, 12, 'metal', w=14, slope=8)
    g.trigger(47, 44, 25)
    rec = [(-92, 104), (-96, 60), (-80, 44), (30, 41), (176, 41), (184, 48), (184, 100), (176, 106), (-84, 108)]
    def c():
        g.prism(fillet([(92, 58), (150, 58), (150, 78), (92, 78)], 3, 2), 14, 60, 'dark', 0)
        g.prism(fillet([(20, 66), (140, 66), (140, 74), (20, 74)], 3.8, 2), -60, -18, 'dark', 0)
        g.box((-30, 121, 93), (40, 62, 18), 'dark', 0)
    g.prism(rec, -24, 24, 'metal', .9, cham=3.5, cuts=g.cutter(c))
    for s in (1, -1):
        g.prism(fillet([(-82, 52), (8, 49), (14, 56), (14, 62), (-82, 64)], 4, 2), s * 23, s * 25.4, 'metal2', .8)
        for i in range(5): g.cyl((s * 24, -70 + i * 20, 84), 2.2, 2, 'X', 'steel', 8)
    pins([(-74, 58), (4, 56), (168, 50), (168, 96), (84, 50)], 25, 3)
    selector(-22, 57, 25)
    # feed cover: long ribbed lid
    g.prism([(-60, 104), (-66, 112), (-58, 122), (150, 122), (168, 112), (170, 104)], -21, 21, 'metal', 1, cham=5)
    for i in range(6): g.box((0, 62 + i * 15, 122), (26, 6, 3), 'metal', 0)
    for s in (1, -1): g.cyl((s * 17, 166, 106), 5, 12, 'X', 'metal2', 12, .8)
    g.box((0, -62, 113), (24, 10, 8), 'metal2', 1.4)
    g.box((-25, 121, 82.5), (16, 58, 4), 'metal2', .8)         # feed tray lip
    g.empty('eject', (26, 121, 68))
    # ventilated handguard
    def hc():
        for i in range(5):
            for s in (1, -1):
                g.slot_cut((s * 27, 210 + i * 32, 90), 22, 12, 12, 'X'); g.rot(g.slot_cut((s * 34, 210 + i * 32, 82), 22, 9, 16, 'X'), 'Y', -s * 45, (0, 0, 82))
        g.cyl((0, 280, BZ), 17, 260, 'Y', 'dark', 20)
    g.xsec(octo(52, 54, 13, 0, 78, 11), 182, 366, 'accent', 1, cuts=g.cutter(hc))
    g.xsec(octo(55, 57, 13.6, 0, 78, 11.6), 180, 192, 'metal', 1); g.xsec(octo(55, 57, 13.6, 0, 78, 11.6), 356, 368, 'metal', 1)
    # finned heavy barrel
    pr = [(184, 12), (372, 12)]
    for i in range(9): y = 378 + i * 11; pr += [(y, 11), (y, 16), (y + 5, 16), (y + 5, 11)]
    g.lathe(pr + [(486, 11), (600, 10.2)], 'metal2', (0, BZ), 20, sharp=28)
    g.lathe([(372, 7), (470, 7), (472, 5)], 'steel', (0, 62), 12)
    g.xsec(fillet([(-13, 52), (13, 52), (16, 62), (16, 96), (8, 106), (-8, 106), (-16, 96), (-16, 62)], 3, 2), 474, 500, 'metal', 1)
    pins([(487, 72)], 16.2, 3)
    mc = g.cutter(lambda: [g.rot(g.slot_cut((15, 628, BZ), 34, 5, 10, 'X'), 'Y', a * 60 + 30, (0, 0, BZ)) for a in range(6)] + [g.cyl((0, 654, BZ), 7, 24, 'Y', 'dark', 14)])
    g.lathe([(596, 12), (598, 13.6), (606, 13.6), (610, 12), (636, 15.4), (652, 17), (654, 15.6)], 'steel', (0, BZ), 24, cuts=mc, sharp=28)
    g.empty('muzzle', (0, 655, BZ))
    # carry handle folded over to the right
    for y in (208, 300): g.rod((8, y, 104), (33, y, 117), 4, 'metal2', 8)
    g.lathe([(196, 6), (198, 8.4), (310, 8.4), (312, 6)], 'rubber', (35, 118), 12, sharp=40)
    for i in range(7): g.lathe([(210 + i * 14, 9.2), (215 + i * 14, 9.2)], 'rubber', (35, 118), 12)
    # bipod folded back below the barrel
    g.box((0, 466, 50), (30, 24, 14), 'metal', 1.4)
    for s in (1, -1):
        g.cyl((s * 18, 466, 46), 8.5, 10, 'X', 'metal2', 14, 1)
        g.rod((s * 19, 466, 44), (s * 25, 378, 37), 5.4, 'metal', 10); g.rod((s * 25, 378, 37), (s * 27, 336, 34), 4, 'steel', 8)
        g.box((s * 27.4, 330, 34), (13, 20, 13), 'rubber', 2.4); g.cyl((s * 25, 380, 37), 7, 9, 'Y', 'metal2', 12)
    # stock
    st = [(-88, 100), (-92, 54), (-120, 50), (-160, 46), (-206, 8), (-292, -4), (-298, 0), (-298, 108), (-290, 114), (-170, 114), (-130, 102)]
    g.prism(st, -19, 19, 'poly', 1, cham=6, cuts=g.cutter(lambda: g.prism(fillet([(-186, 52), (-222, 24), (-262, 20), (-262, 58)], 7, 3), -50, 50, 'poly', 0)))
    for s in (1, -1):
        g.prism(fillet([(-172, 74), (-282, 74), (-282, 100), (-180, 100)], 5, 2), s * 18, s * 20.6, 'accent', .9)
        for i in range(5): g.box((s * 20.8, -268 + i * 8, 87), (1.6, 3, 16), 'accent', 0)
    g.plan(fillet([(-11, -284), (11, -284), (11, -184), (-11, -184)], 5, 2), 113, 116.4, 'stipple', 1)
    g.prism(fillet([(-297, -8), (-314, -8), (-318, 2), (-318, 106), (-312, 114), (-297, 114)], 4, 2), -20, 20, 'rubber', 1.6, cham=3)
    for i in range(9): g.box((0, -317, 6 + i * 11), (34, 4, 4.4), 'rubber', 0)
    # iron sights: winged aperture and hooded post
    g.box((0, -30, 125), (30, 26, 8), 'metal2', 1)
    for s in (1, -1): g.prism([(-42, 126), (-18, 126), (-24, ZS + 6), (-36, ZS + 6)], s * 14, s * 17, 'metal2', .8)
    g.lathe([(-34, 10.5), (-27, 10.5), (-27, 7.6), (-34, 7.6)], 'metal2', (0, ZS), 30, closed=True); g.box((0, -30.5, 133), (7, 6, 14), 'metal2', 0)
    for s in (1, -1): g.cyl((s * 19, -30, 136), 5.6, 5, 'X', 'steel', 12, .6)
    g.prism([(476, 104), (498, 104), (494, ZS - 18), (480, ZS - 18)], -6, 6, 'metal2', .8)
    g.lathe([(480, 15), (494, 15), (494, 12.4), (480, 12.4)], 'metal2', (0, ZS), 24, closed=True)
    g.box((0, 487, ZS - 8), (2.6, 4, 14.4), 'metal2', 0); g.cyl((0, 484.6, ZS - 3.4), 1.7, 1.4, 'Y', 'glow', 10)
    g.empty('sight', (0, -34, ZS)); g.empty('hand_l', (0, 262, 51))
    # ammunition box with the belt that climbs into the feed tray
    g.node = 'mag'
    bx = [(86, 38), (86, -62), (94, -72), (168, -72), (178, -62), (178, 38)]
    g.prism(bx, -40, 34, 'accent', 1.2, cham=4)
    g.prism([(83, 40), (83, 30), (181, 30), (181, 40)], -42, 36, 'poly', 1, cham=1.5)
    for x, s in ((-40, -1), (34, 1)):
        g.prism(fillet([(98, 20), (98, -50), (166, -50), (166, 20)], 6, 2), x - s * .6, x + s * 2.2, 'accent', .9)
        for i in range(4): g.prism(ribbon([(106 + i * 15, -40), (106 + i * 15, 10)], 5), x + s * 1.4, x + s * 3.8, 'accent', 0)
    g.box((-3, 181, 10), (24, 5, 34), 'metal2', 1); g.box((-3, 183, 22), (14, 5, 8), 'steel', .8)
    g.box((-3, 132, -73), (52, 60, 3), 'poly', 0)
    P = [(-35, 45), (-39.5, 55), (-40, 66), (-37.5, 77), (-31, 86.5), (-21, 90)]
    for x, z in P:
        g.lathe([(98, 5), (99.6, 5), (100, 4.6), (128, 4.6), (133, 2.6), (136, 2.6)], 'brass', (x, z), 10, sharp=40); g.lathe([(136, 2.5), (143, 1.6), (146, .5)], 'steel', (x, z), 8)
        g.lathe([(106, 5.3), (112, 5.3)], 'metal', (x, z), 8); g.lathe([(119, 5.3), (125, 5.3)], 'metal', (x, z), 8)
    g.node = 'bolt'
    g.xsec(rrect(30, 19, 4, 2, 4, 68), 93, 149, 'steel', .5)
    g.box((-24, 128, 70), (16, 10, 6), 'metal2', .8); g.lathe([(-46, 5), (-45, 7), (-34, 7), (-32, 5)], 'metal2', (128, 70), 12, 'X', sharp=40)
    g.node = 'body'
    return [(T('lmg'), -1, -86, 72, 60, 15, (.55, .55, .53)), (T('lmg'), 1, -86, 72, 60, 15, (.55, .55, .53)),
            (T('box'), -1, 104, 21.5, 40, 7.5, (.5, .5, .42)), (T('box'), 1, 104, 21.5, 40, 7.5, (.5, .5, .42)), (T('stripe'), 1, 30, 94, 34, 8.5, (.62, .42, .05))]


# =====================================================================  BULLPUP
def bullpup():
    wlib.PAL['accent'].update(col=(.165, .170, .165), col2=(.21, .215, .205), rough=.55, wear=.7, wear_col=(.07, .07, .072), dirt=.8)
    BZ, ZC = 84, 150
    g.grip(top=46, mat='poly')
    g.trigger(47, 44, 25)
    # single shell: butt, body and fore-end in one line
    shell = [(-318, 104), (-322, 30), (-312, 22), (-276, 24), (-246, 42), (-164, 42), (-120, 48), (-60, 42), (76, 42), (96, 45), (196, 48), (212, 62), (206, 92), (150, 112), (-150, 112), (-190, 116), (-306, 116)]
    def c():
        g.prism(fillet([(-236, 74), (-176, 74), (-176, 94), (-236, 94)], 3, 2), 14, 60, 'dark', 0)
        g.prism(fillet([(-228, 30), (-182, 30), (-182, 60), (-228, 60)], 1, 1), -14, 14, 'dark', 0)
        for i in range(4):
            for s in (1, -1): g.prism(ribbon([(118 + i * 21, 68), (127 + i * 21, 90)], 9), s * 17, s * 50, 'dark', 0)
        g.prism(fillet([(30, 97), (120, 97), (120, 104), (30, 104)], 3.4, 2), -50, -12, 'dark', 0)
    g.prism(shell, -23, 23, 'accent', 1, cham=6.5, cuts=g.cutter(c))
    # dark inlays that break up the shell
    for s in (1, -1):
        g.prism(fillet([(-150, 58), (-20, 52), (66, 52), (90, 66), (74, 74), (-150, 74)], 5, 2), s * 22, s * 24.8, 'poly', .9)
        g.prism(fillet([(-308, 36), (-280, 36), (-252, 54), (-252, 66), (-308, 66)], 5, 2), s * 22, s * 24.4, 'poly', .9)
        for i in range(4): g.prism(ribbon([(-300 + i * 11, 42), (-292 + i * 11, 60)], 4), s * 24, s * 25.6, 'poly', 0)
        g.prism(ribbon([(-160, 100), (-172, 92), (-172, 54)], 2.4), s * 22.4, s * 23.7, 'accent', 0)
        g.prism([(82, 78), (104, 78), (112, 94), (90, 94)], s * 22, s * 24.2, 'paint', .8)
    g.prism(fillet([(8, 79), (50, 79), (50, 90), (8, 90)], 3, 2), 22, 24, 'metal2', .8)
    pins([(-140, 66), (72, 63), (-14, 62), (-262, 60)], 25, 2.8); selector(8, 62, 24.4)
    g.prism(fillet([(-240, 70), (-172, 70), (-172, 98), (-240, 98)], 4, 2), 22, 25, 'metal', .8, cuts=g.cutter(lambda: g.prism(fillet([(-236, 74), (-176, 74), (-176, 94), (-236, 94)], 3, 2), 10, 60, 'dark', 0)))
    g.empty('eject', (26, -206, 84))
    # large hand guard sweeping into the fore-end
    g.guard(20, 92, 46, 11, 'accent', w=15, t=4.5, slope=16)
    # butt
    g.prism(fillet([(-318, 18), (-332, 18), (-337, 28), (-337, 108), (-331, 116), (-318, 116)], 4, 2), -21, 21, 'rubber', 1.6, cham=3)
    for i in range(8): g.box((0, -336, 30 + i * 10.6), (34, 4, 4.4), 'rubber', 0)
    g.plan(fillet([(-14, -300), (14, -300), (12, -190), (-12, -190)], 6, 2), 114, 119, 'rubber', 1.4)
    for i in range(5): g.box((0, -284 + i * 19, 119), (18, 11, 1.8), 'stipple', 0)
    # barrel and squared compensator
    g.lathe([(196, 15), (222, 15), (224, 10), (262, 10)], 'steel', (0, BZ), 18, sharp=28)
    mc = g.cutter(lambda: [g.prism(ribbon([(272 + i * 15, BZ - 8), (278 + i * 15, BZ + 8)], 7), -50, 50, 'dark', 0) for i in range(3)] + [g.cyl((0, 320, BZ), 6.4, 22, 'Y', 'dark', 14)])
    g.xsec(octo(29, 29, 7, 0, BZ), 258, 318, 'metal', 1, cuts=mc)
    g.empty('muzzle', (0, 319, BZ))
    # sight housing moulded into the top
    hs = [(-76, 98), (-76, 111), (-40, 124), (30, 130), (92, 130), (130, 112), (130, 98)]
    g.prism(hs, -17, 17, 'accent', 1, cham=5)
    wn = g.cutter(lambda: g.xsec(fillet(octo(33, 30, 6, 0, ZC), 2, 2), -40, 160, 'dark', 0))
    g.prism([(22, 124), (30, ZC + 14), (38, ZC + 21), (62, ZC + 21), (72, ZC + 10), (84, 124)], -22, 22, 'accent', 1, cham=5, cuts=wn)
    for s in (1, -1): g.prism([(36, 134), (72, 134), (64, ZC + 9), (40, ZC + 9)], s * 21, s * 23, 'poly', .8)
    g.cyl((0, 6, 128.4), 5, 3, 'Z', 'rubber', 12, .8); g.screw((23, 54, 142), 2.4, 1); g.screw((-23, 54, 142), 2.4, -1)
    g.rail(-150, -84, 111, 'metal')
    g.node = 'lens'; g.xsec(fillet(octo(33.6, 30.6, 6, 0, ZC), 2, 2), 48, 49, 'glass', 0); g.node = 'body'
    g.empty('sight', (0, 28, ZC)); g.empty('hand_l', (0, 146, 47))
    # short fat magazine far behind the grip, clear of the forearm
    g.node = 'mag'; mag_box(-226, -184, 46, -20, 27, -5, 'poly', 3, 'metal', 2)
    g.node = 'bolt'
    g.xsec(rrect(32, 18, 4, 2, 3, 84), -235, -178, 'steel', .5)
    for i in range(3): g.box((19.4, -226 + i * 5, 84), (1.6, 2.4, 14), 'steel', 0)
    g.box((-20, 112, 100.5), (20, 9, 5.4), 'metal2', .8); g.box((-31, 112, 100.5), (9, 16, 10), 'metal2', 1.4)
    g.node = 'body'
    return [(T('bullpup'), -1, -112, 58, 56, 14, (.55, .55, .53)), (T('bullpup'), 1, -112, 58, 56, 14, (.55, .55, .53)),
            (T('num'), -1, -150, 80, 24, 20.5, (.07, .07, .07)), (T('num'), 1, -150, 80, 24, 20.5, (.07, .07, .07)), (T('arrow'), -1, -76, 92, 9, 9, (.6, .2, .04))]


# =====================================================================  DMR
def dmr():
    wlib.PAL['accent'].update(col=(.056, .078, .083), col2=(.075, .100, .105), rough=.58)
    BZ, ZC = 86, 157
    g.grip(top=46, mat='poly')
    g.guard(22, 78, 44, 12, 'metal', w=13, slope=8)
    g.trigger(47, 44, 25)
    low = [(-70, 68), (-72, 52), (-56, 42), (74, 42), (78, 26), (132, 30), (136, 36), (138, 68)]
    g.prism(low, -18.5, 18.5, 'metal', .9, cham=2)
    c = g.cutter(lambda: (g.prism(fillet([(30, 78), (96, 78), (96, 97), (30, 97)], 3, 2), 13, 40, 'dark', 0), g.prism(fillet([(-52, 90), (60, 90), (60, 97), (-52, 97)], 3.4, 2), -40, -16, 'dark', 0)))
    g.xsec(octo(42, 48, 9, 0, 90, 3), -78, 142, 'metal', .9, cuts=c)
    for s in (1, -1):
        g.prism(fillet([(-58, 50), (22, 48), (30, 54), (30, 64), (-58, 64)], 3, 2), s * 18, s * 20.2, 'metal2', .8)
        g.prism(fillet([(84, 34), (128, 37), (130, 62), (84, 62)], 4, 2), s * 18, s * 20.6, 'metal', .8)
        g.prism(ribbon([(92, 42), (108, 56), (124, 46)], 3), s * 20, s * 21.4, 'metal', 0)
    pins([(-46, 57), (62, 58), (126, 70), (-66, 84)], 20.6, 2.6); selector(-4, 56, 20)
    g.box((-20.6, 72, 52), (4, 9, 12), 'metal2', 1); g.empty('eject', (23, 62, 88))
    # slim round free-floating handguard with rows of holes
    def hc():
        for i in range(8):
            for a in range(8):
                if a == 2: continue
                g.rot(g.cyl((22, 172 + i * 27 + (13 if a % 2 else 0), BZ), 5.6, 14, 'X', 'dark', 8), 'Y', -a * 45, (0, 0, BZ))
        g.cyl((0, 300, BZ), 18.6, 400, 'Y', 'dark', 24)
    g.lathe([(142, 22.4), (408, 22.4)], 'accent', (0, BZ), 32, cuts=g.cutter(hc), sharp=28)
    g.lathe([(138, 25), (160, 25), (162, 23.4)], 'metal', (0, BZ), 28, sharp=28); g.lathe([(398, 23.4), (400, 24.6), (412, 24.6), (412, 19), (398, 19)], 'metal', (0, BZ), 28, closed=True, sharp=28)
    pins([(150, 86)], 24.4, 3)
    g.xsec(octo(20, 10, 2, 0, 111), -74, 402, 'metal', 0); g.rail(-74, 402, 113, 'metal')
    # long barrel, gas block with post, slim flash hider
    g.lathe([(142, 11), (430, 10), (640, 8.6)], 'metal2', (0, BZ), 18, sharp=28)
    g.xsec(fillet([(-9, 74), (9, 74), (12, 84), (12, 96), (7, 104), (-7, 104), (-12, 96), (-12, 84)], 2, 2), 440, 470, 'metal', .8)
    g.lathe([(408, 4), (444, 4)], 'steel', (0, 100), 10)
    mc = g.cutter(lambda: [g.rot(g.slot_cut((12, 672, BZ), 40, 4.4, 9, 'X'), 'Y', a * 72 + 18, (0, 0, BZ)) for a in range(5)] + [g.cyl((0, 702, BZ), 6, 24, 'Y', 'dark', 14)])
    g.lathe([(634, 10), (636, 12), (644, 12), (646, 10.4), (648, 11.6), (698, 11.6), (700, 10.4)], 'steel', (0, BZ), 20, cuts=mc, sharp=28)
    g.empty('muzzle', (0, 701, BZ))
    # angled hand stop
    g.prism([(300, 66), (330, 66), (326, 50), (318, 46), (308, 56)], -9, 9, 'poly', 1.2, cham=2)
    # thumbhole precision stock
    st = [(-72, 102), (-74, 58), (-104, 54), (-138, 36), (-160, 4), (-252, -14), (-258, -8), (-258, 104), (-250, 110), (-100, 110)]
    g.prism(st, -15.5, 15.5, 'accent', 1, cham=5, cuts=g.cutter(lambda: g.prism(fillet([(-150, 66), (-172, 26), (-226, 18), (-226, 58), (-200, 72)], 9, 3), -50, 50, 'accent', 0)))
    for s in (1, -1):
        g.prism(fillet([(-104, 82), (-240, 82), (-240, 100), (-112, 100)], 4, 2), s * 14.6, s * 17, 'poly', .9)
        for y in (-126, -222): g.screw((s * 17, y, 91), 3, s)
    g.xsec(fillet([(-12, 108), (12, 108), (13, 114), (8, 121), (-8, 121), (-13, 114)], 3, 2), -232, -124, 'rubber', 1.4)
    for i in range(6): g.box((0, -220 + i * 16.5, 121), (13, 9, 1.6), 'stipple', 0)
    for i in range(2): g.box((0, -262 - i * 5, 48), (28 + i, 3.4, 108), 'metal' if i == 0 else 'poly', 0)
    g.prism(fillet([(-268, -18), (-282, -18), (-287, -8), (-287, 102), (-281, 110), (-268, 110)], 4, 2), -17, 17, 'rubber', 1.6, cham=3)
    for i in range(9): g.box((0, -286, -4 + i * 11.4), (28, 4, 4.4), 'rubber', 0)
    # medium magazine
    g.node = 'mag'; mag_box(83, 129, 46, -72, 25, 12, 'metal', 4, 'poly', 4)
    g.node = 'bolt'
    g.xsec(rrect(28, 18, 4, 2, 3, 87.5), 31, 100, 'steel', .5); g.box((17.6, 90, 87.5), (1.6, 10, 12), 'metal2', 0)
    g.box((-22, 50, 93.5), (14, 9, 5.6), 'metal2', .8); g.prism([(42, 88), (60, 88), (57, 99), (45, 99)], -36, -28, 'metal2', 1.4)
    g.node = 'body'
    # short wide-bodied low-power scope: hollow, so the eye really looks through it
    y0, y1 = -14, 104
    prof = [(y0, 21.6), (y0 + 3, 23.6), (y0 + 24, 23.6), (y0 + 27, 22), (y0 + 34, 20.6), (y0 + 74, 20.6), (y0 + 84, 24), (y1 - 4, 25), (y1, 24)]
    g.lathe(prof + [(y1, 22.4), (y1 - 12, 21.4), (y0 + 30, 18.4), (y0, 18.6)], 'metal', (0, ZC), 32, closed=True, sharp=28)
    g.lathe([(y0 + 1.5, 18.55), (y0 + 30, 18.35), (y1 - 12, 21.3), (y1 - 2, 22.3), (y1 - 2, 21.9), (y1 - 12, 20.9), (y0 + 30, 17.9), (y0 + 1.5, 18.1)], 'dark', (0, ZC), 32, closed=True)   # matt lining
    for i in range(3): a = y0 + 6 + i * 6; g.lathe([(a, 24.4), (a + 3, 24.4), (a + 3, 22.6), (a, 22.6)], 'rubber', (0, ZC), 32, closed=True)
    for ax, s in (('Z', 1), ('X', 1), ('X', -1)):
        o = ZC if ax == 'Z' else 0; cc = (0, y0 + 54) if ax == 'Z' else (y0 + 54, ZC)
        g.lathe([(o + s * 20, 10), (o + s * 24, 10), (o + s * 24, 11), (o + s * 33, 11), (o + s * 34.4, 9.8)], 'metal2', cc, 18, ax, sharp=28)
    g.prism([(y0 + 32, 121), (y0 + 92, 121), (y0 + 84, 128), (y0 + 78, ZC - 19.6), (y0 + 36, ZC - 19.6), (y0 + 32, 128)], -11, 11, 'metal', 1, cham=2)
    g.box((0, y0 + 62, 122), (28, 56, 7), 'metal', 1)
    for y in (y0 + 46, y0 + 78): g.cyl((16, y, 122), 4.6, 7, 'X', 'steel', 6)
    g.node = 'lens'; g.lathe([(y0 + 4, 18.6), (y0 + 5, 18.6)], 'glass', (0, ZC), 28); g.lathe([(y1 - 8, 21.8), (y1 - 7, 21.8)], 'glass', (0, ZC), 28); g.node = 'body'
    g.empty('sight', (0, y0, ZC)); g.empty('hand_l', (0, 238, 63))
    return [(T('dmr'), -1, -40, 51.5, 26, 6.5, (.55, .55, .53)), (T('dmr'), 1, -40, 51.5, 26, 6.5, (.55, .55, .53)),
            (T('num'), -1, -186, 83, 18, 15.4, (.4, .4, .4)), (T('num'), 1, -186, 83, 18, 15.4, (.4, .4, .4))]


# =====================================================================  DRUM SHOTGUN
def drum():
    wlib.PAL['accent'].update(col=(.115, .032, .022), col2=(.150, .044, .030), rough=.6, wear=.8, wear_col=(.10, .095, .09))
    BZ, DY, DZ, DR = 88, 146, -12, 58
    g.grip(top=46, mat='poly')
    g.guard(22, 78, 44, 12, 'metal', w=14, slope=10)
    g.trigger(47, 44, 25)
    rec = [(-84, 100), (-88, 58), (-70, 42), (80, 42), (96, 50), (200, 50), (208, 58), (208, 104), (196, 114), (-70, 114)]
    def c():
        g.prism(fillet([(74, 74), (148, 74), (148, 98), (74, 98)], 4, 2), 15, 60, 'dark', 0)
        g.prism(fillet([(20, 92), (134, 92), (134, 100), (20, 100)], 3.9, 2), -60, -18, 'dark', 0)
    g.prism(rec, -24, 24, 'metal', 1, cham=6, cuts=g.cutter(c))
    for s in (1, -1):
        g.prism(fillet([(-76, 54), (14, 50), (24, 58), (18, 76), (-76, 80)], 5, 2), s * 23, s * 25.4, 'metal2', .8)
        g.prism([(108, 46), (184, 46), (176, 68), (116, 68)], s * 20, s * 26.6, 'metal', 1)      # drum cradle
        for i in range(3): g.prism(ribbon([(-64 + i * 12, 86), (-56 + i * 12, 104)], 4.4), s * 23, s * 25, 'metal', 0)
    pins([(-66, 60), (6, 57), (124, 57), (168, 57), (196, 72)], 26.4, 3.2); selector(-14, 62, 25)
    g.empty('eject', (26, 111, 86)); g.rail(-60, 190, 113, 'metal')
    # square barrel jacket with big round vents
    def hc():
        for i in range(4):
            for s in (1, -1): g.cyl((s * 27, 236 + i * 34, 92), 10, 14, 'X', 'dark', 14)
            g.slot_cut((0, 236 + i * 34, 118), 22, 13, 14, 'Z')
        g.cyl((0, 300, BZ), 19, 300, 'Y', 'dark', 20)
    g.xsec(octo(50, 62, 10, 0, 85, 12), 206, 364, 'accent', 1, cuts=g.cutter(hc))
    g.xsec(octo(53, 65, 11, 0, 85, 13), 202, 216, 'metal', 1); g.xsec(octo(53, 65, 11, 0, 85, 13), 356, 372, 'metal', 1)
    for i in range(5): g.xsec(octo(52, 12, .1, 0, 60, 6), 232 + i * 20, 243 + i * 20, 'poly', 1)
    pins([(209, 78), (364, 78)], 26.6, 3)
    g.lathe([(200, 14), (404, 14)], 'metal2', (0, BZ), 20)
    mc = g.cutter(lambda: [g.prism(fillet([(404 + i * 20, BZ - 11), (414 + i * 20, BZ - 11), (414 + i * 20, BZ + 11), (404 + i * 20, BZ + 11)], 2, 1), -60, 60, 'dark', 0) for i in range(2)] + [g.cyl((0, 446, BZ), 11, 30, 'Y', 'dark', 18)])
    g.xsec(octo(50, 40, 10, 0, BZ), 394, 446, 'steel', 1.2, cuts=mc)
    g.empty('muzzle', (0, 447, BZ))
    # stubby stock on two tubes
    for z in (92, 66): g.lathe([(-80, 13), (-94, 13), (-95, 10), (-180, 10)], 'metal2' if z > 80 else 'metal', (0, z), 16, sharp=28)
    st = [(-150, 108), (-156, 52), (-176, 40), (-214, 14), (-240, 10), (-246, 16), (-246, 108), (-238, 114), (-158, 114)]
    g.prism(st, -20, 20, 'poly', 1, cham=6)
    for s in (1, -1):
        g.prism(fillet([(-166, 60), (-230, 34), (-236, 40), (-236, 98), (-166, 98)], 6, 2), s * 19, s * 21.6, 'poly', 1)
        for i in range(4): g.box((s * 21.8, -224 + i * 13, 78), (2, 5, 28), 'poly', 0)
    g.prism(fillet([(-245, 6), (-264, 6), (-269, 16), (-269, 106), (-263, 114), (-245, 114)], 4, 2), -21, 21, 'rubber', 1.8, cham=3)
    for i in range(8): g.box((0, -268, 20 + i * 11.4), (34, 4, 4.6), 'rubber', 0)
    reflex(8, 121.5)
    g.empty('hand_l', (0, 278, 54))
    # drum
    g.node = 'mag'
    cb = g.cutter(lambda: [g.cyl((s * 35, DY + 34 * cos(a * pi / 4 + pi / 8), DZ + 34 * sin(a * pi / 4 + pi / 8)), 8, 9, 'X', 'dark', 12) for a in range(8) for s in (1, -1)])
    g.lathe([(-34, 20), (-34, DR - 7), (-30, DR - 1.5), (-26, DR), (26, DR), (30, DR - 1.5), (34, DR - 7), (34, 20)], 'accent', (DY, DZ), 40, 'X', cuts=cb, sharp=24)
    for x in (-12, 12): g.lathe([(x - 4, DR + 2.4), (x + 4, DR + 2.4)], 'poly', (DY, DZ), 40, 'X')
    for s in (1, -1):
        g.lathe([(s * 33, 16), (s * 38, 16), (s * 40, 14), (s * 40, 8), (s * 37, 7)], 'metal2', (DY, DZ), 20, 'X', sharp=28)
        g.box((s * 40, DY, DZ), (4, 22, 5), 'steel', 1)
        for a in range(8): g.screw((s * 34, DY + 49 * cos(a * pi / 4), DZ + 49 * sin(a * pi / 4)), 2.6, s, n=8)
    g.box((0, DY, 46), (30, 54, 22), 'metal', 1.4)
    g.node = 'bolt'
    g.xsec(rrect(34, 23, 5, 2, 3, 86), 75, 147, 'steel', .5); g.box((20.4, 136, 86), (1.6, 14, 14), 'metal2', 0)
    g.box((-24, 126, 96), (16, 10, 6), 'metal2', .8); g.lathe([(-50, 5.4), (-48.6, 7.4), (-34, 7.4), (-32, 5.4)], 'metal2', (126, 96), 12, 'X', sharp=40)
    g.node = 'body'
    return [(T('drum'), -1, -60, 65, 36, 9, (.55, .55, .53)), (T('drum'), 1, -60, 65, 36, 9, (.55, .55, .53)),
            (T('stripe'), -1, 154, 78, 40, 10, (.62, .42, .05))]
