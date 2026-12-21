"""Rolling Kitchen - City props: outdoor dining set, market crates/barrel, construction barrier/cone, bin, menu board.

1 px = 0.1 world unit. One atlas PNG; prints Unity sprite rects (bottom-left origin, 1 px outline margin).
Usage: python draw_city_props.py <out.png> [preview.png]
"""
import os
import sys

from PIL import Image

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "HomeExterior"))
from draw_village_houses import Canvas, mix  # noqa: E402

W, H = 208, 56
cv = Canvas(W, H)
RECTS = {}
WOOD = ((183, 121, 70), (214, 160, 100), (110, 62, 40))   # matches the market stall wood
METAL = ((96, 100, 112), (140, 146, 158), (60, 62, 72))


def slot(name, x0, y0, w, h):
    RECTS[name] = (x0 - 1, H - (y0 + h + 1), w + 2, h + 2)


def table_top(x0, y0, w, d, pal):
    """Table seen from slightly above: top surface d px deep + 2 px front edge."""
    cv.rect(x0, y0, x0 + w - 1, y0 + d - 1, pal[0])
    cv.hline(x0, x0 + w - 1, y0, pal[1])
    for x in range(x0 + 5, x0 + w - 1, 6):
        cv.vline(x, y0 + 1, y0 + d - 1, mix(pal[0], pal[2], 0.35))
    cv.rect(x0, y0 + d, x0 + w - 1, y0 + d + 1, pal[2])


def legs(xs, y0, y1, pal):
    for x in xs:
        cv.rect(x, y0, x + 1, y1, pal[2])
        cv.set(x, y0, pal[0])


# --- parasol table (40x40) ---
PX, PY = 1, 2
cx = PX + 19
cols = [(214, 58, 64), (246, 238, 220)]
for y in range(PY, PY + 16):            # canopy: octagonal dome seen from above-front
    t = (y - PY) / 15
    half = int(8 + 11 * min(1, t * 1.6))
    for x in range(cx - half, cx + half + 1):
        seg = int(((x - cx) / max(1, half) + 1) * 3)  # 6 radial panels
        c = cols[seg % 2]
        if y >= PY + 13:
            c = mix(c, (0, 0, 0), 0.25)
        elif (x - cx) < -half * 0.4 and y < PY + 8:
            c = mix(c, (255, 255, 255), 0.18)
        cv.set(x, y, c)
for x in range(cx - 19, cx + 20, 4):    # scalloped hem
    cv.set(x, PY + 16, cols[0]); cv.set(x + 1, PY + 16, cols[0])
cv.set(cx, PY - 1, (230, 200, 120))
cv.rect(cx - 1, PY + 17, cx, PY + 26, METAL[1])           # pole
table_top(PX + 6, PY + 26, 28, 6, WOOD)
legs((PX + 8, PX + 31), PY + 34, PY + 38, WOOD)
cv.rect(cx - 1, PY + 34, cx, PY + 37, METAL[2])
slot("Table-Parasol", PX, PY - 1, 40, 40)

# --- plain wooden table (28x14) ---
TX, TY = 45, 25
table_top(TX, TY, 28, 7, WOOD)
legs((TX + 2, TX + 24), TY + 9, TY + 13, WOOD)
slot("Table-Wood", TX, TY, 28, 14)

# --- stool (8x9) ---
SX, SY = 45, 3
cv.rect(SX, SY, SX + 7, SY + 2, WOOD[1])
cv.hline(SX, SX + 7, SY + 3, WOOD[2])
legs((SX + 1, SX + 5), SY + 4, SY + 8, WOOD)
slot("Stool", SX, SY, 8, 9)

# --- A-frame menu board (14x18) ---
MX, MY = 58, 2
cv.rect(MX, MY, MX + 13, MY + 13, WOOD[0])
cv.rect(MX + 2, MY + 2, MX + 11, MY + 11, (44, 56, 52))
for y in (MY + 4, MY + 7, MY + 10):
    for x in range(MX + 3, MX + 10, 2):
        cv.set(x, y, (232, 232, 220) if (x + y) % 4 else (246, 196, 84))
legs((MX + 1, MX + 11), MY + 14, MY + 17, WOOD)
slot("Menu-Board", MX, MY, 14, 18)

# --- trash bin (10x14) ---
BX, BY = 78, 4
cv.rect(BX, BY, BX + 9, BY + 2, (52, 110, 78))
cv.hline(BX, BX + 9, BY, (96, 160, 116))
cv.rect(BX + 1, BY + 3, BX + 8, BY + 13, (68, 136, 96))
cv.vline(BX + 1, BY + 3, BY + 13, (100, 170, 124))
for x in (BX + 3, BX + 6):
    cv.vline(x, BY + 5, BY + 12, (44, 96, 66))
slot("Trash-Bin", BX, BY, 10, 14)

# --- wooden crate (14x12) & barrel (10x14) for the market ---
CX, CY = 94, 4
cv.rect(CX, CY, CX + 13, CY + 3, WOOD[1])           # top
cv.rect(CX, CY + 4, CX + 13, CY + 11, WOOD[0])      # front
for y in (CY + 4, CY + 7, CY + 10):
    cv.hline(CX, CX + 13, y, WOOD[2])
for x in (CX, CX + 13):
    cv.vline(x, CY + 4, CY + 11, WOOD[2])
for i in range(8):                                   # diagonal brace
    cv.set(CX + 1 + i * 12 // 8, CY + 11 - i, WOOD[2])
slot("Crate", CX, CY, 14, 12)

RX, RY = 112, 3
for y in range(RY, RY + 14):
    bulge = 1 if RY + 3 <= y <= RY + 10 else 0
    for x in range(RX - bulge, RX + 10 + bulge):
        c = WOOD[0] if (x - RX) % 3 else WOOD[2]
        if y in (RY + 3, RY + 10):
            c = METAL[0]
        cv.set(x, y, c)
cv.rect(RX, RY, RX + 9, RY + 1, WOOD[1])
slot("Barrel", RX - 1, RY, 12, 14)

# --- construction barrier (sawhorse, 28x14) & traffic cone (8x11) ---
KX, KY = 128, 4
for y in range(KY, KY + 6):
    for x in range(KX, KX + 28):
        cv.set(x, y, (240, 120, 40) if ((x - KX) + (y - KY)) // 4 % 2 == 0 else (246, 240, 230))
cv.hline(KX, KX + 27, KY + 6, (150, 70, 30))
legs((KX + 2, KX + 24), KY + 7, KY + 13, METAL)
slot("Barrier", KX, KY, 28, 14)

NX, NY = 162, 4
for y in range(NY, NY + 9):
    half = 1 + (y - NY) * 3 // 9
    for x in range(NX + 4 - half, NX + 4 + half):
        c = (246, 240, 230) if y in (NY + 3, NY + 4) else (240, 110, 40)
        cv.set(x, y, c)
cv.rect(NX, NY + 9, NX + 7, NY + 10, (60, 62, 72))
slot("Cone", NX, NY, 8, 11)

# --- "Segera Dibuka" construction sign board (22x20) ---
GX, GY = 178, 2
cv.rect(GX, GY, GX + 21, GY + 11, (246, 204, 70))
cv.rect(GX + 1, GY + 1, GX + 20, GY + 10, (250, 220, 96))
for x in range(GX + 3, GX + 19, 2):
    cv.set(x, GY + 4, (40, 40, 48)); cv.set(x, GY + 7, (40, 40, 48))
for i in range(5):                       # hazard stripe at the bottom of the board
    cv.rect(GX + i * 4 + 1, GY + 10, GX + i * 4 + 2, GY + 11, (40, 40, 48))
legs((GX + 3, GX + 17), GY + 12, GY + 19, METAL)
slot("Sign-Construction", GX, GY, 22, 20)

cv.outline_outside()
cv.img.save(sys.argv[1])
for k, v in RECTS.items():
    print(k, *v)
if len(sys.argv) > 2:
    pv = Image.new("RGBA", (W, H), (120, 128, 136, 255))
    pv.alpha_composite(cv.img)
    pv.resize((W * 5, H * 5), Image.NEAREST).save(sys.argv[2])

