import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bl import *; import mh
S = sys.argv[-1]; reset()
for i, kw in enumerate((dict(), dict(muscle=.95, weight=.62, height=.6, stature=1.9), dict(muscle=.6, weight=.35, height=.55, stature=1.8))):
    h = mh.Human(**kw)
    V, T, uv, ix = h.mesh('body'); o = mesh('b', V, T); o.location.x = i * 1.3
    V, T, uv, ix = h.mesh('helper-tights'); o = mesh('t', V, T); o.location = (i * 1.3, 0, 0)
    print(len(V), len(T), V.min(0), V.max(0))
for o in bpy.data.objects:
    if o.name.startswith('t'): o.location.y = 0; o.hide_render = True
shot(S + '/bodies', ('front', 'side'), (1.3, 0, .95), 4.2, (1000, 520))
for o in bpy.data.objects: o.hide_render = not o.name.startswith('t')
shot(S + '/tights', ('front', 'back'), (1.3, 0, .95), 4.2, (1000, 520))
