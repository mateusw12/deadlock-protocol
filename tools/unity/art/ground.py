"""Mato rasteiro, capim, flores e folha de vaso a partir de modelos CC0 do Poly Haven. Cada folha, pétala ou lâmina do modelo vira
uma tira recortada justa, que segue a curva original com poucos triângulos, e cada caule um tubo fino; os desenhos usados são
rearrumados num atlas próprio, sem as sobras da foto. Uma malha e um material por planta, três níveis que tapam o mesmo.
Gera grass_tuft, fern, flowers_gazania, flowers_yellow, flowers_violet e as folhas de potted_plant_02. Uso:
  python -I tools/unity/art/ground.py fetch          (para tools/_cache/ground)
  python -I tools/unity/art/ground.py build [ids...]"""
import json, math, re, sys
from pathlib import Path
import numpy as np

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from pine import UP, islands, norm, outside
from shrubs import Mesh, covered, turn

ROOT = HERE.parents[2]
ART = ROOT/'deadlock/Assets/Deadlock/Art'
TEX, MODELS, MAN = ART/'Textures/Props', ART/'Models/Props', ART/'Manifest/props'
CACHE = ROOT/'tools/_cache/ground'

# beds: (peça do modelo, x, z, giro, escala, quanto pende para fora em graus). levels: por nível, (cortes ao longo, colunas) da folha
# curta, da comprida e do desenho redondo (flor), lados e cortes do caule, fração mantida, menor caule (raio) e menor folha (cm2).
def level(short, long, round_, wood=(3, 4), keep=1, thin=0, least=0, bloom=False): return dict(short=short, long=long, round=round_, wood=wood, keep=keep, thin=thin, least=least, bloom=bloom)


def ring(names, n, radius, scale, lean, seed, squash=1.0):
    """n mudas em volta do centro, variando peça, giro e escala."""
    r = np.random.default_rng(seed); out = []
    for i in range(n): a, d = 2.399963*i+.4, radius*math.sqrt((i+.35)/n); out.append((names[i % len(names)], d*math.cos(a), d*math.sin(a)*squash, float(r.uniform(0, 360)), scale*float(r.uniform(.88, 1.12)), lean*d/radius))
    return out


PROPS = {
    'grass_tuft': dict(src='grass_medium_02', size=(.589, .511, .515), trim=2, beds=[
        ('_d', .0, .0, 0, 1.75, 0), ('_e', -.05, .04, 130, 1.7, 6), ('_b', .07, -.05, 250, 2.1, 8), ('_c', .02, .08, 60, 1.9, 10), ('_a', -.08, -.07, 200, 2.0, 12), ('_a', .1, .03, 40, 1.7, 14)],
        levels=[level((4, 2), (7, 2), (3, 2)), level((2, 2), (4, 2), (2, 2)), level((2, 2), (2, 2), (2, 2), keep=.5)], up=.7, tint=(.66, .72, .49), dry=(.71, .67, .56), grey=.2, trans=.5),
    'fern': dict(src='fern_02', size=(.99, .428, .894), beds=[('_b', 0, 0, 0, 1, 0), ('_c', .03, -.03, 200, 1.0, 0)],
        levels=[level((8, 3), (12, 3), (4, 3)), level((4, 3), (6, 3), (3, 3)), level((3, 2), (4, 2), (2, 2))], up=.5, tint=(.80, .86, .62), grey=.15, trans=.55, centre=-.1),
    'flowers_gazania': dict(src='flower_gazania', size=(.943, .29, .766), beds=[('_h', -.2, -.06, 10, 1.4, 0), ('_g', .16, .1, 120, 1.45, 0), ('_f', .02, -.2, 220, 1.4, 0), ('_e', .32, -.16, 40, 1.35, 0), ('_d', -.08, .18, 300, 1.5, 0), ('_c', -.36, .16, 80, 1.5, 0)],
        levels=[level((4, 2), (6, 3), (4, 5), (4, 5), least=.25), level((3, 2), (4, 2), (3, 3), (3, 3), least=.8), level((2, 2), (2, 2), (2, 2), (3, 2), least=2)], up=.45, tint=(.9, .95, .8), grey=.1, trans=.5),
    'flowers_yellow': dict(src='celandine_01', size=(.86, .3, .68), beds=ring(('_d', '_c', '_a', '_c', '_b', '_d', '_c'), 9, .31, 1.45, 12, 4, .76), bloom=((0, .64, .26, .87), (.285, .74, .41, .87)),
        levels=[level((3, 2), (5, 3), (3, 3), least=.3), level((2, 2), (4, 2), (2, 2), least=.5, bloom=True), level((2, 2), (3, 2), (2, 2), least=2, bloom=True)], up=.5, tint=(.86, .92, .74), grey=.12, trans=.5),
    'flowers_violet': dict(src='periwinkle_plant', size=(.755, .456, .522), beds=ring(('_02', '_03', '_01', '_04', '_02', '_01', '_03'), 7, .25, 1.62, 14, 9, .68), sink=.4,
        yellow=.15, levels=[level((3, 2), (4, 3), (4, 3), (4, 5), least=.5), level((2, 2), (3, 2), (3, 2), (3, 3), thin=.0008, least=1), level((2, 2), (2, 2), (2, 2), (1, 2), keep=.48, thin=.0012, least=1.5)], up=.45, tint=(.82, .86, .72), grey=.12, trans=.5),
    # O vaso e a terra são os do modelo, só simplificados; a planta fica onde estava.
    'potted_plant_02': dict(src='potted_plant_02', part='_leaves', pot=((2400, 160, 150, 9), (900, 80, 60, 7), (300, 40, 0, 0)), size=(.701, .841, .657), beds=[('_leaves$', 0, 0, 0, 1, 0)],
        levels=[level((8, 5), (9, 5), (8, 5), (5, 8)), level((5, 3), (6, 3), (5, 3), (4, 5)), level((3, 3), (4, 3), (3, 3), (3, 3))], up=.25, tint=(.84, .9, .78), grey=.08, trans=.45, centre=.3, shine=.7),
}


def fetch():
    import ph
    ph.CACHE = CACHE
    for s in sorted({P['src'] for P in PROPS.values()}):
        (CACHE/f'{s}@1k').mkdir(parents=True, exist_ok=True); ph.model(s, '1k'); f = ph.files(s)
        for k, v in f.items():
            n = k.lower()
            if '2k' in v and any(t in n for t in ('alpha', 'opacity', 'diff', 'nor_gl', 'arm')): e = v['2k'].get('png' if 'alpha' in n or 'opacity' in n else 'jpg') or v['2k']['png']; ph.get(e['url'], CACHE/'tex'/e['url'].rsplit('/', 1)[1])
        print('baixado', s)


# ---------------------------------------------------------------- desenhos do atlas original
class Source:
    """Mapas 2K de um modelo e os desenhos (folha ou caule) que as peças pedem."""
    def __init__(s, src, part=''):
        from PIL import Image
        s.src, s.part, s.shapes, s.yellow, s.rng = src, part, {}, {}, np.random.default_rng(4)
        get = lambda keys, mode: np.asarray(Image.open(next(p for p in sorted((CACHE/'tex').iterdir()) if p.name.lower().startswith(f'{src}{part}_') and any(f'{part}_{k}_2k' in p.name.lower() for k in keys))).convert(mode), np.float32)/255
        s.col, s.alpha, s.nor, s.arm = get(('diff', 'diffuse'), 'RGB'), get(('alpha', 'opacity'), 'L'), get(('nor_gl',), 'RGB')*2-1, get(('arm',), 'RGB'); s.side = s.alpha.shape[0]


class Shape:
    like = None  # desenho cuja cor média este deve seguir
    """Um desenho: recorte só do que a própria malha usa, eixo da folha e tiras por número de cortes."""
    def __init__(s, S, uv, idx, tube):
        from PIL import Image, ImageDraw, ImageFilter
        s.S, s.tube, N = S, tube, S.side; q = uv*N; s.strips = {}
        lo, hi = q[idx].min((0, 1)), q[idx].max((0, 1)); s.x0, s.y0 = int(max(lo[0]-2, 0)), int(max(lo[1]-2, 0)); s.x1, s.y1 = int(min(hi[0]+3, N)), int(min(hi[1]+3, N)); s.w, s.h = s.x1-s.x0, s.y1-s.y0
        im = Image.new('L', (s.w, s.h), 0); d = ImageDraw.Draw(im)
        for t in q[idx]: d.polygon([(a-s.x0, b-s.y0) for a, b in t], fill=255)
        s.mask = np.minimum(S.alpha[s.y0:s.y1, s.x0:s.x1], np.asarray(im.filter(ImageFilter.MaxFilter(3)), np.float32)/255)
        ys, xs = np.nonzero(s.mask > .45); s.px = np.stack([xs+s.x0+.5, ys+s.y0+.5], 1); s.c = s.px.mean(0); s.fill = len(s.px)
        if s.fill < 41: return
        if tube: s.px = s.px[np.abs(s.px-s.c).max(1) < max(np.ptp(s.px, axis=0).max()*.5, 1)]
        e, v = np.linalg.eigh(np.cov((s.px-s.c).T)); s.a, s.round = v[:, 1], e[0]/e[1] > .55; s.b = np.array((-s.a[1], s.a[0]))

    def box(s):
        """Limites do desenho no próprio eixo, com lugar para todas as tiras pedidas."""
        p = [s.px, *(q for q, _ in s.strips.values())]; p = np.concatenate(p)-s.c; t, w = p @ s.a, p @ s.b
        return t.min(), t.max(), w.min(), w.max()

    def strip(s, n, c):
        """Tira de n cortes e c colunas que contém o desenho: pontos (em pixels do original) e triângulos."""
        if (n, c) in s.strips: return s.strips[n, c]
        t, w = (s.px-s.c) @ s.a, (s.px-s.c) @ s.b; t0, t1 = t.min()-1.5, t.max()+1.5; bins = 32; k = np.clip(((t-t0)/(t1-t0)*bins).astype(int), 0, bins-1); lo, hi = np.full(bins, np.nan), np.full(bins, np.nan)
        for i in range(bins):
            m = w[k == i]
            if len(m): lo[i], hi[i] = m.min()-1.5, m.max()+1.5
        x = t0+(np.arange(bins)+.5)*(t1-t0)/bins; ok = ~np.isnan(lo); x, lo, hi = x[ok], lo[ok], hi[ok]
        # Os cortes caem onde a largura muda (cabo fino, folha larga), sem deixar trecho comprido demais, que perderia a curva.
        X = np.linspace(t0, t1, bins+1); lx, hx = np.interp(X, x, lo), np.interp(X, x, hi); span = hx-lx; cost = np.full((bins+1, bins+1), 1e18); L = t1-t0
        for i in range(bins):
            for j in range(i+1, bins+1): f = np.linspace(0, 1, j-i+1); over = lambda v: np.maximum(v-(v[0]*(1-f)+v[-1]*f), 0).max(); cost[i, j] = (X[j]-X[i])*(span[[i, j]].mean()+over(hx[i:j+1])+over(-lx[i:j+1]))+span.mean()*L*.6*((j-i)/bins)**2
        best = cost[0].copy(); back = []
        for _ in range(n-2): tot = best[:, None]+cost; back.append(tot.argmin(0)); best = tot.min(0)
        cut = [bins]
        for b in back[::-1]: cut.append(int(b[cut[-1]]))
        at = X[sorted({0, *cut})]; n = len(at); lo, hi = lx, hx; x = X; L, R = np.interp(at, x, lo), np.interp(at, x, hi)
        # Alarga nos cortes até conter quase tudo o que passa entre eles.
        for _ in range(40):
            d, e = np.interp(x, at, L)-lo, hi-np.interp(x, at, R)
            if max(d.max(), e.max()) < 1: break
            j = np.clip(np.searchsorted(at, x, 'right')-1, 0, n-2); g = (x-at[j])/(at[j+1]-at[j])
            for v, sign, side in ((d, -1, L), (e, 1, R)):
                push = np.zeros(n); np.maximum.at(push, j, np.maximum(v, 0)*(1-g)); np.maximum.at(push, j+1, np.maximum(v, 0)*g); side += sign*push*.7
        pts = np.stack([s.c+s.a*at[:, None]+s.b*(L*(1-v)+R*v)[:, None] for v in np.linspace(0, 1, c)], 1).reshape(-1, 2); tris = []
        for i in range(n-1):
            for j in range(c-1): a = i*c+j; tris += [(a, a+1, a+c+1), (a, a+c+1, a+c)] if j < c/2-.6 else [(a, a+1, a+c), (a+1, a+c+1, a+c)]
        s.strips[n, c] = pts, tris; return pts, tris


class Piece:
    """Uma folha do modelo: leva um ponto do desenho ao espaço pelos próprios triângulos da malha original."""
    near = far = False  # near: some de longe; far: só aparece de longe

    def __init__(s, shape, uv, pos, nor, N): s.shape, s.uv, s.pos, s.nor = shape, uv*N, pos, nor; s.c = pos.mean((0, 1)); s.area = float(np.linalg.norm(np.cross(pos[:, 1]-pos[:, 0], pos[:, 2]-pos[:, 0]), axis=1).sum()/2)

    def moved(s, R, k, at):
        o = Piece.__new__(Piece); o.shape, o.uv, o.area, o.near, o.far = s.shape, s.uv, s.area*k*k, s.near, s.far; o.pos = (s.pos*k) @ R.T+at; o.nor = s.nor @ R.T; o.c = o.pos.mean((0, 1)); return o

    def put(s, q):
        """Dentro da malha, o próprio triângulo; na margem, o ponto mais perto dela e a inclinação média dali."""
        a, b, c = s.uv[:, 0], s.uv[:, 1], s.uv[:, 2]; den = (b[:, 1]-c[:, 1])*(a[:, 0]-c[:, 0])+(c[:, 0]-b[:, 0])*(a[:, 1]-c[:, 1]); good = np.abs(den) > 1e-3; U, P, N = s.uv[good], s.pos[good], s.nor[good]; a, b, c, den = a[good], b[good], c[good], den[good]
        vu, vp = s.uv.reshape(-1, 2), s.pos.reshape(-1, 3); reach = np.ptp(vu, axis=0).max()*.12+3; pts, nors = [], []
        for x, y in q:
            l0 = ((b[:, 1]-c[:, 1])*(x-c[:, 0])+(c[:, 0]-b[:, 0])*(y-c[:, 1]))/den; l1 = ((c[:, 1]-a[:, 1])*(x-c[:, 0])+(a[:, 0]-c[:, 0])*(y-c[:, 1]))/den; l = np.stack([l0, l1, 1-l0-l1], 1); inside = np.flatnonzero(l.min(1) >= -1e-6)
            if len(inside): i = inside[0]; pts.append(l[i] @ P[i]); nors.append(norm(l[i] @ N[i])); continue
            p = np.array((x, y)); A, B = U, np.roll(U, -1, 1); e = B-A; t = np.clip(((p-A)*e).sum(2)/np.maximum((e*e).sum(2), 1e-9), 0, 1); d = np.linalg.norm(A+e*t[..., None]-p, axis=2); i, k = np.unravel_index(np.argmin(d), d.shape); t = t[i, k]; k2 = (k+1) % 3
            w = np.exp(-(((vu-p)**2).sum(1)-d[i, k]**2)/(2*reach**2))[:, None]; m = (vu*w).sum(0)/w.sum(); o = (vp*w).sum(0)/w.sum(); D = vu-m; J = np.linalg.solve((D*w).T @ D+np.eye(2)*(w.sum()*.5), (D*w).T @ (vp-o))
            pts.append(P[i, k]*(1-t)+P[i, k2]*t+(p-A[i, k]-e[i, k]*t) @ J); nors.append(norm(N[i, k]*(1-t)+N[i, k2]*t))
        return np.array(pts), np.array(nors)


class Stem:
    """Caule: linha do meio e grossura."""
    def __init__(s, shape, c, r): s.shape, s.c, s.r = shape, c, r

    def moved(s, R, k, at): return Stem(s.shape, (s.c*k) @ R.T+at, s.r*k)


def bark(uv, mid, tall):
    """Casca do caule: no máximo um terço do atlas de comprimento, dentro dele."""
    q = uv.reshape(-1, 2).copy(); m = np.clip(mid[tall], .17, .83); q[:, tall] = np.clip(q[:, tall], m-.16, m+.16); return np.clip(q, 0, 1)


def read(P, S, g, want):
    """Peças de um pedaço do modelo, com a origem no pé dele."""
    from gltfio import parts
    W = g.world(); i = next(i for i, n in enumerate(g.j['nodes']) if 'mesh' in n and re.search(want, re.sub('_LOD0$', '', n['name'])) and not re.search('_LOD[1-9]', n['name'])); name = g.j['nodes'][i]['name']
    leaves, stems = [], []
    for p in parts(g, lambda n: n == name):
        if P.get('mat') and p.mat != P['mat']: continue
        pos = p.pos-(0 if 'pot' in P else W[i][:3, 3]*(1, 0, 1)); lab = islands(p.pos, p.idx)
        for k in range(lab.max()+1):
            f = p.idx[lab == k]; uv = p.uv[f].astype(float); q = pos[f].astype(float); lo, hi = uv.min((0, 1)), uv.max((0, 1)); mid = (lo+hi)/2
            # Folha: o mesmo ponto do desenho cai num lugar só do espaço. Caule: a normal dá a volta.
            n = np.cross(q[:, 1]-q[:, 0], q[:, 2]-q[:, 0]); area = np.linalg.norm(n, axis=1).sum(); tube = np.linalg.norm(n.sum(0)) < area*.1
            if area < P.get('tiny', .1)*2e-4: continue
            tall = int(hi[1]-lo[1] > hi[0]-lo[0]); key = ('caule', tall, *np.round(np.clip(mid, 0, 1)*(8, 3) if tall else mid*(3, 8))) if tube else tuple(np.round(np.r_[lo, hi], 2))
            if tube:
              # Forquilha: cada ramo é um tubo, separado pela costura do desenho.
              _, w = np.unique(np.concatenate([q.reshape(-1, 3), uv.reshape(-1, 2)], 1).round(5), axis=0, return_inverse=True); w = w.ravel().reshape(-1, 3); from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components; t = connected_components(coo_matrix((np.ones(w.size), (w.ravel(), np.roll(w, 1, 1).ravel())), (w.max()+1,)*2), False)[1][w[:, 0]]; whole = (q, uv)
              for one in np.unique(t):
                q, uv = whole[0][t == one], whole[1][t == one]
                v = np.unique(np.concatenate([q.reshape(-1, 3), uv.reshape(-1, 2)], 1).round(6), axis=0); w, u = v[:, :3], v[:, 3:]; axis = norm(w[np.argmax(((w-w.mean(0))**2).sum(1))]-w.mean(0)); j = int(np.argmax([abs(np.corrcoef(w @ axis, u[:, j])[0, 1]) if np.ptp(u[:, j]) > .01 else 0 for j in (0, 1)])); o = u[:, j]; cuts = np.linspace(o.min(), o.max(), 8); line = []
                for a, b in zip(cuts[:-1], cuts[1:]):
                    m = (o >= a-1e-6) & (o <= b+1e-6)
                    if m.sum() > 2: line.append((w[m].mean(0), w[m], o[m].mean()))
                if len(line) < 2: continue
                c = np.array([l[0] for l in line]); d = norm(np.gradient(c, axis=0)); r = np.array([np.median(np.linalg.norm((x-c[e])-np.outer((x-c[e]) @ d[e], d[e]), axis=1)) for e, (_, x, _) in enumerate(line)]); c = np.concatenate([[c[0]*1.5-c[1]*.5], c, [c[-1]*1.5-c[-2]*.5]]); r = np.r_[r[0], r, r[-1]]
                if c[-1, 1] < c[0, 1]: c, r = c[::-1], r[::-1]
                if key not in S.shapes: h = Shape(S, bark(uv, mid, tall), np.arange(len(uv)*3).reshape(-1, 3), True); S.shapes[key] = h if h.fill > 40 else S.shapes.get(next((k for k in S.shapes if k[0] == 'caule'), None))
                if S.shapes[key] is None: del S.shapes[key]; continue
                stems.append(Stem(S.shapes[key], c, r))
            else:
                if key not in S.shapes: S.shapes[key] = Shape(S, uv.reshape(-1, 2), np.arange(len(uv)*3).reshape(-1, 3), False)
                h = S.shapes[key]
                if h.fill < 41: continue
                if 'yellow' in P and not h in S.yellow: c = S.col[h.y0:h.y1, h.x0:h.x1][h.mask > .6].mean(0); S.yellow[h] = c[0] > c[1]*.95 and c[1] > c[2]*1.4
                if 'yellow' in P and S.yellow[h] and S.rng.random() > P['yellow']: continue
                leaves.append(Piece(h, uv, q, p.nor[f].astype(float), S.side))
    return leaves+blooms(P, S, leaves), stems


def blooms(P, S, leaves):
    """De longe as pétalas de cada flor viram uma flor inteira, desenhada num plano só."""
    if 'bloom' not in P: return []
    from scipy.cluster.hierarchy import fcluster, linkage
    (a, b, c, d), (x0, y0, x1, y1) = P['bloom']; inside = lambda f: (lambda m: a < m[0] < c and b < m[1] < d)(f.uv.mean((0, 1))/S.side); petals = [f for f in leaves if inside(f)]; out = []
    if len(petals) < 5: return []
    uv = np.array([[(x0, y0), (x1, y0), (x1, y1)], [(x0, y0), (x1, y1), (x0, y1)]]); key = 'flor'
    if key not in S.shapes: S.shapes[key] = Shape(S, uv.reshape(-1, 2), np.arange(6).reshape(-1, 3), False)
    lab = fcluster(linkage([f.c for f in petals]), .008, 'distance')
    for k in np.unique(lab):
        g = [f for f, l in zip(petals, lab) if l == k]
        for f in g: f.near = True; f.shape.like = S.shapes[key]
        p = np.concatenate([f.pos.reshape(-1, 3) for f in g]); c = p.mean(0); e, v = np.linalg.eigh(np.cov((p-c).T)); r = np.percentile(np.linalg.norm(p-c, axis=1), 95)*1.05; n = v[:, 0]*(np.sign(v[1, 0]) or 1); at = np.array([[-1, -1], [1, -1], [1, 1], [-1, 1]])@v[:, :0:-1].T*r+c
        q = Piece(S.shapes[key], uv, at[[[0, 1, 2], [0, 2, 3]]], np.tile(n, (2, 3, 1)), S.side); q.far = True; out.append(q)
    return out


# ---------------------------------------------------------------- montar
def assemble(pid, S):
    from gltfio import Gltf
    P = PROPS[pid]; g = Gltf(CACHE/f'{P["src"]}@1k/{P["src"]}.gltf'); leaves, stems = [], []
    for want, x, z, spin, k, lean in P['beds']:
        a, b = read(P, S, g, want)
        if 'sink' in P:
            # Muda de pé pelado: enterra parte dela, para a folhagem começar no chão.
            y = max(f.pos[..., 1].max() for f in a)*P['sink']; a = [f.moved(np.eye(3), 1, (0, -y, 0)) for f in a]; a = [f for f in a if f.pos[..., 1].min() > 0]; b = [w.moved(np.eye(3), 1, (0, -y, 0)) for w in b]; b = [w for w in b if w.c[:, 1].max() > .01]
            for w in b: m = np.flatnonzero(w.c[:, 1] > 0); i = max(m[0]-1, 0); w.c, w.r = w.c[i:], w.r[i:]
        d = norm(np.array((x, 0, z))+1e-6); R = turn(norm(np.cross(UP, d)), lean) @ turn(UP, spin); at = np.array((x, 0, z))
        leaves += [f.moved(R, k, at) for f in a]; stems += [w.moved(R, k, at) for w in b]
    if 'pot' in P:
        for f in [*leaves, *stems]: f.pos = f.pos-S.org if hasattr(f, 'pos') else None; f.c = f.c-S.org
    else:
        # Cabe exato no tamanho declarado, com o pé rente ao chão.
        if P.get('trim'):
            # Lâmina muito mais comprida que as outras sai: sozinha, ditava o tamanho do tufo e o deixava ralo.
            box = np.array([np.r_[f.pos.min((0, 1)), f.pos.max((0, 1))] for f in leaves]); a, b = np.percentile(box[:, :3], P['trim'], axis=0), np.percentile(box[:, 3:], 100-P['trim'], axis=0); a[1] = -9; leaves = [f for f, q in zip(leaves, box) if (q[:3] > a-.01).all() and (q[3:] < b+.01).all()]
        e = np.concatenate([f.pos.reshape(-1, 3) for f in leaves]+[w.c for w in stems]); lo, hi = e.min(0), e.max(0); size = np.array(P['size']); k = size/(hi-lo); k[1] = size[1]/hi[1]; off = -(lo+hi)/2; off[1] = 0
        for f in leaves: f.pos = (f.pos+off)*k; f.c = f.pos.mean((0, 1))
        for w in stems: w.c = (w.c+off)*k
        print(pid, 'folhas', len(leaves), 'caules', len(stems), 'ajuste', k.round(2), 'desenhos', len(S.shapes))
    for L in P['levels']:  # todas as tiras antes do atlas, que reserva o lugar delas
        for f in leaves:
            for n in ('short', 'long', 'round'): f.shape.strip(*L[n])
    return leaves, stems


def pebble(p, idx, n):
    """Torrão de terra com n pontos: os mais salientes do original, fechados por fora."""
    from scipy.spatial import ConvexHull
    v = np.unique(idx); q = p.pos[v].astype(float); c = q.mean(0); k = np.arange(n)+.5; y = 1-2*k/n; a = k*2.399963; d = np.stack([np.sqrt(1-y*y)*np.cos(a), y, np.sqrt(1-y*y)*np.sin(a)], 1); pick = np.unique(((q-c) @ d.T).argmax(0)); h = ConvexHull(q[pick]); f = h.simplices.copy(); w = q[pick]
    back = (np.cross(w[f[:, 1]]-w[f[:, 0]], w[f[:, 2]]-w[f[:, 0]])*h.equations[:, :3]).sum(1) < 0; f[back] = f[back][:, ::-1]; return w, norm(w-c), p.uv[v][pick], f


def pot(pid, S):
    """Vaso, terra e torrões em três níveis, com o centro da base na origem do conjunto."""
    from gltfio import Gltf, Part, compact, merge, parts, weld
    import props
    P = PROPS[pid]; g = Gltf(CACHE/f'{P["src"]}@1k/{P["src"]}.gltf'); every = np.concatenate([p.pos for p in parts(g)]); lo, hi = every.min(0), every.max(0); S.org = np.array(((lo[0]+hi[0])/2, lo[1], (lo[2]+hi[2])/2)); out = []
    old = json.loads((MAN/f'{pid}.json').read_text('utf8')); mat = next(m for m in old['materials'] if m['name'].endswith('_pot')); sim = props.Simplifier(); vase, dirt = (weld(merge(parts(g, lambda q: q.endswith(n)))[0]) for n in ('_pot', '_dirt'))
    for p in (vase, dirt): p.pos = (p.pos-S.org).astype(np.float32)
    lab = islands(dirt.pos, dirt.idx); flat = next(i for i in range(lab.max()+1) if np.ptp(dirt.uv[dirt.idx[lab == i]].reshape(-1, 2), axis=0).min() > .15 and dirt.uv[dirt.idx[lab == i]][..., 1].max() < .24); soil = compact(dirt, dirt.idx[lab == flat]); lumps = [i for i in range(lab.max()+1) if i != flat]
    lumps.sort(key=lambda i: -dirt.pos[dirt.idx[lab == i]][..., 1].max()); lumps = lumps[:len(lumps)//2]; lumps = [lumps[i] for i in np.random.default_rng(2).permutation(len(lumps))]
    cuts = [[(p, *r[:2]) for r in sim.run(p.pos, p.nor, p.uv, p.idx, [q[k] for q in P['pot']])] for k, p in enumerate((vase, soil))]
    for level, (*_, count, n) in enumerate(P['pot']):
        lots = [props.tangents(p, idx, tan.reshape(-1, 4)) for p, idx, tan in (c[level] for c in cuts)]
        M = Mesh()
        for i in lumps[:count]: M.add(*pebble(dirt, dirt.idx[lab == i], n))
        if count: p, d = M.part(''); lots.append((p.pos, p.nor, p.uv, d, p.idx))
        base = np.cumsum([0]+[len(l[0]) for l in lots]); a, b, c, d = (np.concatenate([l[k] for l in lots]) for k in range(4)); print(pid, 'vaso', [len(l[4]) for l in lots]); out.append((Part(a, b, c, np.concatenate([l[4]+o for l, o in zip(lots, base)]).astype(np.uint32), mat['name']), d))
    return out, mat


def tube(M, w, sides, cuts, uv):
    """Caule de `sides` lados; com um só, uma fita (de longe)."""
    t = np.linspace(0, 1, len(w.c)); s = np.linspace(0, 1, cuts); c = np.stack([np.interp(s, t, w.c[:, j]) for j in range(3)], 1); r = np.interp(s, t, w.r)*(1.1 if sides > 1 else 1.7); d = norm(np.gradient(c, axis=0)); a = norm(np.cross(d[0], (1.0, .1, .2))); pts, nors, uvs, tans, tris = [], [], [], [], []
    for i in range(cuts):
        x = norm(a-d[i]*(a @ d[i])); y = np.cross(d[i], x)
        for j in range(sides+1): f = 2*math.pi*j/max(sides, 2); n = x*math.cos(f)+y*math.sin(f); ring = y*math.cos(f)-x*math.sin(f); pts.append(c[i]+n*r[i]); nors.append(norm(n+UP*.3)); u, tu, tv = uv(j/sides, s[i], ring, d[i]); uvs.append(u); tans.append((tu, tv))
    for i in range(cuts-1):
        for j in range(sides): q = i*(sides+1)+j; tris += [(q, q+1, q+sides+2), (q, q+sides+2, q+sides+1)]
    M.add(pts, nors, uvs, tris, tans)


def build_level(pid, L, leaves, stems, grow, place):
    P = PROPS[pid]; M = Mesh(); every = np.concatenate([f.pos.reshape(-1, 3) for f in leaves]); lo, hi = every.min(0), every.max(0); size = hi-lo; centre = (lo+hi)/2; centre[1] = lo[1]+size[1]*P.get('centre', .1); centre = centre+np.array(P.get('aim', (0, 0, 0)))*size
    leaves = [f for f in leaves if not (f.near if L['bloom'] else f.far)]; order = np.random.default_rng(5).permutation(len(leaves)); keep = set(order[:max(1, int(len(leaves)*L['keep']))].tolist()); long = np.percentile([np.ptp(f.pos.reshape(-1, 3), axis=0).max() for f in leaves], 40)
    for w in stems:
        if np.median(w.r) < L['thin']: continue
        tube(M, w, *L['bulk' if getattr(w, 'bulk', False) else 'wood'], lambda a, b, ring, rise, sh=w.shape: place.stem(sh, a, b, ring, rise))
    for i, f in enumerate(leaves):
        if i not in keep and not f.shape.round or f.area < L['least']*1e-4: continue
        q, tris = f.shape.strip(*L['round' if f.shape.round else 'long' if np.ptp(f.pos.reshape(-1, 3), axis=0).max() > long else 'short']); pts, nor = f.put(q)
        root = pts[np.argmin(np.linalg.norm((pts-centre)/size, axis=1))]; pts = root+(pts-root)*grow
        out = norm((pts-centre)/size+UP*.35); face = nor*np.where((nor*out).sum(1) >= 0, 1, -1)[:, None]; face = norm(nor*np.sign((nor*out).sum() or 1)*.6+face*.4)
        # Parte da folha, parte da planta: cada folha pega a luz do seu jeito e o tufo inteiro ainda tem volume.
        M.add(pts, norm(face*(1-P['up'])+norm(out+UP*.5)*P['up']), place.leaf(f.shape, q), tris)
    return M.part(f'{pid}__leaf')


# ---------------------------------------------------------------- atlas próprio
def core(a):
    """O miolo do desenho: a borda da foto é escura e contornava cada folha de preto; a cor de dentro é que continua até lá."""
    from scipy.ndimage import minimum_filter
    for k in (7, 5, 3, 1):
        m = minimum_filter(a, k) > .6
        if m.sum() > (a > .5).sum()*.25: return m
    return a > .5 if (a > .5).any() else np.ones_like(a, bool)


class Atlas:
    """Arruma os desenhos usados num quadrado de `side`, em pé (eixo da folha na vertical) e com a maior escala que couber."""
    def __init__(s, shapes, side):
        s.side, s.at = side, {}; todo = sorted(shapes, key=lambda h: -np.ptp(h.box()[:2]))
        for k in np.arange(1.6, .1, -.02):
            ok = True; s.at = {}; spots = [(3, 3)]
            for h in todo:
                t0, t1, w0, w1 = h.box(); w, t = max(int((w1-w0)*k), 6)+1, int((t1-t0)*k)+1
                free = [(y, x) for x, y in spots if x+w+3 <= side and y+t+3 <= side and all(x+w+6 <= X or X+W+6 <= x or y+t+6 <= Y or Y+T+6 <= y for X, Y, W, T in s.at.values())]
                if not free: ok = False; break
                y, x = min(free); s.at[h] = (x, y, w, t); X, Y = {3, *(a[0]+a[2]+6 for a in s.at.values())}, {3, *(a[1]+a[3]+6 for a in s.at.values())}; spots = [(p, q) for p in X for q in Y]
            if ok: break
        s.k = k; print('atlas', side, 'escala', round(k, 2), 'desenhos', len(todo))

    def leaf(s, h, q): x, y, w, t = s.at[h]; t0, t1, w0, w1 = h.box(); return np.stack([(x+((q-h.c) @ h.b-w0)/(w1-w0)*w)/s.side, (y+((q-h.c) @ h.a-t0)/(t1-t0)*t)/s.side], 1)

    def stem(s, h, a, b, ring, rise): x, y, w, t = s.at[h]; return ((x+(.2+.6*a)*w)/s.side, (y+(.97-.94*b)*t)/s.side), ring, -rise

    def paint(s, name, P):
        from PIL import Image
        from scipy.ndimage import gaussian_filter, map_coordinates
        N = s.side; col, nor, arm, a = np.zeros((N, N, 3)), np.zeros((N, N, 3)), np.ones((N, N, 3)), np.zeros((N, N)); blur = max(.5/s.k-.3, 0)
        for h, (x, y, w, t) in s.at.items():
            S = h.S; t0, t1, w0, w1 = h.box(); T, W = np.meshgrid(t0+(np.arange(t)+.5)*(t1-t0)/t, w0+(np.arange(w)+.5)*(w1-w0)/w, indexing='ij'); at = h.c+h.a*T[..., None]+h.b*W[..., None]; at = np.stack([at[..., 1]-h.y0-.5, at[..., 0]-h.x0-.5]); box = (slice(h.y0, h.y1), slice(h.x0, h.x1)); solid = core(h.mask); to = (slice(y, y+t), slice(x, x+w))
            get = lambda m: np.stack([map_coordinates(gaussian_filter(v, blur), at, order=1, mode='nearest') for v in np.moveaxis(outside(m[box], solid), -1, 0)], -1)
            n = get(S.nor); side = n[..., 0]*h.b[0]-n[..., 1]*h.b[1]; down = n[..., 0]*h.a[0]-n[..., 1]*h.a[1]
            tone = lambda h: h.S.col[h.y0:h.y1, h.x0:h.x1][core(h.mask)].mean(0)
            col[to], nor[to], arm[to] = get(S.col)*(tone(h.like)/tone(h) if h.like else 1), np.stack([side, -down, n[..., 2]], -1), get(S.arm); a[to] = 1 if h.tube else map_coordinates(gaussian_filter(h.mask, blur), at, order=1, mode='constant')
        a = np.clip(a, 0, 1); solid = a > .5; col = np.clip(col, 0, 1); lum = (col @ (.3, .59, .11))[..., None]; green = np.clip((col[..., 1]-np.maximum(col[..., 0]*.92, col[..., 2]))*14, 0, 1)[..., None]; tint, dry = np.array(P.get('tint', (1, 1, 1))), np.array(P.get('dry', (1, 1, 1)))
        # Só o verde é apagado para o cenário; pétala, folha seca e casca ficam quase como na foto.
        out = col*tint; out += (lum*tint.mean()-out)*P.get('grey', 0); col = col*(1-green)*dry+out*green
        col, nor, arm = outside(np.clip(col, 0, 1), solid), outside(nor, solid), outside(np.clip(arm, 0, 1), solid)
        u8 = lambda v: np.clip(v*255+.5, 0, 255).astype(np.uint8); Image.fromarray(np.dstack([u8(col), u8(a)]), 'RGBA').save(TEX/f'{name}_a_c.png', optimize=True); Image.fromarray(u8(norm(nor)*.5+.5)).save(TEX/f'{name}_n.jpg', quality=93, subsampling=0)
        half = lambda v: np.asarray(Image.fromarray(u8(v)).resize((N//2, N//2), Image.BOX)); m = np.zeros((N//2, N//2, 4), np.uint8); m[..., 1] = half(np.clip(arm[..., 0]*.7+.3, 0, 1)); m[..., 3] = half((1-arm[..., 1])*P.get('shine', .5)); Image.fromarray(m, 'RGBA').save(TEX/f'{name}_m.png', optimize=True)
        return dict(col=col, alpha=a)


def save(pid, prims, extra=()):
    from gltfio import Writer
    P = PROPS[pid]; w = Writer(); tris = []; name = f'{pid}_leaf'
    for level, part in enumerate(prims): w.node(f'{pid}_LOD{level}', w.mesh_t(f'{pid}_LOD{level}', part)); tris.append(sum(len(p.idx) for p, _ in part))
    w.save(MODELS/f'{pid}.glb'); q = np.concatenate([p.pos for p, _ in prims[0]]); size = [round(float(x), 3) for x in q.max(0)-q.min(0)]
    mat = dict(name=f'{pid}__leaf', kind='clip', color=[1, 1, 1, 1], metal=0, rough=.75, cutoff=.4, twoSided=True, leaf=True, bump=1, trans=P.get('trans', .5), c=f'{name}_a_c.png', n=f'{name}_n.jpg', m=f'{name}_m.png')
    e = dict(id=pid, size=size, tris=tris, err=[0]*3, src='tools/unity/art/ground.py', tris0=max(tris[0], 501), big=False, leaf=True, materials=[*extra, mat], order=[p.mat for p, _ in prims[0]])
    (MAN/f'{pid}.json').write_text(json.dumps(e), 'utf8'); print(pid, 'tris', tris, 'medida', size, 'pedida', P.get('size'), 'chão', round(float(q[:, 1].min()), 3))


def build(only):
    for pid, P in PROPS.items():
        if only and pid not in only: continue
        S = Source(P['src'], P.get('part', '')); body, extra = pot(pid, S) if 'pot' in P else ([], None); leaves, stems = assemble(pid, S); used = {id(f.shape): f.shape for f in [*leaves, *stems]}.values(); A = Atlas(list(used), P.get('side', 1024)); T = A.paint(f'{pid}_leaf', P); size = P['size']; prims = [build_level(pid, P['levels'][0], leaves, stems, 1.0, A)]; goal = covered([prims[0][0]], [T], size); print(pid, 'LOD0 tapa', goal.round(2))
        for n, L in enumerate(P['levels'][1:], 1):
            lo, hi = .7, 2.6
            for _ in range(6):
                mid = (lo+hi)/2; part = build_level(pid, L, leaves, stems, mid, A); got = covered([part[0]], [T], size); lo, hi = (mid, hi) if got.mean() < goal.mean() else (lo, mid)
            prims.append(part); print(pid, f'LOD{n} folha x', round(mid, 2), 'tapa', got.round(2))
        save(pid, [[*body[n:n+1], p] for n, p in enumerate(prims)], [extra] if extra else [])


if __name__ == '__main__':
    {'fetch': fetch, 'build': lambda: build(sys.argv[2:])}[sys.argv[1]]()
