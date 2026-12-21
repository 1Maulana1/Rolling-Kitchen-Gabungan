"""Rolling Kitchen - small village props missing from the project (fence, bench, mailbox, sign, flower bed).

1 px = 0.1 world unit. Writes one atlas PNG and prints the sprite rects (Unity, bottom-left origin)
so the importer can slice it. Usage: python draw_village_props.py <out.png> [preview.png]
"""
import sys

from PIL import Image

from draw_village_houses import OUT, Canvas, mix

WOOD = ((150, 100, 62), (180, 128, 82), (104, 66, 40))
PAINT = ((236, 230, 214), (250, 246, 236), (196, 186, 168))  # white picket paint

W, H = 136, 40
cv = Canvas(W, H)
SPRITES = {}


def slot(name, x0, y0, w, h, side_margin=True):
    """Rect of the drawn item plus 1 px for the outline (bottom-left origin for Unity)."""
    m = 1 if side_margin else 0
    SPRITES[name] = (x0 - m, H - (y0 + h + 1), w + 2 * m, h + 2)


def post(x, y0, y1, pal):
    cv.rect(x, y0 + 1, x + 3, y1, pal[0])
    cv.vline(x, y0 + 1, y1, pal[1])
    cv.vline(x + 3, y0 + 1, y1, pal[2])
    cv.set(x + 1, y0, pal[1]); cv.set(x + 2, y0, pal[0])


# --- white picket fence segment, 32 px (tiles seamlessly; posts at 0 and 16) ---
FX, FY = 2, 2
for x in range(FX, FX + 32, 4):  # pickets
    if (x - FX) % 16 == 0:
        continue
    cv.rect(x + 1, FY + 4, x + 2, FY + 13, PAINT[0])
    cv.set(x + 1, FY + 3, PAINT[1])
    cv.vline(x + 2, FY + 5, FY + 13, PAINT[2])
for ry in (FY + 6, FY + 10):  # rails
    cv.hline(FX, FX + 31, ry, PAINT[2])
    cv.hline(FX, FX + 31, ry - 1, PAINT[0])
for x in (FX, FX + 16):
    post(x, FY + 1, FY + 13, PAINT)
slot("Fence-Picket", FX, FY, 32, 14, side_margin=False)

# end post (to close a fence run on the right)
post(40, FY + 1, FY + 13, PAINT)
slot("Fence-Post", 40, FY, 4, 14)

# --- wooden bench, 28x14 ---
BX, BY = 48, 2
cv.rect(BX + 1, BY + 1, BX + 26, BY + 5, WOOD[0])  # backrest planks
cv.hline(BX + 1, BX + 26, BY + 3, WOOD[2])
cv.hline(BX + 1, BX + 26, BY + 1, WOOD[1])
cv.rect(BX, BY + 7, BX + 27, BY + 10, WOOD[1])  # seat
cv.hline(BX, BX + 27, BY + 9, WOOD[0])
cv.hline(BX, BX + 27, BY + 10, WOOD[2])
for lx in (BX + 2, BX + 23):
    cv.rect(lx, BY + 11, lx + 2, BY + 13, (70, 72, 80))
    cv.rect(lx, BY + 5, lx + 2, BY + 6, (70, 72, 80))
slot("Bench", BX, BY, 28, 14)

# --- mailbox on a post, 10x18 ---
MX, MY = 80, 2
cv.rect(MX + 4, MY + 8, MX + 5, MY + 17, WOOD[0])
cv.vline(MX + 5, MY + 8, MY + 17, WOOD[2])
cv.rect(MX, MY + 1, MX + 9, MY + 8, (200, 60, 56))
cv.hline(MX + 1, MX + 8, MY + 1, (232, 104, 96))
cv.rect(MX + 2, MY + 4, MX + 7, MY + 5, (120, 34, 34))
cv.set(MX + 9, MY + 2, (236, 196, 84)); cv.set(MX + 9, MY + 3, (236, 196, 84))
slot("Mailbox", MX, MY, 10, 18)

# --- wooden signpost, 18x20 ---
SX, SY = 96, 2
cv.rect(SX + 8, SY + 9, SX + 9, SY + 19, WOOD[0])
cv.vline(SX + 9, SY + 9, SY + 19, WOOD[2])
cv.rect(SX, SY + 1, SX + 17, SY + 9, WOOD[1])
cv.hline(SX, SX + 17, SY + 5, WOOD[0])
cv.hline(SX + 1, SX + 16, SY + 1, mix(WOOD[1], (255, 255, 255), 0.2))
for x in range(SX + 3, SX + 15, 2):  # carved text marks
    cv.set(x, SY + 3, WOOD[2]); cv.set(x, SY + 7, WOOD[2])
slot("Signpost", SX, SY, 18, 20)

# --- flower bed / planter, 30x10 ---
PX, PY = 2, 26
cv.rect(PX, PY + 4, PX + 29, PY + 9, (122, 80, 52))
cv.hline(PX, PX + 29, PY + 4, (150, 102, 66))
cv.hline(PX, PX + 29, PY + 7, (96, 62, 40))
cols = [(204, 62, 72), (236, 196, 84), (226, 120, 170), (250, 246, 236)]
for x in range(PX + 1, PX + 29):
    cv.set(x, PY + 3, (64, 128, 64))
    cv.set(x, PY + 2, (84, 150, 74) if x % 2 else (64, 128, 64))
    if x % 3 == 1:
        c = cols[(x // 3) % len(cols)]
        cv.set(x, PY + 1, c); cv.set(x + 1, PY + 2, c); cv.set(x - 1, PY + 2, c)
        cv.set(x, PY + 2, (255, 232, 140))
slot("FlowerBed", PX, PY, 30, 10)

cv.outline_outside()
cv.img.save(sys.argv[1])
for k, v in SPRITES.items():
    print(k, *v)
if len(sys.argv) > 2:
    pv = Image.new("RGBA", (W, H), (120, 150, 104, 255))
    pv.alpha_composite(cv.img)
    pv.resize((W * 6, H * 6), Image.NEAREST).save(sys.argv[2])
