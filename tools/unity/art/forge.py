"""Oficina de objetos feitos à mão: malha de peças simples, uma folha de textura por objeto, desgaste e prévia. Só NumPy, sem Blender.
Cada peça devolve suas faces em painéis medidos em metros; a mesma peça em outro nível de detalhe cai no mesmo lugar da folha.
Coordenadas do jogo: Y para cima, frente em +Z, +X à direita de quem olha de frente."""
import json, math, zlib
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import distance_transform_edt, gaussian_filter, map_coordinates

ROOT = Path(__file__).resolve().parents[3]
ART = ROOT/'deadlock/Assets/Deadlock/Art'
MODELS, TEX, MAN, CACHE = ART/'Models/Props', ART/'Textures/Props', ART/'Manifest/props', ROOT/'tools/_cache'


def unit(v): return v/np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)
def smooth(a, b, x): t = np.clip((x-a)/(b-a), 0, 1); return t*t*(3-2*t)
def rgb(h): return np.array([(h >> 16) & 255, (h >> 8) & 255, h & 255], np.float32)/255
def seed(s): return zlib.crc32(str(s).encode())


def spin(rx=0, ry=0, rz=0, at=(0, 0, 0), k=1.0):
    """Gira em graus (Z, depois X, depois Y) e leva para `at`."""
    a, b, c = np.radians((rx, ry, rz)); X = np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]]); Y = np.array([[math.cos(b), 0, math.sin(b)], [0, 1, 0], [-math.sin(b), 0, math.cos(b)]]); Z = np.array([[math.cos(c), -math.sin(c), 0], [math.sin(c), math.cos(c), 0], [0, 0, 1]])
    M = (Y@X@Z*k).T; o = np.array(at, float); return lambda p: p@M+o


def curve(pts, n):
    """Catmull-Rom pelos pontos, com n trechos por vão."""
    p = np.array(pts, float); q = np.vstack([2*p[0]-p[1], p, 2*p[-1]-p[-2]]); out = []
    for i in range(1, len(q)-2):
        for t in np.arange(n)/n: a, b, c, d = q[i-1:i+3]; out.append(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
    return np.array([*out, p[-1]])


# ---------------------------------------------------------------- malha
class Chart:
    def __init__(s, key, w, h, den, edge, paint): s.key, s.w, s.h, s.den, s.edge, s.paint, s.tris = key, w, h, den, edge, paint, []


class Build:
    """Um nível de detalhe. `charts` passa de um nível para o outro: só o primeiro define a folha."""
    def __init__(s, lod, charts): s.lod, s.charts, s.sub, s.stack, s.node, s.turn = lod, charts, {}, [], '', 0

    def n(s, *by): return by[min(s.lod, len(by)-1)]

    def move(s, f):
        B = s
        class On:
            def __enter__(_): B.stack.append(f)
            def __exit__(_, *a): B.stack.pop()
        return On()

    def place(s, p, n):
        for f in reversed(s.stack):
            e = 1e-4; J = np.stack([(f(p+e*np.eye(3)[i])-f(p-e*np.eye(3)[i]))/(2*e) for i in range(3)], 1)  # linha i: derivada no eixo i
            C = np.stack([np.cross(J[:, 1], J[:, 2]), np.cross(J[:, 2], J[:, 0]), np.cross(J[:, 0], J[:, 1])], 1); n = unit(np.einsum('ij,ijk->ik', n, C)); p = f(p)
        return p, n

    def patch(s, key, P, N, U, T, w, h, paint, den=1.0, edge=(1, 1, 1, 1), sub='body', skip=None, more=False, at=(0, 0)):
        """Grade de pontos P[linha, coluna]; U e T em metros dentro do painel (direita e para cima)."""
        nv, nu = P.shape[:2]; p, n = s.place(P.reshape(-1, 3).astype(float), N.reshape(-1, 3).astype(float)); st = np.stack([np.broadcast_to(U, (nv, nu)) if np.ndim(U) == 1 else U, np.broadcast_to(np.asarray(T)[:, None], (nv, nu)) if np.ndim(T) == 1 else T], -1).reshape(-1, 2)+np.array(at)
        i, j = np.meshgrid(np.arange(nv-1), np.arange(nu-1), indexing='ij'); ok = np.ones(i.shape, bool)
        if skip is not None:
            for a, b in skip: ok[a, b] = False
        i, j = i[ok], j[ok]; a, b, c, d = i*nu+j, i*nu+j+1, (i+1)*nu+j+1, (i+1)*nu+j; idx = np.concatenate([np.stack([a, b, c], 1), np.stack([a, c, d], 1)])
        q = p[idx]; idx = idx[np.linalg.norm(np.cross(q[:, 1]-q[:, 0], q[:, 2]-q[:, 0]), axis=1) > 1e-10]
        if key not in s.charts: s.charts[key] = Chart(key, w, h, den, edge, paint); s.charts[key].tris.append((p, n, st, idx)); s.charts[key].lod = s.lod
        elif more and s.charts[key].lod == s.lod: s.charts[key].tris.append((p, n, st, idx))
        s.sub.setdefault((s.node, sub), []).append((key, p, n, st, idx))

    FACES = {'X': ((0, 0, -1), (0, 1, 0), (1, 0, 0)), 'x': ((0, 0, 1), (0, 1, 0), (-1, 0, 0)), 'Y': ((1, 0, 0), (0, 0, -1), (0, 1, 0)), 'y': ((1, 0, 0), (0, 0, 1), (0, -1, 0)), 'Z': ((1, 0, 0), (0, 1, 0), (0, 0, 1)), 'z': ((-1, 0, 0), (0, 1, 0), (0, 0, -1))}

    def box(s, key, c, size, paint, r=.004, faces='XxYyZz', den=1.0, upto=2, round_to=0, hole=None, cut='Zz', sub='body', dens={}, grid=1):
        """Caixa de quinas arredondadas. Maiúscula é o lado positivo. hole=(x0, y0, x1, y1): vão que atravessa em Z."""
        if s.lod > upto: return
        c, size = np.array(c, float), np.array(size, float); rr = min(r, size.min()/2*.98) if s.lod <= round_to else 0
        for f in faces:
            u, t, n = (np.array(v, float) for v in s.FACES[f]); a, b, k = (abs(v@size)/2 for v in (u, t, n)); m1, m2 = .293*rr, .423*rr
            def lines(half):
                inner = np.linspace(-half+rr, half-rr, grid+1); return np.r_[-half, inner, half] if rr else np.linspace(-half, half, grid+1)
            x, y = lines(a), lines(b); out = None
            if hole is not None and f in cut:
                hx, hy = sorted(((hole[0]-c[0])*u[0], (hole[2]-c[0])*u[0])), (hole[1]-c[1], hole[3]-c[1]); x, y = np.unique(np.r_[x, hx]), np.unique(np.r_[y, hy]); out = [(i, j) for i in range(len(y)-1) for j in range(len(x)-1) if hx[0]-1e-6 <= x[j] and x[j+1] <= hx[1]+1e-6 and hy[0]-1e-6 <= y[i] and y[i+1] <= hy[1]+1e-6]
            X, Y = np.meshgrid(x, y); ex, ey = np.isclose(np.abs(X), a) & (rr > 0), np.isclose(np.abs(Y), b) & (rr > 0); both = ex & ey; d = np.where(both, m2, np.where(ex | ey, m1, 0))
            px, py = X-np.sign(X)*np.where(ex, d, 0), Y-np.sign(Y)*np.where(ey, d, 0); P = c+px[..., None]*u+py[..., None]*t+(k-d)[..., None]*n; N = unit(n+np.where(ex, np.sign(X), 0)[..., None]*u+np.where(ey, np.sign(Y), 0)[..., None]*t)
            s.patch(f'{key}/{f}', P, N, x+a, y+b, 2*a, 2*b, paint, dens.get(f, den), sub=sub, skip=out)
        if hole is not None:
            x0, y0, x1, y1 = hole; z0, z1 = c[2]-size[2]/2, c[2]+size[2]/2; d = z1-z0
            for q, (A, B, n) in enumerate((((x0, y0), (x0, y1), (1, 0, 0)), ((x1, y1), (x1, y0), (-1, 0, 0)), ((x1, y0), (x0, y0), (0, 1, 0)), ((x0, y1), (x1, y1), (0, -1, 0)))):
                A, B, n = np.array(A), np.array(B), np.array(n, float); L = np.linalg.norm(B-A)  # u corre do fundo para a frente
                P = np.array([[[*A, z0], [*A, z1]], [[*B, z0], [*B, z1]]], float); u = np.array((0, 0, 1.)); t = np.r_[(B-A)/L, 0]
                if np.cross(u, t)@n < 0: P = P[::-1]
                s.patch(f'{key}/h{q}', P, np.broadcast_to(n, P.shape), np.array([0, d]), np.array([0, L]), d, L, paint, den, sub=sub)

    def lathe(s, key, prof, paint, n=(16, 10, 6), sharp=50, den=1.0, upto=2, sub='body', edge=(0, 0, 1, 1), thin=None, arc=None):
        """Peça torneada no eixo Y: perfil [(raio, altura)] de baixo para cima. thin: pontos do perfil que ficam nos níveis de longe."""
        if s.lod > upto: return
        prof = np.array(prof, float); L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(prof, axis=0), axis=1))]
        if s.lod and thin is not None: prof, L = prof[list(thin)], L[list(thin)]
        k = s.n(*n); th = np.linspace(-math.pi, math.pi, k+1); R = prof[:, 0].max(); d = np.diff(prof, axis=0); m = unit(np.stack([d[:, 1], -d[:, 0]], 1)); rows = []
        for i in range(len(prof)):
            a, b = m[max(i-1, 0)], m[min(i, len(m)-1)]
            if a@b > math.cos(math.radians(sharp)): rows.append((i, unit(a+b)))
            else: rows += [(i, a), (i, b)]
        P = np.stack([np.stack([prof[i, 0]*np.sin(th), np.full(k+1, prof[i, 1]), prof[i, 0]*np.cos(th)], 1) for i, _ in rows]); N = np.stack([np.stack([q[0]*np.sin(th), np.full(k+1, q[1]), q[0]*np.cos(th)], 1) for _, q in rows])
        s.patch(key, P, N, (th+math.pi)*R, np.array([L[i] for i, _ in rows]), 2*math.pi*R, L[-1], paint, den, edge, sub)

    def tube(s, key, pts, r, paint, n=(8, 6, 4), den=1.0, upto=2, caps=False, sub='body', flat=None):
        """Tubo pelo caminho. flat=(largura, altura): barra chata em vez de redonda."""
        if s.lod > upto: return
        p = np.array(pts, float); L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]; k = s.n(*n); T = unit(np.gradient(p, axis=0)) if len(p) > 2 else np.repeat(unit(p[1:]-p[:1]), 2, 0); a = np.array((0, 1, 0.)) if abs(T[0][1]) < .9 else np.array((0, 0, 1.)); A = []
        for t in T: a = unit(a-t*(a@t)); A.append(a)
        A = np.array(A); B = np.cross(T, A); th = np.linspace(-math.pi, math.pi, k+1)
        if flat:  # quatro lados de quina viva
            w, h = flat; q = np.array(((-h, -w), (h, -w), (h, w), (-h, w), (-h, -w)))/2; i = np.array((0, 1, 1, 2, 2, 3, 3, 4)); m = np.repeat(((0, -1), (1, 0), (0, 1), (-1, 0)), 2, 0); mix = lambda v: v[None, :, :1]*A[:, None]+v[None, :, 1:]*B[:, None]; P, N = p[:, None]+mix(q[i]), mix(m.astype(float)); U = np.r_[0, np.cumsum([h, w, h, w])][i]; W = U[-1]
        else: P = p[:, None]+r*(np.cos(th)[None, :, None]*A[:, None]+np.sin(th)[None, :, None]*B[:, None]); N = (P-p[:, None])/r; U = (th+math.pi)*r; W = 2*math.pi*r
        s.patch(key, P, N, U, L, W, L[-1], paint, den, (0, 0, caps, caps), sub)
        if caps:
            for q, e in ((0, -1), (-1, 1)):
                ring = P[q] if e > 0 else P[q][::-1]; C = np.broadcast_to(p[q], ring.shape); s.patch(f'{key}/c', np.stack([ring, C]), np.broadcast_to(T[q]*e, (2, *ring.shape)), np.linspace(0, .01, len(ring)), np.array([0, .01]), .01, .01, paint, den, (0, 0, 0, 0), sub)

    def sheet(s, key, F, nu, nv, w, h, paint, front, back=None, den=1.0, upto=2, sub='body', back_den=None, share_back=False, edge=(1, 1, 1, 1), dense=(0, 0)):
        """Chapa curva: F(a em -1..1, t em 0..1) é a superfície do meio. front/back: espessura de cada lado, número ou função de (a, t). dense: junta linhas perto das bordas."""
        if s.lod > upto: return
        back = front if back is None else back; gather = lambda q, k: q-k*np.sin(2*math.pi*q); a, t = np.meshgrid(2*gather(np.linspace(0, 1, s.n(*nu)+1), dense[0])-1, gather(np.linspace(0, 1, s.n(*nv)+1), dense[1])); e = 2e-3
        def side(f, sign):
            def G(a, t):
                q = lambda a, t: F(a, t); n = unit(np.cross(q(a+e, t)-q(a-e, t), q(a, t+e)-q(a, t-e))); k = f(np.clip(a, -1, 1), np.clip(t, 0, 1)) if callable(f) else f; return q(a, t)+n*(np.asarray(k)[..., None] if np.ndim(k) else k)*sign
            ai, ti = np.clip(a, -.985, .985), np.clip(t, .012, .988); N = unit(np.cross(G(ai+e, ti)-G(ai-e, ti), G(ai, ti+e)-G(ai, ti-e)))*sign; return G(a, t), N
        Pf, Nf = side(front, 1); Pb, Nb = side(back, -1); U, T = (a+1)/2*w, t*h
        s.patch(f'{key}/f', Pf, Nf, U, T, w, h, paint, den, edge, sub); s.patch(f'{key}/f' if share_back else f'{key}/b', Pb[:, ::-1], Nb[:, ::-1], U, T, w, h, paint, back_den or den, edge, sub)
        ring = [(Pf[0], Pb[0]), (Pf[:, -1], Pb[:, -1]), (Pf[-1, ::-1], Pb[-1, ::-1]), (Pf[::-1, 0], Pb[::-1, 0])]
        for q, (f, b) in enumerate(ring):
            if np.abs(f-b).max() < 1e-4: continue
            g = np.r_[0, np.cumsum(np.linalg.norm(np.diff(f, axis=0), axis=1))]; d = np.linalg.norm(f-b, axis=1).max(); mid = unit(np.gradient(f, axis=0)); N = unit(np.cross(mid, f-b)); s.patch(f'{key}/r{q}', np.stack([b, f]), np.stack([N, N]), g, np.array([0, d]), g[-1], d, paint, den, (0, 0, 1, 1), sub)


def parts_of(B, atlas, pid, mats):
    """Partes por (nó, material) prontas para o Writer, com tangente."""
    from gltfio import Part
    out = {}
    for (node, sub), L in B.sub.items():
        P, N, V, I, k = [], [], [], [], 0
        for key, p, n, st, idx in L: c = atlas.charts[key]; P.append(p); N.append(n); V.append(np.stack([(c.x+st[:, 0]*c.sx)/atlas.side, (c.y+c.ph-st[:, 1]*c.sy)/atlas.side], 1)); I.append(idx+k); k += len(p)
        P, N, V, I = (np.concatenate(x) for x in (P, N, V, I)); a, b, c = (P[I[:, i]] for i in range(3)); u, v, w = (V[I[:, i]] for i in range(3)); d1, d2 = v-u, w-u; det = d1[:, 0]*d2[:, 1]-d2[:, 0]*d1[:, 1]; det = np.where(np.abs(det) < 1e-14, 1e-14, det)
        t = ((b-a)*d2[:, 1:]-(c-a)*d1[:, 1:])/det[:, None]; T = np.zeros_like(P)
        for i in range(3): np.add.at(T, I[:, i], unit(t))
        T = unit(T-N*(T*N).sum(1, keepdims=True)); out[node, sub] = (Part(P.astype(np.float32), N.astype(np.float32), V.astype(np.float32), I.astype(np.uint32), mats[sub]), np.c_[T, np.ones(len(T))].astype(np.float32))
    return out


# ---------------------------------------------------------------- folha
def noise(P, freq, seed=0, octaves=4, gain=.5):
    """Ruído de valor em 3D, de 0 a 1, com média .5."""
    P = np.asarray(P, np.float32)*np.asarray(freq, np.float32); out, amp, tot = 0, 1, 0
    for o in range(octaves):
        q = P*(2**o)+17.3*o+seed*3.77; i = np.floor(q).astype(np.int64); f = q-i; f = f*f*(3-2*f); r = 0
        for dx in (0, 1):
            for dy in (0, 1):
                for dz in (0, 1):
                    h = ((i[..., 0]+dx)*374761393+(i[..., 1]+dy)*668265263+(i[..., 2]+dz)*2147483647+(seed+o)*1274126177) & 0xffffffff; h = ((h ^ (h >> 13))*1274126177) & 0xffffffff; h = (h ^ (h >> 16)) & 0xffff
                    r = r+h/65535*np.where(dx, f[..., 0], 1-f[..., 0])*np.where(dy, f[..., 1], 1-f[..., 1])*np.where(dz, f[..., 2], 1-f[..., 2])
        out = out+r*amp; tot += amp; amp *= gain
    return (out/tot).astype(np.float32)


_photo = {}
def photo(path, S, T, size):
    """Amostra uma foto repetida a cada `size` metros, nas medidas do painel."""
    if path not in _photo: _photo[path] = np.asarray(Image.open(CACHE/path).convert('RGB').resize((1024, 1024), Image.LANCZOS), np.float32)/255
    a = _photo[path]; x, y = S/size*1024, -T/size*1024; return np.stack([map_coordinates(a[..., k], [y, x], order=1, mode='grid-wrap') for k in range(3)], -1)


class Ctx:
    """O painel sendo pintado: P e N no mundo, S e T em metros, E distância até a borda viva, ao."""
    def blend(c, m, col=None, rough=None, metal=None, dh=None):
        m = np.asarray(m, np.float32)
        if col is not None: c.col = c.col*(1-m[..., None])+np.asarray(col, np.float32)*m[..., None]
        if rough is not None: c.rough = c.rough*(1-m)+rough*m
        if metal is not None: c.metal = c.metal*(1-m)+metal*m
        if dh is not None: c.h = c.h+dh*m
    def base(c, col, rough, metal=0.0): s = c.P.shape[:2]; c.col = np.broadcast_to(np.asarray(col, np.float32), (*s, 3)).copy(); c.rough, c.metal, c.h, c.emit = np.full(s, rough, np.float32), np.full(s, metal, np.float32), np.zeros(s, np.float32), np.zeros((*s, 3), np.float32)
    def rect(c, x0, y0, x1, y1, soft=.0006): return smooth(-soft, soft, np.minimum(np.minimum(c.S-x0, x1-c.S), np.minimum(c.T-y0, y1-c.T)))
    def round(c, x0, y0, x1, y1, r, soft=.0006): qx, qy = np.abs(c.S-(x0+x1)/2)-(x1-x0)/2+r, np.abs(c.T-(y0+y1)/2)-(y1-y0)/2+r; return 1-smooth(-soft, soft, np.hypot(np.maximum(qx, 0), np.maximum(qy, 0))+np.minimum(np.maximum(qx, qy), 0)-r)
    def disc(c, x, y, r, soft=.0006): return 1-smooth(-soft, soft, np.hypot(c.S-x, c.T-y)-r)
    def image(c, im, x0, y0, x1, y1):
        """Cola uma imagem RGBA (PIL) no retângulo dado, em metros. Devolve cor e alfa."""
        h, w = c.S.shape; px = max(1, round((x1-x0)/c.w*w)), max(1, round((y1-y0)/c.tall*h)); a = np.asarray(im.convert('RGBA').resize(px, Image.LANCZOS), np.float32)/255; out = np.zeros((h, w, 4), np.float32); X, Y = round(x0/c.w*w), round(h-y1/c.tall*h)
        sx, sy = max(0, -X), max(0, -Y); ex, ey = min(px[0], w-X), min(px[1], h-Y)
        if ex > sx and ey > sy: out[Y+sy:Y+ey, X+sx:X+ex] = a[sy:ey, sx:ex]
        return out[..., :3], out[..., 3]
    def strokes(c, n, length, width, depth=1.0, up=None):
        """Riscos finos sorteados, de 0 a 1."""
        h, w = c.S.shape; im = Image.new('L', (w*2, h*2)); d = ImageDraw.Draw(im); r = c.rng; k = 2*w/c.w
        for _ in range(int(n)):
            x, y, a, L = r.uniform(0, 2*w), r.uniform(0, 2*h), r.uniform(0, math.pi) if up is None else math.pi/2+r.normal(0, up), length*r.uniform(.2, 1)*k; b = r.normal(0, .2); p = [(x+L*t*math.cos(a+b*t), y-L*t*math.sin(a+b*t)) for t in np.linspace(0, 1, 5)]; d.line(p, fill=int(255*r.uniform(.3, 1)), width=max(1, round(width*k*r.uniform(.6, 1.4))))
        return np.asarray(im.resize((w, h), Image.BOX), np.float32)/255*depth


class Atlas:
    def __init__(s, charts, side, pad=3): s.charts, s.side, s.pad = charts, side, pad; s.pack()

    def pack(s):
        C = sorted(s.charts.values(), key=lambda c: -c.h*c.den); lo, hi = 10, 40000
        def fit(k):
            x = y = row = 0
            for c in C:
                w, h = max(2, round(c.w*c.den*k))+2*s.pad, max(2, round(c.h*c.den*k))+2*s.pad
                if w > s.side or h > s.side: return False
                spot = next((g for g in gaps if g[2] >= w and g[3] >= h), None) if gaps else None
                if spot: gaps.remove(spot); c.x, c.y = spot[0]+s.pad, spot[1]+s.pad; c.pw, c.ph = w-2*s.pad, h-2*s.pad; gaps.append((spot[0]+w, spot[1], spot[2]-w, h)); gaps.append((spot[0], spot[1]+h, spot[2], spot[3]-h)); gaps.sort(key=lambda g: g[2]*g[3]); continue
                if x+w > s.side: gaps.append((x, y, s.side-x, row)); y += row; x = row = 0
                if y+h > s.side: return False
                c.x, c.y, c.pw, c.ph = x+s.pad, y+s.pad, w-2*s.pad, h-2*s.pad; row = max(row, h)
                if h < row: gaps.append((x, y+h, w, row-h))
                x += w
            return True
        for _ in range(26):
            mid = (lo+hi)/2; gaps = []
            if fit(mid): lo = mid
            else: hi = mid
        gaps = []; fit(lo); s.den = lo
        for c in C: c.sx, c.sy = c.pw/c.w, c.ph/c.h

    def raster(s):
        """Posição e normal no mundo de cada ponto pintado."""
        n = s.side; s.P, s.N, s.on = np.zeros((n, n, 3), np.float32), np.zeros((n, n, 3), np.float32), np.zeros((n, n), bool)
        for c in s.charts.values():
            x0, y0, x1, y1 = c.x-s.pad, c.y-s.pad, c.x+c.pw+s.pad, c.y+c.ph+s.pad; P, N, on = s.P[y0:y1, x0:x1], s.N[y0:y1, x0:x1], s.on[y0:y1, x0:x1]
            for p, q, st, idx in c.tris:
                x, y = st[:, 0]*c.sx+s.pad, c.ph-st[:, 1]*c.sy+s.pad
                for t in idx:
                    X, Y = x[t], y[t]; det = (X[1]-X[0])*(Y[2]-Y[0])-(X[2]-X[0])*(Y[1]-Y[0])
                    if abs(det) < 1e-9: continue
                    a, b, e, f = max(0, int(X.min()-1)), min(on.shape[1], int(X.max()+2)), max(0, int(Y.min()-1)), min(on.shape[0], int(Y.max()+2)); gx, gy = np.meshgrid(np.arange(a, b)+.5, np.arange(e, f)+.5); w1 = ((gx-X[0])*(Y[2]-Y[0])-(X[2]-X[0])*(gy-Y[0]))/det; w2 = ((X[1]-X[0])*(gy-Y[0])-(gx-X[0])*(Y[1]-Y[0]))/det; k = (w1 >= -.02) & (w2 >= -.02) & (w1+w2 <= 1.02)
                    if not k.any(): continue
                    w = np.stack([1-w1-w2, w1, w2], -1)[k]; r, l = np.nonzero(k); P[r+e, l+a] = w@p[t]; N[r+e, l+a] = w@q[t]; on[r+e, l+a] = True
            if not on.all() and on.any(): i = distance_transform_edt(~on, return_distances=False, return_indices=True); P[:], N[:] = P[i[0], i[1]], N[i[0], i[1]]
        s.N = unit(s.N)

    def occlude(s, tris, floor=True, cell=.012, far=.32, rays=40):
        """Sombra de contato: marcha raios num volume de cubinhos."""
        p = np.concatenate([t.reshape(-1, 3) for t in tris]); lo = p.min(0)-far; size = np.ceil((p.max(0)+far-lo)/cell).astype(int)+1; V = np.zeros(size, bool); r = np.random.default_rng(1)
        for t in tris:
            a = np.linalg.norm(np.cross(t[:, 1]-t[:, 0], t[:, 2]-t[:, 0]), axis=1)/2; k = np.minimum(np.ceil(a/(cell*cell)*4).astype(int)+2, 60000); j = np.repeat(np.arange(len(t)), k); w = r.dirichlet((1, 1, 1), len(j)); q = np.einsum('ij,ijk->ik', w, t[j]); V[tuple(((q-lo)/cell).astype(int).T)] = True
        if floor: V[:, :max(0, int((0-lo[1])/cell)), :] = True
        i = np.arange(rays)+.5; z = np.sqrt(1-i/rays); f = math.pi*(1+5**.5)*i; D = np.stack([np.cos(f)*np.sqrt(1-z*z), np.sin(f)*np.sqrt(1-z*z), z], 1); steps = np.geomspace(cell*1.2, far, 9); s.ao = np.ones((s.side, s.side), np.float32)
        for c in s.charts.values():
            e = max(1, min(4, min(c.pw, c.ph)//6)); w = slice(c.y, c.y+c.ph, e), slice(c.x, c.x+c.pw, e); P, N = s.P[w], s.N[w]; h = P.shape[:2]; P, N = P.reshape(-1, 3), N.reshape(-1, 3); up = np.where(np.abs(N[:, 1:2]) < .9, (0, 1, 0), (1, 0, 0)); X = unit(np.cross(up, N)); Y = np.cross(N, X); o = P+N*cell*1.6; hit = np.zeros(len(P))
            for d in D:
                v = X*d[0]+Y*d[1]+N*d[2]; gone = np.zeros(len(P), bool); got = np.zeros(len(P))
                for l in steps: g = np.clip(((o+v*l-lo)/cell).astype(int), 0, size-1); new = V[g[:, 0], g[:, 1], g[:, 2]] & ~gone; got[new] = 1-.75*l/far; gone |= new
                hit += got
            a = (1-hit/rays).reshape(h); a = gaussian_filter(a, .7, mode='nearest'); yy, xx = np.meshgrid(np.arange(c.ph)/e, np.arange(c.pw)/e, indexing='ij'); s.ao[c.y:c.y+c.ph, c.x:c.x+c.pw] = map_coordinates(a, [yy, xx], order=1, mode='nearest')

    def paint(s, look):
        n = s.side; s.col, s.met, s.rgh, s.emi, s.nor = np.full((n, n, 3), .3, np.float32), np.zeros((n, n), np.float32), np.full((n, n), .6, np.float32), np.zeros((n, n, 3), np.float32), np.zeros((n, n, 3), np.float32); s.nor[..., 2] = 1; done = np.zeros((n, n), bool)
        for c in s.charts.values():
            w = slice(c.y, c.y+c.ph), slice(c.x, c.x+c.pw); x = Ctx(); x.look, x.key, x.w, x.tall = look, c.key, c.w, c.h; x.P, x.N, x.ao = s.P[w], s.N[w], s.ao[w]; x.S, x.T = np.meshgrid((np.arange(c.pw)+.5)/c.sx, (c.ph-np.arange(c.ph)-.5)/c.sy); x.rng = np.random.default_rng(seed(c.key)); x.seed = seed(c.key) % 9973
            E = [np.full(x.S.shape, 9.)]; l, r, b, t = c.edge; E += [x.S] if l else []; E += [c.w-x.S] if r else []; E += [x.T] if b else []; E += [c.h-x.T] if t else []; x.E = np.min(E, 0).astype(np.float32);
            x.base((.5, .5, .5), .5); c.paint(x); s.col[w], s.met[w], s.rgh[w], s.emi[w] = np.clip(x.col, 0, 1), np.clip(x.metal, 0, 1), np.clip(x.rough, .04, 1), np.clip(x.emit, 0, 1)
            if min(c.pw, c.ph) > 2: gy, gx = np.gradient(x.h); s.nor[w] = unit(np.stack([-gx*c.sx, gy*c.sy, np.ones_like(gx)], -1))
            done[w] = True
        i = distance_transform_edt(~done, return_distances=False, return_indices=True)
        for a in (s.col, s.met, s.rgh, s.emi, s.nor, s.ao): a[:] = a[i[0], i[1]]

    def save(s, name, normal=None, glow=False):
        """Grava cor, normal e máscara (R metal, G oclusão, A lisura) e devolve os nomes."""
        to = lambda a: (np.clip(a, 0, 1)*255+.5).astype(np.uint8); n = s.side; half = lambda a, k: np.asarray(a).reshape(n//k, k, n//k, k, *a.shape[2:]).mean((1, 3)); TEX.mkdir(parents=True, exist_ok=True)
        Image.fromarray(to(s.col)).save(TEX/f'{name}_c.jpg', quality=94, subsampling=0); k = n//(normal or n); Image.fromarray(to(unit(half(s.nor, k))*.5+.5)).save(TEX/f'{name}_n.jpg', quality=95, subsampling=0)
        m = np.zeros((n//2, n//2, 4), np.uint8); m[..., 0], m[..., 1], m[..., 3] = to(half(s.met, 2)), to(half(s.ao, 2)), to(1-half(s.rgh, 2)); Image.fromarray(m, 'RGBA').save(TEX/f'{name}_m.png', optimize=True); e = dict(c=f'{name}_c.jpg', n=f'{name}_n.jpg', m=f'{name}_m.png')
        if glow: Image.fromarray(to(half(s.emi, 2))).save(TEX/f'{name}_e.jpg', quality=92, subsampling=0); e['e'] = f'{name}_e.jpg'
        return e


def font(size, face='arialbd.ttf'): return ImageFont.truetype(f'C:/Windows/Fonts/{face}', size)


# ---------------------------------------------------------------- prévia
def render(parts, atlas, path, yaw=30, pitch=12, size=900, zoom=1.0, look=None, span=None):
    """Foto rápida para conferir sem abrir a Unity: duas luzes, céu e oclusão. Não substitui a foto no jogo."""
    P = np.concatenate([p.pos for p, _ in parts]); lo, hi = P.min(0), P.max(0); mid = (lo+hi)/2 if look is None else np.array(look, float); a, b = math.radians(yaw), math.radians(pitch); f = -np.array((math.sin(a)*math.cos(b), math.sin(b), math.cos(a)*math.cos(b))); R = unit(np.cross(f, (0, 1, 0))); U = np.cross(R, f); reach = (span or np.linalg.norm(hi-lo))/zoom; eye = mid-f*reach*1.9; F = size*1.75; Z = np.full((size, size), 1e9); uv = np.zeros((size, size, 2), np.float32); nn, tt, pp = (np.zeros((size, size, 3), np.float32) for _ in range(3)); lit = np.zeros((size, size), np.float32)
    for p, tan in parts:
        d = p.pos-eye; x, y, z = d@R, d@U, d@f; sx, sy = size/2+F*x/z, size/2-F*y/z
        for t in p.idx:
            X, Y, W = sx[t], sy[t], z[t]; det = (X[1]-X[0])*(Y[2]-Y[0])-(X[2]-X[0])*(Y[1]-Y[0])
            if det >= -1e-9 or W.min() < .01: continue
            a0, a1, b0, b1 = max(0, int(X.min())), min(size, int(X.max())+2), max(0, int(Y.min())), min(size, int(Y.max())+2)
            if a0 >= a1 or b0 >= b1: continue
            gx, gy = np.meshgrid(np.arange(a0, a1)+.5, np.arange(b0, b1)+.5); w1 = ((gx-X[0])*(Y[2]-Y[0])-(X[2]-X[0])*(gy-Y[0]))/det; w2 = ((X[1]-X[0])*(gy-Y[0])-(gx-X[0])*(Y[1]-Y[0]))/det; w0 = 1-w1-w2; q = 1/(w0/W[0]+w1/W[1]+w2/W[2]); sl = slice(b0, b1), slice(a0, a1); k = (w0 >= -1e-4) & (w1 >= -1e-4) & (w2 >= -1e-4) & (q < Z[sl])
            if not k.any(): continue
            w = np.stack([w0, w1, w2], -1)[k]/W; w = w/w.sum(1, keepdims=True); Z[sl][k] = q[k]; uv[sl][k] = w@p.uv[t]; nn[sl][k] = w@p.nor[t]; tt[sl][k] = w@tan[t, :3]; pp[sl][k] = w@p.pos[t]
    on = Z < 1e8; n = atlas.side; c = lambda a: map_coordinates(a, [uv[on][:, 1]*n-.5, uv[on][:, 0]*n-.5], order=1, mode='nearest'); m = lambda a: np.stack([c(a[..., i]) for i in range(3)], -1); N, T = unit(nn[on]), unit(tt[on]); B = np.cross(N, T); q = m(atlas.nor); N = unit(T*q[:, :1]+B*q[:, 1:2]+N*q[:, 2:]); V = unit(eye-pp[on]); col, met, rgh, ao, emi = m(atlas.col)**2.2, c(atlas.met), c(atlas.rgh), c(atlas.ao), m(atlas.emi)**2.2
    f0 = .04*(1-met[:, None])+col*met[:, None]; dif = col*(1-met[:, None]); up = N[:, 1:2]*.5+.5; out = dif*(np.array((.42, .45, .5))*up+np.array((.2, .18, .16))*(1-up))*ao[:, None]; r = 2*(N*V).sum(1, keepdims=True)*N-V; sky = .18+.55*smooth(-.1, .9, r[:, 1:2])+1.5*smooth(.8, .97, r@unit(np.array((.5, .6, .6))))[:, None]*(1-rgh[:, None]); nv = np.clip((N*V).sum(1), .02, 1); fr = f0+(1-f0)*((1-nv)**5*(1-rgh)**2)[:, None]; out = out+fr*sky*ao[:, None]*(1-.5*rgh[:, None])
    for L, e in ((unit(R*-.6+U*.75-f*.6), 2.0), (unit(R*.9+U*.25-f*.35), .7)):
        nl = np.clip(N@L, 0, 1); H = unit(V+L); al = np.maximum(rgh**2, .004); nh = np.clip((N*H).sum(1), 0, 1); D = al**2/(math.pi*((nh**2*(al**2-1)+1)**2)); out = out+e*nl[:, None]*(dif/math.pi*1.6+(f0+(1-f0)*(np.clip(1-(V*H).sum(1), 0, 1)**5)[:, None])*np.minimum(D/4, 6)[:, None])
    img = np.ones((size, size, 3), np.float32)*np.linspace(.34, .2, size)[:, None, None]; img[on] = np.clip(1-np.exp(-1.35*(out+emi*2.2)), 0, 1)**(1/2.2); Path(path).parent.mkdir(parents=True, exist_ok=True); Image.fromarray((img*255).astype(np.uint8)).save(path, quality=92)
