"""How each weapon is held, as starting points and targets for poses.py. cm, game axes; left hands are written mirrored in X (as if they were right hands)."""
import numpy as np

ORDER = ['pistol', 'revolver', 'smg', 'carbine', 'shotgun', 'marksman', 'bullpup', 'drum', 'dmr', 'lmg', 'autopistol', 'pdw', 'battle', 'scout', 'lever', 'rotary', 'minigun', 'pump', 'antimat', 'precision', 'knife', 'karambit', 'magnum', 'grease', 'sawnoff', 'support', 'silent', 'machete']
GRENADES = ['frag', 'smoke', 'flash']
EXTRA = ['shield']
KNIVES = ('knife', 'karambit', 'machete')
SIDE = ('pistol', 'revolver', 'autopistol', 'magnum', 'sawnoff')
GRIP = dict(mid=1.2, base=.8, web=.9, heel=.5, middle1=.6, middle2=1., middle3=1.2, ring1=.6, ring2=1., ring3=1.2, pinky1=.5, pinky2=.9, pinky3=1.1)


def trigger_face(V, I, y, x=0., zr=(-6.6, -3)):
    """Front face of the trigger on the centre line: first surface met from the front inside the guard, by casting a ray along z."""
    a, b, c = V[I[:, 0]], V[I[:, 1]], V[I[:, 2]]; p = np.array((x + 1e-3, y))
    e = lambda u, v: (v[:, 0] - u[:, 0]) * (p[1] - u[:, 1]) - (v[:, 1] - u[:, 1]) * (p[0] - u[:, 0])
    w0, w1, w2 = e(b, c), e(c, a), e(a, b); s = w0 + w1 + w2
    k = ((w0 >= 0) & (w1 >= 0) & (w2 >= 0) | (w0 <= 0) & (w1 <= 0) & (w2 <= 0)) & (np.abs(s) > 1e-9)
    z = (w0[k] * a[k, 2] + w1[k] * b[k, 2] + w2[k] * c[k, 2]) / s[k]; z = np.sort(z[(z > zr[0]) & (z < zr[1])])
    return float(z[0]) if len(z) else -5.


FIST = dict(index=(-1, 66, 74, 40), middle=(0, 72, 78, 42), ring=(1, 74, 78, 42), pinky=(3, 74, 74, 40), thumb=(0, 0, 0, 24, 30))
WRAP = dict(index1=.4, index2=.9, index3=1., middle1=.5, middle2=1., middle3=1.1, ring2=1., ring3=1.1, pinky2=.9, pinky3=1.)


def right(g, V, I, E):
    if g in GRENADES:      # body in the palm, safety lever under the web of the hand
        return dict(fwd=(.25, 0, -.95), back=(.85, 0, .5), at=(2.7, -.3, .6), touch=dict(WRAP, mid=1.2, base=.9, thumb3=1.1, thumb2=.6), elbow=(.35, -.72, .6), turn=.8, start=dict(FIST, index=(-2, 48, 55, 30), middle=(0, 55, 58, 32), ring=(1, 58, 58, 32), pinky=(3, 60, 56, 32)))
    if g in ('knife', 'machete'):       # hammer grip, handle leaning forwards inside the fist
        return dict(fwd=(.2, -.5, -.8), back=(.93, 0, .3), at=(1.2, -.9, 1.4), keep_pos=.8, touch=dict(WRAP, mid=1.2, base=.9, heel=.8, thumb3=1., thumb2=.4), elbow=(.34, -.50, .80), turn=.9, start=FIST, keep_rot=.6)
    if g == 'karambit':    # one finger per groove, thumb on the spine
        return dict(fwd=(.3, -.25, -.9), back=(.9, 0, .4), at=(1.2, -1.0, .7), keep_pos=.6, touch=dict(WRAP, mid=1.2, base=.9, heel=.5, thumb3=.9, thumb2=.4), elbow=(.34, -.55, .76), turn=.8, start=FIST, keep_rot=.8)
    y = 2.4 if g in SIDE else 3.1; tz = trigger_face(V, I, y)      # sidearms: lower guard
    # thumb already under the receiver or slide: from inside it the solver never finds the way out
    return dict(fwd=(.32, .15, -.94), back=(.94, .07, .33), at=(.8, 0, 1.8), fore=(-24, 0, 33), turn=.5, touch=dict(GRIP, thumb3=.7, thumb2=.4), elbow=(.24, -.66, .70),
                aim=dict(index3=((.15, y, tz - .12), 2.2), thumb3=((-2.7, 3.2, -3.6), .5)),
                start=dict(index=(3, 17, 71, 45), middle=(5, 59, 74, 49), ring=(2, 73, 70, 38), pinky=(2, 67, 61, 35), thumb=(4, -10, -17, 18, 14)))


SOFT = dict(index=(-2, 45, 40, 25), middle=(0, 48, 42, 25), ring=(1, 50, 42, 25), pinky=(3, 50, 40, 25), thumb=(0, 0, 0, 10, 15))


def left(g, E):
    h = E.get('hand_l', np.zeros(3)) * (-1, 1, 1)
    if g in GRENADES:      # index through the pin ring, thumb closing on it
        p = E['pin'] * (-1, 1, 1) + (.6, -1.0, 0)
        return dict(other=True, fwd=(-.72, .1, -.6), back=(.35, .9, -.1), at=p + (4.5, 1.5, 3.), hold=(-2, 9, -1), touch=dict(index3=.2), aim=dict(index3=(p, 2.), thumb3=(p + (.3, -.3, .2), 1.6)), elbow=(.62, -.55, .55), turn=1.1,
                    start=dict(index=(-2, 50, 45, 25), middle=(0, 60, 60, 30), ring=(1, 66, 66, 32), pinky=(3, 70, 66, 32), thumb=(0, 0, 0, 20, 25)))
    if g in KNIVES:        # empty hand on guard beside the chest, half closed
        return dict(free=True, fwd=(-.42, .62, -.66), back=(.62, .30, -.25), at=(29, -5, 7), elbow=(.30, -.86, .42), start=dict(index=(-3, 40, 52, 28), middle=(0, 50, 58, 30), ring=(1, 57, 60, 32), pinky=(4, 60, 58, 32), thumb=(4, 6, 8, 16, 22)))
    if g in SIDE:
        # palm on the free side of the grip, fingers over the fingers of the right hand
        return dict(other=True, fwd=(-.25, -.35, -.9), back=(.95, -.1, .3), at=(2.4, .6, .4), touch=dict(mid=.8, base=.9, heel=.7, index2=.8, index3=.9, middle2=.9, middle3=1, ring2=.9, ring3=1, pinky2=.7, pinky3=.8, thumb3=.8, thumb2=.5), elbow=(.42, -.68, .60),
                    start=dict(index=(0, 50, 45, 25), middle=(0, 52, 45, 25), ring=(1, 55, 45, 25), pinky=(3, 58, 45, 25), thumb=(0, 0, 0, 10, 12)), aim=dict(thumb3=((1.9, 4.3, -6.3), 1.)))
    s = dict(fwd=(-.62, .05, -.78), back=(.35, -.93, 0), at=h + (.6, .1, 0), touch=dict(mid=1.2, base=1.2, heel=.6, thumb3=1., thumb2=.6, index2=.7, index3=1.1, middle2=.8, middle3=1.2, ring2=.8, ring3=1.2, pinky2=.7, pinky3=1.), elbow=(.55, -.66, .52), start=SOFT)
    if g == 'carbine': s['at'] = h + (.6, .1, 3.8)                                # clear of the sling ring
    if g in ('smg', 'dmr'): s.update(back=(.6, -.8, 0), fwd=(-.55, -.1, -.82), at=h + (.6, .1, 2.6 if g == 'smg' else 0), aim=dict(thumb3=(h + (2.4, 3.6, -5), .8)))      # thumb forwards along the side
    if g in ('shotgun', 'marksman', 'rotary', 'minigun', 'pump', 'antimat'): s.update(back=(.1, -1, 0), fwd=(-.5, 0, -.86))     # palm up under the fore-end
    return s


def reload_(g, E):
    side = dict(fwd=(-.4, 0, -.9), back=(.9, 0, .1), elbow=(.5, -.66, .55), start=dict(FIST, index=(-2, 50, 55, 30), middle=(0, 52, 55, 30), ring=(1, 54, 55, 30), pinky=(3, 54, 52, 30)), touch=dict(WRAP, mid=1.2, base=1., thumb3=1., thumb2=.5))
    drum = dict(side, fwd=(-.55, .1, -.8), back=(.62, -.78, 0), start=dict(SOFT, index=(-8, 30, 30, 20), middle=(-1, 32, 32, 20), ring=(4, 34, 32, 20), pinky=(10, 34, 30, 20)))
    cup = dict(side, fwd=(-.5, .15, -.85), back=(.3, -.95, 0), start=SOFT)
    at = dict(smg=(side, (1.4, -6.5, -9.8)), carbine=(side, (1.4, -6, -11.5)), dmr=(side, (1.5, -4, -11.4)), marksman=(cup, (.6, -4.7, -11.4)), battle=(side, (1.5, -6, -12.5)), scout=(side, (1.4, -6, -10.4)), precision=(side, (1.4, -4, -11)), antimat=(cup, (.6, -8.1, -13.2)), bullpup=(cup, (.6, -2.9, 21)),
              drum=(drum, (3, -5.5, -14.6)), lmg=(drum, (2.4, -6.5, -13.4)), rotary=(drum, (3.5, -9, -12)), pistol=(cup, (.4, -6.4, 1.2)), autopistol=(side, (1.6, -10, 3.2)), revolver=(dict(side, fwd=(-.4, .35, -.8), back=(.72, -.68, 0)), (2.6, 4.2, -4)),
              shotgun=(dict(side, fwd=(-.2, .55, -.8), back=(.95, 0, 0), start=SOFT), (4.4, 6, -7.5)), pdw=(dict(side, fwd=(-.7, .15, -.7), back=(.5, .85, 0), start=SOFT), (1, 13.3, 6)), lever=(cup, (-.4, 4.6, -7.5)),
              minigun=(drum, (4.2, -10.2, -14.6)), pump=(dict(cup, only=('mag',)), (.4, 3.6, -7.6)))      # pump: the shell alone, the receiver only opens around it
    at.update(magnum=(cup, (.4, -7, 1.6)), grease=(side, (1.4, -6.5, -9.8)), silent=(side, (1.4, -6.5, -9.9)), support=(side, (1.5, -6, -12)),
              sawnoff=(dict(side, fwd=(-.3, .2, -.93), back=(.95, .2, 0), start=SOFT, only=('mag',)), (3.6, 7, -4)))      # sawnoff: both shells by their rims, from the side
    if g not in at: return None
    s, p = at[g]; s = dict(s, at=p, squash=.1)
    if g in ('smg', 'carbine', 'dmr', 'battle', 'scout', 'precision', 'grease', 'support', 'silent'): s['tries'] = [((1.2, 0, .6), (5, -15, 3, 10, 10)), ((1.2, 0, 1.6), (25, -15, 0, 5, 5)), ((2, 0, 0), (-10, -25, -10, 5, 5))]
    return s


def shield():
    """Left fist on the upright bar behind the ballistic shield, forearm from below. Origin at the centre of the bar, panel at z = -6.2."""
    return dict(fwd=(-.35, .25, -.9), back=(.75, .35, -.55), at=(1.2, -1.3, .9), touch=dict(WRAP, index1=.7, mid=1.2, base=1., heel=.6, thumb3=1., thumb2=.5), aim=dict(thumb3=((-1.6, 2.6, .9), .9)), elbow=(.14, -.64, .76), turn=1.2, start=FIST, keep_rot=.5, keep_pos=2.)


def spin():
    """Karambit turning on the index finger: finger through the ring, the rest of the hand open and out of the way."""
    r = np.array((0, -6.3, 2.3))
    return dict(fwd=(-.88, .2, -.42), back=(.42, .35, -.8), at=r + (6.5, -1.5, 1.0), hold=(-2.7, 9, 0), touch={}, aim=dict(index2=(r + (.6, .15, .8), 2.2)), elbow=(.40, -.62, .66), turn=1.2, keep_rot=.5,
                start=dict(index=(-6, 14, 22, 14), middle=(-2, 38, 34, 20), ring=(2, 46, 38, 22), pinky=(8, 50, 38, 22), thumb=(-8, -12, 0, 4, 6))), r
