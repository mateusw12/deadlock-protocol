"""Cidade destruída: carcaças, montes de escombro, ponto de ônibus e pneus, a partir de modelos abertos (CC-BY, em CREDITOS.md) e do Poly Haven.
Coordenadas do jogo (web): Y para cima, frente do veículo em +X. No Blender, X = x, Y = -z, Z = y.
Uso: python tools/unity/art/ruins.py tex; depois lock.sh heavy blender -b --factory-startup --python tools/unity/art/ruins.py [-- começo_do_id]"""
import json, math, random, sys
from pathlib import Path
import numpy as np

ROOT = Path(__file__).resolve().parents[3]
ART, SRC = ROOT/'deadlock/Assets/Deadlock/Art', ROOT/'tools/_cache/obj'
TEX, OUT, MAN = ART/'Textures/Props', ART/'Models/Built', ART/'Manifest/built.json'
HUB = 'https://huggingface.co/datasets/allenai/objaverse/resolve/main/glbs/'
FROM = {'cars': '000-083/701066df6b914fd08318524c7ccd96a7', 'police': '000-048/ad16f7085cb047b494997cf9efed5059', 'trucks': '000-116/601a416ce706453e8230b3b4c837ce84', 'bus': '000-030/c7cb694adeea44b2accb97946fb5d5e7',
        'ambulance': '000-113/41574a23a9ae4c9d990ffe672af6281e', 'bricks': '000-055/0ab5415789a1454a925d82f0650910ff', 'slabs': '000-007/d5603cfcc8d0427a912520077dbda3b4', 'chunks': '000-029/0d654a6e33624665ad20c5191f5d9d95', 'tires': '000-087/28c74702b3dd43f6af55f940d56ff145',
        'shelter': '000-066/ccf5a5e803d041c4b8dde747cbfea088', 'junk': '000-105/779d5bfe4cf843fc8242f4819779ff00'}
# Ambulância: material -> (canto x, canto y, lado) no atlas de 2048.
AMB = {'Main': (0, 0, 1024), 'Front': (1024, 0, 1024), 'Back': (0, 1024, 512), 'Details': (512, 1024, 512), 'Wheels': (1024, 1024, 512), 'Bumper': (1536, 1024, 512), 'material_0': (0, 1536, 512), 'Glass': (512, 1536, 512), 'Interior': (1024, 1536, 512)}
# Escombro: região -> (canto x, canto y, lado) no atlas de 2048.
RUB = {'bricks': (0, 0, 1024), 'c0': (1024, 0, 512), 'c1': (1536, 0, 512), 'c2': (1024, 512, 512), 'c3': (1536, 512, 512), 'slab': (0, 1024, 1024), 'wall': (1024, 1024, 512), 'steel': (1536, 1024, 512), 'wood': (1024, 1536, 512), 'road': (1536, 1536, 512)}


# ---------------------------------------------------------------- texturas (Python do sistema)
def textures():
    import io, struct
    from PIL import Image
    import ph
    rng = np.random.default_rng(7); SRC.mkdir(parents=True, exist_ok=True)

    def pictures(name):
        b = ph.get(HUB+FROM[name]+'.glb', SRC/f'{name}.glb').read_bytes(); n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20+n]); raw = b[28+n:]; out = []
        for im in j.get('images', []): v = j['bufferViews'][im['bufferView']]; o = v.get('byteOffset', 0); out.append(Image.open(io.BytesIO(raw[o:o+v['byteLength']])).convert('RGB'))
        return out
    def arr(im, size): return np.asarray(im.resize((size, size), Image.LANCZOS)).astype(np.float32)/255
    def soft(a, r):
        from PIL import ImageFilter
        return np.asarray(Image.fromarray((np.clip(a, 0, 1)*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r))).astype(np.float32)/255
    def cloud(size, first, steps=5):
        a, w, t = np.zeros((size, size), np.float32), 1, 0
        for i in range(steps): n = min(size, first*2**i); a += w*np.asarray(Image.fromarray(rng.random((n, n)).astype(np.float32)).resize((size, size), Image.BICUBIC)); t += w; w *= .55
        a /= t; return np.clip((a-a.mean())/(a.std()*5)+.5, 0, 1)
    def step(a, lo, hi): t = np.clip((a-lo)/(hi-lo), 0, 1); return t*t*(3-2*t)
    def lum(c): return c @ np.array([.299, .587, .114], np.float32)
    def mix(a, b, k): return a*(1-k[..., None])+b*k[..., None]
    def relief(h, k):
        x, y = (np.roll(h, -1, 1)-np.roll(h, 1, 1))*k, (np.roll(h, 1, 0)-np.roll(h, -1, 0))*k; n = np.stack([-x, -y, np.ones_like(h)], -1); return n/np.linalg.norm(n, axis=-1, keepdims=True)
    def join(n, d): v = np.stack([n[..., 0]+d[..., 0], n[..., 1]+d[..., 1], n[..., 2]*d[..., 2]], -1); return v/np.linalg.norm(v, axis=-1, keepdims=True)
    def normal(im, size): return arr(im, size)*2-1
    def save(name, c, n, m):
        Image.fromarray((np.clip(c, 0, 1)*255).astype(np.uint8)).save(TEX/f'dl_{name}_c.jpg', quality=93, subsampling=0); Image.fromarray((np.clip(n*.5+.5, 0, 1)*255).astype(np.uint8)).save(TEX/f'dl_{name}_n.jpg', quality=93, subsampling=0)
        Image.fromarray((np.clip(np.stack(m, -1), 0, 1)*255).astype(np.uint8)).save(TEX/f'dl_{name}_m.png'); print(name, c.shape[:2], flush=True)
    def photo(slug, size, k='c'): return arr(Image.open(ph.tex(slug, '1k', (k,))[k]).convert('RGB'), size)

    def weather(c, n, metal, ao, smooth, rust, soot, dust, fade=0):
        """Tinta gasta: ferrugem por cima das falhas, fuligem em nuvens e pó de reboco. `rust` e `soot` são a fração coberta."""
        s = c.shape[0]; c = mix(c, np.repeat(lum(c)[..., None], 3, -1)*.95, np.full((s, s), fade, np.float32)); a, b, d = cloud(s, 6, 7), cloud(s, 3, 6), cloud(s, 24, 5)
        iron = photo('rusty_metal_04', s) if s <= 1024 else np.tile(photo('rusty_metal_04', s//2), (2, 2, 1)); warm = step(iron[..., 0]-iron[..., 2], .04, .2); iron = mix(np.full_like(iron, .2)*np.array([1.2, .8, .6], np.float32), iron, warm)*1.25
        q = np.quantile(a, 1-rust); r = step(a+(d-.5)*.25, q-.02, q+.035); q = np.quantile(b, 1-soot); f = step(b+(a-.5)*.3, q-.12, q+.16)
        out = mix(mix(c, iron, r*.94), np.full_like(c, .045)+c*.12, f*.86); out = mix(out, np.full_like(c, 1)*np.array([.46, .42, .36], np.float32), dust*(.35+.65*step(d, .35, .75))*(1-f*.4))
        return out, join(n, relief(d*.35-r*.5+a*.2, 5*s/1024)), (metal*(1-r)*(1-f), ao, r*0, np.clip(smooth*(1-r)*(1-f*.8)*(1-dust), .06, 1))

    flat = lambda s: np.dstack([np.zeros((s, s), np.float32)]*2+[np.ones((s, s), np.float32)]); one = lambda s, v=1.: np.full((s, s), v, np.float32)
    for k, i in (('a', 0), ('b', 3)):
        p = pictures('cars'); m = arr(p[i+1], 1024); c = arr(p[i], 1024); save('wreck_'+k, *weather(c*.85+.05, normal(p[i+2], 1024), m[..., 2]*.4, m[..., 0]*.6+.4, 1-m[..., 1], .34, .16, .2))
    p = pictures('police'); m = arr(p[1], 1024); c = arr(p[0], 1024); save('wreck_c', *weather(np.sqrt(c)*.55+.03, normal(p[2], 1024), m[..., 2]*.3, m[..., 0]*.6+.4, 1-m[..., 1], .42, .12, .18))
    # Caminhão de coleta: a foto traz tinta nova; o para-brisa azul vira vidro escuro.
    for k, i, worn in (('a', 2, .3), ('b', 5, .2)):
        c = arr(pictures('trucks')[i], 2048); g = lum(c); pane = step(soft(step(c[..., 2]-c[..., 0], .02, .12), 3), .35, .7); d = np.clip(g-soft(g, 14)+.5, 0, 1); c = mix(c*np.array([.8, .74, .7], np.float32), np.full_like(c, .035), pane*.9)
        save('truck_'+k, *weather(c, relief(d, 5), one(2048, .05), one(2048), .32+pane*.45, worn, .3, .16, .3 if k == 'a' else .75))
    p = pictures('bus'); m = arr(p[1], 2048); c = arr(p[0], 2048); save('bus', *weather(c*.9, normal(p[3], 2048), m[..., 2]*.25, one(2048), 1-m[..., 1], .16, .24, .2, .15))
    # Ambulância: um material por parte vira um atlas só.
    p = pictures('ambulance'); at = {'Main': (0, 1, 2), 'Glass': (3, 4, 5), 'Front': (6, 7, 8), 'Bumper': (9, 10, 11), 'material_0': (12, 13, 15), 'Wheels': (16, 17, 18), 'Back': (19, 20, 21), 'Details': (22, 23, 24)}
    c, m, n = np.full((2048, 2048, 3), .02, np.float32), np.ones((2048, 2048, 3), np.float32), flat(2048)
    for k, (i, j, q) in at.items(): x, y, s = AMB[k]; w = (slice(y, y+s), slice(x, x+s)); c[w], m[w], n[w] = arr(p[i], s), arr(p[j], s), normal(p[q], s)
    x, y, s = AMB['Glass']; c[y:y+s, x:x+s] = .03; m[y:y+s, x:x+s] = (1, .2, 0)
    # Emblema do fabricante na grade: some no metal em volta.
    for x, y, a, b in ((1652, 1365, 26, 26), (1860, 1142, 25, 25), (1550, 1380, 14, 24), (1583, 1379, 14, 20)):
        w = (slice(y-b, y+b), slice(x-a, x+a))
        for t in (c, m, n): e = t[w]; t[w] = np.linspace(e[:, :2].mean(1), e[:, -2:].mean(1), 2*a, axis=1)
    save('ambulance', *weather(c*.86, n, m[..., 2]*.25, m[..., 0]*.5+.5, 1-m[..., 1], .2, .26, .2, .22))
    # Escombro: tijolos e pedaços escaneados, laje, parede, ferro, madeira e asfalto.
    c, n, sm = np.zeros((2048, 2048, 3), np.float32), flat(2048), one(2048, .1); p = pictures('bricks'); q = pictures('chunks')
    def put(k, col, nor, smooth=.1): x, y, s = RUB[k]; w = (slice(y, y+s), slice(x, x+s)); c[w], n[w], sm[w] = col, nor, smooth
    b = arr(p[0], 1024); put('bricks', mix(b*1.35+.02, np.full_like(b, 1)*np.array([.56, .5, .43], np.float32), .1+.42*step(cloud(1024, 20), .42, .72)), normal(p[1], 1024))
    for i in range(4): a = arr(q[i], 512); g = lum(a); put(f'c{i}', a*1.05+.03, relief(np.clip(g-soft(g, 9)+.5, 0, 1), 5))
    for k, slug, tint in (('slab', 'concrete_floor_worn_001', (1.12, 1.08, 1.02)), ('wall', 'red_brick_plaster_patch_02', (.86, .84, .82)), ('steel', 'rusty_metal_02', (.5, .42, .38)), ('wood', 'weathered_planks', (.8, .76, .72)), ('road', 'asphalt_04', (1.2, 1.15, 1.1))):
        s = RUB[k][2]; put(k, photo(slug, s)*np.array(tint, np.float32), photo(slug, s, 'n')*2-1, .25 if k == 'steel' else .1)
    save('rubble', c, n, (one(2048, 0), one(2048), one(2048, 0), sm))
    p = pictures('slabs'); g = arr(p[0], 1024); d = cloud(1024, 16); save('slabs', mix(np.sqrt(g)*.8*np.array([1.04, 1, .95], np.float32), np.ones_like(g)*np.array([.52, .48, .42], np.float32), .12+.3*step(d, .45, .75)), normal(p[1], 1024), (one(1024, 0), one(1024), one(1024, 0), one(1024, .1)))
    p = pictures('tires'); m = arr(p[1], 1024); save('tires', *weather(arr(p[0], 1024)*1.1+.02, normal(p[2], 1024), m[..., 2]*0, one(1024), 1-m[..., 1], .06, .1, .3))
    p = pictures('shelter'); m = arr(p[1], 1024); save('shelter', *weather(arr(p[0], 1024)*1.2+.02, normal(p[3], 1024), m[..., 2]*.25, one(1024), 1-m[..., 1], .16, .14, .22))
    p = pictures('junk'); save('junk', *weather(arr(p[0], 1024)*1.15, normal(p[2], 1024), one(1024, 0), one(1024), lum(arr(p[1], 1024))*.4, .04, .08, .2))


# ---------------------------------------------------------------- modelos (Blender)
def models(only):
    import bpy, bmesh
    from mathutils import Vector, Matrix, noise
    mats = {}

    def mat(n):
        if n not in mats: mats[n] = bpy.data.materials.new(n)
        return mats[n]

    def fetch(name):
        """Importa, aplica as posições e devolve as malhas soltas."""
        old = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=str(SRC/f'{name}.glb')); new = [o for o in bpy.data.objects if o not in old]; out = []
        for o in new:
            if o.type != 'MESH' or not o.data.polygons or not o.data.materials: continue
            me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); me.transform(o.matrix_world); out.append((o.name, [m.name.split('.0')[0] if m else '' for m in o.data.materials], me))
        for o in new: bpy.data.objects.remove(o)
        return out

    def span(ms): P = [v.co for m in ms for v in m.vertices]; return Vector([min(p[i] for p in P) for i in range(3)]), Vector([max(p[i] for p in P) for i in range(3)])

    def region(me, box, size=2048):
        """Leva o UV 0-1 da malha para a região do atlas. O V do Blender sobe; o da imagem desce."""
        x, y, s = box; e = 1.5/s
        for l in me.uv_layers[0].data: u, v = l.uv; u = min(1-e, max(e, u if 0 <= u <= 1 else u % 1)); v = min(1-e, max(e, v if 0 <= v <= 1 else v % 1)); l.uv = ((x+u*s)/size, 1-(y+(1-v)*s)/size)

    def blend(ms, name):
        """Junta malhas numa só, com um material."""
        bm = bmesh.new()
        for m in ms: bm.from_mesh(m)
        me = bpy.data.meshes.new(name)
        for f in bm.faces: f.material_index = 0
        bm.to_mesh(me); bm.free(); me.materials.append(mat(name)); return me

    def thin(me, want):
        n = sum(len(p.vertices)-2 for p in me.polygons)
        if n <= want: return me.copy()
        o = bpy.data.objects.new('t', me.copy()); bpy.context.collection.objects.link(o); d = o.modifiers.new('d', 'DECIMATE'); d.ratio = want/n; d.use_collapse_triangulate = True
        out = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o); return out

    def write(rid, lods, maps=(), plain=()):
        """`lods`: uma lista de malhas por nível."""
        for o in list(bpy.data.objects): bpy.data.objects.remove(o)
        tris = []
        for i, ms in enumerate(lods):
            bm = bmesh.new(); slots = []; me = bpy.data.meshes.new(f'{rid}_LOD{i}')
            for m in ms:
                k = m.materials[0].name; k in slots or slots.append(k); a = len(bm.faces); bm.from_mesh(m); bm.faces.ensure_lookup_table()
                for f in bm.faces[a:]: f.material_index = slots.index(k)
            bmesh.ops.triangulate(bm, faces=bm.faces[:]); bm.to_mesh(me); tris.append(len(bm.faces)); bm.free()
            for k in slots: me.materials.append(mat(k))
            o = bpy.data.objects.new(me.name if len(lods) > 1 else rid, me); bpy.context.collection.objects.link(o)
        OUT.mkdir(parents=True, exist_ok=True); bpy.ops.export_scene.gltf(filepath=str(OUT/f'{rid}.glb'), export_format='GLB', export_yup=True, export_tangents=True, export_materials='EXPORT', export_image_format='NONE')
        print(rid, tris, [round(x, 2) for x in span(lods and [m for m in lods[0]])[1]-span(lods[0])[0]], flush=True)
        items.append({'id': rid, 'model': f'Models/Built/{rid}.glb', 'tris': tris, 'materials': list(plain), 'levels': len(lods), 'maps': [{'name': m, 'kind': 'opaque', 'c': f'{m}_c.jpg', 'n': f'{m}_n.jpg', 'm': f'{m}_m.png', 'color': [1, 1, 1, 1], 'metal': 0, 'rough': 1, 'bump': 1} for m in maps]})

    def stand(me, turn, size, roll=0, drop=0):
        """Gira `turn` graus em pé, encaixa em (comprimento, altura, largura) do jogo e apoia no chão."""
        me.transform(Matrix.Rotation(math.radians(turn), 4, 'Z')); lo, hi = span([me]); c = (lo+hi)/2; d = hi-lo
        me.transform(Matrix.Diagonal((size[0]/d.x, size[2]/d.y, size[1]/d.z, 1)) @ Matrix.Translation((-c.x, -c.y, -lo.z)))
        if roll: me.transform(Matrix.Rotation(math.radians(roll), 4, 'X')); lo, hi = span([me]); me.transform(Matrix.Translation((0, 0, -lo.z)))
        if drop: me.transform(Matrix.Translation((0, 0, -drop)))
        return me

    want = lambda k: k.startswith(only)

    # ---- veículos
    if want('wreck_'):
        for (n, _, me), k in zip(fetch('cars'), 'ab'): m = stand(blend([me], f'dl_wreck_{k}'), TURN[f'car_{k}'], (4.1, 1.38, 1.76)); write(f'wreck_car_{k}', [[thin(m, t)] for t in (99999, 900, 260)], [f'dl_wreck_{k}'])
        for (n, _, me), k in zip(fetch('police'), 'cd'):
            m = stand(blend([me], 'dl_wreck_c'), TURN[f'car_{k}'], (4.2, 1.36, 1.74)); write(f'wreck_car_{k}', [[thin(m, t)] for t in (6500, 1600, 380)], ['dl_wreck_c'])
        for n, k, me in fetch('trucks'):
            v = {'vehicle3': 'a', 'vehicle6': 'b'}.get(k[0])
            if v and len(me.polygons) > 100: m = stand(blend([me], 'dl_truck_'+v), TURN['truck'], (6.5, 2.72, 2.42)); write('wreck_truck_'+v, [[thin(m, t)] for t in (99999, 1700, 420)], ['dl_truck_'+v])
        m = stand(blend([fetch('bus')[0][2]], 'dl_bus'), TURN['bus'], (6.5, 2.66, 2.44)); write('wreck_bus', [[thin(m, t)] for t in (99999, 2000, 460)], ['dl_bus'])
        parts = []
        for n, k, me in fetch('ambulance'): region(me, AMB[k[0]]); parts.append(me)
        m = stand(blend(parts, 'dl_ambulance'), TURN['ambulance'], (6.1, 2.72, 2.36)); write('wreck_ambulance', [[thin(m, t)] for t in (13000, 3200, 600)], ['dl_ambulance'])

    if want('street_'):
        for rid, src, name, turn, size, tris in (('street_tires', 'tires', 'dl_tires', 0, (1.5, .95, 1.5), (3000, 900, 260)), ('street_shelter', 'shelter', 'dl_shelter', TURN['shelter'], (3.5, 2.46, 1.9), (9999, 900, 260)), ('street_junk', 'junk', 'dl_junk', 0, (2.4, .9, 1.7), (5000, 1300, 300))):
            ms = [m for n, k, m in fetch(src)]; big = max(ms, key=lambda m: len(m.polygons)); m = stand(blend([big], name), turn, size); write(rid, [[thin(m, t)] for t in tris], [name])

    # ---- escombro
    if not want('rubble_'): return
    def skin(name, reg, mname, scale, tris):
        """Casca escaneada de um monte: posição no plano, altura sobre a própria média e UV, por nível."""
        me = blend([m for n, k, m in fetch(name)], mname); reg and region(me, RUB[reg]); lo, hi = span([me]); c = (lo+hi)/2; me.transform(Matrix.Scale(scale, 4) @ Matrix.Translation((-c.x, -c.y, -lo.z))); w, d = (hi.x-lo.x)*scale/2, (hi.y-lo.y)*scale/2
        G = 48; tot, cnt = np.zeros((G, G)), np.zeros((G, G)); co = np.array([v.co for v in me.vertices]); gi = np.clip(((co[:, 0]/w+1)*G/2).astype(int), 0, G-1); gk = np.clip(((co[:, 1]/d+1)*G/2).astype(int), 0, G-1); np.add.at(tot, (gi, gk), co[:, 2]); np.add.at(cnt, (gi, gk), 1)
        for _ in range(7):
            for a in (tot, cnt): q = np.pad(a, 1); a[:] = (q[1:-1, 1:-1]*2+q[:-2, 1:-1]+q[2:, 1:-1]+q[1:-1, :-2]+q[1:-1, 2:])/6
        mean = tot/np.maximum(cnt, 1e-6); out = []
        for t in tris:
            m = thin(me, t); u = m.uv_layers[0].data; V_ = []
            for v in m.vertices: x, y, z = v.co; i, k = (min(G-1, max(0, int((q+1)*G/2))) for q in (x/w, y/d)); V_.append((x, y, z-mean[i, k]-.22*max(0, math.hypot(x/w, y/d)-.72)))
            out.append((V_, [[(m.loops[l].vertex_index, tuple(u[l].uv)) for l in p.loop_indices] for p in m.polygons]))
        return out
    SKIN = {'bricks': skin('bricks', 'bricks', 'dl_rubble', .085, (2600, 800, 200)), 'slabs': skin('slabs', None, 'dl_slabs', .19, (8000, 2200, 500))}
    def brick(R):
        """Tijolo solto, lascado; cada face pega um trecho do atlas."""
        l, w, t = .12*R.uniform(.45, 1), .055, .032; P = [(x*l*R.uniform(.86, 1), y*w*R.uniform(.86, 1), z*t*R.uniform(.86, 1)) for x, y, z in ((-1, -1, -1), (1, -1, -1), (1, 1, -1), (-1, 1, -1), (-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1))]; fs = []
        for q in ((3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (2, 3, 7, 6), (1, 2, 6, 5), (3, 0, 4, 7)): u, v = R.uniform(.02, .45), R.uniform(.55, .95); fs.append([(P[i], (u+a*.035, v+b*.02)) for i, (a, b) in zip(q, ((0, 0), (1, 0), (1, 1), (0, 1)))])
        return fs
    chunks = [[], [], []]
    for i, (n, k, me) in enumerate(fetch('chunks')):
        lo, hi = span([me]); r = max(hi-lo); me.transform(Matrix.Scale(1/r, 4) @ Matrix.Translation(-(lo+hi)/2)); region(me, RUB[f'c{i}'])
        for q, t in zip(chunks, (260, 80, 26)): m = thin(me, t); u = m.uv_layers[0].data; q.append([[(tuple(m.vertices[m.loops[l].vertex_index].co), tuple(u[l].uv)) for l in p.loop_indices] for p in m.polygons])

    class Heap:
        def __init__(s, lod): s.lod, s.bm = lod, {}
        def layer(s, name):
            if name not in s.bm: s.bm[name] = bmesh.new(); s.bm[name].loops.layers.uv.verify()
            return s.bm[name]
        def faces(s, fs, M, name='dl_rubble', smooth=False):
            bm = s.layer(name); uvl = bm.loops.layers.uv.active; seen = {}
            for f in fs:
                vs = []
                for co, _ in f:
                    k = tuple(round(x, 5) for x in co)
                    if k not in seen: seen[k] = bm.verts.new(M @ Vector(co))
                    vs.append(seen[k])
                if len(set(vs)) < 3: continue
                try: g = bm.faces.new(vs)
                except ValueError: continue
                g.smooth = smooth
                for l, (_, u) in zip(g.loops, f): l[uvl].uv = u
        def meshes(s):
            out = []
            for k, bm in s.bm.items(): me = bpy.data.meshes.new(k); bm.normal_update(); bm.to_mesh(me); bm.free(); me.materials.append(mat(k)); out.append(me)
            return out

    def place(R, x, y, z, normal, size, lift=0, up=.65):
        """Deita a peça no declive: `up` 1 segue a normal, 0 é solta."""
        n = (Vector(normal)*up+Vector((R.uniform(-1, 1), R.uniform(-1, 1), R.uniform(-.2, 1)))*(1-up)).normalized(); q = Vector((0, 0, 1)).rotation_difference(n)
        return Matrix.Translation(Vector((x, y, z))+n*lift) @ q.to_matrix().to_4x4() @ Matrix.Rotation(R.uniform(0, 6.283), 4, 'Z') @ Matrix.Scale(size, 4)

    def plate(R, L, W, T, reg, lod, rods=0):
        """Laje partida: contorno irregular, borda lascada em três anéis e ferros tortos numa ponta. Plana em XY."""
        n = (18, 11, 7)[lod]; ring = []
        for i in range(n):
            a = 2*math.pi*(i+R.uniform(-.25, .25))/n; c, s_ = math.cos(a), math.sin(a); k = 1/max(abs(c), abs(s_)); k = min(k, 1.22)*R.uniform(.8, 1.04); ring.append((c*k*L/2, s_*k*W/2))
        lv = [(-T/2, .94), (0, 1.0), (T/2, .92)] if lod == 0 else [(-T/2, 1), (T/2, .95)]; x0, y0, sz = RUB[reg]; per = 2.6 if reg == 'slab' else 1.7
        ou, ov = R.uniform(0, max(.01, 1-L*1.25/per)), R.uniform(0, max(.01, 1-W*1.25/per)); uv = lambda p, q: ((x0+min(.995, max(.005, ou+(p+L*.62)/per))*sz)/2048, 1-(y0+min(.995, max(.005, ov+(q+W*.62)/per))*sz)/2048)
        P = [[(x*k*(1+R.uniform(-.05, .05)), y*k*(1+R.uniform(-.05, .05)), z+(R.uniform(-.2, .2)*T if len(lv) == 3 and j == 1 else 0)) for x, y in ring] for j, (z, k) in enumerate(lv)]; fs = []
        top = P[-1]; bot = P[0]; c = (0, 0, T/2+R.uniform(-.01, .015)); d = (0, 0, -T/2)
        for i in range(n):
            j = (i+1) % n; fs.append([(c, uv(0, 0)), (top[i], uv(*top[i][:2])), (top[j], uv(*top[j][:2]))]); fs.append([(d, uv(0, 0)), (bot[j], uv(*bot[j][:2])), (bot[i], uv(*bot[i][:2]))])
            for a, b in zip(P, P[1:]):
                w = lambda p, h: uv(p[0]+h*.8*(1 if p[0] > 0 else -1)*-1, p[1]+h*.8); fs.append([(a[i], w(a[i], 0)), (a[j], w(a[j], 0)), (b[j], w(b[j], T)), (b[i], w(b[i], T))])
        if lod < 2:
            for i in range(rods): y = (i-(rods-1)/2)*W*.6/max(1, rods-1); fs += rod(R, (L*.36, y, R.uniform(-.3, .3)*T), (1, R.uniform(-.25, .25), R.uniform(-.1, .45)), R.uniform(.35, .85), .008, lod)
        return fs

    def rod(R, at, way, length, r, lod):
        """Vergalhão torto, de 4 lados."""
        n = 4 if lod == 0 else 2; p, d = Vector(at), Vector(way).normalized(); side = 4 if lod == 0 else 3; rings = []; x0, y0, sz = RUB['steel']; bend = Vector((R.uniform(-.5, .5), R.uniform(-.5, .5), R.uniform(-.7, .3)))
        for i in range(n+1):
            u = d.orthogonal().normalized(); v = d.cross(u); rings.append([tuple(p+(u*math.cos(a)+v*math.sin(a))*r) for a in [2*math.pi*k/side for k in range(side)]]); p = p+d*length/n; d = (d+bend/n).normalized()
        uv = lambda i, k: ((x0+(.1+.02*k)*sz)/2048, 1-(y0+(.1+.75*i/n)*sz)/2048)
        return [[(rings[i][k], uv(i, k)), (rings[i][(k+1) % side], uv(i, k+1)), (rings[i+1][(k+1) % side], uv(i+1, k+1)), (rings[i+1][k], uv(i+1, k))] for i in range(n) for k in range(side)]

    def bar(L, W, T, reg):
        """Tábua ou viga reta."""
        x0, y0, sz = RUB[reg]; x, y, z = L/2, W/2, T/2; P = [(-x, -y, -z), (x, -y, -z), (x, y, -z), (-x, y, -z), (-x, -y, z), (x, -y, z), (x, y, z), (-x, y, z)]; k = min(.98/L, .55)
        return [[(P[i], ((x0+(.01+((P[i][0]+x)*k))*sz)/2048, 1-(y0+(.1+min(.8, ((P[i][1]+y)+(P[i][2]+z))*k*1.3))*sz)/2048)) for i in q] for q in ((3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (2, 3, 7, 6), (1, 2, 6, 5), (3, 0, 4, 7))]

    def heap(rid, boxes, seed, slope=1.75, reach=.9, count=(110, 16, 8, 3), skins=(), base='rubbleFine#cfc6ba', big=1., round_=5):
        """Monte que veste os sólidos `boxes` (x, z, comprimento, largura, topo). `count`: tijolos, pedaços, lajes e madeiras."""
        X = max(abs(b[0])+b[2]/2 for b in boxes)+reach; Z = max(abs(b[1])+b[3]/2 for b in boxes)+reach
        def high(x, z):
            h = 0
            for bx, bz, l, w, t in boxes:
                d = math.hypot(max(0, abs(x-bx)-l/2+.05), max(0, abs(z-bz)-w/2+.05)); h = max(h, t+.07-d*slope if t > .3 else t*(1-d/reach))
            q = noise.noise(Vector((x*1.1, z*1.1, seed)))*.22+noise.noise(Vector((x*2.9, z*2.9, seed+5)))*.12; edge = min(1, max(0, (1-((abs(x)/X)**round_+(abs(z)/Z)**round_)**(1/round_)+noise.noise(Vector((x*2, z*2, seed+3)))*.1)/.22)); foot = .1*edge*(1+noise.noise(Vector((x*1.7, z*1.7, seed+9))))
            return max(h+q*min(1, h*1.5), foot-.03)*(edge if h < .5 else 1)-(.04 if edge < .02 else 0)
        def tilt(x, z, e=.12): return Vector((high(x-e, z)-high(x+e, z), high(x, z-e)-high(x, z+e), 2*e)).normalized()
        out = []
        for lod in range(3):
            H = Heap(lod); step = (.2, .34, .5)[lod]; nx, nz = max(4, round(2*X/step)), max(4, round(2*Z/step)); g = [[(-X+2*X*i/nx, -Z+2*Z*k/nz) for k in range(nz+1)] for i in range(nx+1)]; pt = [[(x, z, high(x, z)) for x, z in row] for row in g]
            def corner(p, ax): return (p, (p[1], p[2]) if ax == 0 else (p[0], p[2]) if ax == 1 else (p[0], p[1]))
            fs = []
            for i in range(nx):
                for k in range(nz):
                    q = [pt[i][k], pt[i+1][k], pt[i+1][k+1], pt[i][k+1]]
                    if max(p[2] for p in q) < -.005: continue
                    n = (Vector(q[2])-Vector(q[0])).cross(Vector(q[3])-Vector(q[1])); ax = max(range(3), key=lambda a: abs(n[a])*(1.3 if a == 2 else 1)); fs.append([corner(p, ax) for p in q])
            H.faces(fs, Matrix(), base, True)
            for kind, cx, cz, turn, sx, sz, gain in skins:
                if lod == 2 and kind == 'slabs': continue
                vs, faces = SKIN[kind][lod]; c, s_ = math.cos(turn), math.sin(turn); W = []
                for x, z, d in vs:
                    x, z = x*sx, z*sz; x, z = cx+x*c-z*s_, cz+x*s_+z*c; h = high(x, z); W.append(tuple(Vector((x, z, h+.03))+tilt(x, z, .4)*d*gain) if h > -.03 else (x, z, -.12))
                H.faces([[(W[i], u) for i, u in f] for f in faces if any(W[i][2] > -.05 for i, _ in f)], Matrix(), 'dl_slabs' if kind == 'slabs' else 'dl_rubble')
            R = random.Random(seed); area = [(x, z) for x in np.arange(-X, X, .1) for z in np.arange(-Z, Z, .1)]
            weight = [min(1, max(0, high(x, z)+.1)*1.6+.3) for x, z in area]
            nb, nc, ns, nw = count
            for i, (x, z) in enumerate(R.choices(area, weight, k=ns)):
                L, W, T = R.uniform(.8, 1.7)*big, R.uniform(.6, 1.15)*big, R.uniform(.12, .2); reg = 'wall' if i % 4 == 2 else 'road' if i % 7 == 5 else 'slab'; T = .24 if reg == 'wall' else T; r2 = random.Random(seed*31+i); n = tilt(x, z); h = high(x, z); H.faces(plate(r2, L, W, T, reg, lod, 3 if i % 3 == 0 else 0), place(r2, x, z, h, n, 1, .02, .82))
            for i, (x, z) in enumerate(R.choices(area, weight, k=nc)):
                r2 = random.Random(seed*37+i); k = r2.uniform(.24, .72)*(1 if i % 3 else 1.25)*big; m = place(r2, x, z, high(x, z), tilt(x, z), k, -.02, .4)
                if lod < 2 or i % 2 == 0: H.faces(chunks[lod][i % 4], m, smooth=lod == 0)
            for i, (x, z) in enumerate(R.choices(area, weight, k=nw)):
                r2 = random.Random(seed*41+i); long = r2.uniform(1.3, 2.4)*big; m = place(r2, x, z, high(x, z), tilt(x, z), 1, .08, .75)
                if lod < 2: H.faces(bar(long, *((.16, .045, 'wood') if i % 3 else (.12, .12, 'steel'))), m)
            for i, (x, z) in enumerate(R.choices(area, weight, k=nb)):
                r2 = random.Random(seed*43+i); k = r2.uniform(.9, 1.6); m = place(r2, x, z, high(x, z), tilt(x, z), k, .015, .45)
                if lod == 0 or lod == 1 and i % 3 == 0: H.faces(brick(r2), m)
            out.append(H.meshes())
        write(rid, out, ['dl_rubble']+(['dl_slabs'] if any(k[0] == 'slabs' for k in skins) else []), [base])

    TALL = [(0, 0, 6.6, 1.8, 1.1), (-.1, 0, 6.0, 1.3, 2.1), (.3, 0, 2.6, .8, 2.77)]
    B = lambda x, z, turn, sx=1, sz=1, gain=1.: ('bricks', x, z, turn, sx, sz, gain)
    heap('rubble_mound_a', TALL, 11, count=(210, 26, 9, 4), skins=(B(-2.7, .25, .2, 1, 1.15), B(-1.1, -.55, 3.3), B(1.0, .35, .1, 1, 1.15), B(2.8, -.2, 1.4, 1, 1.05)))
    heap('rubble_mound_b', TALL, 23, count=(230, 26, 7, 5), skins=(('slabs', 0, 0, .05, 1.06, .94, 1.15), B(-2.4, .9, .4, .8, .7), B(2.2, -.9, 3.0, .8, .7)))
    heap('rubble_low_a', [(0, 0, 2.5, 1.15, 1.2)], 31, count=(110, 14, 3, 2), skins=(B(-.5, .2, .1, 1.05, 1), B(.9, -.2, 2.9, .9, .95)), big=.8); heap('rubble_low_b', [(0, 0, 2.5, 1.15, 1.2)], 47, count=(120, 14, 3, 2), skins=(('slabs', 0, 0, 3.2, .6, .74, .9),), big=.8)
    LOW = [(0, 0, 2.5, 1.15, 1.2), (-.2, 0, 1.3, .75, 2.2)]; heap('rubble_tall_a', LOW, 53, count=(120, 14, 5, 3), skins=(B(-.6, .1, 3.0, 1, 1.05), B(.8, 0, .2, 1, 1)), big=.8); heap('rubble_tall_b', LOW, 67, count=(130, 14, 4, 3), skins=(('slabs', 0, 0, .1, .6, .74, .95),), big=.8)
    # Restos no chão: um punhado solto e a faixa ao pé de uma parede.
    for k, s_ in (('a', 71), ('b', 83), ('c', 97)): heap(f'rubble_bits_{k}', [(0, 0, .5, .5, .06)], s_, reach=.75, count=(44, 9, 1, 0), big=.42, round_=2)
    for k, s_ in (('a', 101), ('b', 113)): heap(f'rubble_foot_{k}', [(0, 0, 3.0, .3, .42)], s_, slope=1.0, reach=.6, count=(80, 13, 3, 1), skins=(B(0, 0, .05 if k == 'a' else 3.2, 1.1, .55, .7),), big=.55)

    def crater(rid, seed):
        """Boca de raio 1: borda de asfalto levantado e terra revirada, com o fundo escuro no nível do piso."""
        out = []
        for lod in range(3):
            H = Heap(lod); n = (26, 16, 10)[lod]; R = random.Random(seed); prof = [(.0, .012), (.38, .014), (.62, .05), (.8, .16), (.95, .15), (1.15, .06), (1.45, .004)]; P = []
            for r, h in prof: P.append([(math.cos(a)*r*(1+noise.noise(Vector((math.cos(a)*2, math.sin(a)*2, seed)))*.16), math.sin(a)*r*(1+noise.noise(Vector((math.cos(a)*2, math.sin(a)*2, seed)))*.16), h*(1+noise.noise(Vector((math.cos(a)*3, math.sin(a)*3, seed+r)))*.7)) for a in [2*math.pi*i/n for i in range(n)]])
            fs = [[(p, (p[0]*.8, p[1]*.8)) for p in (P[j][i], P[j+1][i], P[j+1][(i+1) % n], P[j][(i+1) % n])] for j in range(len(P)-1) for i in range(n)]; H.faces(fs, Matrix(), 'soil#6e6256', True)
            for i in range(11):
                r2 = random.Random(seed*3+i); a = 2*math.pi*(i+r2.uniform(-.3, .3))/11; q = r2.uniform(.88, 1.02); x, y = math.cos(a)*q, math.sin(a)*q; out_ = Vector((-x*.42, -y*.42, 1)).normalized(); w = r2.uniform(.3, .5)
                H.faces(plate(r2, w, w*.75, .07, 'road', min(2, lod+1)), Matrix.Translation((x, y, .15)) @ Vector((0, 0, 1)).rotation_difference(out_).to_matrix().to_4x4() @ Matrix.Rotation(a, 4, 'Z'))
            for i in range(12): r2 = random.Random(seed*5+i); a, q = r2.uniform(0, 6.283), r2.uniform(.3, 1.6); (lod == 0 or lod == 1 and i % 2) and H.faces(chunks[1][i % 4], place(r2, math.cos(a)*q, math.sin(a)*q, .05, (0, 0, 1), r2.uniform(.08, .22), 0, .3))
            out.append(H.meshes())
        write(rid, out, ['dl_rubble'], ['soil#6e6256'])
    crater('rubble_crater', 5)


# Giro em pé, em graus, que põe a frente de cada modelo em +X.
TURN = {'car_a': 270, 'car_b': 90, 'car_c': 270, 'car_d': 90, 'truck': 90, 'bus': 90, 'ambulance': 270, 'shelter': 0}

if __name__ == '__main__':
    if 'tex' in sys.argv[1:2]: textures()
    else:
        import bpy
        bpy.ops.wm.read_factory_settings(use_empty=True); items = []; models(sys.argv[sys.argv.index('--')+1] if '--' in sys.argv else '')
        new = {i['id'] for i in items}; data = json.loads(MAN.read_text('utf8')); data['items'] = [i for i in data['items'] if i['id'] not in new]+items; MAN.write_text(json.dumps(data, indent=0), 'utf8')
