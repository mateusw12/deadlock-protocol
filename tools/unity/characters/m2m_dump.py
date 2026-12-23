"""Clipes do Mesh2Motion (CC0) para numpy: matrizes de cada osso a 30 quadros/s. m2m_dump.py -- <saida.npz>. O Blender já lê a compressão meshopt."""
import sys, os, glob; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bl import *; import mh
sc = reset(); sc.render.fps = 30; M = os.path.join(mh.CACHE, 'm2m'); bpy.ops.import_scene.gltf(filepath=M + '/model.glb')
arm = next(o for o in sc.objects if o.type == 'ARMATURE'); names = [b.name for b in arm.data.bones]; mw = np.array(arm.matrix_world)
out = dict(names=np.array(names), rest=np.array([mw @ np.array(b.matrix_local) for b in arm.data.bones], F))
for o in list(sc.objects):
    if o.type == 'MESH': bpy.data.objects.remove(o)
for f in sorted(glob.glob(M + '/*.glb')):
    c = os.path.basename(f)[:-4]
    if c == 'model': continue
    old = set(bpy.data.actions); keep = set(sc.objects); bpy.ops.import_scene.gltf(filepath=f); act = next(a for a in bpy.data.actions if a not in old)
    for o in list(sc.objects):
        if o not in keep: bpy.data.objects.remove(o)
    arm.animation_data_create(); arm.animation_data.action = act
    if act.slots: arm.animation_data.action_slot = act.slots[0]
    a, b = act.frame_range; R = []
    for i in range(int(round(b - a)) + 1): sc.frame_set(int(round(a)) + i); R.append([mw @ np.array(p.matrix) for p in arm.pose.bones])
    out[c] = np.array(R, F); h = out[c][:, names.index('pelvis'), :3, 3]; l = out[c][:, names.index('foot_l'), :3, 3]
    print('ok: %-20s %3d pelvis z %.2f..%.2f desl %.2f %.2f pe y %.2f..%.2f x %.2f..%.2f' % (c, len(R), h[:, 2].min(), h[:, 2].max(), np.ptp(h[:, 0]), np.ptp(h[:, 1]), l[:, 1].min(), l[:, 1].max(), l[:, 0].min(), l[:, 0].max()), flush=True)
    bpy.data.actions.remove(act)
for n in ('pelvis', 'spine_01', 'spine_03', 'neck_01', 'head', 'clavicle_l', 'upperarm_l', 'lowerarm_l', 'hand_l', 'middle_01_l', 'thigh_l', 'calf_l', 'foot_l', 'ball_l'): print('ok:', n, out['rest'][names.index(n), :3, 3].round(3))
np.savez_compressed(sys.argv[-1], **out)
