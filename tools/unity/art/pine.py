"""Pinheiro nevado próprio: galhos em cartões com recorte, tronco com a casca já baixada (Poly Haven, CC0).
Uso: python tools/unity/art/pine.py tex && lock.sh heavy blender -b --factory-startup --python tools/unity/art/pine.py"""
import json, math, sys, random
from pathlib import Path

ART = Path(__file__).resolve().parents[3]/'deadlock/Assets/Deadlock/Art'
TEX, OUT, MAN = ART/'Textures/Props', ART/'Models/Props', ART/'Manifest/props'
HIGH, WIDE = 7.0, 3.6


def textures():
    import numpy as np
    from PIL import Image, ImageDraw
    W, H, S = 1024, 512, 2  # desenha no dobro e reduz: borda limpa
    rng = random.Random(5)
    col = Image.new('RGB', (W*S, H*S), (30, 40, 33)); alpha = Image.new('L', (W*S, H*S), 0); high = Image.new('L', (W*S, H*S), 0)
    dc, da, dh = ImageDraw.Draw(col), ImageDraw.Draw(alpha), ImageDraw.Draw(high)

    def line(a, b, width, rgb, height):
        p = [(a[0]*S, a[1]*S), (b[0]*S, b[1]*S)]
        dc.line(p, fill=rgb, width=int(width*S)); da.line(p, fill=255, width=int(width*S)); dh.line(p, fill=height, width=int(width*S))

    def needles(a, b, reach):
        n = int(math.dist(a, b)/3.2)
        base = math.atan2(b[1]-a[1], b[0]-a[0])
        for i in range(n):
            t = i/max(1, n-1); px, py = a[0]+(b[0]-a[0])*t, a[1]+(b[1]-a[1])*t
            for side in (-1, 1):
                ang = base+side*rng.uniform(.55, 1.15); ln = reach*rng.uniform(.6, 1.1)*(1-.45*t)
                g = rng.uniform(-14, 22)
                line((px, py), (px+math.cos(ang)*ln, py+math.sin(ang)*ln), rng.uniform(2.6, 3.8), (int(32+g*.4), int(46+g*.65), int(38+g*.5)), int(110+g*3))

    # Ramo principal da esquerda (tronco) para a direita (ponta), com raminhos que encurtam.
    mid = H/2
    for i in range(20):
        t = i/20; x = 20+t*930
        for side in (-1, 1):
            ln = (1-t)**.7*235+34; ang = side*rng.uniform(.62, .9)
            end = (min(W-12, x+math.cos(ang)*ln), mid+math.sin(ang)*ln)
            needles((x, mid), end, 30); line((x, mid), end, 4, (58, 44, 30), 190)
            for k in (.35, .65):
                px, py = x+(end[0]-x)*k, mid+(end[1]-mid)*k; a2 = ang-side*rng.uniform(.5, .8); l2 = ln*.3
                needles((px, py), (min(W-12, px+math.cos(a2)*l2), py+math.sin(a2)*l2), 22)
    needles((20, mid), (W-20, mid), 34); line((0, mid), (W-60, mid), 9, (66, 50, 34), 230)
    col, alpha, high = (im.resize((W, H), Image.LANCZOS) for im in (col, alpha, high))
    c = np.asarray(col, np.float32); a = np.asarray(alpha, np.float32)/255; h = np.asarray(high, np.float32)/255
    # Neve: manchas sobre o miolo de cima de cada raminho.
    r = np.random.default_rng(9)
    def noise(cell): return np.asarray(Image.fromarray((r.random((H//cell, W//cell))*255).astype(np.uint8)).resize((W, H), Image.BICUBIC), np.float32)/255
    spine = np.clip(1-np.abs(np.arange(H)[:, None]-H/2)/(H*.34), 0, 1)
    snow = np.clip((noise(36)*.65+noise(9)*.35+spine*.22-.68)*6, 0, 1)*np.clip((a-.35)*3, 0, 1)
    c = c*(1-snow[..., None])+np.array((226, 232, 240), np.float32)*snow[..., None]
    TEX.mkdir(parents=True, exist_ok=True)
    # A cor sob o recorte é a da agulha, não preto nem branco: sem halo nos mipmaps.
    c = np.where(a[..., None] > .02, c, np.array((33, 45, 37), np.float32))
    Image.fromarray(np.dstack((c, a*255)).clip(0, 255).astype(np.uint8), 'RGBA').save(TEX/'dl_pine_c.png', optimize=True)
    soft = h+snow*.6; soft = sum(np.roll(soft, (i, j), (0, 1)) for i in (-1, 0, 1) for j in (-1, 0, 1))/9
    gy, gx = np.gradient(soft*6); n = np.dstack((-gx, gy, np.ones_like(gx))); n /= np.linalg.norm(n, axis=2, keepdims=True)
    Image.fromarray((n*127.5+127.5).astype(np.uint8)).save(TEX/'dl_pine_n.jpg', quality=93)
    print('textura ok')


def model():
    import bpy, bmesh
    from mathutils import Vector

    def V(p): return Vector((p[0], -p[2], p[1]))

    class Mesh:
        def __init__(s): s.bm = bmesh.new(); s.uv = s.bm.loops.layers.uv.new('UVMap'); s.normals = []; s.at = (0, 0, 1, 0)
        def face(s, pts, uvs, mat, normals):
            x, y, k, a = s.at; c, n = math.cos(a), math.sin(a); spin = lambda p, k=1: ((p[0]*c-p[2]*n)*k, p[1]*k, (p[0]*n+p[2]*c)*k)
            pts = [(q[0]+x, q[1]+y, q[2]) for q in (spin(p, k) for p in pts)]; normals = [spin(p) for p in normals]
            f = s.bm.faces.new([s.bm.verts.new(V(p)) for p in pts]); f.material_index = mat; f.smooth = True
            for loop, t in zip(f.loops, uvs): loop[s.uv].uv = t
            s.normals += [V(n).normalized() for n in normals]

    def up_out(p): return (p[0]*.55, 1.0, p[2]*.55)

    def branch(m, y, turn, length, droop, roll, segs):
        """Cartão do tronco à ponta, arqueado para baixo; `roll` gira em volta do próprio ramo."""
        d = Vector((math.cos(turn), 0, math.sin(turn))); side = Vector((-d.z, 0, d.x))*math.cos(roll)+Vector((0, math.sin(roll), 0))
        rows = []
        for i in range(segs+1):
            t = i/segs; p = Vector((0, y, 0))+d*(length*t)+Vector((0, -droop*length*(t*t*1.1-t*.25), 0)); w = length*.3*(1-.25*t)+.05
            rows.append((p-side*w, p+side*w, t))
        for (a0, b0, t0), (a1, b1, t1) in zip(rows, rows[1:]):
            q = [a0, a1, b1, b0]
            m.face([tuple(v) for v in q], [(t0, 0), (t1, 0), (t1, 1), (t0, 1)], 0, [up_out(v) for v in q])

    def build(lod, m, trunk=True):
        rng = random.Random(17)
        whorls, per, segs = ((15, 7, 3), (10, 5, 2), (6, 4, 1))[lod]
        for i in range(whorls):
            t = i/(whorls-1); y = .75+t*(HIGH-1.5); ln = (WIDE/2)*(1-t*.86)**.85*rng.uniform(.72, 1.15)
            for k in range(per):
                turn = 2*math.pi*k/per+i*.9+rng.uniform(-.45, .45)
                branch(m, y+rng.uniform(-.24, .24), turn, ln*rng.uniform(.62, 1.12)*(1.0 if lod < 2 else 1.1), rng.uniform(.2, .34), rng.uniform(-.5, .5), segs)
                if lod == 0: branch(m, y+.2, turn+math.pi/per, ln*.62, .12, rng.choice((-1, 1))*1.0, 2)
        # Ponteira: cartões em pé.
        for k in range(3 if lod < 2 else 2):
            a = math.pi*k/3; dx, dz = math.cos(a)*.3, math.sin(a)*.3; q = [(-dx, HIGH-1.25, -dz), (-dx*.1, HIGH, -dz*.1), (dx*.1, HIGH, dz*.1), (dx, HIGH-1.25, dz)]
            m.face(q, [(0, 0), (1, .4), (1, .6), (0, 1)], 0, [up_out(v) for v in q])
        if not trunk: return
        sides = (10, 7, 5)[lod]
        ring = lambda y, r: [(r*math.cos(2*math.pi*k/sides), y, r*math.sin(2*math.pi*k/sides)) for k in range(sides)]
        steps = [(0, .25), (.35, .19), (HIGH*.55, .11), (HIGH-.5, .025)]
        for (y0, r0), (y1, r1) in zip(steps, steps[1:]):
            a, b = ring(y0, r0), ring(y1, r1)
            for k in range(sides):
                j = (k+1) % sides; q = [a[k], b[k], b[j], a[j]]
                m.face(q, [(k/sides*2, y0*.7), (k/sides*2, y1*.7), ((k+1)/sides*2, y1*.7), ((k+1)/sides*2, y0*.7)], 1, [(v[0], 0, v[2]) for v in q])

    base = {'color': [1, 1, 1, 1], 'metal': 0, 'cutoff': 0, 'bump': 1, 'twoSided': False, 'leaf': False}
    looks = {'pine_needles': dict(base, name='pine_needles', kind='clip', rough=.8, cutoff=.4, twoSided=True, leaf=True, c='dl_pine_c.png', n='dl_pine_n.jpg'),
             'pine_bark': dict(base, name='pine_bark', kind='opaque', rough=1, c='tree_a_tree_small_02_c.jpg', n='tree_a_tree_small_02_n.jpg', m='tree_a_tree_small_02_0_100_m.png')}

    def export(name, size, order, trees):
        """`trees`: (x, y, escala, giro) de cada pinheiro da peça."""
        bpy.ops.wm.read_factory_settings(use_empty=True); mats = [bpy.data.materials.new(n) for n in order]; tris = []
        for lod in range(3):
            m = Mesh()
            for at in trees: m.at = at; build(lod, m, 'pine_bark' in order)
            me = bpy.data.meshes.new(f'pine_LOD{lod}'); tris.append(sum(len(f.verts)-2 for f in m.bm.faces)); m.bm.to_mesh(me); m.bm.free()
            for x in mats: me.materials.append(x)
            me.normals_split_custom_set(m.normals); bpy.context.collection.objects.link(bpy.data.objects.new(f'pine_LOD{lod}', me))
        OUT.mkdir(parents=True, exist_ok=True)
        bpy.ops.export_scene.gltf(filepath=str(OUT/f'{name}.glb'), export_format='GLB', export_yup=True, export_tangents=True, export_materials='EXPORT', export_image_format='NONE', export_apply=False)
        data = {'id': name, 'size': size, 'tris': tris, 'err': [0, 0, 0], 'src': 'tools/unity/art/pine.py', 'tris0': tris[0], 'big': True, 'leaf': True, 'materials': [looks[n] for n in order], 'order': order}
        (MAN/f'{name}.json').write_text(json.dumps(data), 'utf8'); print(name, tris)

    if 'moita' not in sys.argv: export('pine_snow', [WIDE, HIGH, WIDE], ['pine_needles', 'pine_bark'], [(0, 0, 1, 0)])
    # Cinco pinheiros baixos numa malha só, sem tronco (a neve e as copas o escondem): um desenho no lugar de dez.
    export('pine_thicket', [7.4, 4.6, 2.6], ['pine_needles'], [((k-2)*1.25, -.45, (.72, .55)[k % 2], k*1.9) for k in range(5)])
if 'tex' in sys.argv[1:2]: textures()
else: model()
