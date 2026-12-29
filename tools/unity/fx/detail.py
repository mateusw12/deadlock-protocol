"""Normal de detalhe que repete em chapa pintada vista de perto (512 px, 1,7 repetição por metro), feita por código: casca de laranja e riscos finos, em vermelho e verde.
Reboco, concreto e tijolo ficaram de fora: com a normal da foto por baixo, a diferença não passou do ruído da captura.
Uso: python -I tools/unity/fx/detail.py deadlock/Assets/Deadlock/Render/Textures/Fx/detail.png"""
import sys
import numpy as np
from PIL import Image

N = 512
rng = np.random.default_rng(23)
fx, fy = np.meshgrid(np.fft.fftfreq(N)*N, np.fft.fftfreq(N)*N); f = np.hypot(fx, fy)


def band(lo, hi, sx=1.0, sy=1.0):
    """Ruído que emenda nas bordas, só entre `lo` e `hi` voltas por ladrilho."""
    q = np.hypot(fx*sx, fy*sy); keep = np.exp(-(np.clip(lo-q, 0, None)/(lo*.35+1))**2-(np.clip(q-hi, 0, None)/(hi*.35+1))**2)*(f > 0)
    a = np.fft.ifft2(np.fft.fft2(rng.standard_normal((N, N)))*keep).real; return a/a.std()


def scratches(count):
    out = np.zeros((N, N))
    for _ in range(count):
        t = rng.normal(0, .5)+(np.pi/2 if rng.random() < .25 else 0); n = int(rng.uniform(30, 260)); x0, y0 = rng.uniform(0, N, 2); s = np.arange(n); bend = rng.normal(0, .0009); a = t+bend*s
        x, y = (x0+np.cumsum(np.cos(a))).astype(int) % N, (y0+np.cumsum(np.sin(a))).astype(int) % N; out[y, x] = np.maximum(out[y, x], rng.uniform(.3, 1)*np.sin(np.pi*(s+.5)/n))
    return np.fft.ifft2(np.fft.fft2(out)*np.exp(-(f/190)**2)).real


def slope(h, rms):
    """Inclinação da altura, com a força média pedida; 0 a 1 em cada eixo, 0,5 é liso."""
    gx, gy = (np.roll(h, -1, 1)-np.roll(h, 1, 1))/2, (np.roll(h, -1, 0)-np.roll(h, 1, 0))/2; k = rms/np.sqrt((gx*gx+gy*gy).mean()); return np.clip(np.dstack([-gx*k, gy*k])*.5+.5, 0, 1)


metal = band(14, 34)*.55+band(60, 110)*.05-scratches(170)*2.2
out = np.dstack([slope(metal, .16), np.zeros((N, N))]); Image.fromarray((out*255+.5).astype(np.uint8)).save(sys.argv[1])
