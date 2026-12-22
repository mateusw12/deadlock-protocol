"""Imagem de conceito de uma fase. Uso: blender -b --python tools/blender/preview.py -- <fase> <saida.png> x y z  tx ty tz [exposicao]"""
import bpy, sys, os, math
sys.path.insert(0, os.path.dirname(__file__))
import scene as S
a = sys.argv[sys.argv.index('--')+1:]
L, lit, rt = S.build(a[0]); s = bpy.context.scene
v = [float(x) for x in a[2:]]
c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); c.location = S.b(v[:3]); c.rotation_mode = 'QUATERNION'; c.rotation_quaternion = (S.b(v[3:6])-S.b(v[:3])).to_track_quat('-Z', 'Y')
c.data.sensor_fit = 'VERTICAL'; c.data.angle = math.radians(62); s.collection.objects.link(c); s.camera = c
s.cycles.samples = 40; s.cycles.use_denoising = True; s.cycles.max_bounces = 5; s.view_settings.exposure = v[6] if len(v) > 6 else 0
s.render.resolution_x = 1280; s.render.resolution_y = 720; s.render.filepath = a[1]; bpy.ops.render.render(write_still=True)
