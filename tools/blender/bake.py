"""Pré-calcula a luz de uma fase: atlas (GI + luminárias) e sondas ambientes para objetos móveis.
Uso: blender -b -t 12 --python tools/blender/bake.py -- <fase> [amostras]
Saída: public/assets/lightmaps/<fase>.webp (raiz quadrada, faixa no json) e <fase>.json"""
import bpy, sys, os, json, base64
import numpy as np
sys.path.insert(0, os.path.dirname(__file__))
import scene as S
import charts
from denoise import denoise

a = sys.argv[sys.argv.index('--')+1:]
num = [v for v in a[1:] if v.isdigit()]
ident, spp = a[0], int(num[0]) if num else 16
L, lit, rt = S.build(ident)
sc = bpy.context.scene
sc.cycles.samples = spp; sc.cycles.max_bounces = 5; sc.cycles.diffuse_bounces = 4; sc.cycles.sample_clamp_indirect = 8; sc.cycles.use_denoising = False
sc.render.bake.margin = 3; sc.render.bake.use_clear = True
OUT = f'{S.A}/lightmaps'; os.makedirs(OUT, exist_ok=True)
SIZE = L['size']

# Sondas: cubinhos de 2 cm em grade; cada face ocupa um bloco de 4x4 texels.
lo, hi, st = L['bounds']['min'], L['bounds']['max'], L['probeStep']
nx, nz = int((hi[0]-lo[0])//st)+1, int((hi[2]-lo[2])//st)+1
ys = {'station': [0.0, 1.4, 4.9]}.get(ident, [1.3, 4.9])
N = nx*nz*len(ys)
PS = 4*int(np.ceil(np.sqrt(N*6)))
cols = PS//4
D = [((1, 0, 0), (0, 1, 0), (0, 0, 1)), ((-1, 0, 0), (0, 0, 1), (0, 1, 0)), ((0, 1, 0), (0, 0, 1), (1, 0, 0)), ((0, -1, 0), (1, 0, 0), (0, 0, 1)), ((0, 0, 1), (1, 0, 0), (0, 1, 0)), ((0, 0, -1), (0, 1, 0), (1, 0, 0))]
P, UV = np.zeros((N*24, 3), np.float32), np.zeros((N*24, 2), np.float32)
k = 0
for iy, y in enumerate(ys):
    for iz in range(nz):
        for ix in range(nx):
            c = np.array(S.b((lo[0]+(ix+.5)*st, y, lo[2]+(iz+.5)*st)))
            for n, u, v in D:  # direções glTF
                n, u, v = (np.array(S.b(q)) for q in (n, u, v))
                f = k//4; bx, by = (f % cols)*4, (f//cols)*4
                for du, dv in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                    P[k] = c+.01*(n+u*du+v*dv); UV[k] = ((bx+2+du*1.9)/PS, (by+2+dv*1.9)/PS); k += 1
me = bpy.data.meshes.new('probes'); me.vertices.add(N*24); me.vertices.foreach_set('co', P.ravel()); me.loops.add(N*24); me.loops.foreach_set('vertex_index', np.arange(N*24, dtype=np.int32))
me.polygons.add(N*6); me.polygons.foreach_set('loop_start', np.arange(0, N*24, 4, dtype=np.int32)); me.uv_layers.new(name='Light').data.foreach_set('uv', UV.ravel()); me.update(calc_edges=True)
pm = bpy.data.materials.new('probe'); pm.use_nodes = True; me.materials.append(pm)
probes = bpy.data.objects.new('probes', me); sc.collection.objects.link(probes)
for q in ('visible_diffuse', 'visible_glossy', 'visible_shadow', 'visible_transmission'): setattr(probes, q, False)


def bake(ob, size, spp):
    im = bpy.data.images.new('bake', size, size, float_buffer=True, alpha=True); im.colorspace_settings.name = 'Non-Color'
    for m in ob.data.materials:
        t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = im; t.name = 'BAKE'; m.node_tree.nodes.active = t
    ob.data.uv_layers['Light'].active = True
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    out = []
    for flt, hide in (({'INDIRECT'}, False), ({'DIRECT'}, True)):
        for o in rt: o.hide_render = hide
        sc.cycles.samples = spp
        bpy.ops.object.bake(type='DIFFUSE', pass_filter=flt)
        px = np.empty(size*size*4, np.float32); im.pixels.foreach_get(px); px = px.reshape(size, size, 4)
        out.append(np.nan_to_num(px[..., :3]))
    for m in ob.data.materials: m.node_tree.nodes.remove(m.node_tree.nodes['BAKE'])
    return out


RAW = f'{S.ROOT}/tools/_cache/{ident}_raw.npz'
if '--post' in a:  # refaz só os filtros sobre o último render
    z = np.load(RAW); ind, dire, probes_img = (z[k].astype(np.float32) for k in ('ind', 'dir', 'probes'))
else:
    ind, dire = bake(lit, SIZE, spp); probes_img = sum(bake(probes, PS, 24))
    np.savez(RAW, ind=ind.astype(np.float16), dir=dire.astype(np.float16), probes=probes_img)
# A luz rebatida é suave: passa por um filtro antes do OIDN. A direta mantém a borda das sombras.
valid = (ind+dire).sum(2) > 1e-6
exr = f'{S.ROOT}/tools/_cache/{ident}_dn.exr'
soft, mask = charts.repair(ind, valid, L['rects'], 2.2)
hard, _ = charts.repair(dire, valid, L['rects'], 0)
img = np.maximum(denoise(soft, exr), 0)+np.maximum(denoise(hard, exr), 0)
charts.restore(img, ind+dire, valid, L['rects'])
rng = float(max(.5, np.percentile(img[mask].max(1), 99.7)))
enc = (np.sqrt(np.clip(img/rng, 0, 1))*255+.5).astype(np.uint8)
j = bpy.data.images.new('out', SIZE, SIZE); j.colorspace_settings.name = 'Non-Color'
j.pixels.foreach_set(np.dstack([enc/255., np.ones((SIZE, SIZE))]).astype(np.float32).ravel())
j.filepath_raw = f'{S.ROOT}/tools/_cache/{ident}_lm.png'; j.file_format = 'PNG'; j.save()

pr = np.zeros((N*6, 3), np.float32)
for i in range(N*6):
    bx, by = (i % cols)*4, (i//cols)*4; pr[i] = probes_img[by+1:by+3, bx+1:bx+3].mean((0, 1))
pr = pr.reshape(len(ys), nz, nx, 6, 3); ok = pr.sum((3, 4)) > 1e-4
for _ in range(8):  # sondas dentro de paredes herdam das vizinhas
    acc, w = np.zeros_like(pr), np.zeros(ok.shape, np.float32)
    for d in ((1, 1), (1, -1), (2, 1), (2, -1)):
        m = np.roll(ok, d[1], d[0]); acc += np.roll(pr, d[1], d[0])*m[..., None, None]; w += m
    new = ~ok & (w > 0); pr[new] = acc[new]/w[new][..., None, None]; ok = ok | new
prng = float(max(.5, np.percentile(pr, 99.8)))
json.dump({'range': rng, 'probeRange': prng, 'origin': [lo[0]+st/2, lo[2]+st/2], 'step': st, 'nx': nx, 'nz': nz, 'ys': ys,
           'probes': base64.b64encode((np.sqrt(np.clip(pr/prng, 0, 1))*255+.5).astype(np.uint8).tobytes()).decode()}, open(f'{OUT}/{ident}.json', 'w'))
print('BAKE', ident, 'faixa', round(rng, 2), 'média', round(float(img[mask].mean()), 3), 'sondas', N)
