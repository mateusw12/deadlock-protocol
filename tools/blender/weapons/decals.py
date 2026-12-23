"""Printed markings (fictional). Run with the system Python (Pillow): python decals.py"""
from PIL import Image, ImageDraw, ImageFont
import os
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'tex')
B, R = 'C:/Windows/Fonts/bahnschrift.ttf', 'C:/Windows/Fonts/consolab.ttf'


def text(name, lines, w=512, h=128, bar=None):
    im = Image.new('RGBA', (w, h), (255, 255, 255, 0)); d = ImageDraw.Draw(im)
    y = 6
    for t, s, f in lines:
        d.text((8, y), t, font=ImageFont.truetype(f, s), fill=(255, 255, 255, 255)); y += int(s * 1.12)
    if bar: d.rectangle(bar, fill=(255, 255, 255, 255))
    im.save(f'{D}/d_{name}.png')


text('carbine', [('KORV-7', 62, B), ('CMP / LOT 0417-C  UNIT 12', 27, R)])
text('smg', [('TESSIN 4', 62, B), ('PDW / LOT 2210-F  UNIT 03', 27, R)])
text('shotgun', [('BASTRA 12', 62, B), ('BREACH / LOT 0893-A', 27, R)])
text('marksman', [('HALVOR LR', 62, B), ('PRECISION / LOT 0051-H', 27, R)])
text('pistol', [('VESK 9', 74, B)], 420, 96)
text('lmg', [('ORDAN 60', 62, B), ('SUPPORT / LOT 1172-B', 27, R)])
text('bullpup', [('SILTE X2', 62, B), ('COMPACT / LOT 0308-K', 27, R)])
text('dmr', [('LYNGE 5', 62, B), ('RANGE / LOT 0740-D', 27, R)])
text('drum', [('MOLK 20', 62, B), ('ASSAULT / LOT 0966-E', 27, R)])
text('revolver', [('TARN .6', 84, B)], 420, 96)
text('box', [('200 RDS  LINKED', 62, B)], 512, 96)
text('num', [('07', 110, B)], 150, 128)
text('warn', [('CAUTION  HOT SURFACE', 40, B), ('KEEP CLEAR OF VENTS', 26, R)], 512, 96)
# selector marks and hazard stripes
im = Image.new('RGBA', (256, 64), (255, 255, 255, 0)); d = ImageDraw.Draw(im)
for x in range(-64, 256, 44): d.polygon([(x, 64), (x + 40, 0), (x + 62, 0), (x + 22, 64)], fill=(255, 255, 255, 255))
im.save(f'{D}/d_stripe.png')
im = Image.new('RGBA', (64, 64), (255, 255, 255, 0)); d = ImageDraw.Draw(im)
d.polygon([(8, 32), (52, 8), (52, 56)], fill=(255, 255, 255, 255)); im.save(f'{D}/d_arrow.png')

# ---- third set
text('autopistol', [('WISP 18', 62, B), ('AUTO / LOT 0615-M', 27, R)])
text('pdw', [('NIMBET 50', 62, B), ('PDW / LOT 1408-J', 27, R)])
text('battle', [('HARROK 7', 62, B), ('HEAVY / LOT 0222-G', 27, R)])
text('scout', [('SKARN 3', 62, B), ('LIGHT / LOT 0957-P', 27, R)])
text('rotary', [('VORTIGA 6', 62, B), ('ROTARY / LOT 0011-R', 27, R)])
text('knife', [('SLIVR', 84, B)], 260, 96)
text('karambit', [('TALU', 84, B)], 230, 96)


def scroll(name, w, h, seed):
    """Hand-engraving style panel: border, vines ending in spirals, leaves and a hatched ground."""
    import math, random
    rnd = random.Random(seed); S = 3; W, H = w * S, h * S
    im = Image.new('L', (W, H), 0); d = ImageDraw.Draw(im)
    for i in range(-H, W, 15): d.line([(i, H), (i + H, 0)], fill=70, width=2)
    m = 20 * S
    def leaf(x, y, a, l):
        P = [(x + math.cos(a + o) * l * t, y + math.sin(a + o) * l * t) for t, o in ((0, 0), (.45, -.42), (1, 0), (.45, .42))]
        d.polygon(P, fill=0); d.line(P + P[:1], fill=255, width=4 * S // 3); d.line([P[0], P[2]], fill=200, width=S)
    def spiral(cx, cy, r, a0, s, depth=0):
        P = []; n = 90
        for i in range(n + 1):
            t = i / n; q = r * (1 - t) ** 1.15; a = a0 + s * t * 4.4 * math.pi
            P.append((cx + q * math.cos(a), cy + q * math.sin(a)))
        d.ellipse([cx - r * 1.03, cy - r * 1.03, cx + r * 1.03, cy + r * 1.03], fill=0)
        d.line(P, fill=255, width=int(r * .10) + S, joint='curve')
        for i in range(3, 52, 6):
            x, y = P[i]; a = math.atan2(y - cy, x - cx); leaf(x, y, a + s * .9, r * .34 * (1 - i / 80))
        d.ellipse([cx - r * .12, cy - r * .12, cx + r * .12, cy + r * .12], fill=255)
    r = H * .30; n = max(2, round((W - 2 * m) / (r * 2.2))); st = (W - 2 * m) / n
    mid = [(m + st * i / 12, H / 2 + math.sin(i / 12 * math.pi) * H * .16) for i in range(12 * n + 1)]
    for i in range(n):
        s = 1 if i % 2 else -1
        spiral(m + st * (i + .5), H / 2 + s * H * .07, r, s * 1.57 + math.pi, s)
        for q in (-1, 1): spiral(m + st * (i + .5) + q * st * .40, H / 2 - s * H * .29, r * .42, s * 1.57, -s)
    d.line(mid, fill=235, width=5 * S)
    for o, k in ((3, 5), (13, 2)): d.rounded_rectangle([o * S, o * S, W - o * S, H - o * S], 16 * S, outline=255, width=k * S)
    im = im.resize((w, h), Image.LANCZOS)
    o = Image.new('RGBA', (w, h), (255, 255, 255, 0)); o.putalpha(im); o.save(f'{D}/d_{name}.png')


scroll('engrave', 1024, 420, 3)

# ---- fourth set
text('pump', [('DRENMAR 8', 62, B), ('PUMP / LOT 0538-N', 27, R)])
text('minigun', [('KRONVALD 100', 58, B), ('HEAVY ROTARY / LOT 0034-T', 27, R)])
text('box100', [('100 RDS  LINKED', 58, B)], 512, 96)

# ---- fifth set
text('antimat', [('GRAVN .50', 62, B), ('ANTI-MATERIEL / LOT 0050-T', 27, R)])
text('precision', [('ILDER 10', 62, B), ('PRECISION / LOT 0763-V', 27, R)])
