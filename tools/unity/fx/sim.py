"""Simula fumaça e fogo em 3D na placa de vídeo e grava as folhas de quadros dos efeitos.

  tools/unity/lock.sh heavy python tools/unity/fx/sim.py boom puff jet flame

Cada folha sai em dois PNG lineares:
  <nome>_a: R luz da direita, G de cima, B da frente (câmera), A opacidade
  <nome>_b: R luz da esquerda, G de baixo, B de trás,          A calor (emissão)
"""
import sys, math, pathlib, numpy as np, torch
import torch.nn.functional as F
from PIL import Image

OUT = pathlib.Path(__file__).resolve().parents[3] / 'deadlock/Assets/Deadlock/Render/Textures/Fx'
dev = 'cuda' if torch.cuda.is_available() else 'cpu'
torch.set_grad_enabled(False)


class Gas:
    """Eixos do tensor: z (profundidade, câmera em z baixo), y para baixo do vetor é o chão, x. Velocidade em células por passo."""
    def __init__(self, n, h=None, seed=1):
        self.n, self.h = n, h or n
        torch.manual_seed(seed)
        s = (n, self.h, n)
        self.v = torch.zeros((3,) + s, device=dev)
        self.d = torch.zeros(s, device=dev); self.t = torch.zeros(s, device=dev); self.fuel = torch.zeros(s, device=dev)
        z, y, x = torch.meshgrid(*[torch.arange(k, device=dev, dtype=torch.float32) for k in s], indexing='ij')
        self.p = torch.stack((x, y, z))
        self.size = torch.tensor([n - 1, self.h - 1, n - 1], device=dev, dtype=torch.float32).view(3, 1, 1, 1)
        k = [torch.fft.fftfreq(q, device=dev) * 2 * math.pi for q in s[:2]] + [torch.fft.rfftfreq(n, device=dev) * 2 * math.pi]
        kz, ky, kx = torch.meshgrid(*k, indexing='ij')
        self.k = torch.stack((kx, ky, kz)); self.k2 = (self.k ** 2).sum(0); self.k2[0, 0, 0] = 1
        e = torch.minimum(torch.minimum(x, n - 1 - x), torch.minimum(z, n - 1 - z)); e = torch.minimum(e, torch.minimum(y, self.h - 1 - y))
        self.edge = (e / 10).clamp(0, 1)

    def noise(self, cells, oct=4, gain=0.5):
        """Ruído fractal suave, de -1 a 1."""
        out, a, tot = 0, 1.0, 0
        for o in range(oct):
            c = max(2, int(cells * 2 ** o))
            if c > self.n: break
            g = torch.rand((1, 1, c, max(2, c * self.h // self.n), c), device=dev) * 2 - 1
            out = out + a * F.interpolate(g, size=self.d.shape, mode='trilinear', align_corners=True)[0, 0]; tot += a; a *= gain
        return out / tot * 1.8

    def _s(self, f, pos):
        g = (pos / self.size * 2 - 1).permute(1, 2, 3, 0)[None]
        return F.grid_sample(f[None], g, mode='bilinear', padding_mode='border', align_corners=True)[0]

    def advect(self, dt=1.0):
        back = self.p - dt * self.v
        mid = self.p - 0.5 * dt * self.v
        back = self.p - dt * self._s(self.v, mid)
        self.v = self._s(self.v, back)
        q = torch.stack((self.d, self.t, self.fuel))
        f1 = self._s(q, back)
        fwd = self.p + (self.p - back)
        f0 = self._s(f1, fwd)
        r = f1 + 0.5 * (q - f0)
        lo = -F.max_pool3d(-q[None], 3, 1, 1)[0]; hi = F.max_pool3d(q[None], 3, 1, 1)[0]
        lo = self._s(lo, back); hi = self._s(hi, back)
        r = torch.maximum(torch.minimum(r, hi), lo).clamp(min=0) * self.edge
        self.d, self.t, self.fuel = r[0], r[1], r[2]
        self.v *= self.edge

    def project(self, src=None):
        vh = torch.fft.rfftn(self.v, dim=(1, 2, 3))
        dot = (self.k * vh).sum(0) / self.k2
        if src is not None: dot = dot + 1j * torch.fft.rfftn(src) / self.k2
        self.v = torch.fft.irfftn(vh - self.k * dot, s=self.d.shape, dim=(1, 2, 3))

    def swirl(self, eps):
        def g(f, a): return (torch.roll(f, -1, a) - torch.roll(f, 1, a)) * 0.5
        vx, vy, vz = self.v
        w = torch.stack((g(vz, 1) - g(vy, 0), g(vx, 0) - g(vz, 2), g(vy, 2) - g(vx, 1)))
        m = w.norm(dim=0)
        n = torch.stack((g(m, 2), g(m, 1), g(m, 0))); n = n / (n.norm(dim=0) + 1e-5)
        self.v += eps * torch.stack((n[1] * w[2] - n[2] * w[1], n[2] * w[0] - n[0] * w[2], n[0] * w[1] - n[1] * w[0]))

    def curl_noise(self, cells, oct=3):
        a = torch.stack([self.noise(cells, oct) for _ in range(3)])
        def g(f, d): return (torch.roll(f, -1, d) - torch.roll(f, 1, d)) * 0.5
        c = torch.stack((g(a[2], 1) - g(a[1], 0), g(a[0], 0) - g(a[2], 2), g(a[1], 2) - g(a[0], 1)))
        return c / (c.norm(dim=0).mean() + 1e-6)


def shoot(d, t, sigma, glow=1.0, size=256, absorb=1.0):
    """Vista ortográfica pela frente, com a luz das seis direções já atravessada pela nuvem. Devolve dois HxWx4."""
    s = d * sigma
    def through(axis, rev):
        a = torch.flip(s, (axis,)) if rev else s
        c = torch.cumsum(a, axis) - 0.5 * a
        c = torch.flip(c, (axis,)) if rev else c
        # Uma parte da luz se espalha e chega mais fundo que a direta.
        return 0.62 * torch.exp(-c * 0.55) + 0.38 * torch.exp(-c * 0.13)
    od = s
    acc = torch.cumsum(od, 0)
    front = torch.exp(-(acc - od)); a = 1 - torch.exp(-od); w = front * a
    alpha = 1 - torch.exp(-acc[-1])
    lit = [(w * through(ax, rev)).sum(0) / alpha.clamp(min=1e-4) for ax, rev in ((2, True), (1, True), (0, False), (2, False), (1, False), (0, True))]
    heat = (t * front * absorb).sum(0) * glow
    def fit(m): return F.interpolate(m[None, None], size=(size, size) if d.shape[1] == d.shape[2] else (size, size * d.shape[2] // d.shape[1]), mode='bicubic', align_corners=False, antialias=True)[0, 0]
    r, u, f, l, b, k = [fit(m) for m in lit]
    al = fit(alpha); h = fit(heat)
    A = torch.stack((r, u, f, al), -1); B = torch.stack((l, b, k, h), -1)
    return torch.flip(A, (0,)).clamp(0, 1), torch.flip(B, (0,))


def bleed(img, al):
    """Espalha a cor para fora da silhueta: sem isso o filtro escurece a borda."""
    w = al[..., None].clamp(min=0.0) + 1e-3
    c, ww = (img * w).permute(2, 0, 1)[None], w.permute(2, 0, 1)[None]
    for k in (9, 17, 33):
        bc = F.avg_pool2d(c, k, 1, k // 2); bw = F.avg_pool2d(ww, k, 1, k // 2)
        m = (ww < 0.05).float(); c = c * (1 - m) + bc / bw.clamp(min=1e-6) * 0.05 * m; ww = ww * (1 - m) + 0.05 * m
    return (c / ww)[0].permute(1, 2, 0)


def sheet(name, frames, cols, heat=True):
    rows = math.ceil(len(frames) / cols)
    h, w = frames[0][0].shape[:2]
    A = torch.zeros(rows * h, cols * w, 4); B = torch.zeros(rows * h, cols * w, 4)
    for i, (a, b) in enumerate(frames):
        y, x = divmod(i, cols)
        al = a[..., 3]
        a = torch.cat((bleed(a[..., :3], al), al[..., None]), -1); b = torch.cat((bleed(b[..., :3], al), b[..., 3:]), -1)
        A[y * h:(y + 1) * h, x * w:(x + 1) * w] = a.cpu(); B[y * h:(y + 1) * h, x * w:(x + 1) * w] = b.cpu()
    OUT.mkdir(parents=True, exist_ok=True)
    for tag, im in (('a', A), ('b', B)):
        Image.fromarray((im.clamp(0, 1).numpy() * 255 + 0.5).astype(np.uint8), 'RGBA').save(OUT / f'{name}_{tag}.png')
    print(name, tuple(A.shape), 'alfa max', float(A[..., 3].max()), 'calor max', float(B[..., 3].max()), flush=True)


def vignette(g):
    """Some antes da borda do quadro: nenhuma nuvem termina em linha reta."""
    c = (g.n - 1) / 2; r = ((g.p[0] - c) ** 2 + (g.p[1] - (g.h - 1) / 2) ** 2).sqrt() / c
    return (1 - ((r - 0.8) / 0.18).clamp(0, 1)) ** 2


def boom(N=176, frames=64, steps=150):
    g = Gas(N, seed=7); c = (N - 1) / 2; x, y, z = g.p
    cy = N * 0.42
    dx, dy, dz = x - c, y - cy, z - c
    r = (dx ** 2 + dy ** 2 + dz ** 2).sqrt() + 1e-3
    lump = g.noise(5, 4); fine = g.noise(12, 3)
    R0 = N * 0.135
    ball = ((R0 * (1 + 0.75 * lump + 0.2 * fine) - r) / 2.5).clamp(0, 1)
    g.fuel = ball * (1 + 0.5 * fine).clamp(0.2, 2); g.t = ball.clone(); g.d = ball * 0.4
    # Lóbulos: a carga não abre por igual, e alguns jatos furam a bola.
    dirs = F.normalize(torch.randn(16, 3, device=dev), dim=1); dirs[:, 1] = dirs[:, 1].abs() * 0.8 - 0.15
    n = torch.stack((dx, dy, dz)) / r
    jet = sum(torch.clamp((n * F.normalize(q, dim=0).view(3, 1, 1, 1)).sum(0), 0, 1) ** 26 * float(torch.rand(1) * 0.8 + 0.5) for q in dirs)
    g.v = n * ball * (2.0 + 9.0 * jet + 1.6 * lump)
    turb = g.curl_noise(7, 3)
    want = [round(steps * (i / (frames - 1)) ** 1.45) for i in range(frames)]
    out, vig = [], vignette(g)
    for s in range(steps + 1):
        for _ in range(want.count(s)):
            age = s / steps
            fade = 1 - max(0, (age - 0.42) / 0.58)
            d = g.d * vig
            cut = (1 - fade) * 0.5
            d = (d - cut * d.amax() * 0.35).clamp(min=0) * (0.15 + 0.85 * fade) * min(1, fade * 3)
            heat = (g.t.clamp(0, 1.6) ** 3.0) * vig
            out.append(shoot(d, heat, 0.24, glow=0.034))
        if s == steps: break
        burn = g.fuel * 0.16 * (g.t > 0.12)
        g.fuel -= burn; g.t += burn * 1.5; g.d += burn * 1.5
        src = burn * 2.6 * math.exp(-s * 0.03)
        g.v[1] += (0.030 * g.t - 0.0015 * g.d) * (1.0 if s > 6 else 0.2)
        g.v += turb * (g.t.clamp(0, 1) * 0.05 + (g.d > 0.02) * 0.012)
        g.swirl(0.30 if s < 60 else 0.24)
        g.project(src)
        drag = 0.90 if s < 14 else 0.965
        g.v *= drag
        g.advect()
        g.t = (g.t - 0.004 - 0.021 * g.t * (0.6 + 0.9 * (g.t < 0.5))).clamp(min=0)
        g.d *= 0.992
        if s % 25 == 24: turb = g.curl_noise(8, 3)
    sheet('boom', out, 8)


def puff(N=128, frames=64, steps=130):
    g = Gas(N, seed=3); c = (N - 1) / 2; x, y, z = g.p
    dx, dy, dz = x - c, y - N * 0.45, z - c
    r = (dx ** 2 + dy ** 2 + dz ** 2).sqrt() + 1e-3
    lump = g.noise(5, 4)
    ball = ((N * 0.15 * (1 + 0.9 * lump) - r) / 3).clamp(0, 1)
    g.d = ball * 1.5; g.t = ball * 0.5
    g.v = torch.stack((dx, dy, dz)) / r * ball * (4.6 + 4.6 * lump)
    turb = g.curl_noise(6, 4)
    want = [round(steps * (i / (frames - 1)) ** 1.35) for i in range(frames)]
    out, vig = [], vignette(g)
    for s in range(steps + 1):
        for _ in range(want.count(s)):
            age = s / steps; fade = 1 - age ** 1.6
            d = (g.d * vig - 0.10 * age).clamp(min=0) * fade
            out.append(shoot(d, g.t * 0, 0.34, size=128))
        if s == steps: break
        g.v[1] += 0.012 * g.t
        g.v += turb * (g.d > 0.01) * 0.035
        g.swirl(0.28)
        g.project(ball * 0.12 if s < 8 else None)
        g.v *= 0.95 if s < 20 else 0.975
        g.advect(); g.t *= 0.985; g.d *= 0.988
        if s % 20 == 19: turb = g.curl_noise(7, 4)
    sheet('puff', out, 8)


def jet(N=128, frames=32, steps=70):
    """Jato de pó que sai de um furo: nasce embaixo e sobe abrindo."""
    g = Gas(N, seed=11); c = (N - 1) / 2; x, y, z = g.p
    dx, dz = x - c, z - c; rr = (dx ** 2 + dz ** 2).sqrt(); y0 = N * 0.09
    turb = g.curl_noise(8, 4); ripple = g.noise(9, 3)
    want = [round(steps * (i / (frames - 1)) ** 1.3) for i in range(frames)]
    out, vig = [], vignette(g)
    side = (1 - ((((x - c).abs()) / c - 0.8) / 0.18).clamp(0, 1)) * (1 - ((y / N - 0.82) / 0.16).clamp(0, 1))
    for s in range(steps + 1):
        for _ in range(want.count(s)):
            age = s / steps; fade = 1 - age ** 1.5
            d = (g.d * side - 0.12 * age).clamp(min=0) * fade
            out.append(shoot(d, g.t * 0, 0.36, size=128))
        if s == steps: break
        if s < 9:
            src = ((N * 0.045 * (1 + ripple) - (rr ** 2 + (y - y0) ** 2).sqrt()) / 2).clamp(0, 1); k = 1 - s / 9
            g.d = torch.maximum(g.d, src * 1.6)
            g.v[1] = g.v[1] * (1 - src) + src * (7.5 * k + 1.0); g.v[0] += src * dx * 0.42 * k; g.v[2] += src * dz * 0.42 * k
        g.v += turb * (g.d > 0.01) * 0.05
        g.v[1] -= 0.010 * (g.d > 0.02)
        g.swirl(0.32); g.project(); g.v *= 0.945
        g.advect(); g.d *= 0.982
        if s % 12 == 11: turb = g.curl_noise(9, 4)
    sheet('jet', out, 8)


def flame(N=128, frames=64, warm=110, fps_steps=2):
    """Fogo em repetição: o fim se funde com o começo."""
    g = Gas(N, h=N, seed=5); c = (N - 1) / 2; x, y, z = g.p
    rr = ((x - c) ** 2 + (z - c) ** 2).sqrt(); y0 = N * 0.08
    shots, blend = [], 20
    side = (1 - (((x - c).abs() / c - 0.82) / 0.16).clamp(0, 1)) * (1 - ((y / N - 0.86) / 0.13).clamp(0, 1))
    a, b = g.noise(7, 3), g.noise(7, 3)
    total = warm + (frames + blend) * fps_steps
    for s in range(total):
        w = 0.5 + 0.5 * math.sin(s * 0.23); n = a * w + b * (1 - w)
        if s % 14 == 13: a, b = b, g.noise(7, 3)
        src = (1 - ((y - y0).abs() / (N * 0.03))).clamp(0, 1) * ((N * 0.17 * (1 + 0.25 * n) - rr) / 5).clamp(0, 1) * (0.55 + 0.9 * n).clamp(0, 1.4)
        g.fuel = torch.maximum(g.fuel, src)
        burn = g.fuel * 0.085; g.fuel -= burn
        g.t += burn * 1.9; g.d += burn * 0.35
        g.v[1] += 0.115 * g.t
        # O ar entra pelos lados e afina a chama.
        if s % 10 == 0: turb = g.curl_noise(6, 4)
        g.v += turb * g.t.clamp(0, 1) * 0.07
        g.swirl(0.34); g.project(burn * 0.5); g.v *= 0.985
        g.advect()
        g.t = (g.t - 0.012 - 0.035 * g.t).clamp(min=0); g.d *= 0.975
        if s >= warm and (s - warm) % fps_steps == 0:
            shots.append(shoot(g.d * side, (g.t.clamp(0, 1.5) ** 2.0) * side, 0.10, glow=0.070, size=256))
    out = []
    for i in range(frames):
        a, b = shots[i]
        if i < blend:
            k = i / blend; a2, b2 = shots[frames + i]
            a, b = a * k + a2 * (1 - k), b * k + b2 * (1 - k)
        out.append((a, b))
    sheet('flame', out, 8)


def muzzle(N=128):
    """Chama de cano: R vista de lado (cano à esquerda), G vista de frente. Linhas: pistola, fuzil, espingarda, freio de boca. Quatro variações."""
    img = torch.zeros(1024, 1024, 2)
    # raio do bocal, passos, velocidade, abertura, jatos laterais (quantos, força), temperatura
    kinds = [(0.055, 7, 6.0, 0.55, 0, 0, 1.0), (0.050, 9, 8.0, 0.30, 3, 0.62, 1.1), (0.085, 9, 7.5, 0.75, 0, 0, 1.2), (0.055, 9, 6.5, 0.35, 4, 1.05, 1.2)]
    for row, (rad, steps, sp, spread, ports, side, hot) in enumerate(kinds):
        for col in range(4):
            g = Gas(N, seed=100 + row * 10 + col); x, y, z = g.p; c = (N - 1) / 2; x0 = N * 0.13
            dy, dz = y - c, z - c; rr = (dy ** 2 + dz ** 2).sqrt() + 1e-3
            lump = g.noise(9, 4); turb = g.curl_noise(10, 4)
            src = ((N * rad * (1 + 0.5 * lump) - (rr ** 2 + ((x - x0) * 0.8) ** 2).sqrt()) / 2).clamp(0, 1)
            cone = [torch.ones_like(x), dy / (N * rad) * spread, dz / (N * rad) * spread]
            arms = []
            for k in range(ports):
                a = 2 * math.pi * k / ports + (math.pi / 2 if ports == 3 else math.pi / 4) + 0.25 * (float(torch.rand(1)) - 0.5)
                ay, az = math.sin(a), math.cos(a); arms.append((ay, az, 0.75 + 0.5 * float(torch.rand(1))))
            for s in range(steps):
                k = (1 - s / steps) ** 0.7
                if s < 5:
                    g.t = torch.maximum(g.t, src * hot * (1 + 0.4 * lump)); g.d = torch.maximum(g.d, src)
                    v = torch.stack(cone) * sp * k * (1 + 0.5 * lump)
                    g.v = g.v * (1 - src) + v * src
                    for ay, az, m in arms:
                        along = (dy * ay + dz * az); off = ((dy - along * ay) ** 2 + (dz - along * az) ** 2 + (x - x0) ** 2).sqrt()
                        w = ((N * rad * 0.7 - off) / 1.5).clamp(0, 1) * (along > 0) * (along < N * rad * 1.6)
                        g.v = g.v * (1 - w) + torch.stack((torch.full_like(x, 0.55), torch.full_like(x, ay), torch.full_like(x, az))) * w * sp * side * m * k; g.t = torch.maximum(g.t, w * hot * 0.9)
                g.v += turb * g.t.clamp(0, 1) * 0.9
                g.swirl(0.5); g.project(g.t.clamp(0, 1) * 0.10); g.v *= 0.93
                g.advect(); g.t = (g.t - 0.018).clamp(min=0) * 0.955
            h = g.t.clamp(0, 2) ** 2.4
            views = (h.sum(0), h.sum(2).T)
            for ch, m in enumerate(views):
                m = F.interpolate(m[None, None], size=(256, 256), mode='bicubic', antialias=True, align_corners=False)[0, 0].clamp(min=0)
                m = torch.flip(m, (0,)); m = m / m.quantile(0.995).clamp(min=1e-3)
                yy, xx = torch.meshgrid(torch.linspace(-1, 1, 256, device=dev), torch.linspace(-1, 1, 256, device=dev), indexing='ij')
                e = torch.maximum(yy.abs(), xx.abs() if ch else xx.abs() * (xx > 0)); m = m * (1 - ((e - 0.86) / 0.12).clamp(0, 1))
                img[row * 256:(row + 1) * 256, col * 256:(col + 1) * 256, ch] = m.clamp(0, 1).cpu()
    a = (img.numpy() * 255 + 0.5).astype(np.uint8); z = np.zeros_like(a[..., :1])
    Image.fromarray(np.concatenate((a, z), -1), 'RGB').save(OUT / 'muzzle.png'); print('muzzle', a.reshape(-1, 2).mean(0), flush=True)


if __name__ == '__main__':
    for k in sys.argv[1:] or ['boom', 'puff', 'jet', 'flame']: globals()[k]()
    if dev == 'cuda': print('pico de memória', torch.cuda.max_memory_allocated() // 2 ** 20, 'MB')
