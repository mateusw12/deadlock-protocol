"""python slim.py <file.glb> <q_color> <q_orm> <q_normal> [orm_size, 0 keeps it] [ao_floor] : re-encodes the embedded WebP textures in place.
ao_floor (0..255) lifts occlusion that baked black on faces partly buried in other parts: rotary uses 0 90."""
import sys, json, struct, io, math
from PIL import Image, ImageChops, ImageStat
f, qc, qo, qn = sys.argv[1], *map(int, sys.argv[2:5]); osz = int(sys.argv[5]) if len(sys.argv) > 5 else 0; floor = int(sys.argv[6]) if len(sys.argv) > 6 else 0
b = open(f, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20 + n]); bn = b[28 + n:]
img = {i['bufferView']: i['name'] for i in j['images']}; out = bytearray()
for k, v in enumerate(j['bufferViews']):
    d = bn[v.get('byteOffset', 0):v.get('byteOffset', 0) + v['byteLength']]
    if k in img:
        nm = img[k]; im = Image.open(io.BytesIO(d)).convert('RGB'); src = im0 = im
        if nm == 'orm' and osz: im = im.resize((osz, osz), Image.LANCZOS)
        if nm == 'orm' and floor: r, g, bl = im.split(); im = src = Image.merge('RGB', (r.point(lambda x: max(x, floor)), g, bl))
        o = io.BytesIO(); im.save(o, 'WEBP', quality={'basecolor': qc, 'orm': qo}.get(nm, qn), method=6); e = o.getvalue()
        r = Image.open(io.BytesIO(e)).convert('RGB').resize(src.size); m = sum(x ** 2 for x in ImageStat.Stat(ImageChops.difference(src, r)).rms) / 3
        print(f'  {nm}: {len(d) // 1024} -> {len(e) // 1024} KB  PSNR {10 * math.log10(65025 / max(m, 1e-9)):.1f} dB'); d = e if len(e) < len(d) or src is not im0 else d
    while len(out) % 4: out.append(0)
    v['byteOffset'] = len(out); v['byteLength'] = len(d); out += d
while len(out) % 4: out.append(0)
j['buffers'][0]['byteLength'] = len(out); js = json.dumps(j, separators=(',', ':')).encode(); js += b' ' * (-len(js) % 4)
open(f, 'wb').write(struct.pack('<4sII', b'glTF', 2, 28 + len(js) + len(out)) + struct.pack('<I4s', len(js), b'JSON') + js + struct.pack('<I4s', len(out), b'BIN\0') + bytes(out))
print(f, (28 + len(js) + len(out)) // 1024, 'KB')
