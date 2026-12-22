"""Gira cada céu para que o sol da imagem fique no azimute do sol da fase: env_<fase>.hdr e sky_<fase>.webp."""
import bpy, json, glob, math, os
import numpy as np
A, SRC = os.path.abspath('public/assets/hdri'), os.path.abspath('tools/src_hdri')
for f in glob.glob('tools/_cache/levels/*.json'):
    L = json.load(open(f)); e = L['env']
    if not e['sky']: continue
    im = bpy.data.images.load(f"{SRC}/{e['hdri']}.hdr"); w, h = im.size
    px = np.array(im.pixels[:], dtype=np.float32).reshape(h, w, 4)
    sky = bpy.data.images.load(f"{SRC}/{e['sky']}.hdr"); sw, sh = sky.size; sp = np.array(sky.pixels[:], dtype=np.float32).reshape(sh, sw, 4)
    lum = sp[..., :3].sum(2); lum[:sh//2] = 0; iy, ix = np.unravel_index(lum.argmax(), lum.shape)
    d = e['sun']['dir']; u = math.atan2(-d[2], -d[0])/(2*math.pi)+.5   # direção PARA o sol
    k = u-ix/sw
    print('SKY', L['id'], 'elevação do sol na imagem', round((iy/sh-.5)*180, 1), 'giro', round(k, 3))
    if e['hdri'] == e['sky']: px = np.roll(px, round(k*w), 1)
    px[..., :3] = np.minimum(px[..., :3], 40)  # o disco do sol já é a luz em tempo real da fase
    o = bpy.data.images.new('o', w, h, float_buffer=True); o.pixels[:] = px.ravel(); o.filepath_raw = f"{A}/env_{L['id']}.hdr"; o.file_format = 'HDR'; o.save()
    j = bpy.data.images.load(f"{SRC}/{e['sky']}_sky.webp"); jw, jh = j.size; jp = np.array(j.pixels[:], dtype=np.float32).reshape(jh, jw, 4)
    j2 = bpy.data.images.new('j', jw, jh); j2.pixels[:] = np.roll(jp, round(k*jw), 1).ravel(); j2.filepath_raw = f"{A}/sky_{L['id']}.webp"; j2.file_format = 'WEBP'; j2.save()
