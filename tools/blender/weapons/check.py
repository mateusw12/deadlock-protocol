"""python check.py - validates the exported GLBs against the weapon contract."""
import json, struct, os
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../public/assets/models/weapons')
BLADES = ('knife', 'karambit')
OPTIC = ('carbine', 'smg', 'marksman', 'bullpup', 'dmr', 'drum', 'pdw', 'scout', 'rotary', 'antimat', 'precision')
EXTRA = {'lever': 'lever', 'rotary': 'barrels', 'minigun': 'barrels', 'pump': 'pump'}                                      # moving part besides mag and bolt
PIVOT = (('revolver', 'mag'), ('lever', 'lever'), ('rotary', 'barrels'), ('minigun', 'barrels'))              # nodes with their own origin
for f in ('pistol', 'carbine', 'smg', 'shotgun', 'marksman', 'revolver', 'lmg', 'bullpup', 'dmr', 'drum', *BLADES, 'autopistol', 'pdw', 'battle', 'scout', 'lever', 'rotary', 'minigun', 'pump', 'antimat', 'precision', 'arms'):
    p = os.path.join(D, f + '.glb')
    if not os.path.exists(p): print(f, 'MISSING'); continue
    b = open(p, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20 + n])
    N = j['nodes']; root = [N[i] for i in j['scenes'][0]['nodes']]; ac = j['accessors']
    ch = {N[i]['name']: N[i] for i in root[0]['children']}
    err = []
    if len(root) != 1 or root[0]['name'] != (f + '_gun' if f in EXTRA.values() else f): err.append('root ' + str([r['name'] for r in root]))
    need = {'arm_r', 'arm_l', 'arm_l_pistol'} if f == 'arms' else {'body', 'muzzle'} if f in BLADES else {'body', 'mag', 'bolt', 'muzzle', 'eject', 'sight', 'hand_l'} | ({'lens'} if f in OPTIC else set()) | ({EXTRA[f]} if f in EXTRA else set())
    if set(ch) != need: err.append(f'nodes {sorted(ch)}')
    T = {}; lo, hi = [9] * 3, [-9] * 3
    for k, c in ch.items():
        if any(q in c for q in ('scale', 'rotation')): err.append(k + ' has rotation/scale')
        if 'mesh' in c:
            if 'translation' in c and (f, k) not in PIVOT: err.append(k + ' mesh has translation')
            T[k] = 0
            for pr in j['meshes'][c['mesh']]['primitives']:
                T[k] += ac[pr['indices']]['count'] // 3; a = ac[pr['attributes']['POSITION']]
                o = c.get('translation', [0, 0, 0]); a = {q: [x + y for x, y in zip(a[q], o)] for q in ('min', 'max')}
                lo = [min(x, y) for x, y in zip(lo, a['min'])]; hi = [max(x, y) for x, y in zip(hi, a['max'])]
    if f != 'arms' and not ch['muzzle']['translation'][2] < 0: err.append('muzzle not on -Z')
    for k in ch:
        if (f, k) in PIVOT and 'translation' not in ch[k]: err.append(k + ' has no pivot')
    if f != 'arms' and f not in BLADES and not ch['sight']['translation'][1] > ch['muzzle']['translation'][1]: err.append('sight below bore')
    if sum(T.values()) > (30000 if f == 'arms' else 12500): err.append('too many triangles')
    if len(b) > 3 * 1024 * 1024: err.append('too big')
    print(f"{f}: {len(b) / 1048576:.2f} MB, tris {sum(T.values())} {T}, materials {[m['name'] for m in j['materials']]}, images {[(i['name'], i['mimeType']) for i in j.get('images', [])]}")
    print('   bounds', [round(x, 3) for x in lo], [round(x, 3) for x in hi], {k: [round(x, 4) for x in c.get('translation', [0, 0, 0])] for k, c in ch.items() if 'mesh' not in c or 'translation' in c}, 'ext', j.get('extensionsRequired'))
    print('   ', 'OK' if not err else 'ERR ' + '; '.join(err))
