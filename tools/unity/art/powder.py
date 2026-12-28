"""Baforada de pó de extintor: simula um estouro de ar em 3D e assa a folha iluminada por seis lados que FxSmoke lê.
  python tools/unity/art/powder.py [quadros de prova]
Sai Render/Textures/Fx/powder_a.png (luz: direita, cima, frente; opacidade) e powder_b.png (esquerda, baixo, trás). 8 x 8 quadros de 256."""
import sys
from pathlib import Path
import numpy as np
from scipy import fft, ndimage as nd
from PIL import Image
OUT = Path(__file__).resolve().parents[3]/'deadlock/Assets/Deadlock/Render/Textures/Fx'
N, FRAMES, W, DEEP, SEED = 112, 64, 256, 144, 5
F = np.float32


def tile(n, power, seed):
    """Ruído que se repete, média 0 e desvio 1, com mais ou menos detalhe fino conforme `power`."""
    r = np.random.default_rng(seed); k = [fft.fftfreq(n, 1/n)[:, None, None], fft.fftfreq(n, 1/n)[None, :, None], fft.rfftfreq(n, 1/n)[None, None, :]]
    m = np.sqrt(sum(a*a for a in k)); m[0, 0, 0] = 1; s = fft.rfftn(r.standard_normal((n, n, n)).astype(F))*(m**-power)*(m > 1.5); a = fft.irfftn(s, (n, n, n)); return ((a-a.mean())/a.std()).astype(F)


# Eixos: x direita, y cima, z na direção da câmera; o cubo vai de -1 a 1.
axis = ((np.arange(N)+0.5)/N*2-1).astype(F); X, Y, Z = np.meshgrid(axis, axis, axis, indexing='ij'); GRID = np.stack(np.meshgrid(*[np.arange(N, dtype=F)]*3, indexing='ij'))
KX, KY, KZ = np.meshgrid(fft.fftfreq(N, 1/N), fft.fftfreq(N, 1/N), fft.rfftfreq(N, 1/N), indexing='ij'); KX, KY, KZ = KX.astype(F), KY.astype(F), KZ.astype(F); K2 = KX*KX+KY*KY+KZ*KZ; K2[0, 0, 0] = 1


def project(v, swell):
    """Tira o que comprime o ar; `swell` é a expansão do gás que ainda sai do foco."""
    s = [fft.rfftn(a) for a in v]; d = (KX*s[0]+KY*s[1]+KZ*s[2]+1j*swell)/K2
    return [fft.irfftn(a-k*d, (N, N, N)).astype(F) for a, k in zip(s, (KX, KY, KZ))]


def back(v, dt): return GRID-np.stack(v)*(dt*N/2)
def take(a, at): return nd.map_coordinates(a, at, order=1, mode='nearest', prefilter=False)
def sharp(a, at, ahead):
    """Leva o campo com o vento sem borrar: vai, volta e corrige o que se perdeu."""
    b = take(a, at); c = b+0.5*(a-take(b, ahead)); lo = nd.minimum_filter(a, 2); hi = nd.maximum_filter(a, 2); return np.clip(c, take(lo, at)-1e-3, take(hi, at)+1e-3)


def curl(v):
    d = lambda a, ax: np.gradient(a, 2/N, axis=ax).astype(F); return d(v[2], 1)-d(v[1], 2), d(v[0], 2)-d(v[2], 0), d(v[1], 0)-d(v[0], 1)


def simulate(show):
    r = np.random.default_rng(SEED); lump = tile(N, 2.6, SEED); R = np.sqrt(X*X+Y*Y+Z*Z)
    dust = np.clip((0.2+0.045*lump-R)/0.03, 0, 1).astype(F); v = [np.zeros((N, N, N), F) for _ in range(3)]
    # Línguas de ar para todo lado, cada uma com sua força: é o que faz os rolos.
    for _ in range(26):
        d = r.normal(size=3); d /= np.linalg.norm(d); c = d*0.13; g = np.exp(-((X-c[0])**2+(Y-c[1])**2+(Z-c[2])**2)/0.0042).astype(F)*r.uniform(1.6, 4.6)
        for i in range(3): v[i] += F(d[i])*g
    for i in range(3): v[i] += tile(N, 2.1, SEED+3+i)*np.exp(-(R/0.3)**4).astype(F)*0.35
    gust = [tile(N, 1.9, SEED+20+i) for i in range(3)]
    drift = [np.zeros((N, N, N), F) for _ in range(3)]; fine = tile(96, 1.35, SEED+9); seed = np.exp(-(R/0.15)**2).astype(F); seed -= seed.mean()
    for f in range(FRAMES):
        t = f/FRAMES; dt = 0.011+0.012*t
        for _ in range(2):
            blow = 210*np.exp(-t*9); v = project(v, fft.rfftn(seed*F(blow))/np.pi) if blow > 0.05 else project(v, 0)
            stir = F(5.5*np.exp(-t*5)*dt*8)*dust; push = [np.roll(a, tuple(r.integers(0, N, 3)), (0, 1, 2)) for a in gust]; v = [a+b*stir for a, b in zip(v, push)]
            w = curl(v); m = np.sqrt(w[0]**2+w[1]**2+w[2]**2); g = [np.gradient(m, 2/N, axis=i).astype(F) for i in range(3)]; q = np.sqrt(g[0]**2+g[1]**2+g[2]**2)+1e-3; g = [a/q for a in g]; e = 0.22*2/N*8*dt
            v[0] += e*(g[1]*w[2]-g[2]*w[1]); v[1] += e*(g[2]*w[0]-g[0]*w[2])-dust*F(0.14*dt); v[2] += e*(g[0]*w[1]-g[1]*w[0]); del w, m, g, q
            keep = F(np.exp(-1.6*dt)); at, ahead = back(v, dt), back(v, -dt); dust = np.clip(sharp(dust, at, ahead), 0, 1); drift = [take(a, at)+b*F(dt) for a, b in zip(drift, v)]; v = [take(a, at)*keep for a in v]
        if f in show: yield f, dust, drift, fine


def bake(f, dust, drift, fine):
    t = f/(FRAMES-1); zoom = (W/N, W/N, DEEP/N); big = lambda a: nd.zoom(a, zoom, order=1, prefilter=False, grid_mode=True, mode='nearest').astype(F)
    # O grão fino viaja junto com o ar: estica onde a nuvem estica.
    g = np.meshgrid(*[((np.arange(n)+0.5)/n*2-1).astype(F) for n in (W, W, DEEP)], indexing='ij', sparse=True); size = fine.shape[0]
    at = np.stack([(a-big(b))*F(size/2*2.3) for a, b in zip(g, drift)]); n = nd.map_coordinates(fine, at, order=1, mode='grid-wrap', prefilter=False); at *= F(2.7); n = n*0.72+0.42*nd.map_coordinates(fine, at, order=1, mode='grid-wrap', prefilter=False); del at
    a = big(dust); a = nd.gaussian_filter(a, 0.8); edge = 0.2+0.4*t; a = np.clip(a*(1+0.3*n)-edge*np.clip(0.55+0.45*n, 0, 2)*(1-a*0.6), 0, 1); del n
    r = np.sqrt(sum(b*b for b in g)); a *= np.clip((0.97-r)/0.14, 0, 1); del r
    thin = np.clip((1-t)/0.42, 0, 1); thick = (46*np.exp(-t*2.6)+5.5)*(0.12+0.88*thin*thin*(3-2*thin))*(1 if t < 1 else 0); s = F(thick*2/W); sz = F(thick*2/DEEP)
    # Pó branco espalha muito a luz: a sombra dele nunca é preta.
    glow = lambda o: 0.44*np.exp(-0.8*o)+0.31*np.exp(-0.2*o)+0.25*np.exp(-0.035*o); far = lambda ax, k: np.flip(np.cumsum(np.flip(a, ax), ax), ax)*k; near = lambda ax, k: np.cumsum(a, ax)*k
    o = far(2, sz); see = np.exp(-(o-a*sz))*(1-np.exp(-a*sz)); al = see.sum(2); out = []
    for ax, k, side in ((0, s, far), (1, s, far), (2, sz, far), (0, s, near), (1, s, near), (2, sz, near)): out.append((see*glow(side(ax, k))).sum(2)/np.maximum(al, 1e-3))
    # Onde não há pó, a cor do vizinho: o filtro da placa não puxa preto para a borda.
    hole = al < 0.02; near_ = nd.distance_transform_edt(hole, return_distances=False, return_indices=True) if not hole.all() else None
    if near_ is not None: out = [c[tuple(near_)] for c in out]
    return [np.clip(c.T[::-1]*255+0.5, 0, 255).astype(np.uint8) for c in out+[np.clip(al*1.02, 0, 1)]]


if __name__ == '__main__':
    test = [int(a) for a in sys.argv[2:]]; A = np.zeros((W*8, W*8, 4), np.uint8); B = np.zeros((W*8, W*8, 4), np.uint8)
    for f, *state in simulate(test or range(FRAMES)):
        r, u, fr, l, d, b, al = bake(f, *state); y, x = f//8*W, f % 8*W; al[:2] = al[-2:] = 0; al[:, :2] = al[:, -2:] = 0
        A[y:y+W, x:x+W] = np.stack([r, u, fr, al], -1); B[y:y+W, x:x+W] = np.stack([l, d, b, np.zeros_like(al)], -1); print(f, round(float(al.mean()), 1), flush=True)
        if test and f == max(test): break
    out = Path(sys.argv[1]) if len(sys.argv) > 1 else OUT; Image.fromarray(A).save(out/'powder_a.png'); Image.fromarray(B).save(out/'powder_b.png')
