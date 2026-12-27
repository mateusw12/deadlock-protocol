"""Pele do rosto pintada texel a texel no mapa do MakeHuman (CC0): sobrancelha, barba por fazer, cílios, poros e relevo fino."""
import os
import numpy as np
import bpy
import mh
from sdf import A, F, smoothstep, noise
SYS = os.path.join(mh.CACHE, 'sys'); K = 2                     # ampliação do recorte da cabeça
BOX, NECK = (1290, 270, 2048, 1700), (480, 1660, 1130, 2048)     # cabeça e pescoço no mapa de 2048 (x0, y0, x1, y1), y de baixo para cima; o pescoço vai por cima da cabeça
SHAPE = ((BOX[3] - BOX[1] + NECK[3] - NECK[1]) * K, (BOX[2] - BOX[0]) * K)
# rosto de cada soldado: alvos do MakeHuman (l- e r- entram aos pares), sobrancelha, barba (0 a 1), tom da pele
FACES = {
    ('police', 'scout'): dict(skin='young_caucasian_male2/young_lightskinned_male_diffuse2.png', brow=9, beard=.55, tone=(.86, .78, .72), iris='#5b3a20',
                              extra=(('nose/nose-hump-incr', .35), ('nose/nose-scale-horiz-incr', .25), ('nose/nose-point-down', .2), ('chin/chin-width-incr', .35), ('chin/chin-prominent-incr', .25), ('chin/chin-jaw-drop-decr', .1), ('head/head-rectangular', .35), ('head/head-age-incr', .25), ('eyebrows/eyebrows-trans-down', .45),
                                     ('*cheek/cheek-bones-incr', .3), ('*cheek/cheek-volume-decr', .3), ('*eyes/eye-bag-incr', .25), ('*eyes/eye-height2-decr', .30), ('mouth/mouth-scale-vert-decr', .25), ('mouth/mouth-laugh-lines-in', .35), ('expression/units/caucasian/mouth-compression', .20), ('expression/units/caucasian/eyebrows-left-down', .35), ('expression/units/caucasian/eyebrows-right-down', .45))),
    ('rust', 'scout'): dict(skin='middleage_caucasian_male/middleage_lightskinned_male_diffuse.png', brow=9, beard=.75, full=.80, tone=(.90, .78, .69), iris='#6b7a4a', scar=True, hair=(.105, .066, .044),
                            extra=(('nose/nose-hump-incr', .75), ('nose/nose-scale-vert-incr', .35), ('nose/nose-point-down', .35), ('nose/nose-scale-horiz-decr', .15), ('head/head-diamond', .45), ('head/head-age-incr', .55), ('head/head-scale-horiz-decr', .18), ('head/head-fat-decr', .45), ('chin/chin-triangle', .35), ('chin/chin-height-incr', .20), ('eyebrows/eyebrows-angle-down', .5), ('eyebrows/eyebrows-trans-down', .3),
                                   ('*cheek/cheek-bones-incr', .65), ('*cheek/cheek-volume-decr', .70), ('*eyes/eye-bag-incr', .6), ('*eyes/eye-scale-decr', .20), ('*eyes/eye-corner2-down', .35), ('*eyes/eye-height2-decr', .35), ('mouth/mouth-scale-horiz-decr', .15), ('mouth/mouth-laugh-lines-in', .6), ('expression/units/caucasian/eyebrows-left-down', .45), ('expression/units/caucasian/eyebrows-right-down', .30))),
    ('police', 'heavy'): dict(skin='middleage_caucasian_male/middleage_lightskinned_male_diffuse.png', brow=8, beard=.55, full=.0, tone=(.97, .86, .80), iris='#5f7488', hair=(.20, .17, .15), must=.85,
                              extra=(('head/head-square', .6), ('head/head-fat-incr', .35), ('head/head-age-incr', .8), ('nose/nose-scale-horiz-incr', .6), ('nose/nose-scale-vert-decr', .2), ('chin/chin-width-incr', .6), ('chin/chin-cleft-incr', .6), ('*cheek/cheek-volume-incr', .3), ('*eyes/eye-bag-incr', .7), ('*eyes/eye-scale-decr', .25), ('neck/measure-neck-circ-incr', .5), ('mouth/mouth-laugh-lines-in', .7), ('mouth/mouth-scale-vert-decr', .3), ('expression/units/caucasian/eyebrows-left-down', .35), ('expression/units/caucasian/eyebrows-right-down', .35))),
    ('police', 'marksman'): dict(skin='young_african_male/young_darkskinned_male_diffuse.png', brow=1, beard=.35, tone=(1.05, 1., .96), iris='#2f1a0e', hair=(.030, .024, .020), race='african',
                                 extra=(('head/head-oval', .5), ('chin/chin-jaw-drop-decr', .2), ('*cheek/cheek-bones-incr', .5), ('*eyes/eye-height2-decr', .2), ('expression/units/caucasian/eyebrows-left-down', .25), ('expression/units/caucasian/eyebrows-right-down', .30))),
    ('rust', 'heavy'): dict(skin='middleage_caucasian_male/middleage_lightskinned_male_diffuse.png', brow=9, beard=.9, full=1.0, tone=(1.02, .84, .76), iris='#4c6a7a', hair=(.24, .105, .050),
                            extra=(('head/head-round', .45), ('head/head-fat-incr', .5), ('head/head-age-incr', .7), ('nose/nose-scale-horiz-incr', .8), ('nose/nose-point-up', .3), ('nose/nose-hump-decr', .2), ('*cheek/cheek-volume-incr', .5), ('*eyes/eye-bag-incr', .5), ('*eyes/eye-scale-decr', .3), ('eyebrows/eyebrows-trans-down', .6), ('mouth/mouth-laugh-lines-in', .5), ('expression/units/caucasian/eyebrows-left-down', .5), ('expression/units/caucasian/eyebrows-right-down', .5))),
    ('rust', 'marksman'): dict(skin='middleage_asian_male/middleage_lightskinned_male_diffuse2.png', brow=4, beard=.45, tone=(.98, .90, .84), iris='#2a180d', hair=(.045, .038, .036), race='asian',
                               extra=(('head/head-diamond', .4), ('head/head-fat-decr', .4), ('head/head-age-incr', .3), ('*cheek/cheek-bones-incr', .5), ('*cheek/cheek-volume-decr', .5), ('*eyes/eye-height2-decr', .25), ('chin/chin-triangle', .35), ('expression/units/caucasian/eyebrows-left-down', .3), ('expression/units/caucasian/eyebrows-right-down', .25))),
}


def extra(team, role):
    r = []
    for t, w in FACES.get((team, role), {}).get('extra', ()):
        r += [(t[1:].replace('/', f'/{s}-', 1), w) for s in 'lr'] if t[0] == '*' else [(t, w)]
    return tuple(r)


def load(path):
    im = bpy.data.images.load(path); im.colorspace_settings.name = 'Non-Color'; im.alpha_mode = 'CHANNEL_PACKED'; a = np.empty(im.size[0] * im.size[1] * 4, F); im.pixels.foreach_get(a); a = a.reshape(im.size[1], im.size[0], 4); bpy.data.images.remove(im); return a


def bil(a, x, y):
    h, w = a.shape[:2]; i, j = np.floor(x).astype(int), np.floor(y).astype(int); f, g = (x - i)[..., None].astype(F), (y - j)[..., None].astype(F); c = lambda p, q: a[np.clip(q, 0, h - 1), np.clip(p, 0, w - 1)]
    return (c(i, j) * (1 - f) + c(i + 1, j) * f) * (1 - g) + (c(i, j + 1) * (1 - f) + c(i + 1, j + 1) * f) * g


def raster(uv, val, shape, out=None, hit=None):
    """triângulos em pixels (n,3,2) com valor por canto (n,3,c) escritos numa imagem"""
    h, w = shape; out = np.zeros((h, w, val.shape[2]), F) if out is None else out; hit = np.zeros((h, w), bool) if hit is None else hit
    for t, v in zip(uv, val):
        x0, y0 = np.maximum(np.floor(t.min(0)).astype(int) - 1, 0); x1, y1 = np.minimum(np.ceil(t.max(0)).astype(int) + 2, (w, h))
        if x1 <= x0 or y1 <= y0: continue
        d = (t[1, 0] - t[0, 0]) * (t[2, 1] - t[0, 1]) - (t[2, 0] - t[0, 0]) * (t[1, 1] - t[0, 1])
        if abs(d) < 1e-9: continue
        X, Y = np.meshgrid(np.arange(x0, x1) + .5, np.arange(y0, y1) + .5); b = ((X - t[0, 0]) * (t[2, 1] - t[0, 1]) - (t[2, 0] - t[0, 0]) * (Y - t[0, 1])) / d; c = ((t[1, 0] - t[0, 0]) * (Y - t[0, 1]) - (X - t[0, 0]) * (t[1, 1] - t[0, 1])) / d
        e = .02; m = (b >= -e) & (c >= -e) & (b + c <= 1 + e); r = v[0] + b[..., None] * (v[1] - v[0]) + c[..., None] * (v[2] - v[0]); out[y0:y1, x0:x1][m] = r[m]; hit[y0:y1, x0:x1][m] = True
    return out, hit


def crop(uv):
    u, v = uv[..., 0] * 2048, uv[..., 1] * 2048; n = u < BOX[0]
    return (np.stack([np.where(n, u - NECK[0], u - BOX[0]), np.where(n, v - NECK[1] + BOX[3] - BOX[1], v - BOX[1])], -1) * K).astype(F)


def to01(uv): return crop(uv) / A(SHAPE[1], SHAPE[0])


def brow_layer(H, n, shape):
    """a sobrancelha do MakeHuman levada para o mapa da pele pelos mesmos vértices que a prendem à cabeça"""
    d = os.path.join(SYS, 'eyebrows', 'eyebrow%03d' % n); V, VT, G = mh.load_obj(d + '/eyebrow%03d.obj' % n); R = []; on = False
    for ln in open(d + '/eyebrow%03d.mhclo' % n, encoding='utf-8'):
        p = ln.split()
        if p[:1] == ['verts']: on = True; continue
        if on and len(p) >= 6 and p[0].isdigit(): R.append([float(x) for x in p[:6]])
        elif on and p and not p[0].isdigit(): break
    R = np.array(R); vuv = {}
    for f, t in H.groups['body']:
        for i, j in zip(f, t): vuv[i] = H.uv[j]
    P = np.array([sum(w * vuv[int(i)] for i, w in zip(r[:3], r[3:6])) for r in R]); tex = load(d + '/eyebrow%03d.png' % n); T, U = [], []
    for g in G.values():
        for f, t in g:
            for a, b in ((1, 2), (2, 3)):
                if b < len(f): T.append((f[0], f[a], f[b])); U.append((t[0], t[a], t[b]))
    uvi, hit = raster(crop(P[np.array(T)]), VT[np.array(U)], shape); r = bil(tex, uvi[..., 0] * tex.shape[1] - .5, uvi[..., 1] * tex.shape[0] - .5); r[~hit] = 0; return r[..., 3]


def grain(shape, seed, s):
    r = np.random.default_rng(seed).standard_normal(shape).astype(F)
    for _ in range(s): r = (r + np.roll(r, 1, 0) + np.roll(r, 1, 1) + np.roll(r, (1, 1), (0, 1))) / 4
    return r / r.std()


def paint(H, hd, team, role, eyes):
    """-> cor (sRGB) e relevo do recorte; hd leva metros para coordenadas da cabeça; eyes: centros e raio"""
    o = FACES.get((team, role)) or dict(skin='young_caucasian_male/young_lightskinned_male_diffuse.png', brow=1, beard=.3, tone=(.88,) * 3); shape = SHAPE; top = (BOX[3] - BOX[1]) * K
    src = load(os.path.join(SYS, 'skins', *o['skin'].split('/')))[..., :3]; Y, X = np.mgrid[0:shape[0], 0:shape[1]].astype(F); n = Y >= top; c = bil(src, (X + .5) / K + np.where(n, NECK[0], BOX[0]) - .5, (Y + .5) / K + np.where(n, NECK[1] - BOX[3] + BOX[1], BOX[1]) - .5)
    wh = H.W[:, H.bones.index('head')] + H.W[:, H.bones.index('neck_01')]; T, U = [], []
    for f, t in H.groups['body']:
        if all(wh[i] > .25 for i in f):
            for a, b in ((1, 2), (2, 3)):
                if b < len(f): T.append((f[0], f[a], f[b])); U.append((t[0], t[a], t[b]))
    P, hit = raster(crop(H.uv[np.array(U)]), H.V[np.array(T)], shape); q = hd(P.reshape(-1, 3)); x, y, z = np.abs(q[:, 0]).reshape(shape), q[:, 1].reshape(shape), q[:, 2].reshape(shape)
    lum = c.mean(2, keepdims=True); c = c * .90 + lum * .10; c = c * A(*o['tone'])
    # o mapa separa rosto e pescoço: dali para baixo a cor é uma só, pelo espaço, sem emenda
    sk = hit & (z < -.02) & (z > -.05) & (y > .03) & (x < .06); w = np.maximum(smoothstep(.0, .028, -(z + .042) - .78 * np.maximum(y, 0)), n)[..., None]; c = c * (1 - w) + np.median(c[sk], 0) * A(.97, .96, .95) * w
    # manchas de cor grandes e pequenas, poros
    nz = lambda s, sd: (.5 + .5 * noise(q, s, sd)).reshape(shape); m1, m2 = nz(.020, 3), nz(.005, 9); g1, g2 = grain(shape, 5, 1), grain(shape, 8, 3)
    c = c * (1 + .05 * (m1 - .5) + .05 * (m2 - .5) + .022 * g1 + .02 * g2)[..., None]
    red = np.exp(-((x / .016) ** 2 + ((z + .035) / .016) ** 2)) * (y > .08) * .3 + .3 * np.exp(-(((x - .042) / .018) ** 2 + ((z + .030) / .018) ** 2)); c = c * (1 + red[..., None] * A(.05, -.05, -.06)); h = -.35 * np.clip(g1, 0, 3) - .25 * g2
    # cabelo raspado
    hl = np.interp(y, (-.1, -.05, -.03, -.012, -.004, .018, .034, .050, .10), (-.062, -.050, -.010, .030, -.010, -.004, .040, .074, .088)); d = smoothstep(-.006, .008, z - hl + .006 * (m1 - .5) + .002 * g1); k = d * (.55 + .30 * smoothstep(-.6, 1.4, g1 + .4 * g2)); c = c * (1 - k[..., None]) + A(*o.get('hair', (.115, .088, .072))) * k[..., None]; h += d * .6 * np.clip(g1, -1, 1.5)
    # sobrancelha e barba por fazer
    b = brow_layer(H, o['brow'], shape); b = np.clip(b * .95, 0, .85)[..., None]; c = c * (1 - b) + A(.085, .062, .048) * (.85 + .25 * g1[..., None]) * b; h += 1.2 * b[..., 0]
    jaw = smoothstep(-.030, -.050, z - .55 * np.maximum(x - .030, 0)) * smoothstep(-.140, -.112, z) * smoothstep(-.012, .012, y) + smoothstep(.030, .012, np.abs(x - .070)) * smoothstep(-.06, -.03, z) * smoothstep(.028, .0, z) * smoothstep(-.02, .0, y) * smoothstep(.035, .012, y) * .8
    lip = np.exp(-((x / .027) ** 2 + ((z + .0705) / .0105) ** 2) ** 2) * (y > .05); must = np.exp(-((x / .034) ** 2 + ((z + .054) / .010) ** 2) ** 2); s = np.clip(np.maximum(jaw * .85, must) * (1 - lip), 0, 1) * o['beard']; dots = smoothstep(.25, 1.6, grain(shape, 21, 1) + .5 * m2)
    c = c * (1 - s[..., None] * (.30 + .55 * dots[..., None])) + A(.10, .10, .11) * (s * (.30 + .55 * dots))[..., None] * .75; h += .8 * s * dots
    if o.get('must'):            # bigode
        st = grain(shape, 41, 2); a = (np.exp(-((x / .037) ** 2 + ((z + .0560 + .012 * (np.abs(x) / .035) ** 1.6) / .0088) ** 2) ** 3) * (1 - np.exp(-((x / .021) ** 2 + ((z + .0705) / .0068) ** 2) ** 3)) * (y > .05) * o['must'] * (.6 + .4 * smoothstep(-.8, 1., st)))[..., None]; c = c * (1 - a) + A(*o['hair']) * (.95 + .2 * np.clip(st, -1.5, 2))[..., None] * a; h += a[..., 0] * np.clip(st, -1.5, 2)
    if o.get('full'):              # barba cheia, aparada: fios curtos para baixo, mais rala na bochecha
        st = np.random.default_rng(33).standard_normal(shape).astype(F)
        for i in range(7): st = (st + np.roll(st, 1, 0) + (np.roll(st, 1, 1) if i % 3 == 0 else st)) / 3
        st /= st.std(); lip2 = np.exp(-((x / .024) ** 2 + ((z + .0705) / .0082) ** 2) ** 3) * (y > .05); line = z - 1.35 * np.maximum(x - .050, 0) + .25 * np.maximum(.040 - x, 0)
        f = smoothstep(-.050, -.066, line + .010 * (m1 - .5) + .003 * g2) * smoothstep(-.150, -.122, z + .25 * np.maximum(.04 - y, 0)) * smoothstep(-.004, .016, y) + smoothstep(.022, .008, np.abs(x - .070)) * smoothstep(-.06, -.04, z) * smoothstep(.022, .0, z) * smoothstep(-.012, .004, y) * smoothstep(.032, .014, y)
        f = np.clip(np.maximum(f, np.exp(-((x / .032) ** 2 + ((z + .0580) / .0068) ** 2) ** 2)) * (1 - lip2), 0, 1) * o['full']; a = (f * (.48 + .52 * smoothstep(-.9, 1.1, st + .5 * (m2 - .5))))[..., None]
        c = c * (1 - a) + A(*o['hair']) * (.95 + .22 * np.clip(st, -1.5, 2) + .35 * smoothstep(1.2, 2.2, st))[..., None] * a; h += f * 1.0 * np.clip(st, -1.5, 2)
    if 'scar' in o:              # corte antigo na sobrancelha e na maçã do rosto
        t = np.clip((.036 - z) / .062, 0, 1); d = np.abs(q[:, 0].reshape(shape) - .036 - .011 * t - .0014 * np.sin(z * 260)) + np.where((z > .036) | (z < -.026), 1, 0) + np.where((z < .013) & (z > -.012), 1, 0); w = smoothstep(.0028, .0009, d) * (y > .03); c = c * (1 - .75 * w[..., None]) + A(.74, .50, .44) * .75 * w[..., None]; h -= 2.2 * w
    # cílios e linha d'água: escurece a borda da pálpebra
    for ec, er in eyes:
        e = np.linalg.norm(P - ec, axis=2) / er; up = P[..., 2] - ec[2]; f = P[..., 1] > ec[1]; k = f * smoothstep(1.13, 1.03, e) * np.where(up > 0, .80, .45); c = c * (1 - k[..., None]) + A(.06, .04, .035) * k[..., None]
    c = np.clip(c, 0, 1); c[~hit] = c[hit].mean(0); h[~hit] = 0; return c.astype(F), h.astype(F)


def as_image(name, a, srgb):
    im = bpy.data.images.new(name, a.shape[1], a.shape[0], float_buffer=not srgb); im.colorspace_settings.name = 'sRGB' if srgb else 'Non-Color'; r = np.ones((*a.shape[:2], 4), F); r[..., :3] = a if a.ndim == 3 else a[..., None]; im.pixels.foreach_set(r.ravel()); im.pack() if srgb else None; return im
