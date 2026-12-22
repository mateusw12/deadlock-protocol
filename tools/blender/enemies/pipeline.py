"""parts (SDF) -> high meshes -> low / lod1 -> UV atlas -> Cycles bake -> rigged GLB"""
import os, sys, time
import bpy
import numpy as np
from mathutils import Matrix
import sdf
from sdf import A, F, smoothstep, noise, fbm, smin
from body import BONES, PARENT, Mat

HERE = os.path.dirname(os.path.abspath(__file__))
T0 = time.time()


def log(*a):
    print(f'[{time.time() - T0:6.1f}s]', *a, flush=True)


class Part:
    """subs: [(sdf, Mat)] blended with k (0 = hard union). weight: mode name, ('at', point, mode) or callable."""

    def __init__(self, name, subs, lo, hi, tris, lod=None, vox=.003, k=0., weight='body', under=(), smooth=70, chart=None,
                 paint=None, uv=1.0, margin=.008, shell=None):
        self.__dict__.update(locals())
        self.lod = lod if lod is not None else max(12, int(tris * .18))

    def f(self, P):
        ds = [s[0](P) for s in self.subs]
        r = ds[0]
        for d in ds[1:]:
            r = smin(r, d, self.k) if self.k else np.minimum(r, d)
        return r


def tri(q):
    return np.concatenate([q[:, [0, 1, 2]], q[:, [0, 2, 3]]])


def vnormals(V, T):
    n = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]])
    N = np.zeros_like(V)
    for i in range(3):
        for a in range(3):
            N[:, a] += np.bincount(T[:, i], n[:, a], len(V)).astype(F)
    return N / (np.linalg.norm(N, axis=1, keepdims=True) + 1e-12)


def curvature(V, N, T, it=2):
    e = np.concatenate([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]])
    a, b = e[:, 0], e[:, 1]
    dp = V[b] - V[a]
    k = ((N[b] - N[a]) * dp).sum(1) / ((dp * dp).sum(1) + 1e-12)
    cnt = np.bincount(a, minlength=len(V)) + np.bincount(b, minlength=len(V)) + 1e-9
    c = (np.bincount(a, k, len(V)) + np.bincount(b, k, len(V))) / cnt
    for _ in range(it):
        c = (np.bincount(a, c[b], len(V)) + np.bincount(b, c[a], len(V))) / cnt
    return c.astype(F)


class Grid:
    """coarse union SDF with trilinear sampling, used for AO"""

    def __init__(self, parts, lo, hi, vox=.012):
        self.lo, self.v = np.array(lo, F), vox
        self.n = np.ceil((np.array(hi) - lo) / vox).astype(int)
        g = np.stack(np.meshgrid(*[np.arange(k) for k in self.n], indexing='ij'), -1).reshape(-1, 3)
        P = (self.lo + g * vox).astype(F)
        d = np.full(len(P), .3, F)
        for p in parts:
            m = np.all((P > np.array(p.lo) - .10) & (P < np.array(p.hi) + .10), axis=1)
            if m.any():
                d[m] = np.minimum(d[m], sdf._chunk(p.f, P[m]))
        d = np.minimum(d, P[:, 2])          # ground
        self.d = d.reshape(self.n)

    def __call__(self, P):
        q = np.clip((P - self.lo) / self.v, 0, self.n - 1.001)
        i = q.astype(int); f = q - i
        r = 0
        for a in (0, 1):
            for b in (0, 1):
                for c in (0, 1):
                    w = np.abs(1 - a - f[:, 0]) * np.abs(1 - b - f[:, 1]) * np.abs(1 - c - f[:, 2])
                    r = r + w * self.d[i[:, 0] + a, i[:, 1] + b, i[:, 2] + c]
        return r


def new_mesh(name, V, faces):
    me = bpy.data.meshes.new(name)
    faces = np.asarray(faces, np.int32)
    n = faces.shape[1]
    me.vertices.add(len(V)); me.vertices.foreach_set('co', np.asarray(V, F).ravel())
    me.loops.add(faces.size); me.loops.foreach_set('vertex_index', faces.ravel())
    me.polygons.add(len(faces))
    me.polygons.foreach_set('loop_start', np.arange(0, faces.size, n, dtype=np.int32))
    me.update(calc_edges=True)
    me.polygons.foreach_set('use_smooth', np.ones(len(faces), bool))
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def arrays(ob):
    me = ob.data
    V = np.empty(len(me.vertices) * 3, F); me.vertices.foreach_get('co', V)
    me.calc_loop_triangles()
    T = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('vertices', T)
    return V.reshape(-1, 3), T.reshape(-1, 3)


def decimate(src, name, target):
    ob = src.copy(); ob.data = src.data.copy(); ob.name = name
    bpy.context.scene.collection.objects.link(ob)
    n = sum(len(p.vertices) - 2 for p in ob.data.polygons) if len(ob.data.polygons) < 5000 else 2 * len(ob.data.polygons)
    if len(ob.data.polygons) and len(ob.data.polygons[0].vertices) == 3:
        n = len(ob.data.polygons)
    m = ob.modifiers.new('d', 'DECIMATE'); m.ratio = min(1, target / n); m.use_collapse_triangulate = True
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg))
    ob.modifiers.clear(); ob.data = me; me.name = name
    # drop loose bits
    import bmesh
    bm = bmesh.new(); bm.from_mesh(me)
    bmesh.ops.dissolve_degenerate(bm, dist=1e-5, edges=bm.edges)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bm.to_mesh(me); bm.free()
    return ob


def select(obs, active=None):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = active or obs[0]


def set_attr(me, name, kind, data):
    a = me.attributes.new(name, kind, 'POINT')
    a.data.foreach_set({'FLOAT': 'value', 'FLOAT_VECTOR': 'vector', 'FLOAT_COLOR': 'color'}[kind], np.asarray(data, F).ravel())


# ------------------------------------------------------------------ material
def uber(texdir):
    m = bpy.data.materials.new('uber'); m.use_nodes = True
    nt = m.node_tree; N, L = nt.nodes, nt.links
    N.clear()

    def n(t, **kw):
        x = N.new(t)
        for k, v in kw.items():
            setattr(x, k, v)
        return x

    def attr(name):
        return n('ShaderNodeAttribute', attribute_name=name)

    def math(op, a, b=None, c=None, clamp=False):
        x = n('ShaderNodeMath', operation=op, use_clamp=clamp)
        for i, v in enumerate((a, b, c)):
            if v is None: continue
            if isinstance(v, (int, float)): x.inputs[i].default_value = v
            else: L.new(v, x.inputs[i])
        return x.outputs[0]

    def mix(f, a, b, mode='MIX'):
        x = n('ShaderNodeMix', data_type='RGBA', blend_type=mode)
        for s, v in ((x.inputs[0], f), (x.inputs[6], a), (x.inputs[7], b)):
            if isinstance(v, (int, float)): s.default_value = v
            elif isinstance(v, tuple): s.default_value = (*v, 1)
            else: L.new(v, s)
        return x.outputs[2]

    def nz(scale, detail=3, stretch=None, rough=.55):
        x = n('ShaderNodeTexNoise'); x.inputs['Scale'].default_value = scale; x.inputs['Detail'].default_value = detail
        x.inputs['Roughness'].default_value = rough
        v = rest
        if stretch:
            mp = n('ShaderNodeMapping'); mp.inputs['Scale'].default_value = stretch
            mp.inputs['Rotation'].default_value = (.5, .7, .3)
            L.new(rest, mp.inputs[0]); v = mp.outputs[0]
        L.new(v, x.inputs[0])
        return x.outputs[0]

    rest = attr('rest').outputs['Vector']
    col = attr('col').outputs['Color']
    surf = n('ShaderNodeSeparateColor'); L.new(attr('surf').outputs['Color'], surf.inputs[0])
    rough, metal, wear = surf.outputs[0], surf.outputs[1], surf.outputs[2]
    misc = n('ShaderNodeSeparateColor'); L.new(attr('misc').outputs['Color'], misc.inputs[0])
    ao, cav, dirt = misc.outputs[0], misc.outputs[1], misc.outputs[2]
    tw = n('ShaderNodeSeparateColor'); L.new(attr('tex').outputs['Color'], tw.inputs[0])
    leather = attr('leather').outputs['Fac']

    height, tint = None, None
    for slug, w, scale, hs in (('rough_linen', tw.outputs[0], 1 / .75, 1.), ('denim_fabric_04', tw.outputs[1], 1 / .60, 1.),
                               ('hessian_230', tw.outputs[2], 1 / .42, 1.6), ('fabric_leather_02', leather, 1 / .30, .0)):
        mp = n('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (scale,) * 3; L.new(rest, mp.inputs[0])
        res = []
        for kind in ('disp', 'diff'):
            img = bpy.data.images.load(os.path.join(texdir, f'{slug}_{kind}.jpg'), check_existing=True)
            img.colorspace_settings.name = 'Non-Color'
            t = n('ShaderNodeTexImage', image=img, projection='BOX', projection_blend=.25); L.new(mp.outputs[0], t.inputs[0])
            bw = n('ShaderNodeRGBToBW'); L.new(t.outputs[0], bw.inputs[0])
            px = np.empty(img.size[0] * img.size[1] * 4, F); img.pixels.foreach_get(px)
            g = px.reshape(-1, 4)[:, :3] @ A(.2126, .7152, .0722)
            res.append(math('DIVIDE', math('SUBTRACT', bw.outputs[0], float(g.mean())), float(g.std()) * 4))
        src = res[0] if hs else res[1]
        h = math('MULTIPLY', math('MULTIPLY', src, w), hs or .8)
        t = math('MULTIPLY', math('ADD', math('MULTIPLY', res[1], .75), math('MULTIPLY', res[0], .55 if hs else 0)), w)
        height = h if height is None else math('ADD', height, h)
        tint = t if tint is None else math('ADD', tint, t)

    big, mid, fine = nz(9, 4), nz(38, 4), nz(420, 2)
    val = math('ADD', 1.0, math('MULTIPLY', math('SUBTRACT', big, .5), .60))
    val = math('ADD', val, math('MULTIPLY', math('SUBTRACT', mid, .5), .24))
    val = math('ADD', val, math('MULTIPLY', math('SUBTRACT', fine, .5), .14))
    val = math('ADD', val, math('MULTIPLY', tint, .55))
    # folds: crests lighter, creases darker
    val = math('ADD', val, math('MULTIPLY', math('SUBTRACT', cav, .5), .55))
    aof = math('ADD', .52, math('MULTIPLY', ao, .48))
    val = math('MULTIPLY', val, aof)
    vv = n('ShaderNodeCombineColor')
    for i in range(3): L.new(val, vv.inputs[i])
    c = mix(1.0, col, vv.outputs[0], 'MULTIPLY')
    c = mix(math('MULTIPLY', attr('emis').outputs['Fac'], .75, clamp=True), c, (.01, .012, .014))
    # worn edges + scratches
    edge = math('MULTIPLY', math('SUBTRACT', cav, .555), 9.0, clamp=True)
    edge = math('MULTIPLY', edge, math('MULTIPLY', math('SUBTRACT', math('ADD', mid, math('MULTIPLY', big, .5)), .55), 4.0, clamp=True))
    scr = math('MULTIPLY', math('SUBTRACT', nz(60, 2, (1, 14, 1)), .66), 9.0, clamp=True)
    scr = math('MULTIPLY', scr, math('MULTIPLY', math('SUBTRACT', nz(14, 2), .48), 5., clamp=True))
    w = math('MULTIPLY', math('ADD', edge, math('MULTIPLY', scr, .55)), wear, clamp=True)
    light = mix(.55, col, (.42, .41, .39))
    c = mix(w, c, light)
    # dust / mud
    # coverage grows with the dirt mask, broken up by two noises
    nn = math('ADD', math('MULTIPLY', mid, .6), math('MULTIPLY', big, .4))
    dm = math('MULTIPLY', math('SUBTRACT', math('ADD', nn, math('MULTIPLY', dirt, .62)), .80), 4.5, clamp=True)
    c = mix(math('MULTIPLY', dm, .62), c, (.135, .108, .080))
    r = math('ADD', rough, math('MULTIPLY', math('SUBTRACT', mid, .5), .22))
    r = math('ADD', r, math('MULTIPLY', w, .12))
    r = math('ADD', r, math('MULTIPLY', dm, .25), clamp=True)
    r = math('MAXIMUM', r, .06)
    orm = n('ShaderNodeCombineColor'); L.new(ao, orm.inputs[0]); L.new(r, orm.inputs[1])
    L.new(math('MULTIPLY', metal, math('SUBTRACT', 1.0, math('MULTIPLY', dm, .8))), orm.inputs[2])
    em = mix(1.0, col, attr('emis').outputs['Color'], 'MULTIPLY')
    # bump
    hh = math('ADD', math('MULTIPLY', height, .00055), math('MULTIPLY', math('SUBTRACT', fine, .5), .0004))
    hh = math('SUBTRACT', hh, math('MULTIPLY', w, .0005))
    bp = n('ShaderNodeBump'); bp.inputs['Strength'].default_value = 1.0; bp.inputs['Distance'].default_value = 1.0
    L.new(hh, bp.inputs['Height'])
    bs = n('ShaderNodeBsdfDiffuse'); L.new(bp.outputs[0], bs.inputs['Normal'])
    e = n('ShaderNodeEmission')
    out = n('ShaderNodeOutputMaterial')

    def mode(k):
        for l in list(out.inputs[0].links) + list(e.inputs[0].links): L.remove(l)
        if k == 'normal': L.new(bs.outputs[0], out.inputs[0])
        else:
            L.new({'color': c, 'orm': orm.outputs[0], 'emissive': em}[k], e.inputs[0]); L.new(e.outputs[0], out.inputs[0])
    return m, mode


# ------------------------------------------------------------------ pipeline
def lod_shell(p, V, T):
    """thin cloth: decimate only the outer sheet (both sides would intersect), then mirror it for the inside"""
    lab = p.chart(V[T].mean(1), np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]))
    T = T[lab < 100]
    used = np.zeros(len(V), bool); used[T] = True
    src = new_mesh('sh', V[used], (np.cumsum(used) - 1)[T])
    ob = decimate(src, 'l1_' + p.name, p.lod // (2 if p.shell == 'double' else 1))
    bpy.data.objects.remove(src)
    if p.shell == 'double':
        V, T = arrays(ob); bpy.data.objects.remove(ob)
        ob = new_mesh('l1_' + p.name, np.concatenate([V, V - vnormals(V, T) * .008]), np.concatenate([T, T[:, ::-1] + len(V)]))
    return ob


def surface(p, parts, vox):
    """mesh one part and cull what the parts listed in `under` hide"""
    V, Q = sdf.mesh(p.f, p.lo, p.hi, vox)
    T = tri(Q)
    if np.einsum('ij,ij->i', V[T[:, 0]], np.cross(V[T[:, 1]], V[T[:, 2]])).sum() < 0: T = T[:, ::-1]
    if p.under:
        hid = np.zeros(len(V), bool)
        for u in p.under:
            g = u if callable(u) else next(x for x in parts if x.name == u).f
            hid |= sdf._chunk(g, V) < -p.margin
        T = T[~hid[T].all(1)]
        used = np.zeros(len(V), bool); used[T] = True
        V, T = V[used], (np.cumsum(used) - 1)[T]
    return V, T


def build(name, body, parts, height, out_glb, texdir, res=2048, dirt=1.0, emissive=False, tint=(.0, .0, .0)):
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    sc = bpy.context.scene
    kt, kl = 13850 / sum(p.tris for p in parts), 2550 / sum(p.lod for p in parts)
    for p in parts: p.tris, p.lod = int(p.tris * min(kt, 1.15)), max(8, int(p.lod * kl))
    log('budget scale %.2f' % kt)
    grid = Grid(parts, (-.80, -.45, -.02), (.80, .45, 2.0))
    log('grid')
    highs, lows, lods, W0, W1 = [], [], [], [], []
    zmax = 0
    EXP = 2.5
    for i, p in enumerate(parts):
        sdf.DET[0] = 0.
        Vb, Tb = surface(p, parts, p.vox * 1.25)
        sdf.DET[0] = 1.
        base = new_mesh('base_' + p.name, Vb, Tb)
        V, T = surface(p, parts, p.vox)
        N = vnormals(V, T)
        cv = curvature(V, N, T, 3)
        ao = np.zeros(len(V), F); tw = 0
        for h, w in ((.018, .8), (.04, 1.), (.09, 1.), (.18, .7)):
            ao += w * np.clip(1 - grid(V + N * h + N * .004) / h, 0, 1.3); tw += w
        ao = np.clip(1 - 1.05 * ao / tw, 0, 1) ** 1.1
        # material from the nearest sub shape
        ds = np.stack([s[0](V) for s in p.subs], 1) if len(p.subs) > 1 else np.zeros((len(V), 1))
        b = ds.argmin(1)
        ms = [s[1] for s in p.subs]
        at = {k: np.array([m[k] for m in ms], F)[b] for k in ('col', 'rough', 'metal', 'wear', 'emis', 'tex', 'dirt')}
        z = V[:, 2]
        dz = .62 * smoothstep(.13, .0, z) + .34 * smoothstep(.55, .06, z) + .22 * np.exp(-((z - .52) / .08) ** 2) * (V[:, 1] > 0)
        at['dirt'] = np.maximum(at['dirt'], dirt * np.maximum(dz, .22))
        at['ao'], at['cav'], at['P'], at['N'] = ao, np.clip(.5 + cv * .0022, 0, 1), V, N
        if p.paint: p.paint(V, N, at)
        hi = new_mesh('hi_' + p.name, V, T)
        me = hi.data
        one = np.ones((len(V), 1), F)
        set_attr(me, 'rest', 'FLOAT_VECTOR', V)
        set_attr(me, 'col', 'FLOAT_COLOR', np.hstack([at['col'], one]))
        set_attr(me, 'surf', 'FLOAT_COLOR', np.stack([at['rough'], at['metal'], at['wear'], one[:, 0]], 1))
        set_attr(me, 'misc', 'FLOAT_COLOR', np.stack([at['ao'], at['cav'], at['dirt'], one[:, 0]], 1))
        set_attr(me, 'tex', 'FLOAT_COLOR', np.hstack([at['tex'][:, :3], one]))
        set_attr(me, 'leather', 'FLOAT', at['tex'][:, 3])
        set_attr(me, 'emis', 'FLOAT_COLOR', np.hstack([np.repeat(at['emis'][:, None], 3, 1), one]))
        zmax = max(zmax, z.max())
        lo = decimate(base, 'lo_' + p.name, p.tris)
        bpy.data.objects.remove(base)
        l1 = lod_shell(p, Vb, Tb) if p.shell else decimate(lo, 'l1_' + p.name, p.lod)
        for ob, WW, k in ((lo, W0, 1.0), (l1, W1, .5)):
            Vl, Tl = arrays(ob)
            WW.append(get_weights(body, p, Vl))
            unwrap(ob, p, k)
            ob.location.x = i * EXP
        hi.location.x = i * EXP
        highs.append(hi); lows.append(lo); lods.append(l1)
        log(p.name, 'hi', len(T), 'lo', len(lo.data.polygons), 'lod1', len(l1.data.polygons))
    # atlas
    for o in lods + lows:
        o.data.materials.clear()
    pack(lows + lods)
    log('packed')
    # bake
    m, mode = uber(texdir)
    for h in highs:
        h.data.materials.clear(); h.data.materials.append(m)
    for grp in (highs, lows, lods):
        select(grp); bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
        bpy.ops.object.join()
    H, L0, L1 = highs[0], lows[0], lods[0]
    W = [np.concatenate(W0), np.concatenate(W1)]
    off = np.concatenate([np.full(len(w), .011, F) for w in W0] + [np.full(len(w), .040 if p.shell else .022, F) for w, p in zip(W1, parts)])
    imgs = bake(H, L0, L1, off, m, mode, res, emissive)
    log('baked')
    bpy.data.objects.remove(H)
    # back to place: undo the explosion, scale to the final height
    S = height / float(zmax)
    for o, WW, plist in ((L0, W0, 0), (L1, W1, 1)):
        n = len(o.data.vertices)
        V = np.empty(n * 3, F); o.data.vertices.foreach_get('co', V); V = V.reshape(-1, 3)
        off = np.concatenate([np.full(len(w), i * EXP, F) for i, w in enumerate(WW)])
        assert len(off) == n, (len(off), n)
        V[:, 0] -= off
        o.data.vertices.foreach_set('co', (V * S).ravel()); o.data.update()
    finish(name, body, S, L0, L1, W, imgs, out_glb, emissive)
    log('exported', out_glb, os.path.getsize(out_glb) / 1e6, 'MB  scale', S)


def get_weights(body, p, V):
    w = p.weight
    if isinstance(w, tuple):
        W = np.repeat(body.weights(A(*w[1])[None], w[2]), len(V), 0)
    elif callable(w):
        W = w(V)
    else:
        W = body.weights(V, w)
    # max 4 influences, normalised
    o = np.argsort(-W, 1)
    np.put_along_axis(W, o[:, 4:], 0, 1)
    W[W < .015] = 0
    return W / W.sum(1, keepdims=True)


def components(T, lab):
    """connected components (over shared edges) of equally labelled triangles"""
    n = len(T)
    e = np.sort(np.concatenate([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]]), 1).astype(np.int64)
    fid = np.tile(np.arange(n), 3)
    key = e[:, 0] * (T.max() + 1) + e[:, 1]
    o = np.argsort(key, kind='stable'); k, f = key[o], fid[o]
    m = k[1:] == k[:-1]
    A1, B1 = f[:-1][m], f[1:][m]
    c = np.arange(n)
    same = lab[A1] == lab[B1]
    x, y = A1[same], B1[same]
    while True:
        lo = np.minimum(c[x], c[y])
        c2 = c.copy(); np.minimum.at(c2, x, lo); np.minimum.at(c2, y, lo); c2 = c2[c2]
        if (c2 == c).all(): break
        c = c2
    return c, A1, B1


def unwrap(ob, p, k):
    """smart projection for gear, seam charts (label function) for cloth; labels >= 100 = hidden side, less density"""
    me = ob.data
    if not me.uv_layers: me.uv_layers.new(name='UVMap')
    select([ob])
    V, T = arrays(ob)
    X = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]])
    a3 = np.linalg.norm(X, axis=1)
    if p.chart is None:
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.uv.smart_project(angle_limit=np.radians(66), island_margin=0, area_weight=.4, correct_aspect=False, scale_to_bounds=False)
        bpy.ops.object.mode_set(mode='OBJECT')
        me.shade_smooth(); me.set_sharp_from_angle(angle=np.radians(p.smooth))
        comp = np.zeros(len(T), int); lab = comp
    else:
        lab = np.asarray(p.chart(V[T].mean(1), X)).astype(int)
        for _ in range(8):                      # merge crumbs into the neighbouring chart
            comp, f1, f2 = components(T, lab)
            u, inv, cnt = np.unique(comp, return_inverse=True, return_counts=True)
            small = cnt[inv] < max(14, len(T) * .012)
            m = lab[f1] != lab[f2]
            changed = False
            for x, y in zip(np.concatenate([f1[m], f2[m]]), np.concatenate([f2[m], f1[m]])):
                if small[x] and not small[y] and lab[x] != lab[y]:
                    lab[comp == comp[x]] = lab[y]; changed = True
            if not changed: break
        comp, _, _ = components(T, lab)
        import bmesh
        bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
        for e in bm.edges:
            fs = e.link_faces
            e.seam = bool(len(fs) == 2 and lab[fs[0].index] != lab[fs[1].index])
        bm.to_mesh(me); bm.free()
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.uv.unwrap(method='ANGLE_BASED', fill_holes=True, margin=0)
        bpy.ops.object.mode_set(mode='OBJECT')
    uv = np.empty(len(me.loops) * 2, F); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 3, 2)
    e1, e2 = uv[:, 1] - uv[:, 0], uv[:, 2] - uv[:, 0]
    a2 = np.abs(e1[:, 0] * e2[:, 1] - e1[:, 1] * e2[:, 0])
    for c in np.unique(comp):
        m = comp == c
        uv[m] *= np.sqrt(a3[m].sum() / max(a2[m].sum(), 1e-12)) * k * p.uv * (.45 if lab[m][0] >= 100 else 1)
    me.uv_layers[0].data.foreach_set('uv', uv.ravel())


def pack(obs):
    select(obs)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT')
    bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method='FRACTION', margin=.0016, shape_method='CONCAVE', rotate_method='ANY')
    bpy.ops.object.mode_set(mode='OBJECT')
    tot = 0
    for o in obs:
        uv = np.empty(len(o.data.loops) * 2, F); o.data.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 3, 2)
        e1, e2 = uv[:, 1] - uv[:, 0], uv[:, 2] - uv[:, 0]
        tot += np.abs(e1[:, 0] * e2[:, 1] - e1[:, 1] * e2[:, 0]).sum() / 2
    log('atlas fill %.2f' % tot)


def bake(H, L0, L1, off, m, mode, res, emissive):
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 12; sc.cycles.use_denoising = False
    sc.view_settings.view_transform = 'Standard'
    tm = bpy.data.materials.new('soldier'); tm.use_nodes = True
    nd = tm.node_tree.nodes.new('ShaderNodeTexImage'); tm.node_tree.nodes.active = nd
    for o in (L0, L1):
        o.data.materials.clear(); o.data.materials.append(tm)
    # bake both levels in one pass (a second pass would bleed its margin over the first): lod1 + a copy of the high mesh sit apart
    def dup(ob, dy):
        o = ob.copy(); o.data = ob.data.copy(); sc.collection.objects.link(o); o.location.y = dy
        return o
    H2 = dup(H, 6.); select([H2, H], H); bpy.ops.object.transform_apply(location=True, rotation=False, scale=False); bpy.ops.object.join()
    a, b = dup(L0, 0.), dup(L1, 6.)
    a.name = 'bake_low'
    select([b, a], a); bpy.ops.object.transform_apply(location=True, rotation=False, scale=False); bpy.ops.object.join()
    LB = a
    cage = dup(LB, 0.); cage.name = 'cage'
    V, T = arrays(cage)
    V += vnormals(V, T) * off[:, None]
    cage.data.vertices.foreach_set('co', V.ravel()); cage.data.update(); cage.hide_render = True
    imgs = {}
    for k in ('color', 'orm', 'normal') + (('emissive',) if emissive else ()):
        im = bpy.data.images.new(k, res, res, alpha=False, float_buffer=False)
        im.colorspace_settings.name = 'sRGB' if k in ('color', 'emissive') else 'Non-Color'
        im.generated_color = {'normal': (.5, .5, 1, 1), 'color': (.32, .31, .28, 1), 'orm': (.8, .8, 0, 1)}.get(k, (0, 0, 0, 1))
        nd.image = im; mode(k)
        select([H, LB], LB)
        bpy.ops.object.bake(type='NORMAL' if k == 'normal' else 'EMIT', use_selected_to_active=True, use_cage=True, cage_object=cage.name,
                            max_ray_distance=.09, margin=6, margin_type='EXTEND', use_clear=False, target='IMAGE_TEXTURES')
        imgs[k] = im
        log('bake', k)
    bpy.data.objects.remove(LB); bpy.data.objects.remove(cage)
    return imgs


def finish(name, body, S, L0, L1, W, imgs, out, emissive):
    # material
    m = L0.data.materials[0]; nt = m.node_tree; nt.nodes.clear(); N, L = nt.nodes, nt.links
    o = N.new('ShaderNodeOutputMaterial'); b = N.new('ShaderNodeBsdfPrincipled'); L.new(b.outputs[0], o.inputs[0])

    def tex(k):
        t = N.new('ShaderNodeTexImage'); t.image = imgs[k]; return t.outputs[0]
    L.new(tex('color'), b.inputs['Base Color'])
    sp = N.new('ShaderNodeSeparateColor'); L.new(tex('orm'), sp.inputs[0])
    L.new(sp.outputs[1], b.inputs['Roughness']); L.new(sp.outputs[2], b.inputs['Metallic'])
    nm = N.new('ShaderNodeNormalMap'); L.new(tex('normal'), nm.inputs['Color']); L.new(nm.outputs[0], b.inputs['Normal'])
    g = bpy.data.node_groups.new('glTF Material Output', 'ShaderNodeTree')
    g.interface.new_socket('Occlusion', in_out='INPUT', socket_type='NodeSocketFloat')
    gn = N.new('ShaderNodeGroup'); gn.node_tree = g; L.new(sp.outputs[0], gn.inputs['Occlusion'])
    if emissive:
        imgs['emissive'].scale(512, 512)
        L.new(tex('emissive'), b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 1.0
    m.use_backface_culling = False      # hidden cloth is culled, so open edges need both sides
    # armature: every bone points up so that all glTF rest rotations are identity
    ad = bpy.data.armatures.new('rig'); arm = bpy.data.objects.new('soldier_rig', ad)
    bpy.context.scene.collection.objects.link(arm)
    select([arm]); bpy.ops.object.mode_set(mode='EDIT')
    eb = {}
    for bn in BONES:
        e = ad.edit_bones.new(bn); h = body.J[bn] * S
        e.head = h; e.tail = h + A(0, 0, .08); e.roll = 0
        if PARENT[bn]: e.parent = eb[PARENT[bn]]
        eb[bn] = e
    bpy.ops.object.mode_set(mode='OBJECT')
    for ob, w, nme in ((L0, W[0], 'lod0'), (L1, W[1], 'lod1')):
        ob.name = nme; ob.data.name = nme
        for i, bn in enumerate(BONES):
            vg = ob.vertex_groups.new(name=bn)
            idx = np.nonzero(w[:, i] > 0)[0]
            q = np.round(w[idx, i], 4)
            for v in np.unique(q):
                vg.add(idx[q == v].tolist(), float(v), 'REPLACE')
        ob.parent = arm
        md = ob.modifiers.new('arm', 'ARMATURE'); md.object = arm
        for a in list(ob.data.attributes):
            if a.name in ('rest', 'col', 'surf', 'misc', 'tex', 'leather', 'emis'): ob.data.attributes.remove(a)
    select([arm, L0, L1], arm)
    os.makedirs(os.path.dirname(out), exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=out, export_format='GLB', use_selection=True, export_yup=True, export_apply=False,
                              export_animations=False, export_skins=True, export_def_bones=True, export_leaf_bone=False,
                              export_influence_nb=4, export_all_influences=False, export_image_format='WEBP', export_image_quality=88,
                              export_tangents=False, export_morph=False, export_vertex_color='NONE', export_extras=False)
    if '--dump' in sys.argv:
        d = sys.argv[sys.argv.index('--dump') + 1]
        for k, im in imgs.items():
            im.filepath_raw = os.path.join(d, f'{name}_{k}.png'); im.file_format = 'PNG'; im.save()


def cloth_chart(body):
    """seam labels: torso front/back, each limb segment split in front/back half shells"""
    def f(C, N):
        lab = np.where(N[:, 1] > 0, 0, 1)
        P = C.astype(F)
        x = P[:, 0]
        dt = body.torso(P)
        for i, sd in enumerate('lr'):
            side = (x > 0) == (sd == 'r')
            a = side & (dt - body.d_arm(P, sd) > .012) & (((P - body.J['upper_arm_' + sd]) @ body.upper[sd].d) > .0)
            lb = body.upper[sd].coords(P)
            lab = np.where(a, 2 + i * 2 + (lb[2] < 0), lab)
            l = side & (P[:, 2] < .845) & (np.abs(x) < .36)
            ref = body.thigh[sd].coords(P)
            lab = np.where(l, 6 + i * 2 + (ref[2] < -.006), lab)
        return lab.astype(int)
    return f
