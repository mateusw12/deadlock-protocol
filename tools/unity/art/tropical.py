"""Plantas tropicais. Antúrio, calateia e pachira saem dos modelos CC0 do Poly Haven, folha por folha, pelo mesmo caminho do ground.py;
bananeira, palmeiras, bambu e hera são montadas aqui, folha por folha, com desenho próprio (folhas fotografadas do pacote de 60 plantas do OpenGameArt e, na hera, do ambientCG).
Uma folha de desenhos por espécie e níveis que tapam o mesmo de longe. Uso:
  python -I tools/unity/art/tropical.py fetch          (para tools/_cache/tropical)
  python -I tools/unity/art/tropical.py build [ids...]"""
import json, math, re, sys, zipfile
from pathlib import Path
import numpy as np

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import ground
from ground import Atlas, Source, assemble, build_level, level, ring
from pine import UP, norm
from shrubs import Mesh, covered, turn

ground.CACHE = CACHE = ground.ROOT/'tools/_cache/tropical'
TEX, MODELS, MAN = ground.TEX, ground.MODELS, ground.MAN

# Do Poly Haven. Mesmos campos do ground.py; `trunk`: caule de malha própria, simplificado, com material de casca; `vase`: vaso de outro modelo.
SCANS = {
    'anthurium': dict(src='anthurium_botany_01', size=(1.0, .5, 1.2), beds=[('_01_a$', 0, 0, 0, 1, 0), ('_04_d$', .12, -.1, 150, 1.15, 4), ('_01_c$', -.1, .05, 200, .95, 4)],
        levels=[level((6, 3), (8, 3), (6, 3)), level((3, 3), (5, 3), (3, 3)), level((3, 2), (3, 2), (3, 2))], up=.3, tint=(.95, 1.02, .8), grey=.05, trans=.5, centre=.1, shine=.8),
    'calathea': dict(src='calathea_orbifolia_01', size=(.66, .42, .62), beds=[('_01_a$', 0, 0, 0, 1, 0), ('_01_b$', .1, .1, 140, 1, 5), ('_01_c$', -.12, -.1, 250, 1, 5)],
        levels=[level((5, 5), (6, 5), (6, 5), (4, 5)), level((4, 3), (4, 3), (4, 3), (3, 3)), level((3, 3), (3, 3), (3, 3), (1, 3))], up=.3, tint=(.95, 1, .85), grey=.05, trans=.45, centre=.1, shine=.8),
    'pachira': dict(src='pachira_aquatica_01', part='_leaves', pot=True, at=4, size=(1.1, 1.9, 1.05), beds=[('leaves_d$', 0, 0, 0, 1, 0)], trunk=('bark_d$', (1000, 380, 130)),
        levels=[level((5, 5), (6, 5), (6, 5), (3, 4)), level((4, 3), (4, 3), (4, 3), (3, 2)), level((3, 3), (3, 3), (3, 3), (1, 2))], up=.3, tint=(.95, 1, .85), grey=.06, trans=.5, centre=.45, shine=.7),
    'potted_pachira': dict(src='pachira_aquatica_01', part='_leaves', pot=True, at=1.98, size=(1.1, 1.62, 1.05), beds=[('leaves_c$', 0, 0, 0, 1, 0)], trunk=('bark_c$', (900, 340, 110)), vase=('potted_plant_01', (1300, 420, 250)), lift=.47,
        levels=[level((5, 5), (6, 5), (6, 5), (3, 4)), level((4, 3), (4, 3), (4, 3), (3, 2)), level((3, 3), (3, 3), (3, 3), (1, 2))], up=.3, tint=(.95, 1, .85), grey=.06, trans=.5, centre=.45, shine=.7),
}
GROUPS = [['anthurium'], ['calathea'], ['pachira', 'potted_pachira']]  # quem divide a folha de desenhos
ground.PROPS.update(SCANS)


def fetch():
    import ph
    ph.CACHE = CACHE
    for s in ('anthurium_botany_01', 'calathea_orbifolia_01', 'pachira_aquatica_01', 'potted_plant_01'):
        ph.model(s, '1k'); f = ph.files(s)
        for k, v in f.items():
            n = k.lower()
            if '2k' in v and any(t in n for t in ('alpha', 'opacity', 'diff', 'nor_gl', 'arm')): e = v['2k'].get('png' if 'alpha' in n else 'jpg') or v['2k']['png']; ph.get(e['url'], CACHE/'tex'/e['url'].rsplit('/', 1)[1])
    ph.tex('palm_tree_bark', '2k', ('c',))
    # Folhas fotografadas: hera do ambientCG e o pacote de 60 plantas do OpenGameArt. Só entram arquivos de imagem, pelo nome, sem pasta.
    for name, url in (('acg_LeafSet017', 'https://ambientcg.com/get?file=LeafSet017_2K-JPG.zip'), ('oga_60', 'https://opengameart.org/sites/default/files/60%20free%20plants.zip')):
        out = CACHE/name/'x'; out.mkdir(parents=True, exist_ok=True)
        with zipfile.ZipFile(ph.get(url, CACHE/name/'a.zip')) as z:
            for i in z.infolist():
                f = Path(i.filename).name
                if f.lower().endswith(('.png', '.jpg')) and not (out/f).exists(): (out/f).write_bytes(z.read(i))


# ---------------------------------------------------------------- peças opacas dos modelos (caule e vaso)
def solid(src, want, targets, shift, mat):
    """Peça do modelo em vários níveis, já deslocada."""
    from gltfio import Gltf, merge, parts, weld
    import props
    g = Gltf(CACHE/f'{src}@1k/{src}.gltf'); p = weld(merge(parts(g, lambda n: bool(re.search(want, n))))[0]); p.pos = (p.pos-np.array(shift)).astype(np.float32); out = []
    for idx, tan, _ in props.Simplifier().run(p.pos, p.nor, p.uv, p.idx, list(targets)):
        a, b, c, d, i = props.tangents(p, idx, tan.reshape(-1, 4)); out.append((part_of(a, b, c, i, mat), d))
    return out


def part_of(a, b, c, i, mat):
    from gltfio import Part
    return Part(a, b, c, i, mat)


def opaque(name, src, side, wood):
    """Cor, normal e máscara de uma peça opaca, em arquivo próprio."""
    from PIL import Image
    get = lambda k: Image.open(CACHE/f'tex/{src}_{k}_2k.jpg').convert('RGB').resize((side, side), Image.LANCZOS)
    get('diff').save(TEX/f'{name}_c.jpg', quality=93, subsampling=0); get('nor_gl').save(TEX/f'{name}_n.jpg', quality=93, subsampling=0)
    a = np.asarray(get('arm').resize((side//2, side//2), Image.BOX)); m = np.zeros((side//2, side//2, 4), np.uint8); m[..., 1] = a[..., 0]; m[..., 3] = 255-a[..., 1]; Image.fromarray(m, 'RGBA').save(TEX/f'{name}_m.png', optimize=True)
    e = dict(name=name, kind='opaque', color=[1, 1, 1, 1], metal=0, rough=1, cutoff=0, twoSided=False, leaf=False, bump=1, c=f'{name}_c.jpg', n=f'{name}_n.jpg', m=f'{name}_m.png')
    return {**e, 'wood': True} if wood else e


def stones(y, r, n, mat):
    """Tampa de cascalho do vaso: disco levemente abaulado sobre a foto das pedras."""
    c, R = np.array((.13, .13)), .115; p, u, t = [(0, y+.012, 0)], [c], []
    for i in range(n): a = 2*math.pi*i/n; p.append((r*math.cos(a), y, r*math.sin(a))); u.append(c+R*np.array((math.cos(a), math.sin(a)))); t.append((0, 1+(i+1) % n, 1+i))
    M = Mesh(); M.add(np.array(p), [UP]*len(p), u, t); return M.part(mat)


def pots(P):
    """O vaso de barro em três níveis, com o cascalho por cima da terra."""
    src, cuts = P['vase']; mat = opaque(f'{src}_pot', f'{src}_pot', 1024, False); out = []
    for (p, d), n in zip(solid(src, 'plant_01_pot$', cuts, (0, 0, 0), mat['name']), (20, 12, 7)): q, e = stones(P['lift']+.005, .205, n, mat['name']); out.append([(part_of(np.concatenate([p.pos, q.pos]), np.concatenate([p.nor, q.nor]), np.concatenate([p.uv, q.uv]), np.concatenate([p.idx, q.idx+len(p.pos)]).astype(np.uint32), mat['name']), np.concatenate([d, e]))])
    return out, [mat]


def scans(group):
    """Espécies do Poly Haven que dividem uma folha de desenhos."""
    P0 = SCANS[group[0]]; S = Source(P0['src'], P0.get('part', '')); made = {}
    for pid in group:
        P = SCANS[pid]; S.org = np.array((P.get('at', 0), 0, 0)); made[pid] = assemble(pid, S)
        for f in [*made[pid][0], *made[pid][1]]:
            f.c = f.c+UP*P.get('lift', 0)
            if getattr(f, 'pos', None) is not None: f.pos = f.pos+UP*P.get('lift', 0)
    used = {id(f.shape): f.shape for a, b in made.values() for f in [*a, *b]}.values(); name = f'{group[0]}_leaf'; A = Atlas(list(used), 1024); T = A.paint(name, P0); mats = {}
    for pid in group:
        P = SCANS[pid]; body = [[] for _ in P['levels']]; extra = []
        if 'vase' in P:
            body, extra = pots(P)
        if 'trunk' in P:
            want, cuts = P['trunk']; mat = mats.setdefault('trunk', opaque(f'{group[0]}_bark', f'{P["src"]}_bark', 1024, True)); extra.append(mat)
            for b, q in zip(body, solid(P['src'], want, cuts, (P['at'], -P.get('lift', 0), 0), mat['name'])): b.append(q)
        prims, last = [], None
        for n, L in enumerate(P['levels']):
            last = fit(pid, P, L, T, lambda g: build_level(pid, L, *made[pid], g, A), last); prims.append([*body[n], last[:2]])
        for q in prims: q[-1][0].mat = f'{group[0]}__leaf'
        save(pid, prims, [*extra, clip(group[0], P0.get('trans', .5))], P.get('big', False))


def fit(pid, P, L, T, make, first):
    """Primeiro nível como é; nos outros a folha cresce até tapar o mesmo que o primeiro."""
    size = P['size']
    if first is None: p = make(1.0); goal = covered([p[0]], [T], size); print(pid, 'LOD0 tapa', goal.round(2)); return *p, goal
    lo, hi, goal = .7, 2.6, first[2]
    for _ in range(6): mid = (lo+hi)/2; p = make(mid); got = covered([p[0]], [T], size); lo, hi = (mid, hi) if got.mean() < goal.mean() else (lo, mid)
    print(pid, 'folha x', round(mid, 2), 'tapa', got.round(2)); return *p, goal


def clip(name, trans, shine=.75): return dict(name=f'{name}__leaf', kind='clip', color=[1, 1, 1, 1], metal=0, rough=shine, cutoff=.4, twoSided=True, leaf=True, bump=1, trans=trans, c=f'{name}_leaf_a_c.png', n=f'{name}_leaf_n.jpg', m=f'{name}_leaf_m.png')


def save(pid, prims, mats, big=False):
    from gltfio import Writer
    w = Writer(); tris = []
    for n, l in enumerate(prims): w.node(f'{pid}_LOD{n}', w.mesh_t(f'{pid}_LOD{n}', l)); tris.append(sum(len(p.idx) for p, _ in l))
    w.save(MODELS/f'{pid}.glb'); q = np.concatenate([p.pos for p, _ in prims[0]]); lo, hi = q.min(0), q.max(0)
    e = dict(id=pid, size=[round(float(x), 3) for x in hi-lo], tris=tris, err=[0]*len(tris), src='tools/unity/art/tropical.py', tris0=max(tris[0], 501), big=big, leaf=True, materials=mats, order=[p.mat for p, _ in prims[0]])
    (MAN/f'{pid}.json').write_text(json.dumps(e), 'utf8'); print(pid, 'tris', tris, 'medida', e['size'], 'de', lo.round(2), 'a', hi.round(2), flush=True)


# ---------------------------------------------------------------- espécies montadas aqui
class Sheet:
    """Mesa de desenhos: cada folha ou casca fotografada entra em pé (pé embaixo, ponta em cima) numa célula própria. Faz o papel de Source."""
    def __init__(s, side=2048): s.side = side; s.col, s.alpha, s.nor, s.arm = np.full((side, side, 3), .2, np.float32), np.zeros((side, side), np.float32), np.zeros((side, side, 3), np.float32), np.ones((side, side, 3), np.float32); s.nor[..., 2] = 1; s.x = s.y = s.row = 4

    def add(s, rgb, a, relief=2.0, rough=.55, tube=False, ao=None):
        from scipy.ndimage import gaussian_filter
        from ground import Shape
        h, w = a.shape
        if s.x+w+4 > s.side: s.x, s.y, s.row = 4, s.y+s.row+8, 0
        assert s.y+h+4 <= s.side, 'mesa cheia'
        to = (slice(s.y, s.y+h), slice(s.x, s.x+w)); lum = rgb @ np.array((.3, .59, .11)); m = np.maximum(gaussian_filter((a > .5).astype(float), 6), 1e-3); fine = gaussian_filter(np.where(a > .5, lum, 0), 1.2)-gaussian_filter(np.where(a > .5, lum, 0), 6)/m
        gy, gx = np.gradient(np.where(gaussian_filter(a, 2) > .97, fine, 0)); s.col[to], s.alpha[to] = rgb, a; s.nor[to] = norm(np.stack([-gx*relief*8, gy*relief*8, np.ones_like(gx)], -1)); s.arm[to] = np.stack([np.ones_like(a) if ao is None else ao, np.clip(rough-fine*1.5, .2, 1), np.zeros_like(a)], -1)
        c = (s.x, s.y, w, h); x, y = s.x, s.y; s.x += w+8; s.row = max(s.row, h); uv = np.array([(x, y), (x+w, y), (x+w, y+h), (x, y+h)], float)/s.side; sh = Shape(s, uv, np.array([(0, 1, 2), (0, 2, 3)]), tube); sh.cell, sh.round = c, False
        return sh


def photo(name):
    from PIL import Image
    a = np.asarray(Image.open(CACHE/f'oga_60/x/plant_{name}.png').convert('RGBA'), np.float32)/255; return a[..., :3], a[..., 3]


def lift(rgb, a, base, tip, half, size, lens=False, inside=None):
    """Recorta uma folha da foto e a põe em pé: do pé `base` à ponta `tip`, `half` pixels para cada lado."""
    from scipy.ndimage import label, map_coordinates
    if inside: from PIL import Image, ImageDraw; m = Image.new('L', a.shape[::-1], 0); ImageDraw.Draw(m).polygon(inside, fill=1); a = a*np.asarray(m)
    w, h = size; b, d = np.array(base, float), np.array(tip, float)-base; side = np.array((-d[1], d[0]))/np.linalg.norm(d); t = 1.02-1.04*(np.arange(h)+.5)/h; u = ((np.arange(w)+.5)/w*2-1)*half
    p = b+d*t[:, None, None]+side*u[None, :, None]; get = lambda m: map_coordinates(m, [p[..., 1], p[..., 0]], order=1, mode='constant'); al = get(a)
    if lens: al = al*(np.abs(u)[None] < (half-3)*np.clip(4*np.clip(t, 0, 1)*(1-np.clip(t, 0, 1)), 0, 1)[:, None]**.55+4)
    lab, n = label(al > .5)
    if n > 1: big = 1+np.argmax([(lab == k+1).sum() for k in range(n)]); al = np.where((lab == big) | (lab == 0), al, 0)
    return np.stack([get(rgb[..., k]) for k in range(3)], -1), al


def tone(rgb, a, mean, keep=1.0, flat=0.0):
    """Leva a cor média ao alvo, guardando a variação da foto; `flat` tira brilho e sombra largos."""
    from scipy.ndimage import gaussian_filter
    m = a > .6; c = rgb.copy(); c[..., 2] = np.minimum(c[..., 2], c[..., 1]*.72); c = np.minimum(c, np.percentile(c[m], 97, axis=0))
    if flat: k = rgb.shape[1]/7; w = np.maximum(gaussian_filter(m.astype(float), k), 1e-3); l = (rgb @ np.array((.3, .59, .11))); c = c*(1+flat*((l[m].mean()/np.maximum(gaussian_filter(np.where(m, l, 0), k)/w, .02))-1))[..., None]
    c = c*(np.array(mean)/255/c[m].mean(0)); mid = np.array(mean)/255; c = np.clip(mid+(c-mid)*keep, 0, 1); c[..., 2] = np.minimum(c[..., 2], c[..., 1]*max(mean[2]/mean[1]*1.3, .5)); return c


def noise(h, w, cy, cx, seed):
    """Ruído suave de -1 a 1, com manchas de `cy` por `cx` pixels."""
    from scipy.ndimage import gaussian_filter
    n = gaussian_filter(np.random.default_rng(seed).standard_normal((h, w)), (cy, cx), mode='wrap'); return n/np.abs(n).max()


def blade(sh, p, d, L, W, droop=.6, fold=.2, roll=0.0, wave=0.0, seed=0, sag=None, cuts=12):
    """Folha no espaço: sai de `p` na direção `d`, pende com o peso e dobra na nervura. `W` é a largura inteira; `fold`, o quanto as metades sobem."""
    from ground import Piece
    x, y, w, h = sh.cell; N = sh.S.side; r = np.random.default_rng(seed); ph = r.uniform(0, 6.28, 2); cols = np.linspace(-1, 1, 7); d = norm(np.array(d, float)); c = [np.array(p, float)]; dirs = [d]
    for i in range(cuts): t = (i+1)/cuts; d = norm(d+np.array((0, -1.0, 0))*droop*(.35+1.3*t)/cuts); dirs.append(d); c.append(c[-1]+d*L/cuts)
    side0 = np.cross(dirs[0], UP); side0 = norm(side0) if np.linalg.norm(side0) > .15 else norm(np.cross(dirs[0], np.array((math.cos(ph[0]), 0, math.sin(ph[0]))))); pts, uv = [], []
    for i in range(cuts+1):
        t = i/cuts; D = dirs[i]; s = norm(side0-D*(side0 @ D)); n = np.cross(s, D); s, n = s*math.cos(roll)+n*math.sin(roll), n*math.cos(roll)-s*math.sin(roll); lift_ = fold if sag is None else fold*(1-t)+sag*t
        for v in cols: a = abs(v)*W/2; pts.append(c[i]+s*np.sign(v)*a*math.cos(lift_)+n*(a*math.sin(lift_)+wave*W*abs(v)*math.sin(t*9+ph[0 if v > 0 else 1]))); uv.append(((x+w/2+v*w/2)/N, (y+h-t*h)/N))
    pts, uv, k = np.array(pts), np.array(uv), len(cols); tri = np.array([q for i in range(cuts) for j in range(k-1) for q in ((i*k+j, i*k+j+1, (i+1)*k+j+1), (i*k+j, (i+1)*k+j+1, (i+1)*k+j))]); f = np.cross(pts[tri[:, 1]]-pts[tri[:, 0]], pts[tri[:, 2]]-pts[tri[:, 0]]); vn = np.zeros_like(pts)
    for j in range(3): np.add.at(vn, tri[:, j], f)
    return Piece(sh, uv[tri], pts[tri], norm(vn)[tri], N), c


def stalk(sh, line, r0, r1, bulk=False):
    from ground import Stem
    w = Stem(sh, np.array(line, float), np.linspace(r0, r1, len(line))); w.bulk = bulk; return w


def aim(yaw, pitch): return np.array((math.cos(yaw)*math.cos(pitch), math.sin(pitch), math.sin(yaw)*math.cos(pitch)))


def ribs(h, w, c0, c1, seed):
    """Caule liso de fibras finas ao comprido, de `c0` (embaixo) a `c1` (em cima); espelhado para fechar a volta sem emenda."""
    n = noise(h, w//2, 60, 1.2, seed)*.10+noise(h, w//2, 25, 14, seed+1)*.12; n = np.concatenate([n, n[:, ::-1]], 1); g = np.linspace(1, 0, h)[:, None, None]; return np.clip((np.array(c0)*g+np.array(c1)*(1-g))/255*(1+n[..., None]), 0, 1)


def banana(P):
    """Bananeira nova: pseudocaule de bainhas e nove folhas largas, umas inteiras, outras rasgadas pelo vento entre as nervuras."""
    S = Sheet(); r = np.random.default_rng(3); rgb, a = photo('31'); w, h = 400, 1240; q, al = lift(rgb, a, (517, 1392), (505, 76), 452, (w, h)); q = tone(q, al, (72, 98, 40), 1.0, .55); yy, xx = np.mgrid[0:h, 0:w]; across = np.abs(xx-w/2)/(w/2); leaves = []
    for k, tears in enumerate((3, 13)):
        cut, col = al.copy(), q.copy()
        for i in range(tears):
            side, t, deep = r.choice((-1, 1)), r.uniform(.12, .9), r.uniform(.1, .35) if r.random() < .75 else r.uniform(.5, .8); y0 = t*h; bend = (across-deep)*w*.28; gap = np.clip((across-deep)/(1-deep), 0, 1)**.8*r.uniform(5, 15)+1.5; on = (np.sign(xx-w/2) == side) & (across > deep) & (np.abs(yy-(y0-bend)) < gap+noise(h, w, 6, 6, 40+i+k*20)*1.5); cut[on] = 0
            near = (np.sign(xx-w/2) == side) & (across > deep) & (np.abs(yy-(y0-bend)) < gap+5); col[near] = col[near]*.55+np.array((120, 98, 48))/255*.45
        edge = np.clip((noise(h, w, 30, 10, 70+k)*.5+across-1.02+.5*(1-al))*6, 0, 1)*(k*.6+.3); col = col*(1-edge[..., None])+np.array((128, 104, 52))/255*edge[..., None]; leaves.append(S.add(np.clip(col, 0, 1), cut, 2.4, .5))
    dry = lift(rgb, a, (517, 1392), (505, 76), 452, (200, 620)); dead = S.add(tone(dry[0], dry[1], (104, 84, 54), .7, .7)*(1+noise(620, 200, 40, 6, 5)*.35)[..., None], np.where(noise(620, 200, 5, 26, 9) < -.42, 0, dry[1]), 3, .85)
    # Pseudocaule: bainhas sobrepostas, verde com manchas escuras e palha seca embaixo.
    c = ribs(900, 260, (92, 88, 52), (92, 110, 56), 2); spots = np.clip(noise(900, 260, 26, 9, 7)*3.2-.9, 0, 1)[..., None]*.6; c = c*(1-spots)+np.array((58, 44, 30))/255*spots; straw = np.clip(noise(900, 260, 90, 7, 8)*2.5+np.linspace(-1.3, 1.1, 900)[:, None], 0, 1)[..., None]*.75; c = c*(1-straw)+np.array((112, 92, 62))/255*straw*(1+noise(900, 260, 50, 1.2, 9)*.3)[..., None]; trunk = S.add(np.clip(c, 0, 1), np.ones(c.shape[:2]), 3, .7, True); stem = S.add(ribs(500, 60, (120, 132, 62), (132, 142, 70), 11), np.ones((500, 60)), 1.5, .5, True)
    F, W = [], []; H = 1.55; spine = [np.array((.05*math.sin(t*2.2), H*t, .04*t*t)) for t in np.linspace(0, 1, 7)]; spine[0] = spine[0]-UP*.03; W.append(stalk(trunk, spine, .115, .062, True)); top = spine[-1]
    for i, (pitch, L, droop) in enumerate(((86, 1.25, .12), (74, 1.75, .55), (64, 1.95, 1.0), (55, 1.95, 1.25), (48, 1.9, 1.4), (40, 1.85, 1.55), (32, 1.75, 1.55), (24, 1.65, 1.5), (12, 1.45, 1.35))):
        yaw = i*2.399963+.6; d = aim(yaw, math.radians(pitch)); p = top-UP*.038*i; foot = [p-UP*.25-d*.02, p+d*.02, p+d*.2, p+d*.38]; W.append(stalk(stem, foot, .030, .015)); f, line = blade(leaves[int(i in (2, 4, 6, 7, 9))], foot[-1]-d*.02, d, L, L*(.27 if i == 0 else .315), droop, .5 if i == 0 else .3, r.uniform(-.25, .25), .05, i, -.35 if i > 1 else .2); F.append(f)
    for yaw, L in ((2.0, 1.15), (4.6, .95)): p = top-UP*.36; d = aim(yaw, -.15); foot = [p, p+d*.07, p+d*.13-UP*.06]; W.append(stalk(stem, foot, .016, .01)); F.append(blade(dead, foot[-1], aim(yaw, -1.15), L, .2, .5, .9, .3, .08, 30+int(L*10), 1.1)[0])
    # Broto ao pé, como em toda touceira.
    q = np.array((.24, -.03, .16)); W.append(stalk(trunk, [q, q+np.array((.03, .3, .02)), q+np.array((.07, .55, .05))], .045, .022, True)); e = W[-1].c[-1]
    for i, (yaw, pitch, L, droop) in enumerate(((.5, 78, .75, .4), (2.6, 62, .8, .9), (4.9, 55, .7, 1.1))): d = aim(yaw, math.radians(pitch)); foot = [e-UP*.08, e+d*.05, e+d*.14]; W.append(stalk(stem, foot, .012, .007)); F.append(blade(leaves[0], foot[-1], d, L, L*.3, droop, .35, .1, .05, 50+i, -.1)[0])
    return S, F, W


def crown(shapes, foot, top, n, L, W, up, down, seed, droop=1.0, petiole=(.45, .022, .012), double=True, fold=.35):
    """Copa de palmeira: folhas em espiral, das novas em pé às velhas pendentes."""
    r = np.random.default_rng(seed); F, B = [], []
    for i in range(n):
        k = i/(n-1); yaw = i*2.399963+r.uniform(-.15, .15); pitch = math.radians(up+(down-up)*k**.8+r.uniform(-5, 5)); d = aim(yaw, pitch); l = L*(.72+.28*math.sin(min(k*2.6+.35, 1.57)))*r.uniform(.93, 1.06); p = top-UP*.012*i*(L/2.5); a, r0, r1 = petiole; q = p+d*a*l/L; B.append(stalk(foot, [p-d*.03, (p+q)/2, q], r0, r1)); s = r.integers(1000)
        for m in range(2 if double else 1): F.append(blade(shapes[(i+m) % len(shapes)], q-d*.03, d, l*(1-.03*m), W*l/L*(1-.12*m), droop*(.7+.6*k)+m*.05, fold+m*.45, r.uniform(-.2, .2), .02, s, .05+m*.35-.25*k)[0])
    return F, B


def palm(P):
    """Palmeira alta de folha em pena: a pena é foto; o tronco, casca de palmeira com os anéis das folhas caídas."""
    from PIL import Image
    S = Sheet(); rgb, a = photo('39'); q, al = lift(rgb, a, (300, 1672), (420, 70), 500, (620, 1200)); A = S.add(tone(q, al, (60, 80, 36), .95), al, 1.5, .55); B = S.add(tone(q, al, (72, 84, 38), .95)[:, ::-1], al[:, ::-1], 1.5, .6)
    # A foto fecha dos quatro lados: três anéis inteiros, atravessando a emenda de cima, cabem num gomo do tronco sem espelhar.
    im = Image.open(CACHE/'tex/palm_tree_bark_c_2k.jpg').convert('RGB'); full = np.concatenate([np.asarray(im)]*2)[3514:4751]; c = np.asarray(Image.fromarray(full).resize((300, 500), Image.LANCZOS), np.float32)/255; c = np.clip((c-c.mean((0, 1)))*1.25+c.mean((0, 1)), 0, 1)*np.array((.70, .64, .54)); bark = S.add(c, np.ones(c.shape[:2]), 4, .85, True); foot = S.add(ribs(400, 60, (104, 92, 52), (112, 116, 56), 21), np.ones((400, 60)), 2, .6, True); husk = S.add(ribs(300, 200, (84, 66, 44), (118, 98, 62), 31)*(1+noise(300, 200, 30, 2, 4)*.4)[..., None], np.ones((300, 200)), 4, .9, True)
    H = 4.3; spine = lambda t: np.array((.38*t*t-.05*t, H*t, .16*math.sin(t*2.4))); rad = lambda t: .125+.075*math.exp(-t*H/.28)-.03*t; W = []; n = 8
    for i in range(n): t = np.linspace(i/n, (i+1)/n, 5); W.append(stalk(bark, [spine(x)-UP*(.04 if x == 0 else 0) for x in t], 0, 0, True)); W[-1].r = np.array([rad(x) for x in t])
    top = spine(1); W.append(stalk(husk, [top-UP*.12, top+UP*.12, top+UP*.42], .125, .05, True)); r = np.random.default_rng(8)
    for i in range(12): yaw = i*2.399963; d = aim(yaw, r.uniform(.5, .9)); p = top+UP*(.02+.02*i)+d*.07; W.append(stalk(foot, [p-d*.05, p+d*.09, p+d*r.uniform(.16, .3)], .034, .015))
    F, B = crown([A, B], foot, top+UP*.40, 24, 2.45, 1.25, 80, -32, 5, 1.15, (.38, .024, .013)); return S, F, W+B


def leaflets(S):
    """As folhinhas da folha da camedórea, uma a uma: sem a haste do meio, cada uma é uma ilha na foto. Devolve [(desenho, altura na haste, lado, ângulo, comprimento, largura)]."""
    from scipy.ndimage import label
    rgb, a = photo('02'); h, w = a.shape; axis = lambda y: np.interp(y, (60, 300, 700, 1316), (571, 565, 543, 566)); yy, xx = np.mgrid[0:h, 0:w]; off = xx-axis(yy); m = (a > .5) & (np.abs(off) > 9); lab, n = label(m); out = []
    for k in range(1, n+1):
        ys, xs = np.nonzero(lab == k)
        if len(ys) < 2500: continue
        p = np.stack([xs, ys], 1).astype(float); o = np.abs(xs-axis(ys)); side = np.sign((xs-axis(ys)).mean()); base = p[o < np.percentile(o, 3)].mean(0); far = p[np.argmax(((p-base)**2).sum(1))]; d = far-base; L = np.linalg.norm(d); half = np.abs((p-base) @ np.array((-d[1], d[0]))/L).max()+4
        s = .8; al = np.where(lab == k, a, 0); q, al = lift(rgb, al, base-d*.02, far, half, (max(int(half*2*s), 24), int(L*s))); out.append((S.add(tone(q, al, (66, 90, 36), .9, .35), al, 1.5, .5), np.clip((1155-base[1])/818, 0, 1), side, math.atan2(-d[1], abs(d[0])), L/900, 2*half/900))
    return out


def frond(G, foot, p, d, L, droop, seed, F, W, petiole):
    """Uma folha de camedórea: haste arqueada e folhinhas dos dois lados."""
    r = np.random.default_rng(seed); d = norm(d); c = [np.array(p, float)]; dirs = [d]; n = 14; whole = L+petiole
    for i in range(n): d = norm(d-UP*droop*(.3+1.4*i/n)/n); c.append(c[-1]+d*whole/n); dirs.append(d)
    c, dirs = np.array(c), np.array(dirs); W.append(stalk(foot, c, .0075, .002)); s0 = norm(np.cross(dirs[0], UP)+1e-6)
    at = lambda v, t: np.array([np.interp(t, np.linspace(0, 1, n+1), v[:, j]) for j in range(3)])
    for sh, t, side, ang, l, w in G:
        u = (petiole+t*L)/whole; D = norm(at(dirs, u)); s = norm(s0-D*(s0 @ D)); N = np.cross(s, D); a = ang*.85+.12; F.append(blade(sh, at(c, u), D*math.sin(a)+s*side*math.cos(a)+N*r.uniform(.1, .4), l*L*1.05, w*L*1.05, r.uniform(.5, .9), .15, r.uniform(-.15, .15), .02, int(r.integers(9999)), 0, 6)[0])


def palm_low(P):
    """Palmeira de moita: hastes que saem do chão, folhinha por folhinha."""
    S = Sheet(); G = leaflets(S); foot = S.add(ribs(500, 60, (96, 108, 50), (86, 112, 44), 51), np.ones((500, 60)), 1.5, .5, True); r = np.random.default_rng(P.get('seed', 12)); F, W = [], []; n, L = P['fronds']; y = P.get('lift', 0)
    for i in range(n): k = i/(n-1); yaw = i*2.399963; d = aim(yaw, math.radians(84-40*k+r.uniform(-4, 4))); a = .02+.09*math.sqrt(k); p = np.array((math.cos(yaw)*a, y-.02, math.sin(yaw)*a)); l = L*r.uniform(.85, 1.1)*(1-.12*k); frond(G, foot, p, d, l, 1.0+.5*k, i+5, F, W, l*(.62-.3*k))
    return S, F, W


STALKS = (((602, 1072), (312, 1036), 34), ((610, 1086), (300, 1212), 36), ((440, 850), (105, 778), 36), ((470, 875), (195, 947), 36), ((685, 440), (958, 62), 48), ((665, 362), (526, 68), 38), ((455, 452), (360, 118), 34), ((632, 1108), (531, 1352), 26))  # folhas soltas na foto do bambu: pé, ponta, meia largura


FANS = ([(690, 462), (640, 412), (450, 238), (452, 212), (500, 240), (565, 262), (606, 300), (516, 62), (532, 56), (604, 170), (664, 300), (690, 100), (700, 8), (772, 8), (768, 100), (724, 330), (956, 50), (968, 70), (805, 330), (704, 445)],
    [(732, 1066), (655, 1130), (538, 1362), (520, 1352), (588, 1152), (430, 1216), (292, 1222), (298, 1200), (415, 1106), (302, 1046), (308, 1012), (480, 1018), (540, 1030), (358, 968), (368, 954), (560, 984), (665, 1040)])  # contorno de dois leques na mesma foto


def bamboo(P):
    """Touceira de bambu: colmos com nós, ramos finos nos nós de cima e folhas uma a uma."""
    S = Sheet(); r = np.random.default_rng(6); rgb, a = photo('28'); G = []
    for i, (b, t, half) in enumerate(STALKS): L = math.dist(b, t); q, al = lift(rgb, a, b, t, half, (int(half*2*.9), int(L*.9)), True); G.append((S.add(tone(q, al, (66, 92, 38) if i % 4 else (92, 98, 46), .85, .4), al, 1.5, .55), 2*half/L))
    fans = []
    for (b, t, half), ring_ in zip((((686, 456), (650, 10), 305), ((716, 1100), (290, 1080), 270)), FANS): L = math.dist(b, t); q, al = lift(rgb, a, b, t, half, (int(half*2*.8), int(L*.8*1.04)), False, ring_); fans.append((S.add(tone(q, al, (62, 88, 36), .85, .4), al, 1.5, .55), 2*half/L))
    # Quatro gomos por trecho: verde com fibra fina, anel do nó escuro e pó claro logo abaixo.
    h, w = 1000, 120; c = ribs(h, w, (76, 92, 42), (86, 102, 46), 61); g = ((np.arange(h)+.5)/h*4) % 1; ring_ = np.exp(-((g-.5)/.012)**2)*.6; pale = np.exp(-np.clip(g-.5, 0, 1)/.05)*(g > .5)*.55; lip = np.exp(-((g-.475)/.012)**2)*.35
    c = c*(1-pale[:, None, None])+np.array((152, 156, 122))/255*pale[:, None, None]; c = c*(1-ring_[:, None, None]*.8)+lip[:, None, None]*np.array((.3, .28, .16)); aged = np.clip(noise(h, w, 90, 20, 63)*2-.6, 0, 1)[..., None]*.5; c = c*(1-aged)+np.array((134, 124, 66))/255*aged; culm = S.add(np.clip(c, 0, 1), np.ones((h, w)), 3, .4, True); twig = S.add(ribs(400, 40, (106, 104, 54), (92, 104, 46), 71), np.ones((400, 40)), 1, .6, True); F, W = [], []
    for i in range(P['culms']):
        yaw = i*2.399963; d = .05+.27*math.sqrt(i/P['culms']); H = r.uniform(3.5, 5.0); lean = r.uniform(.02, .09)*(1+d*2); foot = np.array((math.cos(yaw)*d, -.03, math.sin(yaw)*d)); out = np.array((math.cos(yaw+r.uniform(-.5, .5)), 0, math.sin(yaw+r.uniform(-.5, .5)))); line = lambda t, H=H, lean=lean, foot=foot, out=out: foot+UP*H*(t-.10*t**4)+out*H*(lean*t+.24*t**3.4); r0 = r.uniform(.019, .028); n = 4
        for k in range(n): t = np.linspace(k/n, (k+1)/n, 5); W.append(stalk(culm, [line(x) for x in t], r0*(1-.82*t[0]**1.6), r0*(1-.82*t[-1]**1.6), True))
        for j in range(5, 17):
            t = j/16-.03; p = line(min(t, 1)); turn_ = yaw+j*2.4+r.uniform(-.4, .4)
            for m in range(1 if j < 9 else 2 if j < 16 else 1):
                l = r.uniform(.45, .8)*(1.15-.5*t); q = aim(turn_+m*2.2, r.uniform(.35, .95)); w = [p]; e = q
                for x in range(6): e = norm(e-UP*.13); w.append(w[-1]+e*l/6)
                w = np.array(w); W.append(stalk(twig, w, .0034, .0012)); count = 7
                for x in range(count):
                    u = .25+.75*(x+.5)/count; at = np.array([np.interp(u, np.linspace(0, 1, 7), w[:, z]) for z in range(3)]); D = norm(w[min(int(u*6)+1, 6)]-w[max(int(u*6)-1, 0)]); s = norm(np.cross(D, UP)); fan = x % 7 in (1, 3, 5, 6); sh, ratio = fans[r.integers(2)] if fan else G[r.integers(len(G))]; big = r.uniform(.26, .36) if fan else r.uniform(.16, .24); F.append(blade(sh, at-D*.02, D*(1.3 if x == 6 else .7)+s*(1 if x % 2 else -1)*r.uniform(.4, .8)*(x < 6)+UP*r.uniform(-.35, .1), big, big*ratio, r.uniform(.5, 1.1), .3 if fan else .15, r.uniform(-.7, .7), 0, int(r.integers(9999)), None, 4)[0])
    return S, F, W


IVY = (('017', ((460, 1276), (440, 740), 350)), ('017', ((456, 650), (480, 30), 350)), ('017', ((1498, 588), (1480, 105), 270)), ('017', ((490, 1930), (464, 1390), 400)), ('017', ((1552, 1206), (1495, 790), 300)))  # pé, ponta, meia largura, na foto de 2048


def ivy_leaves(S):
    from PIL import Image
    out = []
    for i, (s, (b, t, half)) in enumerate(IVY):
        f = CACHE/f'acg_LeafSet{s}/x/LeafSet{s}_2K-JPG'; rgb, a = np.asarray(Image.open(f'{f}_Color.jpg').convert('RGB'), np.float32)/255, np.asarray(Image.open(f'{f}_Opacity.jpg').convert('L'), np.float32)/255; L = math.dist(b, t); b = np.array(b)+(np.array(b)-t)*.09
        q, al = lift(rgb, a, b, t, half, (int(half*2*.62), int(L*1.09*.62))); out.append((S.add(tone(q, al, ((58, 78, 34), (52, 72, 34), (72, 92, 38), (50, 70, 34), (66, 88, 40))[i], .8, .3), al, 1.4, .5), 2*half/(L*1.09)))
    return out


def ivy_wall(P):
    """Hera presa à parede (plano z = 0, crescendo para +z): ramos que sobem e se abrem, folhas sobrepostas como telha."""
    S = Sheet(); G = ivy_leaves(S); twig = S.add(ribs(400, 40, (74, 56, 38), (84, 74, 44), 81), np.ones((400, 40)), 2, .8, True); r = np.random.default_rng(17); F, W = [], []; w, h = P['size'][:2]
    for i in range(P['strands']):
        x = r.uniform(-.38, .38)*w; y = -.02 if i < P['strands']*.62 else r.uniform(.2, .55)*h; a = math.pi/2+r.uniform(-.5, .5); reach = r.uniform(.55, 1.12)*(1-.55*(abs(x)/(w/2))**2)*h; line = [np.array((x, y, .012))]; step = .055
        while len(line)*step < reach and abs(x) < w/2-.05 and y < h-.05: a += r.normal(0, .22)+(math.pi/2-a)*.06; x += math.cos(a)*step; y += max(math.sin(a), -.2)*step; line.append(np.array((x, y, .012+.02*r.random())))
        if len(line) < 5: continue
        W.append(stalk(twig, line, .006 if i % 4 else .010, .002))
        for j, p in enumerate(line[1:]):
            for m in range(2 if j % 3 else 1): sh, ratio = G[int(r.choice(5, p=(.26, .22, .2, .16, .16)))]; big = r.uniform(.055, .105)*(1.1-.35*j/len(line)); s = 1 if (j+m) % 2 else -1; q = p+np.array((s*r.uniform(.01, .06), r.uniform(-.03, .04), r.uniform(.02, .085))); F.append(blade(sh, q, (s*r.uniform(.1, .9), -r.uniform(.35, 1), r.uniform(.05, .55)), big, big*ratio, .3, .22, r.uniform(-.35, .35), 0, int(r.integers(9999)), None, 4)[0])
    for f in F:
        if (np.cross(f.pos[:, 1]-f.pos[:, 0], f.pos[:, 2]-f.pos[:, 0]).sum(0))[2] < 0: f.nor = -f.nor
        f.pos[..., 2] = np.maximum(f.pos[..., 2], .006); f.c = f.pos.mean((0, 1))
    return S, F, W


def ivy_hang(P):
    """Hera pendente de cesto ou beiral: a borda fica no alto da caixa e os ramos caem em volta."""
    S = Sheet(); G = ivy_leaves(S); twig = S.add(ribs(400, 40, (80, 66, 40), (84, 88, 44), 81), np.ones((400, 40)), 2, .8, True); r = np.random.default_rng(23); F, W = [], []; top = P['size'][1]-.10
    for i in range(P['strands']):
        yaw = i*2.399963; drop = r.uniform(.25, 1)*(top-.03) if i % 5 else .1; e = aim(yaw, r.uniform(.3, .8)); p = np.array((math.cos(yaw)*.05, top-.03, math.sin(yaw)*.05)); line = [p]; k = 0
        while line[-1][1] > top-drop and k < 40: e = norm(e-UP*(.30 if k < 5 else .5)+np.array((r.normal(0, .12), 0, r.normal(0, .12)))); line.append(line[-1]+e*.045); k += 1
        if len(line) < 4: continue
        W.append(stalk(twig, line, .0035, .0015)); line = np.array(line)
        for j in range(1, len(line)):
            for m in range(2 if j < 7 else 1): sh, ratio = G[int(r.integers(5))]; big = r.uniform(.05, .085)*(1.1-.4*j/len(line)); D = norm(line[j]-line[j-1]); s = norm(np.cross(D, aim(yaw, .3))); out = aim(yaw+r.uniform(-.6, .6), .15); F.append(blade(sh, line[j]+out*.012, out*r.uniform(.35, .9)+s*(1 if (j+m) % 2 else -1)*r.uniform(.3, .8)-UP*r.uniform(.2, .8)+UP*(.7 if j < 4 else 0), big, big*ratio, .4, .2, r.uniform(-.3, .3), 0, int(r.integers(9999)), None, 4)[0])
    return S, F, W


OWN = {
    'banana': dict(make=banana, size=(2.9, 3.2, 2.9), levels=[level((9, 5), (11, 5), (8, 5), (6, 5)), level((7, 3), (7, 3), (5, 3), (4, 3)), level((5, 3), (5, 3), (4, 3), (3, 2))], bulk=((10, 5), (7, 3), (5, 2)), up=.2, tint=(1, 1, 1), trans=.6, centre=.45, shine=.8),
    'palm': dict(make=palm, size=(5, 6.4, 5), big=True, levels=[level((11, 3), (11, 3), (6, 3), (4, 3)), level((6, 3), (6, 3), (4, 3), (3, 2)), level((4, 2), (4, 2), (3, 2), (1, 2), keep=.6)], bulk=((10, 3), (7, 2), (4, 2)), up=.35, tint=(1, 1, 1), trans=.45, centre=.72, shine=.6),
    'palm_low': dict(make=palm_low, size=(1.9, 1.6, 1.9), fronds=(20, .92), levels=[level((4, 3), (4, 3), (4, 3), (3, 6)), level((3, 2), (3, 2), (3, 2), (3, 4)), level((2, 2), (2, 2), (2, 2), (1, 3), keep=.9)], up=.3, tint=(1, 1, 1), trans=.5, centre=.3, shine=.7),
    'potted_palm': dict(make=palm_low, size=(1.5, 1.9, 1.5), fronds=(15, .74), seed=31, lift=.47, vase=('potted_plant_01', (1300, 420, 250)), levels=[level((4, 3), (4, 3), (4, 3), (3, 6)), level((3, 2), (3, 2), (3, 2), (3, 4)), level((2, 2), (2, 2), (2, 2), (1, 3), keep=.9)], up=.3, tint=(1, 1, 1), trans=.5, centre=.4, shine=.7),
    'bamboo': dict(make=bamboo, size=(3, 4.7, 3), big=True, culms=9, levels=[level((2, 3), (2, 3), (2, 3), (3, 3)), level((2, 2), (2, 2), (2, 2), (1, 2)), level((2, 2), (2, 2), (2, 2), (1, 2), keep=.42, thin=.004)], bulk=((7, 3), (5, 3), (3, 2)), up=.45, tint=(1, 1, 1), trans=.55, centre=.5, shine=.6),
    'ivy_wall': dict(make=ivy_wall, size=(1.8, 2.3, .16), strands=26, aim=(0, 0, -4), levels=[level((2, 3), (2, 3), (2, 3), (3, 6)), level((2, 2), (2, 2), (2, 2), (1, 5), keep=.8), level((2, 2), (2, 2), (2, 2), (1, 4), keep=.36, thin=.0045)], up=.25, tint=(1, 1, 1), trans=.35, centre=.4, shine=.7),
    'ivy_hang': dict(make=ivy_hang, size=(.7, .8, .7), strands=20, levels=[level((3, 3), (3, 3), (3, 3), (3, 5)), level((2, 2), (2, 2), (2, 2), (1, 5)), level((2, 2), (2, 2), (2, 2), (1, 2), keep=.45, thin=1)], up=.3, tint=(1, 1, 1), trans=.45, centre=.75, shine=.7),
}
SHARE = [['banana'], ['palm'], ['palm_low', 'potted_palm'], ['bamboo'], ['ivy_wall', 'ivy_hang']]; ALIAS = {'ivy_wall': 'ivy'}
for P in OWN.values():
    for L, b in zip(P['levels'], P.get('bulk', (None,)*3)): L['bulk'] = b
ground.PROPS.update(OWN)


def grown(group):
    """Espécies daqui. Quem divide a folha de desenhos usa os mesmos desenhos, na mesma ordem."""
    name = ALIAS.get(group[0], group[0]); A = T = first = None
    for pid in group:
        P = OWN[pid]; S, leaves, stems = P['make'](P); used = list({id(f.shape): f.shape for f in [*leaves, *stems]}.values())
        if A is None:
            for f in leaves:
                for Q in (OWN[g] for g in group):
                    for L in Q['levels']:
                        for n in ('short', 'long', 'round'): f.shape.strip(*L[n])
            A = Atlas(used, 1024); T = A.paint(f'{name}_leaf', P); first = {h.cell: h for h in used}
        else:
            for f in [*leaves, *stems]: f.shape = first[f.shape.cell]
        print(pid, 'folhas', len(leaves), 'caules', len(stems)); q = np.concatenate([f.pos.reshape(-1, 3) for f in leaves]+[w.c for w in stems]); mid = (q.min(0)+q.max(0))/2*(0 if 'vase' in P else 1)
        if group[0] != 'ivy_wall' or pid != 'ivy_wall':
            for f in leaves: f.pos = f.pos-mid*(1, 0, 1); f.c = f.pos.mean((0, 1))
            for w in stems: w.c = w.c-mid*(1, 0, 1)
        P['size'] = tuple(np.ptp(q, axis=0)); body, extra = pots(P) if 'vase' in P else ([[] for _ in P['levels']], []); prims, last = [], None
        for n, L in enumerate(P['levels']): last = fit(pid, P, L, T, lambda g: build_level(pid, L, leaves, stems, g, A), last); last[0].mat = f'{name}__leaf'; prims.append([*body[n], last[:2]])
        save(pid, prims, [*extra, clip(name, OWN[group[0]]['trans'])], P.get('big', False))


def build(only):
    for g in GROUPS:
        if not only or set(g) & set(only): scans(g)
    for g in SHARE:
        if not only or set(g) & set(only): grown(g)


if __name__ == '__main__':
    {'fetch': fetch, 'build': lambda: build(sys.argv[2:])}[sys.argv[1]]()
