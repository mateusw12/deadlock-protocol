"""Gera variantes neutras (cinza, média 0.62; a parede do laboratório é mais clara) das texturas que são tingidas em runtime."""
from PIL import Image
import numpy as np, os
S, D = 'tools/src_textures/', 'public/assets/textures/'
for s in ['container_side', 'box_profile_metal_sheet', 'blue_metal_plate', 'green_metal_rust', 'interior_tiles', 'painted_worn_brick', 'plywood', 'corrugated_iron_02', 'beige_wall_001', 'metal_grate_rusty']:
    a = np.asarray(Image.open(f'{S if os.path.exists(f"{S}{s}_diff.webp") else D}{s}_diff.webp').convert('L')).astype(float) / 255
    a = np.clip((a / a.mean() - 1) * 1.15 + 1, 0, 1.6) * (.86 if s == 'beige_wall_001' else .62)
    Image.fromarray((np.clip(a, 0, 1) * 255).astype('uint8')).convert('RGB').save(f'{D}{s}_gray.webp', quality=80)
