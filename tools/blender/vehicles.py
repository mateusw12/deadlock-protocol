"""Cavalo mecânico e baú modelados do zero, com a sujeira pintada na textura.
Uso: blender -b --factory-startup --python tools/blender/vehicles.py -- <truck_cab|trailer|trailer_short> [prévia.png]
Eixos: X largura, Y comprimento (frente em +Y), Z altura. No jogo a frente fica em -Z."""
import bpy, bmesh, sys, json, math
from pathlib import Path
from mathutils import Matrix, Vector

ROOT = Path(__file__).resolve().parents[2]
OUT, META, TMP = ROOT/'public/assets/models/props', ROOT/'tools/_cache/props_meta', ROOT/'tools/_cache/vehicles'
TMP.mkdir(parents=True, exist_ok=True)
args = sys.argv[sys.argv.index('--')+1:]
ID, SHOT = args[0], args[1] if len(args) > 1 else None
bpy.ops.wm.read_factory_settings(use_empty=True)
C = bpy.context
parts = []
# nome: (cor sRGB, aspereza, metal, sujeira, tinta descascada)
MATS = {
    'red': ('#8e2f22', .42, 0, .95, .6), 'white': ('#c6c5bc', .5, 0, .7, .15), 'band': ('#2f4f63', .5, 0, .8, .5), 'grey': ('#6b7073', .55, .3, .8, .6), 'dark': ('#24282a', .7, .2, .7, .2),
    'plastic': ('#1d2022', .75, 0, .6, 0), 'rubber': ('#1b1b1c', .92, 0, .9, 0), 'rim': ('#a9adae', .4, .7, .8, .3), 'glass': ('#10181c', .08, 0, .25, 0), 'chrome': ('#b9bdbe', .25, .9, .4, 0),
    'lamp': ('#dfe3e2', .15, 0, .3, 0), 'amber': ('#c8701c', .3, 0, .3, 0), 'tail': ('#8f1a14', .3, 0, .3, 0), 'tank': ('#9ea3a4', .35, .8, .8, .2), 'text': ('#dcdad0', .6, 0, .9, .8),
}


def lin(h): return tuple(((v/255+.055)/1.055)**2.4 if v/255 > .04045 else v/255/12.92 for v in (int(h[i:i+2], 16) for i in (1, 3, 5)))


def mat(n):
    if n in bpy.data.materials: return bpy.data.materials[n]
    m = bpy.data.materials.new(n); m.use_nodes = True; return m


def put(bm, m, smooth=True):
    me = bpy.data.meshes.new(m); bm.normal_update(); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = smooth
    o = bpy.data.objects.new(m, me); o.data.materials.append(mat(m)); C.collection.objects.link(o); parts.append(o); return o


def bevel(bm, r, seg=2, ang=30):
    ed = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(ang)]
    if r > 0: bmesh.ops.bevel(bm, geom=ed, offset=r, segments=seg, profile=.5, affect='EDGES', clamp_overlap=True)


def box(c, s, m, r=.015, seg=2, rot=None):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=s, verts=bm.verts); bevel(bm, r, seg)
    if rot: bmesh.ops.rotate(bm, cent=(0, 0, 0), matrix=Matrix.Rotation(rot[1], 3, rot[0]), verts=bm.verts)
    bmesh.ops.translate(bm, vec=c, verts=bm.verts); return put(bm, m)


def cyl(c, r, L, m, axis='X', n=20, b=.01):
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=n, radius1=r, radius2=r, depth=L); bevel(bm, b, 1, 50)
    if axis != 'Z': bmesh.ops.rotate(bm, cent=(0, 0, 0), matrix=Matrix.Rotation(math.pi/2, 3, 'Y' if axis == 'X' else 'X'), verts=bm.verts)
    bmesh.ops.translate(bm, vec=c, verts=bm.verts); return put(bm, m)


def lathe(c, prof, m, n=32, flip=1, cap=True):
    """Perfil (raio, x) girado em torno de X."""
    bm = bmesh.new(); rings = [[bm.verts.new((c[0]+flip*x, c[1]+r*math.cos(a), c[2]+r*math.sin(a))) for a in (2*math.pi*i/n for i in range(n))] for r, x in prof]
    for a, b in zip(rings, rings[1:]):
        for i in range(n): bm.faces.new((a[i], a[(i+1) % n], b[(i+1) % n], b[i]))
    for r in (rings[0], rings[-1]) if cap else (): bm.faces.new(r)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return put(bm, m)


def side(poly, x0, x1, m, r=.05, seg=3):
    """Contorno lateral (y, z) estendido na largura, com quinas arredondadas."""
    bm = bmesh.new(); f = bm.faces.new([bm.verts.new((x0, y, z)) for y, z in poly]); g = bmesh.ops.extrude_face_region(bm, geom=[f])
    bmesh.ops.translate(bm, vec=(x1-x0, 0, 0), verts=[v for v in g['geom'] if isinstance(v, bmesh.types.BMVert)]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bevel(bm, r, seg, 12); return put(bm, m)


def quad(pts, th, m, r=.02):
    """Placa fina a partir de quatro pontos."""
    p = [Vector(q) for q in pts]; n = (p[1]-p[0]).cross(p[3]-p[0]).normalized()*th
    bm = bmesh.new(); a = [bm.verts.new(q) for q in p]; b = [bm.verts.new(q+n) for q in p]
    bm.faces.new(a[::-1]); bm.faces.new(b)
    for i in range(4): bm.faces.new((a[i], a[(i+1) % 4], b[(i+1) % 4], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bevel(bm, min(r, th*.45), 1); return put(bm, m)


def wheel(x, y, s, double=False, R=.5):
    """s: lado de fora (+1 direita)."""
    W = .29
    for k in ((0, 1) if double else (0,)):
        cx = x-s*k*.33
        tyre = [(R*.60, -W/2+.02), (R*.72, -W/2), (R*.93, -W/2+.015), (R*.99, -W/2+.05)]
        for g in (-.075, 0, .075): tyre += [(R, g-.028), (R, g-.012), (R*.968, g-.008), (R*.968, g+.008), (R, g+.012), (R, g+.028)]
        lathe((cx, y, R), tyre+[(R*.99, W/2-.05), (R*.93, W/2-.015), (R*.72, W/2), (R*.60, W/2-.02)], 'rubber', 36, 1, False)
        if k: continue
        d = -.12 if double else .02
        lathe((x, y, R), [(R*.61, -.10), (R*.62, W/2-.01), (R*.57, W/2), (R*.54, W/2-.04), (R*.50, .02+d), (R*.34, .05+d), (R*.30, .09+d), (R*.20, .10+d), (R*.18, .17+d), (R*.05, .18+d)], 'rim', 28, s)
        for i in range(10):
            a = 2*math.pi*i/10; cyl((x+s*(.075+d), y+R*.42*math.cos(a), R+R*.42*math.sin(a)), .017, .05, 'chrome', n=6, b=0)


def fender(x, y, w, R, m='plastic', a0=10, a1=170):
    n, th = 12, .03; bm = bmesh.new(); rows = []
    for i in range(n+1):
        a = math.radians(a0+(a1-a0)*i/n); rows.append([bm.verts.new((x+k*w/2, y+r*math.cos(a), .5+r*math.sin(a))) for k, r in ((-1, R), (1, R), (1, R+th), (-1, R+th))])
    for p, q in zip(rows, rows[1:]):
        for i in range(4): bm.faces.new((p[i], p[(i+1) % 4], q[(i+1) % 4], q[i]))
    bm.faces.new(rows[0]); bm.faces.new(rows[-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); put(bm, m)


def text(s, c, size, face, m='text'):
    cu = bpy.data.curves.new('t', 'FONT'); cu.body = s; cu.size = size; cu.extrude = .003; cu.align_x = 'CENTER'; cu.align_y = 'CENTER'; cu.resolution_u = 2; cu.space_character = 1.12
    try: cu.font = bpy.data.fonts.load(FONT)
    except RuntimeError: pass
    o = bpy.data.objects.new('t', cu); C.collection.objects.link(o)
    o.matrix_world = Matrix.Translation(c) @ Matrix.Rotation(math.pi/2*face, 4, 'Z') @ Matrix.Rotation(math.pi/2, 4, 'X')
    me = bpy.data.meshes.new_from_object(o.evaluated_get(C.evaluated_depsgraph_get())); me.transform(o.matrix_world); bpy.data.objects.remove(o)
    me.materials.clear(); me.materials.append(mat(m)); q = bpy.data.objects.new(m, me); C.collection.objects.link(q); parts.append(q)


def cab():
    # Cabine: para-brisa inclinado, teto com defletor.
    side([(.05, .98), (2.13, .98), (2.2, 1.12), (2.2, 1.72), (1.93, 2.72), (1.72, 2.98), (.05, 2.98)], -1.2, 1.2, 'red', .10, 4)
    side([(.12, 2.93), (1.62, 2.93), (1.36, 3.18), (.62, 3.66), (.12, 3.70)], -1.06, 1.06, 'red', .10, 4)
    side([(.0, .55), (2.16, .55), (2.26, .62), (2.26, 1.0), (2.1, 1.06), (.0, 1.06)], -1.21, 1.21, 'plastic', .05, 3)
    # Para-brisa e vidros laterais, levemente à frente da lataria.
    def wind(z): return 2.2-(z-1.72)*.27
    quad([(-1.04, wind(1.80)+.004, 1.80), (1.04, wind(1.80)+.004, 1.80), (.98, wind(2.62)+.004, 2.62), (-.98, wind(2.62)+.004, 2.62)], -.02, 'glass')
    quad([(-1.10, wind(2.68)+.10, 2.70), (1.10, wind(2.68)+.10, 2.70), (1.10, wind(2.68)+.30, 2.60), (-1.10, wind(2.68)+.30, 2.60)], .025, 'plastic')
    for s in (-1, 1):
        x = s*1.203
        pts = [(x, .98, 1.84), (x, 1.98, 1.72), (x, 1.82, 2.56), (x, .98, 2.60)]
        quad(pts if s > 0 else pts[::-1], .008, 'glass', .003)
        # Vãos da porta, maçaneta, degraus e corrimão.
        for a, b in (((.84, 1.02), (.84, 2.72)), ((2.03, 1.12), (2.03, 1.66)), ((.84, 2.72), (1.76, 2.72)), ((2.03, 1.66), (1.80, 2.62))):
            y0, z0, y1, z1 = *a, *b; L = math.hypot(y1-y0, z1-z0); box((x, (y0+y1)/2, (z0+z1)/2), (.012, .016, L), 'dark', 0, rot=('X', -math.atan2(y1-y0, z1-z0)))
        box((x+s*.02, 1.02, 1.55), (.04, .20, .05), 'plastic', .012); cyl((x+s*.05, .72, 1.75), .017, 1.3, 'chrome', 'Z', 8, 0)
        for z in (.70, .92): box((s*1.17, 1.02, z), (.12, .46, .035), 'grey', .008)
        # Retrovisor com haste.
        for z in (2.02, 2.62): box((s*1.33, 2.02, z), (.30, .035, .035), 'plastic', .008)
        box((s*1.45, 2.04, 2.30), (.20, .13, .66), 'plastic', .045, 3); box((s*1.45, 1.971, 2.30), (.15, .008, .56), 'chrome', .003)
        # Faróis e setas.
        box((s*.88, 2.262, .84), (.50, .03, .24), 'dark', .02); box((s*.80, 2.272, .84), (.20, .03, .17), 'lamp', .02, 3); box((s*1.02, 2.272, .84), (.17, .03, .17), 'lamp', .02, 3); box((s*1.185, 2.16, .84), (.05, .14, .15), 'amber', .012)
        box((s*.5, 1.92, 3.02), (.13, .06, .05), 'amber', .015); cyl((s*.78, 2.268, .66), .06, .03, 'lamp', 'Y', 14, .005)
    # Grade, emblema, limpadores, placa.
    box((0, 2.2, 1.38), (1.72, .05, .50), 'dark', .03, 3)
    for i in range(6): box((0, 2.232, 1.19+i*.078), (1.62, .035, .036), 'chrome' if i == 5 else 'plastic', .008)
    box((0, 2.262, .80), (.92, .03, .24), 'dark', .02); box((0, 2.285, .70), (.46, .012, .13), 'lamp', .004)
    for x in (-.52, .18): box((x+.17, wind(1.9)+.03, 1.87), (.72, .02, .025), 'plastic', .004, rot=('Y', -.12))
    text('HÉLIX', (0, 2.19, 1.68), .13, 2, 'chrome')
    # Chassi, quinta roda, tanques, escapamento.
    for s in (-1, 1):
        box((s*.42, -1.35, .86), (.09, 5.0, .26), 'dark', .012)
        cyl((s*.98, -.55, .72), .30, .95, 'tank', 'Y', 26, .03)
        for y in (-.85, -.25): box((s*.98, y, .72), (.63, .05, .63), 'dark', .02)
    for y in (-3.7, -2.2, -.9): box((0, y, .86), (.78, .12, .16), 'dark', .01)
    box((0, -2.55, 1.06), (.92, .90, .09), 'grey', .03); box((0, -2.95, 1.06), (.14, .3, .10), 'dark', .01)
    cyl((.86, -.18, 1.95), .085, 2.3, 'chrome', 'Z', 18, .01); box((.86, -.18, 1.35), (.22, .22, .70), 'grey', .05, 3)
    box((0, -.16, 1.7), (1.3, .06, 1.1), 'grey', .02); box((-.55, -.22, 1.25), (.36, .2, .34), 'plastic', .03)
    box((0, -3.88, .82), (2.1, .06, .14), 'dark', .01)
    for s in (-1, 1): box((s*.86, -3.92, .82), (.34, .03, .11), 'tail', .01); box((s*.92, -3.80, .42), (.5, .015, .5), 'rubber', .003)
    for s in (-1, 1):
        wheel(s*1.02, 1.30, s); wheel(s*1.02, -2.0, s, True); wheel(s*1.02, -3.18, s, True)
        fender(s*1.0, 1.30, .36, .60, 'plastic', 15, 165); fender(s*.88, -2.0, .60, .56, 'plastic', 40, 150); fender(s*.88, -3.18, .60, .56, 'plastic', 30, 140)
    for y in (1.30, -2.0, -3.18): cyl((0, y, .5), .07, 1.8, 'dark'); lathe((0, y, .5), [(.05, -.2), (.2, -.12), (.2, .12), (.05, .2)], 'dark', 16) if y < 0 else None


def trailer(L):
    z0, z1, W = 1.14, 3.86, 2.5
    box((0, 0, (z0+z1)/2), (W-.06, L-.06, z1-z0-.04), 'white', .02)
    # Lateral corrugada: nervuras verticais, travessas e cantoneiras.
    n = round(L/.30)
    for s in (-1, 1):
        for i in range(1, n): box((s*(W/2-.022), -L/2+L*i/n, (z0+z1)/2), (.032, .10, z1-z0-.34), 'white', .013, 1)
        box((s*(W/2-.012), 0, z0+.08), (.05, L, .17), 'grey', .01); box((s*(W/2-.012), 0, z1-.07), (.05, L, .14), 'grey', .01)
        for e in (-1, 1): box((s*(W/2-.03), e*(L/2-.05), (z0+z1)/2), (.08, .12, z1-z0), 'grey', .012)
        box((s*(W/2+.004), 0, z0+.62), (.022, L-.24, .20), 'band', .004, 1)
        for i in range(int(L/2)): box((s*(W/2+.016), -L/2+1+i*2, z0+.06), (.01, .10, .045), 'amber', .003, 1)
        text('HÉLIX', (s*(W/2+.004), L*.16, 2.72), .92, 1 if s > 0 else 3, 'band'); text('CARGA E ARMAZENAGEM', (s*(W/2+.004), L*.16, 2.06), .20, 1 if s > 0 else 3, 'band')
    box((0, 0, z1), (W-.02, L-.02, .05), 'grey', .015)
    for i in range(1, 6): box((0, -L/2+L*i/6, z1+.02), (W-.1, .06, .02), 'grey', .005, 1)
    # Frente: tomadas de ar e bagageiro do frio.
    box((0, L/2-.01, 2.9), (1.7, .10, 1.2), 'grey', .04, 3)
    for i in range(7): box((0, L/2+.045, 2.5+i*.10), (1.3, .02, .05), 'dark', .005, 1)
    # Portas de trás, com varões e dobradiças.
    y = -L/2
    for s in (-1, 1):
        box((s*.60, y+.02, 2.5), (1.16, .06, 2.46), 'white', .015)
        for x in (.30, .86):
            cyl((s*x, y-.035, 2.5), .020, 2.44, 'chrome', 'Z', 8, 0)
            for z in (1.42, 2.1, 3.0, 3.58): box((s*x, y-.03, z), (.09, .05, .05), 'grey', .006, 1)
            box((s*(x-.09), y-.055, 1.98), (.22, .02, .05), 'chrome', .006, 1)
        for z in (1.5, 2.2, 2.9, 3.5): box((s*1.17, y+.0, z), (.08, .07, .12), 'grey', .01, 1)
        box((s*.92, y-.03, 1.02), (.42, .05, .13), 'tail', .012); box((s*.60, y-.03, 1.02), (.14, .05, .13), 'amber', .01)
        box((s*.92, y+.12, .52), (.52, .015, .62), 'rubber', .003)
    box((0, y-.005, 1.03), (W-.04, .06, .20), 'dark', .012); box((0, y+.12, .55), (2.2, .09, .11), 'grey', .015)
    for s in (-1, 1): box((s*.7, y+.12, .78), (.09, .08, .42), 'dark', .01)
    # Chassi, pés de apoio, proteção lateral, eixos.
    for s in (-1, 1):
        box((s*.48, -1.55, 1.0), (.11, L-3.6, .26), 'dark', .012)
        box((s*.82, L/2-3.5, .60), (.13, .13, 1.0), 'grey', .015); box((s*.82, L/2-3.5, .05), (.30, .28, .06), 'grey', .015)
        a, b = -L/2+3.1, L/2-3.8
        if b-a > 1:
            for z in (.56, .84): box((s*1.14, (a+b)/2, z), (.035, b-a, .10), 'grey', .008)
            for k in range(3): box((s*1.11, a+.1+(b-a-.2)*k/2, .82), (.05, .06, .62), 'dark', .008)
    box((0, L/2-3.5, .86), (1.6, .08, .10), 'dark', .01)
    for i in range(round(L)): box((0, -L/2+.5+i*(L-1)/(round(L)-1), 1.08), (2.3, .08, .10), 'dark', .008, 1)
    for y in (-L/2+1.1, -L/2+2.3):
        cyl((0, y, .5), .075, 1.9, 'dark')
        for s in (-1, 1): wheel(s*1.06, y, s, True); fender(s*.90, y, .64, .56, 'plastic', 30, 150)
    box((-.98, -L/2+4.0, .78), (.36, .7, .46), 'grey', .03) if L > 10 else None


FONT = 'C:/Windows/Fonts/bahnschrift.ttf'
{'truck_cab': cab, 'trailer': lambda: trailer(11), 'trailer_short': lambda: trailer(8.4)}[ID]()


def tris(o): return sum(len(p.vertices)-2 for p in o.data.polygons)
def only(o): bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); C.view_layer.objects.active = o


for o in parts: o.select_set(True)
C.view_layer.objects.active = parts[0]; bpy.ops.object.join(); ob = C.view_layer.objects.active
only(ob); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=.0015, area_weight=0); bpy.ops.uv.pack_islands(margin=.0015, rotate=True); bpy.ops.object.mode_set(mode='OBJECT')
wn = ob.modifiers.new('n', 'WEIGHTED_NORMAL'); wn.keep_sharp = True; bpy.ops.object.modifier_apply(modifier='n')

# ---- pintura: cor, aspereza e metal saem de um shader e viram textura
PX = 1024
sc = C.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = 12; sc.cycles.use_denoising = False; sc.render.bake.margin = 4; sc.render.threads_mode = 'FIXED'; sc.render.threads = 6
sc.world = bpy.data.worlds.new('w')


def shade(pass_):
    for m in ob.data.materials:
        col, ro, me, dirt, chip = MATS[m.name]; T = m.node_tree; T.nodes.clear(); N = T.nodes.new; Lk = T.links.new
        geo, noi, noi2, streak = N('ShaderNodeNewGeometry'), N('ShaderNodeTexNoise'), N('ShaderNodeTexNoise'), N('ShaderNodeTexNoise')
        for n, s, d in ((noi, 1.7, 8), (noi2, 14, 6)): n.inputs['Scale'].default_value = s; n.inputs['Detail'].default_value = d; Lk(geo.outputs['Position'], n.inputs['Vector'])
        mp = N('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (9, 9, .5); Lk(geo.outputs['Position'], mp.inputs['Vector']); Lk(mp.outputs[0], streak.inputs['Vector']); streak.inputs['Detail'].default_value = 5
        xyz = N('ShaderNodeSeparateXYZ'); Lk(geo.outputs['Position'], xyz.inputs[0])

        def op(k, a, b=None, clamp=True):
            n = N('ShaderNodeMath'); n.operation = k; n.use_clamp = clamp
            for i, v in enumerate((a, b)):
                if v is None: continue
                if isinstance(v, (int, float)): n.inputs[i].default_value = v
                else: Lk(v, n.inputs[i])
            return n.outputs[0]

        def ramp(v, a, b):
            n = N('ShaderNodeMapRange'); n.interpolation_type = 'SMOOTHSTEP'; Lk(v, n.inputs[0]); n.inputs[1].default_value, n.inputs[2].default_value = a, b; return n.outputs[0]
        ao = N('ShaderNodeAmbientOcclusion'); ao.samples = 8; ao.inputs['Distance'].default_value = .28
        low = ramp(xyz.outputs[2], 1.5, .25); crease = ramp(ao.outputs['AO'], .85, .30)
        run = op('MULTIPLY', ramp(streak.outputs[0], .52, .74), ramp(noi.outputs[0], .40, .66))
        d = op('MULTIPLY', op('ADD', op('ADD', op('MULTIPLY', low, op('ADD', noi.outputs[0], .15)), op('MULTIPLY', crease, .55)), op('MULTIPLY', run, .55)), dirt)
        edge = op('MULTIPLY', op('MULTIPLY', ramp(geo.outputs['Pointiness'], .53, .60), ramp(noi2.outputs[0], .50, .62)), chip)
        spots = op('MULTIPLY', ramp(noi2.outputs[0], .74, .77), chip*.5); edge = op('MAXIMUM', edge, spots)
        if pass_ == 'color':
            def mix(f, a, b):
                n = N('ShaderNodeMix'); n.data_type = 'RGBA'; Lk(f, n.inputs[0]) if not isinstance(f, float) else setattr(n.inputs[0], 'default_value', f)
                for i, v in ((6, a), (7, b)): Lk(v, n.inputs[i]) if not isinstance(v, tuple) else setattr(n.inputs[i], 'default_value', (*v, 1))
                return n.outputs[2]
            c = lin(col); base = mix(op('MULTIPLY', noi.outputs[0], .7), tuple(v*1.12 for v in c), tuple(v*.74 for v in c))
            base = mix(edge, base, lin('#5a3d2c')); base = mix(d, base, lin('#4a4136'))
            k = N('ShaderNodeMix'); k.data_type = 'RGBA'; k.blend_type = 'MULTIPLY'; k.inputs[0].default_value = .75; Lk(base, k.inputs[6]); g = N('ShaderNodeCombineColor'); sh = ramp(ao.outputs['AO'], -.1, .75)
            for i in range(3): Lk(sh, g.inputs[i])
            Lk(g.outputs[0], k.inputs[7]); out = k.outputs[2]
        else:
            g = N('ShaderNodeCombineColor'); g.inputs[0].default_value = 1; Lk(op('ADD', op('ADD', ro-.06, op('MULTIPLY', noi2.outputs[0], .12)), op('MULTIPLY', op('MAXIMUM', d, edge), .4)), g.inputs[1]); Lk(op('SUBTRACT', me, d), g.inputs[2]); out = g.outputs[0]
        em, o = N('ShaderNodeEmission'), N('ShaderNodeOutputMaterial'); Lk(out, em.inputs[0]); Lk(em.outputs[0], o.inputs[0])
        im = N('ShaderNodeTexImage'); im.image = IM[pass_]; T.nodes.active = im


IM = {k: bpy.data.images.new(f'{ID}_{k}', PX, PX) for k in ('color', 'orm')}; IM['orm'].colorspace_settings.name = 'Non-Color'
for k in IM: shade(k); only(ob); bpy.ops.object.bake(type='EMIT')
final = bpy.data.materials.new(ID); final.use_nodes = True; T = final.node_tree; P = T.nodes['Principled BSDF']
for k in IM: IM[k].pack()
a = T.nodes.new('ShaderNodeTexImage'); a.image = IM['color']; T.links.new(a.outputs[0], P.inputs['Base Color'])
r = T.nodes.new('ShaderNodeTexImage'); r.image = IM['orm']; s = T.nodes.new('ShaderNodeSeparateColor'); T.links.new(r.outputs[0], s.inputs[0]); T.links.new(s.outputs[1], P.inputs['Roughness']); T.links.new(s.outputs[2], P.inputs['Metallic'])
ob.data.materials.clear(); ob.data.materials.append(final)
for p in ob.data.polygons: p.material_index = 0

co = [v.co for v in ob.data.vertices]; lo = Vector(min(c[i] for c in co) for i in range(3)); hi = Vector(max(c[i] for c in co) for i in range(3)); size = hi-lo
print('LIMITES', ID, [round(v, 3) for v in (*lo, *hi)], 'centro y', round((lo.y+hi.y)/2, 3))
ob.data.transform(Matrix.Translation(-Vector(((lo.x+hi.x)/2, (lo.y+hi.y)/2, 0))))
if SHOT:
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); C.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 40
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sun.data.energy = 3.2; sun.data.angle = .05; sun.rotation_euler = (.8, .2, .9); C.collection.objects.link(sun)
    sc.world.use_nodes = True; sc.world.node_tree.nodes['Background'].inputs[0].default_value = (.55, .65, .8, 1); sc.world.node_tree.nodes['Background'].inputs[1].default_value = .8
    bpy.ops.mesh.primitive_plane_add(size=80); g = C.active_object; gm = mat('ground'); gm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.2, .19, .17, 1); g.data.materials.append(gm)
    sc.render.resolution_x, sc.render.resolution_y = 900, 560; sc.cycles.samples = 24; sc.cycles.use_denoising = True; sc.view_settings.view_transform = 'AgX'
    for i, (v, at) in enumerate(((Vector((-5.5, 7.5, 2.0)), .1), (Vector((6.5, -8, 2.4)), 0))):
        v = v*(1 if ID == 'truck_cab' else 1.35); v.z = 1.9; cam.location = v; cam.rotation_euler = (Vector((0, at, 1.6))-v).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = SHOT.replace('.png', f'_{i}.png'); bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(g)
    for o in (cam, sun): bpy.data.objects.remove(o)
n = tris(ob); lod1 = ob.copy(); lod1.data = ob.data.copy(); C.collection.objects.link(lod1); ob.name, lod1.name = 'lod0', 'lod1'
for o, t in ((ob, 15000), (lod1, 2600)):
    if tris(o) > t: m = o.modifiers.new('d', 'DECIMATE'); m.ratio = t/tris(o); m.use_collapse_triangulate = True; only(o); bpy.ops.object.modifier_apply(modifier='d')
bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); lod1.select_set(True)
bpy.ops.export_scene.gltf(filepath=str(OUT/f'{ID}.glb'), export_format='GLB', export_image_format='WEBP', export_image_quality=84, export_apply=True, export_animations=False, use_selection=True)
(META/f'{ID}.json').write_text(json.dumps({'id': ID, 'size': [round(size.x, 3), round(size.z, 3), round(size.y, 3)], 'tris': [tris(ob), tris(lod1)], 'pieces': [], 'mats': [ID]}))
print('VEICULO', ID, [round(v, 2) for v in size], n, tris(ob), tris(lod1))
