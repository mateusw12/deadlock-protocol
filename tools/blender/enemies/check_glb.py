"""python check_glb.py file.glb ... : contract check straight from the GLB (no Blender)"""
import json, struct, sys, os
import numpy as np
BONES = 'hips spine chest neck head shoulder_l upper_arm_l forearm_l hand_l shoulder_r upper_arm_r forearm_r hand_r thigh_l shin_l foot_l thigh_r shin_r foot_r'.split()
CT = {5121: np.uint8, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
NC = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}
for f in sys.argv[1:]:
    b = open(f, 'rb').read()
    n = struct.unpack('<I', b[12:16])[0]; g = json.loads(b[20:20 + n]); bn = b[28 + n:]

    def acc(i):
        a = g['accessors'][i]; v = g['bufferViews'][a['bufferView']]
        return np.frombuffer(bn, CT[a['componentType']], a['count'] * NC[a['type']], v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(a['count'], -1)
    N = g['nodes']; par = {c: i for i, x in enumerate(N) for c in x.get('children', [])}

    def wp(i):
        p = np.zeros(3)
        while i is not None: p = p + np.array(N[i].get('translation', [0, 0, 0])); i = par.get(i)
        return p
    print('\n==', os.path.basename(f), round(len(b) / 1e6, 2), 'MB', 'ext', g.get('extensionsUsed'), 'materials', [m['name'] for m in g['materials']], 'images', [(i['name'], i['mimeType']) for i in g['images']])
    j = [N[i]['name'] for i in g['skins'][0]['joints']]
    assert sorted(j) == sorted(BONES) and len(g['skins']) == 1, (j, len(g['skins']))
    for x in N:
        assert 'scale' not in x or np.allclose(x['scale'], 1), x
        assert 'rotation' not in x or np.allclose(np.abs(x['rotation']), [0, 0, 0, 1], atol=1e-4), x
    print('hierarchy', ' '.join(f"{N[i]['name']}<{N[par[i]]['name']}" for i in g['skins'][0]['joints']))
    ibm = acc(g['skins'][0]['inverseBindMatrices']).reshape(-1, 4, 4)
    for k, i in enumerate(g['skins'][0]['joints']): assert np.allclose(-ibm[k][3, :3], wp(i), atol=2e-3)
    for i in g['skins'][0]['joints']:
        if N[i]['name'][-2:] != '_l': print('  %-12s %s' % (N[i]['name'], np.round(wp(i), 3).tolist()))
    for x in N:
        if 'mesh' in x:
            m = g['meshes'][x['mesh']]; assert len(m['primitives']) == 1
            p = m['primitives'][0]; at = p['attributes']; P = acc(at['POSITION']); W = acc(at['WEIGHTS_0']).astype(float)
            if W.max() > 1.5: W /= 255 if W.max() < 256 else 65535
            assert 'WEIGHTS_1' not in at
            toe = P[P[:, 1] < .05]
            print(' ', x['name'], 'tris', g['accessors'][p['indices']]['count'] // 3, 'verts', len(P), 'y', P[:, 1].min().round(4), P[:, 1].max().round(3),
                  'weight sum', W.sum(1).min().round(4), W.sum(1).max().round(4), 'toe z', toe[:, 2].min().round(3), 'heel z', toe[:, 2].max().round(3), 'skinned', 'skin' in x)
