"""Polish pass for Kitchen-POV.png (426x240). Keeps every outline and position of the base
and only recolours flat areas: cabinet ("Rak Bahan Makanan"), window ("Jendela"),
stove ("Kompor"), daylight on the wall/counter, and drop shadows.
Usage: python polish_kitchen_pov.py <base.png> <out.png> [preview_x4.png]
"""
import sys
from PIL import Image

base = Image.open(sys.argv[1]).convert("RGB")
W, H = base.size
assert (W, H) == (426, 240), base.size
img = base.copy()
px = img.load()
B = base.load()

OUT = (42, 34, 48)
WALL, WALL_LIT, WALL_SH = (236, 222, 196), (245, 236, 214), (222, 205, 176)
TOP, TOP_LIT, TOP_D, TOP_D_LIT = (232, 214, 182), (241, 227, 198), (214, 194, 160), (224, 206, 174)
WOOD_HL, WOOD_L, WOOD, WOOD_M, WOOD_D = (214, 162, 110), (196, 140, 92), (172, 116, 74), (148, 96, 60), (112, 70, 44)
GRAIN = (160, 106, 66)
BRASS, BRASS_D, BRASS_HL = (222, 176, 92), (176, 132, 60), (246, 214, 140)
SKY, SKY_HI, SKY_SH = (204, 230, 240), (182, 216, 234), (186, 214, 228)
HILL, HILL_D, TREE, TREE_D = (178, 208, 200), (160, 194, 188), (146, 186, 150), (122, 166, 130)
CLOUD, GLARE = (240, 248, 250), (232, 244, 248)
ST, ST_EDGE = (132, 101, 108), (62, 24, 27)
ST_D, ST_DD, ST_L, ST_HL = (112, 84, 92), (92, 66, 74), (152, 122, 128), (176, 150, 154)


def put(x, y, c, only=None):
    if 0 <= x < W and 0 <= y < H and (only is None or B[x, y] in only):
        px[x, y] = c


def fill(x0, y0, x1, y1, c, only=None):
    for y in range(max(0, y0), min(H - 1, y1) + 1):
        for x in range(max(0, x0), min(W - 1, x1) + 1):
            put(x, y, c, only)


# ======================= 1. Striped wall (matches the IH-Wall kitchen) =======================
# IH-Wall uses 2px stripes of these two tones; at this closer POV scale they are 4px wide.
STRIPE = 4
WALL_TONES = {   # tone -> (normal, daylight, shadow)
    0: ((238, 234, 224), (248, 245, 236), (224, 218, 204)),
    1: ((222, 215, 197), (234, 228, 212), (208, 199, 180)),
}
wall_state = {}  # (x, y) -> "lit" / "shadow"


def wall_px(x, y):
    tone = WALL_TONES[(x // STRIPE) % 2]
    s = wall_state.get((x, y))
    return tone[1] if s == "lit" else tone[2] if s == "shadow" else tone[0]


# ======================= 2. Daylight beams (wall + counter) =======================
# Light comes in through the two lower panes and falls down-left. Stepped edges, one tone.
PANES = ((241, 331), (340, 425))


def lit(y):
    s = int((y - 128) * 0.6)
    return [(a - s, b - s) for a, b in PANES]


for y in range(144, 216):
    for a, b in lit(y):
        for x in range(max(0, a), min(W - 1, b) + 1):
            c = B[x, y]
            if c == WALL: wall_state[(x, y)] = "lit"
            elif c == TOP: px[x, y] = TOP_LIT
            elif c == TOP_D: px[x, y] = TOP_D_LIT


# ======================= 3. Drop shadows on the wall =======================
# Light from the right: shadows fall under and to the left of the rack and sill.
def shade(x0, y0, x1, y1):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            if 0 <= x < W and 0 <= y < H and B[x, y] == WALL:
                wall_state[(x, y)] = "shadow"


shade(77, 0, 79, 146)        # left side of the rack
shade(77, 144, 205, 146)     # under the rack ledge
shade(225, 144, 425, 145)    # under the window sill
shade(225, 0, 227, 145)      # left of the window frame

for y in range(H):
    for x in range(W):
        if B[x, y] == WALL:
            px[x, y] = wall_px(x, y)

# ======================= 4. Rak Bahan Makanan (open ingredient rack) =======================
# Open front, dark back panel, wooden side walls, three empty tiers for ingredient sprites.
CX0, CX1 = 86, 201                       # inside the outline
BACK, BACK_D, BACK_SEAM = (98, 62, 46), (76, 46, 36), (86, 54, 40)
# outer stiles + base ledge bevels
for (a, b) in ((81, 84), (203, 206)):
    fill(a, 0, a, 137, WOOD_HL, only=(WOOD_L,))
    fill(b, 0, b, 137, WOOD_M, only=(WOOD_L,))
fill(81, 139, 206, 139, WOOD_HL, only=(WOOD_L,))
fill(81, 142, 206, 142, WOOD_M, only=(WOOD_L,))
# back panel with faint vertical plank seams
fill(CX0, 0, CX1, 137, BACK)
for sx in range(CX0 + 19, CX1 - 4, 19):
    fill(sx, 0, sx, 137, BACK_SEAM)
# inner side walls seen in perspective: left face lit by the window, right face in shade
SIDE = 4
fill(CX0, 0, CX0 + SIDE - 1, 137, WOOD)
fill(CX0 + SIDE - 1, 0, CX0 + SIDE - 1, 137, WOOD_M)
fill(CX1 - SIDE + 1, 0, CX1, 137, WOOD_M)
fill(CX1 - SIDE + 1, 0, CX1 - SIDE + 1, 137, WOOD_D)
# shelves (top face visible from slightly above): board top y, 5px tall incl. outlines
SHELVES = (40, 86)               # two shelves -> three tiers with the bottom board
TIER_FLOOR = 132                 # bottom board of the lowest tier


def shelf(y, bottom=False):
    fill(CX0, y, CX1, y, OUT)                       # back edge of the board
    fill(CX0, y + 1, CX1, y + 2, WOOD_HL)           # top face (lit)
    fill(CX0, y + 3, CX1, y + 3, WOOD_L)
    if bottom:
        fill(CX0, y + 4, CX1, 137, WOOD_L)
        return
    fill(CX0 - 0, y + 4, CX1, y + 5, WOOD_M)        # front lip
    fill(CX0, y + 6, CX1, y + 6, OUT)
    # soft shadow the board casts on the back panel below it
    for x in range(CX0 + SIDE, CX1 - SIDE + 1):
        for yy in (y + 7, y + 8, y + 9):
            if px[x, yy] in (BACK, BACK_SEAM):
                px[x, yy] = BACK_D


for sy in SHELVES:
    shelf(sy)
shelf(TIER_FLOOR, bottom=True)
# shadow at the top of the open box (under the off-frame top board)
for x in range(CX0 + SIDE, CX1 - SIDE + 1):
    for yy in (0, 1):
        if px[x, yy] in (BACK, BACK_SEAM):
            px[x, yy] = BACK_D
# a darker corner where each side wall meets the back panel
for sy0, sy1 in ((0, SHELVES[0] - 1), (SHELVES[0] + 7, SHELVES[1] - 1), (SHELVES[1] + 7, TIER_FLOOR - 1)):
    fill(CX0 + SIDE, sy0, CX0 + SIDE, sy1, BACK_D)
    fill(CX1 - SIDE, sy0, CX1 - SIDE, sy1, BACK_D)
# ======================= 4. Jendela (window) =======================
GX = ((241, 331), (340, 425))          # pane columns
UPPER, LOWER = (0, 43), (52, 127)      # pane rows above / below the transom
# sky: deeper at the top of each pane
for x0, x1 in GX:
    fill(x0, 0, x1, 14, SKY_HI, only=(SKY,))
    fill(x0, 52, x1, 62, SKY_HI, only=(SKY,))
# distant hills + tree line in the lower panes (seen through both panes as one view)
for x in range(241, 426):
    if B[x, 120] != SKY: continue
    hill_top = 100 + int(5 * abs(((x - 241) % 90) - 45) / 45)
    tree_top = 113 + (0, 0, 1, 2, 2, 1, 0, 1, 2, 3, 2, 1)[(x // 3) % 12]
    for y in range(hill_top, 128):
        if B[x, y] != SKY: continue
        px[x, y] = HILL if y > hill_top else HILL_D
    for y in range(tree_top, 128):
        if B[x, y] != SKY: continue
        px[x, y] = TREE if y > tree_top + 1 else TREE_D
# one small cloud
for (a, b, y) in ((262, 278, 70), (258, 284, 71), (258, 284, 72), (266, 274, 69)):
    fill(a, y, b, y, CLOUD, only=(SKY,))
for (a, b, y) in ((372, 384, 22), (368, 390, 23), (368, 390, 24)):
    fill(a, y, b, y, CLOUD, only=(SKY,))
# inner shadow on the glass under the transom/top and beside the left frame
for x0, x1 in GX:
    fill(x0, 52, x1, 53, SKY_SH, only=(SKY, SKY_HI))
    fill(x0, 0, x0 + 1, 43, SKY_SH, only=(SKY, SKY_HI))
    fill(x0, 52, x0 + 1, 127, SKY_SH, only=(SKY, SKY_HI))
# glass glare: two short diagonal streaks per pane
for x0, x1 in GX:
    for (sx, sy, n) in ((x1 - 30, 60, 14), (x1 - 24, 60, 8), (x1 - 22, 8, 10)):
        for i in range(n):
            put(sx + i, sy + n - i, GLARE, only=(SKY,))
# frame bevels: light top/left faces, dark bottom/right faces
fill(229, 0, 229, 137, WOOD_HL, only=(WOOD_L,))
fill(238, 0, 239, 137, WOOD_M, only=(WOOD_L,))
fill(333, 0, 333, 128, WOOD_HL, only=(WOOD_L,))
fill(338, 0, 338, 128, WOOD_M, only=(WOOD_L,))
fill(229, 45, 425, 45, WOOD_HL, only=(WOOD_L,))
fill(229, 50, 425, 50, WOOD_M, only=(WOOD_L,))
fill(229, 129, 425, 129, WOOD_HL, only=(WOOD_L,))
fill(229, 136, 425, 137, WOOD_M, only=(WOOD_L,))
fill(229, 139, 425, 139, WOOD_HL, only=(WOOD_L,))
fill(229, 142, 425, 142, WOOD_M, only=(WOOD_L,))

# ======================= 5. Kompor (stove) =======================
# top surface: darker toward the back, light front lip
for y in range(174, 216):
    for x in range(205, 420):
        if B[x, y] != ST: continue
        if y <= 179: px[x, y] = ST_D
        elif y >= 212: px[x, y] = ST_L
# bevel on the slanted side edges (pixel just inside the outline)
for y in range(174, 216):
    row = [x for x in range(205, 420) if B[x, y] == ST]
    if row:
        put(row[0], y, ST_L, only=(ST,))
        put(row[-1], y, ST_D, only=(ST,))

# burners: flood-fill the inside of each ellipse outline, shade a ring, keep the centre clean
for seed in ((261, 193), (365, 193)):
    inside, stack = set(), [seed]
    while stack:
        x, y = stack.pop()
        if (x, y) in inside or not (205 <= x < 420 and 174 <= y < 216) or B[x, y] != ST:
            continue
        inside.add((x, y))
        stack += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
    if len(inside) > 4000:      # leaked outside the outline: skip rather than paint the stove
        continue
    xs = [p[0] for p in inside]; ys = [p[1] for p in inside]
    cx, cy = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2

    def edge_dist(x, y):
        for r in range(1, 5):
            if any((x + dx, y + dy) not in inside for dx in range(-r, r + 1) for dy in range(-(r + 1) // 2, (r + 1) // 2 + 1)):
                return r
        return 9
    for (x, y) in inside:
        r = edge_dist(x, y)
        if r <= 1:
            px[x, y] = ST_L if (x > cx + 4 and y > cy) else ST_DD     # lit lip lower-right
        elif r <= 2:
            px[x, y] = ST_D
    # small highlight arc at the upper-left of the plate
    hx, hy = int(cx - (max(xs) - min(xs)) * 0.22), int(cy - (max(ys) - min(ys)) * 0.22)
    for k in range(6):
        put(hx + k, hy - (1 if k in (2, 3) else 0), ST_HL, only=(ST,))
# front panel: bevels, control knobs, oven handle
FY0 = 217
for y in range(FY0, H):
    row = [x for x in range(205, 420) if B[x, y] == ST]
    if row:
        put(row[0], y, ST_L, only=(ST,))
        put(row[1], y, ST_L, only=(ST,))
        put(row[-1], y, ST_D, only=(ST,))
fill(213, FY0, 412, FY0, ST_HL, only=(ST,))
fill(213, 226, 412, 226, ST_D, only=(ST,))      # knob strip bottom edge
fill(213, 227, 412, 227, ST_L, only=(ST,))
for kx in (236, 262, 362, 388):                # four knobs
    for dy in range(-3, 4):
        for dx in range(-3, 4):
            d = dx * dx + dy * dy
            if d <= 10:
                put(kx + dx, 221 + dy, OUT if d > 5 else ST_DD)
    put(kx - 1, 220, ST_L)
    fill(kx, 219, kx, 221, ST_HL)              # pointer
# oven door handle
fill(232, 231, 392, 233, OUT)
fill(233, 232, 391, 232, ST_HL)
fill(234, 234, 390, 234, ST_D, only=(ST,))     # handle shadow
fill(216, 236, 409, 239, ST_D, only=(ST,))     # oven door darker lower part

img.save(sys.argv[2])
if len(sys.argv) > 3:
    img.resize((W * 4, H * 4), Image.NEAREST).save(sys.argv[3])
print("saved", sys.argv[2], len(img.getcolors(10000)), "colours")
