"""Halo redondo de luz (tiro, explosão, lâmpada): queda suave e raios fracos, um canal. Arte própria."""
import pathlib
import numpy as np
from PIL import Image
OUT = pathlib.Path(__file__).resolve().parents[3] / 'deadlock/Assets/Deadlock/Render/Textures/Fx'
n = 128; y, x = np.mgrid[0:n, 0:n]; x = (x + .5) / n * 2 - 1; y = (y + .5) / n * 2 - 1
r = np.hypot(x, y); a = np.arctan2(y, x); edge = np.clip(1 - r, 0, 1)
core = np.exp(-(r / .16) ** 2); veil = .30 * np.exp(-r * 4.2) * edge
rays = .10 * np.exp(-r * 3.4) * (np.clip(np.sin(a * 7 + .7) * .6 + np.sin(a * 11 + 2.1) * .4, 0, 1)) * edge
v = np.clip(core + veil + rays, 0, 1) * np.clip(edge * 8, 0, 1)
Image.fromarray((v * 255 + .5).astype(np.uint8), 'L').convert('RGB').save(OUT / 'glow.png')
