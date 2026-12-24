"""Impactos de bala: um material, uma família de gravações reais e um desenho no tempo próprio. Sem estalo comum a todos."""
from dsp import *
from steps2 import env, press, grains

lav = lambda s: [first(peak(load('lav/' + x)), .06, .0008) for x in s.split()]
ken = lambda s, c=5: [first(peak(load(f'kenney/{s}_{i:03d}')), .06, .0008) for i in range(c)]


def low(x, k, hz): return peak(lp(pitch(x, k), hz))


def build(emit):
    def go(name, xs, lufs, note): emit('Impacts/' + name, [fade(peak(x), .0002, min(.1, len(x) / SR * .3)) for x in xs], lufs, note)
    # Concreto: estalo seco de pedra, lasca e pó caindo.
    a = lav('bfh1_rock_hit_01 bfh1_rock_breaking_02 bfh1_rock_breaking_03 bfh1_rock_falling_04 bfh1_rock_falling_08 sfx100v2_stones_01'); p = lav('bfh1_rock_falling_05 bfh1_rock_falling_06 bfh1_rock_falling_09 sfx100v2_stones_02 sfx100v2_stones_03')
    go('imp_concrete', [mix((env(eq(hp(x, 700), (4600, 6, .8), (1300, -5, .9)), .012, .022), 0, 1), (env(low(x, .45, 330), .02, .03)[:n(.14)], 0, .75), (hp(grains(p, .5, 26, i + 10, .11, (.015, .05), .05), 1200), .03, .32)) for i, x in enumerate(a)], -20, 'pedra gravada')
    # Metal: batida que canta por meio segundo.
    b = lav('metal_hit_01 metal_hit_04 metal_hit_05 bfh1_metal_hit_06 bfh1_metal_hit_03 bfh1_metal_hit_04'); r = ken('impactPlate_light') + ken('impactPlate_medium', 1)
    go('imp_metal', [env(mix((env(eq(hp(lp(x, 6500, 1), 500), (1700, 5, 1)), .02, .05), 0, .55), (eq(pitch(press(r[i], .4), (1.75, 1.6, 1.9, 1.5, 1.8, 1.65)[i]), (1500, 6, 1), (250, -8, 0))[:n(.65)], .001, 1)), .15, .2) for i, x in enumerate(b)], -20.5, 'chapa gravada')
    # Madeira: pancada oca e curta com farpa.
    w = lav('wood_hit_04 wood_hit_05 wood_hit_07 wood_hit_01 wood_hit_03'); s = lav('bfh1_wood_breaking_04 bfh1_wood_breaking_02 bfh1_wood_breaking_03 wood_breaking_01 bfh1_wood_breaking_01')
    go('imp_wood', [mix((env(eq(lp(x, 3200, 1), (520, 6, 1), (110, -4, 0)), .025, .035), 0, 1), (env(bp(s[i], 900, 4500), .02, .03)[:n(.16)], .004, .28)) for i, x in enumerate(w)], -20.5, 'madeira gravada')
    # Terra: baque fofo e torrões; quase nada acima de 2 kHz.
    d = lav('mud_18 mud_19 mud_05 mud_08 mud_13'); c = lav('mud_03 mud_04 mud_20 mud_12 mud_25')
    go('imp_dirt', [mix((env(eq(lp(x, 750, 1), (110, 6, .9)), .05, .07, .003), 0, 1), (peak(bp(grains(c, .5, 14, i + 40, .12, (.03, .09), .1), 250, 2000)), .02, .4)) for i, x in enumerate(d)], -21.5, 'barro gravado')
    # Vidro: trinca aguda e cacos por mais de meio segundo.
    g = lav('bfh1_glass_hit_01 bfh1_glass_breaking_01 bfh1_glass_breaking_04 bfh1_glass_breaking_06 bfh1_glass_breaking_03'); f = lav('bfh1_glass_falling_01 bfh1_glass_falling_02 bfh1_glass_falling_03 bfh1_glass_falling_04')
    go('imp_glass', [mix((hp(press(x, .12), 1500), 0, 1), (hp(pitch(press(f[i % 4], .25), 1 + .06 * i), 2500), .09, .6)) for i, x in enumerate(g)], -21, 'vidro gravado')
    # Neve: sopro abafado, sem estalo, com o rangido do gelo.
    sn = ken('footstep_snow'); sh = ken('impactSoft_medium')
    go('imp_snow', [mix((env(lp(sh[i], 420, 1), .02, .035, .004), 0, .8), (env(eq(hp(press(x, .3), 900), (4200, 5, .8)), .09, .09, .01)[:n(.4)], .004, .7)) for i, x in enumerate(sn)], -23, 'neve gravada')
    # Corpo: baque úmido e curto. Colete: estalo de placa sob tecido.
    pm, ph = ken('impactPunch_medium'), ken('impactPunch_heavy'); m = lav('mud_11 mud_08 mud_25 mud_10 mud_13'); cl = [load(f'kenney/cloth{i}') for i in (1, 2, 3, 4)]
    go('imp_body', [mix((env(lp(pm[i], 900, 1), .02, .04), 0, 1), (env(bp(m[i], 350, 2600), .025, .035, .004)[:n(.2)], .006, .6)) for i in range(5)], -20, 'soco e barro gravados')
    pl = lav('bfh1_hit_03 bfh1_hit_04 bfh1_hit_01 bfh1_hit_12 bfh1_misc_02')
    go('imp_vest', [mix((env(eq(hp(pl[i], 500), (1900, 6, 1)), .008, .018), 0, 1), (env(eq(ph[i], (240, 4, 1)), .015, .03), .001, .6), (peak(hp(cl[i % 4], 1500))[:n(.2)], .015, .22)) for i in range(5)], -19.5, 'placa, soco e tecido gravados')
    # Capacete: sino pequeno e agudo. Escudo: chapa grossa e grave.
    bl = ken('impactBell_heavy'); go('imp_helmet', [env(mix((hp(pitch(press(bl[i], .25), 4.2 + .25 * i), 900), 0, .9), (hp(b[i], 1500)[:n(.05)], 0, .5)), .1, .1) for i in range(4)], -18.5, 'sino e metal gravados')
    pp = ken('impactPlate_heavy'); go('imp_shield', [env(mix((eq(press(pp[i], .25), (330, 6, 1), (4000, -5, 0)), 0, 1), (env(lp(b[i], 2500), .01, .02), 0, .45)), .2, .16) for i in range(4)], -18, 'chapa grossa gravada')
