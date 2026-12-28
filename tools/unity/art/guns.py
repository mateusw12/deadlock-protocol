"""Armas feitas para a versão Unity: magnum, grease, sawnoff, support, silent e machete. Geometria própria, com as ferramentas de tools/blender/weapons, que ficam como estão.
Uso: python tools/unity/art/guns.py   (marcações)   e depois   blender -b --factory-startup --python tools/unity/art/guns.py -- <arma> [look|full]
Sai em tools/models/weapons/<arma>.glb (as marcas gravadas e as fotos de prova, em tools/_cache/guns); daí em diante é weapons.py, como as outras."""
import os, sys, math
ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../..')); WEB = os.path.join(ROOT, 'tools/blender/weapons'); CACHE = os.path.join(ROOT, 'tools/_cache/guns')
# Nomes inventados, como os das outras armas.
MARKS = {'magnum': ('VARN .45', 'LOT 1186-T'), 'grease': ('LODEK 9', 'SMG / LOT 0341-B  UNIT 27'), 'sawnoff': ('OSKOL 12', 'LOT 0077-C'), 'support': ('HADREK 45', 'SUPPORT / LOT 0619-R'), 'silent': ('SILIS SD', 'QUIET / LOT 0205-V'), 'machete': ('ROSSA', '')}

try: import bpy
except ImportError:
    from PIL import Image, ImageDraw, ImageFont
    os.makedirs(CACHE, exist_ok=True); F = 'C:/Windows/Fonts/'
    for k, (a, b) in MARKS.items():
        im = Image.new('RGBA', (512, 128), (255, 255, 255, 0)); d = ImageDraw.Draw(im); d.text((8, 6), a, font=ImageFont.truetype(F + 'bahnschrift.ttf', 62), fill=(255,) * 4); d.text((8, 76), b, font=ImageFont.truetype(F + 'consolab.ttf', 27), fill=(255,) * 4); im.save(f'{CACHE}/d_{k}.png')
    print('marcações', len(MARKS)); sys.exit()

# As funções e a paleta das armas da web, sem o fim do arquivo, que constrói e exporta.
_f = os.path.join(WEB, 'weapons.py'); __file__ = _f; exec(compile(open(_f, encoding='utf8').read().split("\nfor F2 in (")[0], _f, 'exec'))
for _n in ('weapons2.py', 'weapons3.py', 'weapons4.py', 'weapons5.py'): _f = os.path.join(WEB, _n); exec(compile(open(_f, encoding='utf8').read(), _f, 'exec'))
MK = lambda n: os.path.join(CACHE, f'd_{n}.png')
INK = (.55, .55, .53)


# =====================================================================  TAMANDUÁ, pistola pesada
def magnum():
    wlib.PAL['metal2'].update(col=(.27, .268, .262), col2=(.34, .338, .33), rough=.34, wear=.6, wear_col=(.60, .60, .59), brush=((60, 1800, 1800), .22))
    BZ, C = 68, 70
    g.grip(top=42, bot=-58, mat='metal', side='checker', w=33, d=52, flare=2); g.guard(20, 82, 40, 12, 'metal', w=13, slope=4); g.trigger(47, 40, 22, w=7)
    fr = [(-56, 52), (-66, 47), (-56, 39), (-30, 36), (26, 34), (74, 35), (80, 33), (146, 35), (150, 40), (150, 53)]
    g.prism(fr, -15.6, 15.6, 'metal', .9, cham=2.2, cuts=g.cutter(lambda: [g.box((s * 17, 104 + i * 13, 39), (6, 5, 4), 'dark', 0) for i in range(3) for s in (1, -1)]))
    for s in (1, -1):
        g.prism(fillet([(-24, 41), (6, 40), (10, 47), (-18, 50), (-24, 48)], 2, 2), s * 15, s * 17.8, 'metal2', .8)
        g.screw((s * 17.6, 2, 6), 2.8, s, 'steel'); g.screw((s * 17.6, -10, -38), 2.8, s, 'steel'); g.cyl((s * 16, 60, 43), 3.4, 2.6, 'X', 'metal2', 12, .4)
    for i in range(4): g.box((-18, -20 + i * 4, 45), (1.4, 1.8, 6), 'metal2', 0)
    g.box((-17.6, 30, 26), (4, 9, 9), 'metal2', 1.2); pins([(14, 42), (-38, 44)], 16, 2)
    # cão exposto, armado, e a cauda que protege a mão
    g.prism(fillet([(-62, 54), (-54, 58), (-56, 72), (-64, 82), (-74, 90), (-81, 88), (-76, 78), (-68, 68), (-68, 56)], 1.8, 2), -4, 4, 'steel', .8)
    for i in range(3): g.box((0, -79 + i * 3, 89 - i * .4), (8.6, 1.3, 2), 'steel', 0, rot=Matrix.Rotation(radians(-18), 3, 'X'))
    g.lathe([(20, 10), (84, 10), (85, 8.6), (156, 8.6), (157.4, 7.6), (157.4, 6), (146, 5.8)], 'steel', (0, BZ), 20, sharp=28); g.cyl((0, 146.5, BZ), 6, 1, 'Y', 'dark', 14); g.xsec(octo(20, 25, 3, 0, C), 20, 62, 'steel', .6)
    g.empty('muzzle', (0, 158, BZ)); g.empty('eject', (17, 42, 78))
    g.node = 'bolt'
    def c():
        g.cyl((0, 152, BZ), 9.4, 34, 'Y', 'dark', 20); g.xsec(rrect(21, 26, 3, 2, 0, C - 1), 18, 136, 'dark', 0); g.prism(fillet([(20, 73), (64, 73), (64, 100), (20, 100)], 1.5, 1), -5, 40, 'dark', 0)
        for i in range(7):
            for s in (1, -1): g.prism(ribbon([(-58 + i * 5.2, 56), (-52 + i * 5.2, 82)], 2.4), s * 15, s * 22, 'metal2', 0)
        for i in range(4):
            for s in (1, -1): g.slot_cut((s * 17, 84 + i * 15, 77), 11, 5, 9, 'X')
        g.prism([(136, 44), (160, 44), (160, 62)], -30, 30, 'dark', 0)
    g.xsec(octo(32, 35, 6.5, 0, C, 1), -68, 150, 'metal2', .9, cuts=g.cutter(c))
    g.xsec(octo(13, 3.4, 1, 0, 88), -40, 18, 'metal', 0); g.xsec(octo(13, 3.4, 1, 0, 88), 66, 128, 'metal', 0)
    for i in range(14): g.box((0, -38 + i * 4, 89.8), (12, 1.6, 1), 'metal', 0)
    zs = 98
    g.prism([(-64, 86), (-64, zs - 1), (-62, zs), (-52, zs), (-44, 90), (-44, 86)], -12, 12, 'metal', .6, cuts=g.cutter(lambda: g.box((0, -54, zs + .5), (4.6, 30, 7.6), 'dark', 0)))
    g.prism([(128, 87), (132, zs), (138, zs), (144, 87)], -2, 2, 'metal', 0)
    for s in (1, -1): g.cyl((s * 6.4, -64.1, zs - 3.6), 1.35, .8, 'Y', 'glow', 10)
    g.cyl((0, 130.6, zs - 2.9), 1.4, 2.8, 'Y', 'glow', 10); g.empty('sight', (0, -64, zs + .3))
    g.node = 'mag'; k = math.tan(radians(15))
    g.loft([[(p[0], p[1] + z * k, z) for p in rrect(24, 37, 4, 2)] for z in (-60, 28)], 'metal2', sharp=40)
    g.loft([[(p[0], p[1] + z * k, z) for p in rrect(w, d, 7, 3)] for w, d, z in ((31, 53, -71), (36, 58, -68), (36, 58, -61), (33, 54, -59))], 'poly', 0, sharp=40)
    g.node = 'body'; g.empty('hand_l', (0, 0, 0))
    return [(MK('magnum'), -1, 22, 57, 52, 13, (.05, .05, .05), 1), (MK('magnum'), 1, -30, 57, 44, 11, (.05, .05, .05), 1)]


# =====================================================================  MUTUCA, submetralhadora de tubo
def grease():
    wlib.PAL['accent'].update(col=(.082, .092, .066), col2=(.112, .124, .090), rough=.58, metal=.35, wear=1.1, wear_col=(.40, .40, .39), scratch=.55, wear_metal=.9)
    BZ, ZS = 84, 124
    g.grip(top=46, mat='poly', bot=-54); g.guard(22, 78, 44, 11, 'accent', w=16, t=2.8, slope=5); g.trigger(47, 44, 25)
    # caixa do gatilho, chapa dobrada
    g.prism(fillet([(-74, 74), (-70, 48), (-54, 42), (74, 42), (76, 34), (120, 34), (122, 74)], 3, 2), -16.5, 16.5, 'accent', 1.2, cham=2.4)
    for s in (1, -1):
        g.prism(fillet([(-58, 49), (62, 48), (62, 58), (-58, 60)], 4, 2), s * 16, s * 17.6, 'accent', 0); g.prism(ribbon([(82, 40), (114, 40), (114, 62), (82, 62)], 3), s * 16, s * 18.2, 'accent', 0)
    pins([(-60, 66), (68, 66), (30, 54), (116, 68)], 17, 3); selector(-10, 54, 17.6)
    # tubo com costura de solda e ondulações
    port = g.cutter(lambda: (g.prism(fillet([(26, 82), (92, 82), (92, 101), (26, 101)], 5, 3), 8, 60, 'dark', 0), g.prism(fillet([(-34, 88), (74, 88), (74, 95), (-34, 95)], 3.4, 2), -60, -12, 'dark', 0)))
    g.lathe([(-94, 17), (-90, 21), (-88, 21.6), (140, 21.6), (142, 20)], 'accent', (0, BZ), 32, cuts=port, sharp=30)
    for y in (-78, -66, 112, 124): g.lathe([(y - 3.4, 21.6), (y - 2, 22.9), (y + 2, 22.9), (y + 3.4, 21.6)], 'accent', (0, BZ), 32, sharp=30)
    g.xsec(rrect(6, 3, 1.4, 2, 0, BZ + 21.6), -60, 106, 'accent', 0); g.lathe([(-100, 10), (-98, 14), (-92, 17)], 'metal', (0, BZ), 24, sharp=28)
    # tampa da janela, aberta para baixo
    g.prism(fillet([(26, 70), (92, 70), (92, 80), (26, 80)], 2, 2), 21.4, 24, 'accent', 0, cham=.8); g.rod((23, 24, 80.5), (23, 94, 80.5), 2.2, 'steel', 8); g.empty('eject', (24, 58, 92))
    # porca serrilhada, camisa furada, cano
    def nut(): [g.rot(g.box((0, 154, BZ + 20.4), (3.2, 40, 3), 'dark', 0), 'Y', a * 18, (0, 0, BZ)) for a in range(20)]
    g.lathe([(140, 19), (142, 20.4), (164, 20.4), (166, 18)], 'metal', (0, BZ), 40, cuts=g.cutter(nut), sharp=30)
    def holes(): [g.rot(g.slot_cut((0, 190 + i * 24, BZ + 14), 15, 7, 10, 'Z'), 'Y', a, (0, 0, BZ)) for i in range(5) for a in (-68, -34, 0, 34, 68)]; g.cyl((0, 300, BZ), 9, 60, 'Y', 'dark', 16)
    g.lathe([(164, 15.4), (308, 15.4), (311, 14)], 'metal', (0, BZ), 28, cuts=g.cutter(holes), sharp=30)
    g.lathe([(166, 8), (330, 8), (332, 7), (332, 5), (322, 4.8)], 'steel', (0, BZ), 18, sharp=28); g.cyl((0, 322.5, BZ), 5, 1, 'Y', 'dark', 12); g.empty('muzzle', (0, 333, BZ))
    # telha de madeira
    fe = [(162, 34, 28, 73, 11), (170, 41, 36, 71, 14), (216, 43, 38, 70, 15), (258, 40, 35, 71, 14), (266, 33, 27, 74, 11)]
    def fc():
        g.cyl((0, 216, BZ), 15.6, 160, 'Y', 'dark', 24); g.box((0, 216, BZ + 17), (80, 160, 30), 'dark', 0)
        for s in (1, -1):
            for i in range(2): g.slot_cut((s * 22.4, 216, 62 + i * 9), 66, 4, 6, 'X', 'wood')
    g.loft([[(p[0], y, p[1]) for p in rrect(w, h, r, 4, 0, z)] for y, w, h, z, r in fe], 'wood', 0, sharp=40, cuts=g.cutter(fc)); pins([(216, 74)], 21, 2.6); g.empty('hand_l', (0, 214, 51))
    # coronha de arame
    for s in (1, -1):
        g.box((s * 20, -58, 70), (7, 26, 11), 'metal', 1.2); g.rod((s * 21, -40, 70), (s * 21, -262, 74), 3.7, 'steel', 10); g.screw((s * 23.6, -58, 70), 3, s)
        g.rod((s * 21, -262, 74), (s * 21, -272, 66), 3.7, 'steel', 10); g.rod((s * 21, -272, 66), (s * 14, -280, 10), 3.7, 'steel', 10)
    g.rod((-14, -280, 10), (14, -280, 10), 3.7, 'steel', 10); g.prism(fillet([(-268, 78), (-277, 78), (-287, 18), (-280, 14), (-272, 40)], 3, 2), -25, 25, 'metal', 1, cham=2, cuts=g.cutter(lambda: g.box((0, -278, 44), (34, 40, 28), 'metal', 0)))
    # mira de chapa
    g.box((0, -52, 107), (18, 28, 4), 'metal', 0); g.prism([(-62, 108), (-46, 108), (-51, ZS + 8), (-57, ZS + 8)], -10, 10, 'metal', 0, cham=1, cuts=g.cutter(lambda: g.cyl((0, -54, ZS), 3.4, 30, 'Y', 'dark', 16)))
    g.lathe([(288, 15.4), (290, 17), (302, 17), (304, 15.4)], 'metal', (0, BZ), 28, sharp=28)
    for s in (1, -1): g.prism([(286, 99), (304, 99), (301, ZS + 5), (293, ZS + 5)], s * 7.4, s * 9.6, 'metal', 0)
    g.box((0, 295, 101), (19, 16, 4), 'metal', 0); g.prism([(290, 100), (302, 100), (298, ZS - .4), (293, ZS - .4)], -1.6, 1.6, 'metal2', 0); g.cyl((0, 292.6, ZS - 3.2), 1.6, 1.4, 'Y', 'glow', 10); g.empty('sight', (0, -57, ZS))
    # carregador reto de chapa
    g.node = 'mag'; mag_box(80, 116, 42, -122, 25, 0, 'metal', 0, 'metal2', 2)
    for s in (1, -1):
        for z in range(-110, 26, 17): g.box((s * 12.6, 98, z), (1.4, 26, 3), 'metal', 0)
    g.node = 'bolt'; g.lathe([(30, 18.6), (90, 18.6)], 'steel', (0, BZ), 24); g.box((-24, 66, 91.5), (16, 8, 5.4), 'metal2', .8); g.lathe([(-44, 4.6), (-42, 6.6), (-31, 6.6), (-29, 5)], 'metal2', (66, 91.5), 14, 'X', sharp=40); g.node = 'body'
    return [(MK('grease'), -1, -52, 76, 52, 13, INK), (T('num'), 1, -64, 76, 17, 14.6, INK)]


# =====================================================================  BACAMARTE, cano duplo serrado
def sawnoff():
    wlib.PAL['wood'].update(col=(.060, .022, .010), col2=(.205, .084, .034)); wlib.PAL['checker'].update(col=(.080, .032, .014), col2=(.150, .062, .027))
    wlib.PAL['accent'].update(col=(.30, .285, .26), col2=(.42, .39, .34), rough=.40, metal=1, wear=.8, wear_col=(.60, .59, .56), dirt=.9, cloud=1.4)
    BZ, X, ZS = 76, 13.2, 100
    g.grip(top=44, mat='wood', side='checker', w=33, bot=-56, d=50, flare=5)
    # dorso do punho, que sobe até a báscula
    g.loft([[(p[0], y, p[1]) for p in rrect(w, h, r, 4, 0, z)] for y, w, h, z, r in ((-46, 12, 12, 45, 5.4), (-44, 21, 24, 47, 9), (-39, 28, 36, 51, 13), (-31, 34, 45, 56, 15), (-19, 38, 51, 62, 16), (-6, 41, 54, 66, 14))], 'wood', 0, sharp=40)
    g.guard(12, 78, 46, 12, 'metal', w=11, t=3, slope=6); g.trigger(40, 46, 25, w=5); g.trigger(56, 46, 23, w=5)
    # báscula gravada
    bx = [(-14, 90), (-18, 62), (-12, 45), (60, 42), (74, 46), (76, 58), (44, 60), (42, 93), (20, 95), (-6, 95)]
    g.prism(fillet(bx, 3, 2), -21.5, 21.5, 'accent', .9, cham=3)
    for s in (1, -1):
        g.prism(fillet([(-12, 52), (36, 50), (36, 78), (10, 86), (-12, 80)], 6, 3), s * 21, s * 23.4, 'accent', .9)
        # cães externos
        g.cyl((s * 24.4, 8, 74), 6.4, 4, 'X', 'steel', 18, .8); g.prism(fillet([(4, 73), (12, 73), (13, 86), (21, 92), (20, 98), (9, 98), (-1, 101), (-13, 108), (-17, 104), (-6, 95), (4, 88)], 2, 2), s * 22.4, s * 27.4, 'steel', .8); g.screw((s * 26.4, 8, 74), 2.6, s)
    g.cyl((0, 64, 50), 5, 45, 'X', 'steel', 16, .8); pins([(28, 56), (-6, 60)], 23.6, 2.6)
    # chave de abertura em cima, com a massa de mira da frente e a alça
    g.prism([(-12, 94), (30, 94), (30, 97), (-12, 98)], -5, 5, 'metal2', .8); g.prism(fillet([(-26, 95), (-8, 94), (-8, 98), (-26, 101)], 1.4, 2), -7, 7, 'metal2', 0)
    g.prism([(26, 93), (38, 93), (36, ZS + 1.5), (29, ZS + 1.5)], -8, 8, 'metal2', 0, cuts=g.cutter(lambda: g.box((0, 32, ZS + 2), (3.6, 30, 7), 'dark', 0)))
    # canos: peça que bascula no pino
    g.node = 'barrels'; g.origins['barrels'] = (0, 64, 50)
    def bore(): [g.cyl((s * X, 180, BZ), 9.3, 320, 'Y', 'dark', 20) for s in (1, -1)]
    for s in (1, -1): g.lathe([(44, 14.6), (100, 14.2), (140, 12.4), (318, 11.6), (319, 11)], 'metal', (s * X, BZ), 28, cuts=g.cutter(bore), sharp=30); g.cyl((s * X, 250, BZ), 9.2, 1, 'Y', 'dark', 20)
    g.xsec([(-5, BZ + 6), (5, BZ + 6), (4, BZ + 16.5), (-4, BZ + 16.5)], 44, 317, 'metal', 0); g.xsec([(-6, BZ - 13), (6, BZ - 13), (6, BZ - 4), (-6, BZ - 4)], 44, 317, 'metal', 0)
    for i in range(34): g.box((0, 48 + i * 7.8, BZ + 16.6), (7, 2.6, .9), 'metal', 0)
    g.cyl((0, 308, ZS - 4), 2.6, 8, 'Z', 'brass', 12); g.lathe([(ZS - 3.4, 2.6), (ZS - 1, 2.9), (ZS + .6, 1.4)], 'brass', (0, 308), 14, 'Z')
    g.box((0, 62, 61), (22, 34, 16), 'steel', .8)
    fe = [(82, 34, 22, 57, 8), (92, 45, 28, 58, 11), (140, 47, 30, 58, 13), (196, 42, 25, 60, 11), (206, 30, 16, 63, 7)]
    def fc():
        bore(); [g.cyl((s * X, 150, BZ), 13.4, 200, 'Y', 'dark', 24) for s in (1, -1)]; g.box((0, 150, BZ + 8), (90, 220, 18), 'dark', 0)
        for s in (1, -1): g.slot_cut((s * 24.4, 142, 60), 74, 4.4, 6, 'X', 'wood')
    g.loft([[(p[0], y, p[1]) for p in rrect(w, h, r, 4, 0, z)] for y, w, h, z, r in fe], 'wood', 0, sharp=40, cuts=g.cutter(fc)); g.cyl((0, 150, 43.4), 6, 2.6, 'Z', 'steel', 16, .8)
    # dois cartuchos
    g.node = 'mag'
    for s in (1, -1): g.lathe([(42.6, 9), (43, 10.8), (45.6, 10.8), (46.4, 9), (58, 9)], 'brass', (s * X, BZ), 18, sharp=40); g.lathe([(58, 9.1), (104, 9.1), (107, 7), (107, 3)], 'shell', (s * X, BZ), 18, sharp=40); g.cyl((s * X, 42.5, BZ), 2.8, .8, 'Y', 'steel', 10)
    g.node = 'body'; g.empty('sight', (0, 30, ZS + .4)); g.empty('muzzle', (0, 320, BZ)); g.empty('eject', (0, 40, 92)); g.empty('hand_l', (0, 0, 0))
    e = (.045, .04, .035)
    return [(T('engrave'), -1, -11, 52, 50, 20.5, e, 1), (T('engrave'), 1, -11, 52, 50, 20.5, e, 1), (MK('sawnoff'), -1, 212, 71, 48, 12, INK)]


# =====================================================================  QUEIXADA, fuzil de apoio
def support():
    wlib.PAL['accent'].update(col=(.150, .118, .076), col2=(.192, .152, .100), rough=.64, metal=0, wear=.6, wear_col=(.07, .06, .05), scratch=.3)
    BZ, ZS = 86, 150
    g.grip(top=46, mat='accent', side='stipple'); g.guard(22, 80, 44, 11, 'metal', w=15, slope=8); g.trigger(47, 44, 25)
    low = [(-84, 74), (-84, 54), (-68, 43), (78, 42), (82, 26), (88, 22), (138, 28), (142, 34), (140, 74)]
    g.prism(low, -19.5, 19.5, 'metal', .9, cham=2)
    port = g.cutter(lambda: (g.prism(fillet([(40, 78), (106, 78), (106, 99), (40, 99)], 3, 2), 12, 50, 'dark', 0), g.prism(fillet([(20, 88), (112, 88), (112, 95), (20, 95)], 3.4, 2), -50, -16, 'dark', 0)))
    g.xsec(octo(46, 50, 10, 0, 90, 4), -88, 150, 'metal', 1, cuts=port)
    for s in (1, -1):
        g.prism(fillet([(88, 30), (134, 35), (133, 66), (88, 64)], 5, 2), s * 19, s * 21.4, 'metal', .9)
        for i in range(4): g.prism(ribbon([(96 + i * 9, 38), (99 + i * 9, 58)], 3), s * 21, s * 22.8, 'metal', 0)
        g.prism(fillet([(-74, 52), (10, 49), (20, 58), (12, 68), (-74, 70)], 4, 2), s * 19, s * 21.2, 'metal2', .8); g.prism(fillet([(-80, 80), (28, 80), (28, 98), (-80, 98)], 4, 2), s * 22.4, s * 24.2, 'metal', 0)
    pins([(-64, 61), (4, 58), (78, 62), (134, 70)], 21.4, 3); selector(-24, 59, 21.4); g.empty('eject', (24, 72, 90))
    g.rail(-82, 146, 114, 'metal')
    # guarda-mão ventilado, claro, com calha embaixo
    def hc():
        for i in range(6):
            for s in (1, -1): g.prism(fillet([(168 + i * 33, 78), (186 + i * 33, 78), (194 + i * 33, 96), (176 + i * 33, 96)], 3, 2), s * 16, s * 50, 'dark', 0)
            g.slot_cut((0, 180 + i * 33, 115), 20, 9, 14, 'Z')
        g.cyl((0, 260, BZ), 17, 260, 'Y', 'dark', 20)
    g.xsec(octo(50, 60, 12, 0, 84, 14), 150, 372, 'accent', 1, cuts=g.cutter(hc)); g.xsec(octo(53, 63, 13, 0, 84, 15), 148, 162, 'metal', 1); g.xsec(octo(53, 63, 13, 0, 84, 15), 362, 376, 'metal', 1)
    g.rail(176, 352, 54, 'metal', up=-1); g.empty('hand_l', (0, 250, 47))
    # cano pesado canelado, bloco de gás, alça de transporte dobrada
    fl = g.cutter(lambda: [g.rot(g.slot_cut((0, 540, BZ + 13.8), 90, 5, 6, 'Z'), 'Y', a * 45, (0, 0, BZ)) for a in range(8)])
    g.lathe([(150, 14), (470, 14), (472, 13.4), (606, 12.6), (608, 11)], 'metal2', (0, BZ), 24, cuts=fl, sharp=28)
    g.lathe([(374, 7.4), (452, 7.4), (454, 5)], 'steel', (0, 62), 14); g.xsec(fillet([(-13, 52), (13, 52), (17, 64), (16, 98), (9, 108), (-9, 108), (-16, 98), (-17, 64)], 3, 2), 446, 476, 'metal', 1); pins([(461, 72), (461, 98)], 16.4, 2.8)
    for y in (196, 300): g.rod((14, y, 110), (34, y, 124), 4, 'metal2', 8)
    g.lathe([(184, 6), (186, 8.6), (312, 8.6), (314, 6)], 'poly', (36, 126), 12, sharp=40); [g.lathe([(200 + i * 15, 9.4), (206 + i * 15, 9.4)], 'poly', (36, 126), 12) for i in range(7)]
    mc = g.cutter(lambda: [g.rot(g.slot_cut((15, 634, BZ), 34, 5.4, 10, 'X'), 'Y', a * 72 + 18, (0, 0, BZ)) for a in range(5)] + [g.cyl((0, 660, BZ), 6.6, 26, 'Y', 'dark', 14)])
    g.lathe([(602, 13), (604, 15), (612, 15), (616, 13.4), (656, 15), (660, 13.6)], 'steel', (0, BZ), 24, cuts=mc, sharp=28); g.empty('muzzle', (0, 661, BZ))
    # mira de ferro: abertura protegida e poste com arco
    g.box((0, -44, 125), (28, 28, 7), 'metal2', 1); [g.prism([(-56, 126), (-32, 126), (-37, ZS + 5), (-50, ZS + 5)], s * 12.6, s * 15.4, 'metal2', 0) for s in (1, -1)]
    g.lathe([(-48, 10), (-41, 10), (-41, 7.2), (-48, 7.2)], 'metal2', (0, ZS), 28, closed=True); g.box((0, -44.5, 134), (7, 6, 13), 'metal2', 0); [g.cyl((s * 17, -44, 134), 5.2, 5, 'X', 'steel', 12, .6) for s in (1, -1)]
    g.prism([(448, 106), (474, 106), (468, ZS - 15), (454, ZS - 15)], -6, 6, 'metal2', 0); g.lathe([(454, 14.6), (468, 14.6), (468, 12), (454, 12)], 'metal2', (0, ZS), 24, closed=True)
    g.box((0, 461, ZS - 7.8), (2.6, 4, 14), 'metal2', 0); g.cyl((0, 458.6, ZS - 3.3), 1.7, 1.4, 'Y', 'glow', 10); g.empty('sight', (0, -48, ZS))
    # coronha fixa, vazada, com apoio de rosto
    st = [(-82, 104), (-86, 56), (-116, 54), (-160, 34), (-214, 4), (-282, -6), (-288, -2), (-288, 104), (-280, 112), (-104, 112)]
    g.prism(st, -17.5, 17.5, 'accent', 1, cham=6, cuts=g.cutter(lambda: g.prism(fillet([(-150, 64), (-206, 30), (-256, 22), (-256, 64)], 9, 3), -50, 50, 'accent', 0)))
    g.xsec(fillet([(-15, 108), (15, 108), (17, 114), (10, 122), (-10, 122), (-17, 114)], 4, 3), -262, -138, 'poly', 1.2)
    for s in (1, -1): g.prism(fillet([(-148, 78), (-272, 78), (-272, 98), (-154, 98)], 5, 2), s * 16.6, s * 19.2, 'accent', .9); [g.box((s * 19.4, -258 + i * 8, 88), (1.4, 3, 13), 'accent', 0) for i in range(5)]
    g.prism(fillet([(-287, -10), (-304, -10), (-309, 0), (-309, 104), (-303, 112), (-287, 112)], 4, 2), -19, 19, 'rubber', 1.6, cham=3); [g.box((0, -308, 4 + i * 11), (32, 4, 4.4), 'rubber', 0) for i in range(9)]
    # carregador longo de quarenta e cinco, com janela
    g.node = 'mag'
    def yo(z): t = (44 - z) / 200; return 44 * t * t
    zz = [44 - 200 * i / 11 for i in range(12)]
    g.prism([(130 + yo(z), z) for z in zz] + [(88 + yo(z), z) for z in zz[::-1]], -13.5, 13.5, 'poly', .8, cham=2.4)
    for s in (1, -1):
        for o in (-12, 12): g.prism(ribbon([(109 + o + yo(z), z) for z in zz[2:-1]], 4), s * 13, s * 15, 'poly', 0)
        for i in range(7): z = 4 - i * 21; g.cyl((s * 13.8, 109 + yo(z), z), 3.2, 1.6, 'X', 'brass' if i % 2 else 'dark', 10)
    y = yo(-156); g.prism([(83 + y, -152), (134 + y, -156), (136 + y, -166), (85 + y, -162)], -16, 16, 'poly', .9, cham=1.5)
    g.node = 'bolt'; g.xsec(rrect(30, 22, 4, 2, 4, 89), 41, 105, 'steel', .5); g.box((-25, 104, 91.5), (14, 9, 5.6), 'metal2', .8); g.lathe([(-44, 4.6), (-42, 6.8), (-32, 6.8), (-30, 5)], 'metal2', (104, 91.5), 14, 'X', sharp=40); g.node = 'body'
    return [(MK('support'), -1, -64, 82.5, 52, 13, INK), (MK('support'), 1, -64, 82.5, 52, 13, INK), (T('num'), -1, -204, 81, 16, 13.6, (.05, .04, .03)), (T('num'), 1, -204, 81, 16, 13.6, (.05, .04, .03))]


# =====================================================================  CORAL, submetralhadora silenciada
def silent():
    wlib.PAL['accent'].update(col=(.048, .050, .054), col2=(.066, .068, .072), rough=.62, metal=0, wear=.5, wear_col=(.16, .16, .16), scratch=.25)
    wlib.PAL['paint'].update(col=(.42, .028, .018), col2=(.36, .022, .014), rough=.46, wear=.8, wear_col=(.10, .10, .10)); wlib.PAL['bone'] = dict(col=(.62, .56, .44), col2=(.54, .48, .37), rough=.5, metal=0, wear=.8, wear_col=(.10, .10, .10), scratch=.3)
    BZ, RT = 80, 107
    g.grip(top=44, mat='accent'); g.guard(22, 76, 42, 11, 'accent', w=14, slope=7); g.trigger(47, 42, 24)
    # corpo arredondado, estreito
    sec = fillet([(-15, 58), (15, 58), (19, 66), (19, 96), (11, 107), (-11, 107), (-19, 96), (-19, 66)], 6, 3)
    port = g.cutter(lambda: (g.prism(fillet([(24, 74), (80, 74), (80, 93), (24, 93)], 4, 3), 10, 50, 'dark', 0), g.prism(fillet([(34, 91), (118, 91), (118, 97.6), (34, 97.6)], 3.2, 2), -50, -12, 'dark', 0)))
    g.xsec(sec, -84, 132, 'metal', .9, cuts=port)
    g.prism(fillet([(-80, 64), (-78, 48), (-58, 41), (72, 40), (76, 26), (112, 20), (118, 26), (118, 64)], 4, 2), -17, 17, 'accent', 1, cham=3)
    for s in (1, -1):
        g.prism(fillet([(-66, 47), (8, 46), (16, 53), (8, 60), (-66, 60)], 4, 2), s * 16.6, s * 18.6, 'stipple', 0); g.prism(ribbon([(82, 30), (110, 26), (111, 52), (84, 55)], 3), s * 16.6, s * 18.8, 'accent', 0); g.prism(ribbon([(-78, 82), (16, 82)], 3), s * 18, s * 20, 'metal2', 0)
    pins([(-68, 54), (66, 54), (112, 60), (-72, 92)], 18.8, 2.6); selector(-10, 53, 18.6); g.empty('eject', (21, 52, 84)); g.rail(-74, 120, RT - 1, 'metal')
    # silenciador grosso, com os anéis de coral
    g.lathe([(130, 21), (136, 24.4), (140, 25), (408, 25), (412, 23.6), (414, 20), (414, 7), (404, 6.4)], 'metal', (0, BZ), 36, sharp=28); g.cyl((0, 404.5, BZ), 6.6, 1, 'Y', 'dark', 16)
    for y, w, m in ((282, 13, 'paint'), (293, 4, 'bone'), (301, 7, 'accent'), (309, 4, 'bone'), (320, 13, 'paint')): g.lathe([(y - w / 2, 25.1), (y - w / 2 + .5, 25.7), (y + w / 2 - .5, 25.7), (y + w / 2, 25.1)], m, (0, BZ), 36, sharp=50)
    for y in (344, 356, 368, 380, 392): g.lathe([(y - 3, 25), (y - 2, 26.2), (y + 2, 26.2), (y + 3, 25)], 'metal', (0, BZ), 36, sharp=28)
    for a in range(4): an = a * pi / 2 + pi / 4; g.cyl((14 * cos(an), 414, BZ + 14 * sin(an)), 2.2, 1.4, 'Y', 'dark', 10)
    g.empty('muzzle', (0, 415, BZ))
    # telha de polímero sob o silenciador
    def fc():
        g.cyl((0, 200, BZ), 25.2, 200, 'Y', 'dark', 36); g.box((0, 200, BZ + 22), (90, 200, 40), 'dark', 0)
        for s in (1, -1): [g.slot_cut((s * 29, 160 + i * 26, 66), 17, 5, 8, 'X', 'accent') for i in range(4)]
    fe = [(134, 46, 40, 64, 14), (142, 56, 50, 64, 18), (200, 57, 52, 63, 19), (258, 54, 48, 65, 18), (268, 44, 38, 66, 13)]
    g.loft([[(p[0], y, p[1]) for p in rrect(w, h, r, 4, 0, z)] for y, w, h, z, r in fe], 'accent', 0, sharp=40, cuts=g.cutter(fc)); [g.box((0, 158 + i * 12, 37.4), (26, 5, 2.4), 'stipple', 0) for i in range(8)]; g.empty('hand_l', (0, 196, 37))
    # coronha de tubo com soleira
    g.xsec(sec, -92, -84, 'metal2', 1); g.lathe([(-90, 13), (-98, 13), (-100, 10.6), (-226, 10.6)], 'metal', (0, 84), 20, sharp=28); g.xsec(rrect(26, 32, 10, 4, 0, 85), -214, -118, 'accent', 1.2)
    g.prism(fillet([(-196, 104), (-198, 62), (-214, 24), (-226, 14), (-236, 16), (-236, 104), (-228, 108)], 5, 3), -14, 14, 'accent', 1.2, cham=4, cuts=g.cutter(lambda: g.prism(fillet([(-206, 60), (-218, 34), (-227, 34), (-227, 60)], 4, 2), -40, 40, 'accent', 0)))
    g.prism(fillet([(-235, 12), (-247, 13), (-251, 22), (-251, 98), (-246, 108), (-235, 108)], 4, 2), -16, 16, 'rubber', 1.4, cham=3); [g.box((0, -250.4, 24 + i * 11), (26, 3, 4.4), 'rubber', 0) for i in range(8)]
    # carregador curvo
    g.node = 'mag'; mag_box(80, 110, 40, -118, 23, 30, 'metal', 5, 'poly', 7)
    g.node = 'bolt'; g.xsec(rrect(28, 19, 4, 2, 2, 84), 25, 86, 'steel', .5); [g.box((16.6, 34 + i * 5, 84), (1.4, 2.4, 14), 'steel', 0) for i in range(3)]; g.box((-22, 108, 94.4), (14, 9, 5.2), 'metal2', .8); g.lathe([(-40, 4.4), (-38, 6.4), (-29, 6.4), (-27, 5)], 'metal2', (108, 94.4), 14, 'X', sharp=40); g.node = 'body'
    reflex(4, RT + 7.5)
    return [(MK('silent'), -1, -72, 66, 48, 12, INK), (MK('silent'), 1, -72, 66, 48, 12, INK)]


# =====================================================================  TERÇADO, facão
def machete():
    wlib.PAL['blade'].update(col=(.20, .20, .20), col2=(.29, .287, .28), rough=.50, dirt=.5, dirt_col=(.16, .075, .032), scratch=.9, wear=.9, cloud=.7); wlib.PAL['ground'].update(col=(.52, .52, .52), col2=(.62, .62, .615))
    a = radians(24); U, V = Vector((cos(a), sin(a))), Vector((-sin(a), cos(a))); O = Vector((35, 37)); W = lambda u, v: tuple(O + U * u + V * v); L, nb = 430, 5
    sm = lambda t: max(0, min(1, t)) ** 2 * (3 - 2 * max(0, min(1, t)))
    us = [0, 8, 16, 24, 32, 40, 50, 62] + [80 + i * 20 for i in range(13)] + [334, 348, 362, 374, 386, 396, 405, 413, 420, 426, L]
    def ve(u):
        v = -12 - 3 * sm((u - 20) / 20) - 20 * sm((u - 60) / 250) ** 1.2; return v + (62 * ((u - 340) / 90) ** 2.5 if u > 340 else 0)
    def vs(u): return 12 + 2.4 * sm((u - 10) / 40) + 15 * sm((u - 210) / 220) ** 1.3
    E, S = [W(u, ve(u)) for u in us], [W(u, max(vs(u), ve(u) + 1.2)) for u in us]
    th = lambda i: 1.75 - .55 * us[i] / L; gr = lambda i: .02 if us[i] < 30 else .02 + .20 * sm((us[i] - 28) / 20); fu = lambda i: .001
    b, _ = blade(E, S, th, gr, fu, None, nb); grind_faces(b, E, S, gr, nb)
    # guarda curta e cabo de duas talas de madeira, com três rebites de latão e tira de couro
    g.prism(fillet([W(-7, 16), W(0, 17), W(2, 12), W(2, -13), W(0, -19), W(-6, -18), W(-7, -10)], 2.4, 3), -8.5, 8.5, 'metal2', 1, cham=2)
    C = spline([W(-5, 0), (22, 28), (9, 11), (-6, -5), (-21, -21), (-37, -39), (-48, -54)], 6); n = len(C)
    def ring(i, hh, ww):
        c = C[i]; d = (C[min(i + 1, n - 1)] - C[max(i - 1, 0)]).normalized(); nn = Vector((-d.y, d.x)); return [(ww * cos(q) * (1 - .12 * abs(sin(2 * q))), *(c + nn * hh * sin(q))) for q in [2 * pi * k / 22 for k in range(22)]]
    H = lambda t: 11.6 + 2.0 * math.sin(t * math.pi) - 1.6 * math.exp(-((t - .13) / .08) ** 2) + 5.4 * sm((t - .82) / .16); B = lambda t: 9.4 + 1.8 * math.sin(t * math.pi) + .8 * sm((t - .85) / .15)
    g.loft([ring(i, H(i / (n - 1)), B(i / (n - 1))) for i in range(n)], 'wood', sharp=60); g.loft([ring(i, H(i / (n - 1)) + .7, 1.7) for i in range(n)], 'blade', sharp=40)
    for i in (9, 18, 27):
        for s in (1, -1): x = B(i / (n - 1)); g.cyl((s * (x - .2), C[i].x, C[i].y), 3.4, 2, 'X', 'brass', 14, .5)
    q = C[-2]; g.lathe([(-10.8, 5.2), (-10.8, 7), (10.8, 7), (10.8, 5.2)], 'brass', (q.x, q.y), 16, 'X', closed=True, sharp=40)
    g.empty('muzzle', (0, *W(L, (ve(L) + vs(L)) / 2))); p = W(66, -6)
    return [(MK('machete'), -1, p[0], p[1] + 6, 40, 10, (.03, .03, .03), 1), (MK('machete'), 1, p[0], p[1] + 6, 40, 10, (.03, .03, .03), 1)]


def look():
    """Foto rápida, no Workbench, só para conferir a forma."""
    from preview import bounds
    for o in list(bpy.data.objects):
        if o.hide_render: bpy.data.objects.remove(o)
    print('TRIS', gid, {n: sum(tris(o) for o in v) for n, v in g.parts.items() if v})
    for n, m in wlib._mats.items(): d = {**wlib.DEFAULT, **wlib.PAL.get(n, {})}; c = d['col2'] or d['col']; m.diffuse_color = (*[min(1, x * 2.2) for x in c[:3]], 1)
    sc = bpy.context.scene; sc.render.engine = 'BLENDER_WORKBENCH'; s = sc.display.shading; s.light = 'STUDIO'; s.color_type = 'MATERIAL'; s.show_cavity = True; s.cavity_type = 'BOTH'; s.show_shadows = True; s.show_object_outline = True; sc.view_settings.view_transform = 'Standard'
    sc.world = bpy.data.worlds.new('w'); s.background_type = 'VIEWPORT'; s.background_color = (.42, .44, .47); sc.render.resolution_x, sc.render.resolution_y = 1100, 520; lo, hi = bounds(); mid = (lo + hi) / 2; size = (hi - lo).length
    for v, d in (('l', (-1, -.12, .1)), ('r34', (1, .7, .45)), ('l34', (-1, -.8, .5))):
        c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); bpy.context.collection.objects.link(c); c.data.type = 'ORTHO'; c.data.ortho_scale = size * (1.04 if v == 'l' else .98); d = Vector(d).normalized(); c.location = mid + d * 3; c.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler(); sc.camera = c
        sc.render.filepath = f'{CACHE}/{gid}_{v}.png'; bpy.ops.render.render(write_still=True)


dec = globals()[gid]()
if mode == 'look': look()
else: finish(g, gid, os.path.join(ROOT, 'tools/models/weapons', gid + '.glb'), res=2048, samples=8, decals=dec, emissive=(.05, .9, .35) if gid in ('magnum', 'grease', 'support') else None)
