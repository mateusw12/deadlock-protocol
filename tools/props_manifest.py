"""Gera src/data/props.generated.json (dimensões e triângulos) a partir dos metadados do props.py."""
import json, os
out = {}
for f in sorted(os.listdir('public/assets/models/props')):
    d = json.load(open(f'tools/_cache/props_meta/{f[:-4]}.json'))
    out[f[:-4]] = {'size': d['size'], 'tris': d['tris']}
json.dump(out, open('src/data/props.generated.json', 'w'), indent=0)
