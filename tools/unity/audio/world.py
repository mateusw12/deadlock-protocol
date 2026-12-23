"""Explosões, granadas, surdez, bomba e peças do cenário."""
from dsp import *


def shards(seed, count, sec, lo, hi, tau, ring):
    """Pedaços caindo: modos curtos espalhados no tempo, cada vez mais raros."""
    r = rng(seed); y = np.zeros(n(sec))
    for _ in range(count):
        p = int(min(r.exponential(tau), sec * .85) * SR); f = r.uniform(lo, hi); d = ring * r.uniform(.4, 1.6)
        g = modal(min(d * 6, sec), [f, f * 1.63, f * 2.4], [d, d * .7, d * .4], [1, .6, .3], int(r.integers(1e6)), .1, .8) * r.uniform(.15, 1) ** 2
        e = min(len(y), p + len(g)); y[p:e] += g[:e - p]
    return y


def build(emit):
    # ---- Explosões: estalo próprio, corpo gravado e soco grave.
    rec = [first(hp(load(f'red/{a}', 2), 28), .12, .002) for a in ('R30-06', 'R09-50', 'R09-49', 'R09-53')]
    near = []
    for i, x in enumerate(rec):
        x = peak(x)[:n(3.2)]; L = len(x) / SR
        y = mix((x, 0, 1), (sweep(min(L, 1.6), 120, 30, .06, 1, .32), 0, .8), (crack(.03, i + 300, .004, 600), 0, .7))
        near.append(fade(drive(decay(y, .25, .7), 2.0), .0002, .4))
    emit('World/blast_near', near, -9, 'camadas: gravação, soco grave e estalo próprios')
    far = []
    for i, x in enumerate(rec[:3]):
        m = peak(mono(x))[:n(3)]; w = mono(peak(verb(m[:n(.5)], 3.2, i + 310, 1400, 300, .1, 8, .35)))
        y = mix((lp(m, 700 + i * 90, 2), 0, .8), (w, .05, .7), (sweep(1.0, 70, 28, .08, 1, .4), 0, .35))
        far.append(fade(y[:n(3.6)], .012, .8))
    emit('World/blast_far', far, -16, 'versão distante: abafada e espalhada')
    emit('World/blast_debris', [fade(hp(shards(i + 320, 55, 1.9, 700, 4200, .4, .014), 250), .001, .3) for i in range(3)], -22, 'síntese própria')
    big = [first(hp(load(f'red/{a}', 2), 24), .12, .002) for a in ('R09-52', 'R29-33')]
    emit('World/bomb_blast', [fade(drive(decay(mix((peak(x)[:n(6)], 0, 1), (sweep(3, 90, 24, .2, 1, .9), 0, 1), (sweptnoise(2.5, i + 330, 900, 80, 1.2) * np.exp(-tt(2.5) / .8), .05, .5)), 1.0, 1.7), 2.0), .0002, 1.2) for i, x in enumerate(big)], -8, 'camadas: gravação e soco grave próprio')

    # ---- Granadas.
    def pin(i):
        ring = modal(.3, [2850 + 90 * i, 4310, 6420], [.07, .045, .03], [.5, .35, .2], i + 340, .03, .5)
        lever = modal(.2, [1240, 2210 + 60 * i, 3650], [.03, .02, .012], [.7, .45, .2], i + 343, .05, 1)
        scrape = sweptnoise(.09, i + 346, 3300, 5200, .35) * np.sin(np.pi * np.linspace(0, 1, n(.09)))
        return mix((scrape, 0, .35), (ring, .085, .8), (lever, .27 + .01 * i, .6), (peak(load('kenney/metalClick')), .08, .35))
    emit('Grenades/pin', [pin(i) for i in range(3)], -26)
    cloth = [load(f'kenney/cloth{i}') for i in (1, 2, 3)]
    emit('Grenades/toss', [mix((sweptnoise(.28, i + 350, 500, 1700, .55, lambda k: np.sin(np.pi * k)) * np.sin(np.pi * np.linspace(0, 1, n(.28))) ** 2, 0, 1), (peak(cloth[i])[:n(.25)], 0, .25)) for i in range(3)], -28)
    hard = [mix((modal(.25, [980 * q, 1730 * q, 2890 * q, 4400 * q], [.045, .03, .02, .012], [.6, .4, .25, .15], i + 360, .05, 1.2), 0, 1), (peak(load(f'kenney/impactMetal_light_{i:03d}')), 0, .7)) for i, q in enumerate((1, 1.07, .94, 1.12, .9))]
    emit('Grenades/bounce_hard', hard, -22)
    emit('Grenades/bounce_soft', [mix((modal(.2, [260 * q, 470 * q, 820 * q], [.03, .022, .012], [1, .5, .25], i + 370, .08, 1.1), 0, .8), (peak(load(f'kenney/impactSoft_medium_{i:03d}')), 0, .9)) for i, q in enumerate((1, 1.1, .92, 1.05))], -24)

    def hiss(i):
        sec = 5.5; t = tt(sec); r = rng(i + 380); wob = lp(r.standard_normal(len(t)), 8, 1) * 6
        p = np.exp(-t / 1.9) * np.clip(1 - t / 5.3, 0, 1) * np.minimum(1, t / .05)
        gas = bp(noise(sec, i + 381), 1400, 7800) * .9 + bp(noise(sec, i + 382), 350, 950) * .5
        steam = peak(hp(load('red/R17-34', 1, .4 + i * 1.3, sec), 500)); steam = np.pad(steam, (0, max(0, len(t) - len(steam))))[:len(t)]
        pop = modal(.2, [240, 610, 1480], [.05, .03, .015], [1, .5, .3], i + 383, .05, .9)
        return fade(mix((pop, 0, .9), (peak(gas * (1 + .25 * wob) * p), .02, .55), (steam * p, .02, .35)), .0005, .5)
    emit('Grenades/smoke', [hiss(i) for i in range(2)], -20)

    def bang(i):
        sec = 1.4; t = tt(sec)
        body = lp(noise(sec, i + 390), 9000) * np.exp(-t / .05) * 3
        x = peak(first(hp(load('red/R11-51' if i else 'red/R09-53', 1), 90), .2, .001))[:n(sec)]
        y = mix((crack(.03, i + 392, .006, 700), 0, 1.4), (body, 0, 1), (sweep(.4, 230, 70, .02, 1, .08), 0, .8), (decay(x, .02, .12), 0, .6))
        return fade(drive(y[:n(sec)], 2.6), .0002, .2)
    emit('Grenades/flash', [bang(i) for i in range(2)], -9, 'camadas: gravação, estalo e soco próprios')
    emit('Grenades/flash_far', [fade(mix((lp(peak(bang(i)), 1600), 0, .8), (mono(peak(verb(bang(i)[:n(.2)], 1.8, i + 395, 2200, 500, .07, 7, .25))), .03, .6)), .006, .4) for i in range(2)], -18, 'versão distante')
    t = tt(4.2)
    ring = (np.sin(2 * np.pi * 3920 * t) * .6 + np.sin(2 * np.pi * 3927 * t) * .3 + np.sin(2 * np.pi * 5610 * t) * .12 * np.exp(-t / .8)) * np.minimum(1, t / .06) * np.exp(-t / 1.35) * np.clip(1 - t / 4, 0, 1)
    emit('Ears/ringing', [fade(ring, .01, .3)], -22, 'síntese própria')

    # ---- Bomba.
    beep = lambda hz, sec=.09, d=.035: fade(tone(sec, hz, .002, d, ((1, 1), (2, .25), (3, .12))), .001, .02)
    emit('Bomb/beep', [beep(2350, .12, .05)], -18, 'síntese própria')
    emit('Bomb/key', [mix((beep(hz), 0, .7), (peak(load(f'kenney/click{i + 1}')), 0, .5)) for i, hz in enumerate((1175, 1397, 1568, 1760))], -27)
    emit('Bomb/arm', [mix((peak(load('kenney/metalLatch')), 0, .8), (beep(1568), .18, .6), (beep(1568), .3, .6), (beep(2350, .3, .15), .42, .8))], -18)
    emit('Bomb/disarm', [mix((peak(load('kenney/metalClick')), 0, .9), (beep(1760, .15, .08), .12, .6), (beep(1175, .15, .08), .24, .6), (beep(784, .4, .2), .36, .7))], -20)

    # ---- Peças do cenário.
    emit('World/glass_fall', [fade(shards(i + 430, 26, 1.2, 3400, 9000, .3, .03), .001, .2) for i in range(3)], -24, 'síntese própria')
    pop = lambda i: fade(drive(mix((lp(noise(.5, i + 400), 5900) * np.exp(-tt(.5) / .045) * 2.5, 0, 1), (sweep(.3, 210, 60, .03, 1, .09), 0, .7), (crack(.02, i + 402), 0, .6)), 1.5), .0002, .08)
    emit('World/tyre_pop', [pop(i) for i in range(2)], -14, 'síntese própria')
    steam = peak(hp(load('red/R17-34', 1, .3, 3.2), 700))
    t = np.arange(len(steam)) / SR
    emit('World/tyre_leak', [fade(steam * np.exp(-t / 1.1) * np.where(t > 1.6, .6 + .4 * np.sign(np.sin(2 * np.pi * (15 - t * 2) * t)), 1), .02, .4)], -23)
    emit('World/relay', [mix((peak(load('kenney/metalLatch')), 0, .9), (modal(.3, [98, 196, 780], [.12, .08, .02], [.8, .4, .3], i + 410, .04, .8), .04, .8)) for i in range(2)], -22)
    emit('World/gate_open', [fade(mix((peak(load('red/R19-29', 1, 0, 2.6)), 0, 1), (modal(1.2, [110, 176, 243], [.4, .3, .2], [1, .7, .4], i + 415, .05, 2), .05, .4)), .002, .4) for i in range(1)], -16)
    ken = lambda nme: peak(load(f'kenney/{nme}'))
    emit('World/pickup', [mix((ken(f'handleSmallLeather{s}'), 0, .7), (ken('metalClick'), .09, .6), (ken('beltHandle1'), .02, .4)) for s in ('', '2')], -24)
    emit('World/shield_raise', [mix((ken('beltHandle2'), 0, .7), (ken('impactPlate_light_000'), .13, .35), (ken('cloth2'), 0, .4))], -28)
    emit('World/shield_lower', [mix((ken('beltHandle1'), 0, .7), (ken('impactPlate_light_001'), .1, .25), (ken('cloth3'), 0, .4))], -30)
    emit('World/hurt', [fade(mix((ken(f'impactPunch_medium_{i:03d}'), 0, .7), (sweep(.2, 95, 55, .05, 1, .09), 0, .8), (lp(noise(.2, i + 420), 700) * np.exp(-tt(.2) / .05), 0, 1.5)), .0005, .05) for i in range(4)], -19)
