"""Clareia a neve baixada (Poly Haven, CC0): tira os riscos pretos das pegadas e alisa o relevo.
Uso, depois de surfaces.py: python tools/unity/art/snow.py. Rodar de novo não muda nada."""
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter

TEX = Path(__file__).resolve().parents[3]/'deadlock/Assets/Deadlock/Art/Textures/Surfaces'


def load(name): return np.asarray(Image.open(TEX/name).convert('RGB'), np.float32)


def save(name, a): Image.fromarray(a.clip(0, 255).astype(np.uint8)).save(TEX/name, quality=93)


c = load('snow_02_c.jpg')
if c.mean() < 200:
    lum = c.mean(axis=2)
    # A sombra das pegadas vira azulada e fraca, nunca preta.
    d = np.clip((lum-lum.mean())*.12, -10, 8)[..., None]
    save('snow_02_c.jpg', np.array((232, 236, 244), np.float32)+d*np.array((1.3, 1.1, .7), np.float32))
    n = load('snow_02_n.jpg'); save('snow_02_n.jpg', np.array((128, 128, 255), np.float32)*.55+n*.45)
r = load('asphalt_snow_c.jpg')
if r.mean() < 150:
    save('asphalt_snow_c.jpg', 112+r*.68*np.array((.98, 1.0, 1.05), np.float32))
print('ok', load('snow_02_c.jpg').mean(), load('asphalt_snow_c.jpg').mean())
