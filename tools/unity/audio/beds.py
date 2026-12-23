"""Ambientes em laço (estéreo) e sons distantes soltos de cada lugar."""
from dsp import *

SEC = 24.0


def src(code, t0=0.0, dur=None, hz=35):
    return peak(hp(load(f'red/{code}', 2, t0, dur), hz))


def bed(code, seed, sec=SEC, hz=35, hi=None, grain=2.6):
    x = src(code, 0, 60, hz)
    if hi: x = lp(x, hi)
    return peak(texture(x, sec + 1.5, seed, min(grain, len(x) / SR / 3)))


def hum(hz, seed, sec=SEC + 1.5):
    """Zumbido de rede elétrica; frequências inteiras fecham sem estalo."""
    t = tt(sec); y = np.sin(2 * np.pi * hz * t) + .4 * np.sin(4 * np.pi * hz * t) + .2 * np.sin(6 * np.pi * hz * t)
    return np.stack([y, np.roll(y, n(.004 + .001 * seed))], 1) / 1.6


def build(emit):
    loop = lambda cid, x, lufs: emit(cid, [loopify(x[:n(SEC + 1.5)], 1.5)], lufs, loop=True)
    loop('Ambience/bed_warehouse', mix((bed('R22-40', 1, hi=2200), 0, .5), (bed('R22-15', 2, hi=900), 0, .6), (hum(60, 1), 0, .025)), -31)
    loop('Ambience/bed_station', mix((bed('R10-02', 3, hi=1600), 0, .7), (bed('R22-15', 4, hi=400), 0, .5), (hum(50, 2), 0, .05)), -31)
    loop('Ambience/bed_city', mix((bed('R20-05', 5), 0, .9), (bed('R22-11', 6, hi=3000), 0, .25)), -30)
    loop('Ambience/bed_lab', mix((bed('R21-41', 7, hz=60, hi=5000), 0, .45), (bed('R17-53', 8, hi=700), 0, .35), (hum(100, 3), 0, .06)), -34)
    loop('Ambience/bed_port', mix((bed('R23-11', 9), 0, .55), (bed('R22-11', 10, hi=4500), 0, .55)), -30)
    loop('Ambience/rain_outdoor', mix((bed('R30-24', 11), 0, .8), (bed('R22-23', 12), 0, .4)), -28)
    loop('Ambience/rain_indoor', mix((bed('R22-17', 13, hi=2800), 0, 1),), -32)

    def cut(code, t0, dur, hi=4500, sec=None):
        """Trecho distante: abafado, com cauda."""
        x = src(code, t0, dur, 80); m = mono(x)
        return fade(mix((lp(m, hi), 0, .8), (mono(peak(verb(m, sec or 1.6, len(code) + int(t0 * 10), 2500, 600, .06, 8, .2))), 0, .45)), .05, .6)

    def pick(code, count, maxd=3.0, hi=4500, gap=.3):
        v = [t for t in takes(f'red/{code}', gap, .12, 0, 90, 1, maxd) if len(t) > n(.25)]
        if not v: return [cut(code, i * 2.0, maxd, hi) for i in range(count)]
        out = []
        for i in range(min(count, len(v))):
            m = v[i * len(v) // min(count, len(v))]
            out.append(fade(mix((lp(m, hi), 0, .8), (mono(peak(verb(m, 1.6, i + 500, 2500, 600, .06, 8, .2))), 0, .45)), .02, .5))
        return out

    emit('Ambience/dist_warehouse', pick('R08-55', 3) + pick('R16-31', 1) + pick('R16-34', 2), -27)
    emit('Ambience/dist_station', [cut('R08-20', 0, 5, 2600, 2.8), cut('R20-46', 0, 4, 2200, 2.8)] + pick('R27-39', 3, hi=2500), -28)
    emit('Ambience/dist_city', pick('R01-24', 2) + [cut('R22-13', 0, 4, 900, 2.5)], -30)
    emit('Ambience/dist_lab', pick('R19-39', 2, hi=3500) + [cut('R29-07', 0, 3, 1800)], -32)
    emit('Ambience/dist_port', pick('R01-71', 2, hi=6000) + pick('R04-46', 2, hi=6000) + [cut('R05-35', 0, 4, 2500)], -29)
    emit('Ambience/thunder', [fade(src(c, 0, 8, 25), .01, 1.0) for c in ('R30-28', 'R30-29', 'R30-30')], -22)
