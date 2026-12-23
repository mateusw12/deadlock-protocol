"""Folha de quadros de clipes do Mesh2Motion: clip_sheet.py -- <saida> <vista> <clipe,...>"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bl import *; import mh
from mathutils import Vector
out, view, clips = sys.argv[-3], sys.argv[-2], sys.argv[-1].split(',')
sc = reset(); M = os.path.join(mh.CACHE, 'm2m')
bpy.ops.import_scene.gltf(filepath=M + '/model.glb')
arm = next(o for o in sc.objects if o.type == 'ARMATURE'); me = [o for o in sc.objects if o.type == 'MESH']
for o in me: o.hide_render = 'cosphere' in o.name.lower()
N = 10; sc.render.fps = 24
sheets = []
for c in clips:
    old = set(bpy.data.actions); keep = set(sc.objects)
    bpy.ops.import_scene.gltf(filepath=f'{M}/{c}.glb')
    act = next(a for a in bpy.data.actions if a not in old)
    for o in list(sc.objects):
        if o not in keep: bpy.data.objects.remove(o)
    arm.animation_data_create(); arm.animation_data.action = act
    if act.slots: arm.animation_data.action_slot = act.slots[0]
    a, b = act.frame_range; dg = bpy.context.evaluated_depsgraph_get(); objs = []
    for i in range(N):
        sc.frame_set(int(round(a + (b - a) * i / (N - 1)))); dg.update()
        for o in me:
            if o.hide_render: continue
            m = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); q = bpy.data.objects.new('p', m); q.matrix_world = o.matrix_world.copy()
            q.location += Vector((i * 1.3, 0, 0)) if view == 'front' else Vector((0, i * 1.3, 0)); sc.collection.objects.link(q); objs.append(q)
    for o in me: o.hide_viewport = False
    vis = [o for o in me if not o.hide_render]
    for o in vis: o.hide_render = True
    if view == 'front': shot(f'{out}_{c}', ((0, -1, .1),), (1.3 * (N - 1) / 2, 0, .9), 1.3 * N, (1500, 260))
    else: shot(f'{out}_{c}', ((1, 0, .1),), (0, 1.3 * (N - 1) / 2, .9), 1.3 * N, (1500, 260))
    for o in vis: o.hide_render = False
    for o in objs: bpy.data.objects.remove(o)
    sheets.append(f'{out}_{c}.png')
ims = [bpy.data.images.load(p) for p in sheets]; W, H = ims[0].size
A = np.concatenate([np.array(i.pixels[:], F).reshape(H, W, 4) for i in reversed(ims)]); im = bpy.data.images.new('s', W, len(ims) * H); im.pixels.foreach_set(A.ravel()); im.filepath_raw = out + '.png'; im.file_format = 'PNG'; im.save()
for p in sheets: os.remove(p)
