"""Generates the LensHawk icon: src/LensHawk.Desktop/Assets/lenshawk.ico + .png and assets/lenshawk-256.png.
Run: python tools/make_icon.py   (needs Pillow)

An amber-to-burnt-orange tile holding a stack of two photo prints (a sunset landscape on top), with a camera lens
and its six-blade aperture overlapping the corner of the prints.
"""
from PIL import Image, ImageDraw, ImageFilter
import math
import os

S = 1024
BIG = 4
here = os.path.dirname(os.path.abspath(__file__))
root = os.path.dirname(here)


def lerp(a, b, t):
    t = max(0.0, min(1.0, t))
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))


def grad(box, c0, c1, vertical=0.65):
    x0, y0, x1, y1 = box
    g = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    px = g.load()
    for y in range(max(0, int(y0)), min(S, int(y1))):
        for x in range(max(0, int(x0)), min(S, int(x1))):
            t = (x - x0) / (x1 - x0) * (1 - vertical) + (y - y0) / (y1 - y0) * vertical
            px[x, y] = lerp(c0, c1, t)
    return g


def mask_of(draw_fn, scale=1):
    m = Image.new("L", (S * scale, S * scale), 0)
    draw_fn(ImageDraw.Draw(m))
    return m if scale == 1 else m.resize((S, S), Image.LANCZOS)


def shadow(m, color, blur, offset):
    sh = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    sh.paste(color, (0, 0), m)
    img.alpha_composite(sh.filter(ImageFilter.GaussianBlur(blur)), offset)


img = Image.new("RGBA", (S, S), (0, 0, 0, 0))

# Tile
tile = [96, 96, 928, 928]
tile_mask = mask_of(lambda d: d.rounded_rectangle(tile, radius=196, fill=255))
shadow(mask_of(lambda d: d.rounded_rectangle([110, 130, 914, 934], radius=190, fill=255)), (90, 40, 5, 130), 34, (0, 0))
img.paste(grad(tile, (255, 196, 70, 255), (214, 92, 18, 255)), (0, 0), tile_mask)
hl = Image.new("RGBA", (S, S), (0, 0, 0, 0))
ImageDraw.Draw(hl).ellipse([60, -260, 964, 360], fill=(255, 255, 255, 60))
hl = hl.filter(ImageFilter.GaussianBlur(40))
img.paste(hl, (0, 0), Image.composite(hl.split()[3], Image.new("L", (S, S), 0), tile_mask))


def rotated_print(cx, cy, w, h, angle, fill_fn):
    """A white photo print with a picture inside, rotated around its center."""
    layer = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    box = [cx - w / 2, cy - h / 2, cx + w / 2, cy + h / 2]
    ImageDraw.Draw(layer).rounded_rectangle(box, radius=26, fill=(255, 252, 246, 255))
    inner = [box[0] + 26, box[1] + 26, box[2] - 26, box[3] - 26]
    pic = fill_fn(inner)
    pm = mask_of(lambda d: d.rounded_rectangle(inner, radius=12, fill=255))
    layer.paste(pic, (0, 0), pm)
    return layer.rotate(angle, resample=Image.BICUBIC, center=(cx, cy))


def back_picture(box):
    return grad(box, (120, 170, 220, 255), (60, 110, 170, 255))


def sunset_picture(box):
    x0, y0, x1, y1 = box
    p = grad(box, (255, 140, 60, 255), (255, 214, 120, 255), vertical=1.0)
    d = ImageDraw.Draw(p)
    w, h = x1 - x0, y1 - y0
    d.ellipse([x0 + w * 0.56, y0 + h * 0.18, x0 + w * 0.80, y0 + h * 0.18 + w * 0.24], fill=(255, 246, 210, 255))
    d.polygon([(x0, y1), (x0, y0 + h * 0.62), (x0 + w * 0.28, y0 + h * 0.36), (x0 + w * 0.50, y0 + h * 0.60),
               (x0 + w * 0.70, y0 + h * 0.44), (x1, y0 + h * 0.70), (x1, y1)], fill=(120, 52, 30, 255))
    d.polygon([(x0, y1), (x0, y0 + h * 0.80), (x0 + w * 0.40, y0 + h * 0.70), (x1, y0 + h * 0.86), (x1, y1)], fill=(70, 30, 22, 255))
    return p


back = rotated_print(470, 420, 520, 400, 10, back_picture)
shadow(back.split()[3], (90, 40, 5, 120), 18, (0, 12))
img.alpha_composite(back)
front = rotated_print(450, 450, 540, 420, -6, sunset_picture)
shadow(front.split()[3], (90, 40, 5, 150), 22, (0, 16))
img.alpha_composite(front)

# Lens with an aperture, overlapping the bottom-right of the prints
cx, cy, r = 650, 660, 210
lens = Image.new("RGBA", (S * BIG, S * BIG), (0, 0, 0, 0))
ld = ImageDraw.Draw(lens)
B = lambda v: v * BIG
ld.ellipse([B(cx - r), B(cy - r), B(cx + r), B(cy + r)], fill=(34, 26, 20, 255))
ld.ellipse([B(cx - r + 22), B(cy - r + 22), B(cx + r - 22), B(cy + r - 22)], fill=(62, 50, 40, 255))
ld.ellipse([B(cx - r + 44), B(cy - r + 44), B(cx + r - 44), B(cy + r - 44)], fill=(24, 20, 18, 255))
# Six aperture blades around a hexagonal opening
ri = r - 56
hole = 64
for i in range(6):
    a0 = math.radians(i * 60 + 15)
    a1 = math.radians(i * 60 + 75)
    tip0 = (cx + hole * math.cos(a0), cy + hole * math.sin(a0))
    tip1 = (cx + hole * math.cos(a1), cy + hole * math.sin(a1))
    out0 = (cx + ri * math.cos(a0 + 0.5), cy + ri * math.sin(a0 + 0.5))
    out1 = (cx + ri * math.cos(a1 + 0.5), cy + ri * math.sin(a1 + 0.5))
    shade = 70 + i * 14
    ld.polygon([(B(p[0]), B(p[1])) for p in (tip0, out0, out1, tip1)], fill=(shade + 40, shade + 22, shade, 255))
# The hexagonal opening shows an amber glow
hexpts = [(B(cx + hole * math.cos(math.radians(i * 60 + 15))), B(cy + hole * math.sin(math.radians(i * 60 + 15)))) for i in range(6)]
ld.polygon(hexpts, fill=(255, 190, 80, 255))
lens = lens.resize((S, S), Image.LANCZOS)
shadow(lens.split()[3], (60, 25, 0, 170), 22, (0, 16))
img.alpha_composite(lens)

out_dir = os.path.join(root, "src", "LensHawk.Desktop", "Assets")
os.makedirs(out_dir, exist_ok=True)
os.makedirs(os.path.join(root, "assets"), exist_ok=True)
small = img.resize((256, 256), Image.LANCZOS)
small.save(os.path.join(out_dir, "lenshawk.png"))
small.save(os.path.join(root, "assets", "lenshawk-256.png"))
img.save(os.path.join(out_dir, "lenshawk.ico"), sizes=[(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)])
print("icon written")
