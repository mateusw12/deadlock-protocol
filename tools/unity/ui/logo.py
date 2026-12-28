"""Tamanhos da marca. Uso: python tools/unity/ui/logo.py <pasta com symbol.png, wide.png e stacked.png>

As três imagens vêm de tools/blender/logo.py. Grava:
- docs/unity/marca: a marca em vários tamanhos, com fundo transparente, e o ícone .ico;
- UI/Resources/DeadlockUi/Art: logo.png (menu e abertura) e logo_stacked.png (a marca sozinha, ao abrir);
- UI/Brand: ícone do programa e a imagem da primeira tela, ligados por Deadlock > Interface > Marca e ícone.
"""
import os, sys
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.normpath(os.path.join(HERE, "../../.."))
UI = os.path.join(ROOT, "deadlock/Assets/Deadlock/UI"); DOCS = os.path.join(ROOT, "docs/unity/marca")
NIGHT, STEEL, BRASS = (12, 14, 16), (226, 229, 232), (232, 160, 58)
ICONS = (1024, 512, 256, 128, 64, 48, 32, 16)
D = [(12, 6), (64, 6), (90, 30), (90, 70), (64, 94), (12, 94), (12, 64), (38, 64), (38, 70), (55, 70), (64, 62), (64, 38), (55, 30), (38, 30), (38, 36), (12, 36)]
BOLT = [(0, 42), (74, 42), (74, 58), (0, 58)]


def trim(name):
    im = Image.open(os.path.join(sys.argv[1], name + ".png")).convert("RGBA"); return im.crop(im.getchannel("A").point(lambda a: 255 if a > 8 else 0).getbbox())


def wide(im, w): return im.resize((w, round(im.height * w / im.width)), Image.LANCZOS)


def square(im, n, fill=1.0):
    k = n * fill / max(im.size); a = im.resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS); out = Image.new("RGBA", (n, n), (0, 0, 0, 0)); out.paste(a, ((n - a.width) // 2, (n - a.height) // 2)); return out


def tile(n):
    """Placa escura do ícone, com a luz quente do farol vindo de baixo."""
    s = 1024; base = Image.new("RGB", (s, s), (24, 28, 32)); glow = Image.new("L", (s, s), 0); ImageDraw.Draw(glow).ellipse((s * .15, s * .62, s * 1.15, s * 1.45), fill=150); glow = glow.filter(ImageFilter.GaussianBlur(s * .16))
    base.paste(Image.new("RGB", (s, s), (112, 74, 34)), (0, 0), glow); m = Image.new("L", (s, s), 0); ImageDraw.Draw(m).rounded_rectangle((8, 8, s - 9, s - 9), s * .14, fill=255); base = base.convert("RGBA"); base.putalpha(m)
    return base.resize((n, n), Image.LANCZOS)


def icon(symbol, n):
    im = tile(n)
    if n > 48: im.alpha_composite(square(symbol, n, 0.80)); return im
    # Pequeno demais para o metal: o mesmo desenho, chapado e mais grosso.
    k = 16; g = Image.new("RGBA", (n * k, n * k), (0, 0, 0, 0)); d = ImageDraw.Draw(g); s = n * k * 0.86 / 100; o = n * k * 0.07
    for pts, c in ((D, STEEL), (BOLT, BRASS)): d.polygon([(o + x * s, o + y * s) for x, y in pts], fill=c + (255,))
    im.alpha_composite(g.resize((n, n), Image.LANCZOS)); return im


def main():
    symbol, line, stack = trim("symbol"), trim("wide"), trim("stacked"); art, brand = os.path.join(UI, "Resources/DeadlockUi/Art"), os.path.join(UI, "Brand")
    for d in (DOCS, brand): os.makedirs(d, exist_ok=True)
    for w in (2048, 1024, 512): wide(line, min(w, line.width)).save(os.path.join(DOCS, f"horizontal_{w}.png"), optimize=True)
    for w in (1536, 768, 384): wide(stack, min(w, stack.width)).save(os.path.join(DOCS, f"empilhada_{w}.png"), optimize=True)
    for n in (1024, 512, 256, 128, 64): square(symbol, n).save(os.path.join(DOCS, f"simbolo_{n}.png"), optimize=True)
    icons = {n: icon(symbol, n) for n in ICONS}
    for n, im in icons.items(): im.save(os.path.join(brand, f"icon_{n}.png"), optimize=True); im.save(os.path.join(DOCS, f"icone_{n}.png"), optimize=True)
    icons[256].save(os.path.join(DOCS, "deadlock.ico"), sizes=[(n, n) for n in (256, 128, 64, 48, 32, 16)], append_images=[icons[n] for n in (128, 64, 48, 32, 16)])
    wide(line, 1600).save(os.path.join(art, "logo.png"), optimize=True); wide(stack, 1280).save(os.path.join(art, "logo_stacked.png"), optimize=True)
    wide(stack, 1280).save(os.path.join(brand, "splash.png"), optimize=True)


if __name__ == "__main__": main()
