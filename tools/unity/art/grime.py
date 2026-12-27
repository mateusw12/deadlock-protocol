"""Folha de sujeira das fases (4x4 células de 512): vazamento, asfalto quebrado, papelão, folhas secas, grafite, papéis, óleo, cartazes e sombra de contato.
Uso: python -I grime.py <pasta com os conjuntos do ambientCG já abertos> <saída.png>
Fontes CC0 (ambientcg.com): GraffitiSet001 AsphaltDamageSet001 AsphaltDamageSet002 CardboardSet001 LeafSet014 LeafSet022 Leaking004 Leaking008. O resto é desenhado aqui."""
import glob, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageEnhance

SRC, OUT = sys.argv[1], sys.argv[2]
N, C = 2048, 512
rng = np.random.default_rng(41)
sheet = Image.new("RGBA", (N, N), (0, 0, 0, 0))


def load(name, size=1024):
    c = Image.open(glob.glob(f"{SRC}/{name}/*_Color.jpg")[0]).convert("RGB").resize((size, size), Image.LANCZOS)
    a = Image.open(glob.glob(f"{SRC}/{name}/*_Opacity.jpg")[0]).convert("L").resize((size, size), Image.LANCZOS)
    c.putalpha(a)
    return c


def noise(n, cells, octaves=4):
    out = np.zeros((n, n)); amp = 1; total = 0
    for _ in range(octaves):
        g = rng.random((cells + 1, cells + 1)); g[-1] = g[0]; g[:, -1] = g[:, 0]
        im = Image.fromarray((g * 255).astype("uint8")).resize((n, n), Image.BICUBIC)
        out += np.asarray(im) / 255 * amp; total += amp; amp *= 0.5; cells *= 2
    return out / total


def put(cell, im, sub=1, at=(0, 0)):
    """Encaixa a imagem na célula, com 3 px de folga para o mipmap não puxar a vizinha."""
    s = C // sub; im = im.convert("RGBA").resize((s - 6, s - 6), Image.LANCZOS)
    sheet.paste(im, (cell % 4 * C + at[0] * s + 3, cell // 4 * C + at[1] * s + 3))


def rgba(rgb, a):
    out = np.zeros(a.shape + (4,), "uint8"); out[..., :3] = np.clip(rgb, 0, 255); out[..., 3] = np.clip(a * 255, 0, 255); return Image.fromarray(out)


def soft(im, top):
    """Some nas laterais (e no alto), em linha torta: o recorte reto da célula aparecia na parede."""
    q = np.asarray(im).copy(); h, w = q.shape[:2]; r = np.random.default_rng(5); jag = np.interp(np.arange(h), np.linspace(0, h, 24), r.uniform(.06, .2, 24))[:, None]
    s = lambda v: np.clip(v, 0, 1) ** 2 * (3 - 2 * np.clip(v, 0, 1)); x = (np.arange(w) / (w - 1))[None]; f = s((x - .01) / jag) * s((.99 - x) / jag[::-1])
    if top: f = f * s((np.arange(h) / (h - 1))[:, None] / np.interp(np.arange(w), np.linspace(0, w, 30), r.uniform(.03, .14, 30))[None])
    q[..., 3] = (q[..., 3] * f).astype("uint8"); return Image.fromarray(q)


put(0, soft(load("Leaking004"), True)); put(1, soft(load("Leaking008"), False))
crack = load("AsphaltDamageSet001"); put(2, crack); put(3, load("AsphaltDamageSet002"))
put(4, ImageEnhance.Color(ImageEnhance.Brightness(load("CardboardSet001")).enhance(0.8)).enhance(0.8))

# Folhas secas: as de verdade, passadas de verde para marrom, espalhadas em monte e soltas.
leaves = []
for name in ("LeafSet014", "LeafSet022"):
    im = load(name)
    for j in range(2):
        for i in range(3):
            leaves.append(im.crop((int(i * 341.3), j * 512, int((i + 1) * 341.3), (j + 1) * 512)))


def dry(im):
    a = np.asarray(im).astype(float); lum = a[..., :3].mean(-1, keepdims=True) / 150
    tone = np.array([[122, 78, 38], [96, 60, 32], [142, 104, 48], [74, 48, 30], [150, 84, 36]][rng.integers(5)], float) * rng.uniform(0.7, 1.1)
    return Image.fromarray(np.dstack([np.clip(lum * tone, 0, 255), a[..., 3:]]).astype("uint8"))


for cell, count, spread in ((5, 230, 0.2), (6, 34, 0.27)):
    big = Image.new("RGBA", (1024, 1024), (90, 62, 34, 0))
    for _ in range(count):
        s = int(rng.uniform(62, 100)); leaf = dry(leaves[rng.integers(len(leaves))]).resize((int(s * 0.67), s), Image.LANCZOS).rotate(rng.uniform(0, 360), expand=True, resample=Image.BICUBIC)
        x, y = (rng.normal(512, 1024 * spread, 2)).astype(int)
        if not (60 < x < 964 and 60 < y < 964): continue
        dark = Image.new("RGBA", leaf.size, (12, 9, 6, 0)); dark.putalpha(leaf.getchannel("A").point(lambda v: v // 2)); big.alpha_composite(dark, (x - leaf.width // 2 + 4, y - leaf.height // 2 + 6)) if x > leaf.width and y > leaf.height else None
        big.alpha_composite(leaf, (max(0, x - leaf.width // 2), max(0, y - leaf.height // 2)))
    put(cell, big)

# Grafite: oito assinaturas em duas células, com tinta gasta.
tags = load("GraffitiSet001")
for k, (i, j) in enumerate(((3, 0), (0, 0), (2, 1), (2, 2), (0, 3), (1, 3), (1, 1), (3, 1))):
    t = tags.crop((i * 256, j * 256, i * 256 + 256, j * 256 + 256)); a = np.asarray(t).astype(float); a[..., :3] *= [0.75, 0.7, 0.72]; a[..., 3] *= np.clip(noise(256, 9) * 2.4 - 0.45, 0, 1)
    put(7 + k // 4, Image.fromarray(a.astype("uint8")), 2, (k % 2, k % 4 // 2))


def font(size, bold=True):
    for f in (("arialbd.ttf", "georgiab.ttf") if bold else ("arial.ttf", "georgia.ttf")):
        try: return ImageFont.truetype(f, size)
        except OSError: pass
    return ImageFont.load_default()


def aged(im, tear=0.0, dirt=0.35):
    """Papel usado: dobra, mancha e borda comida."""
    w, h = im.size; a = np.asarray(im.convert("RGB")).astype(float); n = np.asarray(Image.fromarray((noise(256, 5) * 255).astype("uint8")).resize((w, h))) / 255.0; m = np.asarray(Image.fromarray((noise(256, 24, 3) * 255).astype("uint8")).resize((w, h))) / 255.0
    a *= (1 - dirt * np.clip(n * 1.8 - 0.6, 0, 1))[..., None] * np.array([1, 0.965, 0.9])
    fold = np.ones((h, w)); fold[h // 2 - 1:h // 2 + 1] = 0.75; fold[h // 2 + 1:h // 2 + 3] = 1.12; fold[:, w // 2] = 0.82; a *= fold[..., None]; a *= (0.92 + 0.16 * m)[..., None]
    y, x = np.mgrid[0:h, 0:w]; edge = np.minimum(np.minimum(x, w - 1 - x) / w, np.minimum(y, h - 1 - y) / h); return rgba(a, np.clip((edge - 0.015 - tear * np.clip(m * 1.6 - 0.65, 0, 1)) * 60, 0, 1))


def lines(d, box, step, tone, short=0.3):
    x0, y0, x1, y1 = box; y = y0
    while y < y1: d.line((x0, y, x1 - (x1 - x0) * rng.uniform(0, short), y), fill=tone, width=max(1, step // 3)); y += step


def paper(kind):
    w, h = 256, 340; tone = [(226, 222, 210), (206, 202, 188), (232, 214, 160), (190, 208, 214)][kind % 4]; im = Image.new("RGB", (w, h), tone); d = ImageDraw.Draw(im)
    if kind % 4 == 1:
        d.rectangle((14, 14, w - 14, 50), fill=(40, 40, 42)); d.rectangle((14, 62, 124, 160), fill=(110, 108, 102)); [lines(d, (x, y, x + 104, h - 14), 7, (90, 88, 84), 0.1) for x, y in ((14, 170), (134, 62))]
    elif kind % 4 == 2:
        d.rectangle((18, 18, w - 18, 110), fill=[(150, 40, 32), (34, 70, 110)][kind // 4 % 2]); lines(d, (26, 130, w - 26, h - 20), 15, (70, 60, 50))
    else: d.rectangle((24, 24, 110, 34), fill=(60, 60, 64)); lines(d, (24, 54, w - 24, h - 30), 11, (92, 92, 98))
    return aged(im, 0.03 + 0.05 * rng.random(), 0.3 + 0.35 * rng.random())


for k in range(16):
    p = paper(k) if k < 13 else paper(k).crop((0, 0, 256, 190)); box = Image.new("RGBA", (380, 380), (190, 185, 170, 0)); q = p.rotate(rng.uniform(-18, 18), expand=True, resample=Image.BICUBIC); q.thumbnail((372, 372)); box.paste(q, ((380 - q.width) // 2, (380 - q.height) // 2)); put(9, box, 4, (k % 4, k // 4))

# Cascalho, lascas e bitucas.
big = Image.new("RGBA", (1024, 1024), (84, 80, 74, 0)); d = ImageDraw.Draw(big)
for _ in range(1500):
    x, y = rng.normal(512, 205, 2); r = rng.gamma(1.6, 2.6) + 1.5
    if not (20 < x < 1004 and 20 < y < 1004): continue
    pts = [(x + np.cos(t) * r * rng.uniform(0.6, 1.2), y + np.sin(t) * r * rng.uniform(0.6, 1.2)) for t in np.linspace(0, 5.6, 7)]; g = rng.integers(52, 150); d.polygon([(a + r * 0.35, b + r * 0.45) for a, b in pts], fill=(14, 13, 12, 170)); d.polygon(pts, fill=(int(g), int(g * 0.96), int(g * 0.88), 255)); d.polygon([(x + (a - x) * 0.5 - r * 0.2, y + (b - y) * 0.5 - r * 0.25) for a, b in pts], fill=(min(255, int(g * 1.25)), min(255, int(g * 1.2)), int(g * 1.1), 255))
for _ in range(26):
    x, y = rng.normal(512, 220, 2); t = rng.uniform(0, 6.28); u = np.array([np.cos(t), np.sin(t)]) * 15; d.line((x, y, x + u[0], y + u[1]), fill=(206, 200, 186, 255), width=7); d.line((x + u[0], y + u[1], x + u[0] * 1.6, y + u[1] * 1.6), fill=(168, 112, 60, 255), width=7)
put(10, big)

# Manchas: óleo, água seca, ferrugem e pó.
y, x = np.mgrid[0:256, 0:256] / 127.5 - 1
for k, (tone, power) in enumerate((((16, 14, 13), 0.9), ((44, 38, 31), 0.62), ((92, 48, 24), 0.6), ((126, 114, 94), 0.6))):
    n = noise(256, 4, 5); r = np.hypot(x, y); body = np.clip((0.86 - r + (n - 0.5) * 1.35) * 2.6, 0, 1); ring = np.exp(-((body - 0.32) / 0.13) ** 2) * (0.7 if k in (1, 2) else 0.15); a = np.clip(body * (0.35 + 0.75 * noise(256, 12, 3)) * power + ring * 0.5, 0, 1) * np.clip((1 - np.maximum(abs(x), abs(y))) * 12, 0, 1)
    put(11, rgba(np.ones((256, 256, 3)) * tone, a), 2, (k % 2, k // 2))

# Sombra de contato: cheia no miolo, some até a borda. Usada em nove pedaços.
y, x = np.mgrid[0:C, 0:C] / (C / 2 - 0.5) - 1; q = np.hypot(np.clip(abs(x) - 0.5, 0, None), np.clip(abs(y) - 0.5, 0, None)) / 0.5; put(12, rgba(np.zeros((C, C, 3)) + 6, np.clip(1 - q, 0, 1) ** 1.9))

# Cartazes colados, metade rasgada. Dizeres inventados.
bills = (("SHOW", "SÁBADO 21H", (150, 34, 30), (236, 214, 150)), ("PROCURA-SE", "RECOMPENSA", (214, 204, 178), (34, 30, 28)), ("FRETE", "MUDANÇAS", (224, 176, 40), (30, 30, 32)), ("CIRCO", "ÚLTIMOS DIAS", (30, 72, 110), (232, 206, 120)), ("ALUGA-SE", "TRATAR AQUI", (230, 228, 220), (170, 32, 26)), ("BAILE", "SEXTA", (66, 32, 84), (236, 190, 90)), ("VOTE", "NÃO ESQUEÇA", (34, 96, 62), (232, 230, 214)), ("LUTA LIVRE", "GINÁSIO", (28, 28, 30), (220, 70, 40)))
for k, (a, b, ground, ink) in enumerate(bills):
    im = Image.new("RGB", (256, 512), ground); d = ImageDraw.Draw(im); d.rectangle((12, 12, 243, 499), outline=ink, width=5); f = font(min(66, int(300 / len(a)))); d.text((128, 84), a, font=f, fill=ink, anchor="mm"); d.text((128, 440), b, font=font(26), fill=ink, anchor="mm")
    if k % 2 == 0: [d.polygon([(128, 270), (128 + 105 * np.cos(t), 270 + 105 * np.sin(t)), (128 + 105 * np.cos(t + 0.13), 270 + 105 * np.sin(t + 0.13))], fill=ink) for t in np.arange(0, 6.2, 0.262)]; d.ellipse((78, 220, 178, 320), fill=ground, outline=ink, width=5)
    else: d.rectangle((54, 150, 202, 330), fill=ink); d.ellipse((94, 176, 162, 250), fill=ground); d.pieslice((70, 254, 186, 400), 180, 360, fill=ground); lines(d, (54, 350, 202, 410), 12, ink)
    old = aged(im, 0.16 if k % 3 else 0.42, 0.75); s = C // 4; sheet.paste(old.resize((s - 6, 2 * s - 6), Image.LANCZOS), (13 % 4 * C + k % 4 * s + 3, 13 // 4 * C + k // 4 * 2 * s + 3))

# Barro acumulado no pé da parede: cheio embaixo, comido por ruído em cima; repete na largura.
y, x = np.mgrid[0:C, 0:C] / C; n = noise(C, 6, 5); fine = noise(C, 40, 3); a = np.clip((y * 1.25 - 0.45 + (n - 0.5) * 0.9) * 1.7, 0, 1) * (0.55 + 0.45 * fine) * 0.9
sheet.paste(rgba(np.array([44, 37, 29]) * (0.7 + 0.6 * fine)[..., None], a), (14 % 4 * C, 14 // 4 * C))

# Marca de pneu.
y, x = np.mgrid[0:C, 0:C] / C; a = np.zeros((C, C))
for mid in (0.27, 0.73): a += np.clip(1 - abs(x - mid - 0.03 * np.sin(y * 4)) / 0.085, 0, 1) ** 0.4 * (0.35 + 0.65 * (np.sin(x * 420) > -0.3))
put(15, rgba(np.zeros((C, C, 3)) + 13, np.clip(a, 0, 1) * np.clip(noise(C, 8, 4) * 2 - 0.45, 0, 1) * np.clip(np.minimum(y, 1 - y) * 7, 0, 1) * 0.75))

# A cor por baixo do transparente precisa ser a da vizinha, senão o mipmap desenha contorno preto.
a = np.asarray(sheet).astype(float); al = a[..., 3:] / 255; blur = a[..., :3] * al; wsum = al.copy()
soft = lambda v, r: np.asarray(Image.fromarray(np.clip(v, 0, 255).astype("uint8")).filter(ImageFilter.BoxBlur(r))).astype(float)
for r in (3, 9, 27):
    w = soft(wsum[..., 0] * 255, r)[..., None] / 255; c = np.dstack([soft(blur[..., k], r) for k in range(3)]); hole = (al < 0.02) & (w > 0.02) & (a[..., :3].sum(-1, keepdims=True) < 1); a[..., :3] = np.where(hole, np.clip(c / np.maximum(w, 0.02), 0, 255), a[..., :3])
Image.fromarray(a.astype("uint8")).save(OUT)
