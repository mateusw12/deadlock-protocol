# Enemies – sources

Models, rig, weights and textures: original, generated procedurally by the scripts in this folder
(signed-distance modelling + OpenVDB meshing + Cycles bake, Blender 5.2). All designs are fictional.

CC0 textures from Poly Haven (https://polyhaven.com, licence https://polyhaven.com/license), 1k diffuse + displacement,
used as grey-scale fabric/leather detail inside the baked atlases:

| Slug | Used for |
|---|---|
| rough_linen | jackets, balaclavas |
| denim_fabric_04 | trousers, webbing, pouches |
| hessian_230 | marksman cloak |
| fabric_leather_02 | boots, gloves |

## Rebuild

Download `<slug>_diff_1k.jpg` / `<slug>_disp_1k.jpg` into one folder as `<slug>_diff.jpg` / `<slug>_disp.jpg`, then:

    blender -b --factory-startup -t 10 --python scout.py    -- <texdir> <out>/scout.glb    2048
    blender -b --factory-startup -t 10 --python heavy.py    -- <texdir> <out>/heavy.glb    2048
    blender -b --factory-startup -t 10 --python marksman.py -- <texdir> <out>/marksman.glb 2048
    blender -b --factory-startup -t 10 --python preview.py  -- <file>.glb <out prefix> views poses close aimclose lod check
