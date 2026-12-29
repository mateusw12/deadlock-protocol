"""Superfícies: baixa cor e normal em 2K, monta a máscara (metal, oclusão, 0, suavidade; a altura entra depois, por height.py) em 1K e escreve o manifesto que o Editor lê.
Uso: python tools/unity/art/surfaces.py"""
import json, re, concurrent.futures as cf
from io import BytesIO
import numpy as np
from PIL import Image
import crates, ph

OUT, MAN = ph.ROOT/'deadlock/Assets/Deadlock/Art/Textures/Surfaces', ph.ROOT/'deadlock/Assets/Deadlock/Art/Manifest'
# Superfícies novas: id -> (textura, metros por repetição ou None para a medida da fonte, extras)
NEW = {
    # Cor lisa dos móveis e das peças de ferro: a tinta (cor do vértice) entra por cima de uma textura quase branca com marcas de uso ('scuff': fonte, contraste).
    'crate': (None, 1, {'set': True, 'metal': 1, 'wear': [.6, .7, 0]}),
    'flat': ('beige_wall_001', 1.2, {'scuff': ('concrete_floor_painted', .3), 'metal': 0, 'rough': 1.2, 'normal': .6, 'wear': [.55, .55, .3]}),
    'metalFlat': ('blue_metal_plate', 1.4, {'scuff': ('blue_metal_plate', .75), 'metal': .7, 'solid': True, 'rough': 1.5, 'normal': .7}),
    'asphaltCracked': ('road_damaged_2', 4, {}), 'cobble': ('cobblestone_floor_08', None, {}), 'cobbleLarge': ('cobblestone_large_01', None, {}),
    'stoneRustic': ('rustic_stone_wall', None, {}), 'stoneStacked': ('stacked_stone_wall', None, {}), 'stoneBlocks': ('medieval_blocks_02', None, {}), 'stoneFloor': ('monastery_stone_floor', None, {}),
    'plasterBroken': ('rough_plaster_broken', None, {}), 'plasterWhitewash': ('whitewashed_brick', None, {}), 'plasterMossy': ('worn_mossy_plasterwall', None, {}),
    'roofClay': ('clay_roof_tiles_02', None, {}), 'roofFiberCement': ('asbestos_sheet', None, {}), 'roofRusty': ('rusty_corrugated_iron', None, {'metal': .6}),
    'concretePanels': ('concrete_panels', None, {}), 'concreteDam': ('concrete_slab_wall', None, {}), 'concreteMoss': ('concrete_moss', None, {}), 'concreteDamaged': ('damaged_concrete_floor', None, {}), 'concreteBlock': ('concrete_block_wall', None, {}), 'floorPainted': ('concrete_floor_painted', None, {}),
    'brickFactory': ('factory_brick', None, {}), 'brickBroken': ('broken_brick_wall', None, {}),
    'woodFloor': ('wood_floor_worn', None, {}), 'woodDark': ('dark_wooden_planks', None, {}), 'woodSiding': ('weathered_plank_siding', None, {}),
    'terrazzo': ('terrazzo_tiles', None, {}), 'tilesSquare': ('square_tiled_wall', None, {}), 'linoleum': ('old_linoleum_flooring_01', None, {}), 'ceilingPanels': ('ceiling_interior', None, {}),
    'rubble': ('rubble', 2.2, {}), 'rubbleFine': ('concrete_debris', 1.8, {}), 'streetBroken': ('concrete_debris', 3.4, {}),
    'rock': ('rock_wall_10', None, {}), 'soilDry': ('dry_ground_rocks', None, {}), 'forestFloor': ('forest_leaves_02', None, {}), 'grassLush': ('leafy_grass', None, {}),
    'rustPainted': ('rusty_painted_metal', None, {'metal': .6}), 'metalPlate': ('metal_plate', None, {'metal': .8}), 'shutterPainted': ('painted_metal_shutter', None, {'metal': .6}), 'canvas': ('rough_linen', None, {'gray': True}),
    'snow': ('snow_02', None, {}), 'snowRoad': ('asphalt_snow', None, {}), 'snowPacked': ('snow_02', None, {'tint': 0xc9d2e0, 'tile': 1.3}), 'snowDirty': ('asphalt_snow', None, {'tint': 0xb8a894, 'tile': 1.6}), 'ice': (None, 1, {'tint': 0xc4d4dc, 'rough': .08, 'metal': .05, 'wear': [.15, 0, 0]}),
}


def web():
    """Lê a tabela de tools/unity/art/materials.ts."""
    out = {}
    for mid, body in re.findall(r"^  (\w+): m\(\{(.*)\}\),?$", (ph.ROOT/'tools/unity/art/materials.ts').read_text('utf8'), re.M):
        out[mid] = json.loads('{'+re.sub(r'0x([0-9a-f]+)', lambda m: str(int(m[1], 16)), re.sub(r'(\w+):', r'"\1":', body)).replace("'", '"').rstrip(', ')+'}')
    return out


def gray(a, slug):
    l = a @ np.array([.299, .587, .114]) / 255; return (np.clip(np.clip((l/l.mean()-1)*1.15+1, 0, 1.6)*(.86 if slug == 'beige_wall_001' else .62), 0, 1)*255).astype(np.uint8)


def pale(a, k):
    l = a @ np.array([.299, .587, .114]); return (np.clip((l/l.mean()-1)*k+.93, 0, 1)*255).astype(np.uint8)


def mute(a, k):
    """Tinta desbotada: `k` da cor vai para o cinza, sem mexer no claro e escuro."""
    l = (a @ np.array([.299, .587, .114]))[..., None]; return np.clip(a*(1-k)+l*k, 0, 255).astype(np.uint8)


def level(a):
    """Relevo que veio inclinado da foto: a chapa plana volta a olhar para a frente."""
    v = (a-127.5)/127.5; v[..., :2] -= np.median(v[..., :2], (0, 1)); v[..., 2] = np.maximum(v[..., 2], .05); v /= np.linalg.norm(v, axis=-1, keepdims=True); return np.clip(v*127.5+127.5, 0, 255).astype(np.uint8)


def rust(slugs, size):
    """Onde a foto tem ferrugem: laranja saturado ou casca escura sobre a tinta. Vira o canal azul da máscara, lido por _Rust no shader."""
    out = np.zeros((size, size))
    for s in slugs:
        a = np.asarray(Image.open(ph.tex(s, '2k', 'c')['c']).convert('RGB').resize((size, size), Image.LANCZOS)).astype(float); l = a.mean(-1)
        warm = (a[..., 0]-a[..., 2])/np.maximum(l, 8); warm = np.clip((warm-np.median(warm)-.18)/.5, 0, 1); dark = np.clip((np.median(l)-l)/np.median(l)*1.9-.35, 0, 1); out = np.maximum(out, np.maximum(warm, dark))
    return (out*255).astype(np.uint8)


def save_jpg(im, p): im.save(p, quality=94, subsampling=0)


def build(job):
    mid, d = job; e = {'id': mid, 'tile': d['tile'], 'tint': d['tint'], 'bump': d.get('normal', 1), 'alpha': d.get('transparent', 0), 'emissive': d.get('emissive', 0), 'wear': d.get('wear') or [], 'slug': d['tex'] or ''}
    metal = d.get('metal', 1 if d['tex'] else 0); rough = d.get('rough', 1); e['metal'], e['rough'] = metal, rough; e['hasWear'] = 'wear' in d
    if d.get('set'): c, n, m = crates.build(OUT); e.update(slug='crate_set', c=c, n=n, m=m); return e
    if not d['tex']: return e
    s = d['tex']; two, one = ph.tex(s, '2k', 'cn'), ph.tex(s, '1k', ('arm',))
    g = d.get('gray'); w = d.get('scuff'); c = OUT/(f'{w[0]}_pale{round(w[1]*100)}_c.jpg' if w else f'{s}{"_gray" if g else "_mute" if d.get("mute") else ""}_c.jpg'); n = OUT/f'{s}{"_mute" if d.get("mute") else ""}_n.jpg'
    if w and not c.exists(): save_jpg(Image.fromarray(pale(np.asarray(Image.open(ph.tex(w[0], '2k', 'c')['c']).convert('RGB').resize((1024, 1024), Image.LANCZOS)).astype(float), w[1])).convert('RGB'), c)
    if not c.exists():
        if g: save_jpg(Image.fromarray(gray(np.asarray(Image.open(two['c']).convert('RGB')).astype(float), s)).convert('RGB'), c)
        elif d.get('mute'): save_jpg(Image.fromarray(mute(np.asarray(Image.open(two['c']).convert('RGB')).astype(float), d['mute'])), c)
        else: c.write_bytes(two['c'].read_bytes())
    if not n.exists():
        if d.get('mute'): save_jpg(Image.fromarray(level(np.asarray(Image.open(two['n']).convert('RGB')).astype(float))), n)
        else: n.write_bytes(two['n'].read_bytes())
    m = OUT/f'{s}_r{round(rough*100)}_k{round(metal*100)}{"s" if d.get("solid") else ""}{"_rust" if d.get("rust") else ""}_m.png'
    if not m.exists():
        a = np.asarray(Image.open(one['arm']).convert('RGB')); o = np.zeros((*a.shape[:2], 4), np.uint8)
        o[..., 0] = 255*metal if d.get('solid') else np.clip(a[..., 2]*metal, 0, 255); o[..., 1] = a[..., 0]; o[..., 3] = 255-np.clip(a[..., 1]*rough, 0, 255)
        if d.get('rust'): o[..., 2] = rust(d['rust'], a.shape[0])
        Image.fromarray(o).save(m)
    e.update(c=c.name, n=n.name, m=m.name); return e


if __name__ == '__main__':
    OUT.mkdir(parents=True, exist_ok=True); MAN.mkdir(parents=True, exist_ok=True)
    dims = {k: (v.get('dimensions') or [2000])[0]/1000 for k, v in json.loads((ph.ROOT/'tools/_cache/api/_textures.json').read_text('utf8')).items()}
    jobs = web()
    for k, (slug, tile, x) in NEW.items(): jobs[k] = {'tex': slug, 'tile': tile or round(dims[slug], 2), 'tint': 0xffffff, **x}
    jobs['factory']['mute'] = .68
    for k, v in {'container': ('rusty_painted_metal', 'green_metal_rust'), 'sheet': ('green_metal_rust',), 'rustSteel': ('green_metal_rust',), 'factory': ('green_metal_rust',)}.items(): jobs[k]['rust'] = v
    slugs = {d['tex'] for d in jobs.values() if d['tex']} | {d['scuff'][0] for d in jobs.values() if d.get('scuff')}
    with cf.ThreadPoolExecutor(8) as ex: list(ex.map(lambda a: ph.tex(*a), [(s, *r) for s in slugs for r in (('1k', ('arm',)), ('2k', 'cn'))]))
    res = [build(j) for j in jobs.items()]
    (MAN/'surfaces.json').write_text(json.dumps({'items': res}, indent=0), 'utf8')
    used = {x for e in res for x in (e.get('c'), e.get('n'), e.get('m'))}
    for f in OUT.iterdir():
        if f.suffix in ('.jpg', '.png') and f.name not in used: print('sobra', f.name)
    print(len(res), 'superfícies', [(k, jobs[k]['tile']) for k in NEW])
