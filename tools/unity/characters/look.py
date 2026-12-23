"""Fotos do personagem pronto: look.py -- <arquivo.blend> <saida> <modo: full|close|back|legs|waist|lods> [largura altura]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, math
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]; bpy.ops.wm.open_mainfile(filepath=a[0]); out, mode = a[1], a[2]; W, HH = (int(a[3]), int(a[4])) if len(a) > 4 else (1400, 800)
sc = bpy.context.scene; lods = sorted([o for o in sc.objects if '_LOD' in o.name], key=lambda o: o.name); base = lods[0]; top = max(v.co.z for v in base.data.vertices)
for o in sc.objects: o.hide_render = True
def inst(o, x, rz):
    q = bpy.data.objects.new('i', o.data); q.location = (x, 0, 0); q.rotation_euler = (0, 0, math.radians(rz)); sc.collection.objects.link(q); return q
if mode == 'full': [inst(base, (i - 1.5) * 1.12, r) for i, r in enumerate((180, 145, 90, 0))]; span, c = 4.4, top / 2
elif mode == 'lods': [inst(o, (i - 1.5) * 1.12, 160) for i, o in enumerate(lods)]; span, c = 4.4, top / 2
elif mode == 'close': [inst(base, (i - 1) * .62, r) for i, r in enumerate((180, 140, 80))]; span, c = 1.7, top - .24
elif mode == 'back': [inst(base, (i - 1) * .75, r) for i, r in enumerate((0, 40, 215))]; span, c = 2.1, top - .55
elif mode == 'waist': [inst(base, (i - 1) * .55, r) for i, r in enumerate((180, 110, 10))]; span, c = 1.6, top * .57
elif mode == 'legs': [inst(base, (i - 1) * .75, r) for i, r in enumerate((180, 130, 20))]; span, c = 2.1, .5
sc.render.engine = 'CYCLES'; import forge; sc.cycles.device = 'GPU' if forge.gpu() else 'CPU'; sc.cycles.samples = 40; sc.cycles.use_denoising = True
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.42, .48, .56, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .75
for e, s, rot in ((3.2, .08, (50, 0, 35)), (1.2, .5, (60, 0, -60))):
    l = bpy.data.lights.new('s', 'SUN'); l.energy = e; l.angle = s; o = bpy.data.objects.new('s', l); o.rotation_euler = [math.radians(r) for r in rot]; sc.collection.objects.link(o)
bpy.ops.mesh.primitive_plane_add(size=30); p = bpy.context.object; m = bpy.data.materials.new('g'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (.20, .20, .20, 1); m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .9; p.data.materials.append(m)
cd = bpy.data.cameras.new('c'); cam = bpy.data.objects.new('c', cd); sc.collection.objects.link(cam); sc.camera = cam; cd.lens = 85; d = span * 85 / 36; cam.location = (0, -d, c + .15 * span / 4); cam.rotation_euler = (Vector((0, 0, c)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
sc.render.resolution_x, sc.render.resolution_y = W, HH; sc.view_settings.view_transform = 'AgX'; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 88; sc.render.filepath = out; bpy.ops.render.render(write_still=True)
