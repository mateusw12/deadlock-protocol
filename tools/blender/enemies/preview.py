"""blender -b --factory-startup --python preview.py -- file.glb outprefix [views|poses|close|lod|check ...]"""
import sys, math, json
import bpy
import numpy as np
from mathutils import Matrix, Vector, Quaternion

a = sys.argv[sys.argv.index('--') + 1:]
GLB, OUT, WHAT = a[0], a[1], a[2:] or ['views', 'poses']
BONES = 'hips spine chest neck head shoulder_l upper_arm_l forearm_l hand_l shoulder_r upper_arm_r forearm_r hand_r thigh_l shin_l foot_l thigh_r shin_r foot_r'.split()
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
bpy.ops.import_scene.gltf(filepath=GLB)
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
lod0 = bpy.data.objects['lod0']; lod1 = bpy.data.objects['lod1']
for o in list(bpy.data.objects):
    if o.type == 'MESH' and o not in (lod0, lod1): bpy.data.objects.remove(o)
sc = bpy.context.scene
REST = {b.name: b.matrix_local.copy() for b in arm.data.bones}
HEAD = {n: REST[n].translation.copy() for n in REST}
PAR = {b.name: (b.parent.name if b.parent else None) for b in arm.data.bones}


def R(axis, deg): return Matrix.Rotation(math.radians(deg), 3, axis)


def apply_pose(ob, Rw, hip=Vector((0, 0, 0))):
    pose, head = {}, {}
    for n in BONES:
        p = PAR[n]
        head[n] = HEAD[n] + hip if p is None else head[p] + Rw[p] @ (HEAD[n] - HEAD[p])
        pose[n] = Matrix.Translation(head[n]) @ (Rw[n] @ REST[n].to_3x3()).to_4x4()
        pb = ob.pose.bones[n]
        base = REST[n] if p is None else pose[p] @ REST[p].inverted() @ REST[n]
        pb.matrix_basis = base.inverted() @ pose[n]
    return head


def fr(x, y):
    x = x.normalized(); y = (y - x * y.dot(x)).normalized()
    return Matrix((x, y, x.cross(y))).transposed()


def limb(Rw, head, up, mid, end, target, pole):
    s = head[up]; l1 = (HEAD[mid] - HEAD[up]).length; l2 = (HEAD[end] - HEAD[mid]).length
    v = target - s; D = min(v.length, (l1 + l2) * .999); v = v.normalized()
    c = (l1 * l1 + D * D - l2 * l2) / (2 * l1 * D)
    pol = (pole - v * pole.dot(v)).normalized()
    e = s + v * (l1 * c) + pol * (l1 * math.sqrt(max(0, 1 - c * c)))
    w = s + v * D
    n = (e - s).cross(w - e)
    d1, d2 = HEAD[mid] - HEAD[up], HEAD[end] - HEAD[mid]
    n0 = d1.cross(d2)
    Rw[up] = fr(e - s, n) @ fr(d1, n0).transposed()
    Rw[mid] = fr(w - e, n) @ fr(d2, n0).transposed()


def fk(Rw, hip):
    h = {}
    for n in BONES:
        p = PAR[n]
        h[n] = HEAD[n] + hip if p is None else h[p] + Rw[p] @ (HEAD[n] - HEAD[p])
    return h


def pose(kind):
    Rw = {}
    I = Matrix.Identity(3)
    L = {n: I for n in BONES}
    hip = Vector((0, 0, 0))
    leg = {}
    if kind == 'run':
        L['hips'] = R('X', -10); L['spine'] = R('X', -6); L['chest'] = R('X', -4) @ R('Z', 10); L['head'] = R('X', 12)
        leg = {'r': (75, -95, 10), 'l': (-18, -38, -18)}; hip.z = -.03
    elif kind == 'crouch':
        L['hips'] = R('X', -12); L['spine'] = R('X', -10); L['chest'] = R('X', -6); L['neck'] = R('X', 8); L['head'] = R('X', 12)
        leg = {'r': (108, -118, 22), 'l': (62, -128, 34)}; hip.z = -.50
    for s, (t, k, f) in leg.items():
        L['thigh_' + s] = R('X', t); L['shin_' + s] = R('X', k); L['foot_' + s] = R('X', f)
    for n in BONES:
        Rw[n] = (Rw[PAR[n]] if PAR[n] else I) @ L[n]
    h = fk(Rw, hip)
    c = Rw['chest']
    base = h['chest']
    k = HEAD['head'].z / 1.585
    if kind in ('aim', 'crouch'):
        tr = base + c @ Vector((.13, .24, .165)) * k; tl = base + c @ Vector((-.02, .47, .175)) * k
        gr = c @ fr(Vector((-.25, .97, 0)), Vector((0, 0, 1))); gl = c @ fr(Vector((.55, .80, .1)), Vector((-.8, .5, 0)))
    else:
        tr = base + c @ Vector((.30, -.02, -.02)) * k; tl = base + c @ Vector((-.20, .30, .10)) * k
        gr = c @ fr(Vector((-.1, .9, -.3)), Vector((-.1, .3, .9))); gl = c @ fr(Vector((.2, .8, .5)), Vector((0, -.5, .9)))
    limb(Rw, h, 'upper_arm_r', 'forearm_r', 'hand_r', tr, c @ Vector((.55, -.2, -.8)))
    limb(Rw, h, 'upper_arm_l', 'forearm_l', 'hand_l', tl, c @ Vector((-.45, -.1, -.9)))
    for s, g in (('r', gr), ('l', gl)):
        d = HEAD['hand_' + s] - HEAD['forearm_' + s]
        Rw['hand_' + s] = g @ fr(d, Vector((0, 1, 0))).transposed()
    return Rw, hip


def inst(x, rz, pk=None, mesh=lod0):
    A2 = arm.copy(); A2.data = arm.data; sc.collection.objects.link(A2)
    m = mesh.copy(); sc.collection.objects.link(m); m.parent = A2; m.hide_render = False
    for md in m.modifiers:
        if md.type == 'ARMATURE': md.object = A2
    for pb in A2.pose.bones: pb.matrix_basis = Matrix()
    if pk:
        Rw, hip = pose(pk); apply_pose(A2, Rw, hip)
        if pk in ('aim', 'crouch'):
            me = bpy.data.meshes.new('g'); import bmesh
            bm = bmesh.new()
            for c, s in (((.0, .55, .04), (.045, .62, .06)), ((.0, .20, .02), (.045, .30, .05)), ((0, .42, -.05), (.03, .05, .16)), ((0, .98, .045), (.02, .35, .02))):
                bmesh.ops.create_cube(bm, size=1, matrix=Matrix.Translation(c) @ Matrix.Diagonal((*s, 1)))
            bm.to_mesh(me); g = bpy.data.objects.new('g', me); sc.collection.objects.link(g)
            g.parent = A2
            h = fk(Rw, hip); g.matrix_local = Matrix.Translation(h['hand_r'] + Rw['chest'] @ Vector((-.035, -.17, .02))) @ Rw['chest'].to_4x4()
    A2.rotation_mode = 'XYZ'; A2.location = (x, 0, 0); A2.rotation_euler = (0, 0, math.radians(rz))
    return A2


def setup(w, h, cx, cz, ortho, samples=24, dark=False):
    for o in (lod0, lod1): o.hide_render = True
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = samples; sc.cycles.use_denoising = True
    sc.render.resolution_x, sc.render.resolution_y = w, h
    sc.view_settings.view_transform = 'AgX'
    W = bpy.data.worlds.new('w'); sc.world = W; W.use_nodes = True
    W.node_tree.nodes['Background'].inputs[0].default_value = (.32, .36, .42, 1); W.node_tree.nodes['Background'].inputs[1].default_value = .55 if not dark else .06
    for rot, e, col, ang in (((48, 0, 150), 3.2, (1, .95, .86), 6), ((65, 0, -60 + 0), 1.6 if not dark else 2.2, (.6, .75, 1), 10), ((60, 0, 215), .8, (.8, .85, 1), 25)):
        l = bpy.data.lights.new('s', 'SUN'); l.energy = e * (1 if not dark else .35); l.color = col; l.angle = math.radians(ang)
        o = bpy.data.objects.new('s', l); o.rotation_euler = [math.radians(q) for q in rot]; sc.collection.objects.link(o)
    me = bpy.data.meshes.new('fl'); me.from_pydata([(-30, -30, 0), (30, -30, 0), (30, 30, 0), (-30, 30, 0)], [], [(0, 1, 2, 3)])
    fl = bpy.data.objects.new('fl', me); sc.collection.objects.link(fl)
    m = bpy.data.materials.new('fl'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (.12, .12, .125, 1); me.materials.append(m)
    cam = bpy.data.cameras.new('c'); cam.type = 'ORTHO'; cam.ortho_scale = ortho
    co = bpy.data.objects.new('c', cam); sc.collection.objects.link(co); sc.camera = co
    co.location = (cx, 12, cz + 1.05); co.rotation_euler = (math.radians(85), 0, math.radians(180))
    return co


def clear():
    for o in list(bpy.data.objects):
        if o not in (arm, lod0, lod1): bpy.data.objects.remove(o)


def shot(tag):
    sc.render.filepath = f'{OUT}_{tag}.png'; bpy.ops.render.render(write_still=True)


if 'cull' in WHAT:
    # show single-sided rendering like three.js FrontSide: back faces glow magenta
    for m in lod0.data.materials:
        nt = m.node_tree; out = next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL'); src = out.inputs[0].links[0].from_socket
        mx = nt.nodes.new('ShaderNodeMixShader'); g = nt.nodes.new('ShaderNodeNewGeometry'); e = nt.nodes.new('ShaderNodeEmission')
        e.inputs[0].default_value = (1, 0, 1, 1); e.inputs[1].default_value = 3
        nt.links.new(g.outputs['Backfacing'], mx.inputs[0]); nt.links.new(src, mx.inputs[1]); nt.links.new(e.outputs[0], mx.inputs[2]); nt.links.new(mx.outputs[0], out.inputs[0])
    OUT += '_cull'


# camera sits at +Y looking -Y, image right = -X
if 'views' in WHAT:
    co = setup(1900, 820, -2.1, .93, 5.0)
    for x, r in ((0, 0), (-1.45, -40), (-2.55, -90), (-3.75, 180)): inst(x, r)
    co.location.x = -1.9; shot('views'); clear()
if 'poses' in WHAT:
    co = setup(1900, 820, 0, .93, 5.0)
    for x, r, k in ((0.1, -60, 'run'), (-1.15, -35, 'aim'), (-2.35, -90, 'aim'), (-3.45, -50, 'crouch'), (-4.4, 130, 'crouch')): inst(x, r, k)
    co.location.x = -2.1; shot('poses'); clear()
if 'close' in WHAT:
    co = setup(1800, 900, 0, 1.45, 1.9, 40)
    inst(0, -25); inst(-.95, 150)
    co.location.x = -.45; shot('close'); clear()
if 'aimclose' in WHAT:
    co = setup(1500, 900, 0, 1.3, 1.9, 40)
    inst(0, -35, 'aim'); inst(-.95, 40, 'aim')
    co.location.x = -.45; shot('aimclose'); clear()
if 'lod' in WHAT:
    co = setup(1300, 820, 0, .93, 3.4)
    inst(0, -25, None, lod1); inst(-1.3, 150, None, lod1); inst(-2.3, -60, 'run', lod1)
    co.location.x = -1.15; shot('lod'); clear()
if 'check' in WHAT:
    assert sorted(BONES) == sorted(b.name for b in arm.data.bones), [b.name for b in arm.data.bones]
    rep = {}
    for o in (lod0, lod1):
        me = o.data; me.calc_loop_triangles()
        w = np.array([sum(g.weight for g in v.groups) for v in me.vertices]); c = max(len([g for g in v.groups if g.weight > 0]) for v in me.vertices)
        V = np.array([o.matrix_world @ v.co for v in me.vertices])
        rep[o.name] = dict(tris=len(me.loop_triangles), verts=len(me.vertices), minz=round(V[:, 2].min(), 4), maxz=round(V[:, 2].max(), 3),
                           x=[round(V[:, 0].min(), 3), round(V[:, 0].max(), 3)], wsum=[round(w.min(), 4), round(w.max(), 4)], maxinf=c, mats=[m.name for m in me.materials])
    rep['facing toe y'] = round(float(max((o.matrix_world @ v.co).y for v in lod0.data.vertices if v.co.z < .05)), 3)
    print('CHECK', json.dumps(rep, default=float))
if 'lineup' in WHAT:
    # all three next to each other, dim level lighting: preview.py -- scout.glb out lineup heavy.glb marksman.glb
    def swap(path):
        global arm, lod0, lod1, REST, HEAD, PAR
        for o in list(bpy.data.objects):
            if o in (lod0, lod1): o.name = 'old'
        bpy.ops.import_scene.gltf(filepath=path)
        sel = bpy.context.selected_objects
        arm = next(o for o in sel if o.type == 'ARMATURE')
        lod0 = next(o for o in sel if o.name.startswith('lod0')); lod1 = next(o for o in sel if o.name.startswith('lod1'))
        for o in list(bpy.data.objects):
            if o.type == 'MESH' and o.name.startswith('Icosphere'): bpy.data.objects.remove(o)
        lod0.hide_render = lod1.hide_render = True
        REST = {b.name: b.matrix_local.copy() for b in arm.data.bones}; HEAD = {n: REST[n].translation.copy() for n in REST}
    co = setup(1900, 900, 0, 1.0, 5.2, 48, dark=True)
    others = [x for x in WHAT if x.endswith('.glb')]
    inst(1.9, -20, 'aim'); inst(1.05, 160)
    swap(others[0]); inst(.2, -20, 'aim', lod0); inst(-.7, 160, None, lod0)
    swap(others[1]); inst(-1.55, -20, 'aim', lod0); inst(-2.4, 160, None, lod0)
    co.location.x = -.25; shot('lineup')
