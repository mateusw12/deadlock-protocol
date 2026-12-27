"""Fardas: troca só a cor de um soldado já pronto, com a mesma malha, normal e máscara.
outfits.py <pasta com <time>_<função>_color.png e _skin.npz> <time> <função> <saída> [id ...]
A sombra, o desgaste e a poeira vêm da textura original (cor assada / cor lisa); aqui só muda a cor lisa de cada material."""
import sys, os
import numpy as np
from PIL import Image
F = np.float32
A = lambda *a: np.array(a, F)
lin = lambda c: np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
srgb = lambda c: np.where(c <= .0031308, c * 12.92, 1.055 * np.maximum(c, 1e-9) ** (1 / 2.4) - .055)
hx = lambda s: lin(np.array([int(s[i:i + 2], 16) for i in (1, 3, 5)], F) / 255).astype(F)
step = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))

# cores lisas de soldier.py, com o nome do material
BASE = dict(
    police=dict(top='#182033', top2='#111726', leg='#131824', vest='#17191d', vest2='#1d2025', mark='#c9cdcf', mark2='#8fa9bd', shell='#151c2c', hard='#1b1c1f', rub='#131416', boot='#161617', glove='#191b1f', mask='#171a20'),
    rust=dict(top='#a8440f', top2='#6a2b0e', leg='#5d4d36', vest='#2f2419', vest2='#45412a', mark='#cfbf9b', mark2='#b07a22', shell='#8a3a18', hard='#2a2724', rub='#1d1b19', boot='#3a271a', glove='#4b3724', mask='#3a2f27', cloak='#9c451a'))


def vnoise(P, size, seed):
    """ruído de valor em 3D: contínuo no corpo, então o desenho não quebra nas costuras do UV"""
    q = P / size + seed * 7.31; i = np.floor(q).astype(np.int64); f = (q - i).astype(F); f = f * f * (3 - 2 * f); r = np.zeros(len(P), F)
    for c in range(8):
        o = np.array([c & 1, c >> 1 & 1, c >> 2 & 1]); k = i + o; h = (k[:, 0] * 374761393 + k[:, 1] * 668265263 + k[:, 2] * 2147483647 + seed * 9176) & 0xffffffff
        h = ((h ^ h >> 13) * 1274126177) & 0xffffffff; r += ((h ^ h >> 16) & 0xffff).astype(F) / 65535 * np.prod(np.where(o, f, 1 - f), 1)
    return r


def camo(P, cols, size, seed, stretch=(1, 1, 1), cell=0.):
    """manchas: a primeira cor é o fundo, cada uma das outras cobre por cima. cell > 0 deixa quadriculado (digital)"""
    if cell: P = (np.floor(P / cell) + .5) * cell
    P = P * A(*stretch); c = np.repeat(hx(cols[0])[None], len(P), 0)
    for n, k in enumerate(cols[1:]):
        v = .68 * vnoise(P, size, seed + n * 3) + .32 * vnoise(P, size * .42, seed + n * 3 + 1); c[v > .555 + .02 * n] = hx(k)
    return c


def stripes(P, a, b, size, seed, warp=.55, duty=.5):
    s = np.sin((P[:, 2] / size + warp * 2 * vnoise(P, size * 1.7, seed) + .8 * np.abs(P[:, 0]) / size * .35) * 2 * np.pi) + .9 * (vnoise(P, size * .8, seed + 5) - .5); return np.where((s > 1 - 2 * duty + .1)[:, None], hx(b), hx(a))


def ribs(P, a, b, H):
    """costelas e coluna no tronco, ossos no braço"""
    x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2] / H; t = (z - .60) / .030 + x * 5.5; band = (np.abs(t % 1 - .5) < .20 - x * .25) & (z > .625) & (z < .775) & (x > .022) & (x < .150)
    spine = (x < .013) & (z > .60) & (z < .80) & (np.abs((z / .020) % 1 - .5) < .38); arm = (x > .235) & (np.abs(np.abs(P[:, 1] + .01) - .0) < .013) & (np.abs((x / .15) % 1 - .5) < .42)
    return np.where((band | spine | arm)[:, None], hx(b), hx(a))


def shoulders(P, H): return (P[:, 2] / H > .772 - .10 * np.maximum(np.abs(P[:, 0]) - .15, 0)) & (np.abs(P[:, 0]) > .125) & (np.abs(P[:, 0]) < .30)


# id -> material: cor lisa '#rrggbb' ou função(P, H). fade: 0..1 puxa a sombra para mais lavada; dirt: poeira extra
OUT = dict(
    police_standard=dict(top='#222f4b', top2='#1a243a', leg='#1c273f', shell='#1f2b45'),
    police_night=dict(top='#121c34', top2='#0e162a', leg='#0f1626', vest='#0d0f14', vest2='#13161d', shell='#111a2f', mark='#2f6bd0', mark2='#2a57a0', acc='#1c3f85'),
    police_urban=dict(top=lambda P, H: camo(P, ('#33486f', '#1c2740', '#5d7396', '#141a29'), .085, 3, cell=.0085), leg=lambda P, H: camo(P, ('#2b3a58', '#182138', '#526684', '#121722'), .085, 9, cell=.0085), top2='#1c2740', vest='#2a3140', vest2='#353e50', shell=lambda P, H: camo(P, ('#33486f', '#1c2740', '#5d7396'), .07, 5, cell=.0085), boot='#22252c', glove='#262c38'),
    police_winter=dict(top=lambda P, H: camo(P, ('#bcc5cf', '#8797ab', '#1c3058'), .10, 4, (1, 1, 1.5)), leg=lambda P, H: camo(P, ('#adb6c1', '#7a899c', '#22345a'), .10, 8, (1, 1, 1.5)), top2='#192c50', vest='#101d38', vest2='#162545', shell='#c0c8d1', mark='#e8edf2', mark2='#1c3058', glove='#161f33', boot='#3c424b', mask='#192c50', acc='#17305f'),
    police_veteran=dict(top='#3a4d74', top2='#2c3a58', leg='#4a4a48', vest='#5b4d38', vest2='#6b5b42', shell='#43546f', hard='#33302b', boot='#4a3524', glove='#5a4630', mark='#c3bba4', mark2='#8f9aa3', mask='#4a4334', fade=.45, dirt=.55),
    police_marksman=dict(top=lambda P, H: stripes(P, '#223a52', '#0f1826', .062, 3), leg=lambda P, H: stripes(P, '#26343f', '#111820', .062, 7), top2='#16283a', vest='#1f2d38', vest2='#2a3b48', shell=lambda P, H: stripes(P, '#223a52', '#0f1826', .05, 2), mark='#7fd0e8', mark2='#4a90b0', glove='#16212b'),
    police_ceremony=dict(top='#1b3f9a', top2='#102a6c', leg='#111a35', vest='#13235a', vest2='#1a2f73', shell='#e3e5e8', hard='#23262e', mark='#e0b040', mark2='#e0b040', glove='#e2e2de', boot='#0d0d0f', mask='#13235a', rub='#15171c'),
    police_blackgold=dict(top='#101626', top2='#0a0c12', leg='#0b0c0f', vest='#0c0d10', vest2='#c39a3a', shell='#0c0f18', hard='#b98d2e', mark='#e8bd4a', mark2='#d8a838', glove='#0d0e11', boot='#0c0c0d', mask='#101626', acc='#17409a'),

    rust_mechanic=dict(top='#c25a14', top2='#33363a', leg='#43474b', vest='#26282a', vest2='#55585a', mark='#e8c22a', mark2='#e8c22a', shell='#d8a81c', glove='#7a6a4a', boot='#241f1b', cloak='#c25a14', dirt=.75, oil=1),
    rust_desert=dict(top=lambda P, H: camo(P, ('#b98d58', '#b0521a', '#8a6238', '#d2b483'), .095, 4), leg=lambda P, H: camo(P, ('#a88a5c', '#86683f', '#c6ab7c'), .10, 8), cloak=lambda P, H: camo(P, ('#b98d58', '#b0521a', '#8a6238'), .11, 4), top2='#9a4a1a', vest='#7a5f3c', vest2='#8f7348', shell='#b35a22', mark='#efe2c0', mark2='#c0561a', glove='#80643f', boot='#6b4c2e', acc='#c0561a', dirt=.35),
    rust_winter=dict(top=lambda P, H: camo(P, ('#d0cbc2', '#a29c92', '#c2561a'), .11, 6, (1, 1, 1.4)), leg=lambda P, H: camo(P, ('#b0aaa0', '#8b857b', '#d0cbc2'), .10, 8), cloak=lambda P, H: camo(P, ('#d0cbc2', '#a29c92', '#c2561a'), .12, 6), top2='#b04c14', vest='#4a433a', vest2='#7d766a', shell='#c2561a', mark='#efe2c0', mark2='#c2561a', glove='#5a4a3a', boot='#4c4035', acc='#c65312'),
    rust_veteran=dict(top='#a65a2c', top2='#5a3018', leg='#3f3a33', vest='#3a3026', vest2='#5a4a32', shell='#6e4a34', mark='#d8ccae', mark2='#96703a', glove='#3a2c20', boot='#2c211a', cloak='#a65a2c', fade=.4, dirt=.7, patch='#6c3a1e'),
    rust_reaper=dict(top=lambda P, H: ribs(P, '#1b1715', '#d8590f', H), top2='#c24c0c', leg='#191614', vest='#120f0e', vest2='#2a2019', shell='#d8590f', mark='#e8dcc0', mark2='#d8590f', glove='#141110', boot='#120f0d', mask='#1b1715', cloak='#1b1715', acc='#d8590f'),
    rust_chrome=dict(top='#d85a0c', top2='#8d9296', leg='#5b6064', vest='#83888c', vest2='#a2a7aa', shell='#c0c4c6', hard='#9da2a5', mark='#f2f2ee', mark2='#c0c4c6', glove='#6a6f73', boot='#3a3d40', mask='#83888c', cloak='#d85a0c'),
    rust_warlord=dict(top=lambda P, H: stripes(P, '#b8400c', '#2a120a', .085, 4, .6, .36), top2='#d0a040', leg='#2b1c16', vest='#4a140c', vest2='#5e1c10', shell='#c8983a', hard='#a87c2c', mark='#f0c860', mark2='#d0a040', glove='#3a120c', boot='#20120d', cloak=lambda P, H: stripes(P, '#b8400c', '#2a120a', .10, 4, .6, .36), acc='#c84a10'),
)


VISOR = {('police', 'heavy'): 1.735}        # altura da borda da viseira erguida


def classes(team, base):
    names = list(BASE[team]); pal = np.stack([hx(BASE[team][n]) for n in names]); best = np.full(len(base), 9., F); cls = np.full(len(base), -1, np.int8)
    for s in (1., .6, .8):                      # palma da luva e outras partes usam o material escurecido
        for i, p in enumerate(pal):
            d = np.abs(base - p * s).max(1) / (p.max() * s) + (1 - s) * .1; m = d < best; best[m] = d[m]; cls[m] = i
    cls[best > .16] = -1; return names, pal, cls


def make(src, team, role, ids, out):
    cid = f'{team}_{role}'; im = np.asarray(Image.open(f'{src}/{cid}_color.png').convert('RGBA'), F) / 255; res = im.shape[0]; z = np.load(f'{src}/{cid}_skin.npz')
    base = z['base'][::-1].reshape(-1, 3).astype(F); P = z['rest'][::-1].reshape(-1, 3).astype(F) - 2; col = lin(im[..., :3]).reshape(-1, 3).astype(F); ok = z['rest'][::-1].reshape(-1, 3).max(1) > .5; H = 1.85
    names, pal, cls = classes(team, base); cls[~ok] = -1; magenta = (base[:, 0] > .5) & (base[:, 1] < .3) & (base[:, 2] > .5); cls[magenta] = -1
    print(cid, 'sem classe %.1f%%' % (100 * ((cls < 0) & ok & ~magenta).mean()), {n: round(100 * float((cls == i).mean()), 1) for i, n in enumerate(names)}); os.makedirs(out, exist_ok=True)
    for id_ in ids:
        O = OUT[id_]; new = col.copy()
        for i, n in enumerate(names):
            m = np.nonzero(cls == i)[0]
            if not len(m) or n not in O: continue
            v = O[n]; q = P[m]; t = v(q, H).astype(F) if callable(v) else np.repeat(hx(v)[None], len(m), 0)
            if n in ('top', 'cloak'):
                if 'acc' in O: t[shoulders(q, H)] = hx(O['acc'])
                if 'patch' in O: k = (vnoise(np.floor(q / .07) * .07, .07, 21) > .74); t[k] = hx(O['patch'])
            lum = (col[m] @ A(.2126, .7152, .0722)) / (pal[i] @ A(.2126, .7152, .0722)); sh = np.clip(lum, .25, 1.9)            # sombra e desgaste em escala de cinza
            b = t.max(1); sh = 1 + (sh - 1) * np.where(sh > 1, np.clip(.30 / (b + .12), .25, 1.), 1.)                          # cor clara não estoura
            if 'fade' in O: t = t + (t.mean(1, keepdims=True) * 1.25 + .02 - t) * (O['fade'] * step(.35, .75, vnoise(q, .12, 31)))[:, None]
            c = t * sh[:, None]
            if 'dirt' in O: k = O['dirt'] * .6 * step(.50, .82, .6 * vnoise(q, .10, 41) + .4 * vnoise(q, .022, 42) + .30 * step(.8, .0, q[:, 2])); c = c + (A(.105, .082, .056) - c) * k[:, None]
            if 'oil' in O and n in ('top', 'leg', 'vest2', 'glove'): k = .75 * step(.66, .74, .7 * vnoise(q, .055, 51) + .3 * vnoise(q, .014, 52)); c = c + (A(.012, .011, .010) - c) * k[:, None]
            new[m] = c
        if (team, role) in VISOR:                    # malha distante: a pele por baixo da viseira vira viseira
            far = np.zeros((res, res), bool); far[res - res // 4 - 8:, res - res // 16:] = True; b_ = base.reshape(res, res, 3); m = far & (b_[..., 0] > b_[..., 1] * 1.6 + .05) & (P[:, 2].reshape(res, res) > VISOR[team, role]); new.reshape(res, res, 3)[m] = hx('#141a24')
        a = im.copy(); a[..., :3] = srgb(np.clip(new, 0, 1)).reshape(res, res, 3); Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8), 'RGBA').save(f'{out}/{id_}_{role}_color.png', compress_level=6); print(id_, flush=True)


if __name__ == '__main__':
    src, team, role, out, *ids = sys.argv[1:]; make(src, team, role, ids or [k for k in OUT if k.startswith(team)], out)
