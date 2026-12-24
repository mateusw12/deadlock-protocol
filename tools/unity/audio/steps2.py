"""Passos: cada piso com a sua própria gravação e o seu próprio jeito de soar. Nada (calcanhar, bota, ruído) é comum a todos."""
from dsp import *
from scipy.ndimage import uniform_filter1d


def lav(*names): return [load('lav/' + x) for x in names]


def feat(x):
    """Cor e duração resumidas, para achar as tomadas típicas de uma gravação."""
    x = peak(x)[:n(.3)]; P = np.abs(np.fft.rfft(x, 16384)) ** 2; f = np.fft.rfftfreq(16384, 1 / SR); e = np.geomspace(60, 9000, 12)
    a = [10 * np.log10(P[(f >= p) & (f < q)].sum() + 1e-9) for p, q in zip(e, e[1:])]; c = np.cumsum(x * x); c = c / c[-1]; a = np.array(a) - max(a)
    return np.r_[a, 60 * np.searchsorted(c, .5) / n(.3), 60 * np.searchsorted(c, .9) / n(.3)]


def typical(v, k):
    """As k tomadas mais próximas da mediana: joga fora tropeço, esbarrão e passo pela metade."""
    F = np.array([feat(x) for x in v]); d = np.sqrt(((F - np.median(F, 0)) ** 2).mean(1)); return [v[i] for i in sorted(np.argsort(d)[:k])]


def rise(x): e = envelope(x, .006); return (e.argmax() - np.argmax(e > e.max() * .1)) / SR


def rec(code, dur, k, thr=.3, gap=.3, clean=14, hpf=55, pre=.004, slow=.022):
    v = [x for x in hits('red/' + code, dur, thr, gap, pre, clean, hpf) if len(x) >= n(dur) * .98 and rise(x) < slow]; return [peak(x) for x in typical(v, k)]


def env(x, hold, tau, attack=0.0):
    t = np.arange(len(x)) / SR; y = x * np.where(t < hold, 1, np.exp(-(t - hold) / tau)); return y * np.clip(t / attack, 0, 1) ** .7 if attack else y


def press(x, c):
    e = uniform_filter1d(np.abs(x), n(.012)) + 1e-9; return peak(x * np.maximum(e / e.max(), db(-34)) ** -c)


def grains(pool, sec, count, seed, tau, glen=(.02, .07), lo=.15):
    """Pedacinhos de gravações reais espalhados no tempo: caco e cascalho sob a sola."""
    r = rng(seed); y = np.zeros(n(sec) + n(.1))
    for j in range(count):
        g = peak(pool[int(r.integers(len(pool)))]); L = n(r.uniform(*glen)); s = int(r.integers(0, max(1, min(len(g) - L, n(.16))))); s = g[s:s + L]; s = pitch(s, r.uniform(.85, 1.2)); s = fade(s, .0008, len(s) / SR * .7)
        p = n(min(r.exponential(tau) if j else 0, sec * .85)); y[p:p + len(s)] += s[:len(y) - p] * r.uniform(lo, 1)
    return y[:n(sec)]


def pools():
    P = {}
    P['concrete'] = rec('R27-45', .3, 14, .3, .3, 16, 90)
    P['metal'] = rec('R11-41', .42, 14, .25, .4, 14, 110)
    P['wood'] = rec('R10-21', .3, 7, .25, .3, 14, 60); P['hollow'] = rec('R10-09', .3, 16, .35, .4, 12, 50)
    P['dirt'] = rec('R19-19', .42, 12, .25, .5, 12, 45); P['dirtrun'] = rec('R11-11', .3, 10, .3, .3, 12, 45); P['gravel'] = rec('R11-03', .32, 16, .25, .3, 14, 200)
    P['snow'] = rec('R10-35', .46, 20, .3, .45, 14, 90, slow=.08); P['crisp'] = [peak(load(f'kenney/footstep_snow_{i:03d}')) for i in range(5)]
    P['shard'] = lav(*[f'bfh1_glass_falling_{i:02d}' for i in range(1, 5)], *[f'bfh1_glass_breaking_{i:02d}' for i in range(1, 7)], *[f'sfx100v2_glass_{i:02d}' for i in range(1, 4)])
    P['plate'] = [load(f'kenney/impactPlate_medium_{i:03d}') for i in range(5)]; return P


def step(P, surf, i, kind):
    """kind: walk, run, crouch, land. Peso muda a gravação usada, a dureza e a duração, não só o volume."""
    hard = {'walk': 1, 'run': 1.25, 'crouch': .55, 'land': 1.6}[kind]; get = lambda k, j=0: P[k][(i + j + {'walk': 0, 'run': 5, 'crouch': 3, 'land': 9}[kind]) % len(P[k])]; big = kind in ('run', 'land')
    if surf == 'concrete':  # toque seco e duro, quase sem grave nem cauda
        y = eq(env(get('concrete'), .03, .045 * hard), (2100, 5, .9), (180, -5, 0)); y = mix((y, 0, 1), (peak(env(get('concrete', 7), .01, .03)), .075 / hard, .4))
        if big: y = mix((y, 0, 1), (peak(lp(get('concrete', 4), 420)), .002, .55))
    elif surf == 'metal':  # chapa que canta
        y = eq(press(get('metal'), .2), (2300, 5, 1.1), (200, -8, 0)); ring = press(get('plate'), .2); y = mix((y, 0, .75), (peak(eq(pitch(ring, 1.22 + .05 * (i % 3)), (2600, 4, .9), (300, -5, 0)))[:n(.45)], .001, .8 * hard ** .4))
        y = env(y, .1 * hard, .17 * hard)
    elif surf == 'wood':  # tábua oca: corpo entre 120 e 300 Hz, pouco agudo
        y = mix((hp(lp(get('wood'), 2600, 1), 110), 0, .7), (peak(eq(hp(get('hollow'), 110), (240, 7, 1.1))), .001, .95 if big else .75)); y = env(eq(y, (3500, -8, 0)), .07, .075 * hard)
    elif surf == 'dirt':  # baque abafado e terra se acomodando
        b = get('dirtrun' if big else 'dirt'); y = mix((lp(press(b, .15), 1500, 1), 0, 1), (peak(bp(get('gravel'), 1100, 5200)), .016, .3 * hard)); y = env(eq(y, (85, 6, 0), (240, -7, 1)), .1, .1, .004)
    elif surf == 'glass':  # caco moendo sob a sola
        y = grains(P['shard'], .36, int(16 * hard) + 6, i * 17 + {'walk': 1, 'run': 2, 'crouch': 3, 'land': 4}[kind], .075 if not big else .05); y = mix((peak(hp(y, 1800)), 0, 1), (peak(env(lp(get('concrete'), 900), .015, .03)), 0, .4 * hard))
    else:  # neve: ataque macio, rangido longo que comprime, nenhum estalo
        a = press(get('snow'), .22); y = mix((a, 0, 1), (peak(hp(get('crisp'), 1500))[:n(.34)], .02, .6)); y = env(eq(y, (1100, 4, .8), (250, -7, 0), (3800, 5, 0)), .15, .085 * hard, .026)
    q = {'walk': 1, 'run': .96, 'crouch': 1.03, 'land': .82}[kind]; y = pitch(peak(y), q)
    if kind == 'crouch': y = env(eq(lp(y, 7500, 1), (110, -3, 0)), .06, .08, .01)
    if kind == 'land': o = pitch(peak(step(P, surf, i + 2, 'run')), .9); y = drive(mix((y, 0, 1), (o, .03 + .006 * i, .8)), 1.3)
    L = {'walk': .36, 'run': .3, 'crouch': .3, 'land': .55}[kind] + (.1 if surf in ('metal', 'snow') else 0); return fade(peak(y)[:n(L)], .0005, L * .3)


def build(emit):
    P = pools(); used = set(__import__('dsp').USED)
    for s in ('concrete', 'metal', 'wood', 'dirt', 'glass', 'snow'):
        for kind, c, lufs in (('walk', 8, -27.5), ('run', 8, -23.5), ('crouch', 6, -33.5), ('land', 3, -20.0)):
            __import__('dsp').USED.update(u for u in used if any(k in u for k in SRCS[s])); emit(f'Footsteps/land_{s}' if kind == 'land' else f'Footsteps/step_{s}_{kind}', [step(P, s, i, kind) for i in range(c)], lufs, 'gravação própria do piso')


SRCS = dict(concrete=['R27-45'], metal=['R11-41', 'impactPlate_medium'], wood=['R10-21', 'R10-09'], dirt=['R19-19', 'R11-11', 'R11-03'], glass=['glass', 'R27-45'], snow=['R10-35', 'footstep_snow'])
