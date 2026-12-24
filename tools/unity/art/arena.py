"""Lista do que o Galpão 12 pede por id, tirada do LevelDef, com a caixa de cada objeto na web para conferir o espelhamento.
Uso: python tools/unity/art/arena.py <saida do listador de ids>"""
import json, sys
from pathlib import Path
import numpy as np
from gltfio import Gltf, parts

ROOT = Path(__file__).resolve().parents[3]
txt = Path(sys.argv[1]).read_text('utf8', errors='replace').splitlines()
line = lambda k: [x.split(':')[0] for x in next(l for l in txt if l.startswith(k+' ')).split()[1:]]
props = []
for i in line('PROPS'):
    f = ROOT/f'public/assets/models/props/{i}.glb'; e = {'id': i}
    if f.exists():
        g = Gltf(f); ps = parts(g, lambda n: n == 'lod0') or parts(g)
        a = np.concatenate([p.pos[np.unique(p.idx)] for p in ps]); e['min'], e['max'] = [round(float(v), 3) for v in a.min(0)], [round(float(v), 3) for v in a.max(0)]
    props.append(e)
# "glass" não está nos sólidos: vem dos painéis de Fixtures.Panes.
out = {'level': 'warehouse', 'props': props, 'surfaces': sorted({*line('MATS'), 'glass'})}
(ROOT/'deadlock/Assets/Deadlock/Art/Manifest/arena_warehouse.json').write_text(json.dumps(out, indent=0), 'utf8')
print(len(props), 'objetos', len(out['surfaces']), 'superfícies', sum('min' in p for p in props), 'com caixa da web')
