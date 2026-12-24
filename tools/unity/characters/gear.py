"""Peças de náilon, fita e plástico com quinas definidas: fita MOLLE, acabamento de borda, bolsos, carregadores, fivelas."""
from fit import *
import body as old
from body import rrect

gs = lambda x, w: np.exp(-(x / w) ** 2)
step2 = lambda x, a, b, s=.0008: smoothstep(a - s, a + s, x) * smoothstep(b + s, b - s, x)


def bind(r, w=.009, amp=.0014):
    """fita de acabamento na borda de um pano; r < 0 dentro"""
    return DET[0] * (amp * smoothstep(-w - .0010, -w + .0006, r) - .0010 * gs(r + w + .0014, .0010))


def molle(u, v, on, pitch=.038, tape=.024, amp=.0020):
    """fileiras de fita costuradas a cada 38 mm; positivo = para fora"""
    a = v % pitch; s = np.abs(((u / .038) % 1) - .5) * 2; return DET[0] * amp * step2(a, .0008, tape) * (.45 + .55 * np.sqrt(np.clip(1 - s ** 8, 0, 1))) * on - DET[0] * .0009 * (gs(a - .0002, .0008) + gs(a - tape - .0006, .0008)) * on


def tape(v, half, amp=.0018): return DET[0] * (amp * step2(v, -half, half) - .0008 * gs(np.abs(v) - half - .0008, .0008))


def cloth_pouch(c, R, w, h, d, flap=.0, strap=True, r=.010, seed=0):
    """bolso de náilon: corpo com borda, fita vertical com fivela, lapela opcional"""
    R = np.asarray(R, F); c = A(*c)

    def body(P):
        q = (P - c) @ R; b = box(q, (0, 0, 0), (w / 2, d / 2, h / 2), r) - .003 * gs(q[:, 0], w * .36) * gs(q[:, 2] + h * .05, h * .42) * (q[:, 1] > 0)
        f = smoothstep(d * .30, d * .45, q[:, 1]); e = np.maximum(np.abs(q[:, 0]) - w / 2, np.abs(q[:, 2]) - h / 2)
        return b - bind(e, .008, .0012) * f - DET[0] * .0011 * fbm(P, .022, 3 + seed) - tape(q[:, 0], .0125) * f * strap

    def lid(P):
        q = (P - c) @ R; hh = h * flap; zc = h / 2 - hh / 2 + .003; b = box(q, (0, .0025, zc), (w / 2 + .0025, d / 2 + .0025, hh / 2), .007); e = np.maximum(np.abs(q[:, 0]) - w / 2 - .0025, np.abs(q[:, 2] - zc) - hh / 2)
        return b - bind(e, .008, .0012) * (q[:, 1] > d * .3) - DET[0] * .0010 * fbm(P, .025, 5 + seed) - tape(q[:, 0], .0125) * (q[:, 1] > d * .3) * strap

    def clip(P):
        q = (P - c) @ R; z0 = h / 2 - h * (flap or .35) - .006; a = box(q, (0, d / 2 + .0055, z0), (.0155, .0045, .017), .0025); return smax(a, -box(q, (0, d / 2 + .0105, z0), (.0085, .0030, .0085), .0015), .001) - DET[0] * .0008 * step2(np.abs(q[:, 0]), .012, .0145)
    return [(body, 'cloth')] + ([(lid, 'cloth')] if flap else []) + ([(clip, 'hard')] if strap else [])


def mag_pouch(c, R, w, h, d, seed=0):
    """porta-carregador aberto: carregador de fuzil aparecendo, elástico por cima e puxador"""
    R = np.asarray(R, F); c = A(*c)

    def body(P):
        q = (P - c) @ R; b = box(q, (0, 0, -h * .06), (w / 2, d / 2, h * .44), .007) - .0025 * gs(q[:, 0], w * .4) * (q[:, 1] > 0); top = q[:, 2] - h * .38
        f = smoothstep(d * .2, d * .4, q[:, 1]); return b - DET[0] * (.0013 * step2(top, -.014, .003) + .0010 * fbm(P, .02, 3 + seed)) - molle(q[:, 0] + .019, q[:, 2] + h * .5 - .012, f * (q[:, 2] < h * .16)) + DET[0] * .001 * gs(top + .0155, .001)

    def mag(P):
        q = (P - c) @ R; lean = q.copy(); lean[:, 1] += .10 * np.maximum(q[:, 2] - h * .3, 0); b = box(lean, (0, 0, h * .30), (w / 2 - .0065, d / 2 - .0055, h * .33), .0035); base = box(lean, (0, .0005, h * .62), (w / 2 - .0040, d / 2 - .0030, .0065), .0028)
        rib = DET[0] * .0012 * (step2(np.abs(q[:, 0]), .008, .0105) + step2(np.abs(q[:, 0]), .017, .0195)) * (np.abs(q[:, 1]) > d * .2); return smin(b + rib, base, .0015)

    def cord(P):
        """elástico de retenção e puxador"""
        q = (P - c) @ R; y = d / 2 + .0008; r_ = [capsule(q, (-.013, y + .0012, h * .20), (-.010, y - .002, h * .60), .0019), capsule(q, (.013, y + .0012, h * .20), (.010, y - .002, h * .60), .0019), capsule(q, (-.010, y - .002, h * .60), (-.008, 0, h * .70), .0019), capsule(q, (.010, y - .002, h * .60), (.008, 0, h * .70), .0019)]
        return np.minimum(union(r_), smax(smax(np.abs(q[:, 0]) - .0095, np.abs(np.hypot((q[:, 1] - .004) * 1.1, q[:, 2] - h * .70) - .0085) - .0013, .001), h * .69 - q[:, 2], .001))
    return [(body, 'cloth'), (mag, 'mag'), (cord, 'web')]


def buckle(P, c, R, w=.030, h=.040, t=.0055):
    """fivela de encaixe vista de frente: eixo da fita em z"""
    q = (P - A(*c)) @ np.asarray(R, F); b = box(q, (0, t * .6, 0), (w / 2, t, h / 2), .0028); slot = np.minimum(box(q, (0, t * 1.7, h * .30), (w * .34, t * .6, .0022), .001), box(q, (0, t * 1.7, -h * .30), (w * .34, t * .6, .0022), .001))
    side = box(np.abs(q) * A(1, 0, 0) + q * A(0, 1, 1), (w / 2 + .0008, t * .6, -h * .05), (.0022, t * .7, h * .17), .0012); return np.minimum(smax(b, -slot, .0008) + DET[0] * .0010 * step2(np.abs(q[:, 0]), .004, .0058) * (np.abs(q[:, 2]) < h * .15), side)


def goggles_up(H_, tilt=36.):
    """óculos de proteção levantados sobre o capacete; coordenadas da cabeça"""
    a = np.radians(tilt); ca, sa = np.cos(a), np.sin(a); c0 = A(0, -.004, .020)

    def loc(q): d = q - c0; return d[:, 0], d[:, 1] * ca + d[:, 2] * sa, d[:, 2] * ca - d[:, 1] * sa
    sh = lambda q, g: ellipsoid(q, c0, (.099 + g, .124 + g, .114 + g))

    def ring(q, g0, g1, hu, hv, r):
        x, f, v = loc(q); nose = np.hypot(x / .8, v + .044) - .021; o = smax(smax(rrect(x, v, 0, 0, hu, hv, r), -nose, .008), .03 - f, .01); return smax(smax(sh(q, g1), -sh(q, g0), .002), o, .004), o

    def frame_(q):
        b, _ = ring(q, .008, .036, .080, .037, .026); x, f, v = loc(q); nose = np.hypot(x / .8, v + .044) - .021; hole = smax(rrect(x, v, 0, .001, .069, .0265, .019), -nose + .008, .008); b = smax(b, -smax(hole, .022 - sh(q, 0.), .002), .002)
        vent = step2(np.abs(((x + .5) % .014) - .007), .0, .0042) * step2(np.abs(v), .031, .034) * DET[0] * .0018; return b + vent + DET[0] * .0010 * gs(sh(q, .020), .0011)

    def lens(q):
        x, f, v = loc(q); nose = np.hypot(x / .8, v + .044) - .021; return smax(smax(np.abs(sh(q, .0275)) - .0022, smax(rrect(x, v, 0, .001, .0705, .028, .020), -nose + .0065, .008), .002), .03 - f, .01)

    def strap(q):
        x, f, v = loc(q); lean_ = q[:, 2] - .058 + .30 * (q[:, 1] - .05); rib = DET[0] * .0007 * (np.abs(((lean_ + 1) % .005) - .0025) < .0010); return smax(smax(smax(sh(q, .0185), -sh(q, .0115), .001), np.abs(lean_) - .0135, .0015), q[:, 1] - .080, .003) + rib
    return frame_, lens, strap
