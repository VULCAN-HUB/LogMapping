"""LogMapping icon: orange rounded square, white drive, magnifier bottom-right. Usage: python make_icon.py OUT_DIR"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw

S = 1024
ORANGE = (211, 84, 0, 255)      # #D35400 brand
WHITE = (255, 255, 255, 255)

def draw(size_hint):
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    pad = 72
    d.rounded_rectangle([pad, pad, S - pad, S - pad], radius=200, fill=ORANGE)
    # drive body
    x0, y0, x1, y1 = 196, 300, 828, 600
    d.rounded_rectangle([x0, y0, x1, y1], radius=70, fill=WHITE)
    if size_hint >= 32:  # detail lines only where they survive downscaling
        for i in range(4):
            lx = 270 + i * 70
            d.rounded_rectangle([lx, 400, lx + 34, 500], radius=17, fill=ORANGE)
    d.ellipse([700, 420, 760, 480], fill=ORANGE)  # activity LED
    # magnifier: orange ring cut-out keeps it readable over the drive
    cx, cy, r, w = 640, 640, 150, 58
    d.ellipse([cx - r - 34, cy - r - 34, cx + r + 34, cy + r + 34], fill=ORANGE)
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=WHITE)
    d.ellipse([cx - r + w, cy - r + w, cx + r - w, cy + r - w], fill=ORANGE)
    d.line([(cx + 105, cy + 105), (cx + 225, cy + 225)], fill=WHITE, width=82)
    d.ellipse([cx + 225 - 41, cy + 225 - 41, cx + 225 + 41, cy + 225 + 41], fill=WHITE)
    return im

out = Path(sys.argv[1])
sizes = [16, 20, 24, 32, 40, 48, 64, 96, 128, 256]
frames = [draw(s).resize((s, s), Image.LANCZOS) for s in sizes]
frames[-1].save(out / "icon.ico", sizes=[(s, s) for s in sizes], append_images=frames[:-1])
draw(256).resize((256, 256), Image.LANCZOS).save(out / "icon-preview.png")
