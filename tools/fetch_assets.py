"""Baixa os assets CC0 do Poly Haven para tools/_cache e gera texturas/HDRIs otimizados em public/assets.
Uso: python tools/fetch_assets.py [textures|hdris|models]"""
import json, sys, urllib.request, concurrent.futures as cf
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
CACHE = ROOT / 'tools' / '_cache'
OUT = ROOT / 'public' / 'assets'
UA = {'User-Agent': 'fps-asset-fetch/1.0'}

TEXTURES = '''hangar_concrete_floor asphalt_02 concrete_pavers concrete_floor_worn_001 long_white_tiles interior_tiles
metal_grate_rusty gravel_floor_02 metal_plate_02 wood_planks_grey brick_wall_09 painted_worn_brick corrugated_iron_02
concrete_wall_008 worn_plaster_wall beige_wall_001 precast_concrete_wall container_side rusty_metal_02 blue_metal_plate
green_metal_rust box_profile_metal_sheet white_plaster_02 rounded_square_tiled_wall plywood sparse_grass
exterior_wall_cladding rubber_tiles worn_shutter anti_slip_concrete factory_wall red_brick_03'''.split()

HDRIS = '''empty_warehouse_01 kloofendal_48d_partly_cloudy_puresky kloppenheim_07_puresky qwantani_moonrise_puresky
kloppenheim_02_puresky machine_shop_02'''.split()
SKIES = {'kloofendal_48d_partly_cloudy_puresky', 'kloppenheim_07_puresky', 'qwantani_moonrise_puresky', 'kloppenheim_02_puresky'}

MODELS = '''Barrel_01 barrel_03 wooden_crate_01 wooden_crate_02 wooden_military_crate old_military_crate cement_bag
cardboard_box_01 plastic_crate_02 steel_frame_shelves_01 steel_frame_shelves_03 hand_truck metal_tool_chest
utility_box_01 utility_box_02 power_box_01 hanging_industrial_lamp mounted_fluorescent_lights security_light covered_car
concrete_road_barrier_02 street_lamp_01 metal_trash_can trashbag old_tyre fire_hydrant exterior_aircon_unit
modular_chainlink_fence portable_generator propane_tank metal_office_desk classic_laptop worn_metal_rack drawer_cabinet
rollershutter_door industrial_pastic_container medical_box shrub_02 shrub_03 modular_fire_escape lifebuoy
security_camera_01 industrial_microscope overhead_crane large_iron_gate industrial_storage_cart modular_industrial_pipes_01
WetFloorSign_01 television_02 modular_airduct_circular_01 small_lpg_tank rollershutter_window_01'''.split()


def get(url, dst: Path):
    if dst.exists() and dst.stat().st_size > 0:
        return dst
    dst.parent.mkdir(parents=True, exist_ok=True)
    data = urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=90).read()
    tmp = dst.with_suffix(dst.suffix + '.part'); tmp.write_bytes(data); tmp.replace(dst)
    return dst


def files(slug):
    return json.loads(get(f'https://api.polyhaven.com/files/{slug}', CACHE / 'api' / f'{slug}.json').read_text())


def texture(slug):
    from PIL import Image
    f = files(slug)
    keys = {'diff': ['Diffuse', 'diff', 'coll1', 'col_1', 'col_01', 'col1'], 'nor': ['nor_gl'], 'arm': ['arm']}
    for name, cands in keys.items():
        key = next((c for c in cands if c in f), None)
        if key is None and name == 'diff':
            key = next((k for k in f if k.lower().startswith(('diff', 'col'))), None)
        if key is None:
            print('!! sem mapa', slug, name, list(f)); continue
        raw = get(f[key]['1k']['jpg']['url'], CACHE / 'textures' / f'{slug}_{name}.jpg')
        dst = OUT / 'textures' / f'{slug}_{name}.webp'
        if not dst.exists():
            Image.open(raw).convert('RGB').resize((1024, 1024)).save(dst, quality=88 if name == 'nor' else 80, method=4)


def hdri(slug):
    from PIL import Image
    f = files(slug)
    get(f['hdri']['1k']['hdr']['url'], OUT / 'hdri' / f'{slug}.hdr')
    if slug in SKIES:
        raw = get(f['tonemapped']['url'], CACHE / 'hdri' / f'{slug}.jpg')
        Image.MAX_IMAGE_PIXELS = None
        Image.open(raw).convert('RGB').resize((4096, 2048), Image.LANCZOS).save(OUT / 'hdri' / f'{slug}_sky.webp', quality=82)


def model(slug):
    g = files(slug)['gltf']['1k']['gltf']
    base = CACHE / 'models' / slug
    get(g['url'], base / f'{slug}.gltf')
    for rel, inc in g['include'].items():
        get(inc['url'], base / rel)


if __name__ == '__main__':
    what = sys.argv[1:] or ['textures', 'hdris', 'models']
    jobs = [(texture, s) for s in TEXTURES if 'textures' in what] + [(hdri, s) for s in HDRIS if 'hdris' in what] + [(model, s) for s in MODELS if 'models' in what]
    with cf.ThreadPoolExecutor(12) as ex:
        futs = {ex.submit(fn, s): s for fn, s in jobs}
        for fu in cf.as_completed(futs):
            if fu.exception():
                print('ERRO', futs[fu], repr(fu.exception()))
    print('ok', len(jobs))
