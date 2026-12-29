"""Folha de marcas de parede (2 colunas por 4 linhas, células de 512): rachadura em diagonal, rachadura de pé, lasca, reboco caído com o tijolo à mostra; depois outra lasca, outros dois recortes de reboco caído (largo e baixo, alto e estreito) e outra rachadura de pé.
Desenho feito por código; o tijolo é red_brick_03 (Poly Haven, CC0), já no projeto.
Uso: python -I tools/unity/fx/cracks.py deadlock/Assets/Deadlock/Art/Textures/Surfaces deadlock/Assets/Deadlock/Render/Textures/Fx/cracks.png"""
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

SRC, OUT = sys.argv[1], sys.argv[2]
C, Q = 512, 1024  # desenha em dobro e reduz
rng = np.random.default_rng(77)


def noise(n, cells, octaves=4):
    out = np.zeros((n, n)); amp = 1; total = 0
    for _ in range(octaves):
        im = Image.fromarray((rng.random((cells+1, cells+1))*255).astype('uint8')).resize((n, n), Image.BICUBIC); out += np.asarray(im)/255*amp; total += amp; amp *= .55; cells *= 2
    return out/total


def blur(a, r): return np.asarray(Image.fromarray((np.clip(a, 0, 1)*255).astype('uint8')).filter(ImageFilter.GaussianBlur(r))).astype(float)/255


def walk(d, x, y, a, length, wide, depth, turn):
    """Traço que quebra em ângulos curtos, afina até sumir e solta ramos."""
    n = int(length/9); base = a
    for k in range(n):
        a = base+(a-base)*.55+rng.normal(0, turn); s = rng.uniform(5, 13); nx, ny = x+np.cos(a)*s, y+np.sin(a)*s; w = wide*(1-k/n)**.6*rng.uniform(.6, 1.15)
        d.line((x, y, nx, ny), fill=255, width=max(1, round(w))); x, y = nx, ny
        if not (30 < x < Q-30 and 30 < y < Q-30): return
        if depth and rng.random() < .045: walk(d, x, y, a+rng.choice((-1, 1))*rng.uniform(.5, 1.2), length*(1-k/n)*rng.uniform(.25, .6), w*.6, depth-1, turn*1.1)


def crack(starts, turn=.42):
    im = Image.new('L', (Q, Q), 0); d = ImageDraw.Draw(im)
    for x, y, a, l, w in starts: walk(d, x, y, a, l, w, 2, turn)
    return np.asarray(im).astype(float)/255


def cell(line, patch=None, brick=(0, 0)):
    """Junta fresta escura, beirada clara do lado de baixo (a luz vem de cima) e poeira em volta. `patch`: 0 a 1 onde o reboco caiu; `brick`: canto da foto do tijolo."""
    core = blur(line, 1.1); lip = np.clip(np.roll(core, 4, 0)-core, 0, 1); dust = blur(line, 9)
    rgb = np.zeros((Q, Q, 3))+np.array([26, 23, 20]); a = np.clip(core*1.25, 0, 1)*.92; light = lip*.38
    rgb = rgb*(1-light[..., None])+np.array([205, 200, 190])*light[..., None]; a = np.maximum(a, light); soft = np.clip(dust*1.1, 0, .22)*(1-a); rgb = (rgb*a[..., None]+np.array([60, 54, 46])*soft[..., None])/np.maximum(a+soft, 1e-4)[..., None]; a = a+soft
    if patch is not None:
        m = np.clip(patch, 0, 1); b = np.asarray(Image.open(f'{SRC}/red_brick_03_c.jpg').convert('RGB').crop((brick[0], brick[1], brick[0]+1228, brick[1]+1228)).resize((Q, Q), Image.LANCZOS)).astype(float)*np.array([.86, .8, .76])
        inner = blur(m, 3); shade = np.clip(1-(np.roll(m, 13, 0)*np.roll(m, 5, 1)), 0, 1); shade = blur(shade, 4)*m; raw = np.clip(inner*4*(1-inner), 0, 1)*(np.roll(inner, -5, 0) > inner)
        rough = noise(Q, 14); left = np.clip((rough-.56)*9, 0, 1)*m; b = b*(1-left[..., None]*.75)+np.array([150, 142, 130])*(left[..., None]*.75)  # restos de massa
        b *= (1-.62*shade)[..., None]; b = b*(1-raw[..., None]*.8)+np.array([196, 190, 178])*raw[..., None]*.8; rim = np.clip(blur(m, 5)*2.2, 0, 1)*(1-m); rgb = rgb*(1-m[..., None])+b*m[..., None]
        edge = rim*.5*(1-a); rgb = np.where((m < .02)[..., None], (rgb*a[..., None]+np.array([176, 170, 158])*edge[..., None])/np.maximum(a+edge, 1e-4)[..., None], rgb); a = np.maximum(a+edge*(m < .02), m)
    out = Image.fromarray(np.dstack([np.clip(rgb, 0, 255), np.clip(a, 0, 1)*255]).astype('uint8')); return out


def hole(cx, cy, rx, ry, rag):
    y, x = np.mgrid[0:Q, 0:Q]; r = np.hypot((x-cx)/rx, (y-cy)/ry); return np.clip((1-r+(noise(Q, 5, 6)-.5)*rag)*30, 0, 1)


cells = [cell(crack([(120, 110, .72, 1300, 7), (520, 470, 2.2, 420, 4)])), cell(crack([(500, 60, 1.55, 1250, 7), (505, 300, .5, 380, 4)], .36)),
         cell(crack([(170, 830, -.75, 1100, 6), (560, 480, .35, 420, 4), (520, 500, -1.9, 420, 4)]), hole(555, 480, 110, 80, 1.5)), cell(crack([(760, 330, -.6, 330, 5), (300, 700, 2.4, 360, 5), (740, 690, .5, 300, 4)]), hole(520, 510, 300, 225, 1.25))]
cells += [cell(crack([(640, 430, -.9, 480, 5), (430, 600, 2.5, 520, 5)]), hole(540, 520, 140, 130, 1.6), (500, 300)), cell(crack([(830, 520, .1, 260, 4), (260, 480, 3.5, 260, 4)]), hole(510, 560, 320, 140, 1.35), (300, 640)),
          cell(crack([(480, 200, -1.7, 300, 5), (560, 850, 1.3, 260, 4), (640, 560, .4, 380, 4)]), hole(500, 520, 170, 330, 1.5), (760, 120)), cell(crack([(560, 960, -1.75, 1150, 7), (520, 620, -.6, 420, 4)], .4))]
sheet = np.zeros((C*4, C*2, 4))
for k, im in enumerate(cells):
    a = np.asarray(im).astype(float); w = a[..., 3:]/255; pre = np.dstack([a[..., :3]*w, a[..., 3:]]); small = np.dstack([np.asarray(Image.fromarray(pre[..., c].astype(np.float32)).resize((C, C), Image.BOX)) for c in range(4)]); small[..., :3] /= np.maximum(small[..., 3:]/255, .004)
    low = small[..., 3] < 1.5; small[low, :3] = np.array([70, 64, 56]); small[:3], small[-3:], small[:, :3], small[:, -3:] = [np.array([70, 64, 56, 0])]*4; sheet[k//2*C:k//2*C+C, k % 2*C:k % 2*C+C] = small
Image.fromarray(np.clip(sheet, 0, 255).astype('uint8')).save(OUT)
