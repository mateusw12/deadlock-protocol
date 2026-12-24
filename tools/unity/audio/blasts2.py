"""Explosões: granada (estouro seco e estilhaço), bomba (grave longo que desaba), luz (estalo agudo) e as versões de longe. Gravações reais em tudo."""
from dsp import *
from steps2 import env, press, grains

lav = lambda s: [first(peak(load('lav/' + x)), .08, .0008) for x in s.split()]


def red(code, t0=0, dur=4, hz=28):
    x = first(peak(hp(mono(load('red/' + code, 1, t0, dur)), hz)), .15, .002); return denoise(x, 12, .1)


def wide(x, seed): return x[:, None] * .75 + widen(x, seed) * .45


def build(emit):
    crisp = lav('bang_05 bang_06 bang_01 bang_09'); body = [red('R30-06', 3.1, 5), red('R30-06', 9.7, 5), red('R28-38', 2.1, 2.7), red('R28-38', 8.7, 3.4)]
    stone = lav('bfh1_rock_falling_01 bfh1_rock_falling_02 bfh1_rock_falling_03 bfh1_rock_falling_05 bfh1_rock_breaking_02 sfx100v2_stones_02 sfx100v2_stones_03'); scrap = lav('bfh1_metal_falling_01 bfh1_metal_falling_02 bfh1_metal_falling_03 bfh1_metal_falling_04 metal_falling_02')
    near = []
    for i in range(4):  # granada: tudo no primeiro décimo, sobra curta, estilhaço agudo
        c = eq(press(pitch(crisp[i], .9), .3), (2600, 5, .8)); b = eq(press(body[i], .25), (95, 5, .8), (650, 3, 1)); L = 2.4
        x = mix((env(c, .05, .12), 0, .85), (env(b[:n(L)], .12, .42), 0, 1), (hp(grains(stone, 1.6, 40, i + 5, .38, (.03, .1), .05), 900), .12, .16))[:n(L)]
        near.append(fade(wide(drive(x, 1.9), i + 3), .0002, .6))
    emit('World/blast_near', near, -9, 'estouro, corpo e pedra gravados')
    emit('World/blast_far', [fade(mix((env(lp(body[i], 420 + 60 * i, 2), .5, .8, .02), 0, 1), (peak(verb(lp(body[(i + 1) % 4][:n(.6)], 900), 3.0, i + 60, 900, 260, .12, 7, .4)).mean(1), .1, .6))[:n(3.6)], .012, 1.0) for i in range(3)], -16, 'gravação distante')
    emit('World/blast_debris', [fade(mix((grains(stone, 1.9, 34, i + 20, .5, (.05, .16), .08), 0, 1), (grains(scrap, 1.9, 7, i + 30, .6, (.1, .3), .1), .12, .45)), .001, .3) for i in range(3)], -22, 'pedra e metal gravados')
    big = [(red('R09-52', .3, 7, 22), red('R09-48', 3.6, 4)), (red('R29-33', 0, 7, 22), red('R30-01', 4.9, 5))]; boom = lav('cannon_04 cannon_01'); xs = []
    for i, (a, d) in enumerate(big):  # bomba: uma oitava abaixo, sobe por meio segundo, desmorona
        a = press(a, .3); o = pitch(a, .5)[:n(6)]
        x = mix((env(lp(pitch(boom[i], .62), 2600, 1), .1, .3), 0, .8), (env(eq(a, (55, 7, .8), (2500, -5, 0)), 1.2, 1.6), .02, 1), (env(lp(o, 95, 3), .8, 1.5), 0, .9), (env(lp(d, 2500), .8, 1.0, .3), .55, .4), (lp(pitch(grains(stone, 3, 60, i + 70, .9, (.08, .2), .05), .6), 1800), .7, .22))
        xs.append(fade(wide(drive(x, 2.4), i + 40)[:n(6.5)], .0002, 1.8))
    emit('World/bomb_blast', xs, -8, 'gravações de grande explosão e desabamento')
    fl = lav('bang_07 bang_04'); w = lav('fw_02 fw_01'); flash = [drive(mix((env(eq(hp(x, 260), (3600, 7, .8)), .03, .06), 0, 1), (env(hp(w[i], 1500), .04, .16), .004, .35)), 2.6)[:n(1.1)] for i, x in enumerate(fl)]
    emit('Grenades/flash', [fade(x, .0002, .25) for x in flash], -9, 'estouro seco gravado')
    emit('Grenades/flash_far', [fade(mix((env(bp(peak(x), 260, 1500), .04, .12), 0, .9), (peak(verb(bp(x[:n(.15)], 300, 1900), 1.4, i + 90, 2100, 700, .09, 6, .3)).mean(1), .05, .5)), .004, .4) for i, x in enumerate(flash)], -18, 'versão distante')
