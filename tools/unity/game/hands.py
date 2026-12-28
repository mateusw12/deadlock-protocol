"""Mãos em primeira pessoa com pele, para Game/Resources/Game/hands.bytes, e poses de tools/unity/game/handPoses.ts para HandPoses.cs.

A cópia de arms.glb em Art/ saiu sem ossos; a origem (tools/models/weapons/arms.glb, arte do projeto) tem.
Uso: python -I tools/unity/game/hands.py
"""
import json, re, struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
GAME = ROOT / 'deadlock/Assets/Deadlock/Game'
KIND = {5120: 'b', 5121: 'B', 5122: 'h', 5123: 'H', 5125: 'I', 5126: 'f'}
WIDE = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}


def skin():
    raw = (ROOT / 'tools/models/weapons/arms.glb').read_bytes()
    n = struct.unpack_from('<I', raw, 12)[0]
    g = json.loads(raw[20:20 + n]); blob = raw[28 + n:]

    def read(i):
        a = g['accessors'][i]; v = g['bufferViews'][a['bufferView']]; w = WIDE[a['type']]; k = KIND[a['componentType']]
        size = struct.calcsize('<' + k) * w; step = v.get('byteStride', size); at = v.get('byteOffset', 0) + a.get('byteOffset', 0)
        big = {'B': 255, 'H': 65535, 'h': 32767, 'b': 127}.get(k, 1) if a.get('normalized') else 1
        return [tuple(x / big for x in struct.unpack_from('<%d%s' % (w, k), blob, at + i * step)) for i in range(a['count'])]

    out = bytearray()
    for name in ('hand_r', 'hand_l'):
        node = next(x for x in g['nodes'] if x['name'] == name); s = g['skins'][node['skin']]; p = g['meshes'][node['mesh']]['primitives'][0]; at = p['attributes']
        pos, nor, uv, jo, we = (read(at[k]) for k in ('POSITION', 'NORMAL', 'TEXCOORD_0', 'JOINTS_0', 'WEIGHTS_0')); idx = [int(x[0]) for x in read(p['indices'])]
        out += struct.pack('<III', len(pos), len(idx), len(s['joints']))
        for j, m in zip(s['joints'], read(s['inverseBindMatrices'])):
            b = g['nodes'][j]['name'].encode(); out += struct.pack('<B', len(b)) + b
            # Espelho em X (S·M·S), por linhas.
            f = lambda r, c: -1 if (r == 0) != (c == 0) else 1
            out += struct.pack('<16f', *[m[c * 4 + r] * f(r, c) for r in range(4) for c in range(4)])
        for a, b, c, d, e in zip(pos, nor, uv, jo, we):
            w = [round(x * 255) for x in e]; w[w.index(max(w))] += 255 - sum(w)
            out += struct.pack('<8f', -a[0], a[1], a[2], -b[0], b[1], b[2], c[0], 1 - c[1]) + struct.pack('<8B', *[int(x) for x in d], *w)
        for i in range(0, len(idx), 3):
            out += struct.pack('<3H', idx[i], idx[i + 2], idx[i + 1])
        print(name, len(pos), 'vértices', len(idx) // 3, 'triângulos', len(s['joints']), 'ossos')
    to = GAME / 'Resources/Game/hands.bytes'; to.parent.mkdir(parents=True, exist_ok=True); to.write_bytes(out)


def poses():
    s = (ROOT / 'tools/unity/game/handPoses.ts').read_text('utf-8')
    num = r'\[([^\]]*)\]'

    def pose(t):
        v = [[float(x) for x in m.split(',')] for m in re.findall(r'(?:at|turn|wrist|index|middle|ring|pinky|thumb):\s*' + num, t)]
        assert [len(x) for x in v] == [3, 4, 3, 4, 4, 4, 4, 5], t
        return ', '.join(('%g' % x + 'f') if x % 1 else '%d' % x for y in v for x in y)

    def table(mark, kind):
        body = s.split('// <%s>' % mark)[1].split('// </%s>' % mark)[0]; rows = []
        for m in re.finditer(r'^  (\w+): \{\n(.*?)^  \},?', body, re.S | re.M):
            parts = dict(re.findall(r'(right|left|reload|spin): (\{[^}]*\})', m[2])); cap = m[1][0].upper() + m[1][1:]
            rows.append('            { %s.%s, new Hands { %s } },' % (kind, cap, ', '.join('%s = new[] { %s }' % (k.capitalize(), pose(v)) for k, v in parts.items())))
        return rows

    shield = pose(re.search(r'SHIELD_POSE: HandPose = (\{[^}]*\})', s)[1])
    text = ['// Gerado por tools/unity/game/hands.py a partir de tools/unity/game/handPoses.ts: não editar à mão.', 'using System.Collections.Generic;', 'using Deadlock.Core;', '', 'namespace Deadlock.Game', '{',
            '    /// <summary>Pulso (3), giro (4), antebraço (3), indicador, médio, anelar e mínimo (4 cada), polegar (5). Eixos da web; ângulos em graus.</summary>',
            '    internal sealed class Hands { public float[] Right, Left, Reload, Spin; }', '', '    internal static class HandPoses', '    {',
            '        public static readonly float[] Shield = { %s };' % shield,
            '        public static readonly Dictionary<GrenadeId, Hands> Grenades = new Dictionary<GrenadeId, Hands>', '        {', *table('grenades', 'GrenadeId'), '        };',
            '        public static readonly Dictionary<WeaponId, Hands> Weapons = new Dictionary<WeaponId, Hands>', '        {', *table('poses', 'WeaponId'), '        };', '    }', '}', '']
    (GAME / 'Scripts/HandPoses.cs').write_text('\n'.join(text), 'utf-8', newline='\n')
    print('poses:', len(text))


skin()
poses()
