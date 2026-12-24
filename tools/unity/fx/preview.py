"""Prévia de uma folha de fumaça ou fogo com uma luz qualquer: python preview.py boom saida.png [calor]"""
import sys, pathlib, numpy as np
from PIL import Image
P = pathlib.Path(__file__).resolve().parents[3] / 'deadlock/Assets/Deadlock/Render/Textures/Fx'
def ramp(t):
    s = lambda a, b: (lambda x: x * x * (3 - 2 * x))(np.clip((t - a) / (b - a), 0, 1))[..., None]
    return np.array([1, .33, .055]) * s(0, .35) * .55 + np.array([1, .52, .13]) * s(.2, .75) * 1.8 + np.array([1, .78, .42]) * s(.6, 1.2) * 5
name, out = sys.argv[1:3]; k = float(sys.argv[3]) if len(sys.argv) > 3 else 1.0
A = np.asarray(Image.open(P / f'{name}_a.png'), float) / 255; B = np.asarray(Image.open(P / f'{name}_b.png'), float) / 255
al = A[..., 3:]; h = B[..., 3] * k
lit = A[..., 0:1] * .9 + A[..., 1:2] * .5 + (A[..., 2:3] + B[..., 0:1] + B[..., 1:2] + B[..., 2:3]) * .12
c = np.array([.42, .39, .36]) * lit * al + ramp(h) * h[..., None] * 2 + np.array([.22, .28, .36]) * (1 - al)
c = c / (1 + c * .35)
Image.fromarray((np.clip(c, 0, 1) ** (1 / 2.2) * 255).astype('uint8')).resize((1280, 1280 * c.shape[0] // c.shape[1])).save(out)
print('calor', np.percentile(B[..., 3], [50, 90, 99, 100]), 'alfa', np.percentile(A[..., 3], [50, 90, 99, 100]))
