"""Estudo do rosto sem equipamento: facelook.py -- <time> <função> <saida.jpg>"""
import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy; import numpy as np
from mathutils import Vector
import forge, face, fit
from bl import reset, mesh
team, role, out = sys.argv[sys.argv.index('--') + 1:]; sc = reset(); B = fit.Fit(role, team); H = B.H
wh = H.W[:, B.bi['head']] + H.W[:, B.bi['neck_01']]; fq = [f for f in H.groups['body'] if len(f[0]) == 4 and all(wh[i] > .2 for i in f[0])]
ix, inv = np.unique([f[0] for f in fq], return_inverse=True); ob = mesh('h', H.V[ix], inv.reshape(-1, 4)); u = ob.data.uv_layers.new(name='u'); u.data.foreach_set('uv', face.to01(H.uv[np.array([f[1] for f in fq])]).ravel())
m = ob.modifiers.new('s', 'SUBSURF'); m.levels = m.render_levels = 3; m.uv_smooth = 'NONE'
eyes = [(B.eye * np.array([sg, 1, 1]), .0148 * B.kh) for sg in (1, -1)]; c, h = face.paint(H, B.hd, team, role, eyes)
mt = bpy.data.materials.new('p'); mt.use_nodes = True; N, L = mt.node_tree.nodes, mt.node_tree.links; b = N['Principled BSDF']; t = N.new('ShaderNodeTexImage'); t.image = face.as_image('c', c, True); L.new(t.outputs[0], b.inputs[0]); b.inputs['Roughness'].default_value = .52
t = N.new('ShaderNodeTexImage'); t.image = face.as_image('h', h, False); bp = N.new('ShaderNodeBump'); bp.inputs['Distance'].default_value = .00012; L.new(t.outputs[0], bp.inputs['Height']); L.new(bp.outputs[0], b.inputs['Normal']); ob.data.materials.append(mt)
for ec, er in eyes:
    bpy.ops.mesh.primitive_uv_sphere_add(radius=er, location=ec, segments=48, ring_count=24); e = bpy.context.object; e.data.shade_smooth(); mt = bpy.data.materials.new('e'); mt.use_nodes = True; mt.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (.5, .45, .42, 1); mt.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .15; e.data.materials.append(mt)
    bpy.ops.mesh.primitive_uv_sphere_add(radius=.0059, location=ec + np.array([0, er - .0010, 0])); e = bpy.context.object; e.scale = (1, .28, 1); mt = bpy.data.materials.new('i'); mt.use_nodes = True; mt.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (.03, .015, .008, 1); mt.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .1; e.data.materials.append(mt)
src = [o for o in sc.objects if o.type == 'MESH']
for i, rz in enumerate((180, 140, 90)):
    for o in src: q = bpy.data.objects.new('i', o.data); q.matrix_world = __import__('mathutils').Matrix.Translation(((i - 1) * .30, 0, 0)) @ __import__('mathutils').Matrix.Rotation(math.radians(rz), 4, 'Z') @ __import__('mathutils').Matrix.Translation((0, -.05, 0)) @ o.matrix_basis; [setattr(k := q.modifiers.new('s', 'SUBSURF'), a, 3) for a in ('levels', 'render_levels')] if o is ob else None; sc.collection.objects.link(q)
for o in src: o.hide_render = True
sc.render.engine = 'CYCLES'; sc.cycles.device = 'GPU' if forge.gpu() else 'CPU'; sc.cycles.samples = 48; sc.cycles.use_denoising = True
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.42, .48, .56, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .7
for e, s, rot in ((3.2, .08, (50, 0, 35)), (1.2, .5, (60, 0, -60))): l = bpy.data.lights.new('s', 'SUN'); l.energy = e; l.angle = s; o = bpy.data.objects.new('s', l); o.rotation_euler = [math.radians(r) for r in rot]; sc.collection.objects.link(o)
cd = bpy.data.cameras.new('c'); cam = bpy.data.objects.new('c', cd); sc.collection.objects.link(cam); sc.camera = cam; cd.lens = 100; z = B.eye[2] - .03; cam.location = (0, -2.45, z + .02); cam.rotation_euler = (Vector((0, 0, z)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
sc.render.resolution_x, sc.render.resolution_y = 1500, 640; sc.view_settings.view_transform = 'AgX'; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 90; sc.render.filepath = out; bpy.ops.render.render(write_still=True); print('ok:')
