"""Carga plantada (objeto de jogo, fictício: só aparência). Modelo e texturas próprios.
Coordenadas do jogo (web): Y para cima. No Unity o X sai espelhado, então quem olha de -Z tem a direita em -X do jogo.
Nós: bomb_LOD0, bomb_LOD1, led (luz) e screen (vazio no vidro do visor; o jogo desenha os dígitos nele).
Uso: python tools/unity/art/bomb.py tex && lock.sh heavy blender -b --factory-startup --python tools/unity/art/bomb.py"""
import json, math, sys, random
from pathlib import Path

ART = Path(__file__).resolve().parents[3]/'deadlock/Assets/Deadlock/Art'
TEX = ART/'Textures/Props'
W = 2048
# Região do atlas: (x, y do topo, largura, altura) em pixels.
R = {
    'wrapTop': (0, 0, 400, 1152), 'wrapSide': (400, 0, 232, 1152), 'wrapEnd': (640, 0, 400, 232),
    'tape': (1056, 0, 992, 232), 'pcb': (656, 248, 880, 560), 'face': (656, 824, 880, 360),
    'case': (1552, 248, 496, 496), 'screen': (1552, 760, 496, 200), 'battery': (1552, 976, 248, 448),
    'chip': (1808, 976, 240, 160),
}
SWATCH = {  # cor, metal, lisura
    'red': ((150, 28, 22), 0, .55), 'black': ((22, 22, 23), 0, .5), 'yellow': ((196, 154, 24), 0, .55), 'blue': ((24, 56, 128), 0, .55),
    'green': ((32, 100, 50), 0, .55), 'white': ((206, 204, 196), 0, .5), 'steel': ((168, 170, 172), 1, .62), 'copper': ((184, 112, 66), 1, .6),
    'brass': ((180, 150, 80), 1, .6), 'sleeve': ((26, 34, 62), .2, .65), 'key': ((58, 62, 66), 0, .4), 'glass': ((10, 14, 12), 0, .92),
}
for i, k in enumerate(SWATCH): R[k] = ((i % 12)*128, 1440 + (i//12)*128, 128, 128)


def textures():
    import numpy as np
    from PIL import Image, ImageDraw, ImageFont
    rng = np.random.default_rng(7); random.seed(7)
    col = np.zeros((W, W, 3), np.float32); hgt = np.zeros((W, W), np.float32); met = np.zeros((W, W), np.float32); smo = np.full((W, W), .35, np.float32)

    def noise(w, h, cell):
        a = rng.random((max(2, h//cell), max(2, w//cell))).astype(np.float32)
        return np.asarray(Image.fromarray(a, 'F').resize((w, h), Image.BICUBIC))-.5

    def font(size, bold=True):
        for f in (('consolab.ttf', 'arialbd.ttf') if bold else ('consola.ttf', 'arial.ttf')):
            try: return ImageFont.truetype(f, size)
            except OSError: pass
        return ImageFont.load_default()

    def put(rect, rgb, height, metal, smooth):
        x, y, w, h = R[rect]
        col[y:y+h, x:x+w] = rgb; hgt[y:y+h, x:x+w] = height; met[y:y+h, x:x+w] = metal; smo[y:y+h, x:x+w] = smooth

    def layer(rect):
        x, y, w, h = R[rect]; return Image.new('L', (w, h), 0)

    def ink(rect, mask, rgb, height=0.0, metal=None, smooth=None):
        x, y, w, h = R[rect]; a = np.asarray(mask, np.float32)/255; a3 = a[..., None]
        col[y:y+h, x:x+w] = col[y:y+h, x:x+w]*(1-a3)+np.array(rgb, np.float32)*a3
        hgt[y:y+h, x:x+w] += a*height
        for buf, v in ((met, metal), (smo, smooth)):
            if v is not None: buf[y:y+h, x:x+w] = buf[y:y+h, x:x+w]*(1-a)+v*a

    # Invólucro encerado dos blocos: oliva claro, vincos e impressão desbotada.
    for rect in ('wrapTop', 'wrapSide', 'wrapEnd'):
        x, y, w, h = R[rect]
        grain = noise(w, h, 3)*14 + noise(w, h, 40)*22 + noise(w, h, 160)*18
        crease = noise(w, h, 46); ridge = np.clip(1-np.abs(crease)*9, 0, 1)
        put(rect, np.array((138, 128, 92), np.float32) + grain[..., None] + ridge[..., None]*6, noise(w, h, 30)*5 + ridge*1.4 + noise(w, h, 3)*.5, 0, .42)
        edge = np.minimum(np.minimum(*np.meshgrid(np.arange(w), np.arange(h))), np.minimum(*np.meshgrid(w-1-np.arange(w), h-1-np.arange(h))))
        col[y:y+h, x:x+w] *= (.72+.28*np.clip(edge/22, 0, 1))[..., None]
    # Texto ao longo do bloco (lido de lado).
    for rect in ('wrapTop', 'wrapSide'):
        x, y, w, h = R[rect]; t = Image.new('L', (h, w), 0); d = ImageDraw.Draw(t)
        d.text((150, w*.2), 'CARGA DL-4', font=font(int(w*.2)), fill=235)
        d.text((150, w*.46), 'BLOCO DE DEMOLIÇÃO  0,6 kg', font=font(int(w*.1)), fill=215)
        d.text((150, w*.62), 'LOTE 07-214   NÃO PERFURAR', font=font(int(w*.085), False), fill=200)
        d.rectangle((60, w*.18, 100, w*.74), fill=230)
        worn = np.asarray(t, np.float32)*np.clip(.82+noise(h, w, 8)*.9, 0, 1)
        ink(rect, Image.fromarray(worn.astype(np.uint8)).rotate(90, expand=True), (38, 34, 22), smooth=.5)

    # Fita adesiva cinza: trama, rugas e brilho.
    x, y, w, h = R['tape']
    yy, xx = np.mgrid[0:h, 0:w]
    weave = (np.sin(xx*.9)*.5+np.sin(yy*.9)*.5)
    wr = noise(w, h, 22); wr2 = noise(w, h, 70)
    put('tape', np.array((96, 98, 96), np.float32)+(weave*7+wr*26+wr2*18+noise(w, h, 2)*10)[..., None], weave*.35+wr*4+wr2*5, .45, .55)
    col[y:y+10, x:x+w] *= .6; col[y+h-10:y+h, x:x+w] *= .6

    # Placa de circuito: máscara verde, trilhas, ilhas e serigrafia.
    x, y, w, h = R['pcb']
    put('pcb', np.array((24, 84, 52), np.float32)+(noise(w, h, 2)*10+noise(w, h, 90)*12)[..., None], 0, 0, .7)
    tr = layer('pcb'); d = ImageDraw.Draw(tr)
    for i in range(46):
        px, py = random.randrange(30, w-30, 14), random.randrange(30, h-30, 14); pts = [(px, py)]
        for k in range(3):
            run = random.randrange(40, 190); diag = random.randrange(16, 50)
            px = max(20, min(w-20, px+random.choice((-1, 1))*run)); pts.append((px, py))
            py = max(20, min(h-20, py+random.choice((-1, 1))*diag)); px = max(20, min(w-20, px+diag)); pts.append((px, py))
        d.line(pts, fill=255, width=random.choice((4, 4, 7)))
    ink('pcb', tr, (52, 128, 78), height=1.2)
    pads = layer('pcb'); d = ImageDraw.Draw(pads)
    for i in range(150):
        px, py = random.randrange(24, w-24, 14), random.randrange(24, h-24, 14); d.ellipse((px-6, py-6, px+6, py+6), fill=255)
    for cx, cy in ((26, 26), (w-26, 26), (26, h-26), (w-26, h-26)): d.ellipse((cx-18, cy-18, cx+18, cy+18), fill=255)
    for k in range(16): d.rectangle((300+k*18, h-46, 310+k*18, h-14), fill=255)
    ink('pcb', pads, (190, 186, 170), height=1.8, metal=1, smooth=.62)
    silk = layer('pcb'); d = ImageDraw.Draw(silk)
    for t, p in (('DL-4 CTRL  REV C', (60, h-92)), ('J1  DET A B C D', (w-330, 34)), ('+9V  GND', (w-200, h-92)), ('R1 R2 R3', (60, 44)), ('U1', (300, 200))):
        d.text(p, t, font=font(24), fill=230)
    for bx in ((270, 190, 470, 360), (560, 120, 690, 210), (60, 80, 210, 130)): d.rectangle(bx, outline=200, width=3)
    ink('pcb', silk, (214, 216, 205))

    # Tampa do módulo: plástico escuro com moldura do visor, teclado desenhado e etiquetas.
    for rect in ('face', 'case'):
        x, y, w, h = R[rect]; g = noise(w, h, 3)
        put(rect, np.array((34, 36, 38), np.float32)+(g*12+noise(w, h, 120)*10)[..., None], g*.9, 0, .38)
        sc = layer(rect); d = ImageDraw.Draw(sc)
        for i in range(60):
            px, py = random.randrange(w), random.randrange(h); d.line((px, py, px+random.randrange(-50, 50), py+random.randrange(-14, 14)), fill=random.randrange(40, 110), width=1)
        ink(rect, sc, (120, 122, 124), smooth=.55)
    fr = layer('face'); d = ImageDraw.Draw(fr); d.rounded_rectangle((28, 62, 544, 298), 14, outline=255, width=8)
    ink('face', fr, (92, 96, 100), height=2.5)
    lab = layer('face'); d = ImageDraw.Draw(lab)
    d.text((40, 20), 'TEMPORIZADOR', font=font(26), fill=215); d.text((380, 20), 'mm:ss', font=font(26), fill=170)
    d.text((40, 314), 'ARMADO', font=font(24), fill=200); d.text((170, 314), 'SN 0413-DL', font=font(24, False), fill=150); d.text((596, 314), 'CÓDIGO', font=font(24), fill=170)
    ink('face', lab, (206, 208, 200))
    hz = layer('face'); d = ImageDraw.Draw(hz)
    for i in range(-2, 10): d.polygon([(580+i*36, 46), (598+i*36, 46), (582+i*36, 16), (564+i*36, 16)], fill=255)
    hz.paste(0, (0, 0, 580, 360)); hz.paste(0, (852, 0, 880, 360)); ink('face', hz, (188, 148, 20))
    # Parafusos nos cantos.
    for rect, pts in (('face', ((16, 16), (864, 16), (16, 344), (864, 344))),):
        sm = layer(rect); d = ImageDraw.Draw(sm)
        for px, py in pts: d.ellipse((px-10, py-10, px+10, py+10), fill=255)
        ink(rect, sm, (130, 132, 134), height=3, metal=1, smooth=.5)

    # Vidro do visor, com os segmentos apagados em sombra.
    put('screen', (12, 16, 14), 0, 0, .9)

    # Bateria e circuito integrado.
    x, y, w, h = R['battery']
    put('battery', np.array((34, 36, 40), np.float32)+(noise(w, h, 4)*8)[..., None], 0, .2, .6)
    col[y:y+h//3, x:x+w] = (162, 108, 40); met[y:y+h//3, x:x+w] = .6
    t = layer('battery'); d = ImageDraw.Draw(t)
    d.text((34, 40), '9V', font=font(96), fill=235); d.text((30, 190), 'CÉLULA', font=font(44), fill=225); d.text((30, 250), '6LR61  DL', font=font(30), fill=190); d.text((30, 380), '+      -', font=font(44), fill=200)
    ink('battery', t, (222, 220, 210))
    put('chip', (20, 20, 22), 0, 0, .55)
    t = layer('chip'); d = ImageDraw.Draw(t); d.text((28, 40), 'DLK 328P', font=font(32), fill=190); d.text((28, 90), '2441 A7', font=font(28), fill=150); d.ellipse((12, 126, 30, 144), fill=120)
    ink('chip', t, (150, 152, 156))

    for k, (rgb, m, s) in SWATCH.items():
        put(k, np.array(rgb, np.float32)+(noise(128, 128, 4)*9)[..., None], noise(128, 128, 3)*(.9 if m else .3), m, s)

    TEX.mkdir(parents=True, exist_ok=True)
    Image.fromarray(np.clip(col, 0, 255).astype(np.uint8)).save(TEX/'dl_bomb_c.jpg', quality=93)
    # Normal no padrão do glTF (Y para cima).
    soft = sum(np.roll(hgt, (i, j), (0, 1)) for i in (-1, 0, 1) for j in (-1, 0, 1))/9
    gy, gx = np.gradient(soft)
    n = np.dstack((-gx*.9, gy*.9, np.ones_like(gx))); n /= np.linalg.norm(n, axis=2, keepdims=True)
    Image.fromarray((n*127.5+127.5).astype(np.uint8)).save(TEX/'dl_bomb_n.jpg', quality=95)
    mask = np.dstack((met*255, np.full_like(met, 255), np.zeros_like(met), smo*255)).astype(np.uint8)
    Image.fromarray(mask, 'RGBA').resize((1024, 1024), Image.LANCZOS).save(TEX/'dl_bomb_m.png', optimize=True)
    print('texturas ok')


def model():
    import bpy, bmesh
    from mathutils import Vector
    OUT, MAN = ART/'Models/Built', ART/'Manifest'
    random.seed(11)

    def V(p): return Vector((p[0], -p[2], p[1]))

    def uv_in(rect, a, b):
        x, y, w, h = R[rect]; a = min(1, max(0, a)); b = min(1, max(0, b))
        return ((x+2+a*(w-4))/W, 1-(y+2+(1-b)*(h-4))/W)

    class Mesh:
        def __init__(s): s.bm = bmesh.new(); s.uv = s.bm.loops.layers.uv.new('UVMap')

        def face(s, pts, uvs, out=None, smooth=False):
            """Face em coordenadas do jogo; `out` diz para que lado ela olha."""
            if out is not None:
                n = Vector((0, 0, 0))
                for i, a in enumerate(pts): n += Vector(a).cross(Vector(pts[(i+1) % len(pts)]))
                if n.dot(Vector(out)) < 0: pts, uvs = pts[::-1], uvs[::-1]
            f = s.bm.faces.new([s.bm.verts.new(V(p)) for p in pts]); f.smooth = smooth
            for loop, t in zip(f.loops, uvs): loop[s.uv].uv = t

        def box(s, c, size, rect, faces={}, bevel=0.0):
            """Caixa chanfrada; a textura de cada face cobre a face inteira, sem espelhar para quem olha."""
            hx, hy, hz = (v/2 for v in size); tmp = bmesh.new(); bmesh.ops.create_cube(tmp, size=1)
            bmesh.ops.scale(tmp, vec=size, verts=tmp.verts)
            b = min(bevel, hx*.6, hy*.6, hz*.6)
            if b > 0: bmesh.ops.bevel(tmp, geom=tmp.edges[:]+tmp.verts[:], offset=b, segments=2, profile=.6, affect='EDGES')
            tmp.normal_update()
            for f in tmp.faces:
                n = f.normal; ax = max(range(3), key=lambda k: abs(n[k])); sg = 1 if n[ax] > 0 else -1
                key = ('-' if sg < 0 else '+')+'xyz'[ax]; r = faces.get(key, rect)
                # Eixos (direita, cima) vistos de fora, já contando o espelho do X no Unity.
                if ax == 1: u, v = (0, -1), (2, 1)
                elif ax == 0: u, v = (2, -sg), (1, 1)
                else: u, v = (0, sg), (1, 1)
                pts = [tuple(vt.co) for vt in f.verts]; ext = (hx, hy, hz)
                uvs = [uv_in(r, .5+p[u[0]]*u[1]/(2*ext[u[0]]), .5+p[v[0]]*v[1]/(2*ext[v[0]])) for p in pts]
                s.face([tuple(c[i]+p[i] for i in range(3)) for p in pts], uvs, smooth=b > 0)
            tmp.free()

        def tube(s, pts, r, rect, sides=8, caps=True):
            """Tubo por uma linha de pontos (fios, cilindros)."""
            P = [Vector(p) for p in pts]; rings = []; side = None
            for i, p in enumerate(P):
                t = (P[min(i+1, len(P)-1)]-P[max(i-1, 0)]).normalized()
                if side is None: side = t.orthogonal().normalized()
                side = (side-t*side.dot(t)).normalized(); up = t.cross(side)
                rings.append([p+(side*math.cos(a)+up*math.sin(a))*r for a in (2*math.pi*k/sides for k in range(sides))])
            for i in range(len(rings)-1):
                mid = (P[i]+P[i+1])/2
                for k in range(sides):
                    q = [rings[i][k], rings[i][(k+1) % sides], rings[i+1][(k+1) % sides], rings[i+1][k]]
                    out = sum(q, Vector())/4-mid
                    s.face([tuple(x) for x in q], [uv_in(rect, k/sides, .3), uv_in(rect, (k+1)/sides, .3), uv_in(rect, (k+1)/sides, .7), uv_in(rect, k/sides, .7)], out, True)
            if caps:
                for ring, a, b in ((rings[0], 0, 1), (rings[-1], -1, -2)):
                    s.face([tuple(x) for x in ring], [uv_in(rect, .5+.4*math.cos(2*math.pi*k/sides), .5+.4*math.sin(2*math.pi*k/sides)) for k in range(sides)], P[a]-P[b])

        def strip(s, path, width, rect, thick=.0012):
            """Faixa que segue um perfil (x, y) em torno dos blocos, centrada em z."""
            z0, z1 = width
            total = sum(math.dist(path[i], path[i+1]) for i in range(len(path)-1)); at = 0
            mid = (sum(p[0] for p in path)/len(path), sum(p[1] for p in path)/len(path))
            for i in range(len(path)-1):
                (ax, ay), (bx, by) = path[i], path[i+1]; d = math.dist(path[i], path[i+1]); u0, u1 = at/total, (at+d)/total; at += d
                out = (by-ay, -(bx-ax), 0)
                if out[0]*((ax+bx)/2-mid[0])+out[1]*((ay+by)/2-mid[1]) < 0: out = (-out[0], -out[1], 0)
                s.face([(ax, ay, z0), (bx, by, z0), (bx, by, z1), (ax, ay, z1)], [uv_in(rect, u0, 0), uv_in(rect, u1, 0), uv_in(rect, u1, 1), uv_in(rect, u0, 1)], out)
                for z, sz in ((z0, -1), (z1, 1)):
                    n = Vector(out).normalized()*thick
                    s.face([(ax, ay, z), (bx, by, z), (bx-n.x, by-n.y, z), (ax-n.x, ay-n.y, z)], [uv_in(rect, u0, 0), uv_in(rect, u1, 0), uv_in(rect, u1, .05), uv_in(rect, u0, .05)], (0, 0, sz))

    def curve(ctrl, n):
        """Curva suave (Catmull-Rom) pelos pontos."""
        c = [Vector(ctrl[0])]+[Vector(p) for p in ctrl]+[Vector(ctrl[-1])]; out = []
        for i in range(1, len(c)-2):
            for k in range(n):
                t = k/n; a, b, d, e = c[i-1], c[i], c[i+1], c[i+2]
                out.append(tuple(.5*((2*b)+(-a+d)*t+(2*a-5*b+4*d-e)*t*t+(-a+3*b-3*d+e)*t*t*t)))
        out.append(tuple(ctrl[-1])); return out

    # Medidas: quatro blocos deitados, módulo na frente (-Z) e placa atrás (+Z). Direita de quem olha é -X.
    TOP = .058
    SCREEN = (.036, TOP+.0362, -.062)
    LED = (-.092, TOP+.0075, .022)

    def draw(m, lod):
        fine = lod == 0; sides = 10 if fine else 6
        blocks = (-.165, -.055, .055, .165)
        for i, x in enumerate(blocks):
            dz = (random.random()-.5)*.008
            m.box((x, TOP/2, dz), (.106, TOP, .298), 'wrapSide', {'+y': 'wrapTop', '-z': 'wrapEnd', '+z': 'wrapEnd'}, .008 if fine else .004)
        # Duas voltas de fita, afundando nos vãos entre os blocos.
        prof = [(-.2195, .001), (-.2195, TOP-.006), (-.214, TOP+.0014)]
        for x in blocks[:-1]: prof += [(x+.047, TOP+.0014), (x+.055, TOP-.0042), (x+.063, TOP+.0014)]
        prof += [(.214, TOP+.0014), (.2195, TOP-.006), (.2195, .001)]
        for z in (-.112, .108): m.strip(prof, (z-.022, z+.022), 'tape')

        # Módulo do temporizador.
        m.box((.0, TOP+.018, -.062), (.25, .036, .102), 'case', {'+y': 'face'}, .006 if fine else .003)
        # Na face de 880x360 o vidro vai da coluna 40 à 532 e da linha 76 à 284.
        fx = lambda px: .125-px/880*.25
        fz = lambda py: -.062+.051-py/360*.102
        cx, cz = (fx(40)+fx(532))/2, (fz(76)+fz(284))/2
        m.box((cx, TOP+.0358, cz), (abs(fx(40)-fx(532)), .0012, abs(fz(76)-fz(284))), 'screen')
        if fine:
            for col in range(3):
                for row in range(4):
                    m.box((fx(622+col*74), TOP+.0385, fz(92+row*56)), (.0155, .0048, .0118), 'key', bevel=.0018)
            for x in (-.118, .118):
                for z in (-.106, -.018): m.tube([(x, TOP+.035, z), (x, TOP+.0385, z)], .0036, 'steel', 8)

        # Placa de circuito sobre espaçadores.
        m.box((.0, TOP+.0062, .058), (.2, .0028, .128), 'pcb', bevel=0)
        for x in (-.09, .09):
            for z in (.004, .112):
                m.tube([(x, TOP, z), (x, TOP+.0105, z)], .0042, 'brass', 8)
        y = TOP+.0076
        m.box((.012, y+.0032, .052), (.038, .0064, .038), 'black', {'+y': 'chip'}, .0008)
        m.box((-.05, y+.0025, .074), (.026, .005, .016), 'black', {'+y': 'chip'}, .0006)
        if fine:
            for k in range(8):
                for z in (.0305, .0735): m.box((-.003+k*.0043, y+.0008, z), (.0018, .0014, .006), 'steel')
            for i, (x, z, col) in enumerate(((.052, .03, 'blue'), (.052, .046, 'yellow'), (.052, .062, 'green'), (-.028, .03, 'red'), (-.028, .046, 'white'))):
                m.tube([(x-.006, y+.0035, z), (x+.006, y+.0035, z)], .0026, col, 8)
                for s in (-1, 1): m.tube([(x+s*.006, y+.0035, z), (x+s*.0105, y+.0035, z), (x+s*.0108, y, z)], .0007, 'steel', 5, False)
        for x, z, h in ((.078, .03, .022), (.078, .054, .017), (-.078, .07, .019)):
            m.tube([(x, y, z), (x, y+h, z)], .0082, 'sleeve', sides+2)
            m.tube([(x, y+h, z), (x, y+h+.0008, z)], .0068, 'steel', sides+2)
        # Borne dos fios, no fundo da placa.
        m.box((.012, y+.0065, .108), (.092, .013, .018), 'green', bevel=.0012)
        if fine:
            for k in range(6): m.tube([(-.026+k*.0152, y+.013, .108), (-.026+k*.0152, y+.0148, .108)], .0042, 'steel', 8)
        # Aro da luz.
        m.tube([(LED[0], y, LED[2]), (LED[0], LED[1]+.0015, LED[2])], .0105, 'steel', 12 if fine else 8)

        # Bateria à direita de quem olha, presa por fita.
        m.box((-.162, TOP+.0105, .03), (.036, .019, .064), 'battery', {'+y': 'battery'}, .003 if fine else .0015)
        for x, r in ((-.170, .0042), (-.154, .0052)): m.tube([(x, TOP+.0105, .062), (x, TOP+.0105, .068)], r, 'steel', 8)
        m.strip([(-.1865, TOP), (-.1845, TOP+.0215), (-.1395, TOP+.0215), (-.1375, TOP)], (.014, .042), 'tape')

        # Espoletas nas pontas dos blocos e fios até o borne.
        wires = (('red', -.165, -.026), ('black', -.055, -.011), ('yellow', .055, .035), ('blue', .165, .05))
        for i, (col, bx, tx) in enumerate(wires):
            m.tube([(bx, TOP*.62, .137), (bx, TOP*.62, .166)], .0062, 'steel', sides)
            m.tube([(bx, TOP*.62, .163), (bx, TOP*.62, .168)], .0068, 'copper', sides)
            lift = TOP+.024+i*.004
            m.tube(curve([(bx, TOP*.62, .167), (bx*1.01, TOP*.9, .186), (bx*.9, lift, .166), ((bx+tx)/2+(random.random()-.5)*.03, lift+.006, .138), (tx, TOP+.024, .116), (tx, TOP+.0165, .108)], 8 if fine else 3), .0027, col, 7 if fine else 4, False)
        for col, a, b in (('red', (-.170, TOP+.0105, .068), (-.072, TOP+.016, .098)), ('black', (-.154, TOP+.0105, .068), (-.062, TOP+.01, .09))):
            m.tube(curve([a, (a[0], a[1]+.012, .09), ((a[0]+b[0])/2, TOP+.038, .104), b, (b[0]+.01, TOP+.008, b[2])], 8 if fine else 3), .0022, col, 6 if fine else 4, False)
        # Cabo chato do módulo à placa.
        for k, col in enumerate(('white', 'white', 'red', 'white', 'white')):
            x = .044+k*.0048
            m.tube(curve([(x, TOP+.022, -.012), (x, TOP+.028, .0), (x, TOP+.016, .012), (x, TOP+.008, .016)], 6 if fine else 2), .0019, col, 5 if fine else 3, False)
        for col, x0, x1 in (('green', -.06, -.088), ('yellow', -.075, -.092)):
            m.tube(curve([(x0, TOP+.026, -.012), (x0-.02, TOP+.034, .002), (x1, TOP+.012, .008), (x1+.008, TOP+.009, .014)], 6 if fine else 2), .0017, col, 5 if fine else 3, False)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    skin, glow = bpy.data.materials.new('bomb'), bpy.data.materials.new('glowRed#ffffff')

    def add(name, mesh, mat, at=None):
        bmesh.ops.triangulate(mesh.bm, faces=mesh.bm.faces[:])
        n = len(mesh.bm.faces); me = bpy.data.meshes.new(name); mesh.bm.to_mesh(me); mesh.bm.free(); me.materials.append(mat)
        o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
        if at is not None:
            o.location = V(at)
        return n

    tris = []
    for lod in range(2):
        random.seed(11); m = Mesh(); draw(m, lod); tris.append(add(f'bomb_LOD{lod}', m, skin))
    led = Mesh(); rad = .0082
    rings = [(rad*math.cos(a), rad*math.sin(a)) for a in (0, .4, .8, 1.2)]
    led_pts = lambda r, h: [(r*math.cos(2*math.pi*k/12), h, r*math.sin(2*math.pi*k/12)) for k in range(12)]
    for i in range(len(rings)-1):
        a, b = led_pts(rings[i][0], rings[i][1]), led_pts(rings[i+1][0], rings[i+1][1])
        for k in range(12):
            j = (k+1) % 12; q = [a[k], a[j], b[j], b[k]]; c = sum((Vector(p) for p in q), Vector())/4
            led.face(q, [(0, 0)]*4, tuple(c), True)
    led.face(led_pts(rings[-1][0], rings[-1][1]), [(0, 0)]*12, (0, 1, 0), True)
    add('led', led, glow, LED)
    screen = bpy.data.objects.new('screen', None); bpy.context.collection.objects.link(screen)
    # O vazio fica no meio do vidro, um fio acima; o tamanho do vidro é 0,14 x 0,059.
    screen.location = V((.125-286/880*.25, TOP+.0368, -.011-180/360*.102))
    bpy.ops.export_scene.gltf(filepath=str(OUT/'bomb.glb'), export_format='GLB', export_yup=True, export_tangents=True, export_materials='EXPORT', export_image_format='NONE', export_apply=False)

    path = MAN/'built.json'; data = json.loads(path.read_text('utf8'))
    entry = {'id': 'bomb', 'model': 'Models/Built/bomb.glb', 'tris': tris, 'materials': ['glowRed#ffffff'], 'levels': 2,
             'maps': [{'name': 'bomb', 'kind': 'opaque', 'c': 'dl_bomb_c.jpg', 'n': 'dl_bomb_n.jpg', 'm': 'dl_bomb_m.png', 'color': [1, 1, 1, 1], 'metal': 0, 'rough': 1, 'bump': 1}]}
    data['items'] = [entry if i['id'] == 'bomb' else i for i in data['items']]
    path.write_text(json.dumps(data, indent=0), 'utf8')
    print('bomba', tris)


if 'tex' in sys.argv[1:2]: textures()
else: model()
