"""Material de bake: cor, máscara e relevo. Parte da ideia de pipeline.uber, com desgaste mais contido, pano desbotado nas quinas e pele vinda de imagem."""
import os
import numpy as np
import bpy
from sdf import A, F
CLOTHS = (('rough_linen', 1 / .55, 1.), ('denim_fabric_04', 1 / .45, 1.), ('hessian_230', 1 / .42, 1.6), ('fabric_leather_02', 1 / .30, 0.))


def uber(texdir, skin=None):
    m = bpy.data.materials.new('uber'); m.use_nodes = True; nt = m.node_tree; N, L = nt.nodes, nt.links; N.clear()

    def n(t, **kw):
        x = N.new(t)
        for k, v in kw.items(): setattr(x, k, v)
        return x

    def put(s, v):
        if v is None: return
        if isinstance(v, (int, float)): s.default_value = v
        elif isinstance(v, tuple): s.default_value = (*v, 1) if len(s.default_value) == 4 else v
        else: L.new(v, s)

    def ma(op, a, b=None, c=None, clamp=False):
        x = n('ShaderNodeMath', operation=op, use_clamp=clamp)
        for i, v in enumerate((a, b, c)): put(x.inputs[i], v)
        return x.outputs[0]
    mul, add, sub = (lambda *a, **k: ma('MULTIPLY', *a, **k)), (lambda *a, **k: ma('ADD', *a, **k)), (lambda *a, **k: ma('SUBTRACT', *a, **k))

    def mix(f, a, b, mode='MIX'):
        x = n('ShaderNodeMix', data_type='RGBA', blend_type=mode); put(x.inputs[0], f); put(x.inputs[6], a); put(x.inputs[7], b); return x.outputs[2]
    at = lambda name: n('ShaderNodeAttribute', attribute_name=name)

    def sep(name): s = n('ShaderNodeSeparateColor'); L.new(at(name).outputs['Color'], s.inputs[0]); return s.outputs[:3]
    rest = at('rest').outputs['Vector']; col = at('col').outputs['Color']; rough, metal, wear = sep('surf'); ao, cav, dirt = sep('misc'); tw = sep('tex'); leather = at('leather').outputs['Fac']

    def nz(scale, detail=3, stretch=None):
        x = n('ShaderNodeTexNoise'); x.inputs['Scale'].default_value = scale; x.inputs['Detail'].default_value = detail; v = rest
        if stretch: mp = n('ShaderNodeMapping'); mp.inputs['Scale'].default_value = stretch; mp.inputs['Rotation'].default_value = (.5, .7, .3); L.new(rest, mp.inputs[0]); v = mp.outputs[0]
        L.new(v, x.inputs[0]); return x.outputs[0]
    height = tint = 0.
    for (slug, scale, hs), w in zip(CLOTHS, (*tw, leather)):
        mp = n('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (scale,) * 3; L.new(rest, mp.inputs[0]); r = []
        for kind in ('disp', 'diff'):
            im = bpy.data.images.load(os.path.join(texdir, f'{slug}_{kind}.jpg'), check_existing=True); im.colorspace_settings.name = 'Non-Color'
            t = n('ShaderNodeTexImage', image=im, projection='BOX', projection_blend=.25); L.new(mp.outputs[0], t.inputs[0]); bw = n('ShaderNodeRGBToBW'); L.new(t.outputs[0], bw.inputs[0])
            px = np.empty(im.size[0] * im.size[1] * 4, F); im.pixels.foreach_get(px); g = px.reshape(-1, 4)[:, :3] @ A(.2126, .7152, .0722); r.append(ma('DIVIDE', sub(bw.outputs[0], float(g.mean())), float(g.std()) * 4))
        height = add(height, mul(mul(r[0] if hs else r[1], w), hs or .8)); tint = add(tint, mul(add(mul(r[1], .75), mul(r[0], .55 if hs else 0)), w))
    fab = add(add(tw[0], tw[1]), tw[2], clamp=True)
    big, mid, fine = nz(7, 4), nz(38, 4), nz(420, 2); face = 0.
    if skin:
        s = n('ShaderNodeSeparateXYZ'); L.new(at('suv').outputs['Vector'], s.inputs[0]); uv = n('ShaderNodeCombineXYZ'); L.new(s.outputs[0], uv.inputs[0]); L.new(s.outputs[1], uv.inputs[1]); face = s.outputs[2]
        ti = [n('ShaderNodeTexImage', image=i, extension='EXTEND') for i in skin]
        for t in ti: L.new(uv.outputs[0], t.inputs[0])
        col = mix(face, col, ti[0].outputs[0])
    clothy = sub(1., face); flat = mix(face, at('col').outputs['Color'], (1., 0., 1.)); vm = n('ShaderNodeVectorMath', operation='ADD'); vm.inputs[1].default_value = (2., 2., 2.); L.new(rest, vm.inputs[0])
    val = add(1., mul(clothy, add(add(mul(sub(big, .5), .34), mul(sub(mid, .5), .18)), add(mul(sub(fine, .5), .16), mul(tint, .34)))))
    val = add(val, mul(sub(cav, .5), add(.20, mul(clothy, .75)))); val = mul(val, add(.62, mul(ao, .38)))
    vv = n('ShaderNodeCombineColor')
    for i in range(3): L.new(val, vv.inputs[i])
    c = mix(1., col, vv.outputs[0], 'MULTIPLY')
    # quinas e cristas: o pano desbota, o plástico e o metal descascam
    crest = mul(sub(cav, .53), 6., clamp=True); c = mix(mul(mul(crest, fab), mul(add(.35, mid), .42)), c, mix(.30, col, (.30, .31, .33)))
    edge = mul(mul(sub(cav, .57), 9., clamp=True), mul(sub(add(mid, mul(big, .5)), .62), 5., clamp=True)); scr = mul(mul(sub(nz(60, 2, (1, 14, 1)), .67), 9., clamp=True), mul(sub(nz(14, 2), .5), 5., clamp=True))
    w = mul(add(edge, mul(scr, .5)), wear, clamp=True); c = mix(mul(w, .8), c, mix(.55, col, (.36, .35, .34)))
    # poeira
    dm = mul(sub(add(add(mul(mid, .6), mul(big, .4)), mul(dirt, .62)), .80), 4.5, clamp=True); c = mix(mul(dm, .50), c, (.135, .112, .085))
    sk = add(.50, mul(sub(fine, .5), .16)); r = add(mul(rough, clothy), mul(sk, face)); r = add(r, mul(sub(mid, .5), .16)); r = add(r, mul(w, .10)); r = ma('MAXIMUM', add(r, mul(dm, .22), clamp=True), .06)
    orm = n('ShaderNodeCombineColor'); L.new(ao, orm.inputs[0]); L.new(r, orm.inputs[1]); L.new(mul(metal, sub(1., mul(dm, .8))), orm.inputs[2])
    hh = add(mul(height, .00040), mul(mul(sub(fine, .5), clothy), .00028)); hh = sub(hh, mul(w, .0004))
    if skin: hh = add(hh, mul(mul(ti[1].outputs[0], face), .00013))
    bp = n('ShaderNodeBump'); bp.inputs['Strength'].default_value = 1.; bp.inputs['Distance'].default_value = 1.; L.new(hh, bp.inputs['Height']); bs = n('ShaderNodeBsdfDiffuse'); L.new(bp.outputs[0], bs.inputs['Normal']); e = n('ShaderNodeEmission'); out = n('ShaderNodeOutputMaterial')

    def mode(k):
        for l in list(out.inputs[0].links) + list(e.inputs[0].links): L.remove(l)
        if k == 'normal': L.new(bs.outputs[0], out.inputs[0])
        else: L.new({'color': c, 'orm': orm.outputs[0], 'base': flat, 'rest': vm.outputs[0]}[k], e.inputs[0]); L.new(e.outputs[0], out.inputs[0])
    return m, mode
