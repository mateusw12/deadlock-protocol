"""blender -b --factory-startup -t 4 --python grenades.py -- <frag|smoke|flash> [shape|full]
Origin at the centre of the body, lever on the back (-Y here, +Z in game), pin ring on the left (-X)."""
import sys, os
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from glib import *
import glib

gid, mode = sys.argv[sys.argv.index('--') + 1:][:2]
OUT = os.path.normpath(os.path.join(HERE, '../../../public/assets/models/grenades', gid + '.glb'))
SCR = os.environ.get('GRN_SCRATCH', bpy.app.tempdir)
sc = reset()
g = Gun()
T = lambda n: os.path.join(HERE, 'tex', f'd_{n}.png')
glib.DEFAULT['fine'] = 1.0
glib.PAL.update(
    olive=dict(col=(.062, .070, .034), col2=(.085, .094, .048), rough=.58, metal=.15, wear=1.0, wear_col=(.30, .29, .27), wear_metal=.9, scratch=.45, dirt=.8, grain=.4),
    olive2=dict(col=(.040, .046, .024), col2=(.056, .062, .032), rough=.66, metal=.15, wear=.5, wear_col=(.22, .21, .19), wear_metal=.8, dirt=1),
    can=dict(col=(.105, .125, .128), col2=(.135, .158, .160), rough=.54, metal=.15, wear=.9, wear_col=(.38, .38, .38), wear_metal=.9, scratch=.5, dirt=.8, grain=.3),
    white=dict(col=(.52, .53, .51), col2=(.60, .61, .58), rough=.52, metal=0, wear=.8, wear_col=(.16, .17, .17), scratch=.5, dirt=.9),
    amber=dict(col=(.62, .36, .045), col2=(.70, .43, .07), rough=.50, metal=0, wear=.8, wear_col=(.14, .13, .12), scratch=.5, dirt=.8),
    tube=dict(col=(.075, .080, .088), col2=(.11, .115, .125), rough=.42, metal=.9, wear=1.0, wear_col=(.50, .50, .51), scratch=.5),
    zinc=dict(col=(.34, .34, .33), col2=(.44, .44, .43), rough=.40, metal=1, wear=.6, wear_col=(.62, .62, .61), scratch=.45, dirt=.9),
    spring=dict(col=(.26, .26, .265), col2=(.36, .36, .36), rough=.33, metal=1, wear=.6, wear_col=(.62, .62, .62), dirt=.6),
    dark=dict(col=(.022, .022, .024), col2=(.030, .030, .032), rough=.8, metal=.2, wear=.1, scratch=0),
    core=dict(col=(.40, .40, .38), col2=(.50, .50, .48), rough=.36, metal=1, wear=.2, dirt=1),
)


def fuse(z, back, low, k=1.0):
    """Striker head on a neck that starts at height z. back/low: how far the lever stands from the axis and where it ends."""
    g.lathe([(z - 4, 11 * k), (z + 1, 11 * k), (z + 2, 12.4 * k), (z + 6, 12.4 * k), (z + 7, 11 * k), (z + 9, 9.4)], 'zinc', n=20, axis='Z', sharp=38)
    h = z + 8
    g.prism([(-9, h), (9, h), (10.5, h + 4), (9, h + 11), (4, h + 14), (-7, h + 14), (-10, h + 9)], -6.6, 6.6, 'zinc', .9, cham=1.4)
    for s in (1, -1): g.cyl((s * 6.8, 6.4, h + 8.6), 2.6, 1.6, 'X', 'spring', 12, .4)
    g.node = 'lever'; g.origins['lever'] = (0, 8, h + 14.6)
    P = [(12.4, h + 10.5), (11.6, h + 14.4), (7, h + 16.2), (-8, h + 16.2), (-back + 5, h + 11), (-back + 1, z - 6), (-back, z * .3), (-back + .6, low + 12), (-back - 3, low)]
    P = fillet_open(P, 5)
    g.prism(ribbon(P, 1.5), -5.6, 5.6, 'spring', 0)
    m = max(2, len(P) // 4)
    for s in (1, -1): g.prism(ribbon([(y, zz) for y, zz in P[m:-4]], 3.4), s * 4.9, s * 6.1, 'spring', 0)
    g.node = 'pin'; px = 13.5; pz = h + 5.4; g.origins['pin'] = (-px, 0, pz)
    g.cyl((0, 0, pz), 1.25, px * 2 - 1, 'X', 'spring', 8)
    for s in (1, -1): g.rod((px - 1.2, 0, pz), (px + 3.4, s * 2.6, pz - 1), .8, 'spring', 6)
    R, r = 11.5, 1.25; n = 6
    tilt = Matrix.Translation((-px - .6, 0, pz)) @ Matrix.Rotation(radians(9), 4, 'Y') @ Matrix.Rotation(radians(14), 4, 'X') @ Matrix.Translation((0, 0, -R + 1.4))
    g.lathe([(r * cos(2 * pi * i / n), R + r * sin(2 * pi * i / n)) for i in range(n)], 'spring', n=20, axis='X', closed=True, o=tilt, sharp=80)
    g.node = 'body'


def fillet_open(P, r):
    q = fillet([P[0]] + P[1:-1] + [P[-1], (P[-1][0] + 300, P[-1][1]), (P[0][0] + 300, P[0][1])], r, 2)
    i = min(range(len(q)), key=lambda k: (Vector(q[k]) - Vector(P[0])).length); q = q[i:] + q[:i]
    j = min(range(len(q)), key=lambda k: (Vector(q[k]) - Vector(P[-1])).length)
    return [p for p in q[:j + 1] if p[0] < 60]


# =====================================================================  FRAG
def frag():
    R = lambda z: 26.2 * (1 - (abs(z) / 41) ** 3) ** .45
    zs = [-36, -34, -28, -20, -10, 0, 10, 20, 28, 34, 37]
    g.lathe([(z, R(z)) for z in zs], 'olive2', n=32, axis='Z', sharp=60)
    # raised plates: eight around, four high, leaning like the scales of a seed pod
    na, B = 8, [-33, -17.5, -.8, 16, 31.5]
    for j in range(4):
        z0, z1 = B[j] + .9, B[j + 1] - .9
        for i in range(na):
            a0 = 2 * pi * (i + .5 * ((j + 1) % 2)) / na + .052; a1 = a0 + 2 * pi / na - .104
            plate(R, a0, a1, z0, z1, 3.1)
    g.lathe([(-38.5, 9), (-38.5, 13.5), (-37, 15), (-34, 15)], 'olive', n=24, axis='Z', sharp=40)
    g.lathe([(33, 17), (36.5, 16.4), (38, 14.8), (38, 10)], 'olive', n=24, axis='Z', sharp=40)
    fuse(39, 32.5, -14)
    return [(T('frag'), -1, -9, 2.4, 18, 10.5, (.62, .52, .16)), (T('frag'), 1, -9, 2.4, 18, 10.5, (.62, .52, .16))]


def plate(R, a0, a1, z0, z1, h, nu=3, nv=2, c=1.3):
    bm = bmesh.new()
    def P(u, v, r): a = a0 + (a1 - a0) * u; z = z0 + (z1 - z0) * v; q = R(z) + r; return bm.verts.new((q * cos(a), q * sin(a), z))
    du, dv = c / (26 * (a1 - a0)), c / (z1 - z0)
    top = [[P(du + (1 - 2 * du) * i / nu, dv + (1 - 2 * dv) * j / nv, h) for i in range(nu + 1)] for j in range(nv + 1)]
    for j in range(nv):
        for i in range(nu): bm.faces.new((top[j][i], top[j][i + 1], top[j + 1][i + 1], top[j + 1][i]))
    rim = lambda G: G[0][:-1] + [r[-1] for r in G[:-1]] + G[-1][:0:-1] + [r[0] for r in G[:0:-1]]
    side = [[P(i / nu, j / nv, h - c) for i in range(nu + 1)] for j in range(nv + 1)]
    foot = [[P(i / nu, j / nv, -.6) for i in range(nu + 1)] for j in range(nv + 1)]
    A, B_, C_ = rim(top), rim(side), rim(foot); n = len(A)
    for X, Y in ((A, B_), (B_, C_)):
        for i in range(n): bm.faces.new((X[i], X[(i + 1) % n], Y[(i + 1) % n], Y[i]))
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    g._obj(bm, 'olive', 0, sharp=48)


# =====================================================================  SMOKE
def smoke():
    r = 27
    def holes():
        for i in range(4):
            a = pi / 4 + i * pi / 2; g.cyl((18.5 * cos(a), 18.5 * sin(a), 57), 3.6, 10, 'Z', 'dark', 12)
    g.lathe([(-56, 22), (-58, 24.5), (-58.6, r - .6), (-57, r + .9), (-54.6, r + .9), (-53.6, r)] + [(28, r), (28, r)][:1] + [(54.6, r), (55.6, r + .9), (57.6, r + .9), (58.4, r - .8), (57, 25), (55.4, 24)], 'can', n=36, axis='Z', sharp=35, cuts=None)
    g.lathe([(52, 24.4), (55.8, 24.4), (55.8, 10)], 'can', n=36, axis='Z', sharp=35, cuts=g.cutter(holes))
    g.lathe([(26, r - 1), (26, r + .55), (40, r + .55), (40, r - 1)], 'white', n=36, axis='Z', sharp=35)
    for z in (-45, -42, 45, 48): g.lathe([(z - 1.1, r - .5), (z - .6, r + .75), (z + .6, r + .75), (z + 1.1, r - .5)], 'can', n=36, axis='Z', sharp=70)
    fuse(57, 33.2, -10)
    return [(T('smoke'), -1, -17, -22, 34, 34, (.60, .61, .58)), (T('smoke'), 1, -17, -22, 34, 34, (.60, .61, .58))]


# =====================================================================  FLASH
def flash():
    r = 20.5
    def holes():
        for k, z in enumerate((-24.5, -8.2, 8.2, 24.5)):
            for i in range(3):
                a = pi * (i + .5 * (k % 2)) / 3 + pi / 2 * (k % 2 == 0)
                g.lathe([(-40, 5.6), (40, 5.6)], 'tube', n=12, axis='X', o=Matrix.Translation((0, 0, z)) @ Matrix.Rotation(a, 4, 'Z'))
    g.lathe([(-38, r), (38, r)], 'tube', n=36, axis='Z', sharp=35, cuts=g.cutter(holes))
    g.lathe([(-39, 14.4), (39, 14.4)], 'core', n=20, axis='Z', sharp=40)
    for s in (1, -1):
        g.lathe([(s * 36, r - 1), (s * 36, 21.8), (s * 38, 23.8), (s * 47, 23.8), (s * 50, 21.6), (s * 50, 10)], 'tube', n=6, axis='Z', sharp=25, phase=.5)
        g.lathe([(s * 31.6, r - 1), (s * 31.6, r + .5), (s * 36, r + .5), (s * 36, r - 1)], 'amber', n=36, axis='Z', sharp=35)
    g.lathe([(-51.4, 8), (-51.4, 14), (-50, 16), (-49, 16)], 'zinc', n=20, axis='Z', sharp=40)
    # flat panel between the holes for the markings
    for s in (1, -1): g.prism(rrect(21, 30, 2.5, 2), s * 17.5, s * 21.6, 'tube', .9)
    fuse(50, 28.4, -10, .92)
    return [(T('flash'), -1, -9.5, -9, 19, 17, (.72, .48, .12)), (T('flash'), 1, -9.5, -9, 19, 17, (.72, .48, .12))]


decals = globals()[gid]()
for o in list(bpy.data.objects):
    if o.hide_render: bpy.data.objects.remove(o)
L = []
for n in ('body', 'pin', 'lever'):
    o = join(g.parts[n], n); md = o.modifiers.new('t', 'TRIANGULATE'); md.keep_custom_normals = True; g._apply(o); L.append(o)
cull_hidden(L[0], rays=64)
print('TRIS', gid, {o.name: tris(o) for o in L}, sum(map(tris, L)), flush=True)
ims = [(bpy.data.images.load(f, check_existing=True), *rest) for f, *rest in decals]

if mode == 'full':
    bpy.ops.object.select_all(action='DESELECT')
    for o in L:
        o.select_set(True)
        for u in list(o.data.uv_layers): o.data.uv_layers.remove(u)
        o.data.uv_layers.new(name='UVMap')
    bpy.context.view_layer.objects.active = L[0]
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=radians(60), island_margin=.002, area_weight=.2, correct_aspect=False, scale_to_bounds=False)
    bpy.ops.uv.select_all(action='SELECT')
    bpy.ops.uv.pack_islands(rotate=True, margin_method='FRACTION', margin=.003, shape_method='AABB')
    bpy.ops.object.mode_set(mode='OBJECT')
    build_mats(ims)
    m = final_mat('grenade', *bake_all(L, {m for o in L for m in o.data.materials if m}, 1024, 12, threads=4))
    root = bpy.data.objects.new(gid, None); bpy.context.collection.objects.link(root)
    for o in L:
        o.data.materials.clear(); o.data.materials.append(m)
        for p in o.data.polygons: p.material_index = 0
        o.parent = root
        v = Vector(g.origins.get(o.name, (0, 0, 0))) * MM; o.data.transform(Matrix.Translation(-v)); o.location = v
    bpy.ops.object.select_all(action='SELECT')
    os.makedirs(os.path.dirname(OUT), exist_ok=True); export(OUT, 95)
    print('EXPORTED', OUT, os.path.getsize(OUT) // 1024, 'KB', flush=True)
else: build_mats(ims)

# preview
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; b = w.node_tree.nodes['Background']; b.inputs[0].default_value = (.35, .40, .45, 1); b.inputs[1].default_value = .5
for loc, size, e, col in (((-.5, -.3, .5), .35, 5, (1, .94, .85)), ((.55, -.1, .25), .3, 2.2, (.75, .87, 1)), ((.1, .6, .2), .25, 2.5, (1, 1, 1))):
    l = bpy.data.lights.new('a', 'AREA'); l.size = size; l.energy = e; l.color = col
    o = bpy.data.objects.new('a', l); o.location = loc; bpy.context.collection.objects.link(o); o.rotation_euler = (-o.location).to_track_quat('-Z', 'Y').to_euler()
sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'; sc.view_settings.exposure = .4
c = bpy.data.cameras.new('c'); co = bpy.data.objects.new('c', c); bpy.context.collection.objects.link(co); sc.camera = co; c.lens = 80; c.clip_start = .01
sc.cycles.samples = 28; sc.cycles.use_denoising = True; sc.render.resolution_x, sc.render.resolution_y = 560, 700
sc.render.threads_mode = 'FIXED'; sc.render.threads = 4
for v, d in (('l', (-1, -.45, .35)), ('b', (-.35, -1, .55)), ('r', (1, .5, .15))):
    d = Vector(d).normalized(); co.location = Vector((0, 0, .014)) + d * .52; co.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(SCR, f'{gid}_{v}.png'); bpy.ops.render.render(write_still=True)
