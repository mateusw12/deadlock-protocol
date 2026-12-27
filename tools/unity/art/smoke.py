"""Fumaça das colunas do horizonte: simula o gás no Blender e assa uma animação em laço com a luz de cada lado.
  1) blender -b --factory-startup --python tools/unity/art/smoke.py -- sim <pasta> <resolução> <tipo>   grade de densidade por quadro (.npy)
  2) python tools/unity/art/smoke.py bake <pasta> <tipo>   folha Render/Resources/Render/dl_plume_<tipo>.png
Folha de 8 x 8 quadros de 256 x 384: R luz da direita, G da esquerda, B de cima, A opacidade."""
import sys, os, glob, math
from pathlib import Path
import numpy as np
ROOT = Path(__file__).resolve().parents[3]; OUT = ROOT/'deadlock/Assets/Deadlock/Render/Resources/Render'
WARM, LOOP, FADE = 120, 64, 20
# semente, raio do foco, empuxo, segundos por quadro, dissipação, calor dos pulsos, opacidade, véu cortado no pé e no alto
KINDS = {'a': (4, 0.16, 3.2, 3.6, 90, (0.6, 1.4, 2.8), 16.0, 0.05, 0.2), 'b': (11, 0.21, 2.2, 3.2, 80, (0.1, 1.0, 3.6), 10.0, 0.05, 0.17), 'c': (23, 0.1, 3.0, 3.6, 60, (0.5, 1.2, 2.2), 9.0, 0.03, 0.11)}


def sim(folder, res, kind):
    import bpy, random
    os.chdir(folder); seed, size, lift, pace, gone, heat = KINDS[kind][:6]
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; end = WARM+LOOP+FADE; sc.frame_start = 1; sc.frame_end = end; sc.render.fps = 24
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 3)); d = bpy.context.object; d.scale = (4, 4, 6); bpy.ops.object.transform_apply(scale=True, location=False)
    d.modifiers.new('F', 'FLUID').fluid_type = 'DOMAIN'; s = d.modifiers['F'].domain_settings; s.domain_type = 'GAS'; s.resolution_max = res; s.cache_directory = folder+'/cache'; s.cache_type = 'ALL'; s.cache_frame_start = 1; s.cache_frame_end = end; s.cache_data_format = 'OPENVDB'
    s.use_adaptive_domain = False; s.alpha = 0.0; s.beta = lift; s.vorticity = 0.2; s.time_scale = pace; s.timesteps_max = 5; s.use_dissolve_smoke = True; s.dissolve_speed = gone; s.use_dissolve_smoke_log = False
    s.use_noise = True; s.noise_scale = 2; s.noise_strength = 0.22; s.noise_pos_scale = 2.0
    for w in ('front', 'back', 'left', 'right', 'top', 'bottom'): setattr(s, 'use_collision_border_'+w, False)
    # Três focos que pulsam fora de compasso: os rolos nascem desencontrados.
    random.seed(seed)
    for i, (x, y, r) in enumerate([(0, 0, 1), (0.8, 0.5, 0.65), (-0.7, -0.45, 0.7)]):
        bpy.ops.mesh.primitive_uv_sphere_add(radius=r*size, location=(x*size, y*size, 0.3)); o = bpy.context.object; o.modifiers.new('F', 'FLUID').fluid_type = 'FLOW'; f = o.modifiers['F'].flow_settings; f.flow_type = 'SMOKE'; f.flow_behavior = 'INFLOW'; f.density = 1.0; f.use_initial_velocity = True
        k = 1
        while k < end: f.temperature = random.choice(heat); f.keyframe_insert('temperature', frame=k); f.velocity_coord = (random.uniform(-.4, .4), random.uniform(-.4, .4), random.choice((0.1, 0.8, 2.6))); f.keyframe_insert('velocity_coord', frame=k); k += random.randint(5, 11)
    bpy.context.view_layer.objects.active = d
    for o in bpy.data.objects: o.select_set(o == d)
    with bpy.context.temp_override(object=d, active_object=d, scene=sc): print('bake', bpy.ops.fluid.bake_all())
    import openvdb as vdb
    fs = sorted(glob.glob(folder+'/cache/noise/*.vdb')) or sorted(glob.glob(folder+'/cache/data/*.vdb')); print('quadros', len(fs), [g.name for g in vdb.readAllGridMetadata(fs[-1])])
    n = res*2 if 'noise' in fs[0] else res; box = (round(n*2/3), round(n*2/3), n)
    names = [g.name for g in vdb.readAllGridMetadata(fs[-1])]; key = 'density_noise' if 'density_noise' in names else 'density'
    for f in fs[WARM-1:]:
        a = np.zeros(box, np.float32); vdb.read(f, key).copyToArray(a); np.save(f'{folder}/d_{int("".join(c for c in Path(f).stem if c.isdigit())):04d}.npy', a.astype(np.float16))


def bake(folder, kind):
    from PIL import Image; dense, low, high = KINDS[kind][-3:]; path = OUT/f'dl_plume_{kind}.png'
    from concurrent.futures import ThreadPoolExecutor
    fs = sorted(glob.glob(folder+'/d_*.npy'))[-(LOOP+FADE):]; W, H = 256, 384; sheet = np.zeros((H*8, W*8, 4), np.uint8)
    def shot(i):
        # Fecha o laço: os últimos quadros entram por cima dos que vêm antes do primeiro.
        a = np.load(fs[i+FADE]).astype(np.float32)
        if i >= LOOP-FADE: k = (i-(LOOP-FADE)+1)/(FADE+1); k = k*k*(3-2*k); a = a*(1-k)+np.load(fs[i-(LOOP-FADE)]).astype(np.float32)*k
        n = a.shape; h = np.linspace(0, 1, n[2], dtype=np.float32); q = np.abs(np.linspace(-1, 1, n[0], dtype=np.float32)); ease = lambda v: np.clip(v, 0, 1)**2*(3-2*np.clip(v, 0, 1))
        # Só o rolo fica: o véu ralo sai, mais no alto e perto da borda do quadro, onde a coluna se desfaz.
        a = np.clip(a-(low+(high-low)*h+0.5*ease((q-0.68)/0.3)[:, None, None]), 0, None)*(1-ease((h-0.55)/0.43)); s = 6.0/a.shape[2]*dense; hide = lambda x, ax, back: np.exp(-s*0.32*((np.flip(np.cumsum(np.flip(x, ax), ax), ax) if not back else np.cumsum(x, ax))-x*0.5))
        right, left, top = hide(a, 0, False), hide(a, 0, True), hide(a, 2, False); soft = lambda l: l*0.75+0.25*np.sqrt(l) # a luz espalhada alcança mais fundo
        see = np.exp(-s*(np.cumsum(a, 1)-a)); w = see*(1-np.exp(-s*a)); al = w.sum(1); out = [(w*soft(l)).sum(1)/np.maximum(al, 1e-3) for l in (right, left, top)]+[al]
        im = np.stack([o.T[::-1] for o in out], -1); return i, np.stack([np.asarray(Image.fromarray(im[..., c]).resize((W, H), Image.LANCZOS)) for c in range(4)], -1)
    with ThreadPoolExecutor(6) as ex:
        for i, im in ex.map(shot, range(LOOP)): y, x = i//8*H, i % 8*W; sheet[y:y+H, x:x+W] = np.clip(im*255+0.5, 0, 255).astype(np.uint8)
    # Moldura vazia: o vizinho da folha não vaza na borda do quadro.
    for k in range(8): sheet[:, k*W, 3] = 0; sheet[:, k*W+W-1, 3] = 0
    Image.fromarray(sheet).save(path); print(path.name, sheet[..., 3].mean())


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else sys.argv[1:]
    sim(a[1], int(a[2]), a[3]) if a[0] == 'sim' else bake(a[1], a[2])
