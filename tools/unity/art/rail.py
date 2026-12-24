"""Vagões, pórtico, caixa-d'água, cabine, trilhos e kit: modelos próprios nas medidas dos sólidos de Core~/Levels/Arenas.
Coordenadas do jogo (web): Y para cima. Cada material leva o nome de uma superfície, com a tinta: "paintedSteel#34393b". UV em metros.
Uso: lock.sh heavy blender -b --factory-startup --python tools/unity/art/rail.py [-- rail_track]  (só os modelos com esse começo)"""
import json, math, random, sys
from pathlib import Path
import bpy, bmesh
from mathutils import Vector, Matrix

ART = Path(__file__).resolve().parents[3]/'deadlock/Assets/Deadlock/Art'
OUT, MAN = ART/'Models/Built', ART/'Manifest'
LEVELS = 3
SEG = (24, 12, 8)


def V(x, y, z): return Vector((x, -z, y))  # jogo -> Blender (o exportador desfaz)


class Model:
    """Junta peças por nível e material. `top` é o último nível em que a peça aparece."""
    def __init__(s, lod): s.lod, s.bm = lod, {}

    def mesh(s, mat):
        if mat not in s.bm: s.bm[mat] = bmesh.new()
        return s.bm[mat]

    def poly(s, mat, pts, flip=False):
        """Face plana em coordenadas do jogo, com UV projetada pelo eixo dominante da normal."""
        bm = s.mesh(mat); uvl = bm.loops.layers.uv.verify()
        if flip: pts = pts[::-1]
        n = Vector((0, 0, 0))
        for i, a in enumerate(pts): n += Vector(a).cross(Vector(pts[(i+1) % len(pts)]))
        ax = max(range(3), key=lambda k: abs(n[k])); u, v = {0: (2, 1), 1: (0, 2), 2: (0, 1)}[ax]
        f = bm.faces.new([bm.verts.new(V(*p)) for p in pts])
        for loop, p in zip(f.loops, pts): loop[uvl].uv = (p[u], p[v])

    def box(s, mat, x0, y0, z0, x1, y1, z1, top=2, bevel=0.0):
        if s.lod > top: return
        x0, x1 = sorted((x0, x1)); y0, y1 = sorted((y0, y1)); z0, z1 = sorted((z0, z1))
        b = bevel if s.lod == 0 else 0
        b = min(b, (x1-x0)*.3, (y1-y0)*.3, (z1-z0)*.3)
        lo, hi = (x0, y0, z0), (x1, y1, z1)
        if b <= 0:
            for ax in range(3):
                for side in (0, 1):
                    u, v = (ax+1) % 3, (ax+2) % 3
                    pts = []
                    for a, c in ((0, 0), (1, 0), (1, 1), (0, 1)):
                        p = [0, 0, 0]; p[ax] = (lo, hi)[side][ax]; p[u] = (lo, hi)[a][u]; p[v] = (lo, hi)[c][v]; pts.append(tuple(p))
                    s.poly(mat, pts, side == 0)
            return
        # Caixa chanfrada: 6 faces, 12 chanfros e 8 cantos.
        def corner(i, j, k, ax):
            sg = (i, j, k); p = [(lo, hi)[sg[a]][a] for a in range(3)]
            for a in range(3):
                if a != ax: p[a] += b if sg[a] == 0 else -b
            return tuple(p)
        def out(pts):
            c = Vector((x0+x1, y0+y1, z0+z1))/2; n = Vector((0, 0, 0))
            for i, a in enumerate(pts): n += Vector(a).cross(Vector(pts[(i+1) % len(pts)]))
            m = sum((Vector(p) for p in pts), Vector((0, 0, 0)))/len(pts)
            s.poly(mat, pts, n.dot(m-c) < 0)
        for ax in range(3):
            u, v = (ax+1) % 3, (ax+2) % 3
            for side in (0, 1):
                pts = []
                for a, c in ((0, 0), (1, 0), (1, 1), (0, 1)):
                    sg = [0, 0, 0]; sg[ax] = side; sg[u] = a; sg[v] = c; pts.append(corner(*sg, ax))
                out(pts)
        for ax in range(3):
            u, v = (ax+1) % 3, (ax+2) % 3
            for a in (0, 1):
                for c in (0, 1):
                    g0, g1 = [0, 0, 0], [0, 0, 0]; g0[u] = g1[u] = a; g0[v] = g1[v] = c; g1[ax] = 1
                    out([corner(*g0, u), corner(*g1, u), corner(*g1, v), corner(*g0, v)])
        for i in (0, 1):
            for j in (0, 1):
                for k in (0, 1): out([corner(i, j, k, a) for a in range(3)])

    def cyl(s, mat, center, axis, d, length, top=2, seg=None, caps=True, d1=None):
        """Cilindro (ou tronco de cone) em torno de 'x', 'y' ou 'z'."""
        if s.lod > top: return
        n = seg or SEG[s.lod]; ax = 'xyz'.index(axis); u, v = (ax+1) % 3, (ax+2) % 3; bm = s.mesh(mat); uvl = bm.loops.layers.uv.verify()
        r0, r1 = d/2, (d if d1 is None else d1)/2
        def pt(i, r, h):
            a = 2*math.pi*i/n; p = list(center); p[u] += math.cos(a)*r; p[v] += math.sin(a)*r; p[ax] += h; return tuple(p)
        for i in range(n):
            q = [(i, r0, -length/2), (i+1, r0, -length/2), (i+1, r1, length/2), (i, r1, length/2)]
            f = bm.faces.new([bm.verts.new(V(*pt(*c))) for c in q]); f.smooth = True
            for loop, (k, r, h) in zip(f.loops, q): loop[uvl].uv = (k*math.pi*d/n, h)
        if caps:
            for side, r in ((-1, r0), (1, r1)):
                if r <= 0: continue
                pts = [pt(i, r, side*length/2) for i in range(n)]
                s.poly(mat, pts, side < 0)

    def beam(s, mat, a, b, w, top=1):
        """Barra quadrada de a até b."""
        if s.lod > top: return
        a, b = Vector(a), Vector(b); d = (b-a).normalized(); side = d.cross(Vector((0, 1, 0)) if abs(d.y) < .9 else Vector((1, 0, 0))).normalized()*w/2; up = d.cross(side).normalized()*w/2
        ring = [side+up, -side+up, -side-up, side-up]
        for i in range(4):
            p, q = ring[i], ring[(i+1) % 4]; pts = [a+p, a+q, b+q, b+p]
            n = (pts[1]-pts[0]).cross(pts[2]-pts[1]); s.poly(mat, [tuple(x) for x in pts], n.dot(p+q) < 0)


RUST, BLUE, GREEN, OCHRE, TEAL = '9c4a2f', '35586b', '4c6b4a', 'b58a3a', '3d6f73'
CHASSIS, BOGIE, WHEEL, DARK = 'paintedSteel#34393b', 'metalFlat#2b2e30', 'metalFlat#5b5048', 'metalFlat#3a3f41'


def freight(m, kind, ln, tint):
    W, z0, z1 = 2.8, -ln/2, ln/2
    m.box(CHASSIS, -1.3, .85, z0, 1.3, 1.1, z1, bevel=.025)
    for k in (-1, 1):
        t = k*(ln/2-1.6)
        # Truque: miolo escuro (a colisão é um bloco), laterais, rodas com friso e caixas de graxa.
        m.box(BOGIE, -.62, .12, t-1.05, .62, .85, t+1.05)
        for sx in (-1, 1):
            m.box(BOGIE, sx*.92, .46, t-1.1, sx*1.05, .66, t+1.1, bevel=.02)
            m.box(BOGIE, sx*.90, .66, t-.3, sx*1.02, .85, t+.3, top=1)
            for dz in (-.65, .65):
                m.cyl(WHEEL, (sx*.8, .55, t+dz), 'x', .86, .14)
                m.cyl(BOGIE, (sx*.72, .55, t+dz), 'x', .94, .03, top=0)
                m.box(DARK, sx*.99, .44, t+dz-.14, sx*1.09, .68, t+dz+.14, top=0, bevel=.02)
        m.box(DARK, -.15, .82, k*(ln/2), .15, 1.08, k*(ln/2+.5), top=1, bevel=.03)
        for sx in (-1, 1): m.cyl(DARK, (sx*.95, .97, k*(ln/2+.06)), 'z', .3, .12, top=0, seg=12)
    if kind == 'box':
        paint, roof = f'sheet#{tint}', f'sheet#{tint}'
        m.box(paint, -W/2, 1.1, z0+.05, W/2, 3.7, z1-.05, bevel=.03)
        m.box(roof, -(W-.3)/2, 3.7, z0+.1, (W-.3)/2, 3.86, z1-.1, top=1, bevel=.06)
        for k in (-1, 1):
            x = k*(W/2+.04)
            m.box(f'paintedSteel#{tint}', x-.04, 1.2, -1.2, x+.04, 3.5, 1.2, top=1, bevel=.015)
            for yy in (1.2, 3.55): m.box(DARK, k*(W/2+.01), yy-.04, -1.4, k*(W/2+.11), yy+.04, 3.0, top=1)
            m.box('metalFlat#b9b6a8', k*(W/2+.06), 1.95, -.94, k*(W/2+.12), 2.45, -.86, top=0, bevel=.012)
            for z in (-.6, 0, .6): m.box(f'paintedSteel#{tint}', k*(W/2+.07), 1.3, z-.03, k*(W/2+.1), 3.4, z+.03, top=0)
            z = 1.75
            while z < ln/2-.3:
                for sz in (-z, z): m.box(f'paintedSteel#{tint}', k*(W/2-.01), 1.12, sz-.04, k*(W/2+.04), 3.66, sz+.04, top=0)
                z += 1.1
            for sz in (z0+.11, z1-.11): m.box(CHASSIS, k*(W/2-.05), 1.1, sz-.07, k*(W/2+.03), 3.72, sz+.07, top=1, bevel=.02)
        for sz in (z0+.04, z1-.04):
            for y in (1.7, 2.4, 3.1): m.box(f'paintedSteel#{tint}', -1.25, y-.04, sz-.02, 1.25, y+.04, sz+.02, top=0)
        for y in [1.3+i*.35 for i in range(7)]: m.beam('metalFlat#b9b6a8', (W/2-.45, y, z1+.03), (W/2-.1, y, z1+.03), .035, top=0)
    elif kind == 'tank':
        paint = f'paintedSteel#{tint}'; body = ln-.6
        m.cyl(paint, (0, 2.35, 0), 'z', 2.5, body-.36, caps=False)
        for k in (-1, 1):
            m.cyl(paint, (0, 2.35, k*(body/2-.09)), 'z', 2.5 if k < 0 else 2.0, .18, caps=True, d1=2.0 if k < 0 else 2.5)
            for dz in (.12, .36): m.cyl(CHASSIS, (0, 2.35, k*dz*ln/2*2*.5+k*.6), 'z', 2.54, .07, top=0, caps=True)
            m.box('metalFlat#4a4f51', -1.3, 1.0, k*.3*ln-.15, 1.3, 1.3, k*.3*ln+.15, bevel=.03)
            m.box('metalFlat#4a4f51', -.9, 1.3, k*.3*ln-.12, .9, 1.55, k*.3*ln+.12, top=1)
        m.cyl(paint, (0, 3.75, 0), 'y', .8, .5, top=2)
        m.cyl(DARK, (0, 4.02, 0), 'y', .62, .06, top=1)
        m.box('grate#ffffff', -.35, 3.595, z0+.5, .35, 3.645, z1-.5, top=1)
        for k in (-1, 1):
            for z in (z0+.55, 0, z1-.55): m.beam(DARK, (k*.34, 3.45, z), (k*.34, 4.0, z), .04, top=0)
        for sx in (-.22, .22): m.beam(DARK, (sx+1.3, 1.1, .9), (sx+.55, 3.62, .9), .05, top=0)
        for i in range(8): y = 1.3+i*.3; x = 1.3-(y-1.1)*.298; m.beam(DARK, (x-.22, y, .9), (x+.22, y, .9), .035, top=0)
    elif kind == 'hopper':
        paint = f'rustSteel#{tint}'
        for k in (-1, 1):
            m.box(paint, k*W/2-.06, 1.1, z0+.1, k*W/2+.06, 2.75, z1-.1, bevel=.02)
            m.box(paint, -W/2, 1.1, k*(ln/2-.1)-.06, W/2, 2.75, k*(ln/2-.1)+.06, bevel=.02)
            m.box(paint, k*W/2-.08, 2.68, z0+.04, k*W/2+.08, 2.8, z1-.04, top=1, bevel=.02)
        m.box('gravel#9a8f84', -W/2+.1, 1.1, z0+.2, W/2-.1, 2.4, z1-.2, top=2)
        # Carga amontoada por cima do bloco, só de enfeite e abaixo da borda.
        n = max(2, int(ln/1.6))
        for i in range(n):
            z = z0+.5+(ln-1)*(i+.5)/n; m.cyl('gravel#9a8f84', (.25*(-1)**i, 2.52, z), 'y', 1.9, .24, top=1, caps=False, d1=.5, seg=10)
        d = -ln/2+.8
        while d < ln/2:
            for k in (-1, 1): m.box(paint, k*(W/2+.05), 1.1, d-.06, k*(W/2+.13), 2.7, d+.06, top=1, bevel=.012)
            d += 1.4
    else:
        m.box('wood#ffffff', -W/2, 1.09, z0, W/2, 1.17, z1, bevel=.015)
        for k in (-1, 1):
            m.box(CHASSIS, k*1.3, .85, z0, k*1.4, 1.12, z1, bevel=.02)
            z = z0+.6
            while z < z1-.3: m.box(DARK, k*1.4, .92, z-.05, k*1.46, 1.12, z+.05, top=0); z += 1.5


def gantry(m):
    half, h, paint = 5.3, 7.2, 'paintedSteel#c8741e'
    for x in (-half, half):
        for k in (-1, 1):
            m.box(paint, x-.22, 0, k*2-.22, x+.22, h, k*2+.22, bevel=.035)
            m.box(DARK, x-.3, 0, k*2-.34, x+.3, .12, k*2+.34, top=1, bevel=.02)
            for w in (-.17, .17): m.cyl(WHEEL, (x, .3, k*2+w), 'x', .5, .2, top=1, seg=16)
            m.beam(paint, (x, h*.55, k*1.9), (x, h-.1, k*.2), .12, top=1)
        m.box(paint, x-.12, h*.55-.12, -2, x+.12, h*.55+.12, 2, bevel=.02)
        m.box('paintedSteel#3a3f41', x-.25, .1, -2.5, x+.25, .6, 2.5, bevel=.04)
        m.box(paint, x-.3, h, -2.3, x+.3, h+.5, 2.3, bevel=.04)
    for k in (-1, 1):
        m.box(paint, -half-1.6, h, k*.9-.25, half+1.6, h+.9, k*.9+.25, bevel=.05)
        for i in range(12):
            x = -half-1.4+i*(2*half+2.8)/11
            for side in (-.27, .27): m.box('paintedSteel#3a3f41', x-.035, h+.05, k*.9+side-.02, x+.035, h+.85, k*.9+side+.02, top=0)
        m.box(DARK, -half-1.6, h+.9, k*.9-.06, half+1.6, h+.98, k*.9+.06, top=1)
    mx = -half+2*half*.36
    m.box('paintedSteel#3a4246', mx-.9, h+.8, -1.2, mx+.9, h+1.4, 1.2, bevel=.08)
    m.cyl(DARK, (mx, h+1.55, 0), 'z', .35, 1.4, top=0, seg=16)
    for dx in (-.02,): m.box('metalFlat#22262a', mx-.03, h-2.4, -.03, mx+.03, h+.8, .03, top=2)
    m.box('paintedSteel#d9a520', mx-.2, h-2.75, -.15, mx+.2, h-2.25, .15, bevel=.05)
    m.beam(DARK, (mx, h-2.75, 0), (mx, h-3.0, 0), .08, top=1); m.beam(DARK, (mx, h-3.0, 0), (mx+.18, h-2.9, 0), .07, top=1)


def water_tower(m):
    h, leg = 9.5, 'paintedSteel#59626a'
    for kx in (-1, 1):
        for kz in (-1, 1):
            m.box(leg, kx*1.5-.14, 0, kz*1.5-.14, kx*1.5+.14, h, kz*1.5+.14, bevel=.02)
            m.box('concrete#d9d9d6', kx*1.5-.28, 0, kz*1.5-.28, kx*1.5+.28, .16, kz*1.5+.28, top=1, bevel=.03)
    levels = [0]; y = 2.6
    while y < h:
        for k in (-1, 1):
            m.box(leg, -1.5, y-.05, k*1.5-.05, 1.5, y+.05, k*1.5+.05, top=1)
            m.box(leg, k*1.5-.05, y-.05, -1.5, k*1.5+.05, y+.05, 1.5, top=1)
        levels.append(y); y += 2.6
    levels.append(h)
    for a, b in zip(levels, levels[1:]):
        for k in (-1, 1):
            for s in (-1, 1):
                m.beam(leg, (-1.5*s, a+.1, k*1.5), (1.5*s, b-.1, k*1.5), .05, top=0)
                m.beam(leg, (k*1.5, a+.1, -1.5*s), (k*1.5, b-.1, 1.5*s), .05, top=0)
    m.box('grate#ffffff', -2.1, h, -2.1, 2.1, h+.2, 2.1, bevel=.02)
    m.cyl('sheet#8aa0a8', (0, h+1.9, 0), 'y', 4, 3.4)
    m.cyl('paintedSteel#4a5054', (0, h+3.75, 0), 'y', 4.2, .3, d1=4.1)
    m.cyl('paintedSteel#4a5054', (0, h+4.05, 0), 'y', 4.1, .3, top=1, d1=.5)
    m.cyl('paintedSteel#b8432a', (0, h+1.9, 0), 'y', 4.06, .5, caps=False)
    for y in (.45, 2.9): m.cyl(DARK, (0, h+y, 0), 'y', 4.05, .1, top=0, caps=False)
    m.cyl('metalFlat#6d777c', (0, h/2, 0), 'y', .24, h, seg=(12, 8, 6)[m.lod])
    # Guarda-corpo e escada de marinheiro.
    for k in (-1, 1):
        m.beam(leg, (-2.08, h+1.2, k*2.08), (2.08, h+1.2, k*2.08), .05, top=1); m.beam(leg, (k*2.08, h+1.2, -2.08), (k*2.08, h+1.2, 2.08), .05, top=1)
        for i in range(5):
            t = -2.08+i*1.04
            m.beam(leg, (t, h+.2, k*2.08), (t, h+1.2, k*2.08), .04, top=0)
            if 0 < i < 4: m.beam(leg, (k*2.08, h+.2, t), (k*2.08, h+1.2, t), .04, top=0)
    for sx in (-.22, .22): m.beam(leg, (sx, 0, -1.62), (sx, h, -1.62), .05, top=1)
    y = .3
    while y < h: m.beam(leg, (-.22, y, -1.62), (.22, y, -1.62), .03, top=0); y += .3


def wall(m, mat, x0, z0, x1, z1, y, h, t, gaps):
    """Parede com vãos, como LevelBuilder.Wall."""
    along = abs(x1-x0) >= abs(z1-z0); ln = abs(x1-x0) if along else abs(z1-z0); start = min(x0, x1) if along else min(z0, z1)
    def seg(a, b, ya, yb):
        if b-a < .01 or yb-ya < .01: return
        if along: m.box(mat, start+a, y+ya, z0-t/2, start+b, y+yb, z0+t/2)
        else: m.box(mat, x0-t/2, y+ya, start+a, x0+t/2, y+yb, start+b)
    cur = 0
    for a, b, ya, yb in sorted(gaps):
        seg(cur, a, 0, h); seg(a, b, 0, ya); seg(a, b, yb, h); cur = b
        # Moldura rente ao vão, por fora da parede.
        for s in (-1, 1):
            face = (z0 if along else x0)+s*(t/2+.012)
            bars = [(a-.07, ya, a, yb), (b, ya, b+.07, yb), (a-.07, yb, b+.07, yb+.07)] + ([(a-.07, ya-.07, b+.07, ya)] if ya > 0 else [])
            for p, q, r, v in bars:
                if along: m.box(DARK, start+p, y+q, face-.012, start+r, y+v, face+.012, top=0)
                else: m.box(DARK, face-.012, y+q, start+p, face+.012, y+v, start+r, top=0)
    seg(cur, ln, 0, h)


def signal_cabin(m):
    """Origem em (-36.2, 0, -18.8): base cega de tijolo, laje, sala de tábuas com três janelas e o vão da porta, e o telhado."""
    M, t, mat = 4.6, .18, 'wood#c9d2c4'
    m.box('brick#f4ece6', -2.2, 0, -2.2, 2.2, M-.25, 2.2, bevel=.03)
    m.box('concrete#d9d9d6', -2.24, 0, -2.24, 2.24, .3, 2.24, top=1, bevel=.02)
    m.box('wood#ffffff', -2.4, M-.25, -2.4, 2.4, M, 2.4, bevel=.025)
    x0, x1, z0, z1 = -2.1, 2.1, -2.1, 2.1
    wall(m, mat, x0-t/2, z0, x1+t/2, z0, M, 2.7, t, [(1+t/2, 3.2+t/2, 1, 2.2)])
    wall(m, mat, x0-t/2, z1, x1+t/2, z1, M, 2.7, t, [(.5+t/2, 3.7+t/2, 1.05, 2.2)])
    wall(m, mat, x0, z0+t/2, x0, z1-t/2, M, 2.7, t, [(1-t/2, 3.2-t/2, 1.05, 2.2)])
    wall(m, mat, x1, z0+t/2, x1, z1-t/2, M, 2.7, t, [(1.4-t/2, 3.1-t/2, 0, 2.2)])
    for x in (-2.19, 2.19):
        for z in (-2.19, 2.19): m.box('paintedSteel#3d6f73', x-.05, M, z-.05, x+.05, M+2.7, z+.05, top=1, bevel=.01)
    m.box(f'sheet#{TEAL}', -2.7, M+2.7, -2.7, 2.7, M+2.95, 2.7, bevel=.04)
    for k in (-1, 1):
        m.box('paintedSteel#2e5254', -2.72, M+2.66, k*2.7-.03, 2.72, M+2.78, k*2.7+.03, top=1)
        m.box('paintedSteel#2e5254', k*2.7-.03, M+2.66, -2.72, k*2.7+.03, M+2.78, 2.72, top=1)
        for z in (-1.8, -.6, .6, 1.8): m.beam('wood#ffffff', (k*2.2, M-.9, z), (k*2.38, M-.27, z), .1, top=0)
    for y in (1.2, 2.2, 3.2): m.box(DARK, -1.4, y, 2.2, -.6, y+.05, 2.24, top=0)


RAIL = [(-.066, .05), (-.066, .058), (-.02, .07), (-.009, .078), (-.009, .108), (-.034, .118), (-.035, .14), (-.027, .15),
        (.027, .15), (.035, .14), (.034, .118), (.009, .108), (.009, .078), (.02, .07), (.066, .058), (.066, .05)]
OLD_IRON, WORN = 'rustSteel#7a5240', 'metalFlat#c4c1ba'


def turn(m, mat, n, c, yaw):
    """Gira em torno de c os vértices do material criados depois do n-ésimo."""
    bm = m.mesh(mat); o = V(*c); r = Matrix.Rotation(yaw, 3, 'Z')
    for v in list(bm.verts)[n:]: v.co = o + r @ (v.co-o)


def track(m, ln):
    """Linha rente ao chão, com origem no meio: lastro de brita, dormentes a cada 0,8 m a partir de z0 + 0,4 e dois trilhos de perfil real.
    Passo, bitola e altura são os sólidos de ArenaKit.TrackParts."""
    rng = random.Random(round(ln*10)); z0, z1 = -ln/2, ln/2
    # Lastro: calombo baixo de borda irregular, que entra no piso.
    xs, step = ((-1.75, -1.45, -1.1, -.8, -.4, 0, .4, .8, 1.1, 1.45, 1.75), .28) if m.lod == 0 else ((-1.75, -1.35, 0, 1.35, 1.75), 1.6) if m.lod == 1 else ((-1.7, -1.35, 1.35, 1.7), ln)
    n = max(1, round(ln/step)); rows = []
    for i in range(n+1):
        z = z0+ln*i/n; row = []
        for j, x in enumerate(xs):
            edge = j in (0, len(xs)-1); rough = .013 if m.lod == 0 else 0
            row.append((x+(rng.uniform(-.13, .13) if edge and m.lod == 0 else 0), -.012 if edge else .03+rng.uniform(-rough, rough), z+(rng.uniform(-.06, .06) if m.lod == 0 and 0 < i < n else 0)))
        rows.append(row)
    for p, q in zip(rows, rows[1:]):
        for j in range(len(xs)-1):
            m.poly('gravel#b9b2a8', [p[j], q[j], q[j+1]]); m.poly('gravel#b9b2a8', [p[j], q[j+1], p[j+1]])
    if m.lod == 0:
        for _ in range(int(ln*9)):
            # Pedra solta: octaedro torto.
            x, z, r = rng.uniform(-1.8, 1.8), rng.uniform(z0+.1, z1-.1), rng.uniform(.018, .038); y = .035 if abs(x) < 1.4 else .008
            q = [(x+dx*r*rng.uniform(.7, 1.3), y+dy*r*rng.uniform(.5, .9), z+dz*r*rng.uniform(.7, 1.3)) for dx, dy, dz in ((1, 0, 0), (0, 0, 1), (-1, 0, 0), (0, 0, -1), (0, 1, 0))]
            for i in range(4): m.poly(rng.choice(('gravel#cfc8bd', 'gravel#8f887e')), [q[4], q[(i+1) % 4], q[i]])
    z = z0+.4
    while z < z1-1e-6:
        wood = rng.choice(('woodDark#a8988a', 'woodDark#8a7b6f', 'wood#6f6156')); w, h, yaw = rng.uniform(.115, .135), rng.uniform(.046, .056), rng.uniform(-.02, .02)
        if m.lod == 2: m.poly(wood, [(-1.25, .05, z-.13), (-1.25, .05, z+.13), (1.25, .05, z+.13), (1.25, .05, z-.13)])
        else:
            k = len(m.mesh(wood).verts); m.box(wood, -1.25+rng.uniform(-.04, .04), -.01, z-w, 1.25+rng.uniform(-.04, .04), h, z+w, bevel=.014); turn(m, wood, k, (0, 0, z), yaw)
        if m.lod == 0:
            for r in (-.8, .8):
                # Placa de apoio, com duas garras parafusadas de cada lado do trilho.
                m.box(OLD_IRON, r-.16, .05, z-.085, r+.16, .064, z+.085, bevel=.003)
                for s in (-1, 1):
                    m.box(OLD_IRON, r+s*.05, .062, z-.03, r+s*.115, .08, z+.03, bevel=.004)
                    m.cyl(OLD_IRON, (r+s*.1, .087, z), 'y', .034, .018, seg=6)
        z += .8
    prof = RAIL if m.lod == 0 else [(-.05, .05), (-.035, .15), (.035, .15), (.05, .05)]
    for r in (-.8, .8):
        for (x0, y0), (x1, y1) in zip(prof, prof[1:]):
            # Só o topo é polido pela roda; o resto fica com ferrugem.
            m.poly(WORN if y0 == y1 == .15 else OLD_IRON, [(r+x0, y0, z0), (r+x0, y0, z1), (r+x1, y1, z1), (r+x1, y1, z0)])
        for e, z in ((True, z0), (False, z1)): m.poly(OLD_IRON, [(r+x, y, z) for x, y in prof], e)
        if m.lod: continue
        j = z0+4.8+(.8 if r > 0 else 0)
        while j < z1-1:
            # Emenda: fresta, talas e quatro parafusos.
            m.box('flat#17120f', r-.028, .146, j-.004, r+.028, .1506, j+.004)
            for s in (-1, 1):
                m.box(OLD_IRON, r+s*.009, .078, j-.27, r+s*.026, .108, j+.27, bevel=.003)
                for d in (-.2, -.08, .08, .2): m.cyl(OLD_IRON, (r+s*.032, .093, j+d), 'x', .026, .014, seg=6)
            j += 12


def kit(m):
    """Estojo de desarme: bolsa de lona com alicate, cabos e fecho."""
    m.box('flat#6b7350', -.14, 0, -.09, .14, .07, .09, bevel=.022)
    m.box('flat#565d40', -.145, .058, -.095, .145, .084, .095, bevel=.012)
    for x in (-.075, .075): m.box('flat#2e3226', x-.014, 0, -.098, x+.014, .088, .098, top=1, bevel=.004); m.box('metalFlat#b9b6a8', x-.018, .03, .094, x+.018, .055, .104, top=0, bevel=.004)
    for x, c in ((-.05, 'b5432a'), (-.035, 'b5432a')): m.beam(f'flat#{c}', (x, .09, -.05), (x+.05, .1, .055), .009, top=1)
    m.beam('metalFlat#9aa0a2', (.02, .09, -.02), (.11, .09, .03), .012, top=1)
    m.beam('flat#e6b93c', (.05, .093, -.06), (.085, .093, -.02), .016, top=1)


FREIGHT = [('hopper', 8, RUST), ('box', 10, RUST), ('box', 13, '7d7f55'), ('tank', 9.6, 'b9bdb6'), ('box', 12, GREEN), ('hopper', 9, OCHRE), ('box', 11, BLUE), ('tank', 9, '8f9a8c'),
           ('flat', 10, 'ffffff'), ('hopper', 12, RUST), ('box', 9, RUST), ('flat', 9, 'ffffff')]
TRACKS = (16.5, 16.6, 17.2, 57.1, 58.1)


def export(rid, draw, levels=LEVELS, extra=()):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    tris, mats = [], {}
    def add(name, m):
        n = 0
        for mat, bm in m.bm.items():
            bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
        me = bpy.data.meshes.new(name); total = bmesh.new(); uvt = total.loops.layers.uv.verify()
        for i, (mat, bm) in enumerate(m.bm.items()):
            if mat not in mats: mats[mat] = bpy.data.materials.new(mat)
            me.materials.append(mats[mat]); uv = bm.loops.layers.uv.verify()
            for f in bm.faces:
                q = total.faces.new([total.verts.new(v.co) for v in f.verts]); q.material_index = i; q.smooth = f.smooth; n += len(f.verts)-2
                for a, b in zip(q.loops, f.loops): a[uvt].uv = b[uv].uv
            bm.free()
        bmesh.ops.triangulate(total, faces=total.faces[:]); total.to_mesh(me); total.free()
        o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); return n
    for lod in range(levels):
        m = Model(lod); draw(m); tris.append(add(f'{rid}_LOD{lod}' if levels > 1 else rid, m))
    for name, f in extra:
        m = Model(0); f(m); add(name, m)
    OUT.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=str(OUT/f'{rid}.glb'), export_format='GLB', export_yup=True, export_tangents=True, export_materials='EXPORT', export_apply=False)
    print(rid, tris, flush=True)
    return {'id': rid, 'model': f'Models/Built/{rid}.glb', 'tris': tris, 'materials': sorted(mats), 'levels': levels}


ONLY = sys.argv[sys.argv.index('--')+1] if '--' in sys.argv else ''
WAS = json.loads((MAN/'built.json').read_text('utf8'))['items']
_export = export


def export(rid, *a):
    if rid.startswith(ONLY): return _export(rid, *a)
    return next(i for i in WAS if i['id'] == rid)


items = []
for kind, ln, tint in FREIGHT:
    items.append(export(f'wagon_{kind}_{round(ln*10):03d}_{tint}', lambda m: freight(m, kind, ln, tint)))
for ln in TRACKS: items.append(export(f'rail_track_{round(ln*10):03d}', lambda m: track(m, ln)))
items.append(export('gantry', gantry))
items.append(export('water_tower', water_tower))
items.append(export('signal_cabin', signal_cabin))
items.append(export('kit', kit, 2))
# A carga é do bomb.py: a entrada dela fica como está.
items += [i for i in WAS if i['id'] == 'bomb']
(MAN/'built.json').write_text(json.dumps({'items': items}, indent=0), 'utf8')
