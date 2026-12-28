"""Tiros das armas feitas só para a Unity, tirados dos tiros já prontos em Clips: as gravações de origem não ficam no repositório.
Uso: python -I build2.py --out deadlock/Assets/Deadlock/Audio/Clips guns3"""
import wave
import dsp
from dsp import *

CLIPS = os.path.join(ROOT, 'deadlock', 'Assets', 'Deadlock', 'Audio', 'Clips')
# de: arma de origem e tom; junto: segunda arma, tom e ganho; eq: cor; lp: corte do agudo; hp: do grave; len: duração do corpo (s); lv: sonoridade; cauda: a de dentro, a de fora e a de longe
G = dict(
 magnum=dict(de=('pistol', .8), junto=('revolver', 1.12, .55), eq=[(210, 5, .9), (1500, 3, 1.1), (4200, -3, 0)], hp=60, lp=12000, len=.5, lv=-18.6, cauda=(-19.2, -22.5, -19)),
 grease=dict(de=('smg', .78), junto=('lever', 1.05, .3), eq=[(260, 5, .9), (1100, 4, 1.2), (3600, -5, 0)], hp=80, lp=6500, len=.26, lv=-19.6, cauda=(-20, -24.5, -21)),
 sawnoff=dict(de=('shotgun', 1.12), junto=('revolver', .92, .5), eq=[(150, 4, .8), (900, 4, .9), (2600, 4, .9)], hp=45, lp=9000, len=.8, lv=-15.9, cauda=(-16.6, -18.5, -17.8)),
 support=dict(de=('carbine', .88), junto=('lmg', 1.04, .6), eq=[(190, 5, .9), (1300, 3, 1.3), (700, -3, 1)], hp=60, lp=11000, len=.4, lv=-18.2, cauda=(-18.2, -21, -18.6)),
)


def clips(gun, kind):
    o = []
    for f in sorted(glob.glob(os.path.join(CLIPS, f'Weapons/shot_{gun}_{kind}_[0-9][0-9].wav'))):
        with wave.open(f, 'rb') as w: x = np.frombuffer(w.readframes(w.getnframes()), '<i2').astype(float) / 32768; o.append(x.reshape(-1, w.getnchannels()) if w.getnchannels() > 1 else x)
    assert o, (gun, kind); dsp.USED.add(f'Clips/shot_{gun}_{kind}'); return o


def blend(g, kind, i, seconds=None):
    a, k = g['de']; b, kb, gain = g['junto']; xs, ys = clips(a, kind), clips(b, kind); x = pitch(peak(xs[i % len(xs)]), k * (1 + .012 * (i - 1))); y = pitch(peak(ys[(i + 1) % len(ys)]), kb)
    x, y = (mono(v) if x.ndim != y.ndim else v for v in (x, y)); m = max(len(x), len(y)); fit = lambda v: np.concatenate([v, np.zeros((m - len(v),) + v.shape[1:])])
    z = lp(hp(eq(fit(x) + fit(y) * gain, *g['eq']), g['hp']), g['lp']); z = z[:n(seconds)] if seconds else z; return fade(z, .0005, len(z) / SR * .3)


def hush(i):
    """Coral: o gás sai abafado dentro do cano e o que mais se ouve é o ferrolho."""
    x = peak(pitch(clips('smg', 'close')[i], .9)); t = np.arange(len(x)) / SR; body = lp(hp(x, 110), 900) * np.exp(-t / .045); hiss = bp(noise(.16, 40 + i), 1800, 5200); ti = tt(.16); hiss *= np.exp(-ti / .022) * (1 - np.exp(-ti / .002))
    with_ = clips_mech(); m = pitch(peak(with_[i % len(with_)]), 1.08); return fade(mix((peak(body), 0, 1), (peak(hiss), .001, .3), (hp(m, 700), .018, .38))[:n(.3)], .0005, .08)


def clips_mech():
    o = []
    for f in sorted(glob.glob(os.path.join(CLIPS, 'Weapons/mech_bolt_[0-9][0-9].wav'))):
        with wave.open(f, 'rb') as w: x = np.frombuffer(w.readframes(w.getnframes()), '<i2').astype(float) / 32768; o.append(mono(x.reshape(-1, w.getnchannels())))
    dsp.USED.add('Clips/mech_bolt'); return o


def build(emit):
    note = 'mistura de tiros prontos do projeto, com outro tom e outra cor'
    for w, g in G.items():
        emit(f'Weapons/shot_{w}_close', [blend(g, 'close', i, g['len']) for i in range(4)], g['lv'], note)
        for (kind, many), lv in zip((('tailin', 2), ('tailout', 2), ('far', 3)), g['cauda']): emit(f'Weapons/shot_{w}_{kind}', [blend(g, kind, i) for i in range(many)], lv, note)
    emit('Weapons/shot_silent_close', [hush(i) for i in range(4)], -27, 'tiro da submetralhadora abafado, com o ferrolho por cima')
