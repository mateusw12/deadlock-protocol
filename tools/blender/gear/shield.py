"""Police ballistic shield. blender -b --factory-startup -t 8 --python shield.py -- <out.glb> <shape|full> <preview dir>
Millimetres: +X right, +Y away from the bearer, +Z up. Origin: centre of the vertical grip."""
import bpy, bmesh, sys, os
from math import radians, pi
from mathutils import Vector
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE, '../weapons'))
import wlib
from wlib import *

OUT, mode, SCR = sys.argv[sys.argv.index('--') + 1:][:3]
sc = reset()
wlib.DEFAULT['fine'] = .8
wlib.PAL.update(
    plate=dict(col=(.030, .034, .040), col2=(.046, .051, .058), rough=.56, metal=0, wear=.55, wear_col=(.17, .175, .18), scratch=.7, grain=.35, dirt=.7, cloud=.8),
    rubber=dict(col=(.018, .018, .019), col2=(.028, .028, .028), rough=.82, metal=0, wear=.35, wear_col=(.10, .10, .10), scratch=.2, stipple=.5),
    frame=dict(col=(.050, .053, .057), rough=.42, metal=1, wear=.8, scratch=.5),
    steel=dict(col=(.30, .31, .32), rough=.36, metal=1, wear=.5, scratch=.3),
    foam=dict(col=(.030, .031, .033), rough=.95, metal=0, wear=.1, wear_col=(.08, .08, .08), scratch=0, stipple=1.0, grain=.6),
    strap=dict(col=(.060, .056, .044), rough=.92, metal=0, wear=.3, wear_col=(.16, .15, .12), scratch=0, stipple=1.4),
    white=dict(col=(.62, .62, .59), col2=(.70, .70, .67), rough=.62, metal=0, wear=.8, wear_col=(.10, .105, .11), scratch=.8, dirt=.8),
    ochre=dict(col=(.60, .33, .06), col2=(.68, .39, .08), rough=.6, metal=0, wear=.7, wear_col=(.14, .12, .09), scratch=.6),
)
g = Gun()
IN, TH = 62, 9                                     # inner face of the plate and its thickness
X0, X1, Z0, Z1 = -300, 300, -585, 665
WX, WZ0, WZ1 = 205, 345, 565                       # window
SAG = 48 / 300 ** 2
rect = lambda d, r, x0=X0, x1=X1, z0=Z0, z1=Z1: fillet([(x0 + d, z0 + d), (x1 - d, z0 + d), (x1 - d, z1 - d), (x0 + d, z1 - d)], max(r - d, 4), 5)
win = lambda d: fillet([(-WX - d, WZ0 - d), (WX + d, WZ0 - d), (WX + d, WZ1 + d), (-WX - d, WZ1 + d)], 22 + d, 5)
bent = []


def add(ob): bent.append(ob); return ob


def ring(outer, inner, y0, y1, mat, bevel): return add(g.xsec(outer, y0, y1, mat, bevel, cuts=g.cutter(lambda: g.xsec(inner, y0 - 5, y1 + 5, mat, 0))))


OUTER = IN + TH
ring(rect(0, 70), win(0), IN, OUTER, 'plate', 0)
ring(rect(-5, 70), rect(16, 70), IN - 5, OUTER + 6, 'rubber', 3)
ring(win(26), win(-6), IN - 9, OUTER + 9, 'frame', 2.2)
# raised pressings on the lower plate, both faces
for x in (-150, 150):
    add(g.xsec(rrect(70, 560, 30, 4, x, -190), OUTER - 1, OUTER + 5, 'plate', 2.5))
add(g.xsec(rrect(430, 108, 14, 3, 0, 232), OUTER - 1, OUTER + 2.6, 'plate', 1.2))
g.node = 'lens'
add(g.xsec(win(-4), IN + 1, IN + 5, 'frame', 0))
g.node = 'body'
# frame bolts
for z in (WZ0 - 13, WZ1 + 13):
    for x in (-190, -114, -38, 38, 114, 190):
        for s, y in ((1, OUTER + 9), (-1, IN - 9)): add(g.screw((x, y, z), 6, s, 'steel', 'Y'))
for z in (WZ0 + 55, WZ1 - 55):
    for x in (-WX - 13, WX + 13):
        for s, y in ((1, OUTER + 9), (-1, IN - 9)): add(g.screw((x, y, z), 6, s, 'steel', 'Y'))
# lettering, raised like thick vinyl
for body, size, z, mat in (('POLICE', 112, 197, 'white'),):
    c = bpy.data.curves.new('t', 'FONT'); c.body = body; c.size = size; c.font = bpy.data.fonts.load('C:/Windows/Fonts/bahnschrift.ttf'); c.align_x = 'CENTER'; c.extrude = .8; c.resolution_u = 2
    o = bpy.data.objects.new('t', c); bpy.context.collection.objects.link(o); bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o)
    bm = bmesh.new(); bm.from_mesh(me)
    for v in bm.verts: v.co = Vector((-v.co.x * 1.0, OUTER + 3 + v.co.z, z + v.co.y))
    add(g._obj(bm, mat, 0, sharp=30))
for x in (-1, 1): add(g.xsec(rrect(150, 12, 2, 2, x * 60, -520), OUTER - .5, OUTER + .9, 'ochre', 0))

# --- inner side: pad, grip on two arms, forearm cuff
add(g.xsec(rrect(250, 330, 26, 4, -20, -40), IN - 14, IN + 1, 'foam', 5))
for z in (-240, 150): add(g.xsec(rrect(470, 26, 6, 3, 0, z), IN - 7, IN + 1, 'frame', 1.5))
for s in (1, -1):
    g.prism(fillet([(IN + 1, s * 98), (IN - 16, s * 98), (8, s * 72), (-9, s * 72), (-9, s * 61), (14, s * 61), (IN - 10, s * 84), (IN + 1, s * 84)][::s], 5, 3), -11, 11, 'frame', 1.6)
    g.box((0, IN - 16, s * 92), (44, 6, 34), 'frame', 1.5)
    for x in (-15, 15): g.screw((x, IN - 19, s * 92), 5, -1, 'steel', 'Y')
prof = [(-62, 12), (-60, 14)]
for i in range(9): z = -50 + i * 12.5; prof += [(z - 4, 15), (z - 1.5, 14.1), (z + 1.5, 14.1), (z + 4, 15)]
g.lathe(prof + [(60, 14), (62, 12)], 'rubber', (0, 0), 20, 'Z', sharp=60)
# cuff around the forearm, which comes from the lower left
C = Vector((-52, -34, -168))
arc = [(C.x + 66 * cos(radians(a)), C.y + 60 * sin(radians(a))) for a in range(200, 341, 14)]
path = [(C.x - 74, IN - 13), (C.x - 70, C.y + 26)] + arc + [(C.x + 70, C.y + 26), (C.x + 74, IN - 13)]
g.plan(ribbon([(x, y) for x, y in path], 4), C.z - 27, C.z + 27, 'strap', 1)
for x in (C.x - 74, C.x + 74): g.box((x, IN - 15, C.z), (30, 5, 62), 'frame', 1.2); g.screw((x, IN - 18, C.z), 5, -1, 'steel', 'Y')
g.box((C.x + 8, C.y - 62, C.z), (38, 6, 60), 'frame', 1.5)


def bend(ob):
    """Columns every 50 mm, then the edges curve back towards the bearer."""
    bm = bmesh.new(); bm.from_mesh(ob.data)
    lo, hi = min(v.co.x for v in bm.verts), max(v.co.x for v in bm.verts)
    if hi - lo > .06:
        for i in range(-6, 7): bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(i * .05, 0, 0), plane_no=(1, 0, 0), dist=1e-5)
    for v in bm.verts: v.co.y -= SAG * (v.co.x / MM) ** 2 * MM
    bm.to_mesh(ob.data); bm.free()
    a = ob.data.attributes.get('custom_normal')
    if a: ob.data.attributes.remove(a)
    for p in ob.data.polygons: p.use_smooth = True
    ob.data.set_sharp_from_angle(angle=radians(38))
    md = ob.modifiers.new('w', 'WEIGHTED_NORMAL'); md.keep_sharp = True; md.weight = 100; md.mode = 'FACE_AREA'; g._apply(ob)


for o in bent: bend(o)
g.empty('window', (0, IN, (WZ0 + WZ1) / 2))
if mode == 'full': finish(g, 'shield', OUT, 2048, 10)
else:
    for o in list(bpy.data.objects):
        if o.hide_render and o.name.startswith('p'): bpy.data.objects.remove(o)
    for o in g.parts['lens']: o.hide_render = True
    build_mats([])
    print('TRIS', sum(tris(o) for o in g.parts['body']), flush=True)

w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; b = w.node_tree.nodes['Background']; b.inputs[0].default_value = (.35, .40, .45, 1); b.inputs[1].default_value = .6
for loc, size, e in (((-1.5, 1.6, 1.6), 1, 70), ((1.6, 1.2, .3), 1, 30), ((-1.2, -1.6, 1.5), 1, 60), ((1.3, -1.4, .2), 1, 20)):
    l = bpy.data.lights.new('a', 'AREA'); l.size = size; l.energy = e
    o = bpy.data.objects.new('a', l); o.location = loc; bpy.context.collection.objects.link(o); o.rotation_euler = (-o.location).to_track_quat('-Z', 'Y').to_euler()
sc.view_settings.view_transform = 'AgX'; sc.view_settings.exposure = .3
c = bpy.data.cameras.new('c'); co = bpy.data.objects.new('c', c); bpy.context.collection.objects.link(co); sc.camera = co; c.clip_start = .01; c.lens = 50
sc.cycles.samples = 20; sc.cycles.use_denoising = True; sc.render.resolution_x, sc.render.resolution_y = 560, 800; sc.render.threads_mode = 'FIXED'; sc.render.threads = 8
for v, d in (('front', (.5, 1, .15)), ('back', (-.35, -1, .15))):
    d = Vector(d).normalized(); co.location = Vector((0, 0, .04)) + d * 2.0; co.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(SCR, f'shield_{v}.png'); bpy.ops.render.render(write_still=True)
