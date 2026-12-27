"""Som do tempo: pingo solto, pisada no molhado e vento da neve. Só gravação da Red Library (CC0).
Uso: python -I build2.py --out ../../../deadlock/Assets/Deadlock/Audio/Clips weather"""
from dsp import *


def cut(k, hpf, dur, keep, thr=.2, gap=.14):
    """Trechos a partir de cada ataque, filtrados por `keep(centroide, tempo de 80% da energia)`."""
    x = hp(load('red/' + k), hpf); o = []
    for t in onsets(x, thr, gap):
        s = x[max(0, n(t - .004)):n(t) + n(dur)]
        if len(s) < n(dur): continue
        P = np.abs(np.fft.rfft(s, 32768)) ** 2; f = np.fft.rfftfreq(32768, 1 / SR); e = np.cumsum(s * s)
        if keep((P * f).sum() / P.sum(), np.searchsorted(e, .8 * e[-1]) / SR): o.append(peak(s))
    return o


def build(emit):
    # Pingo: só o ataque curto e o seu rastro; o resto da gravação morre na queda exponencial.
    drips = cut('R01-18', 450, .3, lambda c, d: 1200 < c < 3600 and d < .16, .12, .2)
    emit('Ambience/drip', [fade(decay(s, .03, .055), .001, .06) for s in drips[:10]], -34, 'pingo solto em poça e beirada')
    wade = cut('R10-31', 320, .32, lambda c, d: c > 1800 and d > .03)
    emit('Footsteps/splash_walk', [fade(decay(s, .12, .08), .004, .08) for s in wade[:8]], -33, 'respingo por cima do passo')
    run = cut('R10-46', 260, .3, lambda c, d: c > 850, .12) + cut('R23-09', 260, .3, lambda c, d: True)
    emit('Footsteps/splash_run', [fade(decay(s, .12, .09), .003, .08) for s in run[:8]], -29, 'respingo correndo')
    w = hp(load('red/R22-15', 2, 2, 25.5), 60)
    emit('Ambience/bed_wind_snow', [loopify(lp(w, 2500), 1.5)], -37, 'vento baixo na neve', loop=True)
    print({'drip': len(drips), 'walk': len(wade), 'run': len(run)})
