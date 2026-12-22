"""Remove ruído de um atlas de luz com o OpenImageDenoise embutido no compositor do Blender."""
import bpy, os
import numpy as np


def denoise(img, tmp):
    """img: float32 (h, w, 3), origem embaixo. Devolve o mesmo formato."""
    h, w, _ = img.shape
    src = bpy.data.images.new('dn_in', w, h, float_buffer=True, alpha=False); src.colorspace_settings.name = 'Non-Color'
    src.pixels.foreach_set(np.dstack([img, np.ones((h, w), np.float32)]).astype(np.float32).ravel()); src.update()
    sc = bpy.data.scenes.new('dn'); sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = w, h, 100
    sc.view_settings.view_transform = 'Raw'
    nt = bpy.data.node_groups.new('dn', 'CompositorNodeTree'); nt.interface.new_socket('Image', in_out='OUTPUT', socket_type='NodeSocketColor')
    i = nt.nodes.new('CompositorNodeImage'); i.image = src
    d = nt.nodes.new('CompositorNodeDenoise'); o = nt.nodes.new('NodeGroupOutput')
    if 'HDR' in d.inputs: d.inputs['HDR'].default_value = True
    nt.links.new(i.outputs[0], d.inputs[0]); nt.links.new(d.outputs[0], o.inputs[0])
    sc.compositing_node_group = nt; sc.render.use_compositing = True; sc.render.engine = 'BLENDER_WORKBENCH'
    cam = bpy.data.objects.new('dn_cam', bpy.data.cameras.new('dn_cam')); sc.collection.objects.link(cam); sc.camera = cam
    f = sc.render.image_settings; f.file_format = 'OPEN_EXR'; f.color_depth = '32'; f.color_mode = 'RGB'
    sc.render.filepath = tmp; bpy.ops.render.render(write_still=True, scene='dn')
    out = bpy.data.images.load(tmp); out.colorspace_settings.name = 'Non-Color'
    px = np.empty(w*h*4, np.float32); out.pixels.foreach_get(px)
    bpy.data.scenes.remove(sc); bpy.data.node_groups.remove(nt); bpy.data.images.remove(src); bpy.data.images.remove(out); bpy.data.objects.remove(cam)
    return px.reshape(h, w, 4)[..., :3].copy()
