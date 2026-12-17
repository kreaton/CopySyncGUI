"""Draws the CopySyncGUI icon: two white arrows, one to the right above one to the left
(copy one way, sync both ways), on a teal tile. Each size is drawn for its own pixel grid
so the strokes stay sharp at 16 px.

    python tools/make_icon.py CopySyncGUI/Resources
"""
import sys
from PIL import Image, ImageDraw

TILE = (14, 124, 123)       # teal
TILE_DARK = (8, 92, 104)    # a touch deeper at the bottom, only for 32 px and up
INK = (255, 255, 255)


def draw(s):
    """One icon size. Every straight edge sits on a whole pixel; the image is drawn 8x larger
    and box-filtered down, so only the arrow heads' diagonals are smoothed."""
    k = 8 if s <= 256 else 4
    big = s * k
    u = lambda v: round(v * k)

    img = Image.new("RGBA", (big, big), (0, 0, 0, 0))
    mask = Image.new("L", (big, big), 0)
    radius = max(2, round(s * 0.19)) * k
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, big - 1, big - 1), radius=radius, fill=255)
    if s >= 32:
        tile = Image.new("RGBA", (1, 2))
        tile.putpixel((0, 0), TILE + (255,))
        tile.putpixel((0, 1), TILE_DARK + (255,))
        tile = tile.resize((big, big), Image.BILINEAR)
    else:
        tile = Image.new("RGBA", (big, big), TILE + (255,))
    img.paste(tile, (0, 0), mask)

    d = ImageDraw.Draw(img)
    ink = INK + (255,)

    w = max(2, round(s * 0.11))            # shaft thickness
    margin = max(2, round(s * 0.16))       # left and right space
    head_len = max(3, round(s * 0.22))     # arrow head length
    head_half = max(2, round(s * 0.13))    # half the head's height
    x0, x1 = margin, s - margin
    gap = max(2, round(s * 0.16))          # space between the two arrows
    centre = s / 2
    y_top = round(centre - gap / 2 - w)    # top shaft's upper edge
    y_bot = round(centre + gap / 2)        # bottom shaft's upper edge

    # Top arrow, pointing right
    mid = y_top + w / 2
    d.rectangle((u(x0), u(y_top), u(x1 - head_len + 1) - 1, u(y_top + w) - 1), fill=ink)
    d.polygon([(u(x1 - head_len), u(mid - head_half)), (u(x1), u(mid)), (u(x1 - head_len), u(mid + head_half))], fill=ink)

    # Bottom arrow, pointing left
    mid = y_bot + w / 2
    d.rectangle((u(x0 + head_len - 1), u(y_bot), u(x1) - 1, u(y_bot + w) - 1), fill=ink)
    d.polygon([(u(x0 + head_len), u(mid - head_half)), (u(x0), u(mid)), (u(x0 + head_len), u(mid + head_half))], fill=ink)

    img = Image.composite(img, Image.new("RGBA", (big, big), (0, 0, 0, 0)), mask)
    return img.resize((s, s), Image.BOX)


def main(out_dir):
    sizes = [16, 20, 24, 32, 40, 48, 64, 96, 128, 256]
    frames = [draw(s) for s in sizes]
    frames[-1].save(f"{out_dir}/app.ico", format="ICO", sizes=[(s, s) for s in sizes], append_images=frames[:-1])
    full = draw(512)
    full.save(f"{out_dir}/app-512.png")
    # Preview sheet for checking the small sizes
    sheet = Image.new("RGBA", (sum(sizes) + 20 * len(sizes) + 532, 532), (243, 244, 246, 255))
    sheet.alpha_composite(full, (10, 10))
    x = 542
    for f in frames:
        sheet.alpha_composite(f, (x, 266 - f.size[1] // 2))
        x += f.size[0] + 20
    sheet.save(f"{out_dir}/../../tools/icon-preview.png")


if __name__ == "__main__":
    main(sys.argv[1])
