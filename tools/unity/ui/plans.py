"""Plantas das fases em branco com alfa (a interface tinge): topo da imagem é +Z do Unity, direita é +X. Lê tools/_cache/ui-plans.json."""
import json, os
from math import cos, sin
from PIL import Image, ImageDraw
ROOT = os.path.join(os.path.dirname(__file__), '..', '..', '..')
PX, SS = 5, 2   # pixels por metro, superamostragem
for l in json.load(open(os.path.join(ROOT, 'tools/_cache/ui-plans.json'))):
    a, b = l['bounds']['min'], l['bounds']['max']; W, H = round((b[0]-a[0])*PX*SS), round((b[2]-a[2])*PX*SS)
    im = Image.new('L', (W, H)); d = ImageDraw.Draw(im)
    for step in range(3):   # chão, obstáculo baixo, parede
        for x, y, z, sx, sy, sz, ry in l['solids']:
            top, low = y + sy/2, y - sy/2; floor = sy <= .6 and sx*sz > 12
            kind = (0 if top <= 2 else -1) if floor else -1 if top < .9 or low > 2.4 else 2 if top > 2 else 1
            if kind != step: continue
            c, s = cos(ry), sin(ry)
            d.polygon([((b[0] - (x + u*c + v*s))*PX*SS, (b[2] - (z - u*s + v*c))*PX*SS) for u, v in ((-sx/2,-sz/2),(sx/2,-sz/2),(sx/2,sz/2),(-sx/2,sz/2))], fill=(46, 120, 255)[step])
    im = im.resize((W//SS, H//SS), Image.LANCZOS); o = Image.new('RGBA', im.size, (255,)*3 + (0,)); o.putalpha(im)
    o.save(os.path.join(ROOT, 'deadlock/Assets/Deadlock/UI/Dev/Resources/DeadlockUiDemo', f"plan_{l['id']}.png"), optimize=True); print(l['id'], o.size)
