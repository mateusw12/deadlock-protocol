"""Printed markings (fictional). Run with the system Python (Pillow): python decals.py"""
from PIL import Image, ImageDraw, ImageFont
import os
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'tex')
B, R = 'C:/Windows/Fonts/bahnschrift.ttf', 'C:/Windows/Fonts/consolab.ttf'


def text(name, lines, w, h):
    im = Image.new('RGBA', (w, h), (255, 255, 255, 0)); d = ImageDraw.Draw(im); y = 4
    for t, s, f in lines:
        f = ImageFont.truetype(f, s); d.text(((w - d.textlength(t, font=f)) / 2, y), t, font=f, fill=(255, 255, 255, 255)); y += int(s * 1.1)
    im.save(f'{D}/d_{name}.png')


text('frag', [('CRC 3', 86, B), ('LOTE 118-E', 38, R)], 256, 150)
text('smoke', [('CRR 6', 84, B), ('FUMO', 60, B), ('LOTE 052-N', 34, R), ('ABRE AO PARAR', 28, R)], 256, 256)
text('flash', [('VGL 2', 80, B), ('LUZ', 60, B), ('LOTE 207-V', 34, R)], 256, 224)
