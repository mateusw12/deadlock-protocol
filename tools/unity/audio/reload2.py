"""Recarga e mecânica: cada família usa uma arma só da Free Firearm Sound Library, com peso e tempo próprios."""
import json
from dsp import *

COUNT = {k: v['n'] for k, v in json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'manifest.json'), encoding='utf-8')).items()}
# cor de cada família: tom, limites e realces
C = {
 'pistol': dict(k=1.06, hp=420, lp=16000, eq=[(4300, 5, .9), (900, -4, 1)]), 'smg': dict(k=.98, hp=170, lp=6500, eq=[(1250, 6, 1.2), (3600, -4, 1)]),
 'rifle': dict(k=1.0, hp=260, lp=14000, eq=[(2500, 5, 1), (600, -3, 1)]), 'heavy': dict(k=.78, hp=70, lp=5200, eq=[(330, 7, .9), (2200, 2, 1), (1000, -4, 1)]),
 'sniper': dict(k=.94, hp=140, lp=17000, eq=[(6200, 5, .8), (480, 4, 1.1), (1700, -5, 1)]),
}
# partes: (arquivos, atraso, ganho); a variação alterna tomada e microfone
P = {
 'magout': dict(pistol=[('X_3', 0, 1)], smg=[('G_9', 0, 1), ('G_3', .1, .3)], rifle=[('D_16', 0, .35), ('D_3', .05, 1)], heavy=[('C_7', 0, .5), ('C_11', .06, 1), ('C_3', .3, .4)], sniper=[('W_5', 0, 1), ('W_4', .13, .4)]),
 'magin': dict(pistol=[('X_4', 0, 1), ('X_2', .1, .5)], smg=[('G_8', 0, 1)], rifle=[('D_4', 0, 1), ('D_16', .3, .35)], heavy=[('C_10', 0, 1), ('C_1', .17, .7)], sniper=[('W_4', 0, 1), ('W_5', .24, .5)]),
 'bolt': dict(pistol=[('X_16 X_11', 0, 1)], smg=[('G_10 G_2', 0, 1)], rifle=[('D_14', 0, 1), ('D_13', .19, .7)], heavy=[('C_14', 0, 1), ('C_1', .4, .6)], sniper=[('W_9', 0, .8), ('W_12', .31, 1), ('B_6', .53, .5)]),
}


def views(names):
    """Tomadas de uma ou mais faixas, vezes os dois microfones quando a faixa é estéreo."""
    o = []
    for f in names.split():
        v = takes('fire/' + f, ch=2); o += [t[:, 0] for t in v] + [t[:, 1] for t in v if np.abs(t[:, 0] - t[:, 1]).max() > .02 * np.abs(t).max()]
    return [peak(x) for x in o]


def tone_(x, c): return eq(lp(hp(pitch(x, c['k']), c['hp']), c['lp']), *c['eq'])


def build(emit):
    lv = {'magout': -25, 'magin': -23.5, 'bolt': -23}
    for part, fam in P.items():
        for m, layers in fam.items():
            c = C[m]; V = [(views(f), t, a) for f, t, a in layers]; xs = []
            for i in range(COUNT[f'Weapons/{part}_{m}']):
                x = mix(*[(tail(v[i % len(v)], -46), t * (1 + .06 * (i % 3 - 1)), a) for v, t, a in V]); y = tone_(x, c); y = pitch(y, 1 + .02 * (i % 3 - 1))
                if m == 'heavy': o = lp(pitch(x, .45), 260, 3)[:len(y)]; y = fade(mix((peak(y), 0, 1), (peak(o), 0, .45)), .0005, .09)
                xs.append(tail(peak(y), -46))
            emit(f'Weapons/{part}_{m}', xs, lv[part], 'uma arma por família')
    M = {'slide': ('X_16 X_11 X_16', dict(k=1.15, hp=1500, lp=17000, eq=[(6000, 6, .9)]), .055, -31), 'open': ('G_3', dict(k=.8, hp=110, lp=3400, eq=[(620, 6, 1.1)]), .1, -30),
         'bolt': ('D_13 D_9', dict(k=1.0, hp=600, lp=9000, eq=[(2700, 6, 1.1), (1100, -5, 1)]), .085, -31), 'heavy': ('C_1 C_13 U_6', dict(k=.74, hp=70, lp=5000, eq=[(270, 7, .9), (1500, 3, 1)]), .15, -29)}
    for m, (f, c, L, lufs) in M.items():
        v = views(f); emit(f'Weapons/mech_{m}', [fade(peak(tone_(first(v[i % len(v)], .1, .0008), c))[:n(L)], .0004, L * .5) for i in range(COUNT[f'Weapons/mech_{m}'])], lufs, 'ferrolho da própria família')
