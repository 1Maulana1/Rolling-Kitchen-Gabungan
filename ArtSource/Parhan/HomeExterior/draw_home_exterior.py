"""Rolling Kitchen - Home exterior (modern Indonesian minimalist house), top-down 3/4 pixel art.

1 px = 0.1 world unit (same scale as the 16x32 player). Transparent background, tightly cropped.
Usage: python draw_home_exterior.py <out.png> [preview.png]
"""
import random
import sys

from PIL import Image, ImageDraw

W, H = 136, 160
GROUND = 155  # last wall row

# ---------------- palette ----------------
OUT = (34, 30, 38, 255)
TRIM, TRIM_SH, TRIM_DK = (244, 241, 233), (208, 204, 196), (150, 145, 138)
ROOF_L = dict(base=(84, 90, 104), hi=(108, 115, 130), dk=(52, 56, 68))      # lit plane (light from top-left)
ROOF_R = dict(base=(62, 67, 80), hi=(80, 86, 100), dk=(40, 43, 54))
CAP = ((112, 118, 132), (74, 79, 92), (44, 47, 58))
WALL_A = ((234, 222, 198), (218, 204, 178), (244, 236, 216))                # cream stucco
GABLE_A = ((150, 140, 128), (136, 126, 115), (162, 152, 140))               # taupe gable
WALL_B = ((170, 162, 151), (156, 148, 138), (182, 174, 163))                # warm grey
GABLE_B = ((228, 216, 192), (212, 198, 172), (240, 230, 208))
GLASS_TOP, GLASS_BOT = (74, 96, 118), (42, 56, 74)
GLASS_HI, GLASS_HI2 = (156, 186, 210), (118, 148, 176)
WOOD, WOOD_DK, WOOD_HI = (98, 62, 42), (70, 42, 28), (122, 80, 54)
STONES = [(150, 84, 56), (174, 104, 66), (126, 72, 50), (190, 128, 86), (110, 62, 46), (162, 112, 80)]
MORTAR = (78, 58, 48)
PLINTH = ((146, 138, 128), (118, 110, 102), (160, 152, 142))
STEP = ((198, 192, 182), (222, 216, 206), (160, 154, 146))

# ---------------- labels ----------------
RA_L, RA_R, RB_L, RB_R, GA, GB, WA, WB, FA, FB = range(1, 11)
A_SET, B_SET = {RA_L, RA_R, GA, WA, FA}, {RB_L, RB_R, GB, WB, FB}

lab = Image.new("L", (W, H), 0)
d = ImageDraw.Draw(lab)


def block(rx, ay, slope, wx0, wx1, top, rl, rr, gable, wall, fascia):
    x0, x1 = wx0 - 4, wx1 + 4
    ey = round(ay + slope * (rx - x0))
    gb = round(ay + 3 + slope * (rx - wx0))
    d.rectangle([wx0, gb, wx1, GROUND], fill=wall)
    d.polygon([(rx, ay + 3), (wx0, gb), (wx1, gb)], fill=gable)
    d.polygon([(rx, ay - 1), (x0, ey), (x0, ey + 3), (rx, ay + 3), (x1, ey + 3), (x1, ey)], fill=fascia)
    d.polygon([(x0, top), (rx, top), (rx, ay), (x0, ey)], fill=rl)
    d.polygon([(rx, top), (x1, top), (x1, ey), (rx, ay)], fill=rr)
    return gb


# back block (B, right, lower) first, then the main gable (A, left) in front of it
RXB, RXA = 92, 32
TOP_A, TOP_B = 16, 32
GB_B = block(RXB, 78, 1.0, 58, 126, TOP_B, RB_L, RB_R, GB, WB, FB)
GB_A = block(RXA, 60, 34 / 30, 6, 58, TOP_A, RA_L, RA_R, GA, WA, FA)

L = lab.load()
img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
P = img.load()


def h(x, y, k=0):
    return (x * 73856093 ^ y * 19349663 ^ k * 83492791) & 0xFFFF


def stucco(pal, x, y):
    n = h(x, y)
    if n % 19 == 0:
        return pal[1]
    if n % 23 == 0:
        return pal[2]
    return pal[0]


def mix(a, b, t):
    return tuple(int(p + (q - p) * t) for p, q in zip(a, b))


def roof(x, y, rx, left, top):
    """Concrete tile courses run parallel to the ridge; each course: lit lip, body, overlap shadow."""
    pal = ROOF_L if left else ROOF_R
    dist = (rx - x) if left else (x - rx)
    if dist <= 2:  # ridge cap (bubungan), 5 px wide
        c = (CAP[0], CAP[1], CAP[2])[min(2, dist)] if left else (CAP[1], CAP[2], CAP[2])[min(2, dist)]
        if dist == 2:
            c = pal["dk"]
        elif (y - top) % 6 == 0:
            c = CAP[2]
        return c
    if y - top < 2:  # back eave edge
        return pal["dk"]
    course, u = (dist - 3) // 6, (dist - 3) % 6
    if u == 5:
        return pal["dk"]
    mid = mix(pal["base"], pal["dk"], 0.45)
    if (y + course * 4) % 9 == 0:
        return mid
    base = pal["hi"] if u == 0 else (mid if u == 4 else pal["base"])
    return mix(base, pal["dk"], min(0.35, dist / 110))  # darker toward the eave


for y in range(H):
    for x in range(W):
        l = L[x, y]
        if l == 0:
            continue
        if l in (RA_L, RA_R, RB_L, RB_R):
            a = l in (RA_L, RA_R)
            c = roof(x, y, RXA if a else RXB, l in (RA_L, RB_L), TOP_A if a else TOP_B)
        elif l in (FA, FB):
            c = TRIM
        elif l == GA:
            c = stucco(GABLE_A, x, y)
        elif l == GB:
            c = stucco(GABLE_B, x, y)
        elif l == WA:
            c = stucco(WALL_A, x, y)
        else:
            c = stucco(WALL_B, x, y)
        P[x, y] = c + (255,)


def lbl(x, y):
    return L[x, y] if 0 <= x < W and 0 <= y < H else 0


def darken(x, y, f):
    r, g, b, a = P[x, y]
    if a:
        P[x, y] = (int(r * f), int(g * f), int(b * f), a)


# structural shading from the label map
ROOFS = {RA_L, RA_R, RB_L, RB_R}
for y in range(H):
    for x in range(W):
        l = L[x, y]
        if l in ROOFS and lbl(x, y + 1) in (FA, FB):
            P[x, y] = OUT                      # roof edge line above the white fascia
        elif l in (FA, FB) and lbl(x, y + 1) not in (FA, FB):
            P[x, y] = TRIM_SH + (255,)         # underside of fascia board
        elif l in (GA, GB, WA, WB) and (lbl(x, y - 1) in (FA, FB) or lbl(x, y - 2) in (FA, FB)):
            darken(x, y, 0.8)                  # eave shadow on the gable face
        if l in B_SET and any(lbl(x - k, y) in A_SET for k in (1, 2, 3)):
            darken(x, y, 0.78)                 # main block casts shadow on the wing
        if l == RA_R and lbl(x + 1, y) in B_SET:
            P[x, y] = OUT                      # side edge of main roof over the wing
        if l == WA and lbl(x + 1, y) == WB:
            P[x, y] = OUT


def rect(x0, y0, x1, y1, c):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            P[x, y] = c if len(c) == 4 else c + (255,)


def beam(x0, x1, y0, thick):
    rect(x0, y0, x1, y0 + thick - 1, TRIM)
    for x in range(x0, x1 + 1):
        P[x, y0 + thick - 1] = TRIM_SH + (255,)
        P[x, y0 + thick] = OUT
        darken(x, y0 + thick + 1, 0.8)
        darken(x, y0 + thick + 2, 0.88)


def glass(x, y, y0, y1):
    t = (y - y0) / max(1, y1 - y0)
    c = tuple(int(a + (b - a) * t) for a, b in zip(GLASS_TOP, GLASS_BOT))
    k = (x - y) % 13
    if t < 0.6 and k in (0, 1):
        c = GLASS_HI if k == 0 else GLASS_HI2
    if y == y0:
        c = tuple(int(v * 0.7) for v in c)
    return c + (255,)


def window(x0, y0, x1, y1, panes=1, transom=None, sill=True):
    thin = (x1 - x0) < 8
    fw = 1 if thin else 2
    rect(x0, y0, x1, y1, OUT)
    rect(x0 + 1, y0 + 1, x1 - 1, y1 - 1, TRIM)
    gx0, gy0, gx1, gy1 = x0 + 1 + fw, y0 + 1 + fw, x1 - 1 - fw, y1 - 1 - fw
    for y in range(gy0, gy1 + 1):
        for x in range(gx0, gx1 + 1):
            P[x, y] = glass(x, y, gy0, gy1)
    for y in range(y0 + 1, y1):  # frame shade on right/bottom
        P[x1 - 1, y] = TRIM_SH + (255,)
    for x in range(x0 + 1, x1):
        P[x, y1 - 1] = TRIM_SH + (255,)
    gw = gx1 - gx0 + 1
    for i in range(1, panes):
        mx = gx0 + round(gw * i / panes) - 1
        for y in range(gy0, gy1 + 1):
            P[mx, y] = TRIM + (255,)
            P[mx + 1, y] = TRIM_SH + (255,) if P[mx + 1, y][:3] != TRIM else P[mx + 1, y]
    if transom:
        for x in range(gx0, gx1 + 1):
            P[x, transom] = TRIM + (255,)
            P[x, transom + 1] = TRIM_SH + (255,)
    if sill:
        rect(x0 - 1, y1 + 1, x1 + 1, y1 + 1, TRIM)
        rect(x0 - 1, y1 + 2, x1 + 1, y1 + 2, OUT)
        for x in range(x0, x1 + 1):
            darken(x, y1 + 3, 0.82)


# ---------------- block A (main gable, left) ----------------
beam(6, 58, GB_A, 3)
window(24, 74, 29, 90, sill=False)              # slim vertical gable windows
window(35, 74, 40, 90, sill=False)
window(16, 106, 48, 143, panes=3, transom=115)  # tall living-room window

# ---------------- block B (porch wing, right) ----------------
beam(58, 126, GB_B, 4)
# gable vent with louvres
rect(85, 95, 99, 107, OUT)
rect(86, 96, 98, 106, TRIM)
for y in range(97, 106):
    for x in range(87, 98):
        P[x, y] = (OUT if y % 2 else TRIM_DK + (255,))

# natural stone accent pillar (batu alam)
rng = random.Random(7)
SX0, SX1, SY0 = 59, 67, GB_B + 5
y = SY0
row = 0
while y <= GROUND:
    hgt = 3 if row % 2 else 4
    x = SX0 - rng.randint(0, 3)
    while x <= SX1:
        wdt = rng.randint(3, 6)
        col = rng.choice(STONES)
        for yy in range(y, min(y + hgt, GROUND + 1)):
            for xx in range(max(x, SX0), min(x + wdt, SX1 + 1)):
                edge_r, edge_b = xx == x + wdt - 1, yy == y + hgt - 1
                if edge_r or edge_b:
                    c = MORTAR
                elif yy == y or xx == x:
                    c = tuple(min(255, v + 22) for v in col)
                elif h(xx, yy, 3) % 7 == 0:
                    c = tuple(int(v * 0.86) for v in col)
                else:
                    c = col
                P[xx, yy] = c + (255,)
        x += wdt
    y += hgt
    row += 1
for yy in range(SY0, GROUND + 1):
    P[SX0 - 1, yy] = OUT
    P[SX1 + 1, yy] = OUT
    darken(SX1 + 2, yy, 0.8)

# front door (dark wood + glass strip) with white frame
DX0, DX1, DY0 = 71, 90, 121
rect(DX0, DY0, DX1, GROUND, OUT)
rect(DX0 + 1, DY0 + 1, DX1 - 1, GROUND, TRIM)
for yy in range(DY0 + 1, GROUND + 1):
    P[DX1 - 1, yy] = TRIM_SH + (255,)
rect(DX0 + 3, DY0 + 3, DX1 - 3, GROUND, OUT)
for yy in range(DY0 + 4, GROUND + 1):
    for xx in range(DX0 + 4, DX1 - 3):
        c = WOOD_DK if (xx - DX0) % 4 == 0 else WOOD
        if (xx - DX0) % 4 == 1:
            c = WOOD_HI
        if yy == DY0 + 4:
            c = WOOD_DK
        P[xx, yy] = c + (255,)
for yy in range(DY0 + 6, GROUND - 3):        # vertical glass strip
    P[DX0 + 5, yy] = OUT
    P[DX0 + 8, yy] = OUT
    for xx in (DX0 + 6, DX0 + 7):
        P[xx, yy] = glass(xx, yy, DY0 + 6, GROUND - 4)
rect(DX1 - 7, 138, DX1 - 6, 140, (222, 190, 92))  # handle
P[DX1 - 6, 140] = (150, 118, 50, 255)

# porch window
window(97, 124, 117, 146, panes=2)

# white canopy post on the right corner of the porch
for yy in range(GB_B + 5, GROUND + 1):
    P[119, yy] = OUT
    rect(120, yy, 123, yy, TRIM)
    P[123, yy] = TRIM_SH + (255,)
    P[124, yy] = OUT
    darken(118, yy, 0.82)

# warm wall lamp beside the door
rect(92, 125, 95, 130, OUT)
rect(93, 126, 94, 129, (255, 220, 140))
P[93, 126] = (255, 244, 200, 255)
darken(93, 131, 0.85)
darken(94, 131, 0.85)

# ---------------- plinth + entrance step ----------------
for yy in range(GROUND - 3, GROUND + 1):
    for xx in range(W):
        if L[xx, yy] in (WA, WB) and not (DX0 <= xx <= DX1) and not (SX0 - 1 <= xx <= SX1 + 1) and not (119 <= xx <= 124):
            c = PLINTH[1] if yy == GROUND - 3 else (PLINTH[2] if h(xx, yy, 5) % 9 == 0 else PLINTH[0])
            P[xx, yy] = c + (255,)
rect(DX0 - 2, GROUND - 1, DX1 + 2, GROUND, STEP[0])
rect(DX0 - 2, GROUND - 2, DX1 + 2, GROUND - 2, STEP[1])
for xx in range(DX0 - 3, DX1 + 4):
    P[xx, GROUND - 3] = OUT if not (DX0 <= xx <= DX1) else P[xx, GROUND - 3]

# ---------------- outer outline ----------------
alpha = [[P[x, y][3] for y in range(H)] for x in range(W)]
for y in range(H):
    for x in range(W):
        if not alpha[x][y]:
            continue
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nx, ny = x + dx, y + dy
            if not (0 <= nx < W and 0 <= ny < H) or not alpha[nx][ny]:
                P[x, y] = OUT
                break

bbox = img.getbbox()
out = img.crop(bbox)
out.save(sys.argv[1])
door_cx = (DX0 + DX1) / 2 - bbox[0]
print(f"size {out.size} bbox {bbox} door x {DX0 - bbox[0]}..{DX1 - bbox[0]} centre {door_cx} pivot_x {door_cx / out.size[0]:.4f}")

if len(sys.argv) > 2:  # preview: 5x, with a 16x32 player-sized marker beside the door
    pv = Image.new("RGBA", (out.size[0] + 30, out.size[1] + 10), (120, 150, 104, 255))
    pv.alpha_composite(out, (5, 5))
    pd = ImageDraw.Draw(pv)
    px = int(door_cx) + 5 - 8
    pd.rectangle([px + 22, out.size[1] + 5 - 32, px + 22 + 15, out.size[1] + 4], outline=(255, 60, 60, 255))
    pv.resize((pv.size[0] * 5, pv.size[1] * 5), Image.NEAREST).save(sys.argv[2])
