"""Junta as passadas de KeyArt.cs em arte final: neblina por distância, halo e feixes das lâmpadas, chuva, grão e tratamento de cor.
uso: python keyart.py <pasta das passadas> <saída.jpg> <nome> <largura> <altura> [noite|dia|recorte]"""
import sys
import numpy as np
from PIL import Image

src, out, name, W, H = sys.argv[1], sys.argv[2], sys.argv[3], int(sys.argv[4]), int(sys.argv[5])
day = len(sys.argv) > 6 and sys.argv[6] == "dia"
rng = np.random.default_rng(7)
lum = lambda c: (c * [0.2126, 0.7152, 0.0722]).sum(-1, keepdims=True)

def load(kind):
    return np.asarray(Image.open(f"{src}/{name}_{kind}.png").convert("RGB").resize((W, H), Image.LANCZOS), np.float32) / 255

def gauss(p, r):
    """Desfoque de um plano em ponto flutuante: três médias móveis."""
    r = max(1, int(round(r * 0.95)))
    for axis in (0, 1, 0, 1, 0, 1):
        q = np.concatenate([np.repeat(p.take([0], axis), r + 1, axis), p, np.repeat(p.take([-1], axis), r, axis)], axis).cumsum(axis, dtype=np.float64)
        n = p.shape[axis]; p = ((q.take(range(2 * r + 1, 2 * r + 1 + n), axis) - q.take(range(0, n), axis)) / (2 * r + 1)).astype(np.float32)
    return p

def blur(a, r):
    ch = [np.asarray(Image.fromarray(gauss(np.asarray(Image.fromarray(a[..., i].astype(np.float32), "F").resize((W // 4, H // 4), Image.BOX)), r / 4), "F").resize((W, H), Image.BICUBIC)) for i in range(a.shape[-1])]
    return np.stack(ch, -1)

def noise(cell, stretch=1.0):
    n = rng.random((max(2, int(H / cell)) + 1, max(2, int(W / cell / stretch)) + 1)).astype(np.float32)
    return np.asarray(Image.fromarray(n, "F").resize((W, H), Image.BICUBIC))[..., None]

col = load("cor") ** 2.2
if sys.argv[6:] == ["recorte"]:        # personagem com fundo transparente
    a = np.clip((1 - load("longe")[..., :1]) * 6, 0, 1); g = lum(col); c = g + (col - g) * 0.8; c = np.clip(c * 1.15 / (1 + c * 0.3), 0, 1) ** (1 / 2.2)
    Image.fromarray((np.concatenate([c, a], -1) * 255).astype(np.uint8)).save(out); sys.exit()
far = load("longe")[..., :1]              # 0 perto, 1 a 80 m ou céu
dist = far * 80
yy, xx = np.mgrid[0:H, 0:W].astype(np.float32); xx /= H; yy /= H
lamps = [list(map(float, l.split())) for l in open(f"{src}/{name}_luz.txt") if l.strip()]

if day:
    sky_top, sky_low = np.array([0.13, 0.18, 0.24]), np.array([0.50, 0.54, 0.56])
    t = np.clip(yy / 0.55, 0, 1)[..., None]
    cloud = (noise(H / 3, 2.2) * 0.55 + noise(H / 7, 2) * 0.3 + noise(H / 18, 1.8) * 0.15 - 0.5) * 0.42
    haze = sky_top * (1 - t) + sky_low * t + cloud * (1 - t * 0.7)
    k = 1 - np.exp(-(dist / 125) ** 1.2)
    k = np.where(far > 0.985, 1, k)
    img = col * 1.0 * (1 - k) + haze * k
else:
    cold = np.array([0.0125, 0.0180, 0.0215])
    drift = 0.75 + 0.5 * (noise(H / 3, 2.4) * 0.6 + noise(H / 9, 2) * 0.4)
    haze = np.ones((H, W, 1)) * cold * (1.25 - 0.5 * np.clip(1 - yy, 0, 1)[..., None])
    glow = np.zeros((H, W, 3), np.float32)
    for x, y, z, r, g, b in lamps:
        d = np.sqrt((xx - x * W / H) ** 2 + (yy - y) ** 2)[..., None]; warm = r > b; p = 1.0 if warm else 0.22
        glow += np.array([r, g * 0.92, b * 0.86]) * p * (0.085 * np.exp(-d / 0.24) + 0.75 * np.exp(-(d / 0.034) ** 1.1) + 0.012 * np.exp(-d / 0.7))
    haze = (haze + glow * 0.95) * drift
    k = 1 - np.exp(-(dist / 30) ** 1.35)
    k = np.where(far > 0.985, 1, k)
    img = col * 0.9 * (1 - k) + haze * k
    # Feixes: o céu claro atrás das silhuetas, espalhado a partir de cada lâmpada quente.
    main = [l for l in lamps if l[3] > l[5]]
    if main:
        lx, ly = np.mean([l[0] for l in main]), np.mean([l[1] for l in main]); w2, h2 = W // 4, H // 4
        bright = np.clip(img * np.clip(k, 0, 1) - 0.05, 0, 1); small = np.stack([np.asarray(Image.fromarray(bright[..., i].astype(np.float32), "F").resize((w2, h2))) for i in range(3)], -1)
        gy, gx = np.mgrid[0:h2, 0:w2].astype(np.float32); acc = np.zeros_like(small); n = 60
        for i in range(n):
            s = 1 - i / n * 0.75; sx = np.clip(lx * w2 + (gx - lx * w2) * s, 0, w2 - 1).astype(int); sy = np.clip(ly * h2 + (gy - ly * h2) * s, 0, h2 - 1).astype(int); acc += small[sy, sx] * (0.965 ** i)
        acc = acc / n; rays = np.stack([np.asarray(Image.fromarray(acc[..., i].astype(np.float32), "F").resize((W, H), Image.BICUBIC)) for i in range(3)], -1)
        img += rays * 0.42
    img += blur(np.clip(img - 0.4, 0, 3), H * 0.02) * 0.35
    # Chuva: riscos finos, mais claros perto da luz.
    drops = (rng.random((H, W)) > 0.99965).astype(np.float32); L = int(H * 0.035); streak = np.zeros_like(drops)
    for i in range(L): streak += np.roll(np.roll(drops, i, 0), -int(i * 0.12), 1)
    streak = (np.clip(streak, 0, 1) * 0.6 + np.roll(np.clip(streak, 0, 1), 1, 1) * 0.4)[..., None]
    img += streak * (0.004 + blur(img, H * 0.05) * 0.5)

# Tratamento: azul de farda contido, sombras frias, curva com ombro, vinheta e grão.
g = lum(img); img = g + (img - g) * (0.92 if day else 0.72)
blue = np.clip((img[..., 2:] - np.maximum(img[..., :1], img[..., 1:2])) / (img.max(-1, keepdims=True) + 1e-4), 0, 1); g = lum(img)
img = img * (1 - blue * 0.6) + g * np.array([0.92, 1.04, 1.22]) * blue * 0.6; img = g + (img - g) * 1.0
if not day: img = img + np.array([0.0015, 0.0035, 0.0045])
v = 1 - 0.38 * np.clip(((xx - W / H / 2) / (W / H / 2)) ** 2 * 0.6 + ((yy - 0.5) / 0.5) ** 2 * 0.55, 0, 1)[..., None]
img = np.maximum(img, 0) * v * (1.1 if day else 1.9); img = img * (1 + img / 6) / (1 + img * 0.62)
img = np.clip(img, 0, 1) ** (1 / 2.2); img = img + 0.22 * (img * img * (3 - 2 * img) - img) * 2; img += rng.normal(0, 0.011, (H, W, 1))
Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8)).save(out, quality=90)
