"""Chuva em laço, leve e pesada, a céu aberto e sobre telhado de metal. Canais sorteados à parte: estéreo sem eco."""
from dsp import *

SEC = 24.0


def src(k, lo, t0=0.0, dur=None): return peak(hp(load(k, 1, t0, dur), lo, 3))
def st(x, seed, grain=2.4): return np.stack([peak(texture(x, SEC + 1.5, seed + c, min(grain, len(x) / SR / 3))) for c in (0, 50)], 1)


def drops(k, lo, keep):
    """Só as gotas que saltam do chiado: expansor sobre a gravação."""
    x = src(k, lo); e = envelope(x, .003); m = np.median(e); return peak(x * np.clip((e / (m * keep)) ** 2, .02, 1))


def build(emit):
    loop = lambda cid, x, lufs, note: emit('Ambience/' + cid, [loopify(x[:n(SEC + 1.5)], 1.5)], lufs, note, loop=True)
    top = src('lav/30-cc0-sfx-loops_rain', 5000)
    light = drops('red/R22-16', 500, 2.6); loop('rain_light_outdoor', mix((st(light, 1), 0, 1), (st(eq(src('red/R22-16', 900, 1, 26), (3500, 3, .8)), 3), 0, .16), (st(top, 5, .9), 0, .08)), -36, 'gotas separadas sobre chiado baixo')
    pour = src('red/R23-32', 160); loop('rain_heavy_outdoor', mix((st(pour, 11), 0, 1), (st(src('red/R30-25a', 200, 1, 42), 13), 0, .6), (st(lp(src('red/R22-21', 70, 1, 23), 600), 15), 0, .35), (st(top, 17, .9), 0, .16)), -26, 'aguaceiro contínuo')
    sheet = [first(peak(load(f'lav/metal_sheet_{i:02d}')), .1, .0005)[:n(.35)] for i in (2, 5, 6)]; tin = [first(peak(load(f'kenney/impactTin_medium_{i:03d}')), .1, .0005)[:n(.2)] for i in range(5)]

    def taps(rate, seed, lo, hi):
        """Pingos na chapa: batidas reais de folha de metal, sorteadas no tempo, no tom e na força."""
        o = []
        for c in (0, 1):
            r = rng(seed + c); y = np.zeros(n(SEC + 2)); pool = [fade(pitch(x, k)[:n(.16)], .0004, .1) for x in sheet + tin for k in (1.5, 1.9, 2.4)]
            for _ in range(int(rate * (SEC + 1.8))): g = pool[int(r.integers(len(pool)))]; p = int(r.integers(0, n(SEC + 1.8))); y[p:p + len(g)] += g * r.uniform(.15, 1) ** 2
            o.append(bp(y, lo, hi))
        x = np.stack(o, 1); return x / np.percentile(np.abs(x), 99.8)
    roof = src('red/R22-17', 200); ir = sheet[1] * np.exp(-tt(.35)[:len(sheet[1])] / .06)
    loop('rain_light_roof', mix((taps(24, 21, 500, 6500), 0, 1), (st(lp(roof, 1500), 23), 0, .2)), -35, 'pingos na chapa')
    ring = lambda x: peak(np.stack([signal.fftconvolve(x[:, c], ir)[:len(x)] for c in (0, 1)], 1))
    loop('rain_heavy_roof', mix((ring(st(src('red/R30-24', 180, 2, 60), 31)), 0, 1), (taps(170, 33, 350, 5000), 0, .5), (st(lp(pour, 900), 35), 0, .3)), -26, 'aguaceiro ressoando na chapa')
