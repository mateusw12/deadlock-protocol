"""Objetos de escritório, espera e copa, feitos na oficina de forge.py: máquina de refrigerante, banco de espera, cadeira de escritório,
computador e geladeira, cada um novo, usado e destruído. Marcas inventadas (BRUMEL, GELIM). Fotos de ferrugem e de trama: Poly Haven, CC0.
Uso:
  python -I tools/unity/art/furniture.py build [ids...]
  python -I tools/unity/art/furniture.py preview <pasta> [ids...]   (fotos rápidas, sem gravar no projeto)"""
import json, math, sys
from pathlib import Path
import numpy as np

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import forge
from forge import Atlas, Build, Image, ImageDraw, MAN, MODELS, curve, font, noise, parts_of, photo, render, rgb, smooth, spin, unit
from scipy.ndimage import gaussian_filter

RUST, RUST2, WEAVE = 'ph/tex/rusty_metal_02_c_1k.jpg', 'ph/tex/rust_coarse_01_c_1k.jpg', 'chars/tex/denim_fabric_04_diff.jpg'
DARK, STEEL, ZINC = rgb(0x24282a), np.array((.60, .61, .61)), np.array((.52, .53, .52))
# O que quebra novo mantém a tinta de novo, e amassa com menos ferrugem e sujeira.
FRESH = False
def hue(V): return '' if FRESH else V


LOOKS = {'fresh': dict(wear=.6, rust=.2, dirt=.45), '': dict(wear=.06, rust=0, dirt=.10), 'used': dict(wear=.55, rust=.35, dirt=.55), 'broken': dict(wear=1, rust=.9, dirt=1)}


# ---------------------------------------------------------------- desgaste
def rust(c, m):
    col = photo(RUST, c.S, c.T, .5)*.8+photo(RUST2, c.S, c.T, .3)*.25; c.blend(m, col, .88, .05, .00012)


def chips(c, k=1.0, under=(.42, .42, .41), metal=.7, open_=.35):
    """Tinta lascada nas quinas e em pontos soltos, com ferrugem em volta; riscos finos."""
    w = c.look['wear']*k
    if w <= 0: return
    n, n2 = noise(c.P, 90, c.seed % 7, 3), noise(c.P, 11, 3, 3); lim = .0065*w*smooth(.34, .7, n2); m = (1-smooth(lim*.75, lim+.0006, c.E+(n-.5)*.005))*(lim > .0003); m = np.maximum(m, smooth(.80-.05*w, .815-.05*w, noise(c.P, 42, 5, 3)*.75+n2*.25)*open_*3*(w > .3)); m = np.clip(m, 0, 1); px = max(1, .006*c.S.shape[1]/c.w)
    if c.look['rust']: halo = np.clip(gaussian_filter(m, px)*2.2, 0, 1)*smooth(.35, .6, noise(c.P, 30, 8, 3)); rust(c, halo*c.look['rust'])
    c.blend(m, under, .5, metal, -.00025)
    if c.look['rust']: rust(c, m*smooth(.45, .6, noise(c.P, 24, 9, 3))*c.look['rust'])
    s = c.strokes(c.w*c.tall*70*w, .16, .0009); c.blend(s*.5, c.col*.55+.3, .6, None, -.00008)


def grime(c, k=1.0, floor=True, tone=(.15, .125, .095)):
    """Sujeira nos cantos, escorrida na vertical, subindo do chão e pó em cima."""
    d = c.look['dirt']*k
    if d <= 0: return
    n = noise(c.P, 13, 21, 4); side = 1-np.abs(c.N[..., 1]); m = smooth(.82, .35, c.ao+(n-.5)*.45)*.8
    m = np.maximum(m, smooth(.56, .85, noise(c.P, (38, 2.2, 38), 31, 3))*side*.55*smooth(.3, .6, noise(c.P, 3, 4, 2)))
    if floor: m = np.maximum(m, smooth(.30, .0, c.P[..., 1]+(n-.5)*.28)*.75)
    c.blend(np.clip(m*d, 0, .92), tone, .9, 0); top = smooth(.75, .95, c.N[..., 1])*(.35+.65*n)*d*.55; c.blend(top, (.42, .39, .34), .95, 0)


def enamel(col, rough=.36, k=1.0, floor=True, dirt=1.0, metal=.7):
    """Chapa pintada."""
    col = np.asarray(col, np.float32)
    def f(c): n = noise(c.P, 5, 2, 3); c.base(col, rough); c.col = c.col*(.95+.1*n)[..., None]; c.rough += (n-.5)*.1+.12*c.look['wear']; c.h += noise(c.P, 420, 6, 2)*.00003; chips(c, k, metal=metal); grime(c, dirt, floor)
    return f


def plastic(col, rough=.55, floor=False, dirt=1.0, grain=.00005):
    col = np.asarray(col, np.float32)
    def f(c): c.base(col*(1+.25*c.look['dirt']*(0.5-col.mean())), rough); c.col = c.col*(.96+.08*noise(c.P, 9, 2, 3))[..., None]; c.h += noise(c.P, 900, 6, 2)*grain; s = c.strokes(c.w*c.tall*60*c.look['wear'], .09, .0007); c.blend(s*.35, c.col*.6+.22, .7, None, -.00005); rub = (1-smooth(0, .003, c.E+(noise(c.P, 70, 1, 3)-.5)*.004))*c.look['wear']*.5; c.blend(rub, c.col*.7+.15, rough+.1); grime(c, dirt, floor)
    return f


def steel(tone=STEEL, rough=.4, axis=0, metal=.8, floor=True, k=1.0):
    """Aço escovado; axis: direção do risco no painel (0 deitado, 1 em pé)."""
    def f(c):
        q = np.stack([c.S*(4 if axis == 0 else 700), c.T*(700 if axis == 0 else 4), c.S*0+c.seed % 91], -1); n = noise(q, 1, 3, 2); c.base(tone, rough, metal); c.col = c.col*(.9+.2*n)[..., None]; c.rough += (n-.5)*.14+.1*c.look['wear']; c.h += n*.00002
        s = c.strokes(c.w*c.tall*60*c.look['wear']*k, .12, .0008); c.blend(s*.4, (.75, .75, .74), .5)
        if c.look['rust']: rust(c, smooth(.66-.16*c.look['rust'], .76-.1*c.look['rust'], noise(c.P, 15, 12, 4)*.8+.2*(1-c.ao))*c.look['rust'])
        grime(c, .8, floor)
    return f


def screws(c, at, r=.0042):
    """Parafusos de fenda cruzada, com a sombra da arruela."""
    for x, y in at:
        d = np.hypot(c.S-x, c.T-y); c.blend((1-smooth(r, r*1.7, d))*.55, c.col*.35); m = c.disc(x, y, r); c.blend(m, (.50, .50, .49), .4, .7, .0007); a = c.rng.uniform(0, 3.1); u, v = (c.S-x)*math.cos(a)+(c.T-y)*math.sin(a), (c.T-y)*math.cos(a)-(c.S-x)*math.sin(a); c.blend(m*(np.minimum(np.abs(u), np.abs(v)) < r*.2)*(d < r*.68), (.04, .04, .04), .8, 0, -.0008)
        if c.look['rust']: rust(c, (1-smooth(r*.6, r*2.6, d))*c.look['rust']*.7*smooth(.3, .6, noise(c.P, 60, 4, 2)))


def seam(c, lines, w=.0014):
    """Juntas de chapa: sulco escuro entre dois pontos."""
    for x0, y0, x1, y1 in lines: v = np.array((x1-x0, y1-y0)); L = v@v; t = np.clip(((c.S-x0)*v[0]+(c.T-y0)*v[1])/L, 0, 1); d = np.hypot(c.S-x0-t*v[0], c.T-y0-t*v[1]); c.blend((1-smooth(w*.5, w*1.1, d)), (.02, .02, .02), .9, 0, -.0012); c.blend((1-smooth(w, w*7, d))*(.12+.5*c.look['dirt']), c.col*.45)


def case_paint(col):
    """Lateral de máquina: almofada estampada, parafusos e respiro embaixo."""
    base = enamel(col, .38)
    def f(c):
        base(c)
        if c.key.split('/')[-1] in 'Xx': m = c.round(.05, .30, c.w-.05, c.tall-.06, .03, .004); c.h -= m*.004; c.blend(np.clip(m*(1-m)*4, 0, 1)*.25, c.col*.6); v = smooth(.0035, .0045, np.abs((c.T % .018)-.009)); c.blend(c.rect(.16, .09, c.w-.16, .225)*(1-v), (.012, .012, .012), .9, 0, -.003); screws(c, [(x, y) for x in (.022, c.w-.022) for y in (.05, .62, 1.2, c.tall-.03)])
    return f


def rubber(c): c.base((.055, .055, .055), .85); c.h += noise(c.P, 300, 1, 2)*.00005; grime(c, .8)
def dark(c): c.base((.03, .032, .034), .8)
def plain(col, rough=.5, metal=0.0): return lambda c: c.base(col, rough, metal)


def text(s, size, fill, face='arialbd.ttf', pad=8, tight=0):
    f = font(size, face); b = f.getbbox(s); im = Image.new('RGBA', (b[2]-b[0]+pad*2, b[3]-b[1]+pad*2)); ImageDraw.Draw(im).text((pad-b[0], pad-b[1]), s, font=f, fill=fill); return im


def put(im, t, x, y, w=None, h=None):
    """Cola `t` com o centro em (x, y), na largura ou altura pedida."""
    k = w/t.width if w else h/t.height; t = t.resize((max(1, round(t.width*k)), max(1, round(t.height*k))), Image.LANCZOS); im.alpha_composite(t, (round(x-t.width/2), round(y-t.height/2)))


def hexa(c, a=255): c = np.clip(np.asarray(c)*255, 0, 255).astype(int); return (int(c[0]), int(c[1]), int(c[2]), a)


# ---------------------------------------------------------------- máquina de refrigerante
SHOP = {'': (rgb(0x1f4a3c), rgb(0xe4dcc4), rgb(0x9a2f34)), 'used': (rgb(0x6f2228), rgb(0xd8cba8), rgb(0x2a2624)), 'broken': (rgb(0x6f2228), rgb(0xcbbd98), rgb(0x2a2624))}


def front_art(V):
    """Arte da porta, 1,0 x 1,81 m: onda clara, bolhas, marca em cima e de lado."""
    body, cream, accent = SHOP[hue(V)]; W, H = 1100, 1991; im = Image.new('RGBA', (W, H), hexa(body)); d = ImageDraw.Draw(im); x = np.linspace(0, W, 90); r = np.random.default_rng(4)
    for off, c in ((0, hexa(accent)), (34, hexa(cream)), (150, hexa(body*.72))): y = 1430+off+70*np.sin(x/W*5.2+.6)+x*.10; d.polygon([*zip(x, y), (W, H), (0, H)], fill=c)
    for _ in range(70): a, b, q = r.uniform(0, W), r.uniform(1640, H-40), r.uniform(4, 26); d.ellipse((a-q, b-q, a+q, b+q), outline=hexa(cream*.8, 150), width=3)
    d.rectangle((0, 0, W, 232), fill=hexa(cream)); d.rectangle((0, 232, W, 246), fill=hexa(accent)); put(im, text('BRUMEL', 300, hexa(body), 'ariblk.ttf'), 430, 88, h=112); put(im, text('refrigerantes bem gelados', 80, hexa(accent), 'ariali.ttf'), 430, 170, h=32); d.ellipse((860, 24, 1040, 204), fill=hexa(body)); put(im, text('B', 300, hexa(cream), 'ariblk.ttf'), 950, 114, h=128)
    # Adesivos de serviço na coluna, entre o comando e a onda.
    d.rounded_rectangle((846, 1316, 1046, 1436), 10, fill=hexa(cream)); d.polygon([(876, 1416), (916, 1338), (956, 1416)], fill=(200, 160, 30, 255)); put(im, text('!', 90, (30, 30, 28, 255)), 916, 1386, h=44); [put(im, text(t, 60, (40, 38, 36, 255), 'arial.ttf'), 1002, 1348+i*26, h=14) for i, t in enumerate(('não', 'incline', 'a máquina'))]; return im


def door_paint(V):
    def f(c):
        enamel(SHOP[hue(V)][0], .34, 0, dirt=0)(c)
        if not c.key.endswith('/Z'): chips(c); grime(c); return
        col, a = c.image(front_art(V), 0, 0, c.w, c.tall); fade = 1-.35*c.look['wear']*noise(c.P, 6, 3, 3); c.blend(a, col*fade[..., None]+(1-fade[..., None])*.35, .32)
        if V == 'broken': c.blend(smooth(.60, .62, noise(c.P, 7, 40, 5)), (.55, .53, .48), .8, 0, -.0001)
        seam(c, [(.02, .502, .98, .502)]); screws(c, [(x, y) for x in (.022, c.w-.022) for y in (.03, .48, 1.0, 1.78)]); chips(c); grime(c)
    return f


FLAVOURS = [(0x8e2630, 0xe8dcc2, 'COLA'), (0x24614f, 0xe9e2c8, 'LIMÃO'), (0xc9a02c, 0x3a2418, 'GUARÁ'), (0x4f2a55, 0xe6d9e0, 'UVA'), (0x7d8a8c, 0x1f4a3c, 'TÔNICA')]


def label(k, tall):
    a, b, name = FLAVOURS[k]
    def f(c):
        W, H = 640, max(8, int(640*c.tall/c.w)); im = Image.new('RGBA', (W, H), hexa(rgb(a))); d = ImageDraw.Draw(im); x = np.linspace(0, W, 60); top, y0 = H*(.43 if not tall else .47), H*(.86 if not tall else .84); R = 84 if not tall else 96
        for q in (0, 320): d.ellipse((q-R*1.15, top, q+R*1.15, top+2*R), fill=hexa(rgb(b)))
        d.polygon([*zip(x, y0+14*np.sin(x/W*12.56)), (W, H*.96), (0, H*.96)], fill=hexa(rgb(b)))
        for q in (0, 320, 640): put(im, text('BRUMEL', 120, hexa(rgb(b)), 'ariblk.ttf'), max(85, min(W-85, q)), top-30, w=160); put(im, text(name, 120, hexa(rgb(a)), 'ariblk.ttf'), max(75, min(W-75, q)), top+R, w=130)
        c.base(rgb(a), .3, .25 if not tall else 0); col, al = c.image(im, 0, 0, c.w, c.tall); c.blend(al, col)
        if tall: c.blend(smooth(.615, .64, c.T/c.tall), rgb(a)*.45, .15); c.blend(smooth(.925, .93, c.T/c.tall), rgb(b), .4)
        else: c.blend(np.maximum(smooth(.735, .745, c.T/c.tall), smooth(.06, .04, c.T/c.tall)), (.70, .71, .71), .3, .8)
        glow(c, .75)
    return f


def glow(c, k): c.emit = c.col*k*c.look.get('lit', 1)


def shelf_paint(c):
    c.base((.62, .64, .63), .4, .5)
    if c.key.endswith('/Z'):  # etiquetas de preço na testeira
        c.base((.86, .85, .80), .5); W = 1500; im = Image.new('RGBA', (W, max(8, round(W*c.tall/c.w)))); d = ImageDraw.Draw(im)
        for i in range(6): x = (i+.5)*W/6; d.rounded_rectangle((x-78, 5, x+78, im.height-5), 6, fill=(140, 36, 40, 255) if i % 2 == 0 else (36, 40, 42, 255)); put(im, text(f'{"ABCD"[int(c.key[5]) % 4]}{i+1}', 90, (240, 236, 220, 255)), x-40, im.height/2, h=im.height*.46); put(im, text(('3,50', '4,00', '5,00')[i // 2], 90, (240, 236, 220, 255)), x+32, im.height/2, h=im.height*.40)
        col, a = c.image(im, 0, 0, c.w, c.tall); c.blend(a, col)
    grime(c, .5, False); glow(c, .8)


def inner(c):
    c.base((.80, .83, .81), .5); c.h -= .002*smooth(.0015, .0005, np.abs((c.T % .131)-.065)); up = .55+.45*smooth(.5, 1.7, c.P[..., 1]); grime(c, .7, False); c.col = c.col*up[..., None]; glow(c, .95)


def panel_paint(c):
    """Comando: visor, teclas, cartão, nota e moeda."""
    c.base((.10, .105, .11), .45)
    if not c.key.endswith('/Z'): grime(c, .6, False); return
    W = 500; k = W/c.w; H = round(c.tall*k); im = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(im); w = c.w; Y = lambda t: H-t*k
    def key(x0, t0, x1, t1, fill, r=6): d.rounded_rectangle((x0*k, Y(t1), x1*k, Y(t0)), r, fill=fill)
    key(.02, .515, w-.02, .60, (18, 24, 22, 255)); on = c.look.get('lit', 1) > .5; on and put(im, text('ESCOLHA', 90, (120, 220, 170, 255), 'consolab.ttf'), W/2, Y(.572), h=.018*k); on and put(im, text('R$ 3,50', 90, (150, 240, 190, 255), 'consolab.ttf'), W/2, Y(.54), h=.024*k)
    for i in range(12):
        x, t = .028+(i % 3)*.049, .455-(i//3)*.042; key(x, t, x+.042, t+.034, (150, 152, 150, 255) if i not in (9, 11) else ((150, 40, 40, 255) if i == 9 else (54, 110, 74, 255))); put(im, text('ABC123456*0#'[i], 90, (22, 24, 25, 255)), (x+.021)*k, Y(t+.017), h=.016*k)
    key(.03, .215, w-.03, .295, (52, 56, 58, 255), 10); key(.045, .245, w-.045, .252, (4, 4, 4, 255), 2); put(im, text('CÉDULAS', 80, (200, 200, 190, 255)), W/2, Y(.283), h=.009*k); key(.03, .13, .10, .195, (168, 160, 130, 255), 10); key(.062, .145, .068, .18, (4, 4, 4, 255), 2); d.ellipse((.125*k, Y(.18), .158*k, Y(.147)), fill=(160, 152, 124, 255)); put(im, text('MOEDAS   DEVOLVE', 60, (200, 200, 190, 255)), W/2, Y(.118), h=.008*k); key(.03, .03, w-.03, .10, (222, 214, 190, 255), 6)
    for i, s in enumerate(('1 insira o dinheiro', '2 digite a letra e o número', '3 retire embaixo')): put(im, text(s, 60, (40, 36, 34, 255), 'arial.ttf'), W/2, Y(.086-i*.019), h=.0105*k)
    col, a = c.image(im, 0, 0, c.w, c.tall); c.blend(a, col, .42); lum = gaussian_filter(a*c.col.mean(-1), 1.2); c.h += lum*.0016; c.emit = c.col*c.rect(.02, .515, w-.02, .60)[..., None]*(c.col.max(-1) > .3)[..., None]*c.look.get('lit', 1); s = c.strokes(6*c.look['wear'], .05, .0006); c.blend(s*.4, (.4, .4, .4)); grime(c, .7, False)


def flap(c):
    c.base((.05, .052, .054), .5)
    if c.key.endswith('/Z'): im = text('EMPURRE', 120, (190, 188, 176, 255)); col, a = c.image(im, c.w/2-.075, c.tall*.62, c.w/2+.075, c.tall*.62+.032); c.blend(a, col); c.h -= .0015*smooth(.0016, .0004, np.abs(c.T-c.tall*.3))
    plastic((0, 0, 0))  # mesma sujeira do plástico
    grime(c, 1, True)


def vent(pitch=.022, tone=(.14, .145, .15)):
    def f(c): enamel(tone, .5, .6)(c); m = smooth(pitch*.22, pitch*.30, np.abs((c.T % pitch)-pitch/2))*smooth(.012, .016, c.E); m = smooth(.0, 1, 1-m)*smooth(.012, .016, c.E); c.blend(m, (.012, .012, .012), .9, 0, -.003)
    return f


def vending(B, V):
    body, cream, accent = SHOP[hue(V)]; case = case_paint(body); front = door_paint(V); hx0, hx1, hy0, hy1 = -.435, .205, .62, 1.712; bad = V == 'broken'
    g = B.n(11, 4, 1) if bad else 1
    B.box('kick', (0, .055, -.02), (.92, .09, .68), vent(), 0, 'XxZ', .7); [B.box('foot', (x, .012, z), (.06, .024, .06), rubber, 0, 'XxZz', .5, upto=0) for x in (-.42, .42) for z in (-.32, .28)]
    B.box('case', (0, 1.005, -.022), (1.0, 1.81, .716), case, .008, 'XxYyz', .8, round_to=1, dens={'z': .18, 'y': .15, 'Y': .35}, hole=None)
    # Só a chapa da porta amassa: moldura, comando e retirada são rígidos.
    if bad: B.stack.append(lambda p: p+np.stack([.0*p[:, 0], .0*p[:, 1], -.05*np.exp(-(((p[:, 0]-.36)/.13)**2+((p[:, 1]-.60)/.12)**2))*smooth(.1, .36, p[:, 2])], 1))
    B.box('door', (0, 1.005, .3665), (1.0, 1.81, .043), front, .007, 'XxYyZ', 1.25, round_to=1, hole=(hx0, hy0, hx1, hy1), cut='Z', dens={'y': .3, 'Y': .6}, grid=g)
    if bad: B.stack.pop()
    B.box('joint', (0, 1.005, .3405), (.984, 1.79, .013), rubber, 0, 'XxYy', .2)
    # A caixa não tem frente: sem esta moldura de borracha, pela fresta da porta se vê a parede clara de dentro.
    for x0, x1, y0, y1 in ((-.5, -.46, .1, 1.91), (.23, .5, .1, 1.91), (-.46, .23, .1, .60), (-.46, .23, 1.735, 1.91)):
        P = np.array([[[x0, y0, .3337], [x1, y0, .3337]], [[x0, y1, .3337], [x1, y1, .3337]]]); B.patch('joint/x', P, np.broadcast_to((0, 0, 1.), P.shape), np.array((.004, .009)), np.array((.1, 1.69)), .013, 1.79, rubber)
    # Vitrine: fundo, lados, prateleiras e produtos. O vidro é do jogo, que o quebra.
    z0, z1 = .02, .346; cx, w = (hx0+hx1)/2, hx1-hx0+.03; B.box('back', (cx, 1.166, z0-.005), (w, 1.12, .01), inner, 0, 'Z', .6)
    for s in (-1, 1): B.box('wall', (cx+s*(w/2+.005), 1.166, (z0+z1)/2), (.01, 1.12, z1-z0), inner, 0, 'x' if s > 0 else 'X', .5)
    B.box('roof', (cx, 1.726, (z0+z1)/2), (w, .01, z1-z0), inner, 0, 'y', .4); B.box('pit', (cx, .606, (z0+z1)/2), (w, .01, z1-z0), inner, 0, 'Y', .4); B.box('lamp', (cx, 1.70, .325), (w-.06, .018, .022), lamp, .004, 'yZ', .6)
    for r in range(4):
        y = .64+r*.262; tall = r < 2; fall = bad and r in (1, 2); h = .215 if tall else .122
        with B.move(spin(rz=(-13 if r == 1 else 9) if fall else 0, at=(cx, y-(.05 if fall else 0), .215))):
            B.box(f'shelf{r}', (0, 0, 0), (w-.004, .012, .235), shelf_paint, 0, 'YyZ', .7); B.box(f'shelf{r}t', (0, .008, .121), (w-.004, .036, .006), shelf_paint, .0015, 'YyZ', 1.5)
            for i in range(6):
                if (i*2+r*3) % 11 == 7 or bad and (i*5+r*3) % 7 < 5: continue
                k = (i//2+r*2) % 5; x = (i-2.5)*.108
                for deep in range(1 if B.lod else 2):
                    at = (x, .006, .075-deep*.082)
                    if B.lod == 2: flat_item(B, k, tall, (x, .006, .1)); continue
                    prof = [(.026, 0), (.033, .006), (.033, .14), (.030, .16), (.013, .192), (.013, .212), (0, .213)] if tall else [(.026, 0), (.033, .007), (.033, .109), (.027, .119), (.026, .122), (0, .120)]
                    with B.move(spin(ry=(i*37+r*50+deep*80) % 40-20, at=at)): B.lathe(f'{"pet" if tall else "can"}{k}', prof, label(k, tall), (10, 6, 4), 40, 1.3, edge=(0, 0, 0, 0)) if not deep else flat_item(B, k, tall)
                if not B.lod and not bad: a = np.linspace(-.35, 1.35, 12)*math.pi; B.tube('coil', np.stack([x+.047*np.cos(a), .056+.047*np.sin(a), .1125+.004*a/math.pi], 1), .0017, wire, (3,), den=.5, upto=0)
    B.box('trim', (cx, 1.166, .3895), (hx1-hx0+.034, hy1-hy0+.034, .012), trim, .004, 'XxYyZ', 1, hole=(hx0+.004, hy0+.004, hx1-.004, hy1-.004), cut='Z', upto=1)
    # Comando, retirada e dobradiças.
    B.box('panel', (.36, 1.262, .392), (.202, .62, .016), panel_paint, .004, 'XxYyZ', 1.7); B.box('bill', (.36, 1.198, .404), (.118, .05, .016), plastic((.13, .135, .14), .45), .004, 'XxYyZ', 1.2, upto=0); B.box('slot', (.36, 1.197, .413), (.09, .008, .003), dark, 0, 'XxYyZ', .6, upto=0)
    B.box('cup', (.36, .80, .390), (.126, .11, .012), steel(rough=.35), .003, 'XxYyZ', 1.2, upto=1, hole=(.312, .76, .408, .84)); B.box('cupb', (.36, .80, .386), (.1, .084, .002), dark, 0, 'Z', .5, upto=1)
    B.box('chute', (-.115, .375, .3935), (.62, .225, .013), steel(ZINC, .42), .004, 'XxYyZ', 1, upto=1, hole=(-.395, .29, .165, .455)); hang = bad
    with B.move(spin(rx=-16 if not hang else -48, at=(-.115, .452, .391))): B.box('flap', (0, -.08, 0), (.55, .155, .006), flap, .002, 'XxYyZ', 1, upto=1)
    B.box('hollow', (-.115, .372, .3905), (.56, .165, .004), dark, 0, 'Z', .25, upto=1)
    for y in (.3, 1.0, 1.7): B.tube('hinge', [(-.497, y-.045, .345), (-.497, y+.045, .345)], .011, steel(ZINC, .45), (8, 6), upto=0, caps=True)
    B.tube('lock', [(.480, 1.17, .386), (.480, 1.17, .398)], .014, steel(rough=.3), (12,), upto=0, caps=True)


def flat_item(B, k, tall, at=(0, 0, .02)):
    """Lata ou garrafa de trás (e a da frente, de longe): só a silhueta, com o mesmo rótulo."""
    W = 2*math.pi*.033; prof = [(.033, 0, .009), (.033, .14, .143), (.030, .16, .163), (.013, .192, .199), (.013, .213, .219)] if tall else [(.033, 0, .010), (.033, .109, .112), (.027, .122, .126)]
    P = np.array([[[at[0]-x, at[1]+y, at[2]], [at[0]+x, at[1]+y, at[2]]] for x, y, _ in prof]); B.patch(f'{"pet" if tall else "can"}{k}', P, np.broadcast_to((0, 0, 1.), P.shape), np.array((.34*W, .66*W)), np.array([t for *_, t in prof]), W, .2327 if tall else .1526, label(k, tall))


def trim(c): c.base((.035, .036, .038), .75); grime(c, 1.2, False)
def wire(c): c.base((.55, .56, .56), .35, .8); glow(c, .45)
def lamp(c): c.base((.97, .98, .95), .4); glow(c, 1)


# ---------------------------------------------------------------- banco de espera
def perforated(col, V):
    def f(c):
        enamel(col, .42, 1.5, False)(c) if hue(V) else steel(np.array((.56, .57, .58)), .38, 1, .7, False)(c)
        if c.key.split('/')[-1][0] == 'r': return
        p = .021; row = np.floor(c.T/p*1.1547); x = (c.S+row*p/2) % p-p/2; y = (c.T/p*1.1547 % 1-.5)*p/1.1547; zone = np.maximum(smooth(.055, .05, np.abs(c.T-.20)-.095), smooth(.055, .05, np.abs(c.T-.66)-.07))*smooth(.045, .05, np.minimum(c.S, c.w-c.S)); zone = (np.maximum((np.abs(c.T-.20) < .135), (np.abs(c.T-.665) < .115)) & (np.minimum(c.S, c.w-c.S) > .05)).astype(np.float32)
        d = np.hypot(x, y); hole = (1-smooth(.0056, .0066, d))*zone; c.blend((1-smooth(.0066, .0085, d))*zone*.35, c.col*.7); c.blend(hole, (.012, .012, .012), .95, 0, -.0011)
    return f


SEAT = curve([(.262, .402), (.235, .424), (.06, .418), (-.09, .412), (-.165, .438), (-.20, .52), (-.222, .68), (-.243, .875)], 10)
SEAT_L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(SEAT, axis=0), axis=1))]


def shell(a, t):
    """Concha de um assento: da borda da frente ao alto do encosto."""
    L = SEAT_L[-1]; d = np.clip(np.minimum(t, 1-t)*L, 0, None); r = .055; hw = .238-np.where(d < r, r-np.sqrt(np.maximum(r*r-(r-np.minimum(d, r))**2, 0)), 0); k = np.clip(t*L, 0, L); z, y = np.interp(k, SEAT_L, SEAT[:, 0]), np.interp(k, SEAT_L, SEAT[:, 1]); dish = (1-a*a); back = smooth(.45, .62, t); return np.stack([a*hw, y-.014*dish*(1-back), z-.018*dish*back], -1)


def waiting_seats(B, V):
    bad = V == 'broken'; col = {'': None, 'used': rgb(0x42584c), 'broken': rgb(0x42584c)}[hue(V)]; frame = enamel(rgb(0x33383a) if not hue(V) else rgb(0x3b3f3e), .45); paint = perforated(col, V)
    B.box('beam', (0, .345, .01), (2.16, .05, .075), frame, .006, den=.7, round_to=1, dens={'y': .25, 'z': .5}); [B.box('cap', (s*1.083, .345, .01), (.008, .054, .079), plastic((.05, .05, .05)), .002, den=.5, upto=0) for s in (-1, 1)]
    for s in (-1, 1):
        B.box('post', (s*.78, .175, .01), (.055, .30, .075), frame, .006, 'XxZz', .7); B.tube('leg', curve([(s*.78, .018, -.245), (s*.78, .034, -.15), (s*.78, .045, .0), (s*.78, .034, .16), (s*.78, .018, .255)], B.n(3, 1, 1)), .02, frame, flat=(.055, .024), den=.7); [B.lathe_at('pad', (s*.78, 0, z), [(.024, 0), (.024, .012), (.014, .016)], rubber) for z in (-.235, .245)]
    for i in range(4):
        x = -.84+i*.56; m = spin(at=(x, 0, 0))
        if bad and i == 2: m = spin(rx=24, rz=-9, at=(x+.02, -.03, .16))
        if bad and i == 3: pass
        else:
            with B.move(m): B.sheet(f'seat{i % 2}', shell, (8, 5, 2), (18, 9, 4), .476, SEAT_L[-1], paint, .0016, den=1.05, back_den=.5, dense=(.05, .1))
        for q in (-.13, .13): B.tube('arm', curve([(x+q, .372, .19), (x+q, .372, -.10), (x+q, .40, -.19), (x+q, .50, -.222)], B.n(3, 1, 1)), .01, frame, flat=(.028, .006), den=.6, upto=1)
    for s in (-1, 1): B.tube('rest', curve([(s*1.075, .35, .0), (s*1.075, .58, -.10), (s*1.075, .625, -.06), (s*1.075, .628, .16), (s*1.075, .60, .185), (s*1.075, .36, .05)], B.n(5, 2, 1)), .011, frame, (8, 6, 4), den=.7); B.box('elbow', (s*1.075, .638, .05), (.042, .02, .22), plastic((.045, .047, .05)), .007, den=.8, upto=1)


def lathe_at(s, key, at, prof, paint, n=(10, 6, 4), **k):
    with s.move(spin(at=at)): s.lathe(key, prof, paint, n, **{'upto': 0, **k})
Build.lathe_at = lathe_at


# ---------------------------------------------------------------- cadeira de escritório
def cloth(col, V):
    def f(c):
        if c.key.endswith('/b'): plastic((.05, .052, .055), .6)(c); return
        w = photo(WEAVE, c.S, c.T, .16).mean(-1); w = (w-w.mean())/max(w.std(), 1e-3)*smooth(.006, .022, c.E); c.base(col, .92); worn = c.look['wear']*smooth(.9, .2, np.hypot((c.S/c.w-.5)*2, (c.T/c.tall-.5)*2)+(noise(c.P, 12, 3, 4)-.5)*.9); c.col = c.col*(1+.16*w)[..., None]; c.col = c.col*(1+.55*worn)[..., None]+.02*worn[..., None]; c.h += w*.00022*(1-.6*worn)
        pipe = np.abs(c.E-.012); c.blend(smooth(.0045, .002, pipe), c.col*.7, None, None, .0012); stain = smooth(.60, .68, noise(c.P, 8, 50, 4))*c.look['dirt']; c.blend(stain*.45, c.col*.45)
        if V == 'broken':  # rasgo com espuma à mostra
            n = noise(c.P, 26, 3, 4); d = np.abs(c.S-c.w*(.42+.2*(c.T/c.tall-.5))+(n-.5)*.05)-.03*np.clip(1-((c.T/c.tall-.5)/.33)**2, -1, 1); m = 1-smooth(-.001, .0015, d); c.blend(m, np.array((.66, .53, .30))*(.8+.4*noise(c.P, 120, 2, 3))[..., None], .98, 0, -.003); c.blend((1-smooth(.0, .005, np.abs(d)))*.6, c.col*.4)
        grime(c, .5, False)
    return f


def pad(power, k): return lambda a, t: k*np.clip(1-np.abs(a)**power, 0, 1)**.45*np.clip(1-np.abs(2*t-1)**power, 0, 1)**.45


def office_chair(B, V):
    bad = V == 'broken'; fabric = cloth({'': (.135, .142, .148), 'used': (.17, .165, .15), 'broken': (.17, .165, .15)}[V], V); black = plastic((.05, .052, .055), .5, True)
    for i in range(5):
        a = i*72+(0 if not bad else 5); m = spin(ry=a)
        with B.move(m):
            taper = lambda p: np.stack([p[:, 0]*(1-.38*p[:, 2]/.25), p[:, 1]*(1-.3*p[:, 2]/.25)+.088-.030*p[:, 2]/.25, p[:, 2]], 1)
            with B.move(taper): B.box('star', (0, 0, .135), (.046, .032, .225), black, .006, 'XxYyZ', .9, round_to=0)
            if bad and i == 1: continue
            with B.move(spin(ry=(i*67) % 90-45, at=(0, .026, .245))):
                B.tube('stem', [(0, .018, 0), (0, .045, 0)], .006, steel(rough=.3), (6, 4), upto=0)
                for s in (-1, 1):
                    with B.move(spin(rz=90, at=(s*.0125, 0, 0))): B.lathe('wheel', [(0, -.009), (.021, -.009), (.0255, -.005), (.0255, .005), (.021, .009), (0, .009)], black, (14, 7, 5), 30, 1, thin=(0, 2, 3, 5))
                B.box('hood', (0, .016, 0), (.012, .034, .046), black, .004, den=.8, upto=0)
    lean = spin(rx=-7, rz=6, at=(.012, -.006, 0)) if bad else spin()
    with B.move(lean):
        B.lathe('hub', [(.038, .062), (.040, .075), (.040, .100), (.030, .112)], black, (14, 8, 5)); B.lathe('sleeve', [(.028, .110), (.028, .235), (.024, .237), (.024, .30), (.0145, .302), (.0145, .385)], plastic((.06, .062, .065), .4), (12, 8, 5), 40)
        B.box('mech', (0, .385, -.01), (.15, .036, .20), enamel((.07, .072, .075), .5), .006, 'XxyZz', .8, upto=1); B.box('pan', (0, .410, .0), (.37, .022, .36), black, .008, 'XxYyZz', .7)
        B.tube('lever', curve([(.06, .385, .03), (.16, .38, .035), (.215, .372, .04)], B.n(3, 1)), .0042, steel(rough=.3), (6, 4), upto=1); B.box('grip', (.222, .371, .04), (.04, .01, .022), black, .004, den=.8, upto=0)
        def seat(a, t): r = .07; d = np.minimum(t, 1-t)*.45; hw = .236-.02*smooth(.5, 1, t)-np.where(d < r, r-np.sqrt(np.maximum(r*r-(r-np.minimum(d, r))**2, 0)), 0); return np.stack([a*hw, .440-.034*smooth(.28, 0, t)+.006*a*a, .235-t*.45], -1)
        B.sheet('seat', seat, (14, 6, 3), (16, 7, 4), .48, .46, fabric, pad(8, .034), pad(8, .022), den=1.15, back_den=.35, dense=(.09, .09))
        B.tube('spine', curve([(0, .398, -.06), (0, .392, -.20), (0, .415, -.262), (0, .50, -.283), (0, .68, -.268)], B.n(4, 2, 1)), .02, enamel((.07, .072, .075), .45), flat=(.055, .007), den=.9)
        for s in (-1, 1):
            if bad and s < 0: continue
            B.tube('arm', curve([(s*.10, .396, -.02), (s*.215, .396, -.02), (s*.262, .425, -.02), (s*.262, .52, -.025), (s*.262, .635, -.03)], B.n(4, 2, 1)), .02, black, flat=(.045, .013), den=.8); B.box('rest', (s*.259, .645, .0), (.052, .026, .235), plastic((.045, .047, .05), .7), .010, 'XxYyZz', .9, upto=1)
        def rest(a, t): r = .075; d = np.minimum(t, 1-t)*.315; hw = .212-.022*t-np.where(d < r, r-np.sqrt(np.maximum(r*r-(r-np.minimum(d, r))**2, 0)), 0); return np.stack([a*hw, .542+t*.315, -.222+.028*a*a+.020*np.sin(math.pi*np.clip(t, 0, 1))-.020*t], -1)
        with B.move(spin(rz=-14, rx=-10, at=(-.15, .035, .095)) if bad else spin()): B.sheet('back', rest, (14, 6, 3), (14, 6, 3), .43, .33, fabric, pad(7, .026), pad(7, .018), den=1.15, back_den=.8, dense=(.09, .09))


# ---------------------------------------------------------------- computador
SHELL = {'': ((.070, .073, .077), .5), 'used': ((.62, .58, .48), .6), 'broken': ((.58, .53, .42), .7)}


def screen_art(k):
    """Duas telas inventadas: registro com gráfico e planilha com planta. Fundo escuro, sem azul nem laranja em área grande."""
    W, H = 1040, 620; im = Image.new('RGBA', (W, H), (16, 24, 23, 255)); d = ImageDraw.Draw(im); r = np.random.default_rng(k+3); ink, dim, pale = (150, 214, 186, 255), (70, 110, 98, 255), (206, 222, 208, 255); d.rectangle((0, 0, W, 34), fill=(44, 62, 58, 255)); put(im, text(('REGISTRO DO TURNO', 'CONTROLE DE CARGA')[k], 60, pale), 190, 17, h=16); [d.rectangle((W-34*i-26, 9, W-34*i-10, 25), outline=pale, width=2) for i in range(3)]; f = font(17, 'consola.ttf')
    if k == 0:
        words = 'porta norte liberada;sensor 04 sem resposta;ronda concluída;temperatura 21,4;backup em andamento;acesso negado: cartão 1187;porta doca fechada;energia estável;câmera 12 reiniciada'.split(';')
        for i in range(24): d.text((20, 50+i*23), f'{6+i//6:02d}:{(i*11) % 60:02d}  {words[int(r.integers(len(words)))]}', font=f, fill=ink if i % 7 else (226, 196, 120, 255))
        d.rectangle((560, 56, 1016, 320), fill=(22, 36, 34, 255), outline=dim); x = np.linspace(575, 1000, 70); y = 190+50*np.sin(x/38)+r.normal(0, 11, 70); d.line([*zip(x, y)], fill=ink, width=3); [d.line((575, 90+i*44, 1000, 90+i*44), fill=(38, 58, 54, 255)) for i in range(6)]
        for i in range(8): h = r.uniform(40, 200); d.rectangle((575+i*55, 580-h, 612+i*55, 580), fill=dim if i % 3 else ink)
    else:
        for i in range(20):
            if i % 2 == 0: d.rectangle((16, 52+i*27, 600, 78+i*27), fill=(24, 38, 36, 255))
            for j, x in enumerate((24, 130, 300, 420, 520)): d.text((x, 56+i*27), ('LOTE', 'DESTINO', 'PESO', 'DOCA', 'OK')[j] if i == 0 else (f'{r.integers(1000, 9999)}', ('Galpão', 'Cais', 'Estação', 'Ícaro')[int(r.integers(4))], f'{r.integers(20, 900)} kg', f'D{r.integers(1, 9)}', 'sim' if r.random() > .3 else '--')[j], font=f, fill=pale if i == 0 else ink)
        d.rectangle((624, 52, 1018, 590), fill=(22, 36, 34, 255), outline=dim)
        for x0, y0, x1, y1 in ((650, 80, 800, 240), (800, 80, 990, 180), (800, 180, 990, 330), (650, 240, 800, 420), (650, 420, 990, 560), (800, 330, 990, 420)): d.rectangle((x0, y0, x1, y1), outline=ink, width=3)
        [d.ellipse((x-7, y-7, x+7, y+7), fill=(226, 196, 120, 255)) for x, y in ((720, 160), (900, 250), (760, 490))]
    return im


def screen(k, V):
    def f(c):
        c.base((.02, .022, .024), .18)
        if V == 'broken':
            im = Image.new('L', (c.S.shape[1]*2, c.S.shape[0]*2)); d = ImageDraw.Draw(im); w, h = im.size; r = np.random.default_rng(8); o = np.array((w*.62, h*.55))
            for i in range(26):
                a = i/26*6.283+r.normal(0, .1); p = [o]; L = r.uniform(.3, 1.2)*w
                for q in range(6): p.append(p[-1]+np.array((math.cos(a), math.sin(a)))*L/6); a += r.normal(0, .16)
                d.line([tuple(q) for q in p], fill=int(r.uniform(110, 255)), width=int(r.integers(1, 4)))
            for R in (.05, .1, .17, .28): a = np.linspace(0, 6.283, 20); q = R*w*(1+r.normal(0, .12, 20)); d.line([*zip(o[0]+q*np.cos(a), o[1]+q*np.sin(a))], fill=170, width=2)
            m = np.asarray(im.resize(c.S.shape[::-1], Image.BOX), np.float32)/255; c.blend(m, (.55, .57, .57), .5, 0, .0004); c.blend(1-smooth(.01, .016, np.hypot(c.S-c.w*.62, c.T-c.tall*.45)+(noise(c.P, 90, 1, 2)-.5)*.012), (.01, .01, .01), .9); grime(c, .8, False)
        else: col, a = c.image(screen_art(k), 0, 0, c.w, c.tall); c.emit = np.maximum(col, .035)*a[..., None]; c.blend(a, c.col); d = noise(c.P, 30, 2, 4)*c.look['dirt']*.25; c.blend(d, (.3, .29, .27), .6)
    return f


def monitor(k):
    def f(B, V):
        old = hue(V) != ''; col, rough = SHELL[hue(V)]; case = plastic(col, rough); tilt = -5 if V != 'broken' else 9; w, h, y = .56, .345, .302
        with B.move(spin(rx=tilt, rz=0 if V != 'broken' else -5, at=(0, y, .0))):
            m = .018 if not old else .026; B.box('bezel', (0, 0, .012), (w, h, .03), case, .005 if not old else .008, den=1, round_to=1, hole=(-w/2+m, -h/2+m+.008, w/2-m, h/2-m), cut='Z', dens={'z': .5}); B.box(f'screen{k}', (0, .004, .018), (w-2*m, h-2*m-.008, .004), screen(k, V), 0, 'Z', 1.35, sub='screen')
            B.box('hump', (0, -.01, -.022), (w*.62, h*.62, .045), vent(.012, col), .012, 'XxYyz', .55, upto=1); B.box('led', (w/2-.05, -h/2+.011, .0275), (.008, .003, .002), plain((.2, .9, .45) if V != 'broken' else (.05, .07, .06)), 0, 'Z', .5, upto=0); [B.box('btn', (w/2-.075-i*.017, -h/2+.0115, .0275), (.011, .005, .003), plastic(np.array(col)*.75), .001, 'XxYyZ', .6, upto=0) for i in range(4)]
        B.box('neck', (0, .15, -.045), (.062, .26, .022), case, .006, 'XxYyZz', .7); B.box('foot', (0, .008, -.018), (.24, .016, .19), case, .007, 'XxYyZz', .8, round_to=1)
    return f


ROWS = ["Esc|1 F1 F2 F3 F4|.5 F5 F6 F7 F8|.5 F9 F10 F11 F12|.25 Prt Scr Pau", "' 1 2 3 4 5 6 7 8 9 0 - = Apg:2|.25 Ins Ini PgA|.25 Num / * -", "Tab:1.5 Q W E R T Y U I O P ´ [ Ent:1.5|.25 Del Fim PgB|.25 7 8 9 +", "Fix:1.75 A S D F G H J K L Ç ~ ]:2.25|3.5 4 5 6 ,", "Shi:1.25 \\ Z X C V B N M , . ; /:2.75|1.25 ^|1.25 1 2 3 Ent", "Ctr:1.25 Fn:1.25 Alt:1.25 _:6.25 Alt:1.25 Men:1.25 Ctr:2.5|.25 < v >|.25 0:2 . ="]
def keys():
    """(x, t, largura, letra) em metros dentro do campo de teclas de 0,424 x 0,118."""
    u, out = .0188, []
    for r, row in enumerate(ROWS):
        x = 0
        for g in row.split(' '):
            skip = float(g.split('|')[1]) if '|' in g else 0; g = g.split('|')[0]; s, w = (g.split(':')+['1'])[:2] if ':' in g and g != ':' else (g, 1); w = float(w); out.append((x*u+.001, (5-r)*.0190+(.004 if r == 0 else 0)+.001, w*u-.002, s)); x += w+skip
    return out


def keys_paint(V):
    col = np.array(SHELL[hue(V)][0]); cap = np.array((.06, .062, .066)) if not hue(V) else col*1.08
    def f(c):
        c.base(col*.35, .7); ink = (225, 225, 220, 255) if not hue(V) else (40, 38, 34, 255); W = 2200; k = W/c.w; im = Image.new('RGBA', (W, round(c.tall*k)))
        for i, (x, t, w, s) in enumerate(keys()):
            if V == 'broken' and i % 9 == 4: continue
            special = len(s) > 1 or w > .03; m = c.round(x, t, x+w, t+.017, .002); c.blend(m, cap*(.72 if special else 1)*(1 if V else 1), .5 if not hue(V) else .6); c.h += m*.0012
            if s != '_': g = text(s, 80, ink, 'arial.ttf'); put(im, g, (x+.0068 if len(s) == 1 else x+w/2)*k, im.height-(t+.0105)*k, h=min(.0062, .0135*g.height/g.width if len(s) > 1 else 1)*k)
        col2, a = c.image(im, 0, 0, c.w, c.tall); c.blend(a, col2); grime(c, 1.1, False)
    return f


def tower_paint(V):
    col = np.array(SHELL[hue(V)][0])*(1 if hue(V) else 1.35)
    def f(c):
        plastic(col, .5, True)(c)
        if c.key.endswith('/Z'):
            w, h = c.w, c.tall; line = lambda y0, y1: c.rect(.018, y0, w-.018, y1); edge = lambda y0, y1: np.clip(line(y0-.0012, y1+.0012)-line(y0, y1), 0, 1)
            for y0, y1 in ((h-.065, h-.025), (h-.112, h-.072), (h-.145, h-.120)): c.blend(edge(y0, y1), (.01, .01, .01), None, None, -.0015); c.h += line(y0, y1)*.001; c.blend(line(y0, y0+.0025), c.col*1.6)
            c.blend(c.rect(.05, h-.134, w-.05, h-.130), (.01, .01, .01), .9, 0, -.002); b = c.disc(w/2, h-.19, .012); c.blend(b, np.array(col)*.8+.08, .4, 0, .0015); c.blend(np.clip(c.disc(w/2, h-.19, .0135)-b, 0, 1), c.col*.25); c.blend(c.disc(w/2, h-.215, .0022), (.2, .8, .4)); slot = smooth(.0022, .0030, np.abs((c.T % .010)-.005)); c.blend(c.rect(.03, .04, w-.03, .15)*(1-slot), (.012, .012, .012), .9, 0, -.002); col2, a = c.image(text('VERTEK', 90, hexa(np.array(col)*.45+.1), 'ariali.ttf'), .03, h-.245, .085, h-.233); c.blend(a, col2)
        if c.key.endswith('/X') or c.key.endswith('/x'): y = np.abs(((c.T-.16) % .012)-.006); x = np.abs(((c.S-.1) % .012)-.006); c.blend(c.rect(.10, .16, .28, .26)*(1-smooth(.003, .0036, np.hypot(x, y))), (.012, .012, .012), .9, 0, -.0015)
        if c.key.endswith('/z'): c.blend(c.rect(.03, .05, c.w-.03, .30)*.7, (.3, .31, .31), .5, .6)
    return f


def pc_set(B, V):
    """Teclado, mouse e gabinete, na medida da metal_office_desk: origem no chão, no meio da mesa; quem usa fica em +Z."""
    col, rough = SHELL[hue(V)]; case = plastic(col, rough); bad = V == 'broken'; top = .788
    with B.move(spin(ry=3 if not bad else 21, at=(-.04, top, .25))), B.move(spin(rx=4.5)):
        B.box('kb', (0, .011, 0), (.444, .018, .140), case, .004, 'XxYyZz', .9, round_to=0, dens={'y': .15}); W, H = .424, .121; K = keys_paint(V); key = 'keys'; o = np.array((-W/2, .0206, H/2-.002))
        if B.lod: P = np.array([[[o[0], .0235, o[2]], [o[0]+W, .0235, o[2]]], [[o[0], .0235, o[2]-H], [o[0]+W, .0235, o[2]-H]]]); B.patch(key, P, np.broadcast_to((0, 1., 0), P.shape), np.array((0, W)), np.array((0, H)), W, H, K, 1.9)
        else:
            P = np.array([[[o[0], o[1], o[2]], [o[0]+W, o[1], o[2]]], [[o[0], o[1], o[2]-H], [o[0]+W, o[1], o[2]-H]]]); B.patch(key, P, np.broadcast_to((0, 1., 0), P.shape), np.array((0, W)), np.array((0, H)), W, H, K, 1.9, (0, 0, 0, 0))
            for i, (x, t, w, s) in enumerate(keys()):
                if bad and i % 9 == 4: continue
                b, hh = .0022, .0062; xs, ts = np.array((x, x+b, x+w-b, x+w)), np.array((t, t+b, t+.017-b, t+.017)); X, T = np.meshgrid(xs, ts); up = np.array((0, 1, 1, 0)); Y = o[1]+hh*np.outer(up, up); e = np.array((-1, 0, 0, 1)); N = unit(np.stack([np.broadcast_to(e, (4, 4))*1., np.full((4, 4), .9), -np.broadcast_to(e[:, None], (4, 4))*1.], -1)); B.patch(key, np.stack([o[0]+X, Y, o[2]-T], -1), N, xs, ts, W, H, K, skip=((0, 0), (0, 2), (2, 0), (2, 2)))
    def mouse(a, t): r = .03; return np.stack([a*.031*np.sqrt(np.clip(1-np.abs(2*t-1)**3.2, 0, 1)), np.full_like(a, .012), .056-t*.112], -1)
    with B.move(spin(ry=-8, at=(.265, top, .25)) if not bad else spin(ry=60, rz=180, at=(.34, top+.035, .30))): B.sheet('mouse', mouse, (8, 4, 2), (8, 4, 2), .062, .112, mouse_paint(V), lambda a, t: .024*np.clip(1-a**4, 0, 1)**.5*np.clip(1-np.abs(2*t-1)**4, 0, 1)**.5, lambda a, t: .011*np.clip(1-a**12, 0, 1)**.3*np.clip(1-np.abs(2*t-1)**12, 0, 1)**.3, den=1.3, back_den=.5, upto=1, dense=(.07, .07), edge=(0, 0, 0, 0))
    B.box('mat', (.265, top+.0015, .245), (.21, .003, .18), plastic((.07, .072, .07), .9), 0, 'XxZzY', .6, upto=1); cable = plastic((.04, .04, .042), .6); B.tube('wire', curve([(.262, top+.008, .195), (.25, top+.005, .13), (.30, top+.005, .05), (.22, top+.005, -.08)], B.n(4)), .0022, cable, (5,), den=.4, upto=0); B.tube('wire2', curve([(-.06, top+.008, .18), (-.05, top+.005, .09), (.02, top+.005, .02), (.0, top+.005, -.09), (.03, top+.005, -.26), (.02, top+.005, -.455), (.02, top-.004, -.478), (.02, top-.09, -.480)], B.n(4)), .0025, cable, (5,), den=.4, upto=0)
    with B.move(spin(ry=0 if not bad else 12, at=(.30, 0, .10))):
        side = tower_paint(V); B.box('tower', (0, .22, 0), (.19, .41, .42), side, .006, 'XYyZz' if bad else 'XxYyZz', .9, round_to=1, dens={'y': .15, 'z': .4, 'Y': .5}); [B.box('leg', (x, .0075, z), (.03, .015, .05), rubber, 0, 'XxZz', .4, upto=0) for x in (-.07, .07) for z in (-.16, .16)]
        if bad: B.box('gut', (-.03, .22, 0), (.01, .39, .40), board, 0, 'x', .7); B.box('gutw', (-.06, .03, 0), (.068, .01, .41), plain((.35, .36, .36), .5, .6), 0, 'Y', .3); B.box('psu', (-.055, .36, -.12), (.07, .09, .15), plain((.42, .43, .43), .5, .6), .002, 'xyZ', .6); B.box('disk', (-.06, .25, .13), (.05, .03, .12), plain((.3, .31, .31), .5, .6), .002, 'xYyz', .6)


def board(c): c.base((.05, .16, .10), .5); n = noise(c.P, (1, 60, 60), 4, 2); c.blend(smooth(.6, .62, n), (.02, .02, .022), .6, 0, .001); c.blend(smooth(.0006, .0002, np.abs((c.T % .008)-.004))*.5, (.30, .36, .16), .4, .4); grime(c, 1, False)
def mouse_paint(V):
    def f(c):
        plastic(SHELL[hue(V)][0], .45)(c)
        if c.key.endswith('/f'): c.blend(smooth(.0009, .0003, np.abs(c.S-c.w/2))*(c.T < .05), (.01, .01, .01), .8, 0, -.0006); c.blend(smooth(.0009, .0003, np.abs(c.T-.05)), (.01, .01, .01), .8, 0, -.0006); c.blend(c.round(c.w/2-.004, .018, c.w/2+.004, .038, .003), (.12, .12, .12), .8, 0, .001)
    return f


# ---------------------------------------------------------------- geladeira
WHITE = {'': (.80, .80, .775), 'used': (.74, .715, .62), 'broken': (.66, .63, .54)}


def liner(c): c.base((.80, .82, .81), .45); grime(c, .9, False)
def shelf_glass(c): c.base((.50, .55, .54), .25); c.blend(smooth(.012, .010, c.E), (.75, .76, .75), .4)


def fridge_door(V, top):
    def f(c):
        enamel(WHITE[V], .3, 1, dirt=.6 if V != 'broken' else 1)(c)
        if not c.key.endswith('/Z'): return
        if V != '':  # o que fica grudado numa geladeira usada
            def paper(x, t, w, h, col, lines, turn=0):
                im = Image.new('RGBA', (300, round(300*h/w)), hexa(col)); d = ImageDraw.Draw(im); [d.line((30, 50+i*34, 270-(i*53) % 90, 50+i*34), fill=(70, 66, 60, 255), width=5) for i in range(lines)]; im = im.rotate(turn, expand=True, resample=Image.BICUBIC); k = im.width/300; a, al = c.image(im, x, t, x+w*k, t+h*im.height/(300*h/w)); c.blend(al, a, .85, 0, .0002)
            if top: paper(.14, .14, .10, .13, (.86, .83, .72), 6, 4)
            else: paper(.13, .86, .15, .11, (.80, .78, .70), 4, -3); paper(.34, .74, .08, .10, (.75, .72, .42), 4, 6)
            for x, t, r, col in (((.19, .26, .012, (.55, .12, .12)), (.42, .30, .014, (.16, .34, .24))) if top else ((.20, .965, .013, (.16, .34, .24)), (.385, .835, .012, (.70, .58, .16)), (.47, 1.06, .016, (.5, .11, .12)))): c.blend(c.disc(x, t, r+.0015)*.5, c.col*.4); c.blend(c.disc(x, t, r), col, .4, 0, .002)
        if V == 'broken': s = c.strokes(7, .5, .006, 1); c.blend(s, c.col*.35, .7, None, -.0008)
    return f


def badge(c): c.base((.60, .60, .58), .3, .7); col, a = c.image(text('GELIM', 160, (34, 38, 38, 255), 'ariblk.ttf'), .008, .004, c.w-.008, c.tall-.004); c.blend(a, col, .4, 0, .0004); grime(c, .5, False)


def coil(c): c.base((.06, .062, .064), .7); y, x = np.abs((c.T % .05)-.025), np.abs((c.S % .03)-.015); c.blend(smooth(.004, .002, y), (.14, .145, .15), .5, .3, .002); c.blend(smooth(.0016, .0006, x), (.12, .125, .13), .5, .3, .001); grime(c, 1)


def fridge(B, V):
    bad = V == 'broken'; W, H, D = .72, 1.84, .64; zb, zf = -D/2, .252; body = enamel(WHITE[V], .32); cut = 1.318
    B.box('body', (0, (H+.05)/2, (zb+zf)/2), (W, H-.05, zf-zb), body, .012, 'XxYyZz', .8, round_to=1, hole=(-W/2+.045, .11, W/2-.045, H-.05), cut='Z', dens={'y': .15, 'z': .05}); B.box('rear', (0, (H+.05)/2+.03, zb-.001), (W-.07, H-.20, .002), coil, 0, 'z', .3); B.box('kick', (0, .035, -.01), (W-.05, .07, D-.14), vent(.014), 0, 'XxZ', .6)
    B.box('liner', (0, H/2+.03, zb+.05), (W-.09, H-.16, .006), liner, 0, 'Z', .35); B.box('split', (0, cut, -.02), (W-.088, .05, zf-zb-.10), liner, .004, 'YyZ', .35)
    for i, y in enumerate((.36, .62, .88, 1.10)):
        with B.move(spin(rz=(0, 11, 0, -8)[i] if bad else 0, at=(0, y-(.04 if bad and i % 2 else 0), -.03))): B.box('shelf', (0, 0, 0), (W-.10, .012, .42), shelf_glass, 0, 'YyZ', .45, upto=1)
    B.box('drawer', (0, .20, -.02), (W-.12, .17, .40), plastic((.62, .68, .67), .3), .008, 'XxYZ', .4, upto=1)
    gasket = plastic((.30, .31, .30), .8); th = .062; zd = zf+.006+th/2; g = B.n(6, 3, 1) if bad else 1
    def door(name, y0, y1, hy0, hy1, top):
        h = y1-y0; y = (y0+y1)/2; B.box(f'{name}', (0, y, zd), (W, h, th), fridge_door(V, top), .012, 'XxYyZ', 1.15, round_to=1, grid=g, dens={'y': .5}); B.box(f'{name}in', (0, y, zd-th/2), (W-.03, h-.03, .012), liner, 0, 'z', .35); B.box(f'{name}seal', (0, y, zd-th/2-.003), (W-.022, h-.022, .01), gasket, 0, 'XxYy', .35, upto=1)
        x = W/2-.07; grip = plastic((.10, .102, .105), .4); hh = hy1-hy0; B.tube(f'{name}grip', curve([(x, hy0, zd+th/2), (x, hy0+.02, zd+th/2+.034), (x, hy0+hh*.35, zd+th/2+.040), (x, hy1-hh*.35, zd+th/2+.040), (x, hy1-.02, zd+th/2+.034), (x, hy1, zd+th/2)], B.n(3, 1, 1)), .011, grip if V else steel(rough=.3, axis=1), (8, 6, 4), den=1)
        if not top: [B.box(f'rack{i}', (0, y0+.15+i*.36, zd-th/2-.05), (W-.14, .07, .085), plastic((.66, .70, .69), .3), .006, 'XxYyz', .35, upto=0) for i in range(3)]
    door('ice', cut+.006, H, 1.375, 1.60, True); B.box('badge', (-W/2+.11, H-.07, zd+th/2+.001), (.12, .032, .004), badge, .001, 'XxYyZ', 1.6, upto=1)
    # A porta de baixo é um nó próprio, com a dobradiça em x = -0,345: pronta para abrir.
    B.node = 'door'; hinge = (-W/2+.015, 0, zd)
    with B.move(spin(ry=-62, rz=-2.5, at=(hinge[0], -.012, hinge[2])) if bad else spin(at=hinge)), B.move(spin(at=(-hinge[0], 0, -hinge[2]))): door('main', .075, cut-.004, .88, 1.255, False)
    B.node = ''; B.box('cover', (-W/2+.045, H+.003, zd-.03), (.07, .012, .06), plastic((.25, .25, .24)), .003, 'XxYZz', .5, upto=0)


def fridge_steel(B, V):
    """Geladeira de cozinha industrial, rasa, com duas folhas em pé e a grelha do motor em cima. Quebrada: folhas amassadas, uma entreaberta, grelha solta de um lado."""
    W, H, D = .9, 1.94, .5; zb, zf = -D/2, .19; s = lambda c: steel(np.array((.62, .63, .635)), .36, 1, .8, True, 1.5)(c); y0, y1 = .12, 1.70; bad = V == 'broken'; g = B.n(9, 4, 1) if bad else 1
    B.box('body', (0, (H+.10)/2, (zb+zf)/2), (W, H-.10, zf-zb), s, .008, 'XxYyZz', .7, round_to=1, dens={'y': .15, 'z': .05, 'Z': .4}); [B.lathe_at('foot', (x, 0, z), [(.028, 0), (.028, .012), (.017, .02), (.017, .10)], steel(rough=.35), upto=2) for x in (-.39, .39) for z in (zb+.06, zf-.05)]; B.box('rear', (0, 1, zb-.001), (W-.02, 1.7, .002), coil, 0, 'z', .25)
    if bad: B.box('inside', (W/4, (y0+y1)/2, zf+.001), (W/2-.03, y1-y0-.03, .002), dark, 0, 'Z', .2)
    with B.move(spin(rz=-7, rx=4, at=(-.43, y1+.01, 0)) if bad else spin()), B.move(spin(at=(.43, -y1-.01, 0)) if bad else spin()): B.box('hood', (0, (y1+H)/2+.004, zf+.024), (W, H-y1-.014, .048), vent(.02, (.50, .51, .51)), .006, 'XxYyZ', .9, round_to=1); B.box('dial', (.30, 1.82, zf+.05), (.15, .062, .008), dial, .002, 'XxYyZ', 1.6, upto=1); B.box('badge', (-.30, 1.82, zf+.05), (.16, .042, .004), badge, .001, 'XxYyZ', 1.5, upto=1)
    def dent(p):  # duas mossas por folha, para dentro
        d = sum(k*np.exp(-(((p[:, 0]-x)/a)**2+((p[:, 1]-y)/b)**2)) for x, y, a, b, k in ((-.24, .62, .15, .20, .066), (-.16, 1.34, .11, .14, .046), (.25, 1.02, .16, .22, .072), (.20, .36, .12, .11, .042))); return p-np.stack([0*d, 0*d, d*smooth(zf-.01, zf+.05, p[:, 2])], 1)
    for k in (-1, 1):
        open_ = bad and k > 0; hinge = (k*(W/2-.01), -.014 if open_ else 0, zf+.03)
        with B.move(spin(ry=24 if open_ else 0, rz=-1.6 if open_ else 0, at=hinge)), B.move(spin(at=(-hinge[0], 0, -hinge[2]))):
            if bad: B.stack.append(dent)
            B.box('leaf' if k > 0 else 'leaf2', (k*W/4, (y0+y1)/2, zf+.030), (W/2-.006, y1-y0-.006, .046), s, .006, 'XxYyZz' if open_ else 'XxYyZ', 1.1, round_to=1, grid=g, dens={'z': .4}); B.box('seal', (k*W/4, (y0+y1)/2, zf+.004), (W/2-.02, y1-y0-.02, .008), plastic((.05, .05, .05)), 0, 'XxYy', .3, upto=0); x = k*.038
            B.tube('grip', [(x, .80, zf+.082), (x, 1.28, zf+.082)], .012, steel(rough=.3, axis=1), (10, 6, 4), den=1, caps=True); [B.tube('grips', [(x, y, zf+.05), (x, y, zf+.082)], .008, steel(rough=.3), (8, 4), upto=1) for y in (.84, 1.24)]; [B.box('hinge', (k*(W/2-.03), y, zf+.056), (.05, .03, .010), steel(rough=.35), .002, 'XxYyZ', .8, upto=0) for y in (.18, 1.64)]
            if bad: B.stack.pop()


def dial(c):
    c.base((.06, .062, .065), .4)
    if not c.look['lit']: return
    im = text('-2 °C', 140, (150, 230, 180, 255), 'consolab.ttf'); col, a = c.image(im, .014, .012, .09, c.tall-.012); c.blend(a, col); c.blend(c.disc(.118, c.tall/2, .009), (.5, .12, .12), .4, 0, .001)


# ---------------------------------------------------------------- bebedouro
def cooler_front(c):
    enamel((.80, .81, .79), .38)(c); im = text('FONTE CLARA', 120, (48, 92, 128, 255), 'ariblk.ttf'); col, a = c.image(im, c.w/2-.085, c.tall-.10, c.w/2+.085, c.tall-.10+.17*im.height/im.width); c.blend(a, col, .5); seam(c, [(.02, .02, c.w-.02, .02), (.02, .02, .02, c.tall-.02), (c.w-.02, .02, c.w-.02, c.tall-.02), (.02, c.tall-.02, c.w-.02, c.tall-.02)]); screws(c, [(x, .045) for x in (.04, c.w-.04)], .003)


def cooler(B, V):
    """Bebedouro de galão. O galão e a água são do jogo (GadgetView), que os esvazia: aqui só o móvel e a boca."""
    white = enamel((.80, .81, .79), .38); pale = plastic((.74, .75, .73), .4); W, D = .32, .32
    B.box('kick', (0, .025, -.005), (W-.03, .05, D-.03), vent(.012), 0, 'XxZz', .6); B.box('case', (0, .345, 0), (W, .59, D), white, .012, 'XxYyz', .9, round_to=1, dens={'z': .3, 'y': .2}); B.box('front', (0, .345, D/2+.002), (W-.02, .565, .008), cooler_front, .003, 'XxYyZ', 1.3, upto=2)
    # Nicho das torneiras: fundo, duas laterais e o topo.
    B.box('back', (0, .77, -.07), (W, .27, D-.14), white, .008, 'XxZz', .9, round_to=1, dens={'z': .3}); [B.box(f'cheek{k}', (k*(W/2-.012), .77, .08), (.024, .27, .14), white, .005, 'XxZ', .9, round_to=1) for k in (-1, 1)]; B.box('head', (0, .945, 0), (W, .09, D), white, .014, 'XxYyZz', .9, round_to=1, dens={'z': .3})
    B.box('tray', (0, .646, .095), (W-.06, .014, .115), plastic((.12, .125, .13), .5), .003, 'XxYZ', 1, upto=1)
    for k, col in ((-1, (.16, .32, .56)), (1, (.62, .15, .11))):
        B.tube(f'tap{k}', curve([(k*.06, .835, .035), (k*.06, .835, .085), (k*.06, .80, .092)], B.n(4, 2, 1)), .010, pale, (10, 6, 4), den=1, caps=True, upto=1); B.box(f'lever{k}', (k*.06, .856, .078), (.030, .014, .046), plastic(col, .4), .004, 'XxYyZz', 1.2, upto=1)
    B.lathe('collar', [(.150, .988), (.150, .998), (.128, 1.012), (.112, 1.030), (.0, 1.030)], pale, (28, 16, 8), 40, .9)
    with B.move(spin(at=(W/2+.042, 0, -.02))): B.lathe('cups', [(.036, .52), (.040, .53), (.040, .90), (.036, .91), (0, .91)], plastic((.78, .76, .70), .45), (16, 10, 6), 40, .8); B.box('clip', (-.03, .72, 0), (.03, .05, .05), pale, .003, 'YyZz', .6, upto=0)


# ---------------------------------------------------------------- montagem
# id: (modelo, aparência, folha, lado da folha, lado do normal, brilho, no chão). Quem divide a folha é pintado junto.
ITEMS = {}
for v in ('', 'used', 'broken'):
    s = f'_{v}' if v else ''
    ITEMS[f'vending{s}'] = (vending, v, f'vending{s}', 2048, 1024, 1.35 if v != 'broken' else 0, True); ITEMS[f'waiting_seats{s}'] = (waiting_seats, v, f'waiting_seats{s}', 1024, 1024, 0, True); ITEMS[f'office_chair{s}'] = (office_chair, v, f'office_chair{s}', 1024, 1024, 0, True)
    ITEMS[f'pc_set{s}'] = (pc_set, v, f'pc{s}', 1024, 1024, 0, False); ITEMS[f'pc_monitor{s}'] = (monitor(0), v, f'pc{s}', 1024, 1024, 1.6 if v != 'broken' else 0, False)
    if v != 'broken': ITEMS[f'pc_monitor_b{s}'] = (monitor(1), v, f'pc{s}', 1024, 1024, 1.6, False)
    ITEMS[f'fridge{s}'] = (fridge, v, f'fridge{s}', 2048, 1024, 0, True)
for i, (m, sheet, side) in {'vending': (vending, 'vending', 2048), 'waiting_seats': (waiting_seats, 'waiting_seats', 1024), 'pc_set': (pc_set, 'pc', 1024), 'pc_monitor': (monitor(0), 'pc', 1024)}.items(): ITEMS[f'{i}_clean_broken'] = (m, 'broken', f'{sheet}_clean_broken', side, 1024, 0, not i.startswith('pc'))
ITEMS['fridge_steel'] = (fridge_steel, 'used', 'fridge_steel', 1024, 1024, 0, True); ITEMS['fridge_steel_broken'] = (fridge_steel, 'broken', 'fridge_steel_broken', 1024, 1024, 0, True); ITEMS['cooler'] = (cooler, 'used', 'cooler', 1024, 1024, 0, True)


def make(sheet, paint=True):
    """Modela e pinta tudo que divide a folha. Devolve {id: [níveis]}, a folha e os dados."""
    global FRESH; FRESH = '_clean_' in sheet
    ids = [i for i, t in ITEMS.items() if t[2] == sheet]; t = ITEMS[ids[0]]; charts, built = {}, {}
    for i in ids:
        model, V, *_ = ITEMS[i]; pre = '' if len(ids) == 1 else 'set:' if 'set' in i else 'mon:'; levels = []; own = {}
        for lod in range(3):
            B = Build(lod, own); model(B, V); levels.append(B)
        for k, c in own.items():
            if pre+k not in charts: c.key = k; charts[pre+k] = c
        for B in levels:
            for L in B.sub.values(): L[:] = [(pre+q[0], *q[1:]) for q in L]
        built[i] = levels
    A = Atlas(charts, t[3]); tris = []
    if not paint: return ids, built, A
    A.raster()
    for i in ids:
        if i.startswith('pc_monitor') and len(tris) > 1: continue
        tris += [[p[idx] for L in built[i][0].sub.values() for _, p, _, _, idx in L]]
    # Cada modelo faz sombra só em si mesmo.
    A.occlude_by = tris; look = {**LOOKS['fresh' if FRESH else t[1]], 'lit': 0 if t[1] == 'broken' else 1}
    if sheet == 'fridge_steel_broken': look['rust'] = LOOKS['used']['rust']
    if len(tris) == 1: A.occlude([x for x in tris[0]], t[6])
    else:
        everything = A.charts; ao = None
        for pre, q in zip(('mon:', 'set:') if ids[0].startswith('pc_monitor') else ('set:', 'mon:'), tris): A.charts = {k: c for k, c in everything.items() if k.startswith(pre)}; A.occlude(q, pre == 'set:', .008); ao = A.ao.copy() if ao is None else np.minimum(ao, A.ao)
        A.charts, A.ao = everything, ao
    A.paint(look); return ids, built, A


def material(name, maps, glow=0): e = dict(name=name, kind='opaque', color=[1, 1, 1, 1], metal=0, rough=1, cutoff=0, twoSided=False, leaf=False, bump=1, c=maps['c'], n=maps['n'], m=maps['m']); return {**e, 'e': maps['e'], 'glow': glow} if glow else e


def build(sheet, shots=None, paint=True):
    from gltfio import Writer
    ids, built, A = make(sheet, paint); glow = max(ITEMS[i][5] for i in ids); maps = None if shots else A.save(sheet, ITEMS[ids[0]][4], glow > 0) if paint else {k: f'{sheet}_{k}.'+('png' if k == 'm' else 'jpg') for k in ('cnme' if glow else 'cnm')}; split = sheet.startswith('pc')
    if sheet == 'vending' and not shots: cans(A)
    for i in ids:
        mats = {'body': f'{sheet}__body', 'screen': f'{sheet}__screen'}; levels = [parts_of(B, A, i, mats) for B in built[i]]; tris = [sum(len(p.idx) for p, _ in L.values()) for L in levels]; q = np.concatenate([p.pos for p, _ in levels[0].values()]); lo, hi = q.min(0), q.max(0); print(i, 'tris', tris, 'de', lo.round(3), 'a', hi.round(3), 'px/m', round(A.den), flush=True)
        if shots: yield i, levels, A; continue
        w = Writer(); order = []
        for n, L in enumerate(levels):
            for node in dict.fromkeys(k[0] for k in L): name = f'{i}_LOD{n}' if not node else f'{i}_{node}_LOD{n}'; group = [v for k, v in L.items() if k[0] == node]; w.node(name, w.mesh_t(name, group)); order += [p.mat for p, _ in group]
        w.save(MODELS/f'{i}.glb'); order = list(dict.fromkeys(order)); e = dict(id=i, size=[round(float(x), 3) for x in hi-lo], tris=tris, err=[0]*3, src='tools/unity/art/furniture.py', tris0=max(tris[0], 501), big=A.side > 1024, leaf=False, materials=[material(m, maps, ITEMS[i][5] if ('screen' in m or not split) else 0) for m in order], order=order); MAN.mkdir(parents=True, exist_ok=True); (MAN/f'{i}.json').write_text(json.dumps(e), 'utf8')


CANS = {'can_cola': 0, 'can_limao': 1, 'can_guarana': 2, 'can_uva': 3}


def soda(B, k):
    """Lata solta, com a origem no meio: o rótulo da vitrine repete a cada meia volta, sem emenda; fundo e tampa usam a faixa de metal dele."""
    W, T = 2*math.pi*.033, .1526; prof = [((0, .004, T), (.026, 0, .127)), ((.026, 0, 0), (.033, .007, .0099)), ((.033, .007, .0099), (.033, .109, .1119)), ((.033, .109, .1119), (.027, .119, .1236)), ((.027, .119, .1236), (.026, .122, .127)), ((.026, .122, .127), (0, .119, T))]
    for half in (0, math.pi):
        th = np.linspace(0, math.pi, B.n(8, 5, 3)+1)
        for a, b in prof:
            d = unit(np.array((b[1]-a[1], a[0]-b[0]))); P = np.stack([np.stack([r*np.sin(th+half), np.full(len(th), y-.061), r*np.cos(th+half)], 1) for r, y, _ in (a, b)]); N = np.stack([np.stack([d[0]*np.sin(th+half), np.full(len(th), d[1]), d[0]*np.cos(th+half)], 1)]*2)
            B.patch(f'can{k}', P, N, W*(.25+.5*th/math.pi), np.array((a[2], b[2])), W, T, None)


def cans(A):
    """Latas que caem da máquina: malha pequena na folha dela, sem textura nova."""
    from gltfio import Writer
    body = next(m for m in json.loads((MAN/'vending.json').read_text('utf8'))['materials'] if m['name'] == 'vending__body')
    for i, k in CANS.items():
        w = Writer(); tris = []
        for n in range(3):
            B = Build(n, {}); soda(B, k); L = parts_of(B, A, i, {'body': 'vending__body'}); w.node(f'{i}_LOD{n}', w.mesh_t(f'{i}_LOD{n}', list(L.values()))); tris.append(sum(len(p.idx) for p, _ in L.values()))
        w.save(MODELS/f'{i}.glb'); print(i, 'tris', tris, flush=True); e = dict(id=i, size=[.066, .122, .066], tris=tris, err=[0]*3, src='tools/unity/art/furniture.py', tris0=501, big=True, leaf=False, materials=[body], order=['vending__body']); (MAN/f'{i}.json').write_text(json.dumps(e), 'utf8')


# Alvos das prévias de perto: ponto, giro, altura da câmera e quanto cabe no quadro (m).
CLOSE = {'vending': (((.2, 1.25, .38), 22, 6, .95), ((-.1, .45, .38), -25, 12, .95)), 'waiting': (((.8, .5, 0), 30, 18, 1.0),), 'office': (((0, .5, 0), 40, 25, .75), ((0, .1, 0), 30, 25, .6)), 'fridge': (((.05, 1.35, .3), 25, 8, .9),), 'pc': (((.05, .8, .2), 15, 40, .6), ((.3, .25, .2), 25, 15, .6))}


if __name__ == '__main__':
    cmd, args = sys.argv[1], sys.argv[2:]; out = args.pop(0) if cmd == 'preview' else None; want = args or list(ITEMS); sheets = list(dict.fromkeys(ITEMS[i][2] for i in want))
    for s in sheets:
        for got in build(s, out, cmd != 'mesh'):  # mesh: só a malha, quando as folhas não mudam
            i, levels, A = got
            if i not in want: continue
            views = [('frente', 28, 10, 1.15, 0), ('costas', 205, 18, 1.15, 0)] if not i.startswith('pc_set') else [('frente', 24, 38, 1.15, 0)]
            for name, yaw, pitch, zoom, lod in views: render([v for v in levels[lod].values()], A, f'{out}/{i}_{name}.jpg', yaw, pitch, 900, zoom)
            for n, (look, yaw, pitch, span) in enumerate(CLOSE.get(i.split('_')[0], ())): render([v for v in levels[0].values()], A, f'{out}/{i}_perto{n}.jpg', yaw, pitch, 1100, 1, look, span)
            for lod in (1, 2): render([v for v in levels[lod].values()], A, f'{out}/{i}_LOD{lod}.jpg', 28, 10, 450, 1.1)
