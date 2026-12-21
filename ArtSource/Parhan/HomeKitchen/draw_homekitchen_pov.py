"""HomeKitchen-POV.png: 426x240 first-person cooking background for the home kitchen.

Same layout as Truck-POV.png so the cooking UI lines up:
  y 0-59    upper wall (truck: ceiling)        -> wood panelling, shelf (left), window (right)
  y 60      outline
  y 61-161  back panel (truck: window/tiles)  -> cream ceramic tile backsplash
  y 162-173 ledge (truck: sill)                -> wooden backsplash rail
  y 174-211 counter top (empty)
  y 212-216 counter front edge
  y 217-239 front (truck: corrugated panel)    -> wooden drawers
  x 398-425 side pillar                        -> tall pantry cabinet side
Usage: python draw_homekitchen_pov.py <out.png> [preview.png]
"""
import sys
from PIL import Image

W, H = 426, 240
OUT = (42, 34, 48)          # same outline colour as Truck-POV
# warm palette
CEIL, CEIL_D = (236, 222, 196), (214, 196, 166)
WOOD_L, WOOD, WOOD_M, WOOD_D = (196, 140, 92), (172, 116, 74), (148, 96, 60), (112, 70, 44)
TILE, TILE_L, TILE_D, GROUT = (240, 230, 208), (250, 244, 228), (226, 212, 186), (204, 186, 158)
TOP, TOP_L, TOP_D, TOP_S = (232, 214, 182), (242, 228, 200), (214, 194, 160), (222, 202, 168)
TERRA, TERRA_D = (196, 102, 72), (160, 76, 54)
SKY, SKY_L, LEAF, LEAF_D, LEAF_L = (170, 210, 228), (204, 230, 240), (110, 160, 88), (82, 128, 66), (146, 190, 110)
CURT, CURT_D = (214, 120, 96), (180, 92, 74)
GLASS = (226, 236, 232)
WHITE, PLATE_D = (248, 244, 236), (210, 200, 186)
GOLD = (222, 176, 92)
METAL, METAL_D = (176, 172, 168), (128, 124, 122)

img = Image.new("RGB", (W, H), CEIL)
px = img.load()


def rect(x0, y0, x1, y1, c):  # inclusive
    for y in range(max(0, y0), min(H - 1, y1) + 1):
        for x in range(max(0, x0), min(W - 1, x1) + 1):
            px[x, y] = c


def hline(x0, x1, y, c): rect(x0, y, x1, y, c)
def vline(x, y0, y1, c): rect(x, y0, x, y1, c)


def box(x0, y0, x1, y1, fill):
    rect(x0, y0, x1, y1, OUT)
    rect(x0 + 1, y0 + 1, x1 - 1, y1 - 1, fill)


# ---------- ceiling + crown moulding (y 0-11) ----------
rect(0, 0, 397, 5, CEIL)
hline(0, 397, 5, CEIL_D)
hline(0, 397, 6, OUT)
rect(0, 7, 397, 9, WOOD_L)
hline(0, 397, 10, WOOD_D)
hline(0, 397, 11, OUT)

# ---------- wood panelling (y 12-57) ----------
rect(0, 12, 397, 57, WOOD)
for x in range(0, 398, 22):           # plank seams
    vline(x, 12, 57, WOOD_D)
    vline(x + 1, 12, 57, WOOD_L)
for i, x in enumerate(range(6, 398, 22)):   # sparse grain, low noise
    y = 18 + (i * 7) % 30
    hline(x, x + 5, y, WOOD_M)
    hline(x + 8, x + 12, y + 9 if y + 9 < 56 else y - 9, WOOD_M)
# trim rail (y 57-60)
hline(0, 397, 57, OUT)
rect(0, 58, 397, 59, TERRA)
hline(0, 397, 59, TERRA_D)
hline(0, 397, 60, OUT)

# ---------- tile backsplash (y 61-161) ----------
rect(0, 61, 397, 161, TILE)
T = 10
for y in range(61, 162):
    for x in range(0, 398):
        lx, ly = x % T, (y - 61) % T
        if lx == T - 1 or ly == T - 1:
            px[x, y] = GROUT
        elif lx == 0 or ly == 0:
            px[x, y] = TILE_L
        elif lx == T - 2 or ly == T - 2:
            px[x, y] = TILE_D
# a few terracotta accent tiles along the bottom row only
for tx in range(3, 40, 6):
    x0, y0 = tx * T, 61 + 9 * T
    if x0 + T > 398: break
    rect(x0 + 1, y0 + 1, x0 + T - 3, y0 + T - 3, TERRA)
    hline(x0 + 1, x0 + T - 3, y0 + T - 2, TERRA_D)
    vline(x0 + T - 2, y0 + 1, y0 + T - 2, TERRA_D)

# ---------- window, upper right (x 284-370, y 18-108) ----------
WX0, WY0, WX1, WY1 = 284, 18, 370, 108
rect(WX0 - 5, WY0 - 5, WX1 + 5, WY1 + 6, OUT)
rect(WX0 - 4, WY0 - 4, WX1 + 4, WY1 + 5, WOOD_L)
rect(WX0 - 1, WY0 - 1, WX1 + 1, WY1 + 1, OUT)
rect(WX0, WY0, WX1, WY1, SKY)
rect(WX0, WY0, WX1, WY0 + 25, SKY_L)
# soft cloud
rect(WX0 + 10, WY0 + 12, WX0 + 26, WY0 + 15, WHITE)
rect(WX0 + 14, WY0 + 9, WX0 + 22, WY0 + 11, WHITE)
# backyard: hedge + fence + lawn
rect(WX0, WY0 + 58, WX1, WY1, LEAF)
for x in range(WX0, WX1 + 1):
    bump = (x * 37 % 11) // 4
    for y in range(WY0 + 50 + bump, WY0 + 58):
        px[x, y] = LEAF_D if y == WY0 + 50 + bump else LEAF
for x in range(WX0 + 3, WX1, 9):          # fence pickets
    rect(x, WY0 + 60, x + 4, WY0 + 74, WHITE)
    hline(x + 1, x + 3, WY0 + 59, WHITE)
rect(WX0, WY0 + 64, WX1, WY0 + 65, WHITE)
rect(WX0, WY0 + 75, WX1, WY1, LEAF_L)
for x in range(WX0 + 2, WX1, 7):
    px[x, WY0 + 80 + (x % 3) * 6] = LEAF
# mullions
rect((WX0 + WX1) // 2 - 1, WY0, (WX0 + WX1) // 2 + 1, WY1, WOOD_L)
vline((WX0 + WX1) // 2 - 2, WY0, WY1, OUT); vline((WX0 + WX1) // 2 + 2, WY0, WY1, OUT)
rect(WX0, (WY0 + WY1) // 2 - 1, WX1, (WY0 + WY1) // 2 + 1, WOOD_L)
hline(WX0, WX1, (WY0 + WY1) // 2 - 2, OUT); hline(WX0, WX1, (WY0 + WY1) // 2 + 2, OUT)
# glare
for i in range(8):
    px[WX0 + 4 + i, WY0 + 14 - i] = GLASS
# sill
rect(WX0 - 8, WY1 + 6, WX1 + 8, WY1 + 10, OUT)
rect(WX0 - 7, WY1 + 7, WX1 + 7, WY1 + 8, WOOD_L)
hline(WX0 - 7, WX1 + 7, WY1 + 9, WOOD_D)
# small herb pot on the sill
rect(WX1 - 18, WY1 - 1, WX1 - 8, WY1 + 6, OUT)
rect(WX1 - 17, WY1, WX1 - 9, WY1 + 5, TERRA); hline(WX1 - 17, WX1 - 9, WY1 + 5, TERRA_D)
for dx, dy in ((-16, -4), (-14, -7), (-12, -5), (-10, -8), (-13, -2), (-11, -3)):
    rect(WX1 + dx, WY1 + dy, WX1 + dx + 1, WY1 + dy + 2, LEAF_D if dy < -5 else LEAF)
# curtains + valance
for side in (0, 1):
    cx0 = WX0 - 12 if side == 0 else WX1 + 3
    cx1 = WX0 + 4 if side == 0 else WX1 + 19
    for y in range(WY0 - 2, WY1 + 4):
        taper = int((y - WY0) * 0.06)
        a = cx0 + (taper if side == 1 else 0)
        b = cx1 - (taper if side == 0 else 0)
        for x in range(a, b + 1):
            px[x, y] = OUT if x in (a, b) else (CURT_D if (x - a) % 5 == 0 else CURT)
    hline(cx0, cx1, WY1 + 4, OUT)
rect(WX0 - 14, WY0 - 9, WX1 + 21, WY0 + 2, OUT)
rect(WX0 - 13, WY0 - 8, WX1 + 20, WY0 + 1, CURT)
for x in range(WX0 - 13, WX1 + 21, 6):
    rect(x, WY0 + 1, x + 2, WY0 + 2, CURT_D)
hline(WX0 - 13, WX1 + 20, WY0 - 8, (232, 150, 124))

# ---------- shelf with jars and plates, upper left ----------
SY = 50                                  # shelf board top
rect(6, SY, 150, SY + 4, OUT)
rect(7, SY + 1, 149, SY + 2, WOOD_L)
hline(7, 149, SY + 3, WOOD_D)
for bx in (20, 132):                     # brackets on the tiles
    rect(bx, SY + 5, bx + 3, SY + 13, OUT)
    rect(bx + 1, SY + 5, bx + 2, SY + 11, WOOD_D)


def jar(x, w, h, lid, fill):
    y1 = SY - 1
    y0 = y1 - h
    box(x, y0 + 3, x + w, y1, GLASS)
    rect(x + 1, y0 + 3 + h // 3, x + w - 1, y1 - 1, fill)
    box(x + 1, y0, x + w - 1, y0 + 3, lid)
    vline(x + 2, y0 + 5, y1 - 2, WHITE)


jar(12, 10, 16, TERRA, (214, 150, 60))      # turmeric
jar(25, 9, 13, WOOD_D, (150, 60, 44))       # chili
jar(37, 10, 17, TERRA, (236, 228, 206))     # rice/salt
jar(50, 8, 11, WOOD_D, (96, 70, 46))        # pepper
# stacked plates standing on edge
for i, x in enumerate((66, 79, 92)):
    r = 7
    cx, cy = x + r, SY - 1 - r
    for y in range(cy - r, cy + r + 1):
        for xx in range(cx - r, cx + r + 1):
            d = (xx - cx) ** 2 + (y - cy) ** 2
            if d <= (r + 0.4) ** 2:
                px[xx, y] = OUT if d > (r - 0.6) ** 2 else (PLATE_D if d > (r - 2.6) ** 2 else WHITE)
    rect(cx - 2, cy - 2, cx + 2, cy + 2, (232, 120, 96) if i == 1 else (120, 160, 196))
    rect(cx - 1, cy - 1, cx + 1, cy + 1, WHITE)
# small bottle + mortar
box(110, SY - 20, 116, SY - 1, (110, 140, 70))
box(111, SY - 24, 115, SY - 20, WOOD_D)
box(122, SY - 8, 140, SY - 1, (196, 180, 156))
hline(123, 139, SY - 7, (226, 212, 190))
rect(136, SY - 15, 138, SY - 8, OUT); rect(137, SY - 14, 137, SY - 8, WOOD_L)

# ---------- hanging utensil rail under the shelf (on tiles) ----------
RY = 70
rect(14, RY, 118, RY + 2, OUT)
hline(15, 117, RY + 1, METAL)
for x in (15, 117):
    rect(x - 1, RY - 2, x + 1, RY + 4, METAL_D)


def utensil(x, length, head):
    vline(x, RY + 3, RY + 5, METAL_D)               # hook
    rect(x - 1, RY + 6, x + 1, RY + 6 + length, OUT)
    vline(x, RY + 7, RY + 5 + length, WOOD_L)
    hy = RY + 6 + length
    if head == "ladle":
        box(x - 4, hy, x + 4, hy + 6, METAL)
        hline(x - 3, x + 3, hy + 1, METAL_D)
    elif head == "spatula":
        box(x - 3, hy, x + 3, hy + 9, METAL)
        vline(x, hy + 2, hy + 7, METAL_D)
    elif head == "whisk":
        for dx in (-3, -1, 1, 3):
            vline(x + dx, hy, hy + 8, METAL_D if abs(dx) == 3 else METAL)
        hline(x - 2, x + 2, hy + 9, METAL_D)
    elif head == "spoon":
        box(x - 2, hy, x + 2, hy + 6, WOOD_L)
        vline(x, hy + 1, hy + 4, WOOD)


utensil(30, 18, "ladle")
utensil(50, 16, "spatula")
utensil(70, 18, "whisk")
utensil(90, 15, "spoon")
utensil(106, 19, "spatula")

# ---------- back ledge rail (y 162-173) ----------
hline(0, 397, 162, OUT)
rect(0, 163, 397, 172, WOOD)
hline(0, 397, 163, WOOD_L)
hline(0, 397, 171, WOOD_M)
hline(0, 397, 172, WOOD_D)
hline(0, 397, 173, OUT)

# ---------- counter top (y 174-211), left empty ----------
rect(0, 174, 397, 211, TOP)
hline(0, 397, 174, TOP_L)
hline(0, 397, 175, TOP_L)
for i in range(70):                     # light stone speckle
    x = (i * 97 + 13) % 396
    y = 178 + (i * 41) % 32
    px[x, y] = TOP_S if i % 3 else TOP_D
hline(0, 397, 176, TOP_D)  # soft shadow under the rail
rect(0, 208, 397, 211, TOP_D)
# front edge (y 212-216)
rect(0, 212, 397, 215, WOOD_M)
hline(0, 397, 212, WOOD_L)
hline(0, 397, 216, OUT)

# ---------- drawers (y 217-239) ----------
rect(0, 217, 397, 239, WOOD)
DW = 66
for x0 in range(0, 396, DW):
    x1 = min(x0 + DW - 1, 397)
    rect(x0, 217, x1, 239, WOOD_D)
    rect(x0 + 2, 219, x1 - 2, 239, WOOD)
    hline(x0 + 2, x1 - 2, 219, WOOD_L)
    vline(x0 + 2, 219, 239, WOOD_L)
    vline(x1 - 2, 219, 239, WOOD_M)
    rect(x0 + 6, 223, x1 - 6, 239, WOOD_M)           # recessed panel
    rect(x0 + 7, 224, x1 - 7, 239, WOOD)
    hline(x0 + 7, x1 - 7, 224, WOOD_D)
    cx = (x0 + x1) // 2                            # knob
    rect(cx - 5, 227, cx + 5, 230, OUT)
    rect(cx - 4, 228, cx + 4, 229, GOLD)
    hline(cx - 4, cx + 4, 229, (176, 132, 60))
    vline(x0, 217, 239, OUT)

# ---------- right pillar: tall pantry cabinet side (x 398-425, y 0-239) ----------
vline(398, 0, 239, OUT)
rect(399, 0, 425, 239, WOOD_M)
rect(399, 0, 402, 239, WOOD_L)
rect(423, 0, 425, 239, WOOD_D)
for y0 in (8, 86, 164):
    rect(405, y0, 420, y0 + 66, WOOD_D)
    rect(406, y0 + 1, 419, y0 + 65, WOOD)
    vline(406, y0 + 1, y0 + 65, WOOD_L)

out = sys.argv[1] if len(sys.argv) > 1 else "HomeKitchen-POV.png"
img.save(out)
if len(sys.argv) > 2:
    img.resize((W * 4, H * 4), Image.NEAREST).save(sys.argv[2])
print("saved", out, len(img.getcolors(10000)), "colours")
