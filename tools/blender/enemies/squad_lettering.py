"""Text mask for squads.py. Run with the system Python (Pillow, numpy): python squad_lettering.py"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFont
f = ImageFont.truetype('C:/Windows/Fonts/bahnschrift.ttf', 180); f.set_variation_by_axes([700, 100])
im = Image.new('L', (1100, 320)); d = ImageDraw.Draw(im); d.text((550, 170), 'POLÍCIA', font=f, fill=255, anchor='mm')
np.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'policia.npy'), np.asarray(im.crop(im.getbbox())))
