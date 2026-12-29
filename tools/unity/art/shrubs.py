"""Arbustos a partir de mudas CC0 do Poly Haven (shrub_04 e shrub_01): cada folha do modelo vira uma folha própria, dobrada na
nervura e recortada justa (sem cartão), e cada galho um tubo fino. O arbusto é montado aqui, com várias mudas saindo do pé.
Tapa pouco mais que o arbusto antigo, para não esconder jogador, e o tamanho das folhas dos níveis de longe é ajustado para
todos os níveis taparem o mesmo.
Gera bush_a, bush_c (shrub_04) e shrub_low (shrub_01); para fase nevada, bush_snow e shrub_snow: a malha de bush_a e shrub_low
com folha seca e neve pousada, tudo na textura. Uso:
  python -I tools/unity/art/shrubs.py fetch          (73 MB para tools/_cache/shrubs)
  python -I tools/unity/art/shrubs.py build [ids...]
  python -I tools/unity/art/shrubs.py cover <pasta com os .glb e texturas antigos>   (compara o que cada um esconde)"""
import json, math, sys
from pathlib import Path
import numpy as np

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from pine import UP, islands, norm, outside, raster

ROOT = HERE.parents[2]
ART = ROOT/'deadlock/Assets/Deadlock/Art'
TEX, MODELS, MAN = ART/'Textures/Props', ART/'Models/Props', ART/'Manifest/props'
CACHE = ROOT/'tools/_cache/shrubs'
SIDE = 1024

# crown: quanto sobra, rente ao chão, da distância de cada caule até o centro.
# Muda: (planta do modelo, x e z do pé, altura onde ela brota, para onde pende, quanto pende, giro, escala); ângulos em graus.
KINDS = {
    'bush': dict(src='shrub_04', crown=.75, stem=.0021, sprout=-1, wood=lambda lo, hi: lo[0] > .7, drop=lambda lo, hi: False, bark=lambda x, y: x > .72, tint=(.74, .92, .60), trans=.55),
    'shrub_low': dict(src='shrub_01', crown=.4, stem=.0012, sprout=.05, wood=lambda lo, hi: lo[1] > .85, drop=lambda lo, hi: hi[1] < .16 and lo[0] > .8 or hi[1] < .22 and lo[0] > .2 and hi[0] < .42, bark=lambda x, y: y > .93, tint=(.66, .74, .56), trans=.6),
}
PROPS = {
    'bush_a': dict(kind='bush', size=(1.312, 1.689, 1.641), sink=.08, floor=.2, grow=1.14, plants=[
        (0, .03, .02, .20, 25, 52, 10, 4.0), (0, -.02, .04, .14, 100, 56, 200, 3.9), (1, -.04, .0, .26, 165, 44, 80, 2.9), (0, -.02, -.04, .14, 245, 58, 140, 4.0), (0, .02, -.03, .24, 305, 48, 300, 3.8),
        (0, .02, .0, .46, 60, 24, 45, 3.6), (2, -.01, .02, .52, 200, 16, 260, 2.5), (0, .0, -.01, .78, 330, 17, 170, 3.3), (0, .0, -.02, 1.02, 130, 7, 120, 3.4)]),
    'bush_c': dict(kind='bush', size=(1.767, 1.315, 2.285), sink=.08, floor=.16, grow=.94, plants=[
        (0, .03, .03, .16, 66, 62, 30, 4.4), (0, .04, -.02, .16, 5, 54, 160, 4.1), (1, -.02, -.05, .18, 278, 60, 260, 3.3), (0, -.05, .0, .18, 178, 54, 90, 4.1), (0, -.03, .04, .26, 118, 50, 210, 3.8),
        (0, .01, .02, .46, 85, 38, 120, 3.6), (0, -.01, -.02, .50, 265, 32, 300, 3.6), (0, .0, .0, .72, 20, 8, 70, 3.5)]),
    'shrub_low': dict(kind='shrub_low', size=(.459, .604, .479), sink=.04, floor=.52, grow=1.15, plants=[
        (10, -.03, .02, .02, 160, 13, 0, 1.45), (9, .03, .03, .06, 40, 18, 90, 1.45), (10, .01, -.04, .06, 280, 18, 200, 1.2), (8, -.04, -.03, .14, 215, 22, 300, 1.35), (9, .05, -.01, .04, 340, 22, 30, 1.35), (8, .0, .05, .11, 95, 22, 130, 1.4),
        (7, -.02, -.01, .30, 180, 8, 60, 1.6), (7, .02, .0, .24, 10, 14, 250, 1.6), (6, .0, .03, .20, 120, 30, 10, 1.6)]),
}

SNOW = {'bush_snow': 'bush_a', 'shrub_snow': 'shrub_low'}


def fetch():
    import ph
    ph.CACHE = CACHE
    for k in KINDS.values():
        s = k['src']; ph.model(s, '1k'); f = ph.files(s)
        for key, ext in (('Diffuse', 'jpg'), ('Alpha', 'png'), ('nor_gl', 'jpg'), ('arm', 'jpg')): e = f[key]['2k'][ext]; ph.get(e['url'], CACHE/'tex'/e['url'].rsplit('/', 1)[1])
        print('baixado', s)


# ---------------------------------------------------------------- ler as mudas
def leaf_shapes(mask, rects):
    """Contorno de cada desenho de folha, em UV: a folha dobrada (8 pontos, 8 triângulos) e o retângulo justo."""
    from scipy.ndimage import label
    H, W = mask.shape; out = {}
    for key, (lo, hi) in rects.items():
        x0, y0 = int(max(lo[0]*W-3, 0)), int(max(lo[1]*H-3, 0)); x1, y1 = int(min(hi[0]*W+4, W)), int(min(hi[1]*H+4, H))
        lab, n = label(mask[y0:y1, x0:x1] > .4)
        if not n: continue
        ys, xs = np.nonzero(lab == 1+int(np.argmax(np.bincount(lab.ravel())[1:]))); p = np.stack([xs+x0+.5, ys+y0+.5], 1); c = p.mean(0)
        a = np.linalg.eigh(np.cov((p-c).T))[1][:, 1]; a = a if a[1] < 0 else -a  # as folhas do atlas apontam para cima
        b = np.array((-a[1], a[0])); s, w = (p-c) @ a, (p-c) @ b; s0, s1 = s.min(), s.max(); L = s1-s0
        def span(t, d=.12): m = np.abs((s-s0)/L-t) < d; return w[m].min(), w[m].max(), np.median(w[m])
        def at(t, v): return c+a*(s0+L*t)+b*v
        best = None
        for t1, t2 in ((.22, .62), (.3, .68), (.38, .72), (.45, .78)):
            (l1, r1, m1), (l2, r2, m2) = span(t1), span(t2)
            for grow in np.arange(1.0, 1.9, .05):
                poly = [at(-.06, m1*.4), at(t1, m1+(l1-m1)*grow), at(t2, m2+(l2-m2)*grow), at(1.05+.12*(grow-1), m2*.4), at(t2, m2+(r2-m2)*grow), at(t1, m1+(r1-m1)*grow)]
                q = np.array(poly); e = np.roll(q, -1, 0)-q; side = np.stack([e[i, 0]*(p[:, 1]-q[i, 1])-e[i, 1]*(p[:, 0]-q[i, 0]) for i in range(6)]); side = side*np.sign(np.median(side))
                if (side.min(0) >= 0).mean() > .985: break
            area = .5*abs(np.sum(q[:, 0]*np.roll(q[:, 1], -1)-np.roll(q[:, 0], -1)*q[:, 1]))
            if best is None or area < best[0]: best = (area, q, at(t1, m1), at(t2, m2))
        _, q, k1, k2 = best; scale = np.array((W, H))
        fold = np.array([q[0], q[1], k1, q[5], q[2], k2, q[4], q[3]])/scale
        flat = np.array([at(0, w.min()), at(0, w.max()), at(1, w.max()), at(1, w.min())])/scale
        out[key] = dict(fold=fold, flat=flat)
    return out

FOLD = [(0, 1, 2), (0, 2, 3), (1, 4, 5), (1, 5, 2), (2, 5, 6), (2, 6, 3), (4, 7, 5), (5, 7, 6)]
FLAT = [(0, 1, 2), (0, 2, 3)]


def cut(kind, p):
    """Recorte do atlas, só onde o modelo tem malha: o original deixa cunhas marrons coladas nas folhas."""
    from PIL import Image, ImageDraw, ImageFilter
    a = Image.open(CACHE/f'tex/{KINDS[kind]["src"]}_alpha_2k.png').convert('L'); used = Image.new('L', a.size, 0); d = ImageDraw.Draw(used)
    for t in np.unique(np.round(p.uv[p.idx]*a.size[0], 1).reshape(-1, 6), axis=0): d.polygon([tuple(q) for q in t.reshape(3, 2)], fill=255)
    return np.minimum(np.asarray(a, np.float32), np.asarray(used.filter(ImageFilter.MaxFilter(3)), np.float32))/255


def read(kind):
    """As plantas do modelo, cada uma com o pé na origem: folhas (função do UV para o espaço) e galhos (linha do meio)."""
    from gltfio import Gltf, parts
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    from scipy.spatial import cKDTree
    K = KINDS[kind]; s = K['src']; p = parts(Gltf(CACHE/f'{s}@1k/{s}.gltf'))[0]; lab = islands(p.pos, p.idx); n = lab.max()+1
    mask = cut(kind, p)
    verts = [np.unique(p.idx[lab == i]) for i in range(n)]
    # Peças que se encostam são da mesma planta.
    tree = cKDTree(p.pos[np.concatenate(verts)]); who = np.repeat(np.arange(n), [len(v) for v in verts]); pairs = tree.query_pairs(.0035, output_type='ndarray')
    plant = connected_components(coo_matrix((np.ones(len(pairs)), (who[pairs[:, 0]], who[pairs[:, 1]])), (n, n)), False)[1]
    size = np.bincount(plant); keep = [g for g in np.flatnonzero(size > 6)]; keep.sort(key=lambda g: np.mean([p.pos[verts[i], 0].mean() for i in np.flatnonzero(plant == g)]))
    boxes = [(p.uv[v].min(0), p.uv[v].max(0)) for v in verts]; key = [tuple(np.round(np.r_[lo, hi], 2)) for lo, hi in boxes]
    rects = {key[i]: boxes[i] for i in range(n) if not K['wood'](*boxes[i]) and not K['drop'](*boxes[i])}; shapes = leaf_shapes(mask, rects); plants = []
    for g in keep:
        ids = np.flatnonzero(plant == g); every = np.concatenate([p.pos[verts[i]] for i in ids]); low = every[every[:, 1] < every[:, 1].min()+.012]; foot = np.array((low[:, 0].mean(), 0, low[:, 2].mean()))
        leaves, wood = [], []
        for i in ids:
            pos, uv = p.pos[verts[i]].astype(float)-foot, p.uv[verts[i]].astype(float)
            if K['wood'](*boxes[i]):
                axis = norm(pos[np.argmax(((pos-pos.mean(0))**2).sum(1))]-pos.mean(0)); along = pos @ axis
                k = int(np.argmax([abs(np.corrcoef(along, uv[:, j])[0, 1]) if np.ptp(uv[:, j]) > .01 else 0 for j in (0, 1)])); o = uv[:, k]; cuts = np.linspace(o.min(), o.max(), 9); ring = []
                for a, b in zip(cuts[:-1], cuts[1:]):
                    m = (o >= a-1e-6) & (o <= b+1e-6)
                    if m.sum() > 2: c = np.median(pos[m], 0); ring.append((c, uv[m].mean(0), pos[m]))
                if len(ring) < 2: continue
                c = np.array([r[0] for r in ring]); d = norm(np.gradient(c, axis=0)); radius = [float(np.percentile(np.linalg.norm((q-c[j])-np.outer((q-c[j]) @ d[j], d[j]), axis=1), 25)) for j, (_, _, q) in enumerate(ring)]
                c = np.concatenate([[c[0]*1.5-c[1]*.5], c, [c[-1]*1.5-c[-2]*.5]]); u = np.array([r[1] for r in ring]); u = np.concatenate([u[:1], u, u[-1:]]); radius = np.minimum(np.array([radius[0], *radius, radius[-1]]), .0024)
                wood.append(dict(c=c, u=u, r=radius, length=float(np.linalg.norm(np.diff(c, axis=0), axis=1).sum())))
            elif key[i] in shapes:
                # Quadrática do UV para o espaço: guarda a curva da folha sem guardar os triângulos.
                q = lambda t: np.stack([np.ones(len(t)), t[:, 0], t[:, 1], t[:, 0]**2, t[:, 0]*t[:, 1], t[:, 1]**2], 1)
                mid, span = uv.mean(0), np.maximum(np.ptp(uv, axis=0), 1e-3); fit = np.linalg.lstsq(q((uv-mid)/span), pos, rcond=1e-3)[0]
                S = shapes[key[i]]; fold = q((S['fold']-mid)/span) @ fit; flat = q((S['flat']-mid)/span) @ fit
                leaves.append(dict(fold=fold, foldu=S['fold'], flat=flat, flatu=S['flat'], c=fold.mean(0)))
        wood.sort(key=lambda w: -w['length'])
        # Cada galho começa onde nasce (o tronco no pé, os outros no tronco) e afina até a ponta.
        for i, w in enumerate(wood):
            near = w['c'][[0, -1], 1] if i == 0 else [np.linalg.norm(wood[0]['c']-w['c'][e], axis=1).min() for e in (0, -1)]
            if near[1] < near[0]: w.update(c=w['c'][::-1], u=w['u'][::-1], r=w['r'][::-1])
            w['r'] = np.linspace(K['stem'] if i == 0 else min(max(w['r'][0], .0007), .0014), .0004, len(w['c']))
        # O pé da muda é o do tronco: é nele que o galho comprido emenda.
        off = wood[0]['c'][0]*(1, 0, 1)
        for w in wood: w['c'] = w['c']-off
        for f in leaves:
            for n in ('fold', 'flat', 'c'): f[n] = f[n]-off
        plants.append(dict(leaves=leaves, wood=wood, high=float(every[:, 1].max())))
    print(s, 'plantas', [(len(P['leaves']), len(P['wood']), round(P['high'], 2)) for P in plants], 'desenhos de folha', len(shapes)); return plants, mask


# ---------------------------------------------------------------- montar
def turn(axis, deg):
    a = math.radians(deg); x, y, z = axis; c, s = math.cos(a), math.sin(a)
    return np.array([[c+x*x*(1-c), x*y*(1-c)-z*s, x*z*(1-c)+y*s], [y*x*(1-c)+z*s, c+y*y*(1-c), y*z*(1-c)-x*s], [z*x*(1-c)-y*s, z*y*(1-c)+x*s, c+z*z*(1-c)]])


def assemble(pid, plants):
    """Folhas e galhos do arbusto, já no tamanho declarado do objeto."""
    P = PROPS[pid]; K = KINDS[P['kind']]; leaves, wood = [], []
    for k, x, z, y, to, lean, spin, scale in P['plants']:
        M = plants[k]; d = np.array((math.cos(math.radians(to)), 0, math.sin(math.radians(to)))); R = turn(norm(np.cross(UP, d)), lean) @ turn(UP, spin); base = np.array((x, 0.0, z))
        if y:
            # Brota no alto: um galho comprido sobe do pé até ela.
            t = np.linspace(0, 1, 6); up = R @ UP; tip = base+UP*y+d*(y*math.tan(math.radians(lean))*.75); mid = base+UP*y*.55+d*.02
            line = ((1-t)**2)[:, None]*(base-UP*P['sink'])+(2*t*(1-t))[:, None]*mid+(t*t)[:, None]*tip; trunk = M['wood'][0]; r = trunk['r'][0]*scale
            wood.append(dict(c=line, u=np.stack([np.interp(t, np.linspace(0, 1, len(trunk['u'])), trunk['u'][:, j]) for j in range(2)], 1), r=np.linspace(r*1.3, r, 6), length=9.0)); base = tip
        put = lambda q: (np.asarray(q)*scale) @ R.T+base
        for f in M['leaves']: leaves.append(dict(f, fold=put(f['fold']), flat=put(f['flat']), c=put(f['c'][None])[0]))
        for i, w in enumerate(M['wood']):
            c = put(w['c'])
            # Broto que nasce do chão, ao lado do tronco: desce até o chão, senão ficaria no ar.
            if i and w['c'][0, 1] < K['sprout']: c[0] = (c[1][0], -P['sink'], c[1][2])
            wood.append(dict(c=c, u=w['u'], r=w['r']*scale, length=w['length']*scale+(5 if i == 0 else 0)))
    # Cabe exato no tamanho declarado, com o pé enterrado.
    e = np.concatenate([f['fold'] for f in leaves]+[w['c'] for w in wood]); lo, hi = e.min(0), e.max(0); size = np.array(P['size']); k = size/(hi-lo); sink = P['sink']
    k[1] = (size[1]-sink)/hi[1]; k0 = k.copy(); off = -(lo+hi)/2; off[1] = 0
    fit = lambda q: (q+off)*k
    for f in leaves:
        for n in ('fold', 'flat'): f[n] = fit(f[n]); root = f[n][0] if n == 'fold' else (f[n][0]+f[n][1])/2; f[n] = root+(f[n]-root)*P['grow']
        f['c'] = f['fold'].mean(0)
    for w in wood: w['c'] = fit(w['c'])
    # Folha que ficaria dentro do chão sai; rente a ele ficam poucas: o antigo quase nada tapava ali, e o pé de um arbusto é de galho.
    leaves = [f for f in leaves if f['fold'][:, 1].min() > -sink*.5 and f['c'][1] > size[1]*.05]; rng = np.random.default_rng(3); leaves = [f for f, r in zip(leaves, rng.random(len(leaves))) if r < .25+.75*(f['c'][1]/size[1]/P['floor'])**2]; wood.sort(key=lambda w: -w['length'])
    # Todo caule nasce junto, no centro da base: solto, um deles saía do canteiro e descia pela mureta. A folha acompanha o galho sem deformar.
    crown = K['crown']; draw = lambda y: crown+(1-crown)*np.clip(np.asarray(y)/size[1]/.22, 0, 1)**.8
    for w in wood: w['c'] = w['c']*np.stack([draw(w['c'][:, 1]), np.ones(len(w['c'])), draw(w['c'][:, 1])], 1)
    for f in leaves:
        root = f['fold'][0]*(1, 0, 1); move = root*(draw(f['fold'][0][1])-1)
        for n in ('fold', 'flat', 'c'): f[n] = f[n]+move
    # As folhas cresceram e os pés andaram: acerta a medida de novo.
    e = np.concatenate([f['fold'] for f in leaves]+[w['c'] for w in wood]); lo, hi = e.min(0), e.max(0); k = size/(hi-lo); k[1] = (size[1]-sink)/hi[1]; off = -(lo+hi)/2; off[1] = 0
    for f in leaves:
        for n in ('fold', 'flat', 'c'): f[n] = fit(f[n])
    for w in wood: w['c'] = fit(w['c'])
    foot = np.array([np.hypot(*w['c'][0][[0, 2]]) for w in wood if w['c'][0, 1] < 0]); print(pid, 'folhas', len(leaves), 'galhos', len(wood), 'ajuste', k0.round(2), k.round(2), 'pés até', foot.max().round(3), 'm do centro'); return leaves, wood


class Mesh:
    def __init__(s): s.p, s.n, s.u, s.t, s.i = [], [], [], [], []

    def add(s, pts, nors, uvs, tris, tans=None):
        """A tangente sai do UV: aponta para onde cresce o u, e o sinal diz para que lado fica o alto da imagem. Peça que dá a volta traz a sua (tangente e bitangente por ponto)."""
        b = len(s.p); pts, uvs = np.asarray(pts), np.asarray(uvs); T = np.zeros(3); B = np.zeros(3)
        for i, j, k in tris:
            (a, c), (d, e) = uvs[j]-uvs[i], uvs[k]-uvs[i]; det = a*e-c*d
            if abs(det) > 1e-12: p, q = pts[j]-pts[i], pts[k]-pts[i]; T += (p*e-q*c)*np.sign(det); B += (q*a-p*d)*np.sign(det)
        for v, (q, n, u) in enumerate(zip(pts, nors, uvs)):
            if tans: T, B = tans[v]
            n = norm(n); t = norm(T-n*(n @ T)); s.p.append(q); s.n.append(n); s.u.append((u[0], u[1])); s.t.append((*t, 1.0 if np.cross(n, t) @ -B > 0 else -1.0))
        s.i += [(b+a, b+c, b+d) for a, c, d in tris]

    def part(s, name):
        from gltfio import Part
        return Part(np.array(s.p, np.float32), np.array(s.n, np.float32), np.array(s.u, np.float32), np.array(s.i, np.uint32), name), np.array(s.t, np.float32)


def tube(M, w, sides, cuts):
    """Galho: tubo de `sides` lados, de uma faixa fina da casca."""
    t = np.linspace(0, 1, len(w['c'])); s = np.linspace(0, 1, cuts); c = np.stack([np.interp(s, t, w['c'][:, j]) for j in range(3)], 1); r = np.interp(s, t, w['r']); u = np.stack([np.interp(s, t, w['u'][:, j]) for j in range(2)], 1)
    d = norm(np.gradient(c, axis=0)); a = norm(np.cross(d[0], (1.0, .1, .2))); pts, nors, uvs, tans = [], [], [], []; across = np.array((0, 1.0)) if abs(u[-1, 0]-u[0, 0]) > abs(u[-1, 1]-u[0, 1]) else np.array((1.0, 0))
    for i in range(cuts):
        x = norm(a-d[i]*(a @ d[i])); y = np.cross(d[i], x)
        for j in range(sides+1): f = 2*math.pi*j/sides; n = x*math.cos(f)+y*math.sin(f); ring = y*math.cos(f)-x*math.sin(f); rise = d[i]*(np.sign((u[-1]-u[0])[int(across[0])]) or 1); tans.append((ring, rise) if across[0] else (rise, ring)); pts.append(c[i]+n*r[i]*1.12); nors.append(n); uvs.append(u[i]+across*(.012*(j/sides-.5)))
    tris = []
    for i in range(cuts-1):
        for j in range(sides): q = i*(sides+1)+j; tris += [(q, q+1, q+sides+2), (q, q+sides+2, q+sides+1)]
    # Uma tangente só para o tubo inteiro se anula na volta e deixava preto o lado do caule virado para ela.
    M.add(pts, nors, uvs, tris, tans)


# Por nível: triângulos por folha, fração das folhas, galhos (quantos, lados, cortes).
LEVELS = {'bush': [dict(fold=True, keep=1.0, wood=[(1, 4, 5), (999, 3, 3)]), dict(fold=False, keep=1.0, wood=[(1, 3, 4), (14, 3, 2)]), dict(fold=False, keep=.5, wood=[(1, 3, 3)])],
          'shrub_low': [dict(fold=True, keep=1.0, wood=[(1, 4, 6), (999, 3, 4)]), dict(fold=True, keep=1.0, wood=[(1, 3, 4), (999, 3, 3)]), dict(fold=False, keep=1.0, wood=[(1, 3, 3), (999, 3, 2)])]}


def build_level(pid, level, leaves, wood, grow, name=None):
    L = LEVELS[PROPS[pid]['kind']][level]; M = Mesh(); size = np.array(PROPS[pid]['size']); centre = UP*size[1]*.28; order = np.random.default_rng(5).permutation(len(leaves)); chosen = set(order[:int(len(leaves)*L['keep'])].tolist())
    long = [w for w in wood if w['length'] > 5]; rest = [w for w in wood if w['length'] <= 5]
    for w in long: tube(M, w, *L['wood'][0][1:])
    i = 0
    for count, sides, cuts in L['wood'][1:]:
        for w in rest[i:i+count]: tube(M, w, sides, cuts)
        i += count
    for i, f in enumerate(leaves):
        if i not in chosen: continue
        shape, tris = ('fold', FOLD) if L['fold'] else ('flat', FLAT); q, u = f[shape], f[shape+'u']; root = q[0] if L['fold'] else (q[0]+q[1])/2; q = root+(q-root)*grow; face = np.zeros_like(q)
        for a, b, c in tris:
            n = np.cross(q[b]-q[a], q[c]-q[a])
            for v in (a, b, c): face[v] += n
        out = norm((f['c']-centre)/size+UP*.35); face = norm(face); face = face*np.sign(face @ out)[:, None]
        # Metade a folha, metade a copa: cada folha pega a luz do seu jeito e o arbusto inteiro ainda tem volume.
        nors = norm(face*.55+out*.75); M.add(q, nors, u, tris)
    return M.part(f'{name or PROPS[pid]["kind"]}__leaf')


# ---------------------------------------------------------------- cobertura
VIEWS = [np.array((1.0, 0, 0)), np.array((.7071, 0, .7071)), np.array((0, 0, 1.0)), np.array((-.7071, 0, .7071))]
BANDS = 4


def covered(prims, textures, size):
    """Fração tapada em quatro faixas de altura da caixa do objeto, na média das vistas."""
    half, top = max(size[0], size[2])/2, size[1]; k = 280/top; out = []
    for right in VIEWS:
        a = raster(prims, textures, right, UP, (-half, 0, half, top), (int(half*2*k), 280))[1]; h = 280//BANDS; out.append([a[280-(b+1)*h:280-b*h].mean() for b in range(BANDS)])
    return np.mean(out, 0)


# ---------------------------------------------------------------- atlas
def atlas(kind, mask):
    from PIL import Image
    K = KINDS[kind]; s = K['src']; get = lambda n, ext, mode: np.asarray(Image.open(CACHE/f'tex/{s}_{n}_2k.{ext}').convert(mode).resize((SIDE, SIDE), Image.BOX), np.float32)/255
    a = mask.reshape(SIDE, 2, SIDE, 2).mean((1, 3)); c = get('diff', 'jpg', 'RGB'); n = get('nor_gl', 'jpg', 'RGB')*2-1; arm = get('arm', 'jpg', 'RGB')
    # A casca é inteira (sem recorte) e sem a oclusão da foto, que chega a zero e deixava metade do caule preta. A cor de fora é a da folha mais próxima: sem borda clara nem escura nos mipmaps.
    tint = np.array(K['tint'])*np.ones_like(c); y, x = np.mgrid[:SIDE, :SIDE]/SIDE; bark = K['bark'](x, y); tint[bark] = 1; a = np.maximum(a, bark)
    solid = a > .5; c = outside(c, solid)*tint; grey = (c @ (.3, .59, .11))[..., None]; c = np.where(bark[..., None], c, c+(grey-c)*.28)  # verde apagado: o da foto saltava do cenário
    return dict(col=np.clip(c, 0, 1), alpha=a, nor=outside(n, solid), ao=np.where(bark, .9, outside(arm[..., 0], solid)), rough=outside(arm[..., 1], solid))


def frozen(kind, A):
    """O mesmo atlas no inverno: cada desenho de folha com um tom seco próprio, de oliva a marrom, e neve pousada em quantidade própria."""
    from scipy.ndimage import distance_transform_edt, gaussian_filter, label
    rng = np.random.default_rng(11); y, x = np.mgrid[:SIDE, :SIDE]/SIDE; bark = KINDS[kind]['bark'](x, y); a = A['alpha']; lab, n = label((a > .4) & ~bark); near = distance_transform_edt(lab == 0, return_distances=False, return_indices=True); lab = lab[near[0], near[1]]
    dry = np.array((.37, .365, .275))+(np.array((.35, .28, .22))-(.37, .365, .275))*rng.random((n+1, 1)); lum = A['col'] @ (.3, .59, .11); mean = np.array([lum[(lab == i) & (a > .4)].mean() if i else 1 for i in range(n+1)])
    # O desenho da folha (nervura, mancha) fica: só a cor muda.
    col = dry[lab]*np.clip(lum/mean[lab], .45, 1.6)[..., None]; col[bark] = A['col'][bark]*(.95, .9, .86)
    inner = distance_transform_edt((a > .4) & ~bark); inner /= np.maximum(np.array([inner[lab == i].max() if i else 1 for i in range(n+1)]), 1)[lab]
    cloud = lambda k: (lambda g: g/g.std())(gaussian_filter(rng.standard_normal((SIDE, SIDE)), k, mode='wrap')); grain = cloud(3)*.45+cloud(9)*.55; load = rng.uniform(-.35, .3, n+1)[lab]
    # Encosta num lado da folha e se desfaz em grãos: uma mancha certinha no meio parecia tinta. Onde não pousa, sobra geada fina.
    snow = np.clip((inner*.35+load+cloud(26)*.24+grain*.16-.2)/.22, 0, 1); snow = snow*snow*(3-2*snow)*~bark; frost = np.clip(cloud(1.5)*.5+.15, 0, 1)*.15*~bark; t = np.maximum(snow, frost)[..., None]
    up = np.array((0, 0, 1.0)); return dict(A, col=np.clip(col*(1-t)+np.array((.89, .915, .95))*(.96+.04*grain[..., None].clip(-1, 1))*t, 0, 1), nor=A['nor']*(1-t*.7)+up*t*.7, ao=A['ao']*(1-snow)+snow, rough=A['rough']*(1-snow)+.95*snow)


def paint(name, A):
    """Grava cor com recorte, normal e máscara do atlas."""
    from PIL import Image
    u8 = lambda a: np.clip(a*255+.5, 0, 255).astype(np.uint8)
    Image.fromarray(np.dstack([u8(A['col']), u8(A['alpha'])]), 'RGBA').save(TEX/f'{name}_a_c.png', optimize=True)
    Image.fromarray(u8(norm(A['nor'])*.5+.5)).save(TEX/f'{name}_n.jpg', quality=93, subsampling=0)
    half = lambda a: np.asarray(Image.fromarray(u8(a)).resize((SIDE//2, SIDE//2), Image.BOX)); m = np.zeros((SIDE//2, SIDE//2, 4), np.uint8)
    # Pouco brilho: a normal da copa vira as costas para a câmera em parte das folhas, e o reflexo do céu as deixava azuladas.
    m[..., 1] = half(A['ao']); m[..., 3] = half((1-A['rough'])*.35)
    Image.fromarray(m, 'RGBA').save(TEX/f'{name}_m.png', optimize=True)


def save(pid, look, trans, prims):
    from gltfio import Writer
    w = Writer(); tris = []; name = f'{look}_leaf'
    for level, part in enumerate(prims): w.node(f'{pid}_LOD{level}', w.mesh_t(f'{pid}_LOD{level}', [part])); tris.append(len(part[0].idx))
    w.save(MODELS/f'{pid}.glb'); q = prims[0][0].pos; size = [round(float(x), 3) for x in q.max(0)-q.min(0)]
    mat = dict(name=f'{look}__leaf', kind='clip', color=[1, 1, 1, 1], metal=0, rough=.75, cutoff=.4, twoSided=True, leaf=True, bump=1, trans=trans, c=f'{name}_a_c.png', n=f'{name}_n.jpg', m=f'{name}_m.png')
    e = dict(id=pid, size=size, tris=tris, err=[0]*3, src='tools/unity/art/shrubs.py', tris0=tris[0], big=False, leaf=True, materials=[mat], order=[mat['name']])
    (MAN/f'{pid}.json').write_text(json.dumps(e), 'utf8'); print(pid, 'tris', tris, 'medida', size, 'pedida', PROPS[SNOW.get(pid, pid)]['size'], 'chão', round(float(q[:, 1].min()), 3))


def build(only):
    for kind in KINDS:
        ids = [p for p in PROPS if PROPS[p]['kind'] == kind]
        if only and not set(ids) & set(only): continue
        plants, mask = read(kind); A = atlas(kind, mask); leaf = dict(col=A['col'], alpha=A['alpha']); paint(f'{kind}_leaf', A)
        for pid in ids:
            leaves, wood = assemble(pid, plants); size = PROPS[pid]['size']; grow = [1.0]; prims = [build_level(pid, 0, leaves, wood, 1.0)]; goal = covered([prims[0][0]], [leaf], size); print(pid, 'LOD0 tapa', goal.round(2))
            for level in (1, 2):
                lo, hi = .7, 2.4
                for _ in range(7):
                    mid = (lo+hi)/2; got = covered([build_level(pid, level, leaves, wood, mid)[0]], [leaf], size); lo, hi = (mid, hi) if got.mean() < goal.mean() else (lo, mid)
                grow.append(mid); prims.append(build_level(pid, level, leaves, wood, mid)); print(pid, f'LOD{level} folha x', round(mid, 2), 'tapa', got.round(2))
            save(pid, kind, KINDS[kind]['trans'], prims)
            for twin in (t for t, of in SNOW.items() if of == pid): paint(f'{twin}_leaf', frozen(kind, A)); save(twin, twin, .3, [build_level(pid, n, leaves, wood, g, twin) for n, g in enumerate(grow)])


def cover(old):
    """Fração tapada por faixa de altura e nível: antigo contra novo."""
    from PIL import Image
    from gltfio import Gltf, parts
    old = Path(old); tex = lambda path: (lambda a: dict(col=a[..., :3], alpha=a[..., 3]))(np.asarray(Image.open(path).convert('RGBA'), np.float32)/255)
    for pid, P in PROPS.items():
        ref = None
        for tag, folder, image, levels in (('antes', old, old/('shrub_03_a_c.png' if pid == 'shrub_low' else 'shrub_02_a_c.png'), 3), ('depois', MODELS, TEX/f'{P["kind"]}_leaf_a_c.png', 3)):
            g, t = Gltf(folder/f'{pid}.glb'), tex(image)
            for level in range(levels):
                ps = parts(g, lambda n: n.endswith(f'LOD{level}')); got = covered(ps, [t]*len(ps), P['size']); ref = got if ref is None else ref
                print(f'{pid:10s} {tag:6s} LOD{level} {sum(len(p.idx) for p in ps):6d} tri ', ' '.join(f'{v:.2f}' for v in got), ' diferença', ' '.join(f'{v:+.2f}' for v in got-ref))


if __name__ == '__main__':
    {'fetch': fetch, 'build': lambda: build(sys.argv[2:]), 'cover': lambda: cover(sys.argv[2])}[sys.argv[1]]()
