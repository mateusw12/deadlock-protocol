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
