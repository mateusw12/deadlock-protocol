"""Hard-surface helpers. All input dimensions in mm, Blender space: +X right, +Y forward, +Z up."""
import bpy, bmesh, math, os
from mathutils import Vector, Matrix
from math import radians, sin, cos, pi

MM = 0.001


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.device = 'CPU'
    return sc


# ------------------------------------------------------------------ polygons
def fillet(pts, r, n=3):
    """Round the corners of a 2D polygon. pts: (a, b) or (a, b, own_radius)."""
    out, m = [], len(pts)
    for i in range(m):
        p = pts[i]
        rr = p[2] if len(p) > 2 else r
        P, A, B = Vector(p[:2]), Vector(pts[i - 1][:2]), Vector(pts[(i + 1) % m][:2])
        if rr <= 0:
            out.append(tuple(P)); continue
        u, v = (A - P), (B - P)
        lu, lv = u.length, v.length
        u.normalize(); v.normalize()
        ang = math.acos(max(-1, min(1, u.dot(v))))
        if ang > radians(172):
            out.append(tuple(P)); continue
        d = min(rr / math.tan(ang / 2), lu * .48, lv * .48)
        rr = d * math.tan(ang / 2)
        c = P + (u + v).normalized() * (rr / math.sin(ang / 2))
        a0, a1 = P + u * d - c, P + v * d - c
        t0 = math.atan2(a0.y, a0.x); dt = math.atan2(a1.y, a1.x) - t0
        while dt > pi: dt -= 2 * pi
        while dt < -pi: dt += 2 * pi
        for k in range(n + 1):
            t = t0 + dt * k / n
            out.append((c.x + rr * cos(t), c.y + rr * sin(t)))
    return out


def rrect(w, h, r, n=3, cx=0, cy=0):
    return fillet([(cx - w / 2, cy - h / 2), (cx + w / 2, cy - h / 2), (cx + w / 2, cy + h / 2), (cx - w / 2, cy + h / 2)], r, n)


def octo(w, h, c, cx=0, cy=0, cb=None):
    """Chamfered rectangle cross section; c top chamfer, cb bottom chamfer."""
    cb = c if cb is None else cb
    x, y = w / 2, h / 2
    return [(cx - x + cb, cy - y), (cx + x - cb, cy - y), (cx + x, cy - y + cb), (cx + x, cy + y - c),
            (cx + x - c, cy + y), (cx - x + c, cy + y), (cx - x, cy + y - c), (cx - x, cy - y + cb)]


def ribbon(path, t, closed=False):
    """Offset a 2D polyline on both sides by t/2 giving a polygon."""
    P = [Vector(p) for p in path]
    L, R = [], []
    for i, p in enumerate(P):
        a = P[i - 1] if i else None
        b = P[i + 1] if i < len(P) - 1 else None
        d = Vector((0, 0))
        if a is not None: d += (p - a).normalized()
        if b is not None: d += (b - p).normalized()
        d.normalize()
        k = 1.0
        if a is not None and b is not None:
            k = 1 / max(.5, (p - a).normalized().dot(d))
        nrm = Vector((-d.y, d.x)) * t / 2 * k
        L.append(tuple(p + nrm)); R.append(tuple(p - nrm))
    return L + R[::-1]


class Gun:
    def __init__(self):
        self.parts = {'body': [], 'mag': [], 'bolt': [], 'lens': [], 'lever': [], 'barrels': [], 'pump': [], 'shell': []}   # shell: tinted see-through part of the magazine
        self.node = 'body'
        self.empties = {}
        self.origins = {}      # node -> own origin in mm (default: weapon origin)
        self.slots = []

    # --- mesh creation
    def _obj(self, bm, mat, bevel=0, seg=1, sharp=32, cuts=None, ang=30):
        bmesh.ops.scale(bm, vec=(MM, MM, MM), verts=bm.verts)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        me = bpy.data.meshes.new('p'); bm.to_mesh(me); bm.free()
        ob = bpy.data.objects.new('p', me); bpy.context.collection.objects.link(ob)
        if not me.materials: me.materials.append(M(mat))
        for p in ob.data.polygons: p.use_smooth = True
        if bevel and bevel < .75: bevel = 0          # baked bevel normal is enough
        if bevel:
            md = ob.modifiers.new('v', 'BEVEL'); md.width = bevel * MM; md.segments = seg
            md.limit_method = 'ANGLE'; md.angle_limit = radians(ang); md.harden_normals = not cuts
            md.miter_outer = 'MITER_SHARP'; md.use_clamp_overlap = True
            self._apply(ob)
        else:
            ob.data.set_sharp_from_angle(angle=radians(sharp))
        if cuts:
            # cut after bevelling: slot edges stay sharp in the mesh, the baked bevel normal rounds them
            for c in cuts:
                md = ob.modifiers.new('b', 'BOOLEAN'); md.operation = 'DIFFERENCE'; md.object = c; md.solver = 'EXACT'
                md.material_mode = 'TRANSFER'
            self._apply(ob)
            bm = bmesh.new(); bm.from_mesh(ob.data)
            bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=5e-6)
            bmesh.ops.dissolve_limit(bm, angle_limit=radians(1), verts=bm.verts, edges=bm.edges, delimit={'MATERIAL'})
            bm.to_mesh(ob.data); bm.free()
            for p in ob.data.polygons: p.use_smooth = True
            ob.data.set_sharp_from_angle(angle=radians(50 if bevel else sharp))
            if bevel:
                md = ob.modifiers.new('w', 'WEIGHTED_NORMAL'); md.keep_sharp = True; md.weight = 100; md.mode = 'FACE_AREA'
                self._apply(ob)
        for p in ob.data.polygons: p.use_smooth = True
        self.parts[self.node].append(ob)
        return ob

    def _apply(self, ob):
        dg = bpy.context.evaluated_depsgraph_get()
        me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
        ob.modifiers.clear(); ob.data = me

    # --- primitives
    def prism(self, yz, x0, x1, mat, bevel=.8, cham=0, **k):
        """Side profile (y,z) extruded across X. cham = chamfer of the side outline."""
        bm = bmesh.new()
        if cham:
            # inset the caps: 4 rings
            C = [Vector(p) for p in yz]
            ins = inset(C, cham)
            rings = [(x0, ins), (x0 + cham, C), (x1 - cham, C), (x1, ins)]
        else:
            rings = [(x0, yz), (x1, yz)]
        vs = [[bm.verts.new((x, p[0], p[1])) for p in r] for x, r in rings]
        self._skin(bm, vs)
        return self._obj(bm, mat, bevel, **k)

    def xsec(self, xz, y0, y1, mat, bevel=.8, scale1=1, **k):
        """Cross section (x,z) extruded along Y."""
        bm = bmesh.new()
        cx = sum(p[0] for p in xz) / len(xz); cz = sum(p[1] for p in xz) / len(xz)
        vs = [[bm.verts.new((p[0], y0, p[1])) for p in xz],
              [bm.verts.new((cx + (p[0] - cx) * scale1, y1, cz + (p[1] - cz) * scale1)) for p in xz]]
        self._skin(bm, vs)
        return self._obj(bm, mat, bevel, **k)

    def plan(self, xy, z0, z1, mat, bevel=.8, **k):
        bm = bmesh.new()
        self._skin(bm, [[bm.verts.new((p[0], p[1], z)) for p in xy] for z in (z0, z1)])
        return self._obj(bm, mat, bevel, **k)

    def _skin(self, bm, vs, caps=True, closed=False):
        n = len(vs[0])
        for a, b in zip(vs, vs[1:]):
            for i in range(n):
                bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
        if caps:
            bm.faces.new(vs[0][::-1]); bm.faces.new(vs[-1])

    def box(self, c, s, mat, bevel=.8, rot=None, **k):
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1)
        bmesh.ops.scale(bm, vec=s, verts=bm.verts)
        if rot: bmesh.ops.rotate(bm, cent=(0, 0, 0), matrix=rot, verts=bm.verts)
        bmesh.ops.translate(bm, vec=c, verts=bm.verts)
        return self._obj(bm, mat, bevel, **k)

    def loft(self, rings, mat, bevel=0, mats=None, **k):
        """rings: list of lists of 3D points (same count)."""
        bm = bmesh.new()
        vs = [[bm.verts.new(p) for p in r] for r in rings]
        self._skin(bm, vs)
        return self._obj(bm, mat, bevel, **k)

    def lathe(self, prof, mat, c=(0, 0), n=24, axis='Y', bevel=0, closed=False, phase=0, o=None, **k):
        """prof: [(pos along axis, radius)]. c = the two other coordinates (x,z for Y axis). closed: tube loop."""
        bm = bmesh.new(); rings = []
        for t, r in prof:
            ring = []
            for i in range(n):
                a = 2 * pi * (i + phase) / n
                u, v = r * cos(a), r * sin(a)
                p = {'Y': (c[0] + u, t, c[1] + v), 'X': (t, c[0] + u, c[1] + v), 'Z': (c[0] + u, c[1] + v, t)}[axis]
                ring.append(bm.verts.new(p))
            rings.append(ring)
        if closed:
            self._skin(bm, rings + [rings[0]], caps=False)
        else:
            self._skin(bm, rings)
        if o is not None: bmesh.ops.transform(bm, matrix=o, verts=bm.verts)
        return self._obj(bm, mat, bevel, **k)

    def cyl(self, p, r, l, axis, mat, n=16, bevel=0, **k):
        """Cylinder centred on p."""
        i = 'XYZ'.index(axis)
        c = [p[j] for j in range(3) if j != i]
        b = bevel
        if b:
            prof = [(p[i] - l / 2, r - b), (p[i] - l / 2 + b, r), (p[i] + l / 2 - b, r), (p[i] + l / 2, r - b)]
        else:
            prof = [(p[i] - l / 2, r), (p[i] + l / 2, r)]
        return self.lathe(prof, mat, c, n, axis, 0, sharp=50 if b else 32, **k)

    def screw(self, p, r=2.6, side=1, mat='steel', axis='X', n=10):
        """Socket head: raised rim and a sunken hex centre. side = facing direction on the axis."""
        i = 'XYZ'.index(axis); c = [p[j] for j in range(3) if j != i]; s = side
        t = p[i]
        return self.lathe([(t - .6 * s, r), (t + .9 * s, r * .92), (t + .9 * s, r * .52), (t - .3 * s, r * .42)], mat, c, n, axis, sharp=40)

    def rod(self, a, b, r, mat, n=8, r2=None):
        a, b = Vector(a), Vector(b); d = b - a
        o = Matrix.Translation(a) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4()
        return self.lathe([(0, r), (d.length, r2 or r)], mat, (0, 0), n, 'Z', o=o)

    def rail(self, y0, y1, z, mat='metal', x=0, w=21.2, h=8, pitch=10, up=1, axis='z', slot=5.2):
        """Accessory rail: trapezoid strip plus lugs."""
        u = up
        base = [(x - 7.6, z), (x + 7.6, z), (x + 7.6, z + u * h * .45), (x - 7.6, z + u * h * .45)]
        ob = [self.xsec(base, y0, y1, mat, 0)]
        t = [(x - w / 2, z + u * h * .48), (x + w / 2, z + u * h * .48), (x + w / 2, z + u * h * .72), (x + w / 2 - 2.6, z + u * h), (x - w / 2 + 2.6, z + u * h), (x - w / 2, z + u * h * .72)]
        y = y0
        while y + pitch - slot <= y1 + .1:
            ob.append(self.xsec(t, y, y + pitch - slot, mat, 0)); y += pitch
        return ob

    # --- cutters (not added to the gun)
    def cutter(self, fn):
        n = self.node; self.parts['_c'] = []; self.node = '_c'
        fn(); r = self.parts.pop('_c'); self.node = n
        for o in r: o.hide_render = True
        return r

    def slot_cut(self, c, l, h, d, axis='X', mat='dark', n=2):
        """Obround slot: l along Y, h across, d depth along axis."""
        if axis == 'X':
            return self.prism(fillet([(c[1] - l / 2, c[2] - h / 2), (c[1] + l / 2, c[2] - h / 2), (c[1] + l / 2, c[2] + h / 2), (c[1] - l / 2, c[2] + h / 2)], h * .49, n), c[0] - d / 2, c[0] + d / 2, mat, 0)
        return self.plan(fillet([(c[0] - h / 2, c[1] - l / 2), (c[0] + h / 2, c[1] - l / 2), (c[0] + h / 2, c[1] + l / 2), (c[0] - h / 2, c[1] + l / 2)], h * .49, n), c[2] - d / 2, c[2] + d / 2, mat, 0)

    def rot(self, obs, axis, deg, piv):
        m = Matrix.Translation(Vector(piv) * MM) @ Matrix.Rotation(radians(deg), 4, axis) @ Matrix.Translation(-Vector(piv) * MM)
        for o in (obs if isinstance(obs, list) else [obs]): o.data.transform(m)
        return obs

    # --- shared grip: 34 x 50 mm, raked 15 deg, origin in the centre
    def grip(self, top=48, bot=-58, mat='poly', side='stipple', flare=3, w=34, d=50, cap=True):
        rake = math.tan(radians(15))
        rings = []
        zs = [bot, bot + 3, bot + 16, -30, -12, 6, 22, 34, top]
        for i, z in enumerate(zs):
            yy = z * rake
            dd, ww = d, w
            f = 0; b = 0
            if z <= bot + 3: dd += flare * 2; ww += flare; b = -1
            elif z <= bot + 16: dd += flare
            if z > 20:  # web of the hand and beavertail
                b = -(z - 20) * .30; f = -(z - 20) * .06; ww -= (z - 20) * .06
            if i == 0: dd -= 4; ww -= 4
            y0, y1 = yy - dd / 2 + b, yy + dd / 2 + f
            rr = ww * .43
            pts = fillet([(-ww / 2, y0, ww * .47), (ww / 2, y0, ww * .47), (ww / 2, y1, rr * .8), (-ww / 2, y1, rr * .8)], rr, 4)
            rings.append([(p[0], p[1], z) for p in pts])
        g = self.loft(rings, mat, sharp=50)
        # raised textured side panels
        if side:
            for s in (1, -1):
                pr = fillet([(bot + 10, 16), (bot + 10, -14), (26, -9), (30, 11)], 5, 3)
                yz = [(z * rake + y, z) for z, y in pr]
                x = w / 2
                self.prism(yz, s * (x - 3.2), s * (x + .9), side, .7)
            for z in range(int(bot) + 14, 26, 6):  # front strap ribs
                yy = z * rake + d / 2
                self.xsec(rrect(15, 3, 1.4, 2, 0, z), yy - 2, yy + .9, mat, .5)
        return g

    def trigger(self, y=48, z=44, h=24, mat='steel', w=7):
        P = [(y - 3, z + 4), (y - 1, z - 4), (y - 1, z - 10), (y + 1.5, z - h + 5), (y + 5, z - h)]
        return self.prism(ribbon(P, 4.2), -w / 2, w / 2, mat, .9)

    def guard(self, y0=20, y1=80, z=44, low=15, mat='poly', w=12, t=3.6, slope=8):
        P = [(y0, low + 3), (y0 + 9, low), (y1 - 12, low), (y1 - 3, low + slope), (y1, z)]
        return self.prism(ribbon(P, t), -w / 2, w / 2, mat, 1.1)

    def empty(self, name, p):
        self.empties[name] = Vector(p) * MM


def inset(P, d):
    """Inset a 2D polygon (either orientation)."""
    area = sum(P[i - 1].x * P[i].y - P[i].x * P[i - 1].y for i in range(len(P)))
    s = 1 if area > 0 else -1
    out, n = [], len(P)
    for i in range(n):
        a, p, b = P[i - 1], P[i], P[(i + 1) % n]
        u, v = (p - a).normalized(), (b - p).normalized()
        nu, nv = Vector((-u.y, u.x)) * s, Vector((-v.y, v.x)) * s
        m = nu + nv
        k = d * 2 / max(m.length_squared, .6)
        out.append(p + m * k)
    return out


# ------------------------------------------------------------------ materials
PAL = {}      # name -> dict, filled by the weapon script
_mats = {}


def M(name):
    if name in _mats: return _mats[name]
    m = bpy.data.materials.new('src_' + name); _mats[name] = m
    return m


DEFAULT = dict(col=(.06, .062, .066), col2=None, rough=.48, metal=1.0, wear=.7, wear_col=(.42, .42, .43), dirt=.6, dirt_col=(.09, .075, .055),
               grain=.25, grain_scale=2600, scratch=.35, stipple=0, emit=0, bev=.7,
               fine=0, cloud=1, diamond=0, wood=None, brush=None)


def build_mats(decals, size_hint=.002):
    for name, m in _mats.items():
        d = dict(DEFAULT); d.update(PAL.get(name, {}))
        make_mat(m, d, decals)


def make_mat(m, d, decals):
    m.use_nodes = True
    nt = m.node_tree; N = nt.nodes; L = nt.links; N.clear()

    def nd(t, **k):
        n = N.new(t)
        for a, b in k.items(): setattr(n, a, b)
        return n

    def math_(op, a, b=0.0, clamp=False):
        n = nd('ShaderNodeMath', operation=op, use_clamp=clamp)
        for i, v in enumerate((a, b)):
            if isinstance(v, (int, float)): n.inputs[i].default_value = v
            else: L.new(v, n.inputs[i])
        return n.outputs[0]

    def mix(f, a, b):
        n = nd('ShaderNodeMix', data_type='RGBA')
        for i, v in ((0, f), (6, a), (7, b)):
            if isinstance(v, (int, float)): n.inputs[i].default_value = v
            elif isinstance(v, tuple): n.inputs[i].default_value = (*v[:3], 1)
            else: L.new(v, n.inputs[i])
        return n.outputs[2]

    def noise(scale, detail=3, vec=None, rough=.55):
        n = nd('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = scale; n.inputs['Detail'].default_value = detail
        n.inputs['Roughness'].default_value = rough
        L.new(vec or pos, n.inputs['Vector']); return n.outputs[0]

    def ramp(v, a, b):
        n = nd('ShaderNodeMapRange', clamp=True); n.interpolation_type = 'SMOOTHSTEP'
        L.new(v, n.inputs[0]); n.inputs[1].default_value = a; n.inputs[2].default_value = b
        return n.outputs[0]

    geo = nd('ShaderNodeNewGeometry'); pos = geo.outputs['Position']
    # --- edge mask from a wide bevel, cavity from AO
    bv = nd('ShaderNodeBevel', samples=6); bv.inputs[0].default_value = .0016
    dot = nd('ShaderNodeVectorMath', operation='DOT_PRODUCT'); L.new(bv.outputs[0], dot.inputs[0]); L.new(geo.outputs['Normal'], dot.inputs[1])
    edge = math_('SUBTRACT', 1, dot.outputs['Value'])
    ao = nd('ShaderNodeAmbientOcclusion', samples=8, only_local=False); ao.inputs['Distance'].default_value = .03
    ao2 = nd('ShaderNodeAmbientOcclusion', samples=4); ao2.inputs['Distance'].default_value = .004
    big, mid, fine = noise(38, 4), noise(230, 4), noise(900, 3)
    st = nd('ShaderNodeMapping'); st.inputs['Rotation'].default_value = (.5, .3, .15); st.inputs['Scale'].default_value = (900, 28, 900)
    L.new(pos, st.inputs['Vector']); streak = noise(1.4, 2, st.outputs[0])
    st2 = nd('ShaderNodeMapping'); st2.inputs['Rotation'].default_value = (1.1, -.4, .3); st2.inputs['Scale'].default_value = (1400, 1400, 45)
    L.new(pos, st2.inputs['Vector']); streak2 = noise(1.1, 2, st2.outputs[0])
    scr = math_('MAXIMUM', ramp(streak, .70, .76), ramp(streak2, .71, .77))
    scr = math_('MULTIPLY', scr, ramp(big, .45, .62))
    scr = math_('MULTIPLY', scr, d['scratch'])
    # edge wear, broken up by noise and held back in cavities
    w = math_('ADD', math_('MULTIPLY', edge, 5.0), math_('SUBTRACT', math_('MULTIPLY', mid, 1.15), .98))
    w = math_('ADD', w, math_('SUBTRACT', math_('MULTIPLY', big, .7), .38))
    w = math_('MULTIPLY', ramp(w, .12, .55), ramp(ao2.outputs[1], .55, .8))
    w = math_('MULTIPLY', w, d['wear'])
    wear = math_('MAXIMUM', w, scr, True)
    cav = math_('MULTIPLY', ramp(math_('ADD', math_('SUBTRACT', 1, ao.outputs[1]), math_('MULTIPLY', mid, .35)), .45, 1.0), d['dirt'])
    c1 = d['col']; c2 = d['col2'] or tuple(x * 1.45 for x in c1)
    col = mix(ramp(big, .32, .72), c1, c2)
    col = mix(math_('MULTIPLY', ramp(fine, .4, .75), .25), col, tuple(min(1, x * 2.0) for x in c1))
    grain_h = None
    if d['wood']:      # (greyscale photo, size in m, grain along v, darkest, lightest): sawn along the barrel axis
        f, size, turn, lo, hi = d['wood']
        sp = nd('ShaderNodeSeparateXYZ'); L.new(pos, sp.inputs[0])
        a_ = math_('DIVIDE', sp.outputs[1], size); b_ = math_('DIVIDE', math_('ADD', sp.outputs[2], math_('MULTIPLY', sp.outputs[0], .8)), size)
        cb = nd('ShaderNodeCombineXYZ'); L.new(b_ if turn else a_, cb.inputs[0]); L.new(a_ if turn else b_, cb.inputs[1])
        tx = nd('ShaderNodeTexImage'); tx.image = bpy.data.images.load(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'tex', f), check_existing=True)
        tx.image.colorspace_settings.name = 'Non-Color'; L.new(cb.outputs[0], tx.inputs[0])
        grain_h = ramp(tx.outputs[0], lo, hi)
        col = mix(grain_h, c1, c2); col = mix(math_('MULTIPLY', ramp(big, .35, .75), .45), col, tuple(x * .45 for x in c1))
    dia = None
    if d['diamond']:   # pitch in mm: hand-cut diamond checkering on the side faces
        sq = nd('ShaderNodeSeparateXYZ'); L.new(pos, sq.inputs[0]); k_ = 1 / (d['diamond'] * MM); zz = math_('MULTIPLY', sq.outputs[2], 1.7)
        dia = math_('MINIMUM', *[ramp(math_('PINGPONG', math_('MULTIPLY', math_(o, sq.outputs[1], zz), k_), .5), .04, .46) for o in ('ADD', 'SUBTRACT')])
        col = mix(dia, tuple(x * .30 for x in c1), col)
    line = None
    if d['brush']:     # (scale xyz, amount): directional grinding lines
        mp = nd('ShaderNodeMapping'); mp.inputs['Scale'].default_value = d['brush'][0]; mp.inputs['Rotation'].default_value = d['brush'][2] if len(d['brush']) > 2 else (0, 0, 0)
        L.new(pos, mp.inputs['Vector']); line = math_('SUBTRACT', noise(1.0, 4, mp.outputs[0], .7), .5)
        col = mix(math_('MULTIPLY', ramp(line, -.12, .16), .55), tuple(x * .72 for x in c1), c2)
    # printed markings
    paint = None; cutin = None
    for im, side, y0, z0, wd, ht, dcol, *flag in decals:
        sep = nd('ShaderNodeSeparateXYZ'); L.new(pos, sep.inputs[0])
        nsep = nd('ShaderNodeSeparateXYZ'); L.new(geo.outputs['Normal'], nsep.inputs[0])
        u = math_('DIVIDE', math_('SUBTRACT', sep.outputs[1], y0 * MM), wd * MM)
        if side > 0: u = math_('SUBTRACT', 1, math_('SUBTRACT', 1, u))
        else: u = math_('SUBTRACT', 1, u)
        v = math_('DIVIDE', math_('SUBTRACT', sep.outputs[2], z0 * MM), ht * MM)
        cb = nd('ShaderNodeCombineXYZ'); L.new(u, cb.inputs[0]); L.new(v, cb.inputs[1])
        t = nd('ShaderNodeTexImage', extension='CLIP'); t.image = im; L.new(cb.outputs[0], t.inputs[0])
        k = math_('MULTIPLY', t.outputs[1], math_('GREATER_THAN', math_('MULTIPLY', nsep.outputs[0], side), .85))
        if flag:       # engraved: sunk into the metal and darkened, not painted
            col = mix(math_('MULTIPLY', k, .75), col, dcol); cutin = k if cutin is None else math_('MAXIMUM', cutin, k); continue
        k = math_('MULTIPLY', k, ramp(math_('ADD', mid, math_('MULTIPLY', fine, .4)), .42, .62))
        k = math_('MULTIPLY', k, .85)
        col = mix(k, col, dcol); paint = k if paint is None else math_('MAXIMUM', paint, k)
        wear = math_('MULTIPLY', wear, math_('SUBTRACT', 1, math_('MULTIPLY', k, .5)))
    col = mix(cav, col, d['dirt_col'])
    if d['fine']:      # thinned finish around the bare metal, dust film and small stains
        halo = math_('MULTIPLY', ramp(math_('ADD', math_('MULTIPLY', edge, 4.0), math_('SUBTRACT', math_('MULTIPLY', mid, 1.3), .85)), .0, .5), .45 * d['fine'])
        col = mix(halo, col, tuple(a * .6 + b * .4 for a, b in zip(c2, d['wear_col'])))
        film = noise(75, 6, None, .72); spots = ramp(noise(420, 2), .66, .74)
        col = mix(math_('MULTIPLY', ramp(film, .52, .80), .30 * d['fine']), col, tuple(x * .8 for x in d['dirt_col']))
        col = mix(math_('MULTIPLY', spots, .22 * d['fine']), col, tuple(x * .5 for x in c1))
    col = mix(wear, col, d['wear_col'])
    if d['emit']: col = mix(0.0, d['col'], d['col'])
    # roughness / metal
    r = math_('ADD', d['rough'], math_('MULTIPLY', math_('SUBTRACT', big, .5), .28 * d['cloud']))
    r = math_('ADD', r, math_('MULTIPLY', math_('SUBTRACT', mid, .5), .22 * d['cloud']))
    r = math_('ADD', r, math_('MULTIPLY', cav, .25))
    r = math_('SUBTRACT', r, math_('MULTIPLY', wear, .12 if d['metal'] > .5 else .04))
    if d['fine']: r = math_('ADD', r, math_('MULTIPLY', math_('SUBTRACT', film, .5), .42 * d['fine'])); r = math_('ADD', r, math_('MULTIPLY', spots, .10))
    if line is not None: r = math_('ADD', r, math_('MULTIPLY', line, .5 * d['brush'][1]))
    if cutin is not None: r = math_('ADD', r, math_('MULTIPLY', cutin, .25))
    r = math_('MINIMUM', math_('MAXIMUM', r, .16), .96)
    met = math_('SUBTRACT', d['metal'], math_('MULTIPLY', cav, .6), True)
    if d['metal'] < .5 and d.get('wear_metal'): met = math_('MAXIMUM', met, math_('MULTIPLY', wear, d['wear_metal']))
    if paint is not None: met = math_('MULTIPLY', met, math_('SUBTRACT', 1, paint))
    aov = math_('POWER', ao.outputs[1], 1.0)
    comb = nd('ShaderNodeCombineColor'); L.new(aov, comb.inputs[0]); L.new(r, comb.inputs[1]); L.new(met, comb.inputs[2])
    # normal: small rounded edges + grain
    bv2 = nd('ShaderNodeBevel', samples=6); bv2.inputs[0].default_value = d['bev'] * MM
    h = math_('MULTIPLY', noise(d['grain_scale'], 2), d['grain'])
    if d['stipple']:
        vo = nd('ShaderNodeTexVoronoi'); vo.inputs['Scale'].default_value = 850; L.new(pos, vo.inputs['Vector'])
        bump = math_('SUBTRACT', 1, ramp(vo.outputs['Distance'], .15, .62))
        h = math_('ADD', h, math_('MULTIPLY', bump, d['stipple']))
    if dia is not None: h = math_('ADD', h, math_('MULTIPLY', dia, 2.6))
    if grain_h is not None: h = math_('ADD', h, math_('MULTIPLY', grain_h, .9))
    if line is not None: h = math_('ADD', h, math_('MULTIPLY', line, 1.6 * d['brush'][1]))
    if cutin is not None: h = math_('SUBTRACT', h, math_('MULTIPLY', cutin, 2.2))
    h = math_('SUBTRACT', h, math_('MULTIPLY', wear, .25))
    bp = nd('ShaderNodeBump'); bp.inputs['Strength'].default_value = .55; bp.inputs['Distance'].default_value = .00025
    L.new(h, bp.inputs['Height']); L.new(bv2.outputs[0], bp.inputs['Normal'])

    em = nd('ShaderNodeEmission', name='EM'); out = nd('ShaderNodeOutputMaterial', name='OUT')
    pr = nd('ShaderNodeBsdfPrincipled', name='PR')
    L.new(col, pr.inputs['Base Color']); L.new(r, pr.inputs['Roughness']); L.new(met, pr.inputs['Metallic']); L.new(bp.outputs[0], pr.inputs['Normal'])
    m['col'] = 1
    # keep references by node name
    a = nd('NodeReroute', name='S_COL'); L.new(col, a.inputs[0])
    b = nd('NodeReroute', name='S_ORM'); L.new(comb.outputs[0], b.inputs[0])
    nd('ShaderNodeTexImage', name='BAKE')
    L.new(pr.outputs[0], out.inputs[0])


def set_pass(mats, which, img):
    for m in mats:
        N, L = m.node_tree.nodes, m.node_tree.links
        b = N['BAKE']; b.image = img; N.active = b
        for n in N: n.select = False
        b.select = True
        if which in ('S_COL', 'S_ORM'):
            L.new(N[which].outputs[0], N['EM'].inputs[0]); L.new(N['EM'].outputs[0], N['OUT'].inputs[0])
        else:
            L.new(N['PR'].outputs[0], N['OUT'].inputs[0])


# ------------------------------------------------------------------ finalize
def join(obs, name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    if len(obs) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active; o.name = name; o.data.name = name
    return o


def cull_hidden(o, rays=72, far=.6):
    """Delete faces that no ray can leave from: backs of parts sunk into other parts."""
    from mathutils.bvhtree import BVHTree
    bm = bmesh.new(); bm.from_mesh(o.data); bm.normal_update()
    bv = BVHTree.FromBMesh(bm)
    ga = pi * (3 - 5 ** .5)
    D = [Vector((cos(ga * i) * (1 - (2 * (i + .5) / rays - 1) ** 2) ** .5, sin(ga * i) * (1 - (2 * (i + .5) / rays - 1) ** 2) ** .5, 2 * (i + .5) / rays - 1)) for i in range(rays)]
    dead = []
    for f in bm.faces:
        c, n = f.calc_center_median(), f.normal
        P = [c] + [c.lerp(v.co, .93) for v in f.verts] + [c.lerp((e.verts[0].co + e.verts[1].co) / 2, .9) for e in f.edges]
        if len(P) > 24: P = P[::len(P) // 24 + 1]
        for e in f.edges:         # long thin faces: only a part of them may be covered by a band or a ring
            m = int(e.calc_length() / .012)
            if m > 2: P += [c.lerp(e.verts[0].co.lerp(e.verts[1].co, (i + .5) / m), .9) for i in range(m)]
        ok = False
        for p in P:
            q = p + n * 2e-5
            for d in D:
                if d.dot(n) > .02 and bv.ray_cast(q, d, far)[0] is None: ok = True; break
            if ok: break
        if not ok: dead.append(f)
    k = len(dead); bmesh.ops.delete(bm, geom=dead, context='FACES')
    bm.to_mesh(o.data); bm.free(); print('culled', o.name, k, flush=True)


def split_folds(o, res=4096):
    """Smart UV can lay an outer face and an inner wall that looks the same way on top of each other. Regrow every island face by face and move whatever would cover the island itself to an island of its own."""
    import numpy as np
    from collections import deque
    me = o.data; U = np.zeros(len(me.loops) * 2); me.uv_layers.active.data.foreach_get('uv', U); U = U.reshape(-1, 2)
    key = lambda l: (round(U[l][0], 6), round(U[l][1], 6)); E = {}
    for p in me.polygons:
        L = list(p.loop_indices)
        for a, b in zip(L, L[1:] + L[:1]): E.setdefault(frozenset(((me.loops[a].vertex_index, key(a)), (me.loops[b].vertex_index, key(b)))), []).append(p.index)
    near = [set() for _ in me.polygons]
    for f in E.values():
        for x in f: near[x].update(f)
    def cover(i):
        t = U[list(me.polygons[i].loop_indices)] * res; c = lambda a, b, x, y: (b[0] - a[0]) * (y - a[1]) - (b[1] - a[1]) * (x - a[0])
        s_ = np.sign(c(t[0], t[1], *t[2])); x0, y0 = np.maximum(np.floor(t.min(0)).astype(int), 0); x1, y1 = np.minimum(np.ceil(t.max(0)).astype(int), res)
        X, Y = np.meshgrid(np.arange(x0, x1), np.arange(y0, y1)); k = np.ones(X.shape, bool)
        for a in range(3): k &= c(t[a], t[(a + 1) % 3], X + .5, Y + .5) * s_ > 1e-6
        return Y[k], X[k]
    own = np.full((res, res), -1, np.int32); part = {}; n = 0; todo = deque(sorted(range(len(near)), key=lambda i: -me.polygons[i].area))
    while todo:
        i = todo.popleft()
        if i in part: continue
        q = deque([i]); seen = {i}
        while q:
            f = q.popleft(); y, x = cover(f)
            if (own[y, x] == n).sum() > 2: continue
            own[y, x] = n; part[f] = n
            for m in near[f]:
                if m not in part and m not in seen: seen.add(m); q.append(m)
        n += 1
    for p in me.polygons:
        for l in p.loop_indices: U[l] += (2 * (part[p.index] % 40), 2 * (part[p.index] // 40))      # far apart, the packing brings them back
    me.uv_layers.active.data.foreach_set('uv', U.ravel()); return n


def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)


def final_mat(name, bc, orm, nor):
    m = bpy.data.materials.new(name); m.use_nodes = True
    N, L = m.node_tree.nodes, m.node_tree.links
    p = N['Principled BSDF']
    t1, t2, t3 = (N.new('ShaderNodeTexImage') for _ in range(3))
    t1.image, t2.image, t3.image = bc, orm, nor
    s = N.new('ShaderNodeSeparateColor'); L.new(t2.outputs[0], s.inputs[0])
    L.new(t1.outputs[0], p.inputs['Base Color']); L.new(s.outputs[1], p.inputs['Roughness']); L.new(s.outputs[2], p.inputs['Metallic'])
    nm = N.new('ShaderNodeNormalMap'); L.new(t3.outputs[0], nm.inputs['Color']); L.new(nm.outputs[0], p.inputs['Normal'])
    g = bpy.data.node_groups.get('glTF Material Output')
    if not g:
        g = bpy.data.node_groups.new('glTF Material Output', 'ShaderNodeTree')
        g.interface.new_socket('Occlusion', in_out='INPUT', socket_type='NodeSocketFloat')
    gn = N.new('ShaderNodeGroup'); gn.node_tree = g; L.new(s.outputs[0], gn.inputs[0])
    return m


def images(res):
    r = []
    for n, nc in (('basecolor', False), ('orm', True), ('normal', True)):
        i = bpy.data.images.new(n, res, res, alpha=False, float_buffer=False)
        i.colorspace_settings.name = 'Non-Color' if nc else 'sRGB'
        r.append(i)
    return r


def bake_all(obs, mats, res, samples, threads=6, sel_active=False, **kw):
    import time
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'; sc.cycles.samples = samples; sc.cycles.use_denoising = False
    sc.cycles.use_adaptive_sampling = False
    sc.render.threads_mode = 'FIXED'; sc.render.threads = int(os.environ.get('WPN_THREADS', threads))
    sc.render.bake.margin = max(4, res // 200); sc.render.bake.margin_type = 'EXTEND'
    ims = images(res)
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    for im, w in zip(ims, ('S_COL', 'S_ORM', 'N')):
        t = time.time(); set_pass(mats, w, im); sc.cycles.samples = max(4, samples // 2) if w == 'N' else samples
        if w == 'N': bpy.ops.object.bake(type='NORMAL', normal_space='TANGENT', use_clear=True, **kw)
        else: bpy.ops.object.bake(type='EMIT', use_clear=True, **kw)
        im.pack(); print('BAKE', w, round(time.time() - t, 1), 's', flush=True)
    return ims


def export(path, q=88):
    bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', export_image_format='WEBP', export_image_quality=q,
                              export_yup=True, export_apply=False, export_normals=True, export_tangents=False,
                              export_cameras=False, export_lights=False, export_animations=False, export_skins=False,
                              export_morph=False, export_extras=False, use_selection=True)


def finish(g, gid, out, res=2048, samples=8, max_tris=12000, decals=(), emissive=None):
    """Join, unwrap, bake, reassign the final materials and export."""
    for o in list(bpy.data.objects):
        if o.hide_render and o.name.startswith('p'): bpy.data.objects.remove(o)
    obs = {n: join(g.parts[n], n) for n in ('body', 'mag', 'bolt', 'lever', 'barrels', 'pump') if g.parts[n]}
    shell = join(g.parts['shell'], 'shell') if g.parts['shell'] else None
    if shell:
        shell.hide_render = True; md = shell.modifiers.new('t', 'TRIANGULATE'); md.keep_custom_normals = True; g._apply(shell)
    lens = join(g.parts['lens'], 'lens') if g.parts['lens'] else None
    if lens:
        lens.hide_render = True
        bm = bmesh.new(); bm.from_mesh(lens.data); bm.normal_update()
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.normal.y > -.9], context='FACES'); bm.to_mesh(lens.data); bm.free()
    for o in list(obs.values()) + ([lens] if lens else []):
        md = o.modifiers.new('t', 'TRIANGULATE'); md.keep_custom_normals = True
        g._apply(o)
    for o in obs.values(): cull_hidden(o)
    tot = {n: tris(o) for n, o in obs.items()}
    print('TRIS', gid, tot, sum(tot.values()), 'lens', tris(lens) if lens else 0, flush=True)
    L = list(obs.values())
    bpy.ops.object.select_all(action='DESELECT')
    for o in L:
        o.select_set(True)
        for u in list(o.data.uv_layers): o.data.uv_layers.remove(u)
        o.data.uv_layers.new(name='UVMap')
    bpy.context.view_layer.objects.active = L[0]
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=radians(60), island_margin=.0015, area_weight=.2, correct_aspect=False, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode='OBJECT'); print('ISLANDS', [split_folds(o) for o in L], flush=True); bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.uv.select_all(action='SELECT')
    bpy.ops.uv.pack_islands(rotate=True, margin_method='FRACTION', margin=.0022, shape_method='AABB')
    bpy.ops.object.mode_set(mode='OBJECT')
    ims_d = []
    for f, *rest in decals: ims_d.append((bpy.data.images.load(f, check_existing=True), *rest))
    build_mats(ims_d)
    mats = {m for o in L for m in o.data.materials if m}
    ims = bake_all(L, mats, res, samples)
    gun = final_mat('gun', *ims)
    em = None
    if emissive:
        em = bpy.data.materials.new('emissive'); em.use_nodes = True
        p = em.node_tree.nodes['Principled BSDF']
        p.inputs['Base Color'].default_value = (*emissive, 1); p.inputs['Emission Color'].default_value = (*emissive, 1); p.inputs['Emission Strength'].default_value = 2.0
    for o in L:
        glow = [i for i, m in enumerate(o.data.materials) if m and m.name == 'src_glow']
        idx = [p.material_index in glow for p in o.data.polygons]
        o.data.materials.clear(); o.data.materials.append(gun)
        if any(idx): o.data.materials.append(em)
        for p, k in zip(o.data.polygons, idx): p.material_index = 1 if k else 0
    if shell:          # becomes a second primitive of the magazine, material `smoke`
        sm = bpy.data.materials.new('smoke'); sm.use_nodes = True; p = sm.node_tree.nodes['Principled BSDF']
        p.inputs['Base Color'].default_value = (.20, .16, .11, 1); p.inputs['Alpha'].default_value = .38; p.inputs['Roughness'].default_value = .22; p.inputs['Metallic'].default_value = 0
        shell.data.materials.clear(); shell.data.materials.append(sm); shell.hide_render = False
        for u in list(shell.data.uv_layers): shell.data.uv_layers.remove(u)
        shell.data.uv_layers.new(name='UVMap')
        for p in shell.data.polygons: p.material_index = 0
        join([obs['mag'], shell], 'mag')
    if lens:
        gm = bpy.data.materials.new('glass'); gm.use_nodes = True; gm.use_backface_culling = False
        p = gm.node_tree.nodes['Principled BSDF']
        p.inputs['Base Color'].default_value = (.35, .62, .66, 1); p.inputs['Alpha'].default_value = .06
        p.inputs['Roughness'].default_value = .04; p.inputs['Metallic'].default_value = 0
        lens.data.materials.clear(); lens.data.materials.append(gm)
        for p in lens.data.polygons: p.material_index = 0
        L.append(lens); lens.hide_render = False
    root = bpy.data.objects.new(gid + '_gun' if gid in obs else gid, None); bpy.context.collection.objects.link(root)      # names are unique: `lever` is also a moving part
    for o in L: o.parent = root
    for n, p in g.origins.items():
        v = Vector(p) * MM; obs[n].data.transform(Matrix.Translation(-v)); obs[n].location = v
    for n, p in g.empties.items():
        e = bpy.data.objects.new(n, None); e.empty_display_size = .01; e.location = p; e.parent = root
        bpy.context.collection.objects.link(e)
    bpy.ops.object.select_all(action='SELECT')
    export(out)
    print('EXPORTED', out, os.path.getsize(out) // 1024, 'KB', flush=True)
