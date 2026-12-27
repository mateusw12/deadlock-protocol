"""Junta as fileiras de outfit_sheet.py e escreve o id: outfit_labels.py <saida.jpg> <id,id,...> <fileira.png ...>"""
import sys
from PIL import Image, ImageDraw, ImageFont
out, ids, *rows = sys.argv[1:]; ids = ids.split(','); rows = [Image.open(r).convert('RGB') for r in rows]; w, h = rows[0].size; bar = 52
im = Image.new('RGB', (w, (h + bar) * len(rows)), (24, 26, 30)); d = ImageDraw.Draw(im); f = ImageFont.truetype('arialbd.ttf', 32)
for r, i in enumerate(rows): im.paste(i, (0, r * (h + bar)))
for n, k in enumerate(ids): d.text(((n % 3 + .5) * w / 3, (n // 3) * (h + bar) + h + bar / 2), k, font=f, fill=(235, 235, 235), anchor='mm')
im.save(out, quality=90)
