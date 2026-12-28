"""Marca do jogo em 3D: um D de aço trancado por um ferrolho de latão.

blender -b --factory-startup -P tools/blender/logo.py -- <symbol|wide|stacked> <largura em px> <saida.png> [amostras]
Fundo transparente. tools/unity/ui/logo.py gera os tamanhos do jogo a partir destas imagens.
"""
import bpy, bmesh, math, os, sys
from mathutils import Vector

what, width, out = sys.argv[sys.argv.index("--") + 1:][:3]
samples = int((sys.argv[sys.argv.index("--") + 1:] + ["96"])[3])
FONTS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../deadlock/Assets/Deadlock/UI/Resources/DeadlockUi/Fonts/")

# Desenho numa grade de 100, com y para baixo. O corte do ferrolho faz do D um contorno só, sem furo.
D = [(12, 6), (64, 6), (90, 30), (90, 70), (64, 94), (12, 94), (12, 63), (36, 63), (36, 72), (55, 72), (66, 62), (82, 62), (82, 38), (66, 38), (55, 28), (36, 28), (36, 37), (12, 37)]
BACK = [(15, 9), (63, 9), (87, 31), (87, 69), (63, 91), (15, 91)]
BOLT = [(-4, 40), (73, 40), (79, 45), (79, 55), (73, 60), (-4, 60)]
SCREWS = [(24, 17.5), (24, 82.5), (77, 31), (77, 69)]

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene


def node(t, kind, **values):
    n = t.nodes.new(kind)
    for k, v in values.items():
        if k in n.inputs: n.inputs[k].default_value = v
        else: setattr(n, k, v)
    return n


def metal(name, base, edge, dirt, rough, stretch, foot=0.26):
    """Metal escovado: risco fino num sentido, aresta raspada mais clara e sujeira nos cantos."""
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; link = t.links.new
    p = next(n for n in t.nodes if n.type == "BSDF_PRINCIPLED"); p.inputs["Metallic"].default_value = 1
    at = node(t, "ShaderNodeNewGeometry")
    def noise(scale, detail, vec=None):
        n = node(t, "ShaderNodeTexNoise", Scale=scale, Detail=detail, Roughness=0.6)
        link(vec or at.outputs["Position"], n.inputs["Vector"]); return n.outputs[0]
    def ramp(v, a, b):
        r = node(t, "ShaderNodeMapRange", clamp=True); r.inputs["From Min"].default_value = a; r.inputs["From Max"].default_value = b
        link(v, r.inputs["Value"]); return r.outputs[0]
    def math2(op, a, b):
        n = node(t, "ShaderNodeMath", operation=op)
        for i, v in enumerate((a, b)):
            if isinstance(v, (int, float)): n.inputs[i].default_value = v
            else: link(v, n.inputs[i])
        return n.outputs[0]
    def mix(f, a, b):
        n = node(t, "ShaderNodeMix", data_type="RGBA"); link(f, n.inputs[0])
        for i, v in ((6, a), (7, b)):
            if isinstance(v, tuple): n.inputs[i].default_value = (*v, 1)
            else: link(v, n.inputs[i])
        return n.outputs[2]
    long = node(t, "ShaderNodeVectorMath", operation="MULTIPLY"); link(at.outputs["Position"], long.inputs[0]); long.inputs[1].default_value = stretch
    brush, cloud, chip = noise(60, 4, long.outputs[0]), noise(1.6, 6), noise(7, 8)
    # Aresta: onde a normal arredondada foge da normal da face.
    soft = node(t, "ShaderNodeBevel", samples=6, Radius=0.028); dot = node(t, "ShaderNodeVectorMath", operation="DOT_PRODUCT")
    link(soft.outputs[0], dot.inputs[0]); link(at.outputs["True Normal"], dot.inputs[1])
    wear = ramp(math2("ADD", math2("SUBTRACT", 1, dot.outputs["Value"]), math2("MULTIPLY", math2("SUBTRACT", chip, 0.5), 0.42)), 0.06, 0.13)
    ao = node(t, "ShaderNodeAmbientOcclusion", samples=8, Distance=0.22); hide = ramp(math2("ADD", ao.outputs["AO"], math2("MULTIPLY", math2("SUBTRACT", chip, 0.5), 0.7)), 0.8, 0.35)
    # Riscos soltos: a linha fina onde um ruído muito esticado cruza o meio, em dois sentidos, falhando aqui e ali.
    def scratch(turn, scale, off):
        v = node(t, "ShaderNodeMapping"); v.inputs["Rotation"].default_value = (0, 0, turn); v.inputs["Location"].default_value = (off, off, 0); v.inputs["Scale"].default_value = (0.35, 7, 1); link(at.outputs["Position"], v.inputs[0])
        line = ramp(math2("ABSOLUTE", math2("SUBTRACT", noise(scale, 2, v.outputs[0]), 0.5), 0), 0.0035, 0.0008); return math2("MULTIPLY", line, ramp(noise(2.3, 3, v.outputs[0]), 0.56, 0.64))
    cut = math2("MAXIMUM", scratch(0.62, 1.1, 3.1), scratch(-0.95, 0.9, 8.4)); wear = math2("MAXIMUM", wear, math2("MULTIPLY", cut, 0.55))
    # A luz cai de cima: o alto da peça fica claro e o pé, escuro.
    high = node(t, "ShaderNodeSeparateXYZ"); link(at.outputs["Position"], high.inputs[0]); fall = ramp(high.outputs["Y"], -0.95, 0.85)
    tone = mix(math2("ADD", math2("MULTIPLY", fall, 0.75), math2("MULTIPLY", ramp(cloud, 0.3, 0.75), 0.25)), tuple(c * foot for c in base), base)
    link(mix(hide, mix(wear, tone, edge), dirt), p.inputs["Base Color"])
    r = math2("ADD", rough, math2("ADD", math2("MULTIPLY", math2("SUBTRACT", cloud, 0.5), 0.22), math2("MULTIPLY", hide, 0.35)))
    link(math2("SUBTRACT", r, math2("MULTIPLY", wear, 0.12)), p.inputs["Roughness"])
    bump = node(t, "ShaderNodeBump", Strength=0.30, Distance=0.02); link(math2("ADD", brush, math2("ADD", math2("MULTIPLY", ramp(chip, 0.64, 0.70), -1.6), math2("MULTIPLY", cut, -0.5))), bump.inputs["Height"])
    link(bump.outputs[0], p.inputs["Normal"]); return m


STEEL = metal("aço", (0.56, 0.575, 0.60), (0.95, 0.94, 0.91), (0.035, 0.026, 0.02), 0.34, (1, 14, 1))
BRIGHT = metal("aço claro", (0.72, 0.735, 0.76), (0.95, 0.94, 0.91), (0.035, 0.026, 0.02), 0.34, (1, 14, 1), 0.85)
DARK = metal("fundo", (0.05, 0.053, 0.058), (0.12, 0.12, 0.12), (0.012, 0.01, 0.009), 0.55, (14, 1, 1))
BRASS = metal("latão", (0.66, 0.34, 0.075), (1.0, 0.80, 0.42), (0.07, 0.03, 0.01), 0.24, (1, 18, 1))


def slab(name, pts, x, y, size, back, front, bevel, mat):
    """Placa recortada: `pts` na grade de 100, `size` metros de lado, de z=back a z=front."""
    bm = bmesh.new(); s = size / 100
    f = bm.faces.new([bm.verts.new((x + px * s, y + (50 - py) * s, back)) for px, py in pts]); bm.normal_update()
    if f.normal.z > 0: f.normal_flip()
    up = bmesh.ops.extrude_face_region(bm, geom=[f]); bmesh.ops.translate(bm, vec=(0, 0, front - back), verts=[v for v in up["geom"] if isinstance(v, bmesh.types.BMVert)])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return finish(name, bm, bevel, mat)


def finish(name, bm, bevel, mat):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(name, me); scene.collection.objects.link(o); me.materials.append(mat)
    b = o.modifiers.new("chanfro", "BEVEL"); b.width = bevel; b.segments = 3; b.limit_method = "ANGLE"; b.angle_limit = math.radians(30); b.harden_normals = True
    for poly in me.polygons: poly.use_smooth = True
    return o


def disc(x, y, z, r, h, sides, bevel, mat, turn=0.0):
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=sides, radius1=r, radius2=r, depth=h)
    bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=__import__("mathutils").Matrix.Rotation(turn, 3, "Z")); bmesh.ops.translate(bm, vec=(x, y, z), verts=bm.verts); return finish("parafuso", bm, bevel, mat)


def symbol(x, y, size):
    s = size / 100; slab("fundo", BACK, x, y, size, -0.10 * size, 0.0, 0.006 * size, DARK)
    slab("D", D, x, y, size, 0.0, 0.13 * size, 0.017 * size, STEEL); slab("ferrolho", BOLT, x, y, size, 0.005 * size, 0.165 * size, 0.022 * size, BRASS)
    for i, (px, py) in enumerate(SCREWS):
        cx, cy = x + px * s, y + (50 - py) * s
        disc(cx, cy, 0.13 * size, 0.047 * size, 0.012 * size, 40, 0.003 * size, DARK); disc(cx, cy, 0.145 * size, 0.032 * size, 0.03 * size, 6, 0.005 * size, STEEL, 0.3 + i * 0.7)
    for px in (3, 8, 13):  # ranhuras do puxador
        slab("ranhura", [(px, 41.5), (px + 2, 41.5), (px + 2, 58.5), (px, 58.5)], x, y, size, 0.150 * size, 0.1665 * size, 0.001 * size, DARK)


def words(text, x, y, height, depth, space, mat, bold="Black"):
    """Texto com a base em y e maiúsculas de `height` metros. Devolve a largura."""
    c = bpy.data.curves.new(text, "FONT"); c.font = bpy.data.fonts.load(os.path.normpath(FONTS + "BigShouldersDisplay-" + bold + ".ttf")); c.body = text; c.space_character = space
    o = bpy.data.objects.new(text, c); scene.collection.objects.link(o); bpy.context.view_layer.update(); k = height / o.dimensions.y
    c.size = k; c.extrude = depth / 2; c.bevel_depth = height * 0.016; c.bevel_resolution = 2; c.offset = -height * 0.010; c.resolution_u = 24; c.materials.append(mat); bpy.context.view_layer.update()
    box = [Vector(b) for b in o.bound_box]; o.location = (x - min(b.x for b in box), y - min(b.y for b in box), depth / 2); return max(b.x for b in box) - min(b.x for b in box)


def bar(x0, x1, y, h, depth, mat): slab("risco", [(0, 0), (100, 0), (100, 100 * h / (x1 - x0)), (0, 100 * h / (x1 - x0))], x0, y - (x1 - x0) / 2 + h / 2, x1 - x0, 0, depth, h * 0.12, mat)


if what == "symbol":
    symbol(0, 0, 2); box = (-0.12, -0.92, 1.84, 0.92)
elif what == "wide":
    symbol(0, 0, 2); w = words("DEADLOCK", 2.02, -0.30, 1.18, 0.2, 1.02, STEEL); p = words("PROTOCOL", 2.02, -0.88, 0.36, 0.1, 1.5, BRIGHT, "ExtraBold"); bar(2.02 + p + 0.16, 2.02 + w, -0.70, 0.05, 0.06, BRASS)
    box = (-0.12, -0.92, 2.02 + w, 0.92)
else:
    w = words("DEADLOCK", 0, -0.30, 1.18, 0.2, 1.02, STEEL); symbol(w / 2 - 1.02, 2.05, 2); p = words("PROTOCOL", 0, -0.88, 0.36, 0.1, 1.5, BRIGHT, "ExtraBold"); bar(p + 0.16, w, -0.70, 0.05, 0.06, BRASS)
    box = (0, -0.92, w, 2.97)

pad = 0.10; x0, y0, x1, y1 = box[0] - pad, box[1] - pad, box[2] + pad, box[3] + pad; cx, cy, W, H = (x0 + x1) / 2, (y0 + y1) / 2, x1 - x0, y1 - y0
cam = bpy.data.objects.new("câmera", bpy.data.cameras.new("câmera")); scene.collection.objects.link(cam); scene.camera = cam; far = max(W, H) * 2.1; cam.location = (cx, cy, far + 0.2); cam.data.sensor_width = 36; cam.data.lens = 36 * far / max(W, H)


def light(x, y, z, sx, sy, power, color, look=(0, 0, 0)):
    l = bpy.data.lights.new("luz", "AREA"); l.shape = "RECTANGLE"; l.size = sx; l.size_y = sy; l.energy = power; l.color = color
    o = bpy.data.objects.new("luz", l); scene.collection.objects.link(o); o.location = (cx + x, cy + y, z); o.rotation_euler = (Vector((cx + look[0], cy + look[1], look[2])) - o.location).to_track_quat("-Z", "Y").to_euler()


# Noite de operação: céu frio por cima e o farol quente da locomotiva por baixo, à direita.
light(-W * 0.35, H * 0.9 + 1.5, 4.0, W * 1.3, 1.6, 420, (0.80, 0.90, 1.0)); light(W * 0.55 + 1.2, -H * 0.8 - 0.8, 2.2, 2.0, 1.2, 330, (1.0, 0.66, 0.34)); light(-W * 0.6 - 1.5, 0.2, 1.2, 0.8, 3.0, 150, (0.72, 0.84, 1.0))
world = bpy.data.worlds.new("céu"); scene.world = world; world.use_nodes = True; t = world.node_tree; bg = next(n for n in t.nodes if n.type == "BACKGROUND")
# Metal de frente reflete o que está atrás da câmera: faixa clara no alto, escuro no meio, como num estúdio.
geo = node(t, "ShaderNodeTexCoord"); sep = node(t, "ShaderNodeSeparateXYZ"); t.links.new(geo.outputs["Generated"], sep.inputs[0]); r = node(t, "ShaderNodeValToRGB"); mp = node(t, "ShaderNodeMapRange"); mp.inputs["From Min"].default_value = -0.7; mp.inputs["From Max"].default_value = 0.7
t.links.new(sep.outputs["Y"], mp.inputs["Value"]); t.links.new(mp.outputs[0], r.inputs[0]); e = r.color_ramp.elements; e[0].position = 0.0; e[0].color = (0.10, 0.07, 0.05, 1); e[1].position = 1.0; e[1].color = (0.75, 0.86, 1.0, 1)
for at, c in ((0.42, (0.16, 0.15, 0.15, 1)), (0.55, (0.42, 0.45, 0.5, 1))): n = e.new(at); n.color = c
t.links.new(r.outputs[0], bg.inputs[0]); bg.inputs[1].default_value = 0.9

scene.render.engine = "CYCLES"; scene.cycles.device = "CPU"; scene.cycles.samples = samples; scene.cycles.use_denoising = True; scene.cycles.max_bounces = 5; scene.render.film_transparent = True; scene.render.threads_mode = "FIXED"; scene.render.threads = max(2, os.cpu_count() // 2)
scene.view_settings.view_transform = "AgX"; scene.view_settings.look = "AgX - Medium High Contrast"; scene.view_settings.exposure = {"symbol": -1.35, "wide": -0.45, "stacked": -0.8}[what]  # as luzes ficam mais perto nas marcas menores
scene.render.resolution_x = int(width); scene.render.resolution_y = round(int(width) * H / W); scene.render.image_settings.file_format = "PNG"; scene.render.image_settings.color_mode = "RGBA"; scene.render.filepath = os.path.abspath(out)
bpy.ops.render.render(write_still=True)
