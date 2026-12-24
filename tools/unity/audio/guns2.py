"""Segunda versão dos tiros: cada arma tem gravação própria e cada classe tem transiente, corpo, mecânica e cauda diferentes.
Nada é comum a todas: sem grave, estalo ou saturação sintéticos compartilhados. Free Firearm Sound Library (CC0)."""
from dsp import *
from scipy.ndimage import uniform_filter1d


# rec: letra da gravação; mid: tomada a meia distância; k: tom; hold/tau/len: duração do corpo; sw: quanto o corpo real sobe em relação ao estalo (0 a 1)
# hp/lp: limites; eq: cor da classe; eqt: cor da cauda; oct: grave tirado da própria gravação uma oitava abaixo (ganho, corte, tau); snap: ganho do estalo inicial em dB
# split: atraso do corpo em relação ao estalo (s); mech: [(arquivo, tomada, atraso, ganho)]; tail: duração externa, queda, ganho em LU, fonte, eco (atraso, ganho); room: duração, brilho, tamanho
G = dict(
 # Pistola: seca, média-aguda, ferrolho corrediço audível, quase sem cauda.
 pistol=dict(rec='X', lv=-20, cr=12.5, mid='X_31', k=1.0, hold=.012, tau=0.039, len=0.23, sw=0.30, hp=170, lp=15000, eq=[(1750, 6, 1.1), (300, -4, .9)], snap=2, mech=[('X_16', 0, .052, 0.21)], lufs=-15.2, tail=(.8, .22, -9, 'mid', None), eqt=[(1500, 4, .8), (250, -6, 0)], room=(.42, 8500, .012)),
 autopistol=dict(rec='F', lv=-20.8, cr=15, mid='F_41', k=1.12, hold=.006, tau=0.021, len=0.15, sw=0.23, hp=480, lp=7500, eq=[(2900, 6, 1.0), (900, -5, .9)], snap=4, mech=[('A_8', 0, .03, 0.10)], lufs=-16.2, tail=(.55, .13, -11, 'mid', None), eqt=[(3000, 5, .8), (300, -9, 0)], room=(.3, 10500, .008)),
 # Revólver: estouro cheio nos médios-graves, sem mecânica depois, cauda que rola.
 revolver=dict(rec='V', lv=-17.6, cr=9, mid='V_22', k=.86, hold=.04, tau=0.143, len=0.74, sw=0.63, hp=50, lp=5000, eq=[(300, 6, .9), (1000, 3, 1.2), (3500, -5, 0)], snap=-1, mech=[], lufs=-12.8, tail=(2.0, .62, -5, 'mid', (.21, .35)), eqt=[(380, 5, .7), (3500, -6, 0)], room=(1.0, 4200, .03)),
 # Submetralhadora: caixa oca nos médios, ferrolho aberto batendo, cauda curta.
 smg=dict(rec='G', lv=-20.2, cr=12.5, mid='G_20', k=.97, hold=.014, tau=0.036, len=0.20, sw=0.38, hp=150, lp=5200, eq=[(720, 7, 1.1), (2600, -4, 1)], snap=-3, mech=[('G_3', 0, .03, 0.31), ('G_10', 0, .05, 0.09)], lufs=-15.4, tail=(.6, .15, -9, 'mid', None), eqt=[(800, 6, 1), (3500, -7, 0)], room=(.36, 3800, .014)),
 pdw=dict(rec='P', lv=-21, cr=16, mid='P_16', k=1.14, hold=.005, tau=0.018, len=0.13, sw=0.24, hp=360, lp=18000, eq=[(7200, 7, .8), (1150, 4, 1.2), (2700, -5, 1), (600, -4, 1)], snap=3, mech=[('D_13', 0, .034, 0.12)], lufs=-15.8, tail=(.55, .12, -11, 'mid', None), eqt=[(4500, 6, .7), (400, -9, 0)], room=(.28, 12000, .01)),
 # Fuzil: estalo agudo e tranco metálico, eco curto.
 carbine=dict(rec='D', lv=-18.8, cr=11.5, mid='D_24', k=1.03, hold=.018, tau=0.051, len=0.32, sw=0.40, hp=75, lp=16000, eq=[(3200, 6, 1), (130, 4, 1), (700, -6, .9)], snap=3, mech=[('D_13', 0, .055, 0.12)], lufs=-13.4, tail=(1.2, .3, -7, 'mid', (.13, .4)), eqt=[(2600, 4, .9), (500, -4, 1)], room=(.6, 7500, .02)),
 bullpup=dict(rec='T', lv=-19.4, cr=12.5, mid='T_17', k=1.1, hold=.018, tau=0.068, len=0.35, sw=.42, hp=210, lp=6500, eq=[(1080, 7, 1.3), (3000, -5, .9), (320, -4, 1)], snap=0, mech=[('D_16', 0, .028, 0.26)], lufs=-14.0, tail=(.85, .2, -8, 'mid', None), eqt=[(1100, 7, 1.4), (4000, -5, 0)], room=(.45, 5200, .016)),
 battle=dict(rec='C', lv=-17.4, cr=9, mid='C_31', k=.9, hold=.035, tau=0.105, len=0.54, sw=0.53, hp=42, lp=11000, eq=[(165, 8, .9), (1900, 3, 1.3), (600, -6, .9)], snap=0, mech=[('C_1', 0, .062, 0.15)], oct=(.35, 130, .1), lufs=-12.6, tail=(1.7, .45, -6, 'mid', (.17, .35)), eqt=[(180, 5, .8), (900, -4, .9)], room=(.8, 4600, .026)),
 # Fuzil de precisão curta: estalo fino separado do corpo.
 scout=dict(rec='L', lv=-18.9, cr=13, mid='L_17', k=1.13, hold=.01, tau=0.060, len=0.41, sw=0.43, hp=120, lp=18000, eq=[(6800, 8, .8), (450, 3, 1), (1700, -6, 1)], snap=6, split=.011, mech=[], lufs=-13.6, tail=(1.6, .4, -7, 'far', (.24, .5)), eqt=[(1600, 5, .8), (250, -5, 0)], room=(.6, 9500, .028)),
 # Metralhadora: pancada grossa e chocalho de fita.
 lmg=dict(rec='B', lv=-17.8, cr=10, mid='B_16', k=.96, hold=.03, tau=0.068, len=0.41, sw=0.63, hp=60, lp=4600, eq=[(240, 6, 1), (950, 5, 1.4), (2400, -5, 1)], snap=-5, mech=[('C_13', 0, .046, 0.22), ('D_9', 0, .078, 0.17), ('C_0', 0, .11, 0.12)], lufs=-12.9, tail=(1.1, .3, -7, 'mid', None), eqt=[(260, 5, .8), (2800, -8, 0)], room=(.7, 2800, .03)),
 # Precisão: estalo, vão e trovão, com eco de vale.
 dmr=dict(rec='U', lv=-17.6, cr=11, mid='U_19', k=1.0, hold=.016, tau=0.083, len=0.54, sw=0.48, hp=65, lp=16000, eq=[(1350, 6, 1.1), (220, 4, 1), (3400, -5, 1), (7000, 3, 0)], snap=5, split=.018, mech=[('U_6', 0, .09, 0.10)], lufs=-12.6, tail=(2.0, .5, -7, 'mid', (.29, .6)), eqt=[(1300, 5, 1), (200, -4, 0)], room=(.85, 7000, .035)),
 precision=dict(rec='E', lv=-17, cr=9.5, mid='E_18', k=1.0, hold=.03, tau=0.120, len=0.74, sw=0.58, hp=50, lp=9000, eq=[(520, 7, 1.2), (3300, 3, 1.2), (150, -3, 1)], snap=3, split=.021, mech=[('C_13', 0, .12, 0.06)], lufs=-12.1, tail=(2.4, .65, -6, 'far', (.37, .5)), eqt=[(470, 6, 1), (1500, -4, 1), (3000, -3, 0)], room=(1.0, 5200, .04)),
 marksman=dict(rec='W', lv=-16.4, cr=8, mid='W_24', k=.95, hold=.045, tau=0.144, len=0.94, sw=0.63, hp=36, lp=17000, eq=[(110, 6, .9), (4300, 7, .9), (750, -7, .8)], snap=6, split=.03, mech=[], oct=(.3, 110, .16), lufs=-11.2, tail=(3.0, .95, -5, 'far', (.48, .75)), eqt=[(140, 4, .8), (2600, 4, .9), (700, -3, 1)], room=(1.3, 7800, .05)),
 # Antimaterial: sopro longo do freio de boca, chão tremendo, trovão que rola.
 antimat=dict(rec='M', lv=-14.2, cr=5, mid='M_26', k=.66, hold=.13, tau=0.240, len=1.65, sw=0.80, hp=24, lp=9000, eq=[(62, 9, .8), (420, -4, .8), (1500, 4, .8)], snap=-2, mech=[], oct=(1.0, 90, .4), blast=(.5, .11, 700, 5200), lufs=-9.6, tail=(3.6, 1.3, -3, 'far', (.6, .5)), eqt=[(90, 7, .8), (2200, -6, 0)], room=(1.9, 2600, .06)),
 # Alavanca: estouro redondo de médios, eco de campo aberto.
 lever=dict(rec='I', lv=-17.9, cr=11, mid='I_17', k=.95, hold=.02, tau=0.075, len=0.51, sw=0.48, hp=130, lp=9000, eq=[(560, 5, 1), (2500, 6, 1.1), (190, -5, .9), (1200, -4, 1.2)], snap=3, mech=[], lufs=-12.4, tail=(2.2, .55, -6, 'mid', (.33, .55)), eqt=[(900, 6, 1), (220, -5, 1)], room=(.8, 6400, .036)),
 # Escopeta: massa larga de ruído grave, sem estalo.
 shotgun=dict(rec='O', lv=-16.5, cr=7.5, mid='O_17', k=.92, hold=.055, tau=0.112, len=0.68, sw=0.80, hp=45, lp=5200, eq=[(270, 6, .7), (1500, 5, .8), (95, 3, 1)], snap=-7, mech=[('O_5', 0, .15, 0.10)], blast=(.3, .05, 500, 3200), lufs=-11.9, tail=(1.6, .45, -6, 'mid', None), eqt=[(320, 5, .7), (3000, -5, 0)], room=(1.0, 3400, .03)),
 pump=dict(rec='K', lv=-15.8, cr=6.5, mid='K_17', k=.78, hold=.075, tau=0.156, len=0.94, sw=0.80, hp=34, lp=3000, eq=[(120, 9, .8), (430, 4, 1), (1400, -4, 1)], snap=-8, mech=[], oct=(.55, 120, .22), lufs=-11.3, tail=(2.4, .75, -5, 'mid', None), eqt=[(150, 7, .8), (1800, -8, 0)], room=(1.4, 2000, .045)),
 drum=dict(rec='H', lv=-17.4, cr=9, mid='H_16', k=1.06, hold=.03, tau=0.060, len=0.36, sw=0.68, hp=120, lp=8500, eq=[(430, 7, 1.2), (3000, 5, 1.1), (1200, -5, 1.2)], snap=-5, mech=[('H_5', 0, .07, 0.21), ('C_1', 0, .12, 0.15)], lufs=-12.9, tail=(.9, .24, -8, 'mid', None), eqt=[(950, 6, 1), (260, -5, 1), (3200, 3, 1)], room=(.6, 6000, .02)),
 # Giratórias: tiros curtos que viram um rasgo contínuo; a leve zumbe, a pesada martela.
 rotary=dict(rec='A', lv=-20.4, cr=13, mid='A_34', k=1.0, hold=.008, tau=0.018, len=0.11, sw=0.48, hp=110, lp=7000, eq=[(270, 7, 1), (3000, 6, 1.1), (1000, -8, .8)], snap=-6, mech=[('C_13', 0, .012, 0.25)], lufs=-15.2, tail=(.55, .15, -8, 'mid', None), eqt=[(2200, 6, 1.2), (850, -5, .9)], room=(.32, 5200, .009)),
 minigun=dict(rec='N', lv=-19, cr=10, mid='N_26', k=.84, hold=.016, tau=0.033, len=0.19, sw=0.73, hp=48, lp=3400, eq=[(105, 8, .9), (520, -5, .9), (2300, 5, 1.3)], snap=-8, mech=[('U_6', 0, .02, 0.19)], oct=(.5, 110, .05), lufs=-13.6, tail=(.8, .24, -7, 'mid', None), eqt=[(120, 7, .9), (2000, -6, 0)], room=(.5, 1800, .02)),
)


def cut(x, span=3.2):
    """Disparos de um arquivo, alinhados no estalo; para no disparo seguinte."""
    o = []; on = [t for t in onsets(x, .2, .6)]
    for i, t in enumerate(on):
        s = x[max(0, n(t - .02)):n(min(t + span, on[i + 1] - .03 if i + 1 < len(on) else 1e9))]
        if len(s) > n(.7): o.append(first(s, .08, .0008))
    return o


def smooth(x, N=8192):
    p = np.abs(np.fft.rfft(np.pad(x, (0, max(0, N - len(x))))[:N])) ** 2; f = np.fft.rfftfreq(N, 1 / SR); e = np.geomspace(50, 18000, 22)
    return np.sqrt(e[1:] * e[:-1]), np.array([10 * np.log10(p[(f >= a) & (f < b)].mean() + 1e-12) for a, b in zip(e, e[1:])])


def match(x, ref, amt=.6, lim=7):
    """Aproxima a cor de uma tomada da cor de outra da mesma arma: microfones e níveis de gravação diferentes."""
    f, a = smooth(x); _, b = smooth(ref); g = b - a; g = np.clip((g - g.mean()) * amt, -lim, lim)
    h = np.fft.rfftfreq(4096, 1 / SR); H = db(np.interp(np.log(np.maximum(h, 20)), np.log(f), g)); c = np.fft.irfft(np.log(H)); w = np.zeros(4096); w[0] = 1; w[1:2048] = 2; w[2048] = 1
    return signal.fftconvolve(x, np.fft.irfft(np.exp(np.fft.rfft(c * w)))[:2048])[:len(x)]  # fase mínima: não borra o ataque


@memo
def near(rec, count=4):
    """count tomadas reais: primeiro disparos diferentes, depois o outro microfone."""
    P = cut(load('fire/' + PREP[rec], 2)); M = [] if rec == 'L' else cut(load(f'fire2/{rec}_near', 2)); ref = peak(P[0][:, 0]); o = []
    pool = [(P[0], 0, 0)] + [(m, i % 2, 1) for i, m in enumerate(M)] + [(p, 1, 0) for p in P[1:]] + [(P[0], 1, 0)] + [(m, 1 - i % 2, 1) for i, m in enumerate(M)] + [(p, 0, 0) for p in P[1:]]
    for s, c, other in pool[:count]:
        s = peak(s[:, c]); o.append(peak(match(s, ref, .75 if other else .5)))
    return o


PREP = {a[0]: a + 'P' for a in 'A_42 B_24 C_28 D_32 E_25 F_47 G_31 H_21 I_22 K_22 L_23 M_21 N_30 O_21 P_30 T_27 U_14 V_27 W_29 X_39'.split()}


def swell(x, c, floor=-46):
    """Compressão que traz o corpo real para perto do estalo. Só age acima do ruído da gravação."""
    e = uniform_filter1d(np.abs(x), n(.006)) + 1e-9; e = np.maximum.accumulate(e[::-1])[::-1]; r = e / e.max()
    return x * np.maximum(r, db(floor)) ** -c


def press(x, cr):
    """Doma o pico até a relação pico/corpo da classe (dB, 100 ms): é o que dá peso sem somar som alheio à gravação."""
    m = n(.1); crest = lambda y: 20 * np.log10(np.abs(y).max() / np.sqrt((y[:m] ** 2).sum() / m)); x = limit(peak(x), db(-min(9, max(0, crest(x) - cr) * .7)), .03, .0004)
    lo, hi = .05, 24.0
    if crest(x) <= cr: return peak(x)
    for _ in range(9):
        k = (lo * hi) ** .5
        if crest(drive(x, k)) > cr: lo = k
        else: hi = k
    return peak(drive(x, hi))


def air(x, g, sec, seed):
    """Ar em volta do tiro: o próprio estouro espalhado, com o brilho e a duração da classe."""
    sec = max(sec, .2); y = verb(hp(x[:n(.06)], g['hp']), sec, int(g['rec'].encode()[0]) * 7 + seed, min(g['lp'], 9000), g['room'][1] * .3, .001, 5, .012).mean(1); return np.pad(peak(y), (0, n(3)))


def close(w, g, i, x):
    k = g['k'] * (1 + (i - 1.5) * .004); x = peak(hp(pitch(x, k), 28)); L = n(g['len'] * 1.7); x = np.pad(x, (0, max(0, L - len(x))))[:L]
    t = np.arange(L) / SR; body = swell(x, g['sw']) * np.where(t < g['hold'], 1, np.exp(-(t - g['hold']) / g['tau']))
    # o eco do campo de gravação, perto de 0,2 s, é igual em todas as armas: fica de fora, e o ar da classe liga o estouro à cauda
    body *= np.clip((.14 - t) / .03, 0, 1); body = body + air(x, g, g['tau'] * 9, i)[:L] * np.abs(body).max() * db(-20)
    edge = np.exp(-np.maximum(0, t - .0012) / .0011); y = body * (1 + (db(g['snap']) - 1) * edge)
    if 'split' in g:  # o estalo da bala chega antes do estouro da boca
        hi = hp(body, 1800, 2) * np.exp(-np.maximum(0, t - .003) / .004); y = mix((hi, 0, db(g['snap'])), (lp(body, 6000, 1), g['split'], 1))[:L]
    y = peak(eq(lp(hp(y, g['hp'], 2), g['lp'], 2), *g['eq'])); parts = [(y, 0, 1)]
    if 'oct' in g:
        a, c, d = g['oct']; o = lp(peak(swell(pitch(x, .5)[:L], .5)), c, 3); parts.append((peak(o * np.minimum(1, t[:len(o)] / .002) * np.exp(-t[:len(o)] / d)), 0, a))
    if 'blast' in g:  # sopro dos gases, tirado do próprio corpo gravado
        a, d, lo, hi = g['blast']; q = near(g['rec'])[(i + 1) % 4]; q = pitch(q, g['k'] * .8)[:L]; q = swell(bp(q, lo, hi, 1), .95, -60)
        parts.append((peak(q * np.minimum(1, np.arange(len(q)) / n(.012)) * np.exp(-np.arange(len(q)) / SR / d)), .004, a))
    for f, j, at, a in g['mech']:
        v = takes('fire/' + f); m = peak(v[(j + i) % len(v)] if len(v) > 1 else v[0])[:n(.12)]; parts.append((fade(hp(m, 300), .0008, .03), at + .003 * ((i * 7) % 3 - 1), a))
    return fade(press(peak(mix(*parts)), g['cr']), .0002, min(.06, g['len'] * .45))


def outside(w, g, i):
    dur, tau, _, src, echo = g['tail']; m = cut(load('fire/' + g['mid'] + 'P', 2)); m = m[i % len(m)]; m = peak(hp(pitch(m, g['k'] ** .7), 40)); m = m if i % 2 == 0 else m[:, ::-1]
    if src == 'far':
        f = cut(load(f"fire2/{g['rec']}_far", 2)); f = peak(hp(pitch(f[i % len(f)], g['k'] ** .7), 40)); m = mix((m, 0, .55), (f, .06, .8))
    m = swell_st(m, .35); L = min(len(m), n(dur)); t = np.arange(L) / SR
    y = shape(np.clip((t - .002) / .026, 0, 1) * np.exp(-t / tau), m[:L])
    y = peak(y); y = y + (np.stack([air(near(g['rec'])[(i + 1) % 4], g, dur * .8, 40 + 9 * c + i)[:len(y)] for c in (0, 1)], 1) * np.minimum(1, t / .012)[:, None]) * .2
    if echo: y = mix((y, 0, 1), (lp(shape(np.clip(t / .004, 0, 1) * np.exp(-t / .16), m[:L]), 3200, 1), echo[0] * (1 + .06 * i), echo[1]))[:n(dur)]
    y = eq(y, *g['eqt'])
    if g['cr'] <= 10:  # arma pesada: o grave da própria gravação continua por baixo da cauda
        r = near(g['rec'])[i]; o = np.pad(pitch(peak(r), .55), (0, n(dur)))[:len(y)]; o = peak(lp(swell(o, .7, -60), 170, 3) * np.minimum(1, np.arange(len(o)) / n(.01)) * np.exp(-np.arange(len(o)) / SR / (tau * .45))); y = peak(y) + .5 * o[:, None]
    return fade(y, .002, min(.4, dur * .3))


def swell_st(x, c):
    e = uniform_filter1d(np.abs(x).max(1), n(.02)) + 1e-9; e = np.maximum.accumulate(e[::-1])[::-1]; s = uniform_filter1d(np.abs(x).max(1), n(.03)) + 1e-9; fill = np.minimum((e / s) ** .7, 5)  # enche o vão entre o estalo e o primeiro eco
    return peak(x * (np.maximum(e / e.max(), db(-50)) ** -c * uniform_filter1d(fill, n(.01)))[:, None])


def inside(w, g, i, cl, seed):
    dur, bright, size = g['room']; r = verb(cl[(i + 1) % 4], dur * 1.25, seed + i, bright, bright * .28, .004 + size * .3, 6 + seed % 5, size)[:n(dur)]
    return fade(eq(hp(r, 70), *[(f, v * .5, q) for f, v, q in g['eqt']]), .002, dur * .3)


def distant(w, g, i):
    """Longe: tomadas reais de meia distância com a gravação de longe por cima; o ar come o agudo e o corpo dura o que dura na classe."""
    tau = g['tail'][1]; dur = .7 + tau * 2; mid = cut(load('fire/' + g['mid'] + 'P', 2)); far = cut(load(f"fire2/{g['rec']}_far", 2)); k = g['k'] ** .7 * (1 + .008 * (i - 1))
    ref = mid[0][:, 0]; m = mid[i % len(mid)][:, 0 if i < len(mid) else 1]; m = m if i == 0 else match(m, ref, .95, 14); fit = lambda x: np.pad(x, (0, max(0, n(dur) - len(x))))[:n(dur)]
    y = mix((fit(peak(pitch(swell(m, .2), k))), 0, 1), (fit(peak(pitch(swell(far[0][:, i % 2], .2), k))), .035, .45))[:n(dur)]; t = np.arange(len(y)) / SR
    y = hp(y, 38 + g['hp'] * .5) * np.exp(-t / (tau * .9 + .06)); e = [(f, v * .9, q) for f, v, q in g['eq'] + g['eqt'] if f < 2600 and q]
    return fade(lp(eq(y, *e), 700 + g['room'][1] * .28, 1), .001, dur * .35)


def build(emit):
    for wi, (w, g) in enumerate(G.items()):
        cl = [close(w, g, i, x) for i, x in enumerate(near(g['rec']))]
        emit(f'Weapons/shot_{w}_close', cl, g['lv'], 'gravação própria da arma, corpo e mecânica da classe')
        emit(f'Weapons/shot_{w}_tailout', [outside(w, g, i) for i in range(2)], g['lufs'] + g['tail'][2] - 1, 'cauda real gravada a meia distância e de longe')
        emit(f'Weapons/shot_{w}_tailin', [inside(w, g, i, cl, wi * 5 + 90) for i in range(2)], g['lufs'] - 5, 'cauda interna por convolução, sala por classe')
        emit(f'Weapons/shot_{w}_far', [distant(w, g, i) for i in range(3)], g['lufs'] - 5, 'gravação real de longe'); import dsp; dsp._cache.clear()
