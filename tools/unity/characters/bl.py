"""Utilidades de Blender compartilhadas pelos scripts de personagem."""
import bpy, os, sys
import numpy as np

F = np.float32


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    return bpy.context.scene


def mesh(name, V, faces, link=True):
    me = bpy.data.meshes.new(name)
    faces = [list(map(int, f)) for f in faces]
    me.from_pydata([tuple(map(float, v)) for v in V], [], faces)
    me.update(); me.shade_smooth()
    ob = bpy.data.objects.new(name, me)
    if link: bpy.context.scene.collection.objects.link(ob)
    return ob


def arrays(ob, evaluated=False):
    if evaluated: ob = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ob.data
    V = np.empty(len(me.vertices) * 3, F); me.vertices.foreach_get('co', V)
    me.calc_loop_triangles()
    T = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('vertices', T)
    return V.reshape(-1, 3), T.reshape(-1, 3)


def select(obs, active=None):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = active or obs[0]


def freeze(ob):
    """aplica os modificadores"""
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg)); ob.modifiers.clear(); ob.data = me
    return ob


def shot(path, views=('front', 'back', 'side', 'q'), center=(0, 0, .92), span=2.0, res=(500, 900), engine='BLENDER_WORKBENCH', color='MATERIAL'):
    """fotos ortográficas lado a lado"""
    from mathutils import Vector
    sc = bpy.context.scene
    sc.render.engine = engine
    if engine == 'BLENDER_WORKBENCH':
        s = sc.display.shading; s.light = 'STUDIO'; s.color_type = color; s.show_cavity = True; s.cavity_type = 'BOTH'
        sc.display.render_aa = '8'
    sc.render.resolution_x, sc.render.resolution_y = res; sc.render.resolution_percentage = 100
    sc.render.film_transparent = False
    if sc.world is None: sc.world = bpy.data.worlds.new('w')
    cd = bpy.data.cameras.new('c'); cam = bpy.data.objects.new('c', cd); sc.collection.objects.link(cam); sc.camera = cam
    cd.type = 'ORTHO'; cd.ortho_scale = span; cd.clip_end = 50
    D = dict(front=(0, 1, 0), back=(0, -1, 0), side=(1, 0, 0), left=(-1, 0, 0), q=(.6, .8, .15), bq=(-.6, -.8, .15), top=(0, .2, 1))
    c = Vector(center); ims = []
    for v in views:
        d = Vector(D[v] if isinstance(v, str) else v).normalized()
        cam.location = c + d * 6; cam.rotation_euler = d.to_track_quat('Z', 'Y').to_euler()
        p = f'{path}_{len(ims)}.png'; sc.render.filepath = p; bpy.ops.render.render(write_still=True); ims.append(p)
    bpy.data.objects.remove(cam)
    a = [bpy.data.images.load(p) for p in ims]
    W, H = res
    out = np.zeros((H, W * len(a), 4), F)
    for i, im in enumerate(a):
        px = np.empty(W * H * 4, F); im.pixels.foreach_get(px); out[:, i * W:(i + 1) * W] = px.reshape(H, W, 4); bpy.data.images.remove(im)
    im = bpy.data.images.new('sheet', W * len(a), H); im.pixels.foreach_set(out.ravel()); im.filepath_raw = path + '.png'; im.file_format = 'PNG'; im.save()
    for p in ims: os.remove(p)
