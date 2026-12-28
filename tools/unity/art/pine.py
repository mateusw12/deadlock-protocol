"""Pinheiros nevados a partir do abeto jovem CC0 do Poly Haven (fir_sapling_medium, 2,3 milhões de polígonos): as agulhas do
modelo viram raminhos e galhos assados (cor, recorte, normal e oclusão), com a neve pintada no próprio cartão. A árvore é
montada aqui: andares de galhos cobertos de raminhos, cada cartão com a face de cima nevada e a de baixo verde. O tamanho
dos cartões é ajustado por faixa de altura para esconder o mesmo que o pinheiro antigo, em todos os níveis.
Gera pine_snow e pine_thicket. Uso, nesta ordem:
  python -I tools/unity/art/pine.py fetch     (90 MB para tools/_cache/pines)
  python -I tools/unity/art/pine.py prep
  lock.sh heavy blender -b --factory-startup --python tools/unity/art/pine.py -- bake
  python -I tools/unity/art/pine.py build
  python -I tools/unity/art/pine.py cover <pasta com os .glb e texturas antigos>   (compara o que cada um esconde)"""
import json, math, sys
from pathlib import Path
import numpy as np

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
ART = ROOT/'deadlock/Assets/Deadlock/Art'
TEX, MODELS, MAN = ART/'Textures/Props', ART/'Models/Props', ART/'Manifest/props'
CACHE, SRC = ROOT/'tools/_cache/pines', 'fir_sapling_medium'
OUT = CACHE/'bake'
UP = np.array((0.0, 1.0, 0.0))
# Atlas de 2048: células (x, y, largura, altura). Raminhos e galhos em pares: com neve (face de cima) e verde (face de baixo).
SIDE = 2048
SPRIG = [(i*512, 0, 512, 384) for i in range(4)]
SPRIG_G = [(i*512, 384, 512, 384) for i in range(4)]
BOUGH = [(i*512, 768, 512, 384) for i in range(2)]
BOUGH_G = [(i*512, 768, 512, 384) for i in range(2, 4)]
IMP = {'a': [(0, 1152, 256, 512), (256, 1152, 256, 512)], 'c': [(512, 1152, 256, 512), (768, 1152, 256, 512)]}
MARGIN = 6
# Alvo de todos os níveis, por faixa de altura: o que o pinheiro antigo (commit 692331d) tapava no nível 0, com até 0,14 a
# mais no alto, para a copa não ficar rala. Antigo: pine_snow .46 .79 .67 .37; pine_thicket .80 .66 .29 .14.
TARGET = {'pine_snow': (((.1, 1.0), (1.0, 1.9), (1.9, 3.0), (3.0, 5.0)), (.50, .84, .78, .50)),
          'pine_thicket': (((0, 1.0), (1.0, 1.9), (1.9, 3.0), (3.0, 3.9)), (.84, .75, .43, .27))}
def norm(v): return v/np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)


def fetch():
    sys.path.insert(0, str(HERE))
    import ph
    ph.CACHE = CACHE; ph.model(SRC, '1k'); f = ph.files(SRC)
    for key in ('twigs_diff', 'twigs_alpha', 'twigs_nor_gl', 'branches_diff', 'branches_nor_gl', 'branches_arm'):
        e = f[key]['2k']; e = e.get('jpg') or e['png']; ph.get(e['url'], CACHE/'tex'/e['url'].rsplit('/', 1)[1])
    print('baixado', SRC)


# ---------------------------------------------------------------- preparo
def islands(pos, idx):
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    _, w = np.unique(np.round(pos, 5), axis=0, return_inverse=True); w = w.ravel(); f = w[idx]; n = w.max()+1
    _, lab = connected_components(coo_matrix((np.ones(len(f)*2), (np.r_[f[:, 0], f[:, 1]], np.r_[f[:, 1], f[:, 2]])), (n, n)), False)
    return np.unique(lab[f[:, 0]], return_inverse=True)[1]


def read():
    """Galhos inteiros das variantes a e c: madeira e ramos, com o eixo do tronco na origem."""
    sys.path.insert(0, str(HERE))
    from gltfio import Gltf, parts
    from scipy.spatial import cKDTree
    g = Gltf(CACHE/f'{SRC}@1k/{SRC}.gltf'); trees = {}
    for var, x0 in (('a', 0.0), ('c', 10.0)):
        P = {p.mat.rsplit('_', 1)[1]: p for p in parts(g, lambda n: f'_{var}_' in n) if not p.mat.endswith('dead')}
        wood, twig = P['branches'], P['twigs']
        for p in (wood, twig): p.pos = p.pos-np.array((x0, 0, 0), np.float32)
        wf = islands(wood.pos, wood.idx); tri = wood.pos[wood.idx]
        lo = np.full((wf.max()+1, 3), 1e9); hi = -lo; np.minimum.at(lo, wf, tri.min(1)); np.maximum.at(hi, wf, tri.max(1))
        trunk = int(np.argmax(hi[:, 1]-lo[:, 1]))
        tv = np.unique(wood.idx[wf == trunk]); ys = wood.pos[tv, 1]
        axis_y = np.linspace(0, ys.max(), 14); axis = []
        for y in axis_y:
            near = wood.pos[tv][np.abs(ys-y) < .35]; axis.append((near.mean(0)[[0, 2]], np.percentile(np.linalg.norm(near[:, [0, 2]]-near.mean(0)[[0, 2]], axis=1), 80)) if len(near) else (np.zeros(2), .02))
        ax = np.array([a[0] for a in axis]); radius = np.array([a[1] for a in axis])
        centre = lambda y: np.stack([np.interp(y, axis_y, ax[:, 0]), np.zeros_like(y), np.interp(y, axis_y, ax[:, 1])], -1)

        # Cada ramo vai para o galho de vértice mais próximo (o tronco não conta).
        verts, owner = [], []
        for k in range(wf.max()+1):
            if k == trunk: continue
            v = np.unique(wood.idx[wf == k]); verts.append(wood.pos[v]); owner += [k]*len(v)
        kd = cKDTree(np.concatenate(verts)); owner = np.array(owner)
        tf = islands(twig.pos, twig.idx); cnt = np.bincount(tf); tt = twig.pos[twig.idx].mean(1)
        tc = np.stack([np.bincount(tf, tt[:, i])/cnt for i in range(3)], 1)
        near = owner[kd.query(tc)[1]]
        top = float(twig.pos[:, 1].max())

        boughs = []
        for k in range(wf.max()+1):
            if k == trunk: continue
            faces = np.flatnonzero(np.isin(tf, np.flatnonzero((near == k) & (tc[:, 1] < top*.9))))
            if len(faces) < 60: continue
            w_idx = wood.idx[wf == k]; wp = wood.pos[np.unique(w_idx)]
            allp = np.concatenate([wp, twig.pos[twig.idx[faces]].reshape(-1, 3)])
            rad = np.linalg.norm((allp-centre(allp[:, 1]))[:, [0, 2]], axis=1)
            wr = np.linalg.norm((wp-centre(wp[:, 1]))[:, [0, 2]], axis=1)
            base = wp[np.argmin(wr)]; tip = allp[rad > np.percentile(rad, 98)].mean(0)
            d = norm(tip-base); s = norm(np.cross(UP, d)); n = np.cross(d, s)
            loc = (allp-base) @ np.stack([d, s, n], 1)
            d0, d1 = np.percentile(loc[:, 0], (.3, 99.7))
            if d1-d0 < .25: continue
            half = float(np.percentile(np.abs(loc[:, 1]), 99.3)); lo_n, hi_n = np.percentile(loc[:, 2], (1, 99))
            # Linha do meio do galho: a mediana da altura em cada trecho.
            curve = []
            for t in np.linspace(0, 1, 5):
                m = np.abs((loc[:, 0]-d0)/(d1-d0)-t) < .17; curve.append(float(np.median(loc[m, 2])) if m.any() else 0.0)
            boughs.append(dict(base=base, d=d, s=s, n=n, d0=float(d0), d1=float(d1), half=half, lo=float(lo_n), hi=float(hi_n), curve=curve, wood=w_idx, twig=twig.idx[faces], count=len(faces)))
        tips = np.flatnonzero(np.isin(tf, np.flatnonzero(tc[:, 1] >= top*.78)))
        everything = twig.pos
        trees[var] = dict(boughs=boughs, wood=wood, twig=twig, tips=twig.idx[tips], tipwood=wood.idx[(wf == trunk) & (tri[:, :, 1].min(1) > top*.7)], top=top, centre=centre, axis_y=axis_y, radius=radius,
                          reach=float(np.percentile(np.linalg.norm((everything-centre(everything[:, 1]))[:, [0, 2]], axis=1), 99.8)))
    return trees


def prep():
    trees = read(); T = trees['a']; B = T['boughs']; OUT.mkdir(parents=True, exist_ok=True); arrays, views = {}, []
    wood, twig = T['wood'], T['twig']
    order = sorted(range(len(B)), key=lambda i: -B[i]['count'])

    def add(name, w, h, basis, origin, scale, offset, wood_idx, twig_idx):
        for kind, p, idx in (('w', wood, wood_idx), ('t', twig, twig_idx)):
            i = idx.ravel(); q = (p.pos[i]-origin) @ basis*scale+offset
            arrays[f'{name}_{kind}p'] = q.astype(np.float32); arrays[f'{name}_{kind}u'] = p.uv[i].astype(np.float32)
        views.append(dict(name=name, w=w, h=h))

    # Raminho: a ponta de um galho, com o contorno irregular.
    for n, i in enumerate(order[:4]):
        b = B[i]; basis = np.stack([b['d'], b['s'], b['n']], 1); length = b['d1']-b['d0']; S = min(.8, .55*length); start = b['d1']-S
        picked = []
        for p, idx in ((wood, b['wood']), (twig, b['twig'])):
            c = (p.pos[idx].mean(1)-b['base']) @ basis; t = (c[:, 0]-start)/S
            mid = np.median(c[(t > 0) & (t < 1), 1]) if ((t > 0) & (t < 1)).any() else 0.0
            half = S*.37*(1-.75*np.clip(t, 0, 1)**3)*(.55+.45*np.clip(t*3, 0, 1))*(1+.22*np.sin(t*23+n)+.12*np.sin(t*51+2*n))
            picked.append((idx[(t > 0) & (np.abs(c[:, 1]-mid) < half)], mid))
        mid = picked[1][1]; k = (SPRIG[n][2]-2*MARGIN)/S
        add(f'sprig{n}', SPRIG[n][2], SPRIG[n][3], basis, b['base'], k, np.array((MARGIN-start*k, SPRIG[n][3]/2-mid*k, 0)), picked[0][0], picked[1][0])
    # Galho inteiro, para o nível de longe.
    for n, i in enumerate(order[4:6]):
        b = B[i]; length = b['d1']-b['d0']; w, h = BOUGH[n][2], BOUGH[n][3]; k = min((w-2*MARGIN)/length, (h-2*MARGIN)/(2*b['half']))
        add(f'bough{n}', w, h, np.stack([b['d'], b['s'], b['n']], 1), b['base'], k, np.array((MARGIN-b['d0']*k, h/2, 0)), b['wood'], b['twig'])
    np.savez(OUT/'bake.npz', **arrays); (OUT/'info.json').write_text(json.dumps(dict(views=views)))
    print('galhos', {v: len(t['boughs']) for v, t in trees.items()}, 'fotos', [v['name'] for v in views])


# ---------------------------------------------------------------- assar (Blender)
def bake():
    import bpy
    from mathutils import Matrix
    info = json.loads((OUT/'info.json').read_text()); A = np.load(OUT/'bake.npz')
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene
    s.render.engine = 'CYCLES'; s.cycles.use_denoising = False; s.cycles.transparent_max_bounces = 128; s.cycles.max_bounces = 2; s.render.film_transparent = True
    s.render.image_settings.file_format = 'PNG'; s.render.image_settings.color_mode = 'RGBA'; s.cycles.filter_width = 1.2; s.render.dither_intensity = 0
    s.world = bpy.data.worlds.new('w')
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); s.collection.objects.link(cam); s.camera = cam; cam.data.type = 'ORTHO'; cam.data.clip_end = 100000
    tex = CACHE/'tex'; mats = {}
    for kind, diff, alpha in (('t', 'twigs_diff', 'twigs_alpha'), ('w', 'branches_diff', None)):
        m = bpy.data.materials.new(kind); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; N.clear()
        def img(name, data=False):
            n = N.new('ShaderNodeTexImage'); n.image = bpy.data.images.load(str(tex/f'{SRC}_{name}_2k.jpg'))
            if data: n.image.colorspace_settings.name = 'Non-Color'
            return n.outputs[0]
        out = N.new('ShaderNodeOutputMaterial'); em = N.new('ShaderNodeEmission'); final = em.outputs[0]
        if alpha:
            mix = N.new('ShaderNodeMixShader'); tr = N.new('ShaderNodeBsdfTransparent'); L.new(img(alpha, True), mix.inputs[0]); L.new(tr.outputs[0], mix.inputs[1]); L.new(em.outputs[0], mix.inputs[2]); final = mix.outputs[0]
        L.new(final, out.inputs[0]); mats[kind] = (m, em.inputs[0], img(diff))

    def mesh(pos, uv, kind):
        n = len(pos); me = bpy.data.meshes.new(kind); me.vertices.add(n); me.vertices.foreach_set('co', pos.ravel()); me.loops.add(n); me.loops.foreach_set('vertex_index', np.arange(n, dtype=np.int32))
        me.polygons.add(n//3); me.polygons.foreach_set('loop_start', np.arange(0, n, 3, dtype=np.int32))
        u = uv.copy(); u[:, 1] = 1-u[:, 1]; me.uv_layers.new(name='UVMap').data.foreach_set('uv', u.ravel()); me.materials.append(mats[kind][0]); me.update(calc_edges=True)
        o = bpy.data.objects.new(kind, me); s.collection.objects.link(o); return o

    def wire(mode):
        for m, emit, colour in mats.values():
            N, L = m.node_tree.nodes, m.node_tree.links
            for l in list(emit.links): L.remove(l)
            if mode == 'color': L.new(colour, emit)
            elif mode == 'ao':
                ao = N.new('ShaderNodeAmbientOcclusion'); ao.inputs['Distance'].default_value = 40; ao.samples = 8; L.new(ao.outputs['Color'], emit)
            else:
                # Normal no espaço da foto (x direita, y cima, z para a câmera), virada para quem olha.
                geo = N.new('ShaderNodeNewGeometry'); sep = N.new('ShaderNodeSeparateXYZ'); L.new(geo.outputs['True Normal'], sep.inputs[0])
                sign = N.new('ShaderNodeMath'); sign.operation = 'SIGN'; L.new(sep.outputs[2], sign.inputs[0]); comb = N.new('ShaderNodeCombineXYZ')
                for i in range(3):
                    a = N.new('ShaderNodeMath'); a.operation = 'MULTIPLY'; L.new(sep.outputs[i], a.inputs[0]); L.new(sign.outputs[0], a.inputs[1])
                    b = N.new('ShaderNodeMath'); b.operation = 'MULTIPLY_ADD'; L.new(a.outputs[0], b.inputs[0]); b.inputs[1].default_value = .5; b.inputs[2].default_value = .5; L.new(b.outputs[0], comb.inputs[i])
                L.new(comb.outputs[0], emit)

    for v in info['views']:
        name, w, h = v['name'], v['w'], v['h']; got = [mesh(A[f'{name}_{k}p'], A[f'{name}_{k}u'], k) for k in 'wt']
        # As peças já vêm em pixels da célula: a câmera olha -Z para o centro dela.
        cam.matrix_world = Matrix.Translation((w/2, h/2, 5000)); cam.data.ortho_scale = max(w, h); s.render.resolution_x, s.render.resolution_y = w, h
        for mode, view in (('color', 'Standard'), ('normal', 'Raw'), ('ao', 'Raw')):
            wire(mode); s.cycles.samples = 24; s.view_settings.view_transform = view; s.render.filepath = str(OUT/f'{name}_{mode}.png'); bpy.ops.render.render(write_still=True)
        for o in got: bpy.data.objects.remove(o)
        print('assado', name)


# ---------------------------------------------------------------- atlas
def noise(h, w, cell, seed):
    from PIL import Image
    r = np.random.default_rng(seed)
    return np.asarray(Image.fromarray((r.random((h//cell+2, w//cell+2))*255).astype(np.uint8)).resize(((w//cell+2)*cell, (h//cell+2)*cell), Image.BICUBIC), np.float32)[:h, :w]/255


def outside(rgb, solid):
    """A cor de fora é a do ramo mais próximo: sem borda clara nem escura nos mipmaps."""
    from scipy.ndimage import distance_transform_edt
    near = distance_transform_edt(~solid, return_distances=False, return_indices=True)
    return rgb[near[0], near[1]]


def atlas():
    """Cor e neve pintadas. A tinta do material é branca: o verde já sai aqui, e a neve fica azulada (o sombreamento da
    folha soma verde-amarelo)."""
    from PIL import Image
    from scipy.ndimage import gaussian_filter, uniform_filter, maximum_filter
    col = np.zeros((SIDE, SIDE, 3), np.float32); alpha = np.zeros((SIDE, SIDE), np.float32); nor = np.zeros((SIDE, SIDE, 3), np.float32); nor[..., 2] = 1
    ao = np.ones((SIDE, SIDE), np.float32); rough = np.full((SIDE, SIDE), .85, np.float32)

    def load(name):
        c, n, o = (np.asarray(Image.open(OUT/f'{name}_{m}.png').convert('RGBA'), np.float32)/255 for m in ('color', 'normal', 'ao'))
        a = c[..., 3].copy(); a[:2] = a[-2:] = 0; a[:, :2] = a[:, -2:] = 0
        # Agulha fina some ao longe: engorda um pouco o recorte.
        a = np.clip(np.maximum(a, maximum_filter(a, 3)*.8)*1.15, 0, 1)
        solid = a > .45; shade = np.clip(o[..., 0], 0, 1)
        rgb = outside(np.clip(c[..., :3]*(.85+.25*shade)[..., None]*np.array((.60, .72, .82)), 0, 1), solid)
        v = outside(n[..., :3], solid)*2-1; v[..., 2] = np.maximum(v[..., 2], .25)
        v = np.stack([uniform_filter(v[..., i], 3) for i in range(3)], -1); v[..., :2] *= .55
        return rgb, a, norm(v), outside(.75+.25*shade, solid)

    def put(cell, rgb, a, n, shade, r=.85):
        x, y, w, h = cell; col[y:y+h, x:x+w] = rgb; alpha[y:y+h, x:x+w] = a; nor[y:y+h, x:x+w] = n; ao[y:y+h, x:x+w] = shade; rough[y:y+h, x:x+w] = r

    for i, (name, snowy, green) in enumerate([(f'sprig{i}', SPRIG[i], SPRIG_G[i]) for i in range(4)]+[(f'bough{i}', BOUGH[i], BOUGH_G[i]) for i in range(2)]):
        rgb, a, n, shade = load(name); h, w = a.shape
        # A base do raminho se desfaz em agulhas, sem corte reto.
        if i < 4: a = a*(np.arange(w)[None, :] > MARGIN+noise(h, w, 14, 81+i)*w*.14)
        solid = a > .45
        # Neve no próprio ramo: onde as agulhas são densas (os raminhos), em torrões de borda quebrada, metade do ramo.
        dense = gaussian_filter(solid.astype(np.float32), 7)
        v = dense*.9+noise(h, w, 20, 11+i)*.55+noise(h, w, 9, 21+i)*.42+noise(h, w, 4, 41+i)*.3
        m = np.clip((v-np.quantile(v[solid], .52))*9+.5, 0, 1)*np.clip(a*1.5-.15, 0, 1)
        high = gaussian_filter(m, 2.5)+noise(h, w, 7, 51+i)*.18
        gy, gx = np.gradient(high*4); sn = norm(np.dstack((-gx, gy, np.ones_like(gx))))
        thick = np.clip(gaussian_filter(m, 3)*1.2-.15+noise(h, w, 16, 61+i)*.3-.15, 0, 1)[..., None]
        grain = (.93+.14*noise(h, w, 3, 71+i))[..., None]
        white = np.clip((np.array((.60, .68, .80))*(1-thick)+np.array((.84, .88, .96))*thick)*grain, 0, 1); t = m[..., None]
        put(snowy, rgb*(1-t)+white*t, a, norm(n*(1-t)+sn*t), shade*(1-m)+m)
        # Por baixo, só uma geada rala: o galho visto do chão continua verde, mas de inverno.
        u = np.clip((v-np.quantile(v[solid], .84))*9+.5, 0, 1)*np.clip(a*1.5-.15, 0, 1)*.85; t = u[..., None]
        put(green, rgb*(1-t)+white*t, a, n, shade*(1-u)+u)
        print(name, 'neve em', round(float((m[solid] > .5).mean()), 2), 'do ramo')
    return dict(col=col, alpha=alpha, nor=nor, ao=ao, rough=rough)


# ---------------------------------------------------------------- malha
class Mesh:
    def __init__(s): s.p, s.n, s.u, s.t, s.i = [], [], [], [], []

    def add(s, pts, nors, cell, uvs, along, tris):
        """uvs em pixels da célula (y para cima); `along` é para onde cresce o u."""
        x, y, w, h = cell; b = len(s.p)
        for p, n, (px, py) in zip(pts, nors, uvs):
            n = norm(n); t = norm(along-n*(n @ along)); s.p.append(p); s.n.append(n); s.u.append(((x+px)/SIDE, (y+h-py)/SIDE)); s.t.append((*t, 1.0))
        s.i += [(b+a, b+c, b+d) for a, c, d in tris]

    def card(s, pts, nors, over, under, uvs, along, tris):
        """Duas faces no mesmo lugar, uma para cada lado: a de cima usa `over`, a de baixo `under`."""
        def up(t): a, b, c = (pts[k] for k in t); return float(np.cross(b-a, c-a)[1])
        top = [t if up(t) >= 0 else (t[0], t[2], t[1]) for t in tris]
        s.add(pts, nors, over, uvs, along, top); s.add(pts, nors, under, uvs, along, [(a, c, b) for a, b, c in top])

    def part(s, name):
        from gltfio import Part
        return Part(np.array(s.p, np.float32), np.array(s.n, np.float32), np.array(s.u, np.float32), np.array(s.i, np.uint32), name), np.array(s.t, np.float32)


def strip(stations, across):
    """Triângulos de uma tira com `stations` cortes de `across` pontos."""
    out = []
    for i in range(stations-1):
        for j in range(across-1):
            a = i*across+j; out += [(a, a+across, a+across+1), (a, a+across+1, a+1)]
    return out


def outward(p, centre, up):
    r = np.array((p[0]-centre[0], 0, p[2]-centre[2])); return norm(norm(r)*.8+UP*up)


def quad(M, base, axis, side, length, width, fold, over, under, centre):
    """Um cartão que nasce em `base` e cresce em `axis`; com `fold`, dobrado em V."""
    normal = norm(np.cross(axis, side)); normal = normal if normal[1] >= 0 else -normal
    w, h = over[2], over[3]; across = (-1, 0, 1) if fold else (-1, 1); pts, uvs, nors = [], [], []
    for t in (0, 1):
        for k in across:
            p = base+axis*(t*length)+side*(k*width/2)-normal*(fold*width*abs(k)*.5)
            pts.append(p); uvs.append((w*t, h/2+k*h/2)); nors.append(outward(p, centre, 1.3))
    M.card(pts, nors, over, under, uvs, axis, strip(2, len(across)))


def trunk(M, at, height, r0, sides, rings):
    pts, nors, uvs, tans = [], [], [], []
    for i in range(rings+1):
        t = i/rings; r = r0*(1-t)**.9+.012
        if i == 0: r = r0*1.25
        c = at+UP*(height*t)
        for j in range(sides+1):
            a = 2*math.pi*j/sides; n = np.array((math.cos(a), 0, math.sin(a))); pts.append(c+n*r); nors.append(n); uvs.append((j/sides*2, -height*t*.8)); tans.append((-n[2], 0, n[0], 1.0))
    b = len(M.p); M.p += pts; M.n += nors; M.u += uvs; M.t += tans
    for i in range(rings):
        for j in range(sides):
            a = b+i*(sides+1)+j; c = a+sides+1; M.i += [(a, c, c+1), (a, c+1, a+1)]


def stem(M, pts, r0):
    """Galho de madeira: três lados, afinando até a ponta."""
    b = len(M.p); d = norm(pts[-1]-pts[0]); s = norm(np.cross(UP, d)); n = np.cross(d, s)
    for i, p in enumerate(pts):
        r = r0*(1-i/len(pts))+.004
        for j in range(4):
            a = 2*math.pi*j/3; v = s*math.cos(a)+n*math.sin(a); M.p.append(p+v*r); M.n.append(v); M.u.append((j/3, i*.5)); M.t.append((*d, 1.0))
    for i in range(len(pts)-1):
        for j in range(3):
            a = b+i*4+j; M.i += [(a, a+1, a+5), (a, a+5, a+4)]


def stands(name):
    """(variante, x, z, altura, giro) de cada pinheiro da peça."""
    if name == 'pine_snow': return [('a', 0.0, 0.0, 7.0, 0.0)]
    # A mesma cortina de antes: cinco baixos em 7,6 m.
    return [('c', (k-2)*1.27, (0.0, .06, -.06, .05, 0.0)[k], (4.6, 3.6)[k % 2], k*1.9) for k in range(5)]


# Raio da copa por altura (fração da altura total): o cone do pinheiro antigo, um pouco mais justo.
CONE = {'pine_snow': ((0.0, .07, .21, .36, .5, .71, .86, 1.0), (1.7, 1.7, 1.45, 1.22, .76, .55, .34, .1)),
        'pine_thicket': ((0.0, .12, .3, .5, .7, .86, 1.0), (1.25, 1.2, .95, .62, .38, .22, .07))}


def design(name):
    """Os galhos de cada pinheiro, em andares com vão entre eles, e os raminhos de cada galho."""
    trees = []
    for n, (_, x, z, height, turn) in enumerate(stands(name)):
        rng = np.random.default_rng(300+n); at = np.array((x, 0.0, z)); branches = []
        thick = name == 'pine_thicket'
        y, level = (.36 if thick else .62), 0
        while y < height-.32:
            count = 7 if y < height*.55 else 6; reach = float(np.interp(y/height, *CONE[name]))*(height/4.6 if thick else 1.0)
            for k in range(count):
                a = turn+2*math.pi*k/count+level*.83+rng.uniform(-.3, .3); d = np.array((math.cos(a), 0, math.sin(a))); side = np.array((-d[2], 0, d[0]))
                R = reach*rng.uniform(.78, 1.04); y0 = y+rng.uniform(-.06, .06)
                line = lambda t, d=d, R=R, y0=y0: at+UP*max(.05, y0+R*(-.34*t+.24*t*t))+d*(R*t)
                sprigs = []
                many = max(3, int(round(R*(5.8 if thick else 17.5))))
                for j in range(many):
                    t = .12+.8*(j+rng.random()*.8)/many; flip = (-1, 1)[j % 2]
                    swing = flip*rng.uniform(.5, 1.05); axis = norm(d*math.cos(swing)+side*math.sin(swing)+UP*rng.uniform(-.3, .25))
                    roll = rng.uniform(-.85, .85); across = norm(np.cross(UP, axis)); across = across*math.cos(roll)+np.cross(axis, across)*math.sin(roll)
                    length = (.2+.36*min(R, 1.3))*(1-.35*t)*rng.uniform(.8, 1.15)
                    sprigs.append((line(t), axis, across, length, int(rng.integers(4))))
                roll = rng.uniform(-.5, .5); tip = norm(line(1.0)-line(.75)); across = norm(np.cross(UP, tip)); across = across*math.cos(roll)+np.cross(tip, across)*math.sin(roll)
                sprigs.append((line(.74), tip, across, R*.3+.12, int(rng.integers(4))))
                branches.append(dict(line=line, R=R, side=side, roll=float(rng.uniform(-.35, .35)), sprigs=sprigs, bough=int(rng.integers(2))))
            y += (.38 if not thick else .34)*(1-.25*y/height); level += 1
        # Ponteira: raminhos que encurtam até a ponta, para o topo afinar, e dois cruzados em pé no alto.
        top = []
        for j in range(16):
            f = j/15; a = j*2.4+turn; d = np.array((math.cos(a), 0, math.sin(a)))
            y0 = height-.85+.62*f; up = .25+.75*f; axis = norm(d*math.cos(up)+UP*math.sin(up))
            top.append((at+UP*y0, axis, norm(np.cross(UP, d)), .1+.3*(1-f), int(rng.integers(4))))
        for side in ((1.0, 0, 0), (0, 0, 1.0)):
            top.append((at+UP*(height-.34), UP.copy(), np.array(side), .34, 1))
        trees.append(dict(at=at, height=height, branches=branches, top=top))
    return trees


def band_of(name, y):
    bands = TARGET[name][0]
    return next((i for i, (_, hi) in enumerate(bands) if y < hi), len(bands)-1)


def build_level(name, level, trees, scale):
    """`scale`: tamanho dos cartões em cada faixa de altura."""
    leaf, wood = Mesh(), Mesh(); thick = name == 'pine_thicket'
    for tree in trees:
        at, height = tree['at'], tree['height']
        for j, b in enumerate(tree['branches']):
            k = scale[band_of(name, b['line'](.6)[1])]; centre = at+UP*(b['line'](0)[1]-.3)
            if level < 2 or thick:
                for i, (base, axis, across, length, v) in enumerate(b['sprigs']):
                    stride = (1, 4 if thick else 3, 13)[level]
                    if level and (i+j) % stride: continue
                    g = length*scale[band_of(name, base[1])]
                    quad(leaf, base-axis*(g-length)*.35, axis, across, g, g*.75, 0.0, SPRIG[v], SPRIG_G[v], centre)
            else:
                d = norm(b['line'](1.0)-b['line'](0.0)); across = norm(np.cross(UP, d)); roll = (1.0, -1.0)[j % 2]+b['roll'] if thick or b['line'](0)[1] > height*.6 else b['roll']
                across = across*math.cos(roll)+np.cross(d, across)*math.sin(roll)
                length = b['R']*1.05*(.5+.5*k)
                quad(leaf, b['line'](0.02), d, across, length, length*.75*k, 0.0 if thick else .3, BOUGH[b['bough']], BOUGH_G[b['bough']], centre)
            if level == 0 and not thick and b['line'](0)[1] > 1.3: stem(wood, [b['line'](t) for t in (0, .3, .55)], .008+.01*b['R'])
        step = (1, 2, 2)[level]
        for i, (base, axis, across, length, v) in enumerate(tree['top']):
            if i % step and i < len(tree['top'])-2: continue
            g = length*(1.0, 1.25, 1.35)[level]
            quad(leaf, base, axis, across, g, g*(.6 if i >= len(tree['top'])-2 else .75), 0.0, SPRIG[v], SPRIG_G[v], at+UP*base[1])
        trunk(wood, at, height*.95, .05 if thick else .12, (8, 6, 4)[level], (6, 3, 2)[level])
    return [wood.part('pine__bark'), leaf.part('pine__leaf')]


def covered(name, prims, textures):
    """Fração tapada em cada faixa de altura, na média das vistas."""
    bands = TARGET[name][0]; half, top = (1.8, 7.0) if name == 'pine_snow' else (3.2, 3.9)
    views = []
    for right in (np.array((1.0, 0, 0)), np.array((.7071, 0, .7071)), np.array((0, 0, 1.0))):
        if name == 'pine_thicket' and right[0] < .99: continue
        mid = half*.6 if name == 'pine_snow' else half
        a = raster(prims, textures, right, UP, (-mid, 0, mid, top), (int(mid*2*50), int(top*50)))[1]
        views.append([a[int((top-y1)*50):int((top-y0)*50)].mean() for y0, y1 in bands])
    return np.mean(views, 0)


def fit(name, level, trees, leaf):
    """Procura o tamanho dos cartões de cada faixa que tapa o mesmo que o pinheiro antigo."""
    goal = np.array(TARGET[name][1]); lo, hi = np.full(4, .15), np.full(4, 4.5)
    bark = dict(col=np.zeros((4, 4, 3)), alpha=np.ones((4, 4)))
    for _ in range(9):
        mid = (lo+hi)/2; got = covered(name, [p for p, _ in build_level(name, level, trees, mid)], [bark, leaf])
        lo, hi = np.where(got < goal, mid, lo), np.where(got < goal, hi, mid)
    print(f'{name} LOD{level} cartão x', mid.round(2), 'tapa', got.round(2), 'alvo', goal)
    return mid


# ---------------------------------------------------------------- desenho simples (imagem de longe e conferência)
def raster(prims, textures, right, up, box, size, shade=False):
    """Foto ortográfica: `box` = (u0, v0, u1, v1) em metros, `size` = (largura, altura). Devolve cor, recorte, normal e oclusão.
    Com `cull` na textura, a face de costas não aparece (como no jogo)."""
    W, H = size; u0, v0, u1, v1 = box; fwd = np.cross(up, right)
    depth = np.full((H, W), 1e9, np.float32); col = np.zeros((H, W, 3), np.float32); nor = np.zeros((H, W, 3), np.float32); ao = np.ones((H, W), np.float32)
    for p, tex in zip(prims, textures):
        c, a, o = tex['col'], tex['alpha'], tex.get('ao'); th, tw = a.shape
        sx = (p.pos @ right-u0)/(u1-u0)*W; sy = (v1-p.pos @ up)/(v1-v0)*H; sz = p.pos @ fwd
        tri = p.pos[p.idx]; skip = np.zeros(len(p.idx), bool)
        if tex.get('cull'): skip = np.cross(tri[:, 1]-tri[:, 0], tri[:, 2]-tri[:, 0]) @ fwd > 0
        skip |= (tri[:, :, 1].max(1) < v0) | (tri[:, :, 1].min(1) > v1)
        for t in p.idx[~skip]:
            x, y = sx[t], sy[t]; x0, x1 = max(int(x.min()), 0), min(int(x.max())+2, W); y0, y1 = max(int(y.min()), 0), min(int(y.max())+2, H)
            if x1 <= x0 or y1 <= y0: continue
            den = (y[1]-y[2])*(x[0]-x[2])+(x[2]-x[1])*(y[0]-y[2])
            if abs(den) < 1e-9: continue
            gx, gy = np.meshgrid(np.arange(x0, x1)+.5, np.arange(y0, y1)+.5)
            l0 = ((y[1]-y[2])*(gx-x[2])+(x[2]-x[1])*(gy-y[2]))/den; l1 = ((y[2]-y[0])*(gx-x[2])+(x[0]-x[2])*(gy-y[2]))/den; l2 = 1-l0-l1
            inside = (l0 >= -1e-4) & (l1 >= -1e-4) & (l2 >= -1e-4)
            if not inside.any(): continue
            yy, xx = np.nonzero(inside); l = np.stack([l0[inside], l1[inside], l2[inside]], 1)
            z = l @ sz[t]; uv = l @ p.uv[t]; tx = (uv[:, 0] % 1*tw).astype(int) % tw; ty = (uv[:, 1] % 1*th).astype(int) % th
            px, py = xx+x0, yy+y0; ok = (a[ty, tx] > .45) & (z < depth[py, px])
            px, py, tx, ty, l, z = px[ok], py[ok], tx[ok], ty[ok], l[ok], z[ok]
            depth[py, px] = z; col[py, px] = c[ty, tx]
            if shade:
                n = norm(l @ p.nor[t]); nor[py, px] = np.stack([n @ right, n @ up, np.abs(n @ fwd)], 1)
                if o is not None: ao[py, px] = o[ty, tx]
    return col, (depth < 1e8).astype(np.float32), nor, ao


def impostors(A, trees, scales):
    """Assa a imagem de longe a partir do próprio nível 0. Devolve o tamanho de cada plano."""
    from PIL import Image
    bark = np.asarray(Image.open(CACHE/f'tex/{SRC}_branches_diff_2k.jpg').convert('RGB').resize((512, 512), Image.BOX), np.float32)/255
    sizes = {}
    for var, name, one, radius in (('a', 'pine_snow', trees['pine_snow'][0], 1.84), ('c', 'pine_thicket', trees['pine_thicket'][0], 1.4)):
        shift = one['at'].copy()
        prims = [p for p, _ in build_level(name, 0, [one], scales[name])]
        for p in prims: p.pos = p.pos-shift.astype(np.float32)
        height = one['height']; box = (-radius, -.02, radius, height+.05); sizes[var] = (box, height)
        for i, right in enumerate((np.array((1.0, 0, 0)), np.array((0, 0, -1.0)))):
            x, y, w, h = IMP[var][i]
            c, a, _, o = raster(prims, [dict(col=bark, alpha=np.ones(bark.shape[:2])), dict(A, cull=True)], right, UP, box, (w*2, h*2), shade=True)
            a[:4] = a[-4:] = 0; a[:, :4] = a[:, -4:] = 0; solid = a > .5
            down = lambda m: np.asarray(Image.fromarray((np.clip(m, 0, 1)*255).astype(np.uint8)).resize((w, h), Image.BOX), np.float32)/255
            A['col'][y:y+h, x:x+w] = down(outside(c, solid))*.75; A['alpha'][y:y+h, x:x+w] = down(a); A['ao'][y:y+h, x:x+w] = down(outside(o, solid))
    return sizes


def flat(name, sizes, gain):
    """Dois planos cruzados por pinheiro. Mesma normal nos dois: sem emenda clara e escura."""
    M = Mesh()
    for var, x, z, height, turn in stands(name):
        (u0, v0, u1, v1), full = sizes[var]; k = height/full
        for i, right in enumerate((np.array((1.0, 0, 0)), np.array((0, 0, -1.0)))):
            cell = IMP[var][i]; w, h = cell[2], cell[3]; face = norm(np.cross(right, UP))
            for front in (face, -face):
                pts, uvs, nors = [], [], []
                for fy in (0, 1/3, 2/3, 1):
                    for fx in (0, .5, 1):
                        pts.append(np.array((x, 0, z))+right*((u0+(u1-u0)*fx)*k*gain)+UP*((v0+(v1-v0)*fy)*k)); uvs.append((w*fx, h*fy)); nors.append(UP)
                tris = strip(4, 3)
                a, b, c = (pts[q] for q in tris[0])
                if np.cross(b-a, c-a) @ front < 0: tris = [(p, r, q) for p, q, r in tris]
                M.add(pts, nors, cell, uvs, right, tris)
    return [M.part('pine__leaf')]


# ---------------------------------------------------------------- montar
def build():
    sys.path.insert(0, str(HERE))
    from PIL import Image
    from gltfio import Writer
    A = atlas(); trees = {n: design(n) for n in TARGET}; leaf = dict(col=A['col'], alpha=A['alpha'])
    scales = {n: [fit(n, level, trees[n], leaf) for level in range(3)] for n in TARGET}
    sizes = impostors(A, trees, {n: scales[n][0] for n in TARGET})
    # A imagem plana: a largura que tapa o mesmo que os outros níveis.
    gains = {}
    for name in TARGET:
        goal = np.array(TARGET[name][1]); got = {g: covered(name, [p for p, _ in flat(name, sizes, g)], [leaf]) for g in (.7, .8, .9, 1.0, 1.1, 1.2)}
        gains[name] = min(got, key=lambda g: np.abs(got[g]-goal).max()); print(name, 'LOD3 largura x', gains[name], 'tapa', got[gains[name]].round(2))
    u8 = lambda a: np.clip(a*255+.5, 0, 255).astype(np.uint8)
    Image.fromarray(np.dstack([u8(A['col']), u8(A['alpha'])]), 'RGBA').save(TEX/'pine_leaf_a_c.png', optimize=True)
    Image.fromarray(u8(A['nor']*.5+.5)).save(TEX/'pine_leaf_n.jpg', quality=93, subsampling=0)
    m = np.zeros((SIDE//2, SIDE//2, 4), np.uint8); half = lambda a: np.asarray(Image.fromarray(u8(a)).resize((SIDE//2, SIDE//2), Image.BOX))
    m[..., 1] = half(A['ao']); m[..., 3] = half((1-A['rough'])*.9)
    Image.fromarray(m, 'RGBA').save(TEX/'pine_leaf_m.png', optimize=True)
    src = CACHE/'tex'
    Image.open(src/f'{SRC}_branches_diff_2k.jpg').convert('RGB').resize((1024, 1024), Image.BOX).save(TEX/'pine_bark_c.jpg', quality=92)
    Image.open(src/f'{SRC}_branches_nor_gl_2k.jpg').convert('RGB').resize((1024, 1024), Image.BOX).save(TEX/'pine_bark_n.jpg', quality=93, subsampling=0)
    arm = np.asarray(Image.open(src/f'{SRC}_branches_arm_2k.jpg').convert('RGB').resize((512, 512), Image.BOX))
    m = np.zeros((512, 512, 4), np.uint8); m[..., 1] = arm[..., 0]; m[..., 3] = (255-arm[..., 1])//2
    Image.fromarray(m, 'RGBA').save(TEX/'pine_bark_m.png', optimize=True)

    white = dict(color=[1, 1, 1, 1], metal=0, bump=1)
    # Folha: cada cartão já tem as duas faces; pouca luz atravessando, senão a neve fica verde.
    mats = [dict(white, name='pine__bark', kind='opaque', wood=True, rough=1, cutoff=0, twoSided=False, leaf=False, c='pine_bark_c.jpg', n='pine_bark_n.jpg', m='pine_bark_m.png'),
            dict(white, name='pine__leaf', kind='clip', rough=.85, cutoff=.4, twoSided=False, leaf=True, trans=.25, c='pine_leaf_a_c.png', n='pine_leaf_n.jpg', m='pine_leaf_m.png')]
    for name in TARGET:
        w = Writer(); tris = []
        for level in range(4):
            prims = build_level(name, level, trees[name], scales[name][level]) if level < 3 else flat(name, sizes, gains[name])
            w.node(f'{name}_LOD{level}', w.mesh_t(f'{name}_LOD{level}', prims)); tris.append(int(sum(len(p.idx) for p, _ in prims)))
            if level == 0: every = np.concatenate([p.pos for p, _ in prims]); lo, hi = every.min(0), every.max(0)
        w.save(MODELS/f'{name}.glb')
        size = [round(float(x), 3) for x in hi-lo]
        e = dict(id=name, size=size, tris=tris, err=[0, 0, 0, 0], src='tools/unity/art/pine.py', tris0=tris[0], big=True, leaf=True, materials=mats, order=[m['name'] for m in mats])
        (MAN/f'{name}.json').write_text(json.dumps(e), 'utf8')
        print(name, 'tris', tris, 'caixa', lo.round(2), hi.round(2))


# ---------------------------------------------------------------- cobertura
def cover(old):
    """Fração tapada, de frente e de lado, em faixas de altura, por nível: antigo contra novo."""
    sys.path.insert(0, str(HERE))
    from PIL import Image
    from gltfio import Gltf, parts
    old = Path(old)
    def tex(path, bark=False):
        a = np.asarray(Image.open(path).convert('RGBA'), np.float32)/255
        return dict(col=a[..., :3], alpha=np.ones(a.shape[:2]) if bark else a[..., 3])
    sets = {'antes': (old, tex(old/'dl_pine_c.png')), 'depois': (MODELS, tex(TEX/'pine_leaf_a_c.png'))}
    for name in TARGET:
        for tag, (folder, leaf) in sets.items():
            g = Gltf(folder/f'{name}.glb'); levels = 3 if tag == 'antes' else 4
            for level in range(levels):
                prims = parts(g, lambda n: n.endswith(f'LOD{level}'))
                textures = [dict(col=np.zeros((4, 4, 3)), alpha=np.ones((4, 4))) if 'bark' in p.mat else leaf for p in prims]
                got = covered(name, prims, textures)
                print(f'{name:13s} {tag:6s} LOD{level}', ' '.join(f'{v:.2f}' for v in got))


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else sys.argv[1:]
    {'fetch': fetch, 'prep': prep, 'bake': bake, 'build': build, 'cover': lambda: cover(args[1])}[args[0]]()
