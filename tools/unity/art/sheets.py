"""Junta as fotos de ArtShots em folhas com o id embaixo. Uso: python sheets.py <pasta das fotos> <saida.png> [prefixo] [colunas]"""
import sys, math
from pathlib import Path
from PIL import Image, ImageDraw

src, out = Path(sys.argv[1]), Path(sys.argv[2]); prefix = sys.argv[3] if len(sys.argv) > 3 else ''; cols = int(sys.argv[4]) if len(sys.argv) > 4 else 4
files = sorted(f for f in src.glob('*.png') if f.name.startswith(prefix))
W, H = 400, 320
sheet = Image.new('RGB', (W*cols, (H+18)*math.ceil(len(files)/cols)), (20, 20, 20)); d = ImageDraw.Draw(sheet)
for i, f in enumerate(files):
    x, y = (i % cols)*W, (i//cols)*(H+18); sheet.paste(Image.open(f).convert('RGB'), (x, y)); d.text((x+6, y+H+3), f.stem, fill=(235, 235, 235))
sheet.save(out); print(out, len(files), sheet.size)
