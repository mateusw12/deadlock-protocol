"""blender -b --factory-startup --python hand_preview.py -- <ids,comma> <views,comma> <out dir>
Weapons with their solved hands ($WPN_SCRATCH/poses.json): hip, ads (game camera), left, right, front, under. Views ending in L or C come close to the left hand or to the grip. A trailing 'm' in the id (carbine:m) shows the reload pose."""
import bpy, sys, os, json
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from preview import studio, shot, load, by, MODELS
from mathutils import Vector, Matrix, Euler, Quaternion
import hand_rig as rig
from pose_specs import GRENADES
SCR = os.environ['WPN_SCRATCH']
HIP = dict(pistol=(.115, -.165, -.42), smg=(.12, -.2, -.36), carbine=(.12, -.205, -.36), shotgun=(.125, -.2, -.37), marksman=(.13, -.21, -.35), revolver=(.115, -.165, -.42), bullpup=(.12, -.2, -.34), drum=(.125, -.205, -.36), dmr=(.125, -.205, -.35), lmg=(.13, -.215, -.35),
           autopistol=(.115, -.165, -.42), pdw=(.12, -.2, -.34), battle=(.125, -.205, -.36), scout=(.12, -.205, -.36), lever=(.12, -.195, -.36), rotary=(.13, -.24, -.34), minigun=(.15, -.265, -.36), pump=(.125, -.2, -.37), antimat=(.14, -.225, -.35), precision=(.125, -.205, -.35), knife=(.15, -.16, -.4), karambit=(.15, -.16, -.4))
EYE = dict(pistol=.36, smg=.24, carbine=.22, shotgun=.24, marksman=.12, revolver=.36, bullpup=.22, drum=.24, dmr=.1, lmg=.2, autopistol=.36, pdw=.22, battle=.22, scout=.12, lever=.24, rotary=.3, minigun=.34, pump=.26, antimat=.12, precision=.12)
KNIVES = ('knife', 'karambit')
G2B = Matrix(((1, 0, 0), (0, 0, -1), (0, 1, 0)))      # game axes to Blender axes


def hand(name, p, mirror, M=None):
    """Mesh object for one posed hand."""
    m = rig.meshes(os.path.join(SCR, 'arms_rest.glb'))[0]['hand']
    P = np.stack([m[0][:, 0], -m[0][:, 2], m[0][:, 1]], 1) * 100; N = np.stack([m[1][:, 0], -m[1][:, 2], m[1][:, 1]], 1)
    v, n = rig.skin(P, N, rig.weights(P), p); R = np.array(p['R']); v, n = v @ R.T + p['pos'], n @ R.T
    I = m[3]
    if mirror: v, n, I = v * (-1, 1, 1), n * (-1, 1, 1), I[:, ::-1]
    v = np.stack([v[:, 0], -v[:, 2], v[:, 1]], 1) / 100; n = np.stack([n[:, 0], -n[:, 2], n[:, 1]], 1)
    me = bpy.data.meshes.new(name); me.from_pydata(v.tolist(), [], I.tolist()); uv = me.uv_layers.new(name='UVMap')
    uv.data.foreach_set('uv', (np.stack([m[2][:, 0], 1 - m[2][:, 1]], 1)[I.ravel()]).astype(np.float32).ravel())
    me.polygons.foreach_set('use_smooth', np.ones(len(I), bool)); me.normals_split_custom_set_from_vertices(n.tolist())
    me.materials.append(next(x for x in bpy.data.materials if x.name.startswith('arms')))
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); return o


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; poses = json.load(open(os.path.join(SCR, 'poses.json')))
    for item in a[0].split(','):
        gid, _, part = item.partition(':')
        bpy.ops.wm.read_factory_settings(use_empty=True)
        gun = []
        if gid == 'shield': bpy.ops.mesh.primitive_cylinder_add(radius=.015, depth=.125); bpy.ops.mesh.primitive_plane_add(size=.4, location=(0, .062, 0), rotation=(np.pi / 2, 0, 0))
        else: gun = load(f'../grenades/{gid}.glb' if gid in GRENADES else gid + '.glb')
        bpy.ops.import_scene.gltf(filepath=os.path.join(SCR, 'arms_rest.glb')); 
        for o in bpy.context.selected_objects: o.hide_render = True
        q = poses[gid]; l = q.get('m' if part == 'm' else 'l')
        if part != 'none':
            if 'r' in q: hand('R', q['r'], False)
            if l: hand('L', l, True)
        studio(k=1.5); s = by(gun, 'sight'); s = s.matrix_world.translation if s else Vector((0, 0, .1))
        for v in a[1].split(','):
            f = os.path.join(a[2], f'h_{gid}{part}_{v}.png'); h = HIP.get(gid, (.05, -.12, -.36)); res = (800, 450)
            if v == 'hip':
                c = Vector((-h[0], h[2], -h[1]))
                if gid in KNIVES:      # resting turn of the blade in ViewModel.knife()
                    R = (Euler((.06, 0, 0)).to_matrix(), Euler((0, .22, 0)).to_matrix(), Euler((0, 0, -.12)).to_matrix()); R = R[1] @ R[0] @ R[2]; Ri = G2B @ R.transposed() @ G2B.transposed()
                    c = Ri @ c; shot(f, v, fast=True, cam=c, look=c + Ri @ Vector((0, 1, 0)), fov=54, res=res)
                else: shot(f, v, fast=True, cam=c, look=c + Vector((0, 1, 0)), fov=54, res=res)
            elif v == 'ads': shot(f, v, fast=True, cam=(s.x, s.y - EYE[gid], s.z), look=(s.x, 9, s.z), fov=44, res=res)
            else:
                d, t = {'left': ((-1, -.25, .12), None), 'right': ((1, -.25, .12), None), 'front': ((-.55, 1, .1), None), 'under': ((-.45, .35, -.9), None), 'back': ((-.35, -1, .45), None), 'ltop': ((-.8, .1, .75), None), 'rfront': ((.7, .8, .0), None)}[v.rstrip('LC')]
                t = Vector((0, .02, .015)) if not v.endswith('L') or not l else G2B @ (Vector(l['pos']) * Vector((-1, 1, 1)) / 100) + Vector((0, .06, .03)); dist = .52
                if v.endswith(('L', 'C')): dist = .36 if v.endswith('L') else .33
                if v in ('left', 'right') and l and gid not in KNIVES: t = Vector((0, (.0 - l['pos'][2] / 100) * .5 + .02, .03)); dist = .5 + abs(l['pos'][2]) / 60
                shot(f, v, fast=True, cam=t + Vector(d).normalized() * dist, look=t, fov=32, res=res)
