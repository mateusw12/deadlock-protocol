"""Folha das fardas: outfit_sheet.py -- <arquivo.blend> <pasta das cores> <função> <saída.jpg> <id,id,...>
Fileiras de três, frente e costas de cada farda; os nomes entram depois, em outfit_labels.py."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, math, forge
from mathutils import Vector
src, tex, role, out, ids = sys.argv[sys.argv.index('--') + 1:]; ids = ids.split(','); bpy.ops.wm.open_mainfile(filepath=src); sc = bpy.context.scene
base = next(o for o in sc.objects if o.name.endswith('_LOD0')); top = max(v.co.z for v in base.data.vertices); mat = base.data.materials[0]
for o in sc.objects: o.hide_render = True
def put(i, id_, x, rz):
    me = base.data.copy(); m = mat.copy(); im = bpy.data.images.load(f'{tex}/{id_}_{role}_color.png', check_existing=True); im.alpha_mode = 'CHANNEL_PACKED'; bs = m.node_tree.nodes['Principled BSDF'] if 'Principled BSDF' in m.node_tree.nodes else next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    bs.inputs['Base Color'].links[0].from_node.image = im; me.materials.clear(); me.materials.append(m); q = bpy.data.objects.new('i', me); q.location = (x, 0, 0); q.rotation_euler = (0, 0, math.radians(rz)); sc.collection.objects.link(q); return q
sc.render.engine = 'CYCLES'; sc.cycles.device = 'GPU' if forge.gpu() else 'CPU'; sc.cycles.samples = 32; sc.cycles.use_denoising = True
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; b = w.node_tree.nodes['Background']; b.inputs[0].default_value = (.50, .54, .60, 1); b.inputs[1].default_value = .9
for e, s, rot in ((3.2, .08, (50, 0, 35)), (1.3, .5, (60, 0, -60))):
    l = bpy.data.lights.new('s', 'SUN'); l.energy = e; l.angle = s; o = bpy.data.objects.new('s', l); o.rotation_euler = [math.radians(r) for r in rot]; sc.collection.objects.link(o)
bpy.ops.mesh.primitive_plane_add(size=30); p = bpy.context.object; g = bpy.data.materials.new('g'); g.use_nodes = True; n = g.node_tree.nodes['Principled BSDF']; n.inputs[0].default_value = (.24, .24, .24, 1); n.inputs['Roughness'].default_value = .9; p.data.materials.append(g)
cd = bpy.data.cameras.new('c'); cam = bpy.data.objects.new('c', cd); sc.collection.objects.link(cam); sc.camera = cam; cd.lens = 100; span = 6.3; c = top / 2 + .02; cam.location = (0, -span * 100 / 36, c + .5); cam.rotation_euler = (Vector((0, 0, c)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
sc.render.resolution_x, sc.render.resolution_y = 2100, 730; sc.view_settings.view_transform = 'AgX'; sc.render.image_settings.file_format = 'PNG'
for r in range(0, len(ids), 3):
    obs = [put(i, k, (i - 1) * 2.06 + dx, rz) for i, k in enumerate(ids[r:r + 3]) for dx, rz in ((-.46, 155), (.50, -20))]
    sc.render.filepath = f'{out}_{r // 3}.png'; bpy.ops.render.render(write_still=True)
    for o in obs: bpy.data.objects.remove(o)
