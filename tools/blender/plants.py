"""Árvores e canteiros a partir dos modelos do Poly Haven.
Árvore: renderiza ramos do próprio modelo em imagens com transparência e refaz a copa com elas.
Canteiro: agrupa várias mudas num tufo só.
Uso: blender -b --factory-startup --python tools/blender/plants.py -- <id>"""
import bpy, sys, json, math, random
import numpy as np
from pathlib import Path
from mathutils import Matrix, Vector

ROOT = Path(__file__).resolve().parents[2]
SRC, OUT, META, TMP = ROOT/'tools/_cache/models', ROOT/'public/assets/models/props', ROOT/'tools/_cache/props_meta', ROOT/'tools/_cache/plants'
TMP.mkdir(parents=True, exist_ok=True)
# id -> (modelo, grupos da copa, triângulos do tronco)
TREES = {'tree_a': ('tree_small_02', 130, 1500), 'tree_b': ('island_tree_02', 130, 1500)}
# id -> (modelo, [(peça, x, y, giro, escala)], triângulos)
BEDS = {
    'flowers_gazania': ('flower_gazania', [('_h', -.2, .06, 10, 1.25), ('_g', .16, -.1, 120, 1.3), ('_f', .02, .2, 220, 1.3), ('_e', .32, .16, 40, 1.3), ('_d', -.08, -.18, 300, 1.4), ('_c', -.36, -.16, 80, 1.4)], 2800),
    'flowers_yellow': ('flower_empodium', [('_a', -.16, .05, 0, 1.5), ('_b', .16, -.08, 90, 1.6), ('_c', .02, .18, 200, 1.6), ('_a', .28, .14, 140, 1.3), ('_b', -.3, -.14, 250, 1.4), ('_d', 0, -.2, 30, 1.6)], 2400),
    'flowers_violet': ('periwinkle_plant', [('_02', -.12, .04, 0, 1.1), ('_03', .16, -.06, 90, 1.2), ('_04', .04, .17, 200, 1.2), ('_05', -.26, -.12, 40, 1.3), ('_04', .28, .12, 140, 1.2)], 3000),
    'fern': ('fern_02', [('_b', 0, 0, 0, 1)], 2384),
    'shrub_low': ('shrub_03', [('_a', -.12, .05, 0, 1.5), ('_b', .15, -.05, 100, 1.5), ('_c', .02, .17, 210, 1.6), ('_d', -.05, -.17, 300, 1.6)], 1700),
    'grass_tuft': ('grass_medium_01', [('mid_a', -.1, .02, 0, 1.6), ('mid_b', .12, .05, 80, 1.7), ('tall_a', 0, -.1, 160, 1.5), ('tall_b', .05, .14, 250, 1.6), ('tall_c', -.14, -.1, 300, 1.5), ('small_a', .18, -.1, 30, 1.6)], 1700),
}
ID = sys.argv[sys.argv.index('--')+1]
C = bpy.context
bpy.ops.wm.read_factory_settings(use_empty=True)
src = (TREES.get(ID) or BEDS[ID])[0]
bpy.ops.import_scene.gltf(filepath=str(SRC/src/f'{src}.gltf'))
R = random.Random(ID)


def tris(o): return sum(len(p.vertices)-2 for p in o.data.polygons)
def link(name, me): o = bpy.data.objects.new(name, me); C.collection.objects.link(o); return o


def pick(o):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); C.view_layer.objects.active = o


def decimate(o, t):
    n = tris(o)
    if n <= t: return
    m = o.modifiers.new('d', 'DECIMATE'); m.ratio = t/n; m.use_collapse_triangulate = True; pick(o); bpy.ops.object.modifier_apply(modifier='d')


def arrays(me):
    co = np.empty(len(me.vertices)*3, np.float32); me.vertices.foreach_get('co', co)
    st, n = np.empty(len(me.polygons), np.int32), np.empty(len(me.polygons), np.int32); me.polygons.foreach_get('loop_start', st); me.polygons.foreach_get('loop_total', n)
    vi = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', vi); mi = np.empty(len(me.polygons), np.int32); me.polygons.foreach_get('material_index', mi)
    uv = np.empty(len(me.loops)*2, np.float32); me.uv_layers.active.data.foreach_get('uv', uv)
    return co.reshape(-1, 3), st, n, vi, mi, uv.reshape(-1, 2)


def subset(name, A, mask, mats):
    """Malha só com as faces da máscara."""
    co, st, n, vi, mi, uv = A
    f = np.flatnonzero(mask); L = np.concatenate([np.arange(s, s+k) for s, k in zip(st[f], n[f])]) if len(f) else np.zeros(0, int)
    u, inv = np.unique(vi[L], return_inverse=True); me = bpy.data.meshes.new(name)
    me.vertices.add(len(u)); me.vertices.foreach_set('co', co[u].ravel()); me.loops.add(len(L)); me.loops.foreach_set('vertex_index', inv.astype(np.int32))
    me.polygons.add(len(f)); me.polygons.foreach_set('loop_start', np.r_[0, np.cumsum(n[f])[:-1]].astype(np.int32)); me.polygons.foreach_set('material_index', mi[f])
    me.uv_layers.new(name='UVMap').data.foreach_set('uv', uv[L].ravel())
    for m in mats: me.materials.append(m)
    me.update(calc_edges=True); me.validate(); return link(name, me)


def islands(co, tri):
    """Componente de cada vértice (propagação do menor índice)."""
    lab = np.arange(len(co)); e = np.r_[tri[:, :2], tri[:, 1:]]
    while True:
        m = np.minimum(lab[e[:, 0]], lab[e[:, 1]]); new = lab.copy(); np.minimum.at(new, e[:, 0], m); np.minimum.at(new, e[:, 1], m); new = new[new]
        if (new == lab).all(): return lab
        lab = new


def tree(slug, K, trunk_t):
    o = next(q for q in bpy.data.objects if q.type == 'MESH'); pick(o); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    mats = list(o.data.materials); A = arrays(o.data); co, st, n, vi, mi, uv = A
    leafy = np.isin(mi, [i for i, m in enumerate(mats) if 'leaves' in m.name]); cen = co[vi[st]]
    P = cen[leafy]; rng = np.random.default_rng(4); S = P[rng.choice(len(P), min(16000, len(P)), replace=False)]
    c = S[rng.choice(len(S), K, replace=False)]
    for _ in range(14):
        near = np.argmin(((S[:, None]-c[None])**2).sum(2), 1); c = np.stack([S[near == k].mean(0) if (near == k).any() else c[k] for k in range(K)])
    rad = np.array([np.percentile(np.linalg.norm(S[near == k]-c[k], axis=1), 88) if (near == k).any() else .2 for k in range(K)]); cnt = np.bincount(near, minlength=K)
    # Quatro ramos típicos viram imagens.
    s = C.scene; s.render.engine = 'CYCLES'; s.cycles.samples = 24; s.cycles.use_denoising = False; s.render.film_transparent = True; s.render.resolution_x = s.render.resolution_y = 512
    s.view_settings.view_transform = 'Standard'; w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; bg = w.node_tree.nodes['Background']; bg.inputs[0].default_value = (1, 1, 1, 1); bg.inputs[1].default_value = 1.35
    s.render.image_settings.color_mode = 'RGBA'; s.cycles.transparent_max_bounces = 32
    cam = link('cam', bpy.data.cameras.new('cam')); cam.data.type = 'ORTHO'; s.camera = cam; o.hide_render = True
    size = float(np.median(rad))*2.35; mid = P.mean(0); atlas = np.zeros((1024, 1024, 4), np.float32)
    for i, k in enumerate(np.argsort(-cnt/rad**2)[[2, 7, 12, 18]]):
        d = np.linalg.norm(cen-c[k], axis=1); cl = subset('cl', A, (d < size*.47) & (leafy | (d < size*.44)), mats); out = c[k]-mid; out[2] *= .3; out = Vector(out).normalized()
        cam.data.ortho_scale = size; cam.location = Vector(c[k])+out*6; cam.rotation_mode = 'QUATERNION'; cam.rotation_quaternion = (-out).to_track_quat('-Z', 'Y')
        s.render.filepath = str(TMP/f'{ID}_{i}.png'); bpy.ops.render.render(write_still=True); bpy.data.objects.remove(cl)
        im = bpy.data.images.load(s.render.filepath); px = np.array(im.pixels[:], np.float32).reshape(512, 512, 4); atlas[(i//2)*512:(i//2)*512+512, (i % 2)*512:(i % 2)*512+512] = px
    a = atlas[..., 3]; solid = a > .35; col = np.where(solid[..., None], atlas[..., :3], 0); ok = solid.copy()
    for _ in range(40):   # a cor sangra para fora da silhueta: sem contorno escuro à distância
        acc = np.zeros_like(col); num = np.zeros(a.shape, np.float32)
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)): acc += np.roll(col*ok[..., None], (dx, dy), (0, 1)); num += np.roll(ok, (dx, dy), (0, 1))
        grow = ~ok & (num > 0); col[grow] = acc[grow]/num[grow][:, None]; ok |= grow
    col[~ok] = col[solid].mean(0)
    img = bpy.data.images.new('cards', 1024, 1024, alpha=True); img.pixels.foreach_set(np.dstack([col, np.clip((a-.12)*1.5, 0, 1)]).ravel()); img.filepath_raw = str(TMP/f'{ID}_cards.png'); img.file_format = 'PNG'; img.save(); img = bpy.data.images.load(img.filepath_raw)
    m = bpy.data.materials.new('cards'); m.use_nodes = True; bs = m.node_tree.nodes['Principled BSDF']; t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = img; bs.inputs['Roughness'].default_value = .75
    m.node_tree.links.new(t.outputs[0], bs.inputs['Base Color']); m.node_tree.links.new(t.outputs[1], bs.inputs['Alpha'])

    def crown(name, per, grow, step):
        V, N, UV, F = [], [], [], []; q = random.Random(7)
        for k in range(0, K, step):
            for j in range(per):
                h = max(size*.42, rad[k]*1.12)*grow*q.uniform(.9, 1.15); yaw = q.uniform(0, 6.28)+j*math.pi/per; tilt = q.uniform(-.55, .55) if j < 2 else 1.25
                M = Matrix.Rotation(yaw, 3, 'Z') @ Matrix.Rotation(tilt, 3, 'X'); x, z, y = M @ Vector((1, 0, 0)), M @ Vector((0, 0, 1)), M @ Vector((0, 1, 0)); at = Vector(c[k])+Vector((q.gauss(0, 1), q.gauss(0, 1), q.gauss(0, 1)))*rad[k]*.18
                cell = q.randrange(4); u0, v0 = (cell % 2)*.5, (cell//2)*.5; fl = q.random() < .5; b0 = len(V)
                for iv in (-1, 1):
                    for iu in (-1, 0, 1):
                        p = at+x*iu*h+z*iv*h+y*(h*.22 if iu == 0 else 0); V.append(p); nn = (p-Vector(mid)); nn.z = nn.z*.9+rad[k]*.8; N.append(nn.normalized()); UV.append((u0+.5*(.5+(-iu if fl else iu)*.49), v0+.5*(.5+iv*.49)))
                F += [(b0, b0+1, b0+4, b0+3), (b0+1, b0+2, b0+5, b0+4)]
        me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in V], [], F); l = me.uv_layers.new(name='UVMap')
        for lp in me.loops: l.data[lp.index].uv = UV[lp.vertex_index]
        me.materials.append(m); me.polygons.foreach_set('use_smooth', [True]*len(F)); me.normals_split_custom_set_from_vertices([tuple(v) for v in N]); return link(name, me)
    # Madeira: só os galhos grandes.
    woody = np.flatnonzero(~leafy); tri = np.stack([vi[st[woody]], vi[st[woody]+1], vi[st[woody]+2]], 1); lab = islands(co, tri)[tri[:, 0]]
    ids, inv = np.unique(lab, return_inverse=True); lo = np.full((len(ids), 3), 1e9); hi = -lo; pt = co[tri[:, 0]]; np.minimum.at(lo, inv, pt); np.maximum.at(hi, inv, pt); ext = np.linalg.norm(hi-lo, axis=1)
    keep = ext >= np.sort(ext)[-min(46, len(ext))]; mask = np.zeros(len(mi), bool); mask[woody[keep[inv]]] = True
    out = []
    for i, (tt, per, grow, step) in enumerate(((trunk_t, 2, 1.08, 1), (trunk_t//6, 2, 1.32, 2))):
        wd = subset(f'wood{i}', A, mask, mats); decimate(wd, tt); wd.data.polygons.foreach_set('use_smooth', [True]*len(wd.data.polygons)); cr = crown(f'crown{i}', per, grow, step)
        bpy.ops.object.select_all(action='DESELECT'); wd.select_set(True); cr.select_set(True); C.view_layer.objects.active = wd; bpy.ops.object.join(); out.append(wd)
    bpy.data.objects.remove(o); bpy.data.objects.remove(cam); return out


def bed(slug, parts, target):
    lib = {q.name: q for q in bpy.data.objects if q.type == 'MESH'}; got = []
    for key, x, y, ry, k in parts:
        a = next(q for nm, q in lib.items() if key in nm.replace(slug, '')); q = link('p', a.data.copy()); q.data.transform(Matrix.Diagonal((*a.matrix_world.to_scale(), 1))); q.data.transform(Matrix.Translation((x, y, 0)) @ Matrix.Rotation(math.radians(ry), 4, 'Z') @ Matrix.Scale(k, 4)); got.append(q)
    bpy.ops.object.select_all(action='DESELECT')
    for q in got: q.select_set(True)
    C.view_layer.objects.active = got[0]; bpy.ops.object.join(); a = got[0]; b = link('b', a.data.copy()); decimate(a, target); decimate(b, target//5)
    for q in lib.values(): bpy.data.objects.remove(q)
    return [a, b]


lods = tree(*TREES[ID]) if ID in TREES else bed(*BEDS[ID])
co = np.empty(len(lods[0].data.vertices)*3, np.float32); lods[0].data.vertices.foreach_get('co', co); co = co.reshape(-1, 3); lo, hi = co.min(0), co.max(0)
for i, q in enumerate(lods): q.name = f'lod{i}'; q.data.transform(Matrix.Translation((0, 0, -float(lo[2]))))
for im in bpy.data.images:
    px = 1024 if im.name.startswith(('cards', f'{ID}_cards')) else 512
    if im.size[0] > px: im.scale(px, px)
bpy.ops.export_scene.gltf(filepath=str(OUT/f'{ID}.glb'), export_format='GLB', export_image_format='WEBP', export_image_quality=82, export_apply=True, export_animations=False)
sz = hi-lo; (META/f'{ID}.json').write_text(json.dumps({'id': ID, 'size': [round(float(sz[0]), 3), round(float(sz[2]), 3), round(float(sz[1]), 3)], 'tris': [tris(q) for q in lods], 'pieces': [], 'mats': [m.name for m in lods[0].data.materials]}))
print('PLANT', ID, [round(float(v), 2) for v in sz], [tris(q) for q in lods], round((OUT/f'{ID}.glb').stat().st_size/1024), 'KB')
