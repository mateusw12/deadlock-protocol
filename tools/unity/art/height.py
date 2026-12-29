"""Altura das superfícies: põe o mapa de deslocamento do Poly Haven (CC0) no canal azul da máscara, que surfaces.py deixa em 0.
O desenho vai esticado de 0 (fresta) a 255 (face): a fundura em metros é do material (Paint.Reliefs). Máscara de ferrugem fica fora, porque o azul dela já tem dono.
Uso, depois de surfaces.py: python tools/unity/art/height.py. Rodar de novo não muda nada."""
import concurrent.futures as cf, json
import numpy as np
from PIL import Image
import ph

OUT = ph.ROOT/'deadlock/Assets/Deadlock/Art/Textures/Surfaces'
SLUGS = ('red_brick_03', 'brick_wall_09', 'painted_worn_brick', 'whitewashed_brick', 'cobblestone_floor_08', 'cobblestone_large_01', 'sandstone_blocks_05', 'medieval_blocks_02', 'monastery_stone_floor', 'rustic_stone_wall',
         'stacked_stone_wall', 'concrete_debris', 'concrete_pavers', 'gravel_floor_02', 'asphalt_02', 'asphalt_snow')


def height(slug, size):
    f = ph.files(slug)['Displacement']['1k']; a = np.asarray(Image.open(ph.get(f['png']['url'], ph.CACHE/'tex'/f'{slug}_disp_1k.png'))).astype(np.float64)
    if a.ndim > 2: a = a[..., 0]
    if a.shape != (size, size): a = np.asarray(Image.fromarray(a.astype(np.float32)).resize((size, size), Image.LANCZOS)).astype(np.float64)
    lo, hi = np.percentile(a, (1, 98)); return (np.clip((a-lo)/(hi-lo), 0, 1)*255+.5).astype(np.uint8), (hi-lo)/(65535 if a.max() > 255 else 255)


if __name__ == '__main__':
    with cf.ThreadPoolExecutor(6) as ex: list(ex.map(lambda s: height(s, 1024), SLUGS))
    used = {e.get('m') for e in json.loads((OUT.parents[1]/'Manifest/surfaces.json').read_text('utf8'))['items']}
    for s in SLUGS:
        for m in OUT.glob(f'{s}_r*_m.png'):
            if m.stem.endswith('_rust_m') or m.name not in used: continue
            o = np.asarray(Image.open(m)).copy(); h, span = height(s, o.shape[0]); same = np.array_equal(o[..., 2], h)
            if not same: o[..., 2] = h; Image.fromarray(o).save(m)
            print(f'{m.name:44s} faixa {span:.2f} percentis {np.percentile(h, (10, 50, 90)).astype(int).tolist()}{" igual" if same else ""}')
