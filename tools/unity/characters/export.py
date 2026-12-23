"""Soldado pronto para o projeto: export.py -- <arquivo.blend> <pasta Models>. FBX com esqueleto e quatro LODs, cor, normal e máscara (metade do tamanho)."""
import sys, os, shutil; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
src, out = sys.argv[sys.argv.index('--') + 1:]; cid = os.path.basename(src)[:-6]; bpy.ops.wm.open_mainfile(filepath=src); os.makedirs(out, exist_ok=True)
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); obs = sorted((o for o in bpy.data.objects if '_LOD' in o.name), key=lambda o: o.name)
bpy.context.view_layer.objects.active = arm; bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True)          # a frente em +Y vira +Z no Unity
for o in obs: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=f'{out}/{cid}.fbx', use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL', add_leaf_bones=False, bake_anim=False, use_armature_deform_only=False, mesh_smooth_type='FACE', use_tspace=False, path_mode='STRIP', embed_textures=False)
d = os.path.dirname(src)
for k in ('color', 'normal'): shutil.copyfile(f'{d}/{cid}_{k}.png', f'{out}/{cid}_{k}.png')
im = bpy.data.images.load(f'{d}/{cid}_mask.png'); im.colorspace_settings.name = 'Non-Color'; im.alpha_mode = 'CHANNEL_PACKED'; im.scale(im.size[0] // 2, im.size[1] // 2); im.filepath_raw = f'{out}/{cid}_mask.png'; im.file_format = 'PNG'; im.save()
print('ok:', cid, [len(o.data.polygons) for o in obs], os.path.getsize(f'{out}/{cid}.fbx') // 1024, 'KB')
