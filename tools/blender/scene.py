"""Monta no Blender uma fase exportada por tools/export_levels.ts (coordenadas glTF -> Blender: x, -z, y)."""
import bpy, json, math, os
import numpy as np
from mathutils import Euler, Matrix, Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
A = os.path.join(ROOT, 'public', 'assets')
C = Matrix(((1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))


def lin(c):
    f = lambda v: v/12.92 if v <= .04045 else ((v+.055)/1.055)**2.4
    return tuple(f(((c >> s) & 255)/255) for s in (16, 8, 0))


def b(p):
    return Vector((p[0], -p[2], p[1]))


def material(name, d, textured=True):
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; bs = nt.nodes['Principled BSDF']
    tint = lin(d['tint'])
    vc = nt.nodes.new('ShaderNodeVertexColor'); vc.layer_name = 'Col'
    mul = nt.nodes.new('ShaderNodeMix'); mul.data_type = 'RGBA'; mul.blend_type = 'MULTIPLY'; mul.inputs[0].default_value = 1
    mul.inputs[6].default_value = (*tint, 1); nt.links.new(vc.outputs[0], mul.inputs[7])
    out = mul.outputs[2]
    if d['tex']:
        t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(f"{A}/textures/{d['tex']}_{'gray' if d.get('gray') else 'diff'}.webp", check_existing=True)
        uv = nt.nodes.new('ShaderNodeUVMap'); uv.uv_map = 'UVMap'; nt.links.new(uv.outputs[0], t.inputs[0])
        m2 = nt.nodes.new('ShaderNodeMix'); m2.data_type = 'RGBA'; m2.blend_type = 'MULTIPLY'; m2.inputs[0].default_value = 1
        nt.links.new(out, m2.inputs[6]); nt.links.new(t.outputs[0], m2.inputs[7]); out = m2.outputs[2]
    nt.links.new(out, bs.inputs['Base Color'])
    bs.inputs['Roughness'].default_value = min(1, d.get('rough', .85)); bs.inputs['Metallic'].default_value = 0
    if d.get('emissive'):
        # As luzes de verdade são exportadas à parte: aqui o brilho aparece só para a câmera.
        lp = nt.nodes.new('ShaderNodeLightPath'); mt = nt.nodes.new('ShaderNodeMath'); mt.operation = 'MULTIPLY'; mt.inputs[1].default_value = d['emissive']
        nt.links.new(lp.outputs['Is Camera Ray'], mt.inputs[0]); nt.links.new(mt.outputs[0], bs.inputs['Emission Strength']); nt.links.new(out, bs.inputs['Emission Color'])
    if d.get('transparent'):
        bs.inputs['Alpha'].default_value = d['transparent']
    return m


def mesh(name, parts):
    pos, uv, uv1, col, idx, mats, mi = [], [], [], [], [], [], []
    base = 0
    for k, p in enumerate(parts):
        P = np.array(p['pos'], dtype=np.float32).reshape(-1, 3); pos.append(np.stack([P[:, 0], -P[:, 2], P[:, 1]], 1))
        uv.append(np.array(p['uv'], dtype=np.float32).reshape(-1, 2)); uv1.append(np.array(p['uv1'], dtype=np.float32).reshape(-1, 2))
        col.append(np.array(p['col'], dtype=np.float32).reshape(-1, 3)); I = np.array(p['idx'], dtype=np.int64)
        idx.append(I+base); mi.append(np.full(len(I)//3, k, dtype=np.int32)); base += len(P); mats.append(material(p['mat'], p['def']))
    if not pos:
        return None
    pos, uv, uv1, col, idx, mi = (np.concatenate(a) for a in (pos, uv, uv1, col, idx, mi))
    me = bpy.data.meshes.new(name); n = len(idx)//3
    me.vertices.add(len(pos)); me.vertices.foreach_set('co', pos.ravel())
    me.loops.add(len(idx)); me.loops.foreach_set('vertex_index', idx.astype(np.int32))
    me.polygons.add(n); me.polygons.foreach_set('loop_start', np.arange(0, n*3, 3, dtype=np.int32))
    for m in mats: me.materials.append(m)
    me.polygons.foreach_set('material_index', mi)
    for nm, a in (('UVMap', uv), ('Light', uv1)):
        l = me.uv_layers.new(name=nm); l.data.foreach_set('uv', a[idx].ravel())
    c = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); c.data.foreach_set('color', np.c_[col, np.ones(len(col), np.float32)].ravel())
    me.update(calc_edges=True)
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    return o


def build(level_id):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    L = json.load(open(f'{ROOT}/tools/_cache/levels/{level_id}.json'))
    lit = mesh('lit', L['lit']); mesh('aux', L['aux'])
    lib = {}
    for p in L['props']:
        if p['id'] not in lib:
            before = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f"{A}/models/props/{p['id']}.glb")
            new = [o for o in bpy.data.objects if o not in before]
            src = next(o for o in new if o.name.startswith('lod0'))
            lib[p['id']] = (src.data, src.matrix_world.copy())
            for o in new: bpy.data.objects.remove(o)
        me, mw = lib[p['id']]
        o = bpy.data.objects.new(p['id'], me); bpy.context.collection.objects.link(o)
        o.matrix_world = Matrix.Translation(b(p['p'])) @ Matrix.Rotation(p['ry'], 4, 'Z') @ Matrix.Scale(p['scale'], 4) @ mw
        if p['id'] in ('chainlink', 'hanging_industrial_lamp', 'fluorescent', 'security_light'): o.visible_shadow = False
    rt = []
    e = L['env']
    if e['sun']:
        l = bpy.data.lights.new('sun', 'SUN'); l.energy = e['sun']['intensity']; l.color = lin(e['sun']['color']); l.angle = .02
        o = bpy.data.objects.new('sun', l); o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = b(e['sun']['dir']).to_track_quat('-Z', 'Y'); bpy.context.collection.objects.link(o); rt.append(o)
    for i, q in enumerate(L['lights']):
        spot = q['kind'] == 'spot'; l = bpy.data.lights.new(f'l{i}', 'SPOT' if spot else 'POINT')
        l.energy = q['intensity']*4*math.pi; l.color = lin(q['color']); l.shadow_soft_size = .12
        if spot: l.spot_size = math.radians(q['angle']*2); l.spot_blend = .6
        o = bpy.data.objects.new(f'l{i}', l); o.location = b(q['p']); o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = b(q['dir']).to_track_quat('-Z', 'Y'); bpy.context.collection.objects.link(o)
        if q['realtime']: rt.append(o)
    w = bpy.data.worlds.new('w'); bpy.context.scene.world = w; w.use_nodes = True; nt = w.node_tree; bg = nt.nodes['Background']
    f = f'{A}/hdri/env_{level_id}.hdr'
    t = nt.nodes.new('ShaderNodeTexEnvironment'); t.image = bpy.data.images.load(f if os.path.exists(f) else f"{A}/hdri/{e['hdri']}.hdr"); nt.links.new(t.outputs[0], bg.inputs[0]); bg.inputs[1].default_value = e['envIntensity']
    s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.device = 'CPU'; s.cycles.use_adaptive_sampling = True; s.view_settings.view_transform = 'AgX'
    return L, lit, rt
