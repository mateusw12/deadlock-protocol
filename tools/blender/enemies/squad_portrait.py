"""Team picture for the match screen, transparent background: the three roles at ease with their own weapons.
blender -b --factory-startup --python squad_portrait.py -- <police|rust> <out.png>
Then convert to webp: public/assets/shots/team_<squad>.webp"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); MODELS = os.path.join(HERE, '..', '..', '..', 'public', 'assets', 'models')
SQUAD, PNG = sys.argv[sys.argv.index('--') + 1:][:2]
glb = lambda role: os.path.join(MODELS, 'enemies', f'{SQUAD}_{role}.glb')
sys.argv = [sys.argv[0], '--', glb('scout'), PNG[:-4], 'none']
exec(open(os.path.join(HERE, 'preview.py')).read())


def load(path):
    old = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    return [o for o in bpy.data.objects if o not in old]


def ease(x, y, rz, gun):
    """weapon low across the belly, both hands on it"""
    Rw, hip = {n: Matrix.Identity(3) for n in BONES}, Vector((0, 0, 0))
    Rw['chest'] = R('Z', 6); Rw['neck'] = R('Z', -4); Rw['head'] = R('Z', -8) @ R('X', -3)
    for s, a in (('l', -5), ('r', 5)): Rw['thigh_' + s] = R('Y', -a) @ R('Z', -a); Rw['shin_' + s] = R('Y', -a * .4)
    h = fk(Rw, hip)
    k = HEAD['head'].z / 1.52
    o = Vector((.13, .30, 1.045)) * k                                      # weapon origin
    fwd = Vector((-.80, .16, -.42)).normalized(); up = Vector((-.40, .05, .91)); right = fwd.cross(up).normalized(); up = right.cross(fwd)
    W = Matrix((right, fwd, up)).transposed()                              # glTF import turns -Z forward into +Y
    new = load(os.path.join(MODELS, 'weapons', gun + '.glb'))
    hl = next((q.matrix_world.translation.copy() for q in new if q.name.startswith('hand_l')), Vector((0, .3, 0)))
    tr = o + W @ Vector((.015, -.085, -.02)); tl = o + W @ (hl + Vector((-.03, -.075, -.055)))
    limb(Rw, h, 'upper_arm_r', 'forearm_r', 'hand_r', tr, Vector((.7, -.6, -.5)))
    limb(Rw, h, 'upper_arm_l', 'forearm_l', 'hand_l', tl, Vector((-.8, -.3, -.5)))
    for s, d in (('r', W @ Vector((0, 1, 0))), ('l', W @ Vector((.35, .8, .35)))):
        a = HEAD['hand_' + s] - HEAD['forearm_' + s]; cur = Rw['forearm_' + s] @ a
        Rw['hand_' + s] = cur.rotation_difference(d).to_matrix().lerp(Matrix.Identity(3), .45).to_quaternion().to_matrix() @ Rw['forearm_' + s]
    A2 = inst(x, rz, None, lod0); apply_pose(A2, Rw, hip); A2.location.y = y
    bpy.context.view_layer.update()
    for q in new:
        if q.type == 'MESH' and q.name.startswith(('lens', 'Icosphere')): q.hide_render = True
        if q.parent is None: q.matrix_world = A2.matrix_world @ Matrix.Translation(o) @ W.to_4x4() @ q.matrix_world


co = setup(900, 1000, 0, .93, 2.45, 64)
bpy.data.objects.remove(bpy.data.objects['fl'])
sc.render.film_transparent = True
for o in bpy.data.objects:
    if o.type == 'LIGHT': o.data.energy *= 1.9
co.location.z = 1.95
ease(0, 0, -12, 'carbine')
for role, x, rz, gun in (('heavy', .60, 14, 'lmg'), ('marksman', -.58, -26, 'marksman')):
    for n in ('lod0', 'lod1', 'soldier_rig'):
        if n in bpy.data.objects: bpy.data.objects[n].name = 'old'
    new = load(glb(role))
    arm = next(o for o in new if o.type == 'ARMATURE'); lod0 = next(o for o in new if o.name.startswith('lod0'))
    for o in new:
        if o.type == 'MESH': o.hide_render = True
    REST = {b.name: b.matrix_local.copy() for b in arm.data.bones}; HEAD = {n: REST[n].translation.copy() for n in REST}
    ease(x, -.45, rz, gun)
sc.render.image_settings.color_mode = 'RGBA'
sc.render.filepath = PNG; bpy.ops.render.render(write_still=True)
