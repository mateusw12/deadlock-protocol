"""Tiros, recarga, mecânica e zunido de bala. Gravações da Free Firearm Sound Library (CC0) tratadas; nada de nome de arma real no resultado."""
from dsp import *


@memo
def shots(name, ch=2, span=3.2):
    """Disparos isolados de um arquivo preparado, alinhados no estalo, em estéreo."""
    x = load(name, ch); o = []
    for t in onsets(x, 0.2, 0.3):
        s = x[max(0, n(t - 0.02)):n(t + span)]
        if len(s) < n(1.0): continue
        nxt = [u for u in onsets(s, 0.12, 0.6) if u > 0.8]
        if nxt: s = s[:n(nxt[0] - 0.05)]
        o.append(first(s, 0.08, 0.001))
    return o


# near/mid: arquivos; k: tom; hold/tau: corpo; th: (Hz inicial, final, ganho) do soco; cr: estalo; eq; lufs; tin/tout: caudas; mech: camada mecânica
G = dict(
    pistol=dict(near='X_39', mid='X_31', k=1.0, hold=.05, tau=.055, th=(190, 62, .55), cr=.35, eq=[(3200, 2, 1)], lufs=-14.5, tin=.75, tout=1.3, mech='slide'),
    autopistol=dict(near='F_47', mid='F_41', k=1.1, hold=.035, tau=.04, th=(220, 80, .4), cr=.45, eq=[(4200, 3, 1), (180, -2, 0)], lufs=-15.5, tin=.6, tout=1.0, mech='slide'),
    revolver=dict(near='V_27', mid='V_22', k=.86, hold=.07, tau=.085, th=(150, 48, .85), cr=.4, eq=[(1400, 2, 1.2)], lufs=-12.5, tin=1.0, tout=1.8, mech=None, mixin='A_42'),
    smg=dict(near='G_31', mid='G_20', k=1.04, hold=.04, tau=.045, th=(170, 70, .45), cr=.25, eq=[(2400, 2, 1)], lufs=-15, tin=.6, tout=1.0, mech='open'),
    pdw=dict(near='P_30', mid='P_16', k=1.12, hold=.032, tau=.04, th=(200, 85, .3), cr=.6, eq=[(5200, 3, .9), (250, -2, 0)], lufs=-15.2, tin=.55, tout=.95, mech='bolt'),
    carbine=dict(near='D_32', mid='D_24', k=1.0, hold=.05, tau=.06, th=(165, 58, .6), cr=.6, eq=[(3000, 2, 1)], lufs=-13.2, tin=.8, tout=1.5, mech='bolt'),
    bullpup=dict(near='D_32', mid='T_17', k=1.09, hold=.042, tau=.05, th=(185, 72, .5), cr=.45, eq=[(900, 3, 1), (6000, -2, 0)], lufs=-13.8, tin=.7, tout=1.25, mech='bolt', mixin='G_31'),
    scout=dict(near='T_27', mid='T_17', k=1.05, hold=.05, tau=.06, th=(160, 60, .6), cr=.7, eq=[(3800, 3, 1)], lufs=-13.4, tin=.8, tout=1.5, mech='bolt'),
    battle=dict(near='C_28', mid='C_31', k=.95, hold=.065, tau=.075, th=(140, 46, .9), cr=.5, eq=[(700, 2, 1)], lufs=-12.4, tin=.95, tout=1.8, mech='heavy'),
    lmg=dict(near='C_28', mid='U_19', k=.88, hold=.06, tau=.06, th=(130, 50, .85), cr=.4, eq=[(420, 2, 1), (5000, 1, 0)], lufs=-12.8, tin=.85, tout=1.5, mech='heavy', mixin='U_14'),
    dmr=dict(near='U_14', mid='U_19', k=1.0, hold=.07, tau=.08, th=(150, 50, .8), cr=.7, eq=[(2600, 2, 1)], lufs=-12.4, tin=1.0, tout=2.0, mech='heavy'),
    precision=dict(near='E_25', mid='E_18', k=1.04, hold=.075, tau=.09, th=(145, 48, .8), cr=.65, eq=[(1800, 2, 1)], lufs=-12, tin=1.1, tout=2.2, mech='heavy'),
    marksman=dict(near='W_29', mid='W_24', k=.97, hold=.09, tau=.11, th=(130, 42, 1.0), cr=.8, eq=[(3400, 2, 1)], lufs=-11.4, tin=1.25, tout=2.5, mech=None),
    antimat=dict(near='M_21', mid='M_26', k=.8, hold=.13, tau=.16, th=(105, 32, 1.5), cr=1.0, eq=[(90, 3, 0), (2800, 2, 1)], lufs=-10.2, tin=1.5, tout=2.9, mech=None, mixin='B_24'),
    lever=dict(near='I_22', mid='I_17', k=.95, hold=.075, tau=.09, th=(140, 46, .85), cr=.45, eq=[(1100, 3, 1)], lufs=-12.2, tin=1.05, tout=2.0, mech=None, mixin='L_23'),
    shotgun=dict(near='O_21', mid='O_17', k=.96, hold=.09, tau=.095, th=(120, 42, 1.1), cr=.35, eq=[(500, 2, 1)], lufs=-11.8, tin=1.05, tout=1.9, mech='heavy'),
    pump=dict(near='K_22', mid='K_17', k=.9, hold=.1, tau=.11, th=(110, 38, 1.25), cr=.3, eq=[(300, 2, 1), (4000, 1, 0)], lufs=-11.4, tin=1.15, tout=2.1, mech=None, mixin='N_30'),
    drum=dict(near='H_21', mid='H_16', k=1.04, hold=.07, tau=.07, th=(135, 50, .95), cr=.3, eq=[(800, 2, 1), (5000, -2, 0)], lufs=-12.6, tin=.85, tout=1.5, mech='heavy'),
    rotary=dict(near='D_32', mid='D_24', k=.94, hold=.03, tau=.03, th=(150, 75, .7), cr=.35, eq=[(1600, 2, 1), (6000, -3, 0)], lufs=-15, tin=.55, tout=1.1, mech=None, mixin='P_30'),
    minigun=dict(near='B_24', mid='N_26', k=1.06, hold=.034, tau=.036, th=(125, 58, 1.0), cr=.35, eq=[(500, 2, 1), (6000, -2, 0)], lufs=-14, tin=.65, tout=1.2, mech=None, mixin='C_28'),
)


def views(name, count):
    """count tomadas diferentes: disparo e lado do microfone alternados."""
    s = shots('fire/' + name + 'P'); return [s[i % len(s)][:, (i // len(s) + i) % 2] for i in range(count)]


def build(emit):
    for wi, (w, g) in enumerate(G.items()):
        k = g['k']; f0, f1, amp = g['th']; near = views(g['near'], 4); extra = views(g['mixin'], 4) if 'mixin' in g else [None] * 4
        L = g['hold'] + g['tau'] * 6.5; close = []
        for i, x in enumerate(near):
            x = peak(hp(pitch(x, k * (1 + (i - 1.5) * .012)), 32))[:n(L)]
            if extra[i] is not None: x = mix((x, 0, 1), (peak(pitch(extra[i], k))[:len(x)], 0, .55))
            x = mix((x, 0, 1), (sweep(L, f0, f1, .022, amp, g['tau'] * 1.5), .0008, .6), (crack(.03, wi * 9 + i), 0, g['cr'] * .5))
            x = fade(drive(eq(decay(x, g['hold'], g['tau']), *g['eq']), 1.7), .0002, .03); close.append(x)
        emit(f'Weapons/shot_{w}_close', close, g['lufs'], 'camadas: corpo gravado, soco grave e estalo próprios')
        mid = shots('fire/' + g['mid'] + 'P'); out, inn = [], []
        for i in range(2):
            m = peak(hp(pitch(mid[i % len(mid)], k), 45)); m = m if i % 2 == 0 else m[:, ::-1]
            m = m[:n(g['tout'])]; t = np.arange(len(m)) / SR
            wet = verb(close[i], g['tout'], wi * 3 + i, 3200, 500, .05, 10, .16)[:len(m)]
            y = mix((shape(np.clip((t - .025) / .06, 0, 1), m), 0, 1), (peak(wet), 0, .3))
            out.append(fade(shape(np.exp(-t / (g['tout'] * .42)), y), .001, .25))
            r = verb(close[(i + 1) % 4], g['tin'], wi * 5 + i + 90, 7500, 1700, .006, 12, .022)[:n(g['tin'])]
            inn.append(fade(eq(hp(r, 90), (450, 3, .8)), .002, .15))
        emit(f'Weapons/shot_{w}_tailout', out, g['lufs'] - 6, 'cauda externa')
        emit(f'Weapons/shot_{w}_tailin', inn, g['lufs'] - 5, 'cauda interna por convolução')
        far = []
        for i in range(3):
            m = peak(mono(pitch(mid[i % len(mid)], k * (.95 + .03 * i))))[:n(1.6)]
            smear = np.exp(-tt(.05) / .014) * rng(wi * 7 + i).standard_normal(n(.05)); m = peak(signal.fftconvolve(m, smear)) * .6 + np.pad(m, (0, n(.05) - 1)) * .5
            m = mix((m, 0, 1), (mono(peak(verb(m, 1.7, wi + i * 11, 1500, 350, .09, 7, .3))), 0, .55))
            m = eq(lp(m, 1500 + 60 * wi % 500, 1), (150, 3, 0)); L2 = min(len(m), n(1.0 + g['tout'] * .45))
            far.append(fade(shape(np.exp(-np.arange(L2) / SR / (g['tout'] * .34)), m[:L2]), .001, .3))
        emit(f'Weapons/shot_{w}_far', far, g['lufs'] - 5, 'versão distante: abafada e espalhada')

    # Mecânica do próprio ciclo, só para quem atira.
    def seq(*p): return mix(*[(peak(x), t, a) for x, t, a in p])
    T = lambda nme, i=0: (lambda v: v[i % len(v)])(takes('fire/' + nme))
    emit('Weapons/mech_slide', [seq((T('X_8')[:n(.07)], 0, .5), (T('X_16'), .045, 1)), seq((T('A_8')[:n(.06)], 0, .5), (T('A_17'), .04, 1)), seq((T('X_18'), 0, .4), (T('X_11'), .042, 1))], -31)
    emit('Weapons/mech_open', [seq((T('G_3', i), 0, 1), (T('G_10', i)[:n(.09)], .04, .5)) for i in range(2)] + [seq((T('G_3'), 0, 1), (T('D_16'), .05, .5))], -30)
    emit('Weapons/mech_bolt', [seq((T('D_9')[:n(.05)], 0, .4), (T('D_13', i), .035, 1)) for i in range(2)] + [seq((T('D_16'), 0, .5), (T('C_13'), .035, 1))], -31)
    emit('Weapons/mech_heavy', [seq((T('C_0', i)[:n(.06)], 0, .5), (T('C_1', i), .05, 1)) for i in range(2)] + [seq((T('U_6'), 0, .5), (T('C_13'), .05, 1))], -29)

    # Recarga por família: o jogo muda o tom para cada arma.
    def many(names, ks=(1, .97, 1.03)):
        v = [t for a in names.split() for t in takes('fire/' + a)]; return [pitch(tail(v[i % len(v)], -50), ks[i % 3]) for i in range(max(3, len(v)))]
    R = {'pistol': ('X_3 A_5', 'X_2 X_4 A_4', 'X_16 A_17 X_11'), 'smg': ('G_9 C_11', 'G_8', 'G_10 G_2'), 'rifle': ('D_3 D_5', 'D_4 C_10', 'D_14 D_13'),
         'heavy': ('C_11 D_5', 'C_10 G_8', 'C_14 C_12'), 'sniper': ('W_5', 'W_4', 'W_9 W_12')}
    for c, (o, i, b) in R.items():
        emit(f'Weapons/magout_{c}', many(o), -25); emit(f'Weapons/magin_{c}', many(i), -23.5); emit(f'Weapons/bolt_{c}', many(b), -23)
    emit('Weapons/boltcycle', [tail(T('W_16')), seq((T('B_3'), 0, .8), (T('B_5'), .28, 1), (T('B_6'), .5, .8)), seq((T('W_9'), 0, .8), (T('W_12'), .3, 1), (T('B_6'), .52, .7))], -23)
    emit('Weapons/pumpcycle', [tail(T('O_6')), seq((T('O_4'), 0, 1), (T('O_5'), .24, 1)), seq((T('H_4', 1), 0, 1), (T('H_5'), .22, 1))], -21.5)
    emit('Weapons/levercycle', [tail(T('I_10')), seq((T('I_2'), 0, 1), (T('I_4'), .2, 1)), seq((pitch(T('I_2'), .96), 0, 1), (pitch(T('I_4'), .97), .22, 1))], -22)
    emit('Weapons/shellin', [tail(x) for x in takes('fire/H_3')] + [tail(T('U_11')), tail(T('X_26'))], -24)
    emit('Weapons/cylopen', [T('V_0'), pitch(T('V_0'), .95)], -25); emit('Weapons/cylclose', [T('V_12', 0), T('V_12', 1)], -23)
    emit('Weapons/cylload', [tail(x) for x in takes('fire/V_2')], -26); emit('Weapons/cyleject', [T('V_3'), pitch(T('V_3'), 1.05)], -24)
    emit('Weapons/dry', [T('X_18'), T('C_7'), T('W_13'), T('O_8'), T('I_8')], -27); emit('Weapons/hammer', [T('V_6'), T('V_8')], -28)
    emit('Weapons/selector', [T('C_3', 0), T('C_3', 1)], -29)
    cl = lambda j: load(f'kenney/cloth{j}'); hl = lambda j: load(f'kenney/handleSmallLeather{j}')
    emit('Weapons/draw', [seq((cl(1), 0, .7), (T('G_10')[:n(.2)], .16, .5)), seq((cl(2), 0, .7), (T('C_11'), .15, .5)), seq((cl(3), 0, .7), (T('D_9')[:n(.2)], .17, .5)), seq((cl(4), 0, .7), (T('X_3'), .14, .5))], -27)
    emit('Weapons/aim', [seq((hl(''), 0, .8), (T('C_3'), .05, .25)), seq((hl('2'), 0, .8), (T('C_3', 1), .06, .25)), seq((load('kenney/clothBelt')[:n(.25)], 0, .7))], -34)
    # Giro dos canos: motor próprio com o batido das seis bocas.
    def spin(sec, rate, seed):
        t = tt(sec); r = rate(t); ph = np.cumsum(r) / SR; saw = signal.sawtooth(2 * np.pi * ph * 11, .4) * .35 + np.sin(2 * np.pi * ph * 22) * .25
        ck = np.maximum(0, np.cos(2 * np.pi * ph * 6)) ** 24 * rng(seed).standard_normal(len(t)); return hp(lp(saw * .5 + bp(noise(sec, seed), 500, 3800) * .5 + bp(ck, 1200, 6000) * 1.2, 6500), 90) * (.25 + .75 * r / 20)
    emit('Weapons/spin_up', [fade(spin(.95, lambda t: 20 * np.clip(t / .75, 0, 1) ** 1.3 + .3, 1), .01, .05)], -24, 'síntese própria')
    emit('Weapons/spin_loop', [loopify(spin(2.4, lambda t: np.full(len(t), 20.0), 2), .4)], -25, 'síntese própria', loop=True)
    emit('Weapons/spin_down', [fade(spin(1.5, lambda t: 20 * (1 - np.clip(t / 1.5, 0, 1)) ** 1.6 + .2, 3), .02, .2)], -27, 'síntese própria')
    # Bala passando: estalo supersônico e zunido.
    emit('Weapons/by_crack', [fade(mix((crack(.12, i, .0018, 900), 0, 1), (mono(verb(crack(.02, i + 40), .16, i, 7000, 2500, .003, 5, .01)), 0, .5)), .0001, .05) for i in range(5)], -19, 'síntese própria')
    def whiz(i):
        s = .26 + .03 * i; e = np.sin(np.pi * np.linspace(0, 1, n(s)) ** .8) ** 2.2; r = rng(i + 70)
        tone_ = np.sin(2 * np.pi * np.cumsum(np.linspace(3600 - 260 * i, 1500, n(s))) / SR) * .12; return fade((sweptnoise(s, i + 60, 5200 - 300 * i, 1300 + 90 * i, .38) + tone_) * e, .004, .05)
    emit('Weapons/by_whiz', [whiz(i) for i in range(6)], -23, 'síntese própria')
    # Facas.
    sw = lambda s, i, a, b: fade(sweptnoise(s, i, a, b, .55, lambda k: np.sin(np.pi * k)) * np.sin(np.pi * np.linspace(0, 1, n(s))) ** 2, .003, .03)
    emit('Weapons/knife_slash', [sw(.2 + .01 * i, i + 20, 900, 3600 + 200 * i) for i in range(4)], -26, 'síntese própria')
    emit('Weapons/knife_stab', [sw(.27, i + 30, 500, 2100 + 150 * i) for i in range(3)], -26, 'síntese própria')
    emit('Weapons/knife_draw', [load(f'kenney/drawKnife{i}') for i in (1, 2, 3)], -27)
