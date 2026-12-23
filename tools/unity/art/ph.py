"""Download do Poly Haven (CC0) para tools/_cache/ph, com conta do total baixado."""
import json, urllib.request, threading
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
CACHE = ROOT/'tools/_cache/ph'
UA = {'User-Agent': 'fps-asset-fetch/1.0'}
LEDGER, _lock = ROOT/'tools/_cache/ph_bytes.txt', threading.Lock()


def get(url, dst):
    dst = Path(dst)
    if dst.exists() and dst.stat().st_size: return dst
    dst.parent.mkdir(parents=True, exist_ok=True)
    for k in range(4):
        try: d = urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=120).read(); break
        except Exception:
            if k == 3: raise
    t = dst.with_name(f'{dst.name}.{threading.get_ident()}.part'); t.write_bytes(d)
    with _lock:
        if dst.exists(): t.unlink()
        else: t.replace(dst)
        LEDGER.open("a").write(f"{len(d)}\n")
    return dst


def files(slug): return json.loads(get(f'https://api.polyhaven.com/files/{slug}', ROOT/f'tools/_cache/api/{slug}.json').read_text('utf8'))


def model_size(slug, res='1k'):
    g = files(slug)['gltf'][res]['gltf']; return g['size'] + sum(i['size'] for i in g['include'].values())


def model(slug, res='1k'):
    g = files(slug)['gltf'][res]['gltf']; base = CACHE/f'{slug}@{res}'
    for rel, inc in g['include'].items():
        d = (base/rel).resolve(); assert d.is_relative_to(base.resolve()); get(inc['url'], d)
    return get(g['url'], base/f'{slug}.gltf')


MAPS = {'c': ['Diffuse', 'diff', 'coll1', 'col_1', 'col_01', 'col1'], 'n': ['nor_gl'], 'arm': ['arm'], 'ao': ['AO', 'ao'], 'r': ['Rough', 'rough'], 'm': ['Metal', 'metal']}


def tex(slug, res='2k', maps=('c', 'n', 'arm')):
    """Cor, normal e arm em JPG. Devolve {mapa: arquivo}."""
    f, out = files(slug), {}
    for k in maps:
        key = next((c for c in MAPS[k] if c in f), None) or (next((x for x in f if x.lower().startswith(('diff', 'col'))), None) if k == 'c' else None)
        if key: out[k] = get(f[key][res]['jpg']['url'], CACHE/'tex'/f'{slug}_{k}_{res}.jpg')
    return out
