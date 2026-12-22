"""blender -b --factory-startup --python arms.py -- [shape|fast|full]
One gloved right hand and jacket sleeve in a half open rest pose, sculpted as signed distance fields (cm), meshed with OpenVDB,
decimated and baked to $WPN_SCRATCH/arms_rest.glb. pack_arms.py then mirrors it, adds the skeleton of hand_rig.py and writes arms.glb."""
import sys, os, math, time
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import bpy, bmesh
import numpy as np
import openvdb
from wlib import *
import wlib
import hand_rig as rig

mode = sys.argv[-1]
SCR = os.environ.get('WPN_SCRATCH', bpy.app.tempdir)
OUT = os.path.join(SCR, 'arms_rest.glb')
F = np.float32
A = lambda *p: np.array(p, dtype=F)
unit = lambda v: v / np.linalg.norm(v)


# ---------------------------------------------------------------- sdf primitives
def cone(P, a, b, r1, r2):
    """Tapered capsule."""
    ab = b - a; L2 = float(ab @ ab)
    h = np.clip(((P - a) @ ab) / L2, 0, 1)
    d = P - a - h[:, None] * ab
    return np.sqrt((d * d).sum(1)) - (r1 + (r2 - r1) * h)


def smin(a, b, k):
    h = np.clip(k - np.abs(a - b), 0, None) / k
    return np.minimum(a, b) - h * h * k * .25


def smax(a, b, k): return -smin(-a, -b, k)


def plate(P, c, ax, up, size, r):
    """Rounded box: ax = long axis, up = thickness axis, size = half extents (long, across, thick)."""
    ax = unit(ax); up = unit(up - ax * (up @ ax)); s = np.cross(ax, up)
    q = np.stack([np.abs((P - c) @ ax) - size[0], np.abs((P - c) @ s) - size[1], np.abs((P - c) @ up) - size[2]], 1) + r
    return np.sqrt((np.clip(q, 0, None) ** 2).sum(1)) + np.minimum(q.max(1), 0) - r


_rng = np.random.default_rng(7)
_lat = _rng.random((32, 32, 32)).astype(F)


def noise(x, y, z):
    xi, yi, zi = np.floor(x).astype(int), np.floor(y).astype(int), np.floor(z).astype(int)
    fx, fy, fz = x - xi, y - yi, z - zi
    fx, fy, fz = [f * f * (3 - 2 * f) for f in (fx, fy, fz)]
    g = lambda a, b, c: _lat[(xi + a) & 31, (yi + b) & 31, (zi + c) & 31]
    l = lambda a, b, t: a + (b - a) * t
    return l(l(l(g(0, 0, 0), g(1, 0, 0), fx), l(g(0, 1, 0), g(1, 1, 0), fx), fy), l(l(g(0, 0, 1), g(1, 0, 1), fx), l(g(0, 1, 1), g(1, 1, 1), fx), fy), fz)


# ---------------------------------------------------------------- rest pose, from the skeleton (cm, canonical axes)
NAMES, RAD = rig.NAMES, rig.RAD
R_HAND = dict({n: rig.REST[n].astype(F) for n in NAMES}, wrist=A(0, 0, 0), arm=A(0, -1, 0), dorsal=A(0, 0, 1), palm_r=1.33)
FAB, LEA, GUARD, PAD, STRAP, GRIP = 0, 1, 2, 3, 4, 5


def transport(v, d0, d1):
    """Rotate v by the rotation taking direction d0 to d1."""
    a = np.cross(d0, d1); s = np.linalg.norm(a); c = float(d0 @ d1)
    if s < 1e-5: return v
    a = a / s
    return v * c + np.cross(a, v) * s + a * (a @ v) * (1 - c)


def seg2(x, y, a, b):
    ax, ay = b[0] - a[0], b[1] - a[1]; h = np.clip(((x - a[0]) * ax + (y - a[1]) * ay) / (ax * ax + ay * ay), 0, 1)
    return np.sqrt((x - a[0] - h * ax) ** 2 + (y - a[1] - h * ay) ** 2)


class Hand:
    def __init__(self, p):
        self.p = p; self.seg = []
        w = p['wrist']; self.arm = unit(p['arm'])
        self.meta = {}
        for n in NAMES:
            J, R, U = p[n], RAD[n], rig.REST_UP[n].astype(F)
            d0 = unit(J[0] - w) if n != 'thumb' else unit(J[1] - J[0]); dn = U[0]
            self.meta[n] = (d0, unit(dn - d0 * (dn @ d0)))
            for i in range(3): self.seg.append((n, i, J[i], J[i + 1], R[i], R[i + 1], unit(J[i + 1] - J[i]), U[i]))

    def sdf(self, P, ids=False):
        p = self.p; w = p['wrist']; r = p['palm_r']
        d0 = p['dorsal']
        across = unit(p['index'][0] - p['pinky'][0])
        # palm
        palm = None
        for i, n in enumerate(NAMES[:4]):
            a = w + across * (1.35 - i * .9); b = p[n][0]
            q = cone(P, a, b, r * 1.08, RAD[n][0] * 1.04)
            palm = q if palm is None else smin(palm, q, 1.3)
        T = p['thumb']
        th = cone(P, T[0], T[1], 1.75, 1.35)
        palm = smin(palm, th, 1.4)
        web = cone(P, T[1] * .85 + T[0] * .15, p['index'][0] * .8 + w * .2, 1.0, .85)
        palm = smin(palm, web, 1.1)
        # forearm: two bones give the flat wrist
        side = unit(across - self.arm * (across @ self.arm)); e = w + self.arm * 16
        fa = smin(cone(P, w + side * .95, e + side * 1.4, 2.0, 2.9), cone(P, w - side * .95, e - side * 1.4, 2.0, 2.9), 1.2)
        base = smin(palm, fa, 1.6)
        # fingers
        best = np.full(len(P), 9., F); sgn = np.zeros(len(P), F); wr = np.zeros(len(P), F); along = P[:, 1].copy()
        fd = {}
        for n, i, a, b, r1, r2, ax, up in self.seg:
            if n == 'thumb' and i == 0: 
                q = cone(P, a, b, r1, r2); 
            else: q = cone(P, a, b, r1, r2)
            fd[n] = q if n not in fd else smin(fd[n], q, .22)
            k = q < best; best = np.where(k, q, best)
            h = (P - a) @ up / r1
            sgn = np.where(k, h, sgn); along = np.where(k, (P - a) @ ax + i * 5, along)
            # creases on the inside of the joints
            if i > 0:
                t = (P - a) @ ax
                for o in (-.22, .12):
                    wr += np.exp(-((t - o) / .085) ** 2) * np.clip(-h * 1.5, 0, 1) * (np.abs(q) < .5) * .055
                wr += np.exp(-((t + .02) / .09) ** 2) * np.clip(h, 0, 1) * (np.abs(q) < .5) * .05
        d = base
        for n in NAMES: d = smin(d, fd[n], .55 if n == 'thumb' else .2)
        # leather palm versus fabric back, joined by a sewn seam
        dn = unit(d0)
        axp = unit(np.mean([p[m][0] for m in NAMES[:4]], 0) - w); dnp = unit(dn - axp * (dn @ axp))
        hp = ((P - (w + p['middle'][0]) / 2) @ dnp) / 1.3
        onf = best < base - .03
        s = np.where(onf, sgn, hp)
        lea = s < -.18
        groove = np.exp(-((s + .18) / .07) ** 2) * .05
        tip = np.zeros(len(P), bool)
        for n, i, a, b, r1, r2, ax, up in self.seg:   # reinforced finger caps
            if i == 2 and n != 'thumb' or (i == 2):
                t = ((P - a) @ ax) / np.linalg.norm(b - a); near = cone(P, a, b, r1, r2) < .25
                tip |= near & (t > .42); groove = groove + near * np.exp(-((t - .42) / .035) ** 2) * .045
        lea |= tip
        # back of the hand: two darts running to the knuckles
        for u, v in (('index', 'middle'), ('middle', 'ring'), ('ring', 'pinky')):
            b_ = (p[u][0] + p[v][0]) / 2; a_ = w * .55 + b_ * .45
            q = P - a_; q = q - (q @ dnp)[:, None] * dnp; ab = b_ - a_; ab = ab - (ab @ dnp) * dnp
            h = np.clip((q @ ab) / (ab @ ab), 0, 1); q = q - h[:, None] * ab
            groove = groove + np.exp(-(np.sqrt((q * q).sum(1)) / .09) ** 2) * (hp > 0) * (~onf) * .07
        # soft cloth waviness
        soft = (noise(P[:, 0] * .9 + 5, P[:, 1] * .9, P[:, 2] * .9) - .5) * .10 + (noise(P[:, 0] * 2.6, P[:, 1] * 2.6 + 3, P[:, 2] * 2.6) - .5) * .05
        d = d + groove + wr + soft
        # wrist wrinkles, cuff and strap
        t = (P - w) @ self.arm
        d = d + np.exp(-((t + .2) / 1.0) ** 2) * np.sin(t * 7 + noise(P[:, 0], P[:, 1], P[:, 2]) * 5) * .05
        body = d.copy()
        idn = np.where(lea, LEA, FAB).astype(np.int8)
        cuff = smax(d - .16, np.maximum(1.0 - t, t - 7.5), .12); 
        strap = smax(d - .38, np.abs(t - 2.35) - 1.05, .14)
        # every panel is the glove surface itself pushed outwards inside a rounded outline, so it hugs the hand
        def rect(u, v, hu, hv, r):
            x, y = np.abs(u) - hu + r, np.abs(v) - hv + r
            return np.sqrt(np.clip(x, 0, None) ** 2 + np.clip(y, 0, None) ** 2) + np.minimum(np.maximum(x, y), 0) - r
        dl = smin(base, np.minimum.reduce([fd[n] for n in NAMES[:4]]), .3)
        up_t = unit(d0 - self.arm * (d0 @ self.arm)); sd_t = np.cross(self.arm, up_t)
        Pw = P - w
        tab = smax(d - .56, np.maximum(rect(t - 2.35, Pw @ sd_t - .5, .8, 1.5, .3), -(Pw @ up_t)), .12)
        gd = None
        for n in NAMES[:4]:
            m0, up = self.meta[n]; J = p[n]; ax1 = unit(J[1] - J[0]); up2 = transport(up, m0, ax1); um = unit(up + up2); am = unit(m0 + ax1); sm = np.cross(am, um)
            X = P - J[0]; u, v = X @ am, X @ sm
            q = smax(dl - .40 + .22 * np.clip(np.abs(u) / 1.2, 0, 1) ** 2 + .10 * np.clip(np.abs(v) / .8, 0, 1) ** 2, np.maximum(rect(u + .05, v, 1.12, .84, .32), -(X @ um)), .16)
            gd = q if gd is None else np.minimum(gd, q)
        K = (p['index'][0] + p['pinky'][0]) / 2; X = P - (p['middle'][0] + p['ring'][0]) / 2; acr = unit(across - axp * (across @ axp)); acr = unit(acr - dnp * (acr @ dnp))
        row = p['index'][0] - p['pinky'][0]; sk = (row @ axp) / (row @ acr)          # the knuckle row is slanted
        u, v = X @ axp - (X @ acr) * sk, X @ acr
        bridge = smax(dl - .20, np.maximum(rect(u + .15, v, .62, 3.4, .3), -(X @ dnp)), .12)
        gd = smin(gd, bridge, .12)
        X = P - (w * .50 + (p['middle'][0] + p['ring'][0]) * .25); u, v = X @ axp, X @ acr
        back = smax(base - .17, np.maximum(rect(u, v - .1, 1.25, 1.75, .45), -(X @ dnp)), .12)
        for o in (-.45, .0, .45): back = back + .10 * np.exp(-((u - o) / .09) ** 2) * (np.abs(v - .1) < 1.15)
        pads = None
        for n, i, a, b, r1, r2, ax, up in self.seg:
            if n == 'thumb' and i == 0 or i == 2: continue
            L = np.linalg.norm(b - a); f = .62 if i == 0 else .5; X = P - a - (b - a) * f; sx = np.cross(ax, up); u, v = X @ ax, X @ sx
            q = smax(fd[n] - .17, np.maximum(rect(u, v, L * (.22 if i == 0 else .27), r1 * .66, .26), -(X @ up)), .12)
            q = q + .07 * (np.exp(-((u - .22) / .07) ** 2) + np.exp(-((u + .22) / .07) ** 2)) * (np.abs(v) < r1 * .42)
            pads = q if pads is None else np.minimum(pads, q)
        # palm side: raised grip panels with a rolled edge, and ribbed pads under the finger bones
        pal = -(X @ dnp) + .25; x_, y_ = P[:, 0], P[:, 1]
        cap2 = lambda a, b, r: seg2(x_, y_, a, b) - r
        grip = np.minimum(np.minimum(cap2((1.75, 1.7), (2.15, 4.4), 1.05), cap2((-1.55, 2.2), (-2.75, 4.0), .98)), smax(np.abs(y_ - 7.0 + .055 * (x_ - .1) ** 2) - .66, np.abs(x_ - .1) - 3.1, .5))
        pg = smax(base - .15 - .05 * np.exp(-((grip + .13) / .08) ** 2), np.maximum(grip, -pal), .1)
        under = None
        for n, i, a, b, r1, r2, ax, up in self.seg:
            if n == 'thumb' and i == 0 or i == 2: continue
            L = np.linalg.norm(b - a); Xf = P - a - (b - a) * (.56 if i == 0 else .5); sx = np.cross(ax, up); u, v = Xf @ ax, Xf @ sx
            q = smax(fd[n] - .12, np.maximum(rect(u, v, L * (.24 if i == 0 else .28), r1 * .62, .24), Xf @ up), .1)
            under = q if under is None else np.minimum(under, q)
        for q, i in ((pg, GRIP), (under, GRIP), (cuff, FAB), (strap, STRAP), (tab, STRAP), (gd, GUARD), (back, PAD), (pads, PAD)):
            k = q < d; idn = np.where(k, i, idn).astype(np.int8); d = smin(d, q, .05)
        if not ids: return d
        ti = np.zeros(len(P), F)      # finger tips get the grip print too
        for n, i, a, b, r1, r2, ax, up in self.seg:
            if i == 2: ti = np.maximum(ti, (cone(P, a, b, r1, r2) < .25) * (((P - a) @ ax) / np.linalg.norm(b - a) > .47) * ((P - a) @ up < .05 * r1))
        return d, idn, ti, np.where(tip, 9., s + .18), along

    # ---- sleeve, in coordinates along the arm
    def sleeve_frame(self):
        ax = self.arm; up = A(0, 0, 1); up = unit(up - ax * (up @ ax)); s = np.cross(ax, up)
        return self.p['wrist'], ax, up, s

    def sleeve(self, Q, ids=False):
        """Q = (across, up, along) from the wrist."""
        x, y, t = Q[:, 0], Q[:, 1], Q[:, 2]
        T0, T1 = 4.6, 35.0
        bend = np.clip(t - 24, 0, None) ** 2 * .018
        y = y + bend
        th = np.arctan2(y, x); rr = np.sqrt((x / 1.05) ** 2 + (y / .96) ** 2)
        R = 4.35 + (t - T0) * .062 + .5 * np.exp(-((t - 25) / 5) ** 2)
        cx, cy = np.cos(th), np.sin(th)
        wp = noise(cx * 1.4 + 4, cy * 1.4 + 4, t * .16) * 3.2
        n1 = noise(cx * .9 + 9, cy * .9 + 9, t * .50 + wp)
        n2 = noise(cx * 1.8 + 2, cy * 1.8 + 7, t * .95 + wp * 1.4 + 11)
        rid = lambda n: 1 - np.abs(2 * n - 1)
        amp = .55 + .5 * np.exp(-((t - 9) / 3.5) ** 2) + .7 * np.exp(-((t - 24) / 5) ** 2)
        fold = (rid(n1) ** 1.6 - .45) * .85 * amp + (rid(n2) ** 2 - .35) * .30 * amp
        big = (noise(cx * .8, cy * .8 + 5, t * .13) - .5) * .8
        f = np.clip((t - T0 - 3.0) / 2.2, 0, 1)
        d = rr - (R + fold * f + big * (.35 + .65 * f))
        # flat felled seam along the arm
        se = np.abs(np.angle(np.exp(1j * (th - 2.3)))) * R
        d = d + (np.exp(-((se - .42) / .06) ** 2) * .07 - (se < .4) * .05).astype(F)
        # rolled cuff: two turns of cloth
        c1 = smax(rr - (R + .42 + big * .35 + (noise(cx * 2.2, cy * 2.2, t * .3) - .5) * .28), np.abs(t - T0 - 1.75) - 1.75 - (noise(cx * 1.5 + 3, cy * 1.5, t * 0) - .5) * .5, .42)
        c2 = smax(rr - (R + .70 + big * .35 + (noise(cx * 2.5 + 7, cy * 2.5, t * .3) - .5) * .3), np.abs(t - T0 - 1.25) - 1.1 - (noise(cx * 1.3 + 8, cy * 1.3, t * 0) - .5) * .45, .40)
        d = smin(np.maximum(d, T0 + .4 - t), smin(c1, c2, .06), .08)
        d = smax(d, -np.maximum(rr - (R - .55), t - T0 - 3.2), .2)       # opening
        return np.maximum(d, t - T1)


def mesh_sdf(fn, lo, hi, h):
    lo, hi = np.array(lo, F), np.array(hi, F)
    n = np.ceil((hi - lo) / h).astype(int) // 4 * 4 + 4
    co = [lo[i] + (np.arange(n[i] // 4) * 4 + 1.5) * h for i in range(3)]
    C = np.stack(np.meshgrid(*co, indexing='ij'), -1).reshape(-1, 3).astype(F)
    dc = fn(C).reshape(n // 4)
    full = np.repeat(np.repeat(np.repeat(dc, 4, 0), 4, 1), 4, 2)
    ix = np.argwhere(np.abs(full) < h * 4 * 1.8)
    out = np.empty(len(ix), F)
    for s in range(0, len(ix), 2_000_000): out[s:s + 2_000_000] = fn(lo + ix[s:s + 2_000_000].astype(F) * h)
    full = np.clip(full, -h * 6, h * 6).astype(np.float64); full[ix[:, 0], ix[:, 1], ix[:, 2]] = out
    g = openvdb.FloatGrid(h * 6); g.copyFromArray(full)
    v, tr, q = g.convertToPolygons(isovalue=0.0, adaptivity=0.0)
    return v.astype(F) * h + lo, q[:, ::-1]


def to_obj(name, v, q, col=None, uvw=None):
    me = bpy.data.meshes.new(name)
    me.from_pydata([], [], [])
    me.vertices.add(len(v)); me.vertices.foreach_set('co', (v * .01).ravel().astype(F))
    me.loops.add(q.size); me.loops.foreach_set('vertex_index', q.ravel().astype(np.int32))
    me.polygons.add(len(q)); me.polygons.foreach_set('loop_start', np.arange(len(q), dtype=np.int32) * 4)
    me.update(calc_edges=True)
    for n, c in (('mat', col), ('crd', uvw)):
        a = me.color_attributes.new(n, 'FLOAT_COLOR', 'POINT')
        a.data.foreach_set('color', (c if c is not None else np.zeros((len(v), 4), F)).astype(F).ravel())
    me.polygons.foreach_set('use_smooth', np.ones(len(q), bool))
    ob = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(ob)
    return ob


def fix_normals(o):
    """Make sure faces look outwards."""
    bm = bmesh.new(); bm.from_mesh(o.data)
    if bm.calc_volume(signed=True) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
    bm.to_mesh(o.data); bm.free()


def largest(v, q):
    """Drop loose islands."""
    p = np.arange(len(v))
    e = np.concatenate([q[:, [0, 1]], q[:, [1, 2]], q[:, [2, 3]]])
    while True:
        m = np.minimum(p[e[:, 0]], p[e[:, 1]]); o = p.copy()
        np.minimum.at(p, e[:, 0], m); np.minimum.at(p, e[:, 1], m); p = p[p]
        if (o == p).all(): break
    r = np.bincount(p).argmax(); keep = p == r
    ix = np.cumsum(keep) - 1
    return v[keep], ix[q[keep[q[:, 0]]]]


def build(name, pose, hh):
    t0 = time.time(); H = Hand(pose)
    pts = np.stack([j for n in NAMES for j in pose[n]] + [pose['wrist'], pose['wrist'] + H.arm * 7.5])
    v, q = mesh_sdf(H.sdf, pts.min(0) - 3.4, pts.max(0) + 3.4, hh)
    t = (v - pose['wrist']) @ H.arm; keep = t < 7.3
    q = q[keep[q].all(1)]
    v, q = largest(v, q)
    _, idn, ti, seam, along = H.sdf(v, True)
    col = np.zeros((len(v), 4), F)
    for i in range(1, 5): col[idn == i, i - 1] = 1
    g = idn == GRIP; col[g, LEA - 1] = 1; seam = np.where((idn == FAB) | (idn == LEA), seam, 9.)
    crd = np.stack([np.clip(seam / 2 + .5, 0, 1), along * .05 + .5, np.zeros(len(v)), np.maximum(g, ti)], 1)
    hand = to_obj(name + '_h', v, q, col, crd); fix_normals(hand)
    o, ax, up, s = H.sleeve_frame()
    v, q = mesh_sdf(H.sleeve, (-8.5, -14, 3), (8.5, 8.5, 36), hh * 1.5)
    v, q = largest(v, q)
    R = np.arctan2(v[:, 1], v[:, 0])
    uvw = np.stack([v[:, 2] / 40, (R + pi) / (2 * pi), np.ones(len(v)), np.ones(len(v))], 1)
    w = o + v[:, :1] * s + v[:, 1:2] * up + v[:, 2:3] * ax
    sl = to_obj(name + '_s', w.astype(F), q, None, uvw); fix_normals(sl)
    print(name, 'hi', len(hand.data.polygons), len(sl.data.polygons), round(time.time() - t0, 1), 's', flush=True)
    return hand, sl


def low(ob, target):
    o = ob.copy(); o.data = ob.data.copy(); bpy.context.collection.objects.link(o)
    md = o.modifiers.new('d', 'DECIMATE'); md.ratio = target / (len(o.data.polygons) * 2); md.use_collapse_triangulate = True
    dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); o.modifiers.clear(); o.data = me
    for a in list(me.color_attributes): me.color_attributes.remove(a)
    for p in me.polygons: p.use_smooth = True
    return o


def cloth_mat():
    m = bpy.data.materials.new('cloth'); m.use_nodes = True
    nt = m.node_tree; N, L = nt.nodes, nt.links; N.clear()

    def nd(t, **k):
        n = N.new(t)
        for a, b in k.items(): setattr(n, a, b)
        return n

    def mt(op, a, b=0.0, c=None, clamp=False):
        n = nd('ShaderNodeMath', operation=op, use_clamp=clamp)
        for i, v in enumerate((a, b) if c is None else (a, b, c)):
            if isinstance(v, (int, float)): n.inputs[i].default_value = v
            else: L.new(v, n.inputs[i])
        return n.outputs[0]

    def mix(f, a, b, typ='MIX'):
        n = nd('ShaderNodeMix', data_type='RGBA', blend_type=typ)
        for i, v in ((0, f), (6, a), (7, b)):
            if isinstance(v, (int, float)): n.inputs[i].default_value = v
            elif isinstance(v, tuple): n.inputs[i].default_value = (*v[:3], 1)
            else: L.new(v, n.inputs[i])
        return n.outputs[2]

    def mr(v, a, b, c=0., d=1.):
        n = nd('ShaderNodeMapRange', clamp=True); L.new(v, n.inputs[0])
        for i, x in enumerate((a, b, c, d)): n.inputs[i + 1].default_value = x
        return n.outputs[0]

    geo = nd('ShaderNodeNewGeometry'); pos = geo.outputs['Position']
    A1 = nd('ShaderNodeVertexColor', layer_name='mat'); A2 = nd('ShaderNodeVertexColor', layer_name='crd')
    s1 = nd('ShaderNodeSeparateColor'); L.new(A1.outputs[0], s1.inputs[0]); lea, gua, pad = s1.outputs; strap = A1.outputs[1]
    s2 = nd('ShaderNodeSeparateColor'); L.new(A2.outputs[0], s2.inputs[0]); tt, uu, slv = s2.outputs; grp = A2.outputs[1]

    def tex(f, size, nc=True):
        mp = nd('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (1 / size,) * 3; L.new(pos, mp.inputs[0])
        t = nd('ShaderNodeTexImage', projection='BOX', projection_blend=.25); t.image = bpy.data.images.load(os.path.join(HERE, 'tex', f), check_existing=True)
        if nc: t.image.colorspace_settings.name = 'Non-Color'
        L.new(mp.outputs[0], t.inputs[0]); return t.outputs[0]

    def noise_(s, d=4):
        n = nd('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = s; n.inputs['Detail'].default_value = d; L.new(pos, n.inputs['Vector']); return n.outputs[0]

    linen, denim, leath = tex('rough_linen_disp_1k.jpg', .11), tex('denim_fabric_04_disp_1k.jpg', .10), tex('fabric_leather_02_disp_1k.jpg', .09)
    n1, n2, n3 = noise_(22), noise_(120), noise_(900, 2)
    ao = nd('ShaderNodeAmbientOcclusion', samples=8); ao.inputs['Distance'].default_value = .035
    ao2 = nd('ShaderNodeAmbientOcclusion', samples=8); ao2.inputs['Distance'].default_value = .007
    pt = mr(geo.outputs['Pointiness'], .50, .56)
    vo = nd('ShaderNodeTexVoronoi', voronoi_dimensions='3D', feature='F1'); vo.inputs['Scale'].default_value = 430; vo.inputs['Randomness'].default_value = .25; L.new(pos, vo.inputs['Vector'])
    dots = mt('MULTIPLY', mr(vo.outputs[0], .52, .34), grp)      # silicone grip print
    # colours
    glove = mix(mr(denim, .3, .7), (.062, .067, .052), (.122, .128, .098))
    leather = mix(n2, (.052, .047, .041), (.078, .070, .060))
    c = mix(lea, glove, leather)
    c = mix(pad, c, mix(n2, (.046, .049, .047), (.064, .067, .062)))
    c = mix(gua, c, (.036, .038, .040))
    c = mix(strap, c, mix(mr(linen, .3, .7), (.052, .055, .040), (.086, .089, .064)))
    c = mix(grp, c, (.036, .035, .033)); c = mix(dots, c, (.018, .018, .018))
    jac = mix(mr(linen, .25, .75), (.088, .090, .056), (.165, .160, .104))
    jac = mix(mr(n1, .35, .7), jac, mix(1.0, jac, (.78, .80, .74), 'MULTIPLY'))
    c = mix(slv, c, jac)
    # stitching on the sleeve: two rows at the cuff and beside the long seam
    d_ = lambda ce, w_: mt('LESS_THAN', mt('ABSOLUTE', mt('SUBTRACT', tt, ce)), w_)
    dash = mt('GREATER_THAN', mt('FRACT', mt('MULTIPLY', uu, 92)), .35)
    st = mt('MAXIMUM', d_(.196, .0007), d_(.121, .0007)); st = mt('MULTIPLY', st, dash)
    seam_u = (2.3 + pi) / (2 * pi)
    e = mt('LESS_THAN', mt('ABSOLUTE', mt('SUBTRACT', mt('ABSOLUTE', mt('SUBTRACT', uu, seam_u)), .0085)), .0012)
    st = mt('MAXIMUM', st, mt('MULTIPLY', e, mt('GREATER_THAN', mt('FRACT', mt('MULTIPLY', tt, 110)), .35)))
    st = mt('MULTIPLY', st, slv)
    c = mix(st, c, (.19, .18, .125))
    # glove seams: one stitched row on the cloth side
    gs = mt('MULTIPLY', mt('LESS_THAN', mt('ABSOLUTE', mt('SUBTRACT', tt, .580)), .015), mt('GREATER_THAN', mt('FRACT', mt('MULTIPLY', uu, 62)), .36))
    gs = mt('MULTIPLY', gs, mt('SUBTRACT', 1, slv)); c = mix(gs, c, (.20, .195, .15))
    # dust on high spots, grime in folds
    wear = mt('MULTIPLY', pt, mr(n2, .42, .66)); wf = mt('ADD', .22, mt('MULTIPLY', mt('ADD', gua, pad), .25))
    c = mix(mt('MULTIPLY', wear, wf), c, (.24, .215, .17))
    dust = mt('MULTIPLY', mr(n1, .5, .72), mr(n2, .4, .7))
    c = mix(mt('MULTIPLY', dust, mt('ADD', .13, mt('MULTIPLY', slv, .15))), c, (.20, .175, .13))
    cav = mt('SUBTRACT', 1, mr(ao2.outputs[1], .35, .95)); c = mix(mt('MULTIPLY', cav, .55), c, (.022, .020, .017))
    # roughness
    r = mt('ADD', .86, 0.0)
    for k, v in ((lea, .66), (pad, .66), (gua, .54), (strap, .88), (slv, .90)): r = mt('ADD', mt('MULTIPLY', r, mt('SUBTRACT', 1, k)), mt('MULTIPLY', k, v))
    r = mt('ADD', r, mt('MULTIPLY', mt('SUBTRACT', n2, .5), .25)); r = mt('MINIMUM', mt('ADD', r, mt('MULTIPLY', dust, .15)), .97)
    comb = nd('ShaderNodeCombineColor'); L.new(ao.outputs[1], comb.inputs[0]); L.new(r, comb.inputs[1]); comb.inputs[2].default_value = 0
    # height
    fab = mt('MULTIPLY', denim, 1.0)
    hard = mt('MAXIMUM', gua, pad)
    h = mt('ADD', mt('MULTIPLY', denim, mt('SUBTRACT', 1, mt('MAXIMUM', mt('MAXIMUM', lea, hard), slv), clamp=True)), mt('MULTIPLY', leath, mt('MULTIPLY', lea, 1.7)))
    h = mt('ADD', h, mt('MULTIPLY', linen, mt('MULTIPLY', mt('MAXIMUM', slv, strap), 1.2)))
    h = mt('ADD', h, mt('MULTIPLY', n3, mt('MULTIPLY', hard, .22)))
    h = mt('ADD', h, mt('MULTIPLY', st, .8)); h = mt('ADD', h, mt('MULTIPLY', gs, 1.0)); h = mt('ADD', h, mt('MULTIPLY', dots, .9))
    bp = nd('ShaderNodeBump'); bp.inputs['Strength'].default_value = .8; bp.inputs['Distance'].default_value = .0006; L.new(h, bp.inputs['Height'])
    pr = nd('ShaderNodeBsdfPrincipled', name='PR'); nd('ShaderNodeEmission', name='EM'); out = nd('ShaderNodeOutputMaterial', name='OUT')
    L.new(c, pr.inputs['Base Color']); L.new(r, pr.inputs['Roughness']); L.new(bp.outputs[0], pr.inputs['Normal']); L.new(pr.outputs[0], out.inputs[0])
    a = nd('NodeReroute', name='S_COL'); L.new(c, a.inputs[0]); b = nd('NodeReroute', name='S_ORM'); L.new(comb.outputs[0], b.inputs[0])
    nd('ShaderNodeTexImage', name='BAKE')
    return m


reset()
hh = .11 if mode == 'shape' else .06
mat = cloth_mat()
a, b = build('hand', R_HAND, hh); hi = [a, b]
for o in hi: o.data.materials.append(mat)

if mode == 'shape':
    from preview import studio, shot
    studio(k=1.6); b.hide_render = True
    c = (0, .06, -.01)
    for v in ('l34', 'top', 'f34', 'under', 'r34'): shot(os.path.join(SCR, f'rest_{v}.png'), v, fast=True, res=(700, 600), target=c, dist=.52)
else:
    res = 1024 if mode == 'fast' else 2048
    parts = [low(a, 6600), low(b, 2500)]
    for o, n in zip(parts, ('hand', 'sleeve')): o.name = n; print('low', n, tris(o), flush=True)
    lo = join(parts, 'hand')
    dst = bpy.data.materials.new('dst'); dst.use_nodes = True
    bpy.ops.object.select_all(action='DESELECT')
    lo.data.materials.clear(); lo.data.materials.append(dst); lo.select_set(True); lo.data.uv_layers.new(name='UVMap')
    bpy.context.view_layer.objects.active = lo
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=radians(72), island_margin=.002, area_weight=.6)
    # the hand is what the player looks at: more texture there than on the sleeve
    bm = bmesh.from_edit_mesh(lo.data); uv = bm.loops.layers.uv.active
    for f in bm.faces:
        if f.calc_center_median().y < -.072:
            for l in f.loops: l[uv].uv *= .52
    bmesh.update_edit_mesh(lo.data)
    bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True, margin_method='FRACTION', margin=.0025, shape_method='CONCAVE')
    bpy.ops.object.mode_set(mode='OBJECT')
    src = join(hi, 'src')
    sc = bpy.context.scene; sc.cycles.samples = 16 if mode == 'full' else 4; sc.render.threads_mode = 'FIXED'; sc.render.threads = int(os.environ.get("WPN_THREADS", 6))
    sc.cycles.use_denoising = False; sc.cycles.use_adaptive_sampling = False
    sc.render.bake.margin = 6; sc.render.bake.margin_type = 'EXTEND'
    ims = images(res); tn = dst.node_tree.nodes.new('ShaderNodeTexImage'); dst.node_tree.nodes.active = tn
    bpy.ops.object.select_all(action='DESELECT'); src.select_set(True); lo.select_set(True); bpy.context.view_layer.objects.active = lo
    for im, w in zip(ims, ('S_COL', 'S_ORM', 'N')):
        t = time.time(); tn.image = im
        if w != 'N':
            Nn, Lk = mat.node_tree.nodes, mat.node_tree.links
            Lk.new(Nn[w].outputs[0], Nn['EM'].inputs[0]); Lk.new(Nn['EM'].outputs[0], Nn['OUT'].inputs[0])
        else: mat.node_tree.links.new(mat.node_tree.nodes['PR'].outputs[0], mat.node_tree.nodes['OUT'].inputs[0])
        bpy.ops.object.bake(type='NORMAL' if w == 'N' else 'EMIT', use_selected_to_active=True, cage_extrusion=.0022, max_ray_distance=.006, use_clear=True)
        im.pack(); print('BAKE', w, round(time.time() - t, 1), flush=True)
    bpy.data.objects.remove(src)
    lo.data.materials.clear(); lo.data.materials.append(final_mat('arms', *ims))
    bpy.ops.object.select_all(action='DESELECT'); lo.select_set(True); export(OUT, 92)
    print('EXPORTED', OUT, os.path.getsize(OUT) // 1024, 'KB')
