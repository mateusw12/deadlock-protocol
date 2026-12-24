"""Desenha as poses do sim no soldado: pose_sheet.py -- <soldado.blend> <sim.bin> <saida.jpg> <colunas> <graus> <pose,pose/*,...>. Arma: GLB da web.
De perto: FOTO=largura,altura do quadro em metros; cada pose vira nome@graus@altura_do_centro, com a malha LOD0 e luz de estúdio."""
import sys, os, struct, fnmatch, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, numpy as np
from mathutils import Vector, Matrix
import mh
blend, simf, out, cols, deg, want = sys.argv[sys.argv.index('--') + 1:]; cols = int(cols); F = np.float32
b = open(simf, 'rb').read(); o = 0
def i32():
    global o; v = struct.unpack_from('<i', b, o)[0]; o += 4; return v
def txt():
    global o; n = b[o]; o += 1; s = b[o:o + n].decode(); o += n; return s
n, nb = i32(), i32(); bones = [txt() for _ in range(nb)]; P = {}
for _ in range(n): k = txt(); P[k] = np.frombuffer(b, '<f4', 16 + nb * 7, o).copy(); o += (16 + nb * 7) * 4
FOTO = [float(x) for x in os.environ['FOTO'].split(',')] if 'FOTO' in os.environ else None
shots = [w.split('@') for w in want.split(',')] if FOTO else []
names = [w[0] for w in shots] or [k for w in want.split(',') for k in P if fnmatch.fnmatch(k, w)]
WID = 'none pistol smg carbine shotgun marksman revolver bullpup drum dmr lmg autopistol pdw battle scout lever rotary minigun pump antimat precision knife karambit'.split()
bpy.ops.wm.open_mainfile(filepath=blend); sc = bpy.context.scene; src = next(q for q in sc.objects if q.name.endswith('_LOD0' if FOTO else '_LOD1')); arm = next(q for q in sc.objects if q.type == 'ARMATURE')
me = src.data; V = np.empty(len(me.vertices) * 3, F); me.vertices.foreach_get('co', V); V = V.reshape(-1, 3); W = np.zeros((len(V), nb), F); gi = {g.index: bones.index(g.name) for g in src.vertex_groups}
for v in me.vertices:
    for g in v.groups: W[v.index, gi[g.group]] = g.weight
W /= W.sum(1, keepdims=True); hd = np.array([arm.data.bones[k].head_local for k in bones], F)
# Blender (+Y frente) <-> Unity (+Z frente): troca Y com Z
S = np.array([[1, 0, 0], [0, 0, 1], [0, 1, 0]], F)
def rm(q): x, y, z, w = q; return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]], F)
scale = hd[bones.index('pelvis'), 2] / .942
guns = {}
def gun(k):
    if k not in guns:
        keep = set(sc.objects); ob = []
        try: bpy.ops.import_scene.gltf(filepath=os.path.join(mh.HERE, '..', '..', '..', 'public', 'assets', 'models', 'weapons', k + '.glb'))
        except Exception as e: print('sem arma', k, e)
        for q in [q for q in sc.objects if q not in keep]:
            if q.type == 'MESH': ob.append((q.data, q.matrix_world.copy(), q))
        guns[k] = ob
    return guns[k]
for q in sc.objects: q.hide_render = True
rows = math.ceil(len(names) / cols); DX, DZ = FOTO or (1.35, 2.15); cz = Matrix.Rotation(math.radians(deg if isinstance(deg, float) else float(deg)), 4, 'Z')
for i, k in enumerate(names):
    d = P[k]; B = d[16:].reshape(nb, 7); R = np.array([S @ rm(q[3:]) @ S for q in B]); p = np.array([S @ q[:3] for q in B]) * 1
    X = np.einsum('vb,bvi->vi', W, np.stack([(V - hd[j]) @ R[j].T + p[j] for j in range(nb)])); m = me.copy(); m.vertices.foreach_set('co', X.astype(F).ravel()); m.update()
    if FOTO: cz = Matrix.Translation((0, 0, .95 - float(shots[i][2]))) @ Matrix.Rotation(math.radians(float(shots[i][1])), 4, 'Z') @ Matrix.Translation((-(p[bones.index('spine_03')][0]) * 1., -(p[bones.index('spine_03')][1]), 0))
    M = Matrix.Translation((i % cols * DX * (1.6 if FOTO else 1), 0, -(i // cols) * DZ)) @ cz; q = bpy.data.objects.new('p', m); q.matrix_world = M; sc.collection.objects.link(q)
    w = WID[int(d[15])]
    if w != 'none' and not k.startswith('granada'):
        G = np.eye(4); G[:3, :3] = S @ rm(d[3:7]) @ S; G[:3, 3] = S @ d[:3]
        for data, mw, _ in gun(w): g = bpy.data.objects.new('g', data); g.matrix_world = M @ Matrix(G) @ mw; sc.collection.objects.link(g)
for ob in guns.values():
    for _, _, q in ob: q.hide_render = True
if FOTO:                # um quadro por pose, lado a lado
    import forge
    from bl import F as _
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'GPU' if forge.gpu() else 'CPU'; sc.cycles.samples = 40; sc.cycles.use_denoising = True; w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.42, .48, .56, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .75
    for e, a, rot in ((3.2, .08, (50, 0, 35)), (1.2, .5, (60, 0, -60))): l = bpy.data.lights.new('s', 'SUN'); l.energy = e; l.angle = a; q = bpy.data.objects.new('s', l); q.rotation_euler = [math.radians(r) for r in rot]; sc.collection.objects.link(q)
    cd = bpy.data.cameras.new('c'); cam = bpy.data.objects.new('c', cd); sc.collection.objects.link(cam); sc.camera = cam; cd.lens = 85; cam.rotation_euler = (math.radians(90), 0, 0); wpx = int(1500 / len(names)); sc.render.resolution_x, sc.render.resolution_y = wpx, int(wpx * DZ / DX); sc.view_settings.view_transform = 'AgX'; ims = []
    cd.sensor_fit = 'HORIZONTAL'; allo = [q for q in sc.objects if q.type == 'MESH' and not q.hide_render]
    for i in range(len(names)):
        cam.location = (i * DX * 1.6, -DX * 85 / 36, .95); sc.render.filepath = f'{out}_{i}.png'; bpy.ops.render.render(write_still=True); im = bpy.data.images.load(f'{out}_{i}.png'); a = np.empty(im.size[0] * im.size[1] * 4, F); im.pixels.foreach_get(a); ims.append(a.reshape(im.size[1], im.size[0], 4)); os.remove(f'{out}_{i}.png')
    a = np.concatenate(ims, 1); im = bpy.data.images.new('s', a.shape[1], a.shape[0]); im.pixels.foreach_set(a.ravel()); im.filepath_raw = out; im.file_format = 'JPEG'; im.save(); print('ok:', names); sys.exit(0)
sc.render.engine = 'BLENDER_EEVEE'; w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.5, .55, .62, 1)
l = bpy.data.lights.new('s', 'SUN'); l.energy = 3; q = bpy.data.objects.new('s', l); q.rotation_euler = (math.radians(50), 0, math.radians(35)); sc.collection.objects.link(q)
cd = bpy.data.cameras.new('c'); cam = bpy.data.objects.new('c', cd); sc.collection.objects.link(cam); sc.camera = cam; cd.type = 'ORTHO'; cd.ortho_scale = max(cols * DX, rows * DZ); cd.clip_end = 60
cam.location = ((cols - 1) * DX / 2, -20, .95 - (rows - 1) * DZ / 2); cam.rotation_euler = (math.radians(90), 0, 0); px = 1500 / max(cols * DX, 1); sc.render.resolution_x = 1500; sc.render.resolution_y = int(rows * DZ * px); sc.eevee.taa_render_samples = 8
if sc.render.resolution_y > 1500: s = 1500 / sc.render.resolution_y; sc.render.resolution_x = int(1500 * s); sc.render.resolution_y = 1500
sc.render.image_settings.file_format = 'JPEG'; sc.render.filepath = out; bpy.ops.render.render(write_still=True); print('ok:', len(names), names)
