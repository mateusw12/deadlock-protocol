"""Ferramentas de áudio usadas por build.py: tudo em float64, 48 kHz, eixo 0 é o tempo."""
import glob, os, subprocess, wave
import numpy as np
from scipy import signal

SR = 48000
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '../../..'))
SRC = os.path.join(ROOT, 'tools', '_cache', 'audio', 'src')
OUT = os.path.join(ROOT, 'deadlock', 'Assets', 'Deadlock', 'Audio', 'Clips')
_cache = {}
USED = set()


# ---------- entrada e saída
def load(name, ch=1, t0=0.0, dur=None):
    """name: 'fire/X_39P', 'red/R18-10' (código basta) ou 'kenney/impactMetal_heavy_000'. ch 1 mistura; 2 mantém."""
    key = (name, ch); USED.add(name)
    if key not in _cache:
        d, n = name.split('/')
        hit = sorted(glob.glob(os.path.join(SRC, d, glob.escape(n) + '.*')) + glob.glob(os.path.join(SRC, d, glob.escape(n) + '-*')))
        if not hit: raise FileNotFoundError(name)
        raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', hit[0], '-ac', str(ch), '-ar', str(SR), '-f', 'f32le', '-'], capture_output=True, check=True).stdout
        x = np.frombuffer(raw, '<f4').astype(np.float64)
        _cache[key] = x if ch == 1 else x.reshape(-1, ch)
    x = _cache[key]
    a = int(t0 * SR)
    return x[a:a + int(dur * SR)].copy() if dur else x[a:].copy()


def save(rel, x, peak_guard=True):
    x = np.nan_to_num(np.asarray(x, float))
    p = np.abs(x).max()
    if peak_guard and p > 0.89: x = x * (0.89 / p)
    dither = (np.random.default_rng(1).random(x.shape) - np.random.default_rng(2).random(x.shape)) / 32768
    d = np.clip(np.round((x + dither) * 32767), -32768, 32767).astype('<i2')
    path = os.path.join(OUT, rel + '.wav')
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with wave.open(path, 'wb') as w:
        w.setnchannels(1 if d.ndim == 1 else d.shape[1]); w.setsampwidth(2); w.setframerate(SR); w.writeframes(d.tobytes())


# ---------- básicos
def n(sec): return int(round(sec * SR))
def db(v): return 10 ** (v / 20)
def tt(sec): return np.arange(n(sec)) / SR
def rng(seed): return np.random.default_rng(seed)
def noise(sec, seed): return rng(seed).standard_normal(n(sec)) * 0.3
def shape(env, x): return x * (env[:, None] if x.ndim == 2 else env)


def _f(kind, hz, order): return signal.butter(order, np.clip(np.atleast_1d(hz), 10, SR * 0.49) if kind.startswith('band') else min(max(hz, 10), SR * 0.49), kind, fs=SR, output='sos')
def lp(x, hz, order=2): return signal.sosfilt(_f('low', hz, order), x, axis=0)
def hp(x, hz, order=2): return signal.sosfilt(_f('high', hz, order), x, axis=0)
def bp(x, lo, hi, order=2): return signal.sosfilt(_f('band', [lo, hi], order), x, axis=0)


def eq(x, *bands):
    """Bandas (hz, ganho em dB, Q); Q 0 é prateleira: hz < 1000 grave, senão aguda."""
    for hz, g, q in bands:
        A = 10 ** (g / 40); w = 2 * np.pi * hz / SR; c = np.cos(w)
        if q:
            al = np.sin(w) / (2 * q); b = [1 + al * A, -2 * c, 1 - al * A]; a = [1 + al / A, -2 * c, 1 - al / A]
        else:
            al = np.sin(w) / 2 * np.sqrt(2); s = 2 * np.sqrt(A) * al; k = 1 if hz < 1000 else -1
            b = [A * ((A + 1) - k * (A - 1) * c + s), 2 * k * A * ((A - 1) - k * (A + 1) * c), A * ((A + 1) - k * (A - 1) * c - s)]
            a = [(A + 1) + k * (A - 1) * c + s, -2 * k * ((A - 1) + k * (A + 1) * c), (A + 1) + k * (A - 1) * c - s]
        x = signal.lfilter(np.array(b) / a[0], np.array(a) / a[0], x, axis=0)
    return x


def pitch(x, k):
    """Muda tom e duração juntos (k > 1 é mais agudo e curto)."""
    if abs(k - 1) < 1e-4: return x
    m = int(len(x) / k); i = np.arange(m) * k
    if k > 1: x = signal.sosfiltfilt(_f('low', SR * 0.48 / k, 4), x, axis=0)
    j = np.minimum(i.astype(int), len(x) - 2); f = i - j
    # cúbica de Hermite: chiado bem menor que a linear
    g = lambda o: x[np.clip(j + o, 0, len(x) - 1)]
    a, b, c, d = g(-1), g(0), g(1), g(2)
    if x.ndim == 2: f = f[:, None]
    return b + 0.5 * f * (c - a + f * (2 * a - 5 * b + 4 * c - d + f * (3 * (b - c) + d - a)))


def fade(x, a=0.001, b=0.02):
    x = x.copy(); na, nb = min(n(a), len(x)), min(n(b), len(x))
    e = np.ones(len(x))
    if na: e[:na] = 0.5 - 0.5 * np.cos(np.pi * np.arange(na) / na)
    if nb: e[-nb:] *= 0.5 + 0.5 * np.cos(np.pi * np.arange(1, nb + 1) / nb)
    return shape(e, x)


def decay(x, hold, tau):
    """Cheio até hold, depois queda exponencial."""
    t = np.arange(len(x)) / SR
    return shape(np.where(t < hold, 1.0, np.exp(-(t - hold) / tau)), x)


def mix(*parts):
    """Partes (sinal, segundo de entrada, ganho); estéreo se alguma for."""
    L = max(n(t) + len(x) for x, t, _ in parts); st = any(x.ndim == 2 for x, _, _ in parts)
    o = np.zeros((L, 2) if st else L)
    for x, t, g in parts:
        i = n(t); y = x if x.ndim == o.ndim else np.repeat(x[:, None], 2, 1); o[i:i + len(x)] += y * g
    return o


def peak(x, p=1.0): m = np.abs(x).max(); return x * (p / m) if m > 0 else x
def mono(x): return x.mean(axis=1) if x.ndim == 2 else x


def drive(x, k):
    """Saturação suave com 4x de amostragem, para dobrar o corpo sem serrilhar."""
    y = signal.resample_poly(peak(x), 4, 1, axis=0)
    return signal.resample_poly(np.tanh(y * k) / np.tanh(k), 1, 4, axis=0)


def limit(x, ceil=0.89, rel=0.06, look=0.0015):
    """Limitador com antecipação: segura o pico sem cortar a onda."""
    m = np.abs(x).max(axis=1) if x.ndim == 2 else np.abs(x)
    g = np.minimum(1, ceil / np.maximum(m, 1e-9)); w = n(look)
    g = -signal.lfilter([1], [1], -g)
    from scipy.ndimage import minimum_filter1d, uniform_filter1d
    g = minimum_filter1d(g, 2 * w + 1)
    a = np.exp(-1 / (rel * SR)); o = np.empty_like(g); s = 1.0
    if g.min() < 1:
        for i, v in enumerate(g): s = v if v < s else a * s + (1 - a) * v; o[i] = s
        g = np.minimum(uniform_filter1d(o, w + 1), 1)
    return np.clip(shape(g, x), -ceil, ceil)


# ---------- medida
_K1 = ([1.53512485958697, -2.69169618940638, 1.19839281085285], [1, -1.69065929318241, 0.73248077421585])
_K2 = ([1, -2, 1], [1, -1.99004745483398, 0.99007225036621])


def loud(x):
    """Maior sonoridade momentânea (LUFS, janela de 400 ms, BS.1770)."""
    y = np.concatenate([x, np.zeros((n(0.4),) + x.shape[1:])])
    y = signal.lfilter(*_K2, signal.lfilter(*_K1, y, axis=0), axis=0) ** 2
    if y.ndim == 2: y = y.sum(axis=1)
    c = np.concatenate([[0], np.cumsum(y)]); w = n(0.4)
    return -0.691 + 10 * np.log10(max((c[w:] - c[:-w]).max() / w, 1e-12))


def level(x, lufs, ceil=0.89):
    """Leva à sonoridade pedida; se o pico não couber, o limitador segura até 6 dB e o resto fica mais baixo."""
    x = x * db(lufs - loud(x)); p = np.abs(x).max()
    if p > ceil * 2: x = x * (ceil * 2 / p)
    return limit(x, ceil) if p > ceil else x


# ---------- limpeza e corte
def denoise(x, amount=14.0, q=0.12, floor=None):
    """Porta espectral: perfil do ruído nos quadros mais quietos (fração q)."""
    if x.ndim == 2: return np.stack([denoise(x[:, i], amount, q) for i in range(2)], 1)
    N = 1024; f, t, Z = signal.stft(x, SR, nperseg=N, noverlap=N * 3 // 4)
    M = np.abs(Z); e = (M ** 2).sum(0); k = max(4, int(M.shape[1] * q))
    prof = floor if floor is not None else np.median(M[:, np.argsort(e)[:k]], axis=1)
    from scipy.ndimage import uniform_filter
    r = uniform_filter(M, (3, 3)) / (prof[:, None] * 2.4 + 1e-9)
    g = np.clip(r ** 2 / (1 + r ** 2), db(-amount), 1)
    g = uniform_filter(g, (3, 3))
    _, y = signal.istft(Z * g, SR, nperseg=N, noverlap=N * 3 // 4)
    return y[:len(x)] if len(y) >= len(x) else np.pad(y, (0, len(x) - len(y)))


def envelope(x, win=0.004):
    m = np.abs(mono(x)); w = max(1, n(win))
    c = np.concatenate([[0], np.cumsum(m * m)]); i = np.arange(len(m)); a = np.maximum(0, i - w // 2); b = np.minimum(len(m), i + w - w // 2)
    return np.sqrt(np.maximum(c[b] - c[a], 0) / w)


def onsets(x, thr=0.25, gap=0.12, win=0.004):
    """Instantes em que a energia sobe acima de thr vezes o pico, separados por gap segundos."""
    e = envelope(x, win); lim = e.max() * thr; out = []; last = -1e9; above = False
    for i in range(0, len(e), 24):
        if e[i] > lim:
            if not above and (i - last) / SR > gap: out.append(i / SR)
            above = True; last = i
        elif e[i] < lim * 0.5: above = False
    return out


def first(x, thr=0.04, pre=0.002):
    """Corta o silêncio inicial, guardando pre segundos."""
    m = np.abs(mono(x)); i = int(np.argmax(m > m.max() * thr)); return x[max(0, i - n(pre)):]


def tail(x, floor=-55, b=0.02):
    """Corta o fim abaixo de floor dB do pico e fecha com fade."""
    e = envelope(x, 0.01); k = np.nonzero(e > e.max() * db(floor))[0]
    return fade(x[:min(len(x), (k[-1] if len(k) else 0) + n(b))], 0.0005, b)


_memo = {}


def memo(f):
    def g(name, *a, **k):
        key = (f.__name__, name, a, tuple(sorted(k.items()))); USED.add(name)
        if key not in _memo: _memo[key] = f(name, *a, **k)
        return [x.copy() for x in _memo[key]]
    return g


@memo
def hits(name, dur, thr=0.25, gap=0.2, pre=0.004, clean=0, hpf=0, t0=0, span=None, ch=1):
    """Fatia uma gravação com vários golpes."""
    x = load(name, ch, t0, span)
    if hpf: x = hp(x, hpf)
    if clean: x = denoise(x, clean)
    o = []
    for t in onsets(x, thr, gap):
        a = max(0, n(t - pre)); s = x[a:a + n(dur)]
        if len(s) >= n(dur) * 0.5: o.append(fade(s, 0.001, min(0.03, dur * 0.3)))
    return o


def loopify(x, xf=1.5):
    """Fecha o laço: o fim se funde ao começo com potência constante. Perde xf segundos."""
    k = n(xf); a = np.sqrt(np.arange(k) / k); b = np.sqrt(1 - np.arange(k) / k)
    o = x[:-k].copy(); o[:k] = shape(a, x[:k]) + shape(b, x[-k:]); return o


def texture(x, sec, seed, grain=2.2):
    """Estende um trecho curto e uniforme (chuva, vento, trânsito) por grãos sobrepostos sorteados: não repete audivelmente."""
    r = rng(seed); g = min(n(grain), len(x) // 2); h = g // 2; w = np.sin(np.pi * (np.arange(g) + 0.5) / g)
    o = np.zeros((n(sec) + g,) + x.shape[1:]); last = -g
    for p in range(0, n(sec), h):
        for _ in range(12):
            s = int(r.integers(0, len(x) - g))
            if abs(s - last) > h // 2: break
        last = s; o[p:p + g] += shape(w, x[s:s + g])
    return o[:n(sec)]


def widen(x, seed, grain=0):
    """Mono em estéreo sem eco: dois passa-tudo diferentes."""
    def ap(y, d, g): b = np.zeros(d + 1); b[0] = -g; b[d] = 1; a = np.zeros(d + 1); a[0] = 1; a[d] = -g; return signal.lfilter(b, a, y)
    r = rng(seed); o = []
    for _ in range(2):
        y = x
        for d in r.integers(120, 900, 3): y = ap(y, int(d), 0.55)
        o.append(y)
    return np.stack(o, 1)


# ---------- síntese
def modal(sec, freqs, taus, amps, seed=0, jit=0.0, click=0.0, soft=0.0005):
    """Batida em corpo rígido: soma de modos amortecidos com um estalo de ruído."""
    t = tt(sec); r = rng(seed); y = np.zeros(len(t))
    for f, d, a in zip(freqs, taus, amps):
        y += a * np.sin(2 * np.pi * f * (1 + jit * r.uniform(-1, 1)) * t + r.uniform(0, 6.28)) * np.exp(-t / (d * (1 + jit * r.uniform(-1, 1))))
    if click: y += r.standard_normal(len(t)) * 0.4 * click * np.exp(-t / 0.0018)
    return y * np.minimum(1, t / soft)


def sweep(sec, f0, f1, tau, amp=1.0, dec=0.1):
    """Seno que cai de f0 a f1: o soco grave de tiro e explosão."""
    t = tt(sec); f = f1 + (f0 - f1) * np.exp(-t / tau); return amp * np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / dec) * np.minimum(1, t / 0.0008)


def tone(sec, hz, a=0.005, d=0.15, harm=((1, 1.0),)):
    t = tt(sec); y = sum(g * np.sin(2 * np.pi * hz * k * t) for k, g in harm); return y * np.minimum(1, t / a) * np.exp(-np.maximum(0, t - a) / d)


def crack(sec, seed, tau=0.0025, lo=1500):
    """Estalo supersônico: onda em N e ruído curtíssimo."""
    t = tt(sec); w = 0.00035; y = np.where(t < 2 * w, 1 - t / w, 0) * 1.0
    return hp(y + rng(seed).standard_normal(len(t)) * 0.5 * np.exp(-t / tau), lo, 1)


def sweptnoise(sec, seed, f0, f1, width=0.5, curve=None):
    """Ruído por banda que se move de f0 a f1 (zunido, sopro)."""
    x = rng(seed).standard_normal(n(sec)); N = 512; f, t, Z = signal.stft(x, SR, nperseg=N, noverlap=384)
    k = t / t[-1]; k = curve(k) if curve else k; c = f0 * (f1 / f0) ** k
    G = np.exp(-0.5 * ((np.log2(np.maximum(f, 20))[:, None] - np.log2(c)[None]) / width) ** 2)
    return signal.istft(Z * G, SR, nperseg=N, noverlap=384)[1][:n(sec)] * 3


def verb(x, sec, seed, bright=6000, dark=1200, pre=0.008, early=8, size=0.03):
    """Cauda estéreo por convolução com ruído que escurece; primeiras reflexões discretas."""
    L = n(sec); t = np.arange(L) / SR; o = []
    r = rng(seed)
    for _ in range(2):
        w = r.standard_normal(L); a, b = lp(w, bright), lp(w, dark) * 1.8; k = np.clip(t / (sec * 0.45), 0, 1)
        h = (a * (1 - k) + b * k) * np.exp(-6.9 * t / sec) * np.clip((t - pre) / 0.01, 0, 1) * 0.05
        for i in range(early): h[min(L - 1, n(pre + size * r.uniform(0.1, 1) * (i + 1) / early * 2))] += r.choice([-1, 1]) * 0.6 * (1 - i / early)
        o.append(signal.fftconvolve(mono(x), h))
    return np.stack(o, 1)


@memo
def takes(name, gap=0.35, thr=0.05, clean=0, hpf=60, ch=1, maxd=3.0, pre=0.005, b=0.04):
    """Separa as tomadas de uma gravação: trechos com som cercados por silêncio de pelo menos gap segundos."""
    x = hp(load(name, ch), hpf)
    if clean: x = denoise(x, clean)
    e = envelope(x, 0.008); on = np.nonzero(e > e.max() * thr)[0]
    if not len(on): return []
    cut = np.nonzero(np.diff(on) > n(gap))[0]; st = np.r_[on[0], on[cut + 1]]; en = np.r_[on[cut], on[-1]]
    return [fade(x[max(0, s - n(pre)):min(len(x), min(f + n(0.05), s + n(maxd)))], 0.002, b) for s, f in zip(st, en) if (f - s) > n(0.006)]
