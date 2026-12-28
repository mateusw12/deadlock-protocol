"""python pack_arms.py [--no-legacy | --poses | --unpack]   (needs Pillow, scipy)
--add ids... puts only these weapons in the table of handPoses.ts and leaves the others alone.
--poses rewrites only the table in handPoses.ts. --unpack goes backwards: arms.glb -> arms_rest.glb, enough to solve and preview poses without sculpting the hand again.
$WPN_SCRATCH/arms_rest.glb + poses.json -> arms.glb (skinned hand_r / hand_l with their bones, plus the static arm_r, arm_l and arm_l_pistol) and the pose table in tools/unity/game/handPoses.ts."""
import sys, os, io, json, struct, re
import numpy as np
from PIL import Image
import hand_rig as rig
from pose_specs import ORDER, GRENADES
HERE = os.path.dirname(os.path.abspath(__file__)); SCR = os.environ['WPN_SCRATCH']; ROOT = os.path.normpath(os.path.join(HERE, '../../..'))
OUT, TS = os.path.join(ROOT, 'tools/models/weapons/arms.glb'), os.path.join(ROOT, 'tools/unity/game/handPoses.ts')
Q = dict(basecolor=82, orm=74, normal=84); ORM = 1024
if '--unpack' in sys.argv:
    j, bn = rig.read_glb(OUT); p = next(m for m in j['meshes'] if m['name'] == 'hand_r')['primitives'][0]; at = p['attributes']; back = lambda i: rig.accessor(j, bn, i)[:, (0, 2, 1)] * np.float32((1, 1, -1))
    b = bytearray(bn[:j['buffers'][0]['byteLength']])
    for k in ('POSITION', 'NORMAL'):
        v = back(at[k]).astype(np.float32); a = j['accessors'][at[k]]; o = j['bufferViews'][a['bufferView']]['byteOffset']; b[o:o + v.nbytes] = v.tobytes()
        if 'min' in a: a['min'], a['max'] = v.min(0).tolist(), v.max(0).tolist()
    p['attributes'] = {k: at[k] for k in ('POSITION', 'NORMAL', 'TEXCOORD_0')}
    j.update(nodes=[dict(name='hand', mesh=0)], meshes=[dict(name='hand', primitives=[p])]); j.pop('skins')
    js = json.dumps(j).encode(); js += b' ' * (-len(js) % 4)
    open(os.path.join(SCR, 'arms_rest.glb'), 'wb').write(struct.pack('<4sII', b'glTF', 2, 28 + len(js) + len(b)) + struct.pack('<I4s', len(js), b'JSON') + js + struct.pack('<I4s', len(b), b'BIN\0') + bytes(b)); sys.exit()
ONLY_POSES = '--poses' in sys.argv
poses = json.load(open(os.path.join(SCR, 'poses.json')))
ms, _, src, sbn = rig.meshes(os.path.join(SCR, 'arms_rest.glb')); m = ms['hand']
P = np.stack([m[0][:, 0], -m[0][:, 2], m[0][:, 1]], 1) * 100; N = np.stack([m[1][:, 0], -m[1][:, 2], m[1][:, 1]], 1); UV, I = m[2], m[3]; W = rig.weights(P)

def write_glb():
    j = dict(asset=dict(version='2.0', generator='pack_arms.py'), scene=0, scenes=[dict(nodes=[0])], nodes=[dict(name='arms', children=[])], meshes=[], skins=[], accessors=[], bufferViews=[],
             materials=src['materials'], textures=src['textures'], samplers=src.get('samplers', []), images=[], extensionsUsed=src.get('extensionsUsed', []), extensionsRequired=src.get('extensionsRequired', []))
    out = bytearray()

    def view(b, **k):
        while len(out) % 4: out.append(0)
        j['bufferViews'].append(dict(buffer=0, byteOffset=len(out), byteLength=len(b), **k)); out.extend(b); return len(j['bufferViews']) - 1

    def acc(a, typ, ct, target=None, norm=False, box=False):
        a = np.ascontiguousarray(a, dtype=rig.CT[ct]); d = dict(bufferView=view(a.tobytes(), **({'target': target} if target else {})), componentType=ct, count=len(a) if typ != 'SCALAR' else a.size, type=typ)
        if norm: d['normalized'] = True
        if box: d['min'], d['max'] = a.min(0).tolist(), a.max(0).tolist()
        j['accessors'].append(d); return len(j['accessors']) - 1

    def node(**k): j['nodes'].append(k); return len(j['nodes']) - 1

    # four weights per vertex as bytes that add up to 255
    ix = np.argsort(-W, 1)[:, :4]; w4 = np.take_along_axis(W, ix, 1); w4 = np.round(w4 / w4.sum(1, keepdims=True) * 255).astype(int); w4[:, 0] += 255 - w4.sum(1); ix = np.where(w4 > 0, ix, 0)
    aJ, aW, aUV = acc(ix, 'VEC4', 5121, 34962), acc(w4, 'VEC4', 5121, 34962, True), acc(UV, 'VEC2', 5126, 34962)
    idx = {s: acc((I if s == 'r' else I[:, ::-1]).ravel(), 'SCALAR', 5123, 34963) for s in 'rl'}

    def mesh(name, v, n, side, skin=None):
        at = dict(POSITION=acc(v / 100, 'VEC3', 5126, 34962, box=True), NORMAL=acc(rig.unit(n), 'VEC3', 5126, 34962), TEXCOORD_0=aUV)
        if skin is not None: at.update(JOINTS_0=aJ, WEIGHTS_0=aW)
        j['meshes'].append(dict(name=name, primitives=[dict(attributes=at, indices=idx[side], material=0)]))
        k = node(name=name, mesh=len(j['meshes']) - 1, **({'skin': skin} if skin is not None else {})); j['nodes'][0]['children'].append(k)

    for s, mir in (('r', (1, 1, 1)), ('l', (-1, 1, 1))):
        o = rig.ORG * mir / 100; ids = []
        for i, n in enumerate(rig.BONES):
            t = o[i] - (o[rig.PAR[i]] if rig.PAR[i] >= 0 else 0); ids.append(node(name=f'{s}_{n}', translation=np.round(t, 6).tolist()))
            if rig.PAR[i] >= 0: j['nodes'][ids[rig.PAR[i]]].setdefault('children', []).append(ids[i])
        B = np.tile(np.eye(4), (len(ids), 1, 1)); B[:, 3, :3] = -o            # column-major inverse bind matrices
        j['skins'].append(dict(name='hand_' + s, joints=ids, skeleton=ids[0], inverseBindMatrices=acc(B.reshape(-1, 16), 'MAT4', 5126)))
        j['nodes'][0]['children'].append(ids[0]); mesh('hand_' + s, P * mir, N * mir, s, len(j['skins']) - 1)

    if '--no-legacy' not in sys.argv:      # frozen copies for a ViewModel that does not know the skeleton
        hl = rig.meshes(os.path.join(ROOT, 'tools/models/weapons/carbine.glb'))[1]['hand_l'] * 100
        for n, g, s, off in (('arm_r', 'carbine', 'r', 0), ('arm_l', 'carbine', 'l', hl), ('arm_l_pistol', 'pistol', 'l', 0)):
            p = poses[g][s]; v, nn = rig.skin(P, N, W, p); R = np.array(p['R']); mir = (1, 1, 1) if s == 'r' else (-1, 1, 1)
            mesh(n, (v @ R.T + p['pos']) * mir - off, nn @ R.T * mir, s)

    for im in src['images']:
        v = src['bufferViews'][im['bufferView']]; pic = Image.open(io.BytesIO(sbn[v.get('byteOffset', 0):v.get('byteOffset', 0) + v['byteLength']])).convert('RGB')
        if im['name'] == 'orm' and pic.width > ORM: pic = pic.resize((ORM, ORM), Image.LANCZOS)
        b = io.BytesIO(); pic.save(b, 'WEBP', quality=Q[im['name']], method=6); print(im['name'], pic.size, len(b.getvalue()) // 1024, 'KB')
        j['images'].append(dict(name=im['name'], mimeType='image/webp', bufferView=view(b.getvalue())))
    while len(out) % 4: out.append(0)
    j['buffers'] = [dict(byteLength=len(out))]; j = {k: v for k, v in j.items() if v != []}
    js = json.dumps(j, separators=(',', ':')).encode(); js += b' ' * (-len(js) % 4)
    open(OUT, 'wb').write(struct.pack('<4sII', b'glTF', 2, 28 + len(js) + len(out)) + struct.pack('<I4s', len(js), b'JSON') + js + struct.pack('<I4s', len(out), b'BIN\0') + bytes(out))
    print(OUT, (28 + len(js) + len(out)) // 1024, 'KB', len(I), 'tris per hand', len(P), 'vertices')


if not ONLY_POSES: write_glb()


# ---------------------------------------------------------------- pose table
def quat(R):
    q = np.empty(4); t = np.trace(R)
    if t > 0: s = np.sqrt(t + 1) * 2; q[:] = ((R[2, 1] - R[1, 2]) / s, (R[0, 2] - R[2, 0]) / s, (R[1, 0] - R[0, 1]) / s, s / 4)
    else:
        i = int(np.argmax(np.diag(R))); a, b = (i + 1) % 3, (i + 2) % 3; s = np.sqrt(1 + R[i, i] - R[a, a] - R[b, b]) * 2
        q[i] = s / 4; q[a] = (R[a, i] + R[i, a]) / s; q[b] = (R[b, i] + R[i, b]) / s; q[3] = (R[b, a] - R[a, b]) / s
    return q


def row(p, left):
    k = -1 if left else 1; q = quat(np.array(p['R'])) * (1, k, k, 1); pos = np.array(p['pos']) * (k, 1, 1) / 100
    f = lambda a, d: '[' + ', '.join(('%.*f' % (d, x)).rstrip('0').rstrip('.').replace('-0', '-0') if d else str(int(round(x))) for x in a) + ']'
    fix = lambda s: re.sub(r'(?<![\d.])-0(?![\d.])', '0', s)
    return fix(f"{{ at: {f(pos, 4)}, turn: {f(q, 4)}, wrist: {f(p['fore'], 0)}, index: {f(p['index'], 0)}, middle: {f(p['middle'], 0)}, ring: {f(p['ring'], 0)}, pinky: {f(p['pinky'], 0)}, thumb: {f(p['thumb'], 0)} }}")


def entry(g):
    p = poses[g]; r = [f"    right: {row(p['r'], False)},", f"    left: {row(p['l'], True)},"]
    if p.get('m'): r.append(f"    reload: {row(p['m'], True)},")
    if p.get('s'): r.append(f"    spin: {row(p['s'], False)},")
    return f"  {g}: {{\n" + '\n'.join(r) + '\n  },'


for g, o in () if '--add' in sys.argv else (('battle', 'carbine'), ('scout', 'carbine'), ('lever', 'shotgun'), ('rotary', 'lmg')):      # until the model exists
    if g not in poses: poses[g] = poses[o]; print('STAND-IN', g, 'uses', o)
if '--add' in sys.argv:
    t = open(TS, encoding='utf8').read(); a, b = t.index('// <poses>'), t.index('// </poses>'); own = t[a:b]
    for g in sys.argv[sys.argv.index('--add') + 1:]:
        own = re.sub(rf'^  {g}: \{{\n.*?^  \}},\n', '', own, flags=re.S | re.M); own = own.rstrip(' ') + entry(g) + '\n  '
    open(TS, 'w', encoding='utf8', newline='\n').write(t[:a] + own + t[b:]); sys.exit()
L, LG = [entry(g) for g in ORDER], [entry(g) for g in GRENADES]
if os.path.exists(TS):
    t = open(TS, encoding='utf8').read(); v3 = lambda a: '[' + ', '.join(f'{x:.5f}' for x in a) + ']'
    r = ['/** Eixo de dobra de cada dedo e ângulos da pose de repouso da malha. */', 'const HINGE: Record<FingerName | \'thumb\', Triple> = { ' + ', '.join(f'{f}: {v3(rig.AXIS[f])}' for f in rig.NAMES) + ' };',
         'const REST_SPREAD: Record<FingerName, number> = { ' + ', '.join(f'{f}: {rig.SPREAD0[f]:g}' for f in rig.FING) + ' };', 'const REST_BEND = [' + ', '.join(f'{x:g}' for x in rig.FLEX0) + '] as const;', 'const REST_THUMB = [' + ', '.join(f'{x:g}' for x in rig.TFLEX0) + '] as const;']
    for tag, body, ind in (('rig', r, ''), ('poses', L, '  '), ('grenades', LG, '  '), ('shield', [f"export const SHIELD_POSE: HandPose = {row(poses['shield']['l'], True)};"], '')): a, b = t.index(f'// <{tag}>') + len(tag) + 5, t.index(f'// </{tag}>'); t = t[:a] + '\n' + '\n'.join(body) + '\n' + ind + t[b:]
    open(TS, 'w', encoding='utf8', newline='\n').write(t); print('poses written for', len(L), 'weapons')
