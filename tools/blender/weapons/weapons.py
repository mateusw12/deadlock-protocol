"""blender -b --factory-startup --python weapons.py -- <id> [shape|fast|full]"""
import sys, os, math
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import bpy
from wlib import *
import wlib

gid = sys.argv[sys.argv.index('--') + 1]
mode = sys.argv[-1]
OUT = os.path.normpath(os.path.join(HERE, '../../../public/assets/models/weapons', gid + '.glb'))
SCR = os.environ.get('WPN_SCRATCH', bpy.app.tempdir)
reset()
g = Gun()
T = lambda n: os.path.join(HERE, 'tex', f'd_{n}.png')

wlib.PAL.update(
    metal=dict(col=(.088, .092, .100), col2=(.125, .130, .140), rough=.44, metal=.9, wear=1.0, wear_col=(.50, .50, .51)),
    metal2=dict(col=(.135, .138, .145), col2=(.18, .183, .19), rough=.38, metal=.95, wear=.9, wear_col=(.55, .55, .55)),
    steel=dict(col=(.20, .20, .205), col2=(.30, .30, .30), rough=.34, wear=.6, wear_col=(.55, .55, .55), dirt=.8),
    poly=dict(col=(.038, .040, .042), col2=(.050, .052, .054), rough=.66, metal=0, wear=.35, wear_col=(.13, .13, .13), scratch=.15, grain=.55, grain_scale=1900),
    stipple=dict(col=(.034, .035, .037), col2=(.044, .045, .047), rough=.78, metal=0, wear=.25, wear_col=(.11, .11, .11), scratch=0, grain=.3, stipple=1.5),
    rubber=dict(col=(.036, .036, .038), col2=(.05, .05, .05), rough=.85, metal=0, wear=.15, wear_col=(.1, .1, .1), scratch=0, grain=.6),
    dark=dict(col=(.030, .030, .032), col2=(.036, .036, .038), rough=.75, metal=.3, wear=.1, scratch=0),
    paint=dict(col=(.60, .20, .035), col2=(.52, .17, .03), rough=.5, metal=0, wear=.6, wear_col=(.12, .12, .12), scratch=.3),
    accent=dict(col=(.10, .115, .065), col2=(.125, .14, .082), rough=.62, metal=0, wear=.5, wear_col=(.06, .06, .058), scratch=.25, grain=.5, grain_scale=1900),
    brass=dict(col=(.55, .38, .14), col2=(.45, .30, .10), rough=.32, wear=.2, dirt=.5),
    shell=dict(col=(.26, .040, .026), col2=(.21, .034, .022), rough=.52, metal=0, wear=.15, wear_col=(.5, .2, .15), scratch=.1),
    glow=dict(col=(.05, .9, .35), metal=0, rough=.4, wear=0, scratch=0, dirt=0),
)


def pins(pts, x, r=2.6, mat='steel'):
    for y, z in pts:
        for s in (1, -1): g.screw((s * x, y, z), r, s, mat)


def mag_box(y0, y1, ztop, zbot, w, curve=0, mat='poly', ribs=5, base='poly', n=5, window=True):
    """Box magazine following a gentle arc; rib plates on both sides, floor plate."""
    def yo(z): t = (ztop - z) / (ztop - zbot); return curve * t * t
    F = [(y1 + yo(z), z) for z in [ztop + (zbot - ztop) * i / n for i in range(n + 1)]]
    B = [(y0 + yo(z), z) for z in [ztop + (zbot - ztop) * i / n for i in range(n + 1)]]
    g.prism(F + B[::-1], -w / 2, w / 2, mat, .9, cham=2.2)
    L = y1 - y0
    for i in range(ribs):
        z = ztop + (zbot - ztop) * (.42 + .46 * i / max(1, ribs - 1))
        for s in (1, -1):
            g.box((s * (w / 2), (y0 + y1) / 2 + yo(z), z), (1.6, L - 9, 3.2), mat, .6)
    # spine line, front and back
    for s in (1, -1):
        P = [((y0 + y1) / 2 + yo(z), z) for z in [ztop + (zbot - ztop) * (.06 + .3 * i / 2) for i in range(3)]]
        g.prism(ribbon(P, L * .55), s * (w / 2 - .4), s * (w / 2 + .7), mat, .5)
    yb = yo(zbot)
    g.prism([(y0 + yb - 3, zbot + 2), (y1 + yb + 3, zbot + 2), (y1 + yb + 4, zbot - 5), (y1 + yb, zbot - 9), (y0 + yb - 2, zbot - 9), (y0 + yb - 4, zbot - 5)], -w / 2 - 2, w / 2 + 2, base, 1, cham=1.5)


def selector(y, z, x):
    for s in (1, -1):
        g.cyl((s * (x + .8), y, z), 5, 3, 'X', 'metal2', 14)
        g.prism([(y - 3, z - 2.6), (y + 14, z - 1.6), (y + 14, z + 2.4), (y - 3, z + 3)], s * (x + 1), s * (x + 4.2), 'metal2', .8)


# =====================================================================  CARBINE
def carbine():
    wlib.PAL['accent'].update(col=(.112, .112, .066), col2=(.14, .138, .085))
    BZ = 86  # bore height
    g.grip(top=46, mat='poly')
    g.guard(22, 72, 44, 12, 'metal', w=13, slope=6)
    g.trigger(47, 44, 25)
    # lower receiver
    low = [(-64, 66), (-64, 50), (-52, 43), (-26, 41), (26, 41), (66, 41), (70, 34), (70, 16), (73, 13), (121, 17), (124, 21), (121, 48), (121, 66)]
    g.prism(low, -18, 18, 'metal', .9, cham=1.6)
    for s in (1, -1):  # magwell facets and a raised side plate
        g.prism(fillet([(77, 20), (117, 24), (115, 54), (100, 60), (77, 60)], 3, 2), s * 17, s * 19.6, 'metal', .8)
        g.prism(fillet([(-50, 50), (20, 47), (32, 54), (32, 63), (-50, 63)], 3, 2), s * 17, s * 19.2, 'metal2', .8)
        for i in range(3): g.box((s * 19.8, 86 + i * 9, 34 + i * .8), (1.6, 3, 16), 'metal', .5, rot=Matrix.Rotation(radians(-14), 3, 'X'))
    # upper receiver, ejection port on the right, charging slot on the left
    c = g.cutter(lambda: (g.prism(fillet([(18, 78), (74, 78), (74, 97), (18, 97)], 3, 2), 13, 40, 'dark', 0),
                          g.prism(fillet([(14, 89), (92, 89), (92, 97), (14, 97)], 3.9, 3), -40, -16, 'dark', 0),
                          g.box((0, -30, 103), (60, 2, 3), 'dark', 0)))
    g.xsec(octo(43, 48, 11, 0, 89, 3), -68, 126, 'metal', .9, cuts=c)
    g.prism(fillet([(12, 73), (82, 73), (84, 76), (84, 101), (10, 101), (10, 76)], 2, 2), 20.6, 22.6, 'metal', .7,
            cuts=g.cutter(lambda: g.prism(fillet([(18, 78), (74, 78), (74, 97), (18, 97)], 3, 2), 10, 40, 'dark', 0)))
    g.prism([(4, 72), (12, 78), (12, 98), (-6, 88)], 20, 27, 'metal', 1)          # deflector
    g.cyl((25, -22, 84), 6.5, 11, 'X', 'metal2', 14, .8); g.cyl((31, -22, 84), 5, 3, 'X', 'steel', 14, .6)
    g.prism(fillet([(-58, 74), (-6, 74), (0, 80), (0, 96), (-58, 96)], 3, 2), -22.6, -20, 'metal2', .8)
    selector(-6, 55, 19); pins([(58, 60), (-42, 57), (112, 70), (30, 51)], 19.6)
    g.box((-20.6, 60, 52), (4, 10, 13), 'metal2', 1); g.box((20.6, 60, 48), (5, 9, 8), 'metal2', 1)
    g.empty('eject', (24, 46, 88))
    # handguard
    H0, H1 = 124, 318
    def cuts():
        for i in range(4):
            y = 150 + i * 46
            for s in (1, -1):
                g.slot_cut((s * 26, y, 84), 32, 8, 12, 'X')
                a = g.slot_cut((s * 30, y + 6, 84), 32, 6.5, 10, 'X'); g.rot(a, 'Y', -s * 45, (0, 0, 84)) if s else None
            g.slot_cut((0, y, 54), 32, 8, 10, 'Z')
        g.prism([(H1 - 14, 50), (H1 + 10, 50), (H1 + 10, 86)], -60, 60, 'dark', 0)
        g.prism([(H1 - 2, 120), (H1 + 12, 120), (H1 + 12, 86)], -60, 60, 'dark', 0)
    g.xsec(octo(50, 58, 13, 0, 84, 13), H0, H1, 'accent', .9, cuts=g.cutter(cuts))
    g.xsec(octo(53, 61, 14, 0, 84.5, 14), H0 - 2, H0 + 12, 'metal', 1)
    g.xsec(octo(52, 60, 13.6, 0, 84.3, 13.6), H1 - 32, H1 - 26, 'metal', .8)
    pins([(H0 + 5, 74), (H0 + 5, 94)], 26.6, 2.4)
    g.xsec(octo(20, 8, 2, 0, 113.5), -60, H1 - 6, 'metal', .6)
    g.rail(-60, H1 - 6, 114, 'metal')
    # barrel and muzzle device
    g.lathe([(290, 9.5), (330, 9.5), (330, 8.2), (352, 8.2)], 'steel', (0, BZ), 18)
    def mc():
        for i in range(3):
            for s in (1, -1):
                g.prism(ribbon([(371 + i * 12, BZ - 9), (377 + i * 12, BZ + 9)], 5.5), s * 7, s * 20, 'dark', 0)
        for i in range(3): g.box((0, 372 + i * 12, BZ + 13), (8, 5, 14), 'dark', 0)
        g.cyl((0, 408, BZ), 6, 20, 'Y', 'dark', 14)
    g.lathe([(348, 11), (350, 12.5), (360, 12.5), (361.5, 11.6), (363, 13), (402, 13), (404, 11.5)], 'metal2', (0, BZ), 20, cuts=g.cutter(mc), sharp=28)
    g.empty('muzzle', (0, 405, BZ))
    # stock
    g.lathe([(-62, 19), (-70, 19), (-71, 17.5), (-74, 17.5), (-75, 15), (-218, 15)], 'metal', (0, BZ - 1), 18)
    sk = [(-118, 104), (-122, 66), (-150, 58), (-206, 26), (-240, 20), (-246, 24), (-246, 104), (-238, 108), (-130, 108)]
    hole = g.cutter(lambda: g.prism(fillet([(-160, 62), (-206, 40), (-222, 40), (-222, 64)], 5, 3), -40, 40, 'poly', 0))
    g.prism(sk, -15.5, 15.5, 'poly', 1, cham=5, cuts=hole)
    g.plan(fillet([(-9, -236), (9, -236), (9, -140), (-9, -140)], 4, 2), 107, 109.6, 'stipple', 1)
    for i in range(3): g.box((0, -131 - i * 3.4, 108), (20, 1.6, 1.4), 'poly', 0)
    for s in (1, -1):
        g.prism(fillet([(-130, 76), (-226, 76), (-226, 98), (-136, 98)], 4, 2), s * 14.5, s * 17.2, 'accent', .9)
        for i in range(4): g.box((s * 17.3, -204 + i * 9, 87), (1.6, 3.2, 14), 'accent', .6)
    g.prism([(-245, 18), (-258, 20), (-261, 30), (-261, 96), (-257, 106), (-245, 108)], -16.5, 16.5, 'rubber', 1.6, cham=3)
    for i in range(7): g.box((0, -260.6, 30 + i * 10), (30, 3, 3.6), 'rubber', .8)
    pins([(-142, 68), (-232, 70)], 15.8, 2.6)
    g.box((0, -112, 66), (12, 10, 14), 'metal2', 1.4)
    # magazine
    g.node = 'mag'; mag_box(77, 116, 40, -112, 24, 20, 'poly', 6)
    for s in (1, -1): g.box((s * 12.6, 100, -20), (1.4, 5, 30), 'dark', .5)
    # bolt: port cover plate + left charging handle
    g.node = 'bolt'
    g.xsec(rrect(28, 18, 4, 2, 3, 87.5), 19, 78, 'steel', .5)
    g.box((17.6, 32, 87.5), (1.6, 3, 14), 'steel', .4); g.box((17.6, 38, 87.5), (1.6, 3, 14), 'steel', .4)
    g.box((-22, 82, 93), (14, 9, 6), 'metal2', .8)
    g.cyl((-32, 82, 93), 5.6, 15, 'X', 'metal2', 12, 1.2)
    for i in range(3): g.cyl((-28.5 - i * 3.4, 82, 93), 6.1, 1.6, 'X', 'metal2', 12)
    g.node = 'body'
    holo(28, 121.5)
    # low profile folding sights and a small light
    for y in (-44, 296):
        g.box((0, y, 124.5), (22, 22, 6), 'metal2', 1); g.box((0, y + 2, 128), (13, 16, 3.5), 'metal', .8)
        g.cyl((11.5, y - 6, 125), 3, 3, 'X', 'steel', 10)
    light(36, 288, 90)
    g.empty('hand_l', (0, 214, 55))
    return [(T('carbine'), -1, -36.5, 52.3, 24, 6, (.55, .55, .53)), (T('carbine'), 1, -36.5, 52.3, 24, 6, (.55, .55, .53)),
            (T('num'), -1, -165, 79, 18, 15.4, (.42, .42, .36)), (T('num'), 1, -165, 79, 18, 15.4, (.42, .42, .36))]


def light(x, y, z):
    g.lathe([(y - 30, 9), (y - 29, 10.5), (y - 8, 10.5), (y - 4, 13), (y + 16, 13), (y + 18, 12), (y + 18, 10.5), (y + 13, 9.5)], 'metal2', (x, z), 18, sharp=28)
    g.cyl((x, y + 13.2, z), 9.6, 1.2, 'Y', 'steel', 16)
    g.cyl((x, y - 31, z), 7, 3, 'Y', 'rubber', 14, .8)
    g.box((x - 9, y - 14, z), (12, 22, 10), 'metal', 1)
    g.screw((x + 10, y - 14, z), 3, 1)


def holo(y, z):
    """Holographic sight; y = rear of the window, z = rail top."""
    w = 'metal'
    g.box((0, y + 14, z + 3), (27, 74, 7), w, 1)
    base = [(y - 24, z + 5), (y - 24, z + 15), (y - 19, z + 19), (y + 50, z + 19), (y + 53, z + 15), (y + 53, z + 5)]
    g.prism(base, -19, 19, w, 1, cham=3)
    zc = z + 38
    def c():
        g.xsec(fillet(octo(33, 28, 5, 0, zc), 1.5, 2), y - 40, y + 90, 'dark', 0)
    hood = [(y + 2, z + 14), (y - 1, z + 30), (y + 5, zc + 19), (y + 44, zc + 19), (y + 49, zc + 12), (y + 49, z + 14)]
    g.prism(hood, -22, 22, w, 1, cham=5, cuts=g.cutter(c))
    for s in (1, -1):
        g.prism(fillet([(y + 10, zc - 9), (y + 38, zc - 9), (y + 38, zc + 7), (y + 14, zc + 7)], 2, 2), s * 21.2, s * 23.4, 'metal2', .8)
        g.box((s * 19.5, y - 10, z + 11), (2.4, 20, 7), 'metal2', .8)
    g.screw((23.4, y + 32, zc - 1), 2.6, 1); g.screw((-23.4, y + 32, zc - 1), 2.6, -1)
    for i in range(2): g.box((-20.6, y - 14 + i * 9, z + 11), (2, 6, 4.6), 'rubber', .7)
    g.cyl((20, y + 14, z + 3), 6, 14, 'X', 'metal2', 14, 1); g.box((26, y + 7, z + 3), (4, 22, 7), 'metal2', 1)
    g.node = 'lens'
    lx = fillet(octo(33.6, 28.6, 5, 0, zc), 1.5, 2)
    g.xsec(lx, y + 42, y + 43, 'glass', 0)
    g.node = 'body'
    g.empty('sight', (0, y, zc))


# =====================================================================  SMG
def smg():
    wlib.PAL['accent'].update(col=(.062, .066, .072), col2=(.085, .089, .095), rough=.5, metal=.5)
    BZ = 82
    g.grip(top=42, mat='poly')
    g.guard(22, 74, 42, 12, 'poly', w=14, slope=20)
    g.trigger(47, 42, 24)
    # one-piece angular receiver
    prof = [(-86, 108), (-90, 60), (-70, 42), (26, 40), (70, 40), (72, 22), (108, 14), (114, 20), (114, 50), (124, 56), (232, 56), (244, 74), (236, 108)]
    def c():
        g.prism(fillet([(12, 76), (66, 76), (66, 96), (12, 96)], 3, 2), 12, 50, 'dark', 0)
        for i in range(5):
            for s in (1, -1): g.prism(ribbon([(142 + i * 18, 72), (150 + i * 18, 96)], 7), s * 17, s * 40, 'dark', 0)
        for i in range(4): g.slot_cut((0, 152 + i * 20, 54), 13, 14, 12, 'Z')
        g.prism(fillet([(20, 98), (104, 98), (104, 104), (20, 104)], 2.9, 2), -40, -14, 'dark', 0)
    g.prism(prof, -21, 21, 'accent', .9, cham=5.5, cuts=g.cutter(c))
    for s in (1, -1):
        g.prism(fillet([(-78, 56), (4, 50), (64, 50), (70, 60), (70, 70), (-78, 70)], 4, 2), s * 20, s * 22.4, 'poly', .9)
        g.prism([(78, 24), (108, 19), (108, 46), (78, 48)], s * 20, s * 22.6, 'poly', .9)
        for i in range(4): g.box((s * 23, 82 + i * 7, 34), (1.6, 2.6, 17), 'poly', .5)
        g.prism(fillet([(-80, 78), (4, 78), (4, 98), (-80, 98)], 4, 2), s * 20.2, s * 22, 'metal', .8)
        for i in range(4): g.prism(ribbon([(-66 + i * 9, 81), (-60 + i * 9, 95)], 3), s * 21.5, s * 22.8, 'metal', .4)
    pins([(-62, 63), (60, 66), (122, 100), (122, 62), (228, 66)], 22, 2.6)
    selector(-8, 58, 22)
    g.box((0, 74, 14), (13, 7, 16), 'metal2', 1)
    g.empty('eject', (24, 40, 86))
    g.rail(-78, 226, 107, 'metal')
    # finger stop
    g.prism([(216, 57), (236, 57), (232, 40), (226, 36), (220, 42)], -10, 10, 'poly', 1.2, cham=2)
    # fat suppressor
    g.lathe([(230, 16), (246, 16)], 'steel', (0, BZ), 20)
    sc = g.cutter(lambda: [g.rot(g.slot_cut((22, 268 + 26 * k, BZ), 15, 5, 5, 'X'), 'Y', a * 60 + 30 * (k % 2), (0, 0, BZ)) for k in range(4) for a in range(6)] + [g.cyl((0, 394, BZ), 6.5, 30, 'Y', 'dark', 14)])
    g.lathe([(244, 19.5), (246, 21.5), (376, 21.5), (378, 20), (380, 20), (382, 21.5), (392, 21.5), (395, 18.5)], 'metal', (0, BZ), 28, cuts=sc, sharp=28)
    g.empty('muzzle', (0, 396, BZ))
    # collapsed wire stock
    for s in (1, -1):
        g.box((s * 25, -72, 88), (8, 32, 13), 'metal2', 1.2)
        g.rod((s * 25, -60, 88), (s * 25, -206, 88), 4.2, 'steel', 10)
        g.screw((s * 29, -72, 88), 3, s)
    bp = fillet([(-200, 96), (-200, 80), (-206, 30), (-222, 28), (-222, 34), (-217, 96)], 3, 2)
    g.prism(bp, -30, 30, 'poly', 1.2, cham=2.5, cuts=g.cutter(lambda: g.box((0, -212, 56), (34, 60, 30), 'poly', 0)))
    for i in range(3): g.box((0, -220.5, 74 + i * 7), (48, 3, 3.4), 'rubber', .8)
    # magazine: long and straight
    g.node = 'mag'; mag_box(79, 107, 40, -128, 23, 3, 'metal', 0, 'poly', 2)
    for s in (1, -1):
        for i in range(6): g.cyl((s * 11.6, 93 + i * .15, -28 - i * 15), 3, 1.6, 'X', 'dark', 10)
        g.box((s * 11.6, 84.5, -56), (1.6, 2.4, 120), 'metal', .5); g.box((s * 11.6, 101.5, -56), (1.6, 2.4, 120), 'metal', .5)
    g.node = 'bolt'
    g.xsec(rrect(28, 19, 4, 2, 2, 86), 13, 72, 'steel', .5)
    for i in range(4): g.box((16.4, 22 + i * 5, 86), (1.6, 2.4, 15), 'steel', .4)
    g.box((-20, 98, 101), (14, 9, 5), 'metal2', .8); g.box((-30, 98, 101), (12, 13, 9), 'metal2', 1.4)
    for i in range(3): g.box((-30, 94.5 + i * 3.6, 101), (12.8, 1.4, 9.8), 'metal2', .3)
    g.node = 'body'
    reflex(6, 115.5)
    g.empty('hand_l', (0, 176, 56))
    y = (.62, .42, .05)
    return [(T('smg'), -1, -57, 57, 40, 10, (.55, .55, .53)), (T('smg'), 1, -57, 57, 40, 10, (.55, .55, .53)),
            (T('stripe'), -1, 122, 59.5, 34, 8.5, y), (T('stripe'), 1, 122, 59.5, 34, 8.5, y), (T('warn'), -1, 160, 60, 48, 9, (.4, .4, .4)), (T('warn'), 1, 160, 60, 48, 9, (.4, .4, .4))]


def reflex(y, z):
    """Open reflex sight with a single tilted window."""
    g.box((0, y + 22, z + 3.5), (25, 48, 8), 'metal', 1)
    g.prism([(y, z + 6), (y - 2, z + 12), (y + 4, z + 15), (y + 34, z + 15), (y + 46, z + 12), (y + 46, z + 6)], -16, 16, 'metal', 1, cham=2.5)
    zc = z + 32
    fr = rrect(37, 37, 10, 5, 0, zc)
    c = g.cutter(lambda: g.xsec(rrect(30, 30, 8, 5, 0, zc), y - 20, y + 80, 'dark', 0))
    g.xsec(fr, y + 26, y + 40, 'metal', 1, cuts=c)
    for s in (1, -1):
        g.prism([(y + 6, z + 12), (y + 27, z + 12), (y + 27, zc + 6), (y + 22, zc + 4)], s * 15.4, s * 18.2, 'metal', .8)
        g.cyl((s * 17, y + 16, z + 10), 4.4, 5, 'X', 'metal2', 12, .6)
    g.cyl((0, y + 14, z + 15), 5, 3, 'Z', 'rubber', 12, .8)
    g.cyl((17, y + 24, z + 3), 5, 10, 'X', 'steel', 12, .8)
    g.node = 'lens'
    g.xsec(rrect(30.6, 30.6, 8.2, 5, 0, zc), y + 32, y + 33.2, 'glass', 0)
    g.node = 'body'
    g.empty('sight', (0, y + 26, zc))


# =====================================================================  SHOTGUN
def shotgun():
    wlib.PAL['accent'].update(col=(.17, .125, .075), col2=(.21, .155, .095))
    BZ, TZ = 93, 61
    g.grip(top=46, mat='poly')
    g.guard(22, 82, 44, 12, 'metal', w=14, slope=10)
    g.trigger(47, 44, 25)
    # receiver
    rec = [(-70, 100), (-74, 58), (-62, 42), (132, 42), (138, 48), (138, 108), (132, 113), (-30, 113), (-52, 110)]
    def c():
        g.prism(fillet([(36, 80), (112, 80), (112, 102), (36, 102)], 4, 3), 12, 50, 'dark', 0)
        g.prism(fillet([(44, 38), (118, 38), (118, 48), (44, 48)], 1, 1), -11, 11, 'dark', 0)
    g.prism(rec, -20, 20, 'metal', .9, cham=5, cuts=g.cutter(c))
    for s in (1, -1):
        g.prism(fillet([(-58, 54), (18, 50), (26, 58), (22, 74), (-58, 78)], 4, 2), s * 19, s * 21.2, 'metal2', .8)
    pins([(-48, 88), (8, 90), (126, 58), (126, 100)], 20.4, 3)
    pins([(-50, 60), (12, 57)], 21.4, 2.6)
    g.prism([(26, 46), (34, 46), (32, 56), (28, 56)], -22, 22, 'steel', .8)
    g.empty('eject', (22, 74, 91))
    g.rail(-36, 116, 112, 'metal')
    # barrel, tube, clamp
    g.lathe([(134, 17), (150, 17), (152, 13.6), (486, 13.6), (488, 12.6), (488, 9.6), (470, 9.4)], 'metal2', (0, BZ), 22, sharp=28)
    g.cyl((0, 471, BZ), 9.5, 1, 'Y', 'dark', 16)
    g.lathe([(134, 13.4), (436, 13.4), (437, 15.4), (462, 15.4), (465, 13)], 'metal', (0, TZ), 20, sharp=28)
    for i in range(8):
        a = i * pi / 4; g.box((15 * cos(a), 450, TZ + 15 * sin(a)), (2.4, 18, 2.4), 'metal', .5, rot=Matrix.Rotation(-a, 3, 'Y'))
    g.xsec(fillet([(-10, TZ - 17), (10, TZ - 17), (19, TZ - 6), (19, BZ + 6), (10, BZ + 17), (-10, BZ + 17), (-19, BZ + 6), (-19, TZ - 6)], 3, 2), 404, 424, 'metal', 1)
    pins([(414, 77)], 19.2, 3.2)
    # breaching muzzle
    mc = g.cutter(lambda: [g.rot(g.slot_cut((18, 506, BZ), 16, 6, 14, 'X'), 'Y', a * 60 + 30, (0, 0, BZ)) for a in range(6)] + [g.cyl((0, 520, BZ), 10.5, 40, 'Y', 'dark', 18)] +
                   [g.rot(g.box((0, 526, BZ + 17), (9, 8, 12), 'dark', 0), 'Y', a * 45, (0, 0, BZ)) for a in range(8)])
    g.lathe([(480, 15), (482, 17.5), (524, 17.5), (526, 16.5)], 'steel', (0, BZ), 24, cuts=mc, sharp=28)
    g.empty('muzzle', (0, 527, BZ))
    # heat shield over the barrel
    def hc():
        for i in range(7):
            for a in (-52, 0, 52): g.rot(g.slot_cut((0, 172 + i * 31, BZ + 20), 20, 7.5, 12, 'Z'), 'Y', a, (0, 0, BZ))
        g.cyl((0, 270, BZ), 17.4, 300, 'Y', 'metal', 28)
        g.box((0, 270, BZ - 24), (80, 300, 40), 'metal', 0)
    g.lathe([(146, 19.6), (392, 19.6)], 'metal', (0, BZ), 28, cuts=g.cutter(hc), sharp=28)
    # fore-end
    fe = fillet([(-17, 35), (17, 35), (26, 45), (26, 68), (21, 78), (-21, 78), (-26, 68), (-26, 45)], 3, 2)
    g.xsec(fe, 176, 344, 'accent', 1.2)
    fe2 = fillet([(-18, 33.4), (18, 33.4), (28, 44), (28, 68), (24, 75), (-24, 75), (-28, 68), (-28, 44)], 3, 2)
    for i in range(9): g.xsec(fe2, 190 + i * 16, 199 + i * 16, 'accent', 1)
    g.xsec(fe2, 338, 349, 'poly', 1.4); g.xsec(fe2, 170, 180, 'poly', 1.4)
    for s in (1, -1): g.box((s * 19, 158, 62), (5, 60, 9), 'steel', .8)
    g.empty('hand_l', (0, 262, 34))
    # full stock
    st = [(-60, 98), (-66, 46), (-92, 44), (-150, 40), (-270, 6), (-276, 8), (-276, 92), (-268, 98), (-150, 104), (-80, 104)]
    g.prism(fillet(st, 7, 3), -18, 18, 'accent', 1, cham=6)
    for s in (1, -1):
        g.prism(fillet([(-140, 58), (-236, 34), (-252, 40), (-252, 60), (-150, 74)], 6, 2), s * 17, s * 19, 'accent', .9)
        g.prism(fillet([(-150, 84), (-256, 78), (-256, 90), (-156, 95)], 4, 2), s * 17, s * 20, 'poly', 1)
        for i in range(3): g.cyl((s * 19, -188 - i * 22, 54 - i * 4.8), 4.5, 1.6, 'X', 'poly', 12, .4)
    g.prism(fillet([(-275, 4), (-292, 4), (-296, 14), (-296, 88), (-290, 96), (-275, 96)], 4, 2), -19, 19, 'rubber', 1.6, cham=3)
    for i in range(7): g.box((0, -295, 18 + i * 10.6), (32, 4, 4), 'rubber', .9)
    g.plan(fillet([(-11, -258), (11, -258), (11, -112), (-11, -112)], 6, 3), 98, 105.6, 'rubber', 1.4)
    for i in range(6): g.box((0, -130 - i * 23, 105.6), (17, 12, 1.8), 'stipple', 0)
    for s in (1, -1):
        for y in (-124, -244): g.screw((s * 6.5, y, 105.6), 2.2, 1, 'steel', 'Z')
    # ghost ring + blade
    zs = 138
    g.box((0, -22, 122.5), (24, 24, 6), 'metal2', 1)
    for s in (1, -1): g.prism([(-32, 123), (-12, 123), (-17, 136), (-25, 136)], s * 9.5, s * 12.5, 'metal2', .8)
    g.lathe([(-25, 9.5), (-18, 9.5), (-18, 6.4), (-25, 6.4)], 'metal2', (0, zs), 28, closed=True)
    g.box((0, -22, 126), (7, 7, 6), 'metal2', .8)
    g.box((0, 414, 113), (10, 22, 8), 'metal2', 1); g.prism([(404, 116), (424, 116), (418, zs - .8), (412, zs - .8)], -1.6, 1.6, 'metal2', .4)
    for s in (1, -1): g.prism([(404, 114), (424, 114), (421, 134), (415, 134)], s * 7, s * 9.4, 'metal2', .7)
    g.cyl((0, 411.6, zs - 3.0), 1.9, 2.5, 'Y', 'glow', 10)
    g.empty('sight', (0, -25, zs))
    # shell carrier on the left side = mag
    g.node = 'mag'
    g.prism(fillet([(28, 58), (124, 58), (124, 100), (28, 100)], 4, 2), -23.5, -20, 'poly', .8)
    for i in range(6):
        y = 36 + i * 16
        g.lathe([(46, 9), (48, 10), (51, 10), (52, 9), (58, 9), (58.4, 9.2)], 'brass', (-32.5, y), 14, 'Z', sharp=40)
        g.lathe([(58, 9.1), (103, 9.1), (106, 7), (106, 3)], 'shell', (-32.5, y), 14, 'Z', sharp=40)
    for z in (66, 90):
        g.prism(fillet([(26, z - 5), (126, z - 5), (126, z + 5), (26, z + 5)], 2, 2), -36, -21, 'poly', 1)
        for i in range(6): g.lathe([(z - 4.6, 11), (z + 4.6, 11)], 'poly', (-32.5, 36 + i * 16), 14, 'Z')
    # bolt with handle, right
    g.node = 'bolt'
    g.xsec(rrect(29, 21, 5, 2, 1, 91), 37, 111, 'steel', .5)
    g.box((15.8, 100, 91), (1.6, 14, 12), 'metal2', .5)
    g.cyl((22, 58, 91), 4, 16, 'X', 'steel', 12); g.lathe([(28, 4), (30, 6), (42, 7.4), (45, 6.4), (45.6, 3)], 'metal2', (58, 91), 14, 'X', sharp=40)
    g.node = 'body'
    return [(T('shotgun'), -1, -44, 58, 46, 11.5, (.55, .55, .53)), (T('shotgun'), 1, -44, 58, 46, 11.5, (.55, .55, .53)),
            (T('stripe'), 1, 100, 47.5, 30, 7.5, (.55, .2, .05)), (T('num'), 1, -166, 59, 15, 12.8, (.05, .04, .03)), (T('num'), -1, -166, 59, 15, 12.8, (.05, .04, .03))]


# =====================================================================  MARKSMAN
def marksman():
    wlib.PAL['accent'].update(col=(.235, .185, .12), col2=(.285, .225, .15), wear_col=(.08, .078, .075))
    BZ = 88
    g.grip(top=46, mat='poly')
    g.guard(22, 80, 44, 12, 'accent', w=13, slope=10)
    g.trigger(47, 44, 25)
    # chassis: long angular tan body
    ch = [(-80, 72), (-84, 50), (-60, 42), (30, 42), (76, 42), (80, 26), (134, 26), (140, 32), (144, 48), (186, 50), (452, 58), (466, 68), (460, 84), (-60, 84)]
    def c():
        for i in range(6):
            for s in (1, -1): g.slot_cut((s * 25, 218 + i * 40, 71), 28, 8, 14, 'X')
            g.slot_cut((0, 226 + i * 38, 52), 26, 9, 12, 'Z')
    g.prism(ch, -24, 24, 'accent', .9, cham=5, cuts=g.cutter(c))
    for s in (1, -1):
        g.prism(fillet([(-66, 52), (16, 49), (36, 58), (36, 76), (-66, 76)], 4, 2), s * 23, s * 25.2, 'metal', .8)
        g.prism([(86, 32), (130, 32), (134, 66), (100, 74), (86, 70)], s * 23, s * 25.4, 'accent', .9)
        g.prism(ribbon([(150, 58), (184, 58), (196, 76)], 3), s * 23, s * 24.8, 'accent', .4)
    pins([(-52, 64), (26, 66), (94, 40), (150, 74), (454, 72)], 25.2, 2.8)
    selector(0, 60, 24)
    # round action, port on the right
    ac = g.cutter(lambda: g.prism(fillet([(32, 84), (120, 84), (120, 101), (32, 101)], 4, 3), 6, 50, 'dark', 0))
    g.lathe([(-72, 15), (-70, 18), (176, 18), (178, 21), (196, 21), (198, 19)], 'metal', (0, BZ), 24, cuts=ac, sharp=28)
    g.rail(-66, 170, 105, 'metal')
    g.empty('eject', (22, 76, 92))
    # fluted barrel
    fl = g.cutter(lambda: [g.rot(g.slot_cut((14.5, 520, BZ), 170, 4.6, 5, 'X'), 'Y', a * 60, (0, 0, BZ)) for a in range(6)])
    g.lathe([(190, 14.5), (420, 13.4), (700, 11.6)], 'metal2', (0, BZ), 24, cuts=fl, sharp=28)
    # big three-chamber brake
    def mc():
        for i in range(3): g.prism(fillet([(712 + i * 24, BZ - 9), (724 + i * 24, BZ - 9), (729 + i * 24, BZ + 9), (717 + i * 24, BZ + 9)], 1.5, 1), -60, 60, 'dark', 0)
        g.cyl((0, 790, BZ), 7, 40, 'Y', 'dark', 14)
    g.lathe([(690, 12.5), (692, 14), (702, 14)], 'steel', (0, BZ), 20)
    g.xsec(octo(46, 30, 9, 0, BZ), 702, 786, 'metal', 1.2, cuts=g.cutter(mc))
    g.empty('muzzle', (0, 787, BZ))
    # folded bipod
    g.box((0, 430, 50), (34, 26, 16), 'metal', 1.4)
    for s in (1, -1):
        g.cyl((s * 20, 430, 48), 8, 9, 'X', 'metal2', 14, 1)
        g.rod((s * 20, 430, 46), (s * 17, 306, 41), 5.6, 'metal', 10); g.rod((s * 17, 306, 41), (s * 16, 256, 39.4), 4.2, 'steel', 10)
        g.box((s * 16, 250, 39), (12, 18, 12), 'rubber', 2.4)
        g.cyl((s * 17.2, 312, 41.2), 7.2, 10, 'Y', 'metal2', 12, .8)
    # skeleton stock
    g.prism(fillet([(-70, 82), (-76, 50), (-110, 58), (-250, 58), (-250, 78), (-110, 82)], 3, 2), -13, 13, 'accent', 1, cham=3)
    g.prism(ribbon([(-96, 62), (-150, 22), (-250, 2)], 15), -11, 11, 'accent', 1, cham=3)
    g.prism(fillet([(-240, 100), (-240, -10), (-272, -14), (-276, -8), (-276, 98), (-272, 102)], 4, 2), -16, 16, 'accent', 1, cham=4,
            cuts=g.cutter(lambda: g.prism(fillet([(-248, 50), (-248, 14), (-264, 12), (-264, 50)], 4, 2), -40, 40, 'accent', 0)))
    g.prism(fillet([(-283, 100), (-283, -14), (-300, -16), (-304, -8), (-304, 92), (-298, 100)], 4, 2), -18, 18, 'rubber', 1.6, cham=3)
    for z in (20, 74): g.cyl((0, -279, z), 5, 10, 'Y', 'steel', 12)
    for i in range(9): g.box((0, -303, 2 + i * 11), (30, 4, 4), 'rubber', .9)
    # adjustable cheek piece
    for y in (-134, -206): g.cyl((0, y, 88), 4.4, 26, 'Z', 'steel', 12)
    g.xsec(fillet([(-15, 98), (15, 98), (17, 106), (11, 118), (-11, 118), (-17, 106)], 4, 3), -232, -108, 'poly', 1.6)
    for i in range(5): g.xsec(fillet([(-10, 117), (10, 117), (9, 119.4), (-9, 119.4)], 1, 1), -226 + i * 23, -208 + i * 23, 'stipple', 0)
    for s in (1, -1): g.box((s * 16.4, -170, 104), (2.4, 92, 3), 'rubber', 0)
    g.cyl((16, -170, 70), 7, 8, 'X', 'metal2', 14, 1)
    # magazine
    g.node = 'mag'; mag_box(87, 132, 44, -38, 28, 4, 'metal', 3, 'poly', 2)
    # bolt with turned-down handle
    g.node = 'bolt'
    g.lathe([(33, 15.6), (119, 15.6)], 'steel', (0, BZ), 20)
    g.box((13.5, 104, 92), (6, 20, 10), 'metal2', .8)
    g.cyl((0, -78, BZ), 11, 14, 'Y', 'metal2', 16, 1.4)
    g.rod((14, 42, BZ + 1), (40, 38, BZ - 14), 4.4, 'steel', 10, 3.8)
    g.lathe([(0, 3.6), (2, 6.5), (10, 9), (18, 8), (21, 4)], 'metal2', n=14, axis='Z', o=Matrix.Translation((38, 38.3, BZ - 13)) @ Vector((26, -4, -16)).to_track_quat('Z', 'Y').to_matrix().to_4x4(), sharp=40)
    g.node = 'body'
    scope(-46, 152)
    g.empty('hand_l', (0, 214, 51))
    k = (.10, .085, .065)
    return [(T('marksman'), -1, -46.5, 57.5, 40, 10, (.55, .55, .53)), (T('marksman'), 1, -46.5, 57.5, 40, 10, (.55, .55, .53)),
            (T('num'), -1, 104, 44, 20, 17, k), (T('num'), 1, 104, 44, 20, 17, k), (T('arrow'), -1, 160, 60, 8, 8, k)]


def scope(y, z, n=36):
    """Hollow tube scope, y = rear of the ocular."""
    out = [(y, 20.5), (y + 3, 22.5), (y + 42, 22.5), (y + 45, 21), (y + 60, 17), (y + 122, 17), (y + 122, 19), (y + 160, 19), (y + 160, 17), (y + 214, 17), (y + 250, 27), (y + 254, 28.5), (y + 330, 28.5), (y + 333, 30), (y + 344, 30), (y + 345, 28.5)]
    inn = [(y + 345, 27), (y + 262, 26), (y + 216, 15.4), (y + 60, 15.4), (y + 44, 18.6), (y, 19.2)]
    g.lathe(out + inn, 'metal', (0, z), n, closed=True, sharp=28)
    for i in range(5):
        a = y + 9 + i * 6.8
        g.lathe([(a, 23.2), (a + 2.4, 23.2), (a + 2.4, 21.8), (a, 21.8)], 'rubber', (0, z), n, closed=True)
    g.lathe([(y + 47, 21.4), (y + 49, 22.6), (y + 60, 22.6), (y + 62, 20.6), (y + 62, 16), (y + 47, 16)], 'metal2', (0, z), 24, closed=True, sharp=28)
    g.cyl((-17, y + 54, z + 17), 3, 12, 'X', 'metal2', 10)
    yt = y + 141
    # turrets
    for ax, s in (('Z', 1), ('X', 1), ('X', -1)):
        i = 0 if ax == 'X' else 2
        o = z if ax == 'Z' else 0
        cc = (0, yt) if ax == 'Z' else (yt, z)
        g.lathe([(o + s * 17, 13), (o + s * 24, 13), (o + s * 24, 14.6), (o + s * 26, 15), (o + s * 38, 15), (o + s * 40, 13.6)], 'metal2', cc, 20, ax, sharp=28)
        for k in range(20):
            if k % 2: continue
            a = 2 * pi * k / 20
            p = [0, 0, 0]; j = [q for q in range(3) if q != i]
            p[i] = o + s * 32; p[j[0]] = cc[0] + 15 * cos(a); p[j[1]] = cc[1] + 15 * sin(a)
            g.cyl(p, 1.3, 9, ax, 'metal2', 5)
    # rings
    for yy in (y + 88, y + 192):
        g.lathe([(yy - 9, 20.6), (yy + 9, 20.6), (yy + 9, 16), (yy - 9, 16)], 'metal', (0, z), 24, closed=True)
        g.prism([(yy - 9, z - 40), (yy + 9, z - 40), (yy + 9, z - 16.6), (yy - 9, z - 16.6)], -11, 11, 'metal', 1)
        g.box((0, yy, z - 36), (28, 22, 8), 'metal', 1)
        for s in (1, -1):
            g.box((s * 21, yy, z), (8, 18, 13), 'metal', 1)
            for q in (-5, 5): g.cyl((s * 21.4, yy + q, z + 6.4), 2.3, 2, 'Z', 'steel', 8)
        g.cyl((16, yy, z - 36), 5, 8, 'X', 'steel', 6)
    g.node = 'lens'
    g.lathe([(y + 6, 19.2), (y + 7, 19.2)], 'glass', (0, z), 24); g.lathe([(y + 336, 27.2), (y + 337, 27.2)], 'glass', (0, z), 24)
    g.node = 'body'
    g.empty('sight', (0, y, z))


# =====================================================================  PISTOL
def pistol():
    BZ = 62
    g.grip(top=40, bot=-52, mat='poly', w=31, d=49, flare=2)
    g.guard(20, 78, 37, 12, 'poly', w=13, slope=9)
    g.trigger(46, 38, 21, w=7)
    # frame with beavertail and dust cover
    fr = [(-54, 48), (-60, 42), (-52, 36), (-30, 34), (26, 32), (72, 33), (76, 30), (120, 31), (124, 36), (124, 48)]
    g.prism(fr, -14.2, 14.2, 'poly', .9, cham=2)
    for s in (1, -1):
        g.box((s * 14, 24, 41), (2.4, 34, 9), 'poly', .8)
        g.prism(fillet([(-20, 37), (2, 37), (2, 45), (-20, 45)], 2, 2), s * 14, s * 16.2, 'metal2', .7)       # stop lever
        for i in range(4): g.box((s * 16.3, -17 + i * 4, 41), (1.2, 1.6, 6), 'metal2', .3)
        g.cyl((s * 14.8, 58, 40), 3.6, 2.4, 'X', 'metal2', 12, .4)
        g.box((s * 13.8, 100, 36.5), (3, 38, 3.4), 'poly', .6)
    g.box((-16.5, 29, 24), (4, 9, 9), 'metal2', 1.2)
    pins([(12, 39), (-36, 41)], 14.6, 2)
    for i in range(3): g.box((0, 88 + i * 13, 31.2), (18, 4.6, 2.6), 'poly', .5)
    # barrel stays fixed when the slide moves
    g.lathe([(20, 9), (70, 9), (71, 7.6), (133, 7.6), (134, 6.8), (134, 5), (122, 4.8)], 'steel', (0, BZ), 18, sharp=28)
    g.cyl((0, 122.5, BZ), 5, 1, 'Y', 'dark', 12)
    g.xsec(octo(18, 22, 3, 0, 63.5), 20, 54, 'steel', .6)
    g.empty('muzzle', (0, 134, BZ)); g.empty('eject', (15, 38, 70))
    # slide
    g.node = 'bolt'
    sl = octo(28, 31, 5.5, 0, 63.5, 1)
    def c():
        g.cyl((0, 130, BZ), 8.4, 30, 'Y', 'dark', 20)
        g.xsec(rrect(19, 23, 3, 2, 0, 63), 18, 118, 'dark', 0)
        g.prism(fillet([(19, 66), (56, 66), (56, 90), (19, 90)], 1.5, 1), -5, 40, 'dark', 0)
        for i in range(6):
            for s in (1, -1): g.prism(ribbon([(-56 + i * 5.4, 50), (-50 + i * 5.4, 74)], 2.5), s * 13, s * 20, 'metal', 0)
        for i in range(4):
            for s in (1, -1): g.prism(ribbon([(94 + i * 5.4, 50), (100 + i * 5.4, 74)], 2.5), s * 13, s * 20, 'metal', 0)
        for i in range(3):
            for s in (1, -1): g.prism(ribbon([(66 + i * 8, 63), (69 + i * 8, 74)], 4), s * 6, s * 20, 'dark', 0)
        g.prism([(118, 40), (140, 40), (140, 58)], -30, 30, 'dark', 0)
        g.prism([(127, 90), (140, 90), (140, 66)], -30, 30, 'dark', 0)
    g.xsec(sl, -66, 132, 'metal', .8, cuts=g.cutter(c))
    g.xsec(octo(12, 3, 1, 0, 79.6), -40, 16, 'metal2', .4); g.xsec(octo(12, 3, 1, 0, 79.6), 60, 112, 'metal2', .4)
    g.box((0, -66.4, 62), (15, 2.4, 18), 'metal2', .8); g.cyl((0, -67.6, 66), 2.4, 1.6, 'Y', 'steel', 10)
    zs = 88
    rs = g.cutter(lambda: g.box((0, -54, zs + .5), (4.4, 30, 7), 'dark', 0))
    g.prism([(-62, 78), (-62, zs - 1), (-60, zs), (-52, zs), (-44, 80), (-44, 78)], -11, 11, 'metal2', .6, cuts=rs)
    g.prism([(114, 78), (116, zs), (120, zs), (124, 78)], -1.9, 1.9, 'metal2', .3)
    for s in (1, -1): g.cyl((s * 6, -62.1, zs - 3.4), 1.25, .8, 'Y', 'glow', 10)
    g.cyl((0, 114.6, zs - 2.6), 1.3, 2.6, 'Y', 'glow', 10)
    g.empty('sight', (0, -62, zs + .3))
    # magazine inside the grip, base plate visible
    g.node = 'mag'
    k = math.tan(radians(15))
    g.loft([[(p[0], p[1] + z * k, z) for p in rrect(22, 34, 4, 2)] for z in (-54, 26)], 'metal2', sharp=40)
    g.loft([[(p[0], p[1] + z * k, z) for p in rrect(w, d, 7, 3)] for w, d, z in ((30, 50, -64), (34, 55, -61), (34, 55, -55), (32, 52, -53))], 'poly', .6, sharp=40)
    g.node = 'body'
    g.empty('hand_l', (0, 0, 0))
    return [(T('pistol'), -1, -6, 58, 44, 10, (.55, .55, .53)), (T('pistol'), 1, -12, 50.5, 34, 7.8, (.5, .5, .48))]


for F2 in ('weapons2.py', 'weapons3.py', 'weapons4.py', 'weapons5.py'):
    if gid not in globals(): F2 = os.path.join(HERE, F2); exec(compile(open(F2, encoding='utf8').read(), F2, 'exec'))
dec = globals()[gid]()
if mode == 'shape':
    from preview import studio, shot
    g.empties and None
    for o in list(bpy.data.objects):
        if o.hide_render: bpy.data.objects.remove(o)
    for n in ('body', 'mag', 'bolt', 'lever', 'barrels', 'pump'):
        if not g.parts[n]: continue
        g.parts[n] = [join(g.parts[n], n)]; cull_hidden(g.parts[n][0])
    t = {n: sum(tris(o) for o in v) for n, v in g.parts.items()}
    print('TRIS', gid, t, sum(t.values()))
    ims = [(bpy.data.images.load(d[0], check_existing=True), *d[1:]) for d in dec]
    build_mats(ims)
    studio()
    shot(os.path.join(SCR, gid + '_shape.png'), 'l34', fast=True)
    shot(os.path.join(SCR, gid + '_shapeR.png'), 'r34', fast=True)
else:
    em = (.05, .9, .35) if gid in ('pistol', 'shotgun', 'revolver', 'lmg', 'autopistol', 'battle', 'lever', 'minigun', 'pump') else None
    finish(g, gid, OUT, res=1024 if mode == 'fast' else 2048, samples=4 if mode == 'fast' else 10, decals=dec, emissive=em)
