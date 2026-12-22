"""Processa props do Poly Haven: junta, normaliza a origem (base/centro), reduz em LOD0/LOD1, texturas 1K->512 WebP.
Uso: blender -b --python tools/blender/props.py -- <parte> <total>  (parte/total permite rodar em paralelo)"""
import bpy, sys, json, math
from pathlib import Path
from mathutils import Vector, Matrix

ROOT = Path(__file__).resolve().parents[2]
SRC, OUT, META = ROOT/'tools/_cache/models', ROOT/'public/assets/models/props', ROOT/'tools/_cache/props_meta'
OUT.mkdir(parents=True, exist_ok=True); META.mkdir(parents=True, exist_ok=True)
part, total = (int(a) for a in sys.argv[sys.argv.index('--')+1:][:2])
only = sys.argv[sys.argv.index('--')+3:]

# alvo de triângulos do LOD0 (padrão 3500) e escala de textura
TARGET = {'covered_car': 9000, 'modular_chainlink_fence': 2500, 'overhead_crane': 12000, 'street_lamp_01': 4000,
          'concrete_road_barrier_02': 2500, 'Barrel_01': 1400, 'barrel_03': 1200, 'wooden_crate_01': 1600, 'wooden_crate_02': 1600,
          'cardboard_box_01': 900, 'cement_bag': 844, 'modular_fire_escape': 8000, 'large_iron_gate': 6000,
          'potted_plant_02': 5000, 'planter_box_02': 1800, 'planter_pot_clay': 900, 'cafe_table': 1200, 'cafe_chair': 1800, 'bench': 3000, 'manhole': 900, 'rock_a': 1800, 'rock_b': 1800, 'rock_c': 1800, 'boulder_b': 2000, 'boulder_c': 1200, 'shrub_02': 6000, 'shrub_03': 5000, 'portable_generator': 6000, 'modular_industrial_pipes_01': 5000}
TEX = {'covered_car': 1024, 'boulder_b': 1024, 'wooden_crate_01': 1024, 'wooden_crate_02': 1024, 'Barrel_01': 1024, 'wooden_military_crate': 1024}

# conjuntos com várias peças: saída -> (origem, filtro de nomes)
import re
VARIANTS = {
    'aircon': ('exterior_aircon_unit', r'^exterior_aircon_unit$'), 'aircon_rusted': ('exterior_aircon_unit', r'rusted'),
    'trash_can': ('metal_trash_can', r'^(?!.*rust)'), 'trash_can_rust': ('metal_trash_can', r'rust'),
    'hydrant': ('fire_hydrant', r'aged'), 'chainlink': ('modular_chainlink_fence', r'fence_double$'),
    'ammo_crate': ('old_military_crate', r'_a$'), 'shutter_door': ('rollershutter_door', r'door$'),
    'shutter_door_graffiti': ('rollershutter_door', r'graffiti'), 'shutter_window': ('rollershutter_window_01', r'01$'),
    'shutter_window_graffiti': ('rollershutter_window_01', r'graffiti'), 'bush_a': ('shrub_02', r'_a$'), 'bush_c': ('shrub_02', r'_c$'),
    'bench': ('modular_street_seating', r'^(seat|seat_back|legs_single|legs_double|back_support_[lr]|crossbar)$'), 'cafe_table': ('outdoor_table_chair_set_01', r'table$'), 'cafe_chair': ('outdoor_table_chair_set_01', r'chair_01$'),
    'rock_a': ('rock_moss_set_01', r'rock01$'), 'rock_b': ('rock_moss_set_01', r'rock04$'), 'rock_c': ('rock_moss_set_01', r'rock05$'), 'boulder_b': ('namaqualand_boulder_04', r'.'), 'boulder_c': ('namaqualand_boulder_05', r'.'), 'manhole': ('water_manhole_cover', r'.'),
    'fluorescent': ('mounted_fluorescent_lights', r'_a$'),
}
SKIP = {v[0] for v in VARIANTS.values()} | {'tree_small_02', 'island_tree_02', 'shrub_04', 'fern_02', 'flower_gazania', 'flower_empodium', 'periwinkle_plant', 'grass_medium_01', 'street_lamp_02', 'rock_07', 'shrub_03', 'modular_airduct_circular_01', 'modular_industrial_pipes_01'}
# O banco vem desmontado: posição em X de cada peça depois de encaixada.
FIT = {'bench': {'legs_single': -2.03, 'legs_double': -.29, 'back_support_r': -2.03, 'back_support_l': -.29}}
SCALE = {'steel_frame_shelves_01': 0.1}

slugs = sorted(p.name for p in SRC.iterdir() if (p/f'{p.name}.gltf').exists())
slugs = [s for s in slugs if s not in SKIP] + sorted(VARIANTS)
slugs = [s for s in slugs if (s in only if only else not (OUT/f'{s.lower()}.glb').exists())]
slugs = [s for i, s in enumerate(slugs) if i % total == part]


def tris(o):
    return sum(len(p.vertices)-2 for p in o.data.polygons)


for slug in slugs:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    src, pat = VARIANTS.get(slug, (slug, '.'))
    bpy.ops.import_scene.gltf(filepath=str(SRC/src/f'{src}.gltf'))
    pieces = [o for o in bpy.data.objects if o.type == 'MESH' and re.search(pat, o.name)]
    bpy.ops.object.select_all(action='DESELECT')
    info = [(o.name, [round(v, 2) for v in o.dimensions], [round(v, 2) for v in o.matrix_world.translation], tris(o)) for o in pieces]
    for o in pieces:
        o.select_set(True)
        if o.name in FIT.get(slug, {}): o.matrix_world.translation.x = FIT[slug][o.name]
    bpy.context.view_layer.objects.active = pieces[0]
    bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
    bpy.ops.object.make_single_user(object=True, obdata=True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if len(pieces) > 1:
        bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    for o in [o for o in bpy.data.objects if o is not ob]:
        bpy.data.objects.remove(o)
    ob.data.transform(Matrix.Scale(SCALE.get(slug, 1), 4))
    co = [v.co for v in ob.data.vertices]
    lo = Vector(min(c[i] for c in co) for i in range(3)); hi = Vector(max(c[i] for c in co) for i in range(3))
    ob.data.transform(Matrix.Translation(-Vector(((lo.x+hi.x)/2, (lo.y+hi.y)/2, lo.z))))
    size = hi-lo
    n, tgt = tris(ob), TARGET.get(slug, 3500)
    lod1 = ob.copy(); lod1.data = ob.data.copy(); bpy.context.collection.objects.link(lod1)
    ob.name, lod1.name = 'lod0', 'lod1'
    for o, t in ((ob, tgt), (lod1, max(120, tgt//6))):
        if n > t:
            m = o.modifiers.new('d', 'DECIMATE'); m.ratio = t/n; m.use_collapse_triangulate = True
            bpy.context.view_layer.objects.active = o
            bpy.ops.object.select_all(action='DESELECT'); o.select_set(True)
            bpy.ops.object.modifier_apply(modifier='d')
    px = TEX.get(slug, 512)
    for im in bpy.data.images:
        if im.size[0] > px:
            im.scale(px, int(px*im.size[1]/im.size[0]))
    bpy.ops.export_scene.gltf(filepath=str(OUT/f'{slug.lower()}.glb'), export_format='GLB', export_image_format='WEBP',
                              export_image_quality=80, export_apply=True, export_animations=False)
    # mapeamento Blender (x,y,z) -> glTF (x,z,-y)
    (META/f'{slug.lower()}.json').write_text(json.dumps({'id': slug.lower(), 'size': [round(size.x, 3), round(size.z, 3), round(size.y, 3)],
        'tris': [tris(ob), tris(lod1)], 'pieces': info, 'mats': [m.name for m in ob.data.materials]}))
    print('PROP', slug, [round(v, 2) for v in size], n, tris(ob), tris(lod1), len(pieces))
