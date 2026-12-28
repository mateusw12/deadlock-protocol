"""Acessórios de arma (objeto de jogo, fictício: só aparência). Modelos e texturas próprios.
Coordenadas do jogo (web): cano para -Z, Y para cima. A origem é o ponto de encaixe na arma: boca do cano, topo do trilho, base do guarda-mão ou lado direito dele.
Nós: a peça e, conforme o tipo, `muzzle` (boca nova) ou `eye` (centro da mira).
Uso: python tools/unity/art/attachments.py tex && lock.sh heavy blender -b --factory-startup --python tools/unity/art/attachments.py [-- foto.png] && python tools/unity/art/attachments.py world"""
import json, math, sys
from pathlib import Path

ART = Path(__file__).resolve().parents[3]/'deadlock/Assets/Deadlock/Art'
TEX, OUT, MAN = ART/'Textures/Props', ART/'Models/Built/attachments', ART/'Manifest/built.json'
W = 1024
# Quatro acabamentos, um por quadrante, e a versão gasta de cada um numa faixa: é ela que cobre os chanfros.
SKIN = {'anod': (0, 0), 'steel': (1, 0), 'poly': (0, 1), 'rubber': (1, 1)}
CELL, BAND = 512, 64
# Metros cobertos por um quadrante.
SPAN = .2


def textures():
    import numpy as np
    from PIL import Image, ImageDraw
    rng = np.random.default_rng(5)
    col = np.zeros((W, W, 3), np.float32); hgt = np.zeros((W, W), np.float32); met = np.zeros((W, W), np.float32); smo = np.zeros((W, W), np.float32)

    def noise(cell, n=CELL):
        a = rng.random((n//cell+1, n//cell+1)).astype(np.float32); return np.asarray(Image.fromarray(a, 'F').resize((n, n), Image.BICUBIC))-.5

    def scratches(count, light):
        im = Image.new('L', (CELL*2, CELL*2), 0); d = ImageDraw.Draw(im)
        for _ in range(count):
            x, y = rng.random(2)*CELL*2; a = rng.normal(0, .35)+(0 if rng.random() < .7 else 1.5); l = 14+rng.random()**2*150; d.line((x, y, x+math.cos(a)*l, y+math.sin(a)*l), fill=int(light*(.3+.7*rng.random())), width=1+(rng.random() < .25))
        return np.asarray(im.resize((CELL, CELL), Image.LANCZOS), np.float32)/255

    def fill(name, rgb, worn, metal, smooth, grain, bump, marks):
        i, j = SKIN[name]; s = np.s_[j*CELL:(j+1)*CELL, i*CELL:(i+1)*CELL]
        big, mid, fine = noise(128), noise(24), noise(2); dirt = np.clip(noise(64)+mid*.6, 0, 1); mark = scratches(marks, 210)
        c = np.array(rgb, np.float32)*(1+big[..., None]*.18+mid[..., None]*.1+fine[..., None]*grain); w = np.array(worn, np.float32)
        c = c*(1-mark[..., None]*.55)+w*mark[..., None]*.55; c = c*(1-dirt[..., None]*.35)+np.array((52, 46, 38), np.float32)*dirt[..., None]*.35
        h = fine*bump+mid*.15-mark*.5; sm = smooth+big*.12+fine*.05-dirt*.25+mark*.08; me = np.full((CELL, CELL), metal, np.float32)
        # Faixa gasta: a pintura some em manchas e aparece o metal (ou o plástico claro).
        b = np.clip(.4+noise(20)*1.3+noise(5)*.7, 0, 1)[:BAND, :, None]; c[:BAND] = c[:BAND]*(1-b)+w*b; sm[:BAND] += .1*b[..., 0]
        if metal > 0: me[:BAND] = np.maximum(me[:BAND], b[..., 0]*.95)
        col[s], hgt[s], met[s], smo[s] = c, h, me, sm

    fill('anod', (30, 31, 33), (88, 89, 92), .55, .48, .13, .3, 150)
    fill('steel', (74, 74, 76), (138, 138, 141), .95, .6, .06, .15, 170)
    fill('poly', (34, 34, 33), (72, 71, 68), 0, .34, .22, 1.1, 60)
    fill('rubber', (22, 22, 22), (40, 40, 39), 0, .16, .12, .8, 20)
    gy, gx = np.gradient(hgt); n = np.dstack((-gx*1.1, gy*1.1, np.ones_like(gx))); n /= np.linalg.norm(n, axis=2, keepdims=True)
    Image.fromarray(np.clip(col, 0, 255).astype(np.uint8)).save(TEX/'dl_attach_c.jpg', quality=94); Image.fromarray((n*127.5+127.5).astype(np.uint8)).save(TEX/'dl_attach_n.jpg', quality=95)
    Image.fromarray((np.dstack((met, np.ones_like(met), np.full_like(met, .5), np.clip(smo, 0, 1)))*255).astype(np.uint8), 'RGBA').save(TEX/'dl_attach_m.png', optimize=True); print('texturas ok')


def model(photo):
    import bpy, bmesh
    from mathutils import Vector
    V = lambda p: Vector((p[0], -p[2], p[1]))

    class Mesh:
        """Peças somadas por material: gun (texturas), glass, glow e coated (lente de luneta, opaca e espelhada)."""
        def __init__(s): s.bm = bmesh.new(); s.lay = s.bm.loops.layers.uv.new('UVMap'); s.slot = 0

        def face(s, pts, uvs, out):
            n = Vector((0, 0, 0))
            for i, a in enumerate(pts): n += Vector(a).cross(Vector(pts[(i+1) % len(pts)]))
            if n.length < 1e-12: return
            if n.dot(Vector(out)) < 0: pts, uvs = pts[::-1], uvs[::-1]
            f = s.bm.faces.new([s.bm.verts.new(V(p)) for p in pts]); f.smooth = True; f.material_index = s.slot
            for loop, t in zip(f.loops, uvs): loop[s.lay].uv = t

        def uv(s, skin, u, v, worn=False):
            """u e v em metros; o que passar do quadrante volta pelo outro lado, em espelho."""
            i, j = SKIN[skin]; tri = lambda t: abs((t/SPAN) % 2-1); a = 4+tri(u)*(CELL-8)
            b = 4+tri(v)*(BAND-8) if worn else BAND+4+tri(v)*(CELL-BAND-8)
            return ((i*CELL+a)/W, 1-(j*CELL+b)/W)

        def box(s, c, size, skin='anod', bevel=.0008, tilt=0):
            """Caixa com chanfro gasto; `tilt` gira em torno do X, em graus."""
            tmp = bmesh.new(); bmesh.ops.create_cube(tmp, size=1); bmesh.ops.scale(tmp, vec=size, verts=tmp.verts); b = min(bevel, min(size)*.3); cut = set()
            if b > 0: cut = set(bmesh.ops.bevel(tmp, geom=tmp.edges[:]+tmp.verts[:], offset=b, segments=1, affect='EDGES')['faces'])
            tmp.normal_update(); ca, sa = math.cos(math.radians(tilt)), math.sin(math.radians(tilt)); turn = lambda p: (p[0], p[1]*ca-p[2]*sa, p[1]*sa+p[2]*ca)
            for f in tmp.faces:
                n = f.normal; ax = max(range(3), key=lambda k: abs(n[k])); u, v = {0: (2, 1), 1: (0, 2), 2: (0, 1)}[ax]; worn = f in cut
                s.face([tuple(c[i]+turn(p.co)[i] for i in range(3)) for p in f.verts], [s.uv(skin, p.co[u]+c[u]+c[0]*3, p.co[v]+c[v]+c[2]*2, worn) for p in f.verts], turn(n))
            tmp.free()

        def lathe(s, prof, skin='anod', sides=28, at=(0, 0), axis='z', closed=False, wear=.0016, inner=False):
            """Torno: `prof` é [(z, raio)]; trechos inclinados e curtos são chanfro gasto. `at` desloca o eixo."""
            P = prof+[prof[0]] if closed else prof; along = 0
            def pt(z, r, k): a = 2*math.pi*k/sides; x, y = at[0]+r*math.cos(a), at[1]+r*math.sin(a); return (x, y, z) if axis == 'z' else (z, y, x) if axis == 'x' else (x, z, y)
            for (z0, r0), (z1, r1) in zip(P, P[1:]):
                d = math.hypot(z1-z0, r1-r0); worn = d < wear and abs(z1-z0) > 1e-6 and abs(r1-r0) > 1e-6
                for k in range(sides):
                    q = [pt(z0, r0, k), pt(z0, r0, k+1), pt(z1, r1, k+1), pt(z1, r1, k)]; q = [p for i, p in enumerate(q) if i == 0 or (Vector(p)-Vector(q[i-1])).length > 1e-7]
                    if len(q) > 3 and (Vector(q[0])-Vector(q[-1])).length < 1e-7: q.pop()
                    # A normal é a do perfil: sentido horário por fora.
                    a = 2*math.pi*(k+.5)/sides; nz, nr = -(r1-r0), (z1-z0); L = math.hypot(nz, nr) or 1; nz, nr = nz/L, nr/L
                    o = (nr*math.cos(a), nr*math.sin(a), nz); o = o if axis == 'z' else (o[2], o[1], o[0]) if axis == 'x' else (o[0], o[2], o[1])
                    rr = max(r0, r1); u = lambda kk: 2*math.pi*rr*kk/sides; full = [(u(k), along), (u(k+1), along), (u(k+1), along+d), (u(k), along+d)]
                    if len(q) == 3: full = full[:3] if r1 > 1e-7 else [full[0], full[1], full[2]]
                    s.face(q, [s.uv(skin, a_, b_, worn) for a_, b_ in full], o)
                along += d

        def rail(s, y, z0, z1, skin='anod'):
            """Garra que abraça o trilho, com o parafuso do lado."""
            s.box((0, y+.0035, (z0+z1)/2), (.024, .007, abs(z1-z0)), skin, .001); zc = (z0+z1)/2
            for x in (-1, 1): s.box((x*.0125, y+.0005, zc), (.004, .009, abs(z1-z0)*.82), skin, .0009)
            for z in ((zc-.011, zc+.011) if abs(z1-z0) > .04 else (zc,)): s.lathe([(.0142, 0), (.0142, .0036), (.0168, .0036), (.0174, .003), (.0174, 0)][::-1], 'steel', 12, (z, y+.001), 'x')

    def outer(*p): return list(p)
    # Convenção do torno: de +Z para -Z o lado de fora fica para fora; inverter o perfil vira a face.
    def cyl(m, z0, z1, r, skin='anod', c=.0008, sides=28, **k):
        a, b = min(z0, z1), max(z0, z1); m.lathe([(a, 0), (a, r-c), (a+c, r), (b-c, r), (b, r-c), (b, 0)], skin, sides, **k)
    def tube(m, z0, z1, r, ri, skin='anod', c=.0008, sides=28, **k):
        a, b = min(z0, z1), max(z0, z1); m.lathe([(a, ri), (a, r-c), (a+c, r), (b-c, r), (b, r-c), (b, ri)], skin, sides, closed=True, **k)

    def dark(m, c, size): m.box(c, size, 'rubber', 0)

    # ---- boca do cano
    def silencer(m):
        r = .0178
        m.lathe([(-.168, .0052), (-.168, .0145), (-.1664, .0162), (-.150, .0162), (-.1492, .017), (-.1484, r), (-.034, r), (-.0332, .017), (-.0325, .0164), (-.0295, .0164), (-.0288, .0172), (-.028, .018), (-.006, .018), (-.0048, .0168), (.004, .0135), (.004, 0)], 'anod', 36)
        tube(m, -.168, -.156, .0068, .0046, 'steel', .0005, 20); m.lathe([(-.157, .0052), (-.157, 0)][::-1], 'rubber', 20)
        for k in range(18):
            a = 2*math.pi*k/18; m.lathe([(-.026, 0), (-.026, .0012), (-.009, .0012), (-.009, 0)], 'anod', 5, (.0179*math.cos(a), .0179*math.sin(a)))
        for z in (-.062, -.064, -.118, -.12): tube(m, z, z-.0008, r+.00025, r-.001, 'steel', .0002, 36)
        return -.168

    def compensator(m):
        m.lathe([(-.06, .0055), (-.06, .0118), (-.0588, .013), (-.012, .013), (-.0108, .0118), (-.009, .0118), (-.0082, .0126), (.003, .0126), (.004, .0116), (.004, 0)], 'steel', 28); m.lathe([(-.05, .0055), (-.05, 0)][::-1], 'rubber', 20)
        for z in (-.02, -.032, -.044):
            for x in (-1, 1): dark(m, (x*.0112, .0015, z), (.0042, .0125, .0062))
            dark(m, (0, .0112, z), (.0062, .0042, .0036))
        for x in (-.0045, .0045): m.box((x, .0118, -.054), (.0032, .003, .008), 'steel', .0006)
        return -.06

    def flash_hider(m):
        m.lathe([(-.014, 0), (-.014, .0105), (-.013, .0112), (-.006, .0112), (-.0052, .0118), (.003, .0118), (.004, .0108), (.004, 0)], 'steel', 24)
        for k in range(4):
            a0 = math.pi/2*k+math.pi/4
            for t in range(5):
                a = a0+(t-2)*.21; rr = .0088; c = (rr*math.cos(a), rr*math.sin(a))
                m.lathe([(-.056+abs(t-2)*.001, 0), (-.056+abs(t-2)*.001, .0014), (-.0545, .0022), (-.012, .0022), (-.012, 0)], 'steel', 8, c)
        m.lathe([(-.0141, .006), (-.0141, 0)][::-1], 'rubber', 16)
        return -.056

    def long_barrel(m):
        m.lathe([(-.15, .0052), (-.15, .0095), (-.1488, .0108), (-.132, .0108), (-.131, .0098), (-.13, .0088), (-.026, .0092), (-.025, .0104), (-.024, .0118), (-.003, .0118), (-.002, .0112), (.004, .0112), (.004, 0)], 'steel', 28); m.lathe([(-.142, .0052), (-.142, 0)][::-1], 'rubber', 18)
        for k in range(6):
            a = math.pi/3*k; m.lathe([(-.122, 0), (-.122, .0016), (-.034, .0016), (-.034, 0)], 'anod', 6, (.0082*math.cos(a), .0082*math.sin(a)))
        return -.15

    # ---- miras, sobre o trilho; devolvem o centro da mira (y, z)
    def lens(m, y, z, r, sides=24):
        m.slot = 1; m.lathe([(z, r), (z, 0)][::-1], 'steel', sides, (0, y)); m.slot = 0

    def dot(m, y, z, r):
        m.slot = 2; m.lathe([(z, r), (z, 0)], 'steel', 16, (0, y)); m.slot = 0

    def ring(m, y, z, r, w):
        m.slot = 2; m.lathe([(z, r+w), (z, r)], 'steel', 48, (0, y)); m.slot = 0

    def red_dot(m):
        y = .03; m.rail(0, -.018, .018)
        m.box((0, .0105, 0), (.017, .009, .03), 'anod', .001)
        tube(m, -.031, .031, .0168, .0138, 'anod', .001, 64, at=(0, y)); tube(m, -.034, -.0305, .0176, .0142, 'anod', .0008, 64, at=(0, y)); tube(m, .0305, .034, .0176, .0142, 'anod', .0008, 64, at=(0, y))
        cyl(m, .0155, .0245, .0072, 'anod', .0008, 20, at=(-.004, y), axis='x'); cyl(m, .0245, .0262, .0058, 'steel', .0004, 20, at=(-.004, y), axis='x')
        cyl(m, y+.0155, y+.0215, .0056, 'anod', .0007, 18, at=(0, -.006), axis='y')
        lens(m, y, -.028, .0141, 48); dot(m, y, -.012, .0003)
        return y, .034

    def holo(m):
        y = .029; m.rail(0, -.026, .026)
        m.box((0, .0105, .002), (.03, .009, .062), 'anod', .0014); m.box((0, .0115, .024), (.0295, .012, .02), 'poly', .0016)
        for x in (-1, 1):
            m.box((x*.0165, y+.001, -.012), (.003, .036, .036), 'anod', .001); m.box((x*.0168, y-.007, .012), (.0026, .018, .016), 'anod', .0009, -28)
            m.lathe([(x*.0182, 0), (x*.0182, .0022), (x*.0193, .0022), (x*.0193, 0)][::x*-1], 'steel', 10, (-.012, y-.012), 'x')
        m.box((0, y+.0198, -.012), (.036, .0032, .036), 'anod', .001)
        for z in (.018, .024, .030): m.box((0, .0184, z), (.008, .0016, .0036), 'rubber', .0004)
        m.slot = 1; m.box((0, y+.0012, -.012), (.0296, .033, .0008), 'steel', 0); m.slot = 0
        ring(m, y+.001, -.0105, .0046, .00032); dot(m, y+.001, -.0105, .00036)
        return y+.001, .034

    def coated(m, y, z, r, bulge):
        """Lente tratada, um pouco abaulada: o reflexo anda pela superfície."""
        m.slot = 3; m.lathe([(z, r), (z+bulge*.6, r*.72), (z+bulge*.9, r*.4), (z+bulge, 0)][::1 if bulge > 0 else -1], 'steel', 48, (0, y)); m.slot = 0

    def scope(m, long, rf, rb, y, power):
        """Luneta fechada pelas lentes. No olho o HUD desenha a imagem, então não há o que ver por dentro."""
        zf, zb = -long*.56, long*.44; m.rail(0, -.028, .028); t = .0185
        body = [(zf, rf-.002), (zf, rf-.0008), (zf+.0008, rf), (zf+.022, rf), (zf+.034, t), (zb-.034, t), (zb-.026, rb), (zb-.0008, rb), (zb, rb-.0008), (zb, rb-.0022)]
        m.lathe(body, 'anod', 64, (0, y))
        # Só o rebaixo de cada boca, até a lente.
        m.lathe([(zb, rb-.0022), (zb-.008, rb-.0032)], 'rubber', 64, (0, y)); m.lathe([(zf+.008, rf-.003), (zf, rf-.002)], 'rubber', 64, (0, y))
        coated(m, y, zb-.0062, rb-.0031, .0022); coated(m, y, zf+.0064, rf-.0029, -.0026)
        for z in (-.017, .017):
            tube(m, z-.006, z+.006, t+.0032, t-.0005, 'anod', .0008, 48, at=(0, y)); m.box((0, (.006+y-t)/2, z), (.013, y-t-.004, .012), 'anod', .001)
            # Orelha do anel com os dois parafusos.
            for x in (-1, 1):
                m.box((x*(t+.0036), y, z), (.0042, .009, .0112), 'anod', .0008)
                for dz in (-.0031, .0031):
                    cyl(m, y+.0043, y+.0062, .0019, 'steel', .0004, 12, at=(x*(t+.0036), z+dz), axis='y'); dark(m, (x*(t+.0036), y+.0063, z+dz), (.0017, .0003, .0005))
        # Torres de ajuste: base gravada, tampa serrilhada e fenda.
        for axis, at in (('y', (0, 0)), ('x', (0, y))):
            o = y+t if axis == 'y' else t
            cyl(m, o-.001, o+.0042, .0082, 'anod', .0007, 32, at=at, axis=axis); cyl(m, o+.0042, o+.0105, .0069, 'anod', .0008, 32, at=at, axis=axis); cyl(m, o+.0105, o+.0112, .0045, 'steel', .0003, 24, at=at, axis=axis)
            for k in range(28):
                a = 2*math.pi*k/28; m.lathe([(o+.0047, 0), (o+.0047, .00048), (o+.01, .00048), (o+.01, 0)], 'anod', 4, (at[0]+.0069*math.cos(a), at[1]+.0069*math.sin(a)), axis)
            for k in range(16):
                a = 2*math.pi*k/16; h = .0026 if k % 4 == 0 else .0015; m.lathe([(o+.0036-h, 0), (o+.0036-h, .00022), (o+.0036, .00022), (o+.0036, 0)], 'steel', 4, (at[0]+.00822*math.cos(a), at[1]+.00822*math.sin(a)), axis)
        dark(m, (0, y+t+.01135, 0), (.0062, .0003, .001)); dark(m, (t+.01135, y, 0), (.0003, .0062, .001))
        # Ocular: borracha e anel serrilhado com as marcas.
        tube(m, zb-.012, zb-.001, rb+.0012, rb-.001, 'rubber', .001, 64, at=(0, y))
        tube(m, zb-.024, zb-.015, rb+.0009, rb-.001, 'anod', .0006, 64, at=(0, y))
        for k in range(36):
            a = 2*math.pi*k/36; m.lathe([(zb-.023, 0), (zb-.023, .0006), (zb-.016, .0006), (zb-.016, 0)], 'anod', 4, ((rb+.0009)*math.cos(a), y+(rb+.0009)*math.sin(a)))
        for k in range(-4, 5):
            a = math.pi/2+k*.16; h = .0034 if k % 2 == 0 else .002; m.lathe([(zb-.031, 0), (zb-.031, .00024), (zb-.031+h, .00024), (zb-.031+h, 0)], 'steel', 4, ((rb-.0001)*math.cos(a), y+(rb-.0001)*math.sin(a)))
        # Anel de acabamento atrás da objetiva.
        tube(m, zf+.02, zf+.0222, rf+.0004, rf-.001, 'steel', .0003, 64, at=(0, y))
        return y, zb

    # ---- embaixo do guarda-mão
    def vertical_grip(m):
        m.box((0, -.0045, 0), (.026, .009, .05), 'poly', .0014)
        m.lathe([(-.086, 0), (-.086, .0125), (-.0835, .0148), (-.072, .0152), (-.05, .0138), (-.028, .0142), (-.012, .0162), (-.006, .0165), (-.006, 0)], 'poly', 28, axis='y', wear=.004)
        for y in range(7): tube(m, -.026-y*.0068, -.0285-y*.0068, .0151, .0125, 'rubber', .0006, 28, axis='y')
        cyl(m, .0125, .0165, .004, 'steel', .0004, 12, at=(0, -.004), axis='x')

    def angled_grip(m):
        m.box((0, -.004, 0), (.025, .008, .094), 'poly', .0014); m.box((0, -.0205, -.006), (.0225, .0135, .078), 'poly', .003, 24)
        m.box((0, -.0225, .0345), (.0225, .031, .013), 'poly', .0028, -8)
        ca, sa = math.cos(math.radians(24)), math.sin(math.radians(24))
        for k in range(6): d, s = -.0068, -.028+k*.0104; m.box((0, -.0205+d*ca-s*sa, -.006+d*sa+s*ca), (.0232, .0016, .0034), 'rubber', .0005, 24)

    def bipod(m):
        m.box((0, -.006, 0), (.028, .012, .034), 'anod', .0012); cyl(m, -.021, .021, .0052, 'steel', .0006, 16, at=(0, -.01), axis='x')
        # Recolhido para a frente, ao longo do cano.
        for x in (-1, 1):
            m.lathe([(-.112, 0), (-.112, .0048), (-.111, .0056), (.004, .0056), (.005, .0048), (.005, 0)], 'anod', 16, (x*.0165, -.0125)); m.lathe([(-.17, 0), (-.17, .0034), (-.111, .0034), (-.111, 0)], 'steel', 14, (x*.0165, -.0125))
            m.lathe([(-.186, 0), (-.186, .0052), (-.184, .0066), (-.17, .0062), (-.168, .005), (-.168, 0)], 'rubber', 16, (x*.0165, -.0125)); tube(m, -.114, -.106, .0066, .005, 'steel', .0006, 16, at=(x*.0165, -.0125))
            for k in range(5): m.box((x*.0165, -.0165, -.124-k*.009), (.002, .0016, .0036), 'rubber', 0)

    # ---- do lado: origem na face direita (+X do jogo)
    def laser(m):
        m.box((.003, 0, 0), (.006, .02, .034), 'anod', .001); m.box((.0145, .001, -.004), (.018, .022, .058), 'poly', .0018); m.box((.0145, .0125, -.002), (.014, .003, .04), 'poly', .001)
        cyl(m, -.0375, -.031, .0062, 'steel', .0007, 20, at=(.0145, .003)); m.slot = 2; m.lathe([(-.0377, .0026), (-.0377, 0)][::-1], 'steel', 14, (.0145, .003)); m.slot = 0
        cyl(m, .0232, .0256, .0036, 'rubber', .0005, 14, at=(.012, .001), axis='x')
        for z in (-.016, -.01, -.004): m.box((.0237, .001, z), (.0012, .012, .0016), 'rubber', 0)

    def mag_pull(m):
        """Alça de borracha no fundo do carregador."""
        m.box((0, -.002, 0), (.03, .008, .052), 'rubber', .002)
        for x in (-1, 1): m.box((x*.009, -.016, .006), (.004, .024, .012), 'rubber', .0016)
        m.box((0, -.0275, .006), (.022, .005, .012), 'rubber', .002)

    # ---- na soleira, feita para 36 x 100 mm: `mount_stock` estica até a da arma. +Z é para trás.
    def light_stock(m):
        """Armação vazada de alumínio, com a borda de borracha fina."""
        m.box((0, 0, .002), (.036, .1, .004), 'poly', .0012)
        for y in (-.045, .045): m.box((0, y, .0095), (.032, .0085, .013), 'anod', .0014)
        for x in (-1, 1): m.box((x*.0135, 0, .0095), (.005, .088, .011), 'anod', .001)
        for y in (-.018, .018): m.box((0, y, .0095), (.026, .0045, .009), 'anod', .0008, 24 if y > 0 else -24)
        m.box((0, 0, .0178), (.034, .1, .0046), 'rubber', .0014)
        for y in (-.038, .038): cyl(m, .002, .0215, .003, 'steel', .0004, 12, at=(0, y))

    def heavy_stock(m):
        """Capa que abraça a coronha, lastro de aço e soleira grossa de borracha."""
        m.box((0, 0, -.022), (.042, .108, .05), 'poly', .003)
        for z in (-.036, -.012):
            for x in (-1, 1): cyl(m, x*.0205, x*.0228, .0042, 'steel', .0005, 14, at=(z, -.034), axis='x')
        for y in (-.012, .004, .02): m.box((0, y, -.024), (.0432, .005, .034), 'rubber', .0008)
        m.box((0, 0, .0075), (.0405, .107, .009), 'steel', .0014)
        m.box((0, 0, .0205), (.04, .106, .019), 'rubber', .0045)
        for k in range(8): m.box((0, -.042+k*.012, .0302), (.031, .005, .0022), 'rubber', .0007)

    # ---- alicate do kit de desarme: pino na origem, bico para -Z, abre no plano XZ
    def loft(m, path, skin, sides=16, power=3.2):
        """Tubo de seção quase retangular por [(z, x, y, meia largura, meia altura)], fechado nas pontas."""
        def ring(z, x, y, a, b):
            r = []
            for k in range(sides):
                t = 2*math.pi*k/sides; c, s = math.cos(t), math.sin(t); r.append((x+a*math.copysign(abs(c)**(2/power), c), y+b*math.copysign(abs(s)**(2/power), s), z))
            return r
        R = [ring(*p) for p in path]; along = 0
        for (p, q), r0, r1 in zip(zip(path, path[1:]), R, R[1:]):
            d = math.dist(p[:3], q[:3]); c = ((p[1]+q[1])/2, (p[2]+q[2])/2, (p[0]+q[0])/2)
            for k in range(sides):
                j = (k+1) % sides; f = [r0[k], r0[j], r1[j], r1[k]]; mid = [sum(v[i] for v in f)/4 for i in range(3)]; w = .0035
                m.face(f, [m.uv(skin, k*w, along), m.uv(skin, (k+1)*w, along), m.uv(skin, (k+1)*w, along+d), m.uv(skin, k*w, along+d)], (mid[0]-c[0], mid[1]-c[1], 0))
            along += d
        for r, o in ((R[0], path[0][0]-path[1][0]), (R[-1], path[-1][0]-path[-2][0])): m.face(r, [m.uv(skin, v[0], v[1]) for v in r], (0, 0, o))

    def half(m, side):
        """Uma metade: bico de um lado do pino, cabo do outro."""
        s, h = side, side*.0032
        loft(m, [(z, s*x, y*s, a, b) for z, x, y, a, b in ((-.05, .0026, 0, .0022, .003), (-.044, .0034, 0, .003, .0042), (-.026, .0062, 0, .0058, .0058), (-.014, .008, .0004, .0074, .0066), (-.008, .0062, .0018, .0082, .0052), (0, 0, .0034, .0102, .0034), (.009, -.0062, .0018, .0066, .005), (.018, -.0092, 0, .0052, .0054), (.026, -.0108, 0, .0046, .005))], 'steel')
        # Fio de corte: uma lâmina clara junto da linha do meio.
        for k in range(7): m.box((s*.0011, 0, -.0465+k*.0042), (.0014, .0075, .0022), 'steel', .0003)
        m.slot = 4
        loft(m, [(z, -s*x, 0, a, b) for z, x, a, b in ((.022, .0104, .0052, .0056), (.024, .0106, .0066, .0072), (.03, .0118, .0066, .0072), (.05, .0142, .0056, .0066), (.08, .0148, .0058, .0068), (.106, .0134, .0062, .0072), (.118, .0118, .0066, .0076), (.1235, .0112, .0058, .0066), (.1255, .011, .0038, .0044))], 'rubber')
        for k in range(9): m.box((-s*(.0205+.0004*(4-abs(k-4))), 0, .046+k*.0068), (.0024, .0095, .003), 'rubber', .0007)
        m.slot = 0
        if side > 0:
            m.lathe([(-.0078, 0), (-.0078, .0062), (-.0072, .007), (.0072, .007), (.0078, .0062), (.0078, 0)], 'steel', 28, axis='y'); m.box((0, .0079, 0), (.0095, .0004, .0014), 'rubber', 0)

    PARTS = {'silencer': (silencer, 'muzzle'), 'compensator': (compensator, 'muzzle'), 'flashHider': (flash_hider, 'muzzle'), 'longBarrel': (long_barrel, 'muzzle'),
             'redDot': (red_dot, 'eye'), 'holographic': (holo, 'eye'), 'scope2': (lambda m: scope(m, .1, .0212, .0212, .034, 2), 'eye'), 'scope4': (lambda m: scope(m, .136, .0255, .0215, .038, 4), 'eye'),
             'verticalGrip': (vertical_grip, None), 'angledGrip': (angled_grip, None), 'bipod': (bipod, None), 'laser': (laser, None), 'fastMag': (mag_pull, None),
             'lightStock': (light_stock, None), 'heavyStock': (heavy_stock, None)}

    bpy.ops.wm.read_factory_settings(use_empty=True); OUT.mkdir(parents=True, exist_ok=True)
    mats = [bpy.data.materials.new(n) for n in ('attach', 'attachGlass', 'glowRed#ffffff', 'attachLens', 'flat#b2362a')]; items = []; shown = []
    def solid(name, m):
        bm = m.bm; bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-6); bmesh.ops.triangulate(bm, faces=bm.faces[:]); bm.normal_update()
        for e in bm.edges: e.smooth = len(e.link_faces) == 2 and e.calc_face_angle(0) < math.radians(38)
        me = bpy.data.meshes.new(name); bm.to_mesh(me); tri = len(bm.faces); bm.free(); used = sorted({p.material_index for p in me.polygons}); 
        for i in range(len(mats)): me.materials.append(mats[i])
        o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); return o, tri, used

    def save(name, objs):
        for x in bpy.data.objects: x.select_set(x in objs)
        bpy.ops.export_scene.gltf(filepath=str(OUT/f'{name}.glb'), export_format='GLB', export_yup=True, export_tangents=True, export_materials='EXPORT', export_image_format='NONE', use_selection=True)

    for name, (draw, mark) in PARTS.items():
        m = Mesh(); at = draw(m); o, tri, used = solid(name, m); objs = [o]
        if mark:
            e = bpy.data.objects.new(mark, None); bpy.context.collection.objects.link(e); e.location = V((0, 0, at) if mark == 'muzzle' else (0, at[0], at[1])); objs.append(e)
        save(name, objs)
        for x in objs[1:]: bpy.data.objects.remove(x)
        maps = [{'name': 'attach', 'kind': 'opaque', 'c': 'dl_attach_c.jpg', 'n': 'dl_attach_n.jpg', 'm': 'dl_attach_m.png', 'color': [1, 1, 1, 1], 'metal': 0, 'rough': 1, 'bump': 1}]
        if 1 in used: maps.append({'name': 'attachGlass', 'kind': 'glass', 'color': [.55, .72, .78, .07], 'metal': 0, 'rough': .04})
        if 3 in used: maps.append({'name': 'attachLens', 'kind': 'darkglass', 'color': [1, 1, 1, 1], 'metal': 0, 'rough': .1})
        items.append({'id': f'attachments/{name}', 'model': f'Models/Built/attachments/{name}.glb', 'tris': [tri], 'materials': ['glowRed#ffffff'] if 2 in used else [], 'levels': 1, 'maps': maps}); shown.append(o); print(name, tri, flush=True)
    a, b = Mesh(), Mesh(); half(a, 1); half(b, -1); two = [solid('half_a', a), solid('half_b', b)]; save('pliers', [o for o, _, _ in two]); shown += [o for o, _, _ in two]; tri = sum(t for _, t, _ in two); print('pliers', tri)
    items.append({'id': 'attachments/pliers', 'model': 'Models/Built/attachments/pliers.glb', 'tris': [tri], 'materials': ['flat#b2362a'], 'levels': 1, 'maps': items[0]['maps'][:1]})
    data = json.loads(MAN.read_text('utf8')); data['items'] = [i for i in data['items'] if not i['id'].startswith('attachments/')]+items; MAN.write_text(json.dumps(data, indent=0), 'utf8')
    if photo: shoot(bpy, V, mats, shown, photo)


def bulk(p, least=.0085):
    """Tira serrilha, marca e parafuso: peça solta menor que `least` em todos os lados não aparece de longe."""
    import numpy as np
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    q, inv = np.unique(np.round(p.pos, 5), axis=0, return_inverse=True); f = inv.ravel()[p.idx.astype(int)]; k = len(q)
    n, lab = connected_components(coo_matrix((np.ones(len(f)*2), (np.r_[f[:, 0], f[:, 1]], np.r_[f[:, 1], f[:, 2]])), shape=(k, k)), directed=False)
    big = np.array([np.ptp(q[lab == i], axis=0).max() >= least for i in range(n)]); p.idx = p.idx[big[lab[f[:, 0]]]]; return p


def world():
    """Versão para a arma dos outros soldados: uma malha só, num material só, sem vidro nem ponto aceso."""
    import numpy as np
    from gltfio import Gltf, Writer, Part, parts, weld, merge
    from props import Simplifier
    from weapons import with_tan, point
    LOW = {'silencer': 260, 'compensator': 220, 'flashHider': 220, 'longBarrel': 180, 'redDot': 420, 'holographic': 260, 'scope2': 620, 'scope4': 620, 'verticalGrip': 240, 'angledGrip': 120, 'bipod': 320, 'laser': 150, 'fastMag': 100, 'lightStock': 160, 'heavyStock': 160}
    sim = Simplifier(); data = json.loads(MAN.read_text('utf8')); own = {i['id']: i for i in data['items']}; items = []; (OUT.parent/'attachmentsWorld').mkdir(exist_ok=True)
    i, j = SKIN['rubber']; dark = ((i*CELL+CELL/2)/W, (j*CELL+CELL/2)/W)
    for name, budget in LOW.items():
        g = Gltf(OUT/f'{name}.glb'); got = []
        for p in parts(g):
            if p.mat.startswith('attachLens'): p.uv = np.full_like(p.uv, dark)
            elif p.mat != 'attach': continue
            p.mat = 'attach'; got.append(p)
        p = bulk(weld(merge(got)[0])); w = Writer(); t = with_tan(sim, p, [min(len(p.idx), budget)]); w.node(name, w.mesh_t(name, t))
        for n in ('muzzle',):
            if at := point(g, n): w.node(n, None, True, translation=at)
        w.save(OUT.parent/f'attachmentsWorld/{name}.glb'); tri = len(t[0][0].idx); print(name, len(p.idx), tri)
        items.append({'id': f'attachmentsWorld/{name}', 'model': f'Models/Built/attachmentsWorld/{name}.glb', 'tris': [tri], 'materials': [], 'levels': 1, 'maps': own[f'attachments/{name}']['maps'][:1]})
    data['items'] = [i for i in data['items'] if not i['id'].startswith('attachmentsWorld/')]+items; MAN.write_text(json.dumps(data, indent=0), 'utf8')


def shoot(bpy, V, mats, shown, photo):
    """Folha de conferência: todas as peças, de três quartos."""
    m = mats[0]; m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']
    def img(f, raw): t = N.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(str(TEX/f)); t.image.colorspace_settings.name = 'Non-Color' if raw else 'sRGB'; return t
    c, n, k = img('dl_attach_c.jpg', 0), img('dl_attach_n.jpg', 1), img('dl_attach_m.png', 1); L.new(c.outputs[0], b.inputs['Base Color']); nm = N.new('ShaderNodeNormalMap'); L.new(n.outputs[0], nm.inputs['Color']); L.new(nm.outputs[0], b.inputs['Normal'])
    sp = N.new('ShaderNodeSeparateColor'); L.new(k.outputs[0], sp.inputs[0]); L.new(sp.outputs[0], b.inputs['Metallic']); inv = N.new('ShaderNodeMath'); inv.operation = 'SUBTRACT'; inv.inputs[0].default_value = 1; L.new(k.outputs[1], inv.inputs[1]); L.new(inv.outputs[0], b.inputs['Roughness'])
    g = mats[1]; g.use_nodes = True; p = g.node_tree.nodes['Principled BSDF']; p.inputs['Alpha'].default_value = .12; p.inputs['Roughness'].default_value = .05; p.inputs['Base Color'].default_value = (.4, .7, .8, 1)
    r = mats[2]; r.use_nodes = True; p = r.node_tree.nodes['Principled BSDF']; p.inputs['Emission Color'].default_value = (1, .05, .03, 1); p.inputs['Emission Strength'].default_value = 6
    q = mats[3]; q.use_nodes = True; p = q.node_tree.nodes['Principled BSDF']; p.inputs['Base Color'].default_value = (.008, .012, .016, 1); p.inputs['Roughness'].default_value = .1; p.inputs['Metallic'].default_value = .3
    for i, o in enumerate(shown): o.location = V(((i % 5-2)*.17, -(i//5)*.17, 0)); o.rotation_euler = (math.radians(14), 0, math.radians(-52))
    S = bpy.context.scene; S.render.engine = 'CYCLES'; S.cycles.samples = 48; S.cycles.use_denoising = True; S.render.resolution_x, S.render.resolution_y = 1600, 1000; S.view_settings.view_transform = 'AgX'
    w = bpy.data.worlds.new('w'); S.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.35, .38, .42, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .7
    for loc, e, s in (((.6, -1, .9), 30, .5), ((-.9, -.6, .3), 14, .4), ((0, .8, .6), 16, .6)):
        l = bpy.data.lights.new('l', 'AREA'); l.energy = e; l.size = s; q = bpy.data.objects.new('l', l); S.collection.objects.link(q); q.location = loc; from_ = q.location; q.rotation_euler = (from_*-1).to_track_quat('-Z', 'Y').to_euler()
    cam = bpy.data.cameras.new('c'); cam.type = 'ORTHO'; cam.ortho_scale = .9; q = bpy.data.objects.new('c', cam); S.collection.objects.link(q); q.location = (0, -2, -.17); q.rotation_euler = (math.pi/2, 0, 0); S.camera = q
    S.render.filepath = photo; bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    if 'tex' in sys.argv[1:2]: textures()
    elif 'world' in sys.argv[1:2]: world()
    else: model(sys.argv[sys.argv.index('--')+1] if '--' in sys.argv else None)
