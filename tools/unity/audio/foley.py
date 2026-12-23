"""Passos, roupa, impactos, cápsulas, vidro e portas."""
from dsp import *


def ken(name, n_=5): return [load(f'kenney/{name}_{i:03d}') for i in range(n_)]


def crunch(sec, seed, density, lo, hi, tau):
    """Grãos: cascalho, terra e caco sob a sola."""
    r = rng(seed); y = np.zeros(n(sec)); t = np.arange(n(.012)) / SR
    for _ in range(density):
        p = int(min(r.exponential(tau), sec * .9) * SR); f = r.uniform(lo, hi); g = np.exp(-t / r.uniform(.0008, .004)) * np.sin(2 * np.pi * f * t + r.uniform(0, 6)) * r.uniform(.2, 1)
        e = min(len(y), p + len(g)); y[p:e] += g[:e - p]
    return y


def shards(sec, seed, count, lo=2500, hi=9500, tau=.05, ring=.03):
    """Cacos de vidro: modos agudos curtos espalhados no tempo."""
    r = rng(seed); y = np.zeros(n(sec))
    for _ in range(count):
        p = int(min(r.exponential(tau), sec * .85) * SR); f = r.uniform(lo, hi); d = ring * r.uniform(.3, 1.5); g = modal(min(d * 6, sec), [f, f * r.uniform(1.4, 1.9), f * 2.7], [d, d * .6, d * .3], [1, .6, .3], int(r.integers(1e6)), .1, .3) * r.uniform(.15, 1) ** 2
        e = min(len(y), p + len(g)); y[p:e] += g[:e - p]
    return y


def bounce(sec, seed, make, first_=.0, gap=.16, k=.62, amp=.55, count=6):
    r = rng(seed); y = np.zeros(n(sec)); t = first_; a = 1.0
    for i in range(count):
        g = make(i, r); p = n(t)
        if p >= len(y): break
        e = min(len(y), p + len(g)); y[p:e] += g[:e - p] * a; t += gap * r.uniform(.8, 1.2); gap *= k; a *= amp * r.uniform(.8, 1.2)
    return y


def build(emit):
    # ---- Passos. Base gravada, com calcanhar e ponta, mais a assinatura do piso (2 a 5 kHz, que é o que se localiza).
    kc, kw, kg, ks = ken('footstep_concrete'), ken('footstep_wood'), ken('footstep_grass'), ken('footstep_snow')
    boots = [x for x in hits('red/R27-45', .26, .3, .2, clean=16, hpf=70)][:16]
    metal = [x for x in hits('red/R10-56', .3, .3, .2, clean=14, hpf=80)] + [x for x in hits('red/R11-41', .28, .3, .25, clean=14, hpf=80)][:10]
    wood = [x for x in hits('red/R10-21', .3, .3, .22, clean=14, hpf=60)] + [x for x in hits('red/R10-09', .3, .35, .25, clean=14, hpf=60)][:12]
    water = [x for x in hits('red/R10-31', .5, .3, .35, clean=12, hpf=120)][:10]; wrun = [x for x in hits('red/R10-46', .42, .45, .25, clean=12, hpf=120)][:10]
    dirt = [x for x in hits('red/R19-19', .4, .25, .4, clean=14, hpf=60)][:10]; clothes = [load(f'kenney/cloth{i}') for i in (1, 2, 3, 4)]
    heel = lambda s, hz=95, d=.03: modal(.2, [hz, hz * 1.9], [d, d * .6], [1, .4], s, .15, .0, .002)
    pk = peak
    def base(surf, i):
        s = i * 13 + 5
        if surf == 'concrete': return mix((pk(boots[i % len(boots)]), 0, 1), (pk(kc[i % 5]), .002, .45), (crunch(.14, s, 14, 2200, 6500, .03), .01, .10))
        if surf == 'metal': return mix((pk(metal[i % len(metal)]), 0, .9), (modal(.34, [312, 547, 903, 1490, 2380], [.07, .06, .045, .03, .02], [.5, .45, .4, .3, .22], s, .07, .5), .002, .55), (pk(boots[(i + 3) % len(boots)]), 0, .4))
        if surf == 'wood': return mix((pk(wood[i % len(wood)]), 0, .8), (pk(kw[i % 5]), .001, .7), (modal(.2, [148, 262, 431], [.035, .025, .016], [1, .5, .3], s, .1), .001, .4))
        if surf == 'dirt': return mix((pk(dirt[i % len(dirt)]), 0, .55), (pk(kg[i % 5]), .002, .8), (crunch(.24, s, 60, 900, 4200, .05), .004, .3))
        if surf == 'glass': return mix((pk(boots[i % len(boots)]), 0, .55), (pk(shards(.36, s, 22, 2600, 8500, .06, .018)), .004, .75), (crunch(.22, s + 1, 50, 2500, 8000, .045), .004, .35))
        return mix((pk(water[i % len(water)]), 0, 1), (pk(kc[i % 5]), 0, .25))
    for surf in ('concrete', 'metal', 'wood', 'dirt', 'glass', 'water'):
        walk, run, crouch, land = [], [], [], []
        for i in range(8):
            b = pk(base(surf, i)); r = rng(i + 900); q = 1 + r.uniform(-.05, .05); dur = .5 if surf == 'water' else .34
            toe = pk(base(surf, i + 3))[:n(.16)]; w = mix((pitch(b, q), 0, 1), (pitch(lp(toe, 5200, 1), 1.12), .085 + r.uniform(0, .02), .34), (heel(i), 0, .22))
            walk.append(fade(w[:n(dur)], .0005, .08))
            rb = pk(wrun[i % len(wrun)]) if surf == 'water' and wrun else b
            u = mix((pitch(rb, q * .95), 0, 1), (pitch(lp(toe, 6500, 1), 1.05), .052 + r.uniform(0, .012), .45), (heel(i + 20, 82, .04), 0, .45), (pk(clothes[i % 4])[:n(.2)], .01, .12)); run.append(fade(drive(u[:n(dur)], 1.3), .0005, .08))
            if i < 6: crouch.append(fade(eq(lp(pitch(b, q * .97), 3400, 1), (120, -3, 0))[:n(.26)] * np.minimum(1, tt(.26)[:min(n(.26), len(pitch(b, q * .97)))] / .008), .004, .09))
            if i < 3: land.append(fade(drive(mix((pitch(b, .84), 0, 1), (pitch(pk(base(surf, i + 4)), .88), .028, .8), (heel(i + 40, 62, .07), 0, 1), (pk(clothes[i])[:n(.35)], .02, .25)), 1.5), .0005, .12))
        emit(f'Footsteps/step_{surf}_walk', walk, -27.5); emit(f'Footsteps/step_{surf}_run', run, -23.5); emit(f'Footsteps/step_{surf}_crouch', crouch, -33.5); emit(f'Footsteps/land_{surf}', land, -20)
    gear = [x for x in [denoise(load('red/R27-41', 1, t, .42), 14) for t in (.4, 1.6, 2.9, 4.3, 5.8, 7.4)]]
    emit('Footsteps/gear', [fade(mix((pk(clothes[i % 4]), 0, .6), (pk(hp(g, 700)), .01, .35)), .006, .1) for i, g in enumerate(gear)], -33)
    emit('Footsteps/cloth', [load(f'kenney/{c}') for c in ('cloth1', 'cloth2', 'cloth3', 'cloth4', 'clothBelt', 'clothBelt2')], -34)
    emit('Footsteps/jump', [mix((pk(clothes[i]), 0, .6), (pk(boots[i]), 0, .6), (heel(i + 60, 90, .05), 0, .4)) for i in range(3)], -25)

    # ---- Impactos
    deb = lambda s, sec=.45, d=45, lo=900, hi=5000, tau=.09: crunch(sec, s, d, lo, hi, tau)
    hit = lambda s, hz=2600: crack(.02, s, .0016, hz)
    kgx, kmn = ken('impactGeneric_light'), ken('impactMining')
    emit('Impacts/imp_concrete', [drive(mix((pk(kgx[i % 5]), 0, .7), (pk(kmn[i % 5]), 0, .5), (hit(i), 0, .8), (sweep(.12, 260, 110, .02, .6, .03), 0, 1), (pk(deb(i)), .012, .3)), 1.4) for i in range(6)], -20)
    kmm, kml, kph = ken('impactMetal_medium'), ken('impactMetal_light'), ken('impactPlate_heavy')
    emit('Impacts/imp_metal', [mix((pk((kmm + kml)[i]), 0, .7), (modal(.6, [640 * q, 1370 * q, 2290 * q, 3710 * q], [.14, .11, .07, .04], [.4, .5, .4, .25], i, .06, 1), 0, .7), (hit(i + 9, 3500), 0, .7)) for i, q in enumerate((1, 1.12, .9, 1.25, .82, 1.05))], -20.5)
    kwm, kpl = ken('impactWood_medium'), ken('impactPlank_medium')
    emit('Impacts/imp_wood', [mix((pk(kwm[i]), 0, .8), (pk(kpl[i]), .001, .5), (hit(i + 20, 1500), 0, .6), (pk(deb(i + 5, .3, 24, 700, 3000, .05)), .01, .22)) for i in range(5)], -20.5)
    ksh, ksm = ken('impactSoft_heavy'), ken('impactSoft_medium')
    emit('Impacts/imp_dirt', [mix((pk(ksh[i]), 0, .8), (hit(i + 30, 900), 0, .35), (pk(deb(i + 11, .55, 110, 500, 3200, .13)), .008, .45)) for i in range(5)], -21.5)
    kgl, kgm = ken('impactGlass_light'), ken('impactGlass_medium')
    emit('Impacts/imp_glass', [mix((pk(kgm[i]), 0, .7), (hit(i + 40, 4000), 0, .6), (pk(shards(.5, i + 3, 18, 3000, 9500, .07, .03)), .003, .5)) for i in range(5)], -21)
    kpm, kph2 = ken('impactPunch_medium'), ken('impactPunch_heavy')
    wet = lambda i: lp(sweptnoise(.12, i + 200, 2400, 500, .7), 3800) * np.exp(-tt(.12) / .03)
    emit('Impacts/imp_body', [mix((pk(kpm[i]), 0, .8), (pk(wet(i)), .002, .45), (sweep(.1, 180, 75, .02, .7, .035), 0, .7)) for i in range(5)], -20)
    emit('Impacts/imp_vest', [mix((pk(kph2[i]), 0, .8), (pk(ksm[i]), 0, .5), (modal(.12, [880, 1730, 2900], [.018, .012, .008], [.5, .4, .3], i, .1, .8), 0, .5)) for i in range(5)], -19.5)
    kbl, kpt = ken('impactBell_heavy'), ken('impactPlate_light')
    emit('Impacts/imp_helmet', [mix((pk(kpt[i]), 0, .7), (modal(.4, [1240 * (1 + .04 * i), 2510, 3980, 5300], [.09, .07, .045, .02], [.6, .6, .4, .25], i + 7, .04, 1), 0, .8), (pk(kph2[i]), 0, .5)) for i in range(4)], -18.5)
    emit('Impacts/imp_shield', [mix((pk(kph[i]), 0, .8), (modal(.7, [395, 830, 1420, 2260, 3600], [.2, .15, .1, .06, .03], [.6, .5, .4, .3, .2], i + 17, .05, 1), 0, .6), (hit(i + 60), 0, .7)) for i in range(4)], -18)
    emit('Impacts/blade_wall', [mix((modal(.45, [2350 * q, 3720 * q, 5480 * q, 7100 * q], [.1, .07, .045, .03], [.4, .35, .25, .15], i, .05, 1), 0, .7), (pk(kmn[i]), 0, .4)) for i, q in enumerate((1, 1.08, .93))], -23)
    emit('Impacts/blade_flesh', [mix((pk(load(f'kenney/knifeSlice{s}')), 0, .7), (pk(kpm[i]), .01, .5), (pk(wet(i + 9)), .01, .6)) for i, s in enumerate(('', '2', ''))], -21)
    rico = [x for x in takes('red/R18-10', .3, .14, 16, 350, 1, .95) if len(x) > n(.45)][:7]
    emit('Impacts/ricochet', [fade(eq(x, (3000, 2, 1)), .001, .25) for x in rico], -23)

    # ---- Cápsulas: latão por piso, cartucho plástico.
    def brass(hz, d, q=1.0): return lambda i, r: modal(d * 7, [hz * q * r.uniform(.97, 1.03), hz * 1.47 * q, hz * 2.09 * q, hz * 2.6 * q], [d, d * .7, d * .5, d * .3], [.5, .5, .35, .2], int(r.integers(1e6)), .03, .5)
    for surf, hz, d, k_, cnt in (('concrete', 4300, .045, .62, 7), ('metal', 3900, .07, .66, 8), ('wood', 3500, .02, .55, 5), ('dirt', 2600, .008, .3, 2)):
        under = {'concrete': None, 'metal': [520, 1130], 'wood': [420, 760], 'dirt': [180, 320]}[surf]
        def mk(i, r, hz=hz, d=d, under=under):
            y = brass(hz, d)(i, r); return y if under is None else mix((y, 0, 1), (modal(.12, under, [.03, .02], [.5, .3], int(r.integers(1e6)), .1), 0, .6))
        emit(f'Impacts/shell_{surf}', [fade(bounce(.75, i + hz, mk, 0, .15, k_, .6, cnt), .0004, .08) for i in range(4)], -31, 'síntese própria')
    emit('Impacts/shell_hull', [fade(bounce(.6, i + 77, lambda j, r: modal(.09, [980 * r.uniform(.9, 1.1), 1720, 2600], [.014, .01, .006], [.6, .4, .25], int(r.integers(1e6)), .06, .5), 0, .14, .6, .6, 5), .0004, .06) for i in range(4)], -30, 'síntese própria')

    # ---- Vidro, lâmpada, objetos
    gb = [t for a in ('R28-11', 'R28-12') for t in takes(f'red/{a}', .3, .12, 14, 250, 1, 2.0)]
    emit('World/glass_break', [fade(mix((pk(x)[:n(1.7)], 0, .8), (pk(shards(1.2, i + 90, 60, 2600, 9800, .2, .05)), .015, .45), (hit(i + 70, 2500), 0, .6), (pk(ken('impactGlass_heavy')[i]), 0, .5)), .0005, .3) for i, x in enumerate(gb[:4])], -16)
    emit('World/lamp_break', [mix((sweep(.08, 420, 120, .01, .8, .02), 0, .8), (hit(i + 80, 2000), 0, .8), (pk(shards(.7, i + 130, 26, 3500, 10500, .09, .035)), .004, .7), (pk(kgl[i]), 0, .4)) for i in range(3)], -19)
    emit('World/lamp_hit', [mix((pk(ken('impactTin_medium')[i]), 0, .7), (modal(.7, [720, 1610, 2840], [.2, .13, .07], [.5, .4, .2], i + 5, .06, .6), 0, .5)) for i in range(3)], -22)
    emit('World/drop_metal', [mix((pk(ken('impactMetal_heavy')[i]), 0, .8), (modal(.6, [188 * (1 + i * .07), 311, 467, 742, 1310], [.16, .13, .1, .07, .04], [.6, .5, .4, .3, .2], i, .06, .4), 0, .6), (sweep(.15, 120, 55, .03, .8, .05), 0, .6)) for i in range(4)], -19)
    emit('World/drop_wood', [mix((pk(ken('impactWood_heavy')[i]), 0, .9), (pk(kpl[i]), .03, .4), (sweep(.15, 130, 60, .03, .8, .05), 0, .6)) for i in range(4)], -20)
    sand = [x for x in takes('red/R28-56', .3, .12, 14, 40, 1, .9) if len(x) > n(.4)]
    emit('World/body_fall', [fade(mix((pk(x), 0, .8), (pk(clothes[i % 4]), .03, .3), (pk(hp(gear[i], 700)), .05, .25), (sweep(.2, 95, 45, .04, .8, .07), 0, .7)), .001, .15) for i, x in enumerate(sand[:4])], -21)

    # ---- Portas
    slam, latch = takes('red/R09-01', .3, .12, 14, 40), load('kenney/metalLatch'); squeak = takes('red/R18-51', .25, .12, 14, 200)
    big = lambda i: mix((modal(1.1, [92, 151, 233, 388, 610], [.28, .22, .16, .1, .06], [1, .7, .5, .35, .2], i, .06, .5), 0, .7), (pk(ken('impactMetal_heavy')[i]), 0, .5))
    hinge = [pk(x) for x in squeak if len(x) > n(.3)]
    emit('World/door_steel_open', [mix((pk(latch), 0, .6), (pk(ken('impactMetal_light')[i]), .03, .3), (pitch(hinge[i % len(hinge)], .8), .12, .28)) for i in range(2)], -23)
    emit('World/door_steel_close', [mix((pitch(hinge[(i + 1) % len(hinge)], .85)[:n(.35)], 0, .2), (pk(slam[len(slam) // 2]), .22, .4), (big(i), .24, .8), (pk(latch), .27, .4)) for i in range(2)], -20)
    emit('World/door_wood_open', [mix((pk(load(f'kenney/doorOpen_{i}')), 0, .9), (pk(load(f'kenney/creak{i}')), .15, .22)) for i in (1, 2)], -24)
    shut = takes('red/R09-10', .3, .1, 14, 50); emit('World/door_wood_close', [mix((pk(load(f'kenney/doorClose_{i}')), 0, .8), (pk(shut[-1]), 0, .5)) for i in (1, 2, 4)], -21)
    air = lambda s, i, a, b: sweptnoise(s, i, a, b, .9) * np.sin(np.pi * np.linspace(0, 1, n(s)) ** .6) ** 1.2
    servo = lambda s, a, b, i: hp(np.tanh(signal.sawtooth(2 * np.pi * np.cumsum(np.linspace(a, b, n(s))) / SR) * .5 + noise(s, i) * .4), 150) * np.minimum(1, np.minimum(tt(s) / .06, (s - tt(s)) / .08))
    emit('World/door_lab_open', [mix((air(.5, 3, 3200, 5200), 0, .6), (lp(servo(.7, 95, 150, 4), 1400), .05, .25), (pk(latch), .72, .25))], -24)
    emit('World/door_lab_close', [mix((lp(servo(.62, 150, 90, 6), 1400), 0, .25), (air(.32, 7, 4200, 2500), .5, .5), (pk(ken('impactPlate_medium')[1]), .62, .5))], -24)
    slats = lambda s, i, rate: bounce(s, i, lambda j, r: modal(.12, [430 * r.uniform(.8, 1.25), 1180, 2350], [.02, .014, .009], [.6, .5, .3], int(r.integers(1e6)), .12, .7) * r.uniform(.4, 1), 0, 1 / rate, 1, 1, int(s * rate))
    roll = lambda s, i: mix((np.tanh(slats(s, i, 19) * .7), 0, .5), (lp(servo(s, 52, 55, i + 1), 900), 0, .5), (bp(noise(s, i + 2), 300, 1800), 0, .35))
    emit('World/gate_loop', [loopify(roll(3.4, 11), .6)], -23, 'síntese própria', loop=True)
    emit('World/gate_start', [mix((big(3), 0, .8), (lp(servo(.7, 25, 54, 9), 900), .05, .5), (slats(.6, 12, 14), .15, .3))], -20)
    emit('World/gate_stop', [mix((big(4), .02, 1), (pk(ken('impactMetal_heavy')[2]), 0, .6), (pk(ken('impactMetal_medium')[3]), .13, .3))], -18.5)
