"""Studio renders. As a script: blender -b --factory-startup --python preview.py -- <id> <views,comma> [out_dir]"""
import bpy, sys, os
from mathutils import Vector, Matrix
from math import radians
HERE = os.path.dirname(os.path.abspath(__file__))
MODELS = os.path.normpath(os.path.join(HERE, '../../../public/assets/models/weapons'))

SIDE = ('pistol', 'revolver', 'autopistol')      # held with arm_l_pistol
BLADES = ('knife', 'karambit')                   # right hand only


def studio(bg=(.055, .06, .068), k=1.0):
    sc = bpy.context.scene
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
    N, L = w.node_tree.nodes, w.node_tree.links
    b = N['Background']; tc = N.new('ShaderNodeTexCoord'); s = N.new('ShaderNodeSeparateXYZ'); r = N.new('ShaderNodeValToRGB')
    L.new(tc.outputs['Generated'], s.inputs[0]); L.new(s.outputs[2], r.inputs[0])
    r.color_ramp.elements[0].color = (.05, .045, .04, 1); r.color_ramp.elements[0].position = .0
    r.color_ramp.elements[1].color = (.75, .85, 1, 1); r.color_ramp.elements[1].position = .9
    L.new(r.outputs[0], b.inputs[0]); b.inputs[1].default_value = .55 * k
    for loc, size, e, col in (((-1.2, .2, 1.5), 1.0, 34, (1, .93, .84)), ((1.4, -.4, .9), .8, 16, (.75, .87, 1)), ((.3, 1.6, .6), .6, 14, (1, 1, 1)), ((-.6, -1.2, .1), .8, 5, (.8, .9, 1))):
        l = bpy.data.lights.new('a', 'AREA'); l.size = size; l.energy = e * k; l.color = col
        o = bpy.data.objects.new('a', l); o.location = loc; bpy.context.collection.objects.link(o)
        o.rotation_euler = (Vector((0, .1, .05)) - o.location).to_track_quat('-Z', 'Y').to_euler()
    sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'; sc.view_settings.exposure = .6


def bounds():
    P = [o.matrix_world @ Vector(c) for o in bpy.data.objects if o.type == 'MESH' and not o.hide_render for c in o.bound_box]
    return Vector([min(p[i] for p in P) for i in range(3)]), Vector([max(p[i] for p in P) for i in range(3)])


def shot(path, view, fast=False, cam=None, look=None, fov=None, res=None, target=None, dist=None):
    sc = bpy.context.scene
    c = bpy.data.cameras.new('c'); o = bpy.data.objects.new('c', c); bpy.context.collection.objects.link(o)
    c.clip_start = .01
    sc.render.resolution_x, sc.render.resolution_y = res or (1400, 760)
    lo, hi = bounds(); ctr = (lo + hi) / 2; ln = (hi - lo).length
    if view in ('side', 'sideR', 'l34', 'r34', 'top', 'f34', 'under'):
        d = {'side': (-1, 0, 0), 'sideR': (1, 0, 0), 'l34': (-1, -.55, .5), 'r34': (1, .6, .4), 'f34': (-.7, 1, .35), 'top': (-.25, -.15, 1), 'under': (-.6, .3, -1)}[view]
        d = Vector(d).normalized()
        c.type = 'ORTHO' if view.startswith('side') else 'PERSP'; c.lens = 70
        o.location = (Vector(target) if target else ctr) + d * (dist or ln * 2.1 * max(1, (hi.z - lo.z) / (hi.y - lo.y) * 1.5))
        c.ortho_scale = ln * 1.06
        o.rotation_euler = (-d).to_track_quat('-Z', 'Z' if view == 'top' else 'Y').to_euler()
        if view == 'top': o.rotation_euler = (-d).to_track_quat('-Z', 'X').to_euler()
    else:
        o.location = cam; c.sensor_fit = 'VERTICAL'; c.angle = radians(fov)
        o.rotation_euler = (Vector(look) - Vector(cam)).to_track_quat('-Z', 'Y').to_euler()
    sc.camera = o
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 24 if fast else 40; sc.cycles.use_denoising = True
    sc.cycles.max_bounces = 4; sc.cycles.transparent_max_bounces = 16; sc.render.threads_mode = 'FIXED'; sc.render.threads = int(os.environ.get("WPN_THREADS", 6))
    sc.render.filepath = path; sc.render.image_settings.file_format = 'PNG'
    bpy.ops.render.render(write_still=True)


def load(f):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(MODELS, f))
    return [o for o in bpy.data.objects if o not in before]


def by(objs, n): return next((o for o in objs if o.name.split('.')[0] == n), None)


if __name__ == '__main__' and '--' in sys.argv and os.path.basename(sys.argv[sys.argv.index('--python') + 1]) == 'preview.py':
    a = sys.argv[sys.argv.index('--') + 1:]
    gid, views = a[0], a[1].split(',')
    out = a[2] if len(a) > 2 else os.environ['WPN_SCRATCH']
    bpy.ops.wm.read_factory_settings(use_empty=True)
    gun = load(gid + '.glb') if gid != 'arms' else []
    arms = []
    have = os.path.exists(os.path.join(MODELS, 'arms.glb'))
    if have and (gid == 'arms' or any(v.startswith('fp') or v.startswith('arm') for v in views)):
        arms = load('arms.glb')
        r, l, p = by(arms, 'arm_r'), by(arms, 'arm_l'), by(arms, 'arm_l_pistol')
        if gid not in ('arms',):
            (l if gid in SIDE else p).hide_render = True
            if gid not in SIDE + BLADES: l.location = by(gun, 'hand_l').matrix_world.translation
    studio()
    for v in views:
        for o in arms:
            if o.type == 'MESH' and gid != 'arms':
                o.hide_render = not (v.startswith('fp') or v.startswith('arm')) or o not in ((r,) if gid in BLADES else (r, p) if gid in SIDE else (r, l))
        f = os.path.join(out, f'{gid}_{v}.png')
        s = by(gun, 'sight').matrix_world.translation if by(gun, 'sight') else Vector((0, 0, .1))
        if gid in BLADES and v == 'fp': shot(f, v, cam=(-.10, -.34, .19), look=(-.03, .4, .02), fov=54)
        elif gid in BLADES and v == 'arm_left': shot(f, v, cam=(-.42, .10, .22), look=(0, .06, .03), fov=34)
        elif gid in BLADES and v == 'arm_right': shot(f, v, cam=(.42, .16, .12), look=(0, .06, .03), fov=34)
        elif v == 'fp': shot(f, v, cam=(-.085, -.33, s.z + .035), look=(-.035, .65, s.z - .16), fov=60)
        elif v == 'fpads': shot(f, v, cam=(0, s.y - .12, s.z), look=(0, 1, s.z), fov=50)
        elif v.startswith('arm_'): shot(f, v[4:], target=(0, .08, .02), dist=.75)
        else: shot(f, v)
        print('SHOT', f)
