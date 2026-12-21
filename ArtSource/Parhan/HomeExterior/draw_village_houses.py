"""Rolling Kitchen - three villager houses for the Home village (top-down 3/4 pixel art).

Same rules as draw_home_exterior.py: 1 px = 0.1 world unit, light from the top-left,
1 px dark outline, transparent background, tightly cropped, walls end on the bottom row.
Usage: python draw_village_houses.py <out_dir> [preview.png]
"""
import os
import random
import sys

from PIL import Image, ImageDraw

OUT = (34, 30, 38)


def mix(a, b, t):
    return tuple(int(p + (q - p) * t) for p, q in zip(a, b))


def mul(c, f):
    return tuple(max(0, min(255, int(v * f))) for v in c)


def hsh(x, y, k=0):
    return (x * 73856093 ^ y * 19349663 ^ k * 83492791) & 0xFFFF


class Canvas:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        self.p = self.img.load()

    def set(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.p[x, y] = tuple(c[:3]) + (255,)

    def get(self, x, y):
        return self.p[x, y] if 0 <= x < self.w and 0 <= y < self.h else (0, 0, 0, 0)

    def poly(self, pts, shader):
        m = Image.new("L", (self.w, self.h), 0)
        ImageDraw.Draw(m).polygon(pts, fill=255)
        bb = m.getbbox()
        if not bb:
            return
        mp = m.load()
        for y in range(bb[1], bb[3]):
            for x in range(bb[0], bb[2]):
                if mp[x, y]:
                    self.set(x, y, shader(x, y) if callable(shader) else shader)

    def rect(self, x0, y0, x1, y1, shader):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.set(x, y, shader(x, y) if callable(shader) else shader)

    def darken(self, x, y, f):
        c = self.get(x, y)
        if c[3]:
            self.set(x, y, mul(c, f))

    def hline(self, x0, x1, y, c):
        for x in range(x0, x1 + 1):
            self.set(x, y, c)

    def vline(self, x, y0, y1, c):
        for y in range(y0, y1 + 1):
            self.set(x, y, c)

    def outline(self):
        a = [[self.p[x, y][3] for y in range(self.h)] for x in range(self.w)]
        for y in range(self.h):
            for x in range(self.w):
                if not a[x][y]:
                    continue
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx, y + dy
                    if not (0 <= nx < self.w and 0 <= ny < self.h) or not a[nx][ny]:
                        self.set(x, y, OUT)
                        break

    def outline_outside(self):
        """1 px dark outline drawn around shapes (keeps thin parts coloured)."""
        a = [[self.p[x, y][3] for y in range(self.h)] for x in range(self.w)]
        for y in range(self.h):
            for x in range(self.w):
                if a[x][y]:
                    continue
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < self.w and 0 <= ny < self.h and a[nx][ny]:
                        self.set(x, y, OUT)
                        break

    def save(self, path):
        bb = self.img.getbbox()
        out = self.img.crop(bb)
        out.save(path)
        return out, bb


# ---------------- shaders ----------------
def stucco(pal):
    def f(x, y):
        n = hsh(x, y)
        return pal[1] if n % 19 == 0 else pal[2] if n % 23 == 0 else pal[0]
    return f


def courses_h(pal, y0, course=5, tile=7, rounded=True, vary=0.0, seed=0):
    """Tile courses parallel to a horizontal eave (front/back roof planes)."""
    base, hi, dk = pal
    mid = mix(base, dk, 0.45)

    def f(x, y):
        c, u = (y - y0) // course, (y - y0) % course
        t = (x + c * (tile // 2)) % tile
        col = base
        if vary:
            k = hsh((x + c * (tile // 2)) // tile, c, seed) % 5
            col = mix(base, hi if k == 0 else dk, vary * (k in (0, 1)))
        if u == course - 1:
            return dk
        if t == 0:
            return mid
        if rounded and u == 0 and t <= tile // 2:
            return hi
        return col
    return f


def courses_v(pal, x0, course=5, tile=7, flip=False):
    """Tile courses running vertically (side planes of hip roofs / front-gable planes)."""
    base, hi, dk = pal
    mid = mix(base, dk, 0.45)

    def f(x, y):
        d = (x0 - x) if flip else (x - x0)
        c, u = d // course, d % course
        if u == course - 1:
            return dk
        if (y + c * 3) % tile == 0:
            return mid
        if u == 0:
            return hi
        return base
    return f


def planks_h(pal, y0, h=4, seed=1):
    base, hi, dk = pal

    def f(x, y):
        r, u = (y - y0) // h, (y - y0) % h
        if u == h - 1:
            return dk
        if (x + hsh(r, 0, seed) % 17) % 19 == 0:
            return dk
        if u == 0:
            return hi
        return mix(base, dk, 0.25) if hsh(x // 3, r, seed) % 9 == 0 else base
    return f


def planks_v(pal, x0, w=4, seed=2):
    base, hi, dk = pal

    def f(x, y):
        c, u = (x - x0) // w, (x - x0) % w
        if u == w - 1:
            return dk
        if u == 0:
            return hi
        return mix(base, dk, 0.2) if hsh(c, y // 3, seed) % 7 == 0 else base
    return f


def stones(pal, mortar, seed=3):
    rng = random.Random(seed)
    cache = {}

    def f(x, y):
        r = y // 4
        off = cache.setdefault(r, rng.randint(0, 5))
        cx = (x + off) // 6
        u, v = (x + off) % 6, y % 4
        if u == 5 or v == 3:
            return mortar
        col = pal[hsh(cx, r, seed) % len(pal)]
        if u == 0 or v == 0:
            return mix(col, (255, 255, 255), 0.15)
        return col
    return f


# ---------------- shared details ----------------
TRIM, TRIM_SH = (244, 241, 233), (208, 204, 196)
GLASS_TOP, GLASS_BOT, GLASS_HI, GLASS_HI2 = (74, 96, 118), (42, 56, 74), (156, 186, 210), (118, 148, 176)


def glass(x, y, y0, y1):
    t = (y - y0) / max(1, y1 - y0)
    c = mix(GLASS_TOP, GLASS_BOT, t)
    k = (x - y) % 13
    if t < 0.6 and k in (0, 1):
        c = GLASS_HI if k == 0 else GLASS_HI2
    if y == y0:
        c = mul(c, 0.7)
    return c


def window(cv, x0, y0, x1, y1, frame=TRIM, frame_sh=TRIM_SH, cols=1, rows=1, fw=2, sill=True, sill_col=None):
    cv.rect(x0, y0, x1, y1, OUT)
    cv.rect(x0 + 1, y0 + 1, x1 - 1, y1 - 1, frame)
    gx0, gy0, gx1, gy1 = x0 + 1 + fw, y0 + 1 + fw, x1 - 1 - fw, y1 - 1 - fw
    cv.rect(gx0, gy0, gx1, gy1, lambda x, y: glass(x, y, gy0, gy1))
    cv.vline(x1 - 1, y0 + 1, y1 - 1, frame_sh)
    cv.hline(x0 + 1, x1 - 1, y1 - 1, frame_sh)
    for i in range(1, cols):
        mx = gx0 + round((gx1 - gx0 + 1) * i / cols) - 1
        cv.vline(mx, gy0, gy1, frame)
    for i in range(1, rows):
        my = gy0 + round((gy1 - gy0 + 1) * i / rows) - 1
        cv.hline(gx0, gx1, my, frame)
    if sill:
        s = sill_col or TRIM
        cv.hline(x0 - 1, x1 + 1, y1 + 1, s)
        cv.hline(x0 - 1, x1 + 1, y1 + 2, OUT)
        for x in range(x0, x1 + 1):
            cv.darken(x, y1 + 3, 0.82)


def shade_below(cv, x0, x1, y, rows=(0.78, 0.88)):
    for i, f in enumerate(rows):
        for x in range(x0, x1 + 1):
            cv.darken(x, y + i, f)


def eave(cv, x0, x1, y, board, board_sh, thick=3):
    """Outline line + fascia board under a roof edge, plus its shadow on the wall."""
    cv.hline(x0, x1, y, OUT)
    for i in range(1, thick + 1):
        cv.hline(x0, x1, y + i, board_sh if i == thick else board)
    cv.hline(x0, x1, y + thick + 1, OUT)


def lamp(cv, x, y):
    cv.rect(x, y, x + 3, y + 5, OUT)
    cv.rect(x + 1, y + 1, x + 2, y + 4, (255, 220, 140))
    cv.set(x + 1, y + 1, (255, 244, 200))


def pot_plant(cv, x, y, pot=(176, 92, 58), leaf=(84, 150, 74)):
    """6 px wide potted plant; (x, y) is the bottom-left of the pot."""
    cv.rect(x, y - 4, x + 5, y, OUT)
    cv.rect(x + 1, y - 3, x + 4, y - 1, pot)
    cv.hline(x + 1, x + 4, y - 3, mix(pot, (255, 255, 255), 0.25))
    for dx, dy in ((0, -5), (1, -6), (2, -8), (3, -7), (4, -6), (5, -5), (2, -6), (3, -5), (1, -5), (4, -5), (2, -7)):
        cv.set(x + dx, y + dy, leaf if (dx + dy) % 3 else mix(leaf, (255, 255, 255), 0.3))
    for dx, dy in ((0, -6), (1, -7), (2, -9), (3, -8), (4, -7), (5, -6)):
        cv.set(x + dx, y + dy, OUT)


# =====================================================================
# House 1 - terracotta kampung house (side-gable, peach stucco, green shutters)
# =====================================================================
def house_terracotta():
    W, H = 124, 110
    cv = Canvas(W, H)
    G = 104
    RX0, RX1, TOP, RIDGE, EAVE = 2, 121, 4, 20, 58
    WX0, WX1 = 8, 115
    BACK = ((206, 108, 66), (232, 144, 96), (142, 64, 40))
    FRONT = ((182, 86, 52), (212, 120, 78), (120, 50, 32))
    WALL = ((238, 210, 168), (222, 192, 150), (246, 224, 190))
    WOOD = ((124, 78, 48), (150, 100, 64), (88, 52, 32))
    SHUT = ((72, 122, 90), (98, 150, 112), (48, 84, 62))

    # walls
    cv.rect(WX0, EAVE, WX1, G, stucco(WALL))
    # roof: back plane, ridge cap, front plane (side gable -> courses parallel to the eave)
    cv.poly([(RX0 + 4, TOP), (RX1 - 4, TOP), (RX1, RIDGE), (RX0, RIDGE)], courses_h(BACK, TOP, 4, 8))
    cv.poly([(RX0, RIDGE + 3), (RX1, RIDGE + 3), (RX1, EAVE), (RX0, EAVE)], courses_h(FRONT, RIDGE + 3, 6, 8))
    for x in range(RX0, RX1 + 1):  # ridge cap (bubungan) with tile joints
        cv.set(x, RIDGE, OUT)
        cv.set(x, RIDGE + 1, (226, 132, 86) if x % 8 else OUT)
        cv.set(x, RIDGE + 2, (160, 72, 44) if x % 8 else OUT)
    # wooden barge boards on the gable ends
    for y in range(TOP, EAVE + 1):
        t = (y - TOP) / (RIDGE - TOP) if y < RIDGE else 1
        xl = round(RX0 + 4 * (1 - t)) if y < RIDGE else RX0
        xr = round(RX1 - 4 * (1 - t)) if y < RIDGE else RX1
        cv.set(xl, y, WOOD[2]); cv.set(xl + 1, y, WOOD[1])
        cv.set(xr, y, WOOD[2]); cv.set(xr - 1, y, WOOD[0])
    eave(cv, RX0, RX1, EAVE, WOOD[0], WOOD[2], 3)
    shade_below(cv, WX0, WX1, EAVE + 5, (0.74, 0.84, 0.92))

    # door: double wooden door with panels + "roster" ventilation blocks above
    DX0, DX1, DY0 = 51, 72, 72
    cv.rect(DX0 - 1, 64, DX1 + 1, 70, OUT)
    for x in range(DX0, DX1 + 1):
        for y in range(65, 70):
            cv.set(x, y, (204, 186, 160) if (x % 4 in (1, 2) and y in (66, 67)) is False else (70, 58, 52))
    cv.rect(DX0 - 1, DY0, DX1 + 1, G, OUT)
    cv.rect(DX0, DY0 + 1, DX1, G, WOOD[2])
    mid = (DX0 + DX1) // 2
    for leaf in ((DX0 + 1, mid - 1), (mid + 1, DX1 - 1)):
        cv.rect(leaf[0], DY0 + 2, leaf[1], G - 1, planks_v(WOOD, leaf[0], 3))
        for (py0, py1) in ((DY0 + 5, DY0 + 14), (DY0 + 18, G - 4)):  # recessed panels
            cv.rect(leaf[0] + 2, py0, leaf[1] - 2, py1, WOOD[0])
            cv.hline(leaf[0] + 2, leaf[1] - 2, py0, WOOD[2])
            cv.vline(leaf[0] + 2, py0, py1, WOOD[2])
            cv.hline(leaf[0] + 2, leaf[1] - 2, py1, WOOD[1])
    cv.vline(mid, DY0 + 1, G, OUT)
    cv.set(mid - 2, DY0 + 17, (222, 190, 92)); cv.set(mid + 2, DY0 + 17, (222, 190, 92))

    # windows with wooden frames and open green louvred shutters
    for wx0 in (17, 84):
        wx1, wy0, wy1 = wx0 + 22, 72, 92
        window(cv, wx0, wy0, wx1, wy1, frame=WOOD[1], frame_sh=WOOD[2], cols=2, rows=2, sill_col=WOOD[1])
        for sx0 in (wx0 - 7, wx1 + 1):
            cv.rect(sx0, wy0, sx0 + 6, wy1, OUT)
            for y in range(wy0 + 1, wy1):
                for x in range(sx0 + 1, sx0 + 6):
                    cv.set(x, y, SHUT[2] if (y - wy0) % 3 == 0 else (SHUT[1] if x == sx0 + 1 else SHUT[0]))

    # tiled terrace floor + step
    cv.rect(WX0, G - 4, WX1, G, lambda x, y: (196, 188, 176) if (x % 8 and y != G - 4) else (166, 158, 148))
    cv.hline(WX0, WX1, G - 5, OUT)
    cv.rect(DX0 - 4, G - 1, DX1 + 4, G, (214, 206, 194))
    pot_plant(cv, 44, G - 5)
    pot_plant(cv, 75, G - 5, leaf=(196, 70, 84))
    lamp(cv, 77, 74)
    cv.outline()
    return cv, (DX0 + DX1) / 2


# =====================================================================
# House 2 - slate-blue hip roof (limasan), two-storey modern + wood-clad wing
# =====================================================================
def hip_roof(cv, x0, x1, top, ridge, eave_y, inset, pals):
    """pals: (left, back, front, right) palettes. Ridge runs from x0+inset to x1-inset."""
    left, back, front, right = pals
    rl, rr = x0 + inset, x1 - inset
    cv.poly([(x0, top), (x1, top), (rr, ridge), (rl, ridge)], courses_h(back, top, 4, 7))
    cv.poly([(rl, ridge), (rr, ridge), (x1, eave_y), (x0, eave_y)], courses_h(front, ridge, 5, 7))
    cv.poly([(x0, top), (rl, ridge), (x0, eave_y)], courses_v(left, rl, 5, 7, flip=True))
    cv.poly([(x1, top), (rr, ridge), (x1, eave_y)], courses_v(right, rr, 5, 7))
    # hip and ridge caps
    cap_hi, cap_dk = mix(back[1], (255, 255, 255), 0.25), mix(front[2], OUT, 0.4)
    for (ax, ay, bx, by) in ((x0, top, rl, ridge), (x1, top, rr, ridge), (rl, ridge, x0, eave_y), (rr, ridge, x1, eave_y)):
        n = max(abs(bx - ax), abs(by - ay))
        for i in range(n + 1):
            x, y = round(ax + (bx - ax) * i / n), round(ay + (by - ay) * i / n)
            cv.set(x, y, cap_dk)
            cv.set(x + (1 if bx > ax else -1), y, cap_hi if ax <= bx else front[0])
    cv.hline(rl, rr, ridge, cap_hi)
    cv.hline(rl, rr, ridge + 1, cap_dk)


def house_slate():
    W, H = 128, 134
    cv = Canvas(W, H)
    G = 129
    WALL = ((228, 228, 223), (212, 212, 207), (240, 240, 236))
    CLAD = ((150, 100, 64), (176, 124, 82), (112, 72, 44))
    SL = lambda f: tuple(mul(c, f) for c in ((80, 102, 132), (106, 130, 162), (52, 66, 90)))
    pals = (SL(1.18), SL(1.08), SL(1.0), SL(0.8))

    # wing B (right, one storey, behind)
    BX0, BX1, BEAVE = 80, 120, 80
    cv.rect(BX0, BEAVE, BX1, G, planks_v(CLAD, BX0, 4))
    hip_roof(cv, 74, 126, 38, 52, BEAVE, 14, pals)
    eave(cv, 74, 126, BEAVE, TRIM, TRIM_SH, 2)
    shade_below(cv, BX0, BX1, BEAVE + 4)
    window(cv, 88, 96, 114, 118, frame=(52, 56, 64), frame_sh=(36, 38, 44), cols=3, fw=1, sill_col=(90, 94, 102))
    cv.rect(88, 121, 114, 125, OUT)  # planter box
    cv.rect(89, 122, 113, 124, (110, 74, 48))
    for x in range(89, 114):
        if x % 3:
            cv.set(x, 120, (88, 156, 80) if x % 4 else (232, 196, 80))
            cv.set(x, 121, (64, 128, 64))

    # main block A (left, two storeys)
    AX0, AX1, AEAVE = 6, 82, 64
    cv.rect(AX0, AEAVE, AX1, G, stucco(WALL))
    hip_roof(cv, 0, 88, 10, 30, AEAVE, 26, pals)
    eave(cv, 0, 88, AEAVE, TRIM, TRIM_SH, 2)
    shade_below(cv, AX0, AX1, AEAVE + 4)
    for y in range(BEAVE + 4, G + 1):  # main block shadow on the wing
        for k, f in ((1, 0.72), (2, 0.8), (3, 0.88)):
            cv.darken(AX1 + k, y, f)
    cv.vline(AX1, AEAVE + 4, G, OUT)

    # floor ledge between storeys
    cv.rect(AX0, 93, AX1, 95, TRIM)
    cv.hline(AX0, AX1, 95, TRIM_SH)
    cv.hline(AX0, AX1, 96, OUT)
    shade_below(cv, AX0, AX1, 97)
    # upper floor: two black-framed modern windows
    window(cv, 13, 70, 37, 88, frame=(52, 56, 64), frame_sh=(36, 38, 44), cols=2, fw=1, sill=False)
    window(cv, 47, 70, 75, 88, frame=(52, 56, 64), frame_sh=(36, 38, 44), cols=3, fw=1, sill=False)
    # ground floor: wide window, teal door, vertical wood slat accent
    window(cv, 11, 102, 39, 123, frame=(52, 56, 64), frame_sh=(36, 38, 44), cols=3, fw=1, sill_col=(90, 94, 102))
    DX0, DX1, DY0 = 50, 67, 99
    cv.rect(DX0, DY0, DX1, G, OUT)
    cv.rect(DX0 + 1, DY0 + 1, DX1 - 1, G, (66, 118, 128))
    cv.vline(DX0 + 1, DY0 + 1, G, (92, 146, 156))
    cv.vline(DX1 - 1, DY0 + 1, G, (46, 88, 98))
    for y in range(DY0 + 4, G - 3):
        cv.set(DX0 + 4, y, OUT); cv.set(DX0 + 6, y, OUT)
        cv.set(DX0 + 5, y, glass(DX0 + 5, y, DY0 + 4, G - 4))
    cv.rect(DX1 - 4, 113, DX1 - 3, 117, (210, 210, 214))
    cv.rect(70, 97, 81, G, planks_v(CLAD, 70, 3, seed=5))
    cv.vline(69, 97, G, OUT)
    lamp(cv, 43, 103)
    # plinth + step
    for x in range(AX0, BX1 + 1):
        for y in (G - 2, G - 1, G):
            if not (DX0 <= x <= DX1):
                cv.set(x, y, (96, 100, 108) if y == G - 2 else (120, 124, 132))
    cv.rect(DX0 - 3, G - 1, DX1 + 3, G, (202, 202, 200))
    cv.hline(DX0 - 3, DX1 + 3, G - 2, OUT)
    pot_plant(cv, 72, G - 3, pot=(70, 74, 82))
    cv.outline()
    return cv, (DX0 + DX1) / 2


# =====================================================================
# House 3 - brown wood cottage (front gable + stone lean-to)
# =====================================================================
def house_cottage():
    W, H = 116, 128
    cv = Canvas(W, H)
    G = 123
    SHING = ((110, 72, 48), (140, 96, 64), (70, 44, 30))
    SHING_R = tuple(mul(c, 0.8) for c in SHING)
    PLANK = ((170, 116, 74), (194, 140, 94), (132, 86, 54))
    CREAM = ((232, 216, 186), (216, 198, 166), (242, 230, 204))
    STONE = [(150, 146, 140), (128, 124, 120), (168, 162, 154), (138, 128, 118)]
    TEAL = ((70, 118, 104), (96, 148, 130), (46, 84, 74))

    # lean-to (left, single slope toward the front, stone walls)
    LX0, LX1, LTOP, LEAVE = 4, 42, 50, 82
    cv.rect(LX0, LEAVE, LX1, G, stones(STONE, (92, 86, 82)))
    cv.rect(0, LTOP, LX1 + 2, LEAVE, courses_h(SHING, LTOP, 4, 6, vary=0.5, seed=9))
    cv.hline(0, LX1 + 2, LTOP, OUT)
    eave(cv, 0, LX1 + 2, LEAVE, PLANK[2], mul(PLANK[2], 0.8), 2)
    shade_below(cv, LX0, LX1, LEAVE + 4)
    window(cv, 13, 92, 31, 108, frame=PLANK[1], frame_sh=PLANK[2], cols=2, rows=2, sill_col=PLANK[1])
    # firewood stack against the stone wall
    for i, (lx, ly) in enumerate(((6, 117), (12, 117), (18, 117), (9, 112), (15, 112))):
        cv.rect(lx, ly, lx + 5, ly + 4, OUT)
        cv.rect(lx + 1, ly + 1, lx + 4, ly + 3, (150, 100, 62))
        cv.set(lx + 2, ly + 2, (214, 172, 120)); cv.set(lx + 3, ly + 2, (184, 138, 90))

    # main front gable
    RX, AY, S = 74, 30, 1.25
    WX0, WX1 = 44, 104
    X0, X1 = WX0 - 6, WX1 + 6
    EY = round(AY + S * (RX - X0))
    GB = round(AY + 4 + S * (RX - WX0))
    cv.rect(WX0, GB, WX1, G, planks_h(PLANK, GB, 4))
    cv.poly([(RX, AY + 4), (WX0, GB), (WX1, GB)], stucco(CREAM))
    # half-timber cross braces in the gable
    for (ax, ay, bx, by) in ((RX, AY + 8, RX - 18, GB - 1), (RX, AY + 8, RX + 18, GB - 1)):
        n = max(abs(bx - ax), abs(by - ay))
        for i in range(n + 1):
            cv.set(round(ax + (bx - ax) * i / n), round(ay + (by - ay) * i / n), PLANK[2])
    # round attic window
    cx, cy, r = RX, GB - 14, 5
    for y in range(cy - r - 1, cy + r + 2):
        for x in range(cx - r - 1, cx + r + 2):
            d = (x - cx) ** 2 + (y - cy) ** 2
            if d <= (r - 1.2) ** 2:
                cv.set(x, y, glass(x, y, cy - r, cy + r) if (x != cx and y != cy) else PLANK[1])
            elif d <= (r + 0.6) ** 2:
                cv.set(x, y, PLANK[1] if d <= r * r else OUT)
    # bargeboards + roof planes
    cv.poly([(RX, AY - 1), (X0, EY), (X0, EY + 3), (RX, AY + 4), (X1, EY + 3), (X1, EY)], PLANK[2])
    for x in range(X0, X1 + 1):  # lighter top edge of the bargeboard
        yl = AY + S * abs(RX - x)
        cv.set(x, round(yl) + 1, PLANK[1])
    cv.poly([(X0, 20), (RX, 18), (RX, AY), (X0, EY)], courses_v(SHING, RX, 5, 6, flip=True))
    cv.poly([(RX, 18), (X1, 20), (X1, EY), (RX, AY)], courses_v(SHING_R, RX, 5, 6))
    for y in range(18, AY + 1):  # ridge
        cv.set(RX - 1, y, mix(SHING[1], (255, 255, 255), 0.2)); cv.set(RX, y, SHING[0]); cv.set(RX + 1, y, SHING[2])
    for x in range(X0, X1 + 1):  # roof edge line above the bargeboard
        y = round(AY - 1 + S * abs(RX - x))
        cv.set(x, y - 1, OUT)
    for y in range(GB, GB + 3):
        for x in range(WX0, WX1 + 1):
            cv.darken(x, y, 0.8 if y < GB + 2 else 0.9)
    cv.vline(WX0, GB, G, OUT)

    # door with small window, teal paint
    DX0, DX1, DY0 = 65, 83, 88
    cv.rect(DX0, DY0, DX1, G, OUT)
    cv.rect(DX0 + 1, DY0 + 1, DX1 - 1, G, PLANK[2])
    cv.rect(DX0 + 3, DY0 + 3, DX1 - 3, G, TEAL[0])
    cv.vline(DX0 + 3, DY0 + 3, G, TEAL[1])
    cv.vline(DX1 - 3, DY0 + 3, G, TEAL[2])
    window(cv, DX0 + 6, DY0 + 6, DX1 - 6, DY0 + 14, frame=TEAL[1], frame_sh=TEAL[2], fw=1, sill=False)
    cv.rect(DX0 + 6, DY0 + 18, DX1 - 6, G - 4, TEAL[2])
    cv.rect(DX0 + 7, DY0 + 19, DX1 - 7, G - 5, TEAL[0])
    cv.set(DX1 - 5, 106, (222, 190, 92))
    lamp(cv, 86, 92)
    # windows with flower boxes
    for wx0 in (49, 90):
        window(cv, wx0, 92, wx0 + 12, 108, frame=TRIM, frame_sh=TRIM_SH, cols=1, rows=2, sill=False)
        cv.rect(wx0 - 1, 109, wx0 + 13, 112, OUT)
        cv.rect(wx0, 110, wx0 + 12, 111, PLANK[2])
        for x in range(wx0, wx0 + 13):
            cv.set(x, 108, (204, 62, 72) if x % 3 == 0 else (84, 150, 74))
            if x % 3 == 1:
                cv.set(x, 107, (236, 196, 84) if x % 2 else (84, 150, 74))
    # stone plinth + wooden steps
    cv.rect(WX0, G - 4, WX1, G, stones(STONE, (92, 86, 82), seed=4))
    cv.hline(WX0, WX1, G - 5, OUT)
    for i, y in enumerate((G - 3, G - 1)):
        cv.rect(DX0 - 2 - i * 2, y, DX1 + 2 + i * 2, y + 1, PLANK[1] if i == 0 else PLANK[0])
        cv.hline(DX0 - 2 - i * 2, DX1 + 2 + i * 2, y - 1, OUT)
    cv.outline()
    return cv, (DX0 + DX1) / 2


if __name__ == "__main__":
    out_dir = sys.argv[1]
    results = []
    for name, fn in (("Villager-House-Terracotta", house_terracotta), ("Villager-House-Slate", house_slate), ("Villager-House-Cottage", house_cottage)):
        cv, door_x = fn()
        img, bb = cv.save(os.path.join(out_dir, name + ".png"))
        results.append((name, img))
        print(f"{name}: size {img.size} door_x {door_x - bb[0]:.1f} pivot_x {(door_x - bb[0]) / img.size[0]:.4f}")
    if len(sys.argv) > 2:
        pw = sum(i.size[0] for _, i in results) + 10 * (len(results) + 1)
        ph = max(i.size[1] for _, i in results) + 20
        pv = Image.new("RGBA", (pw, ph), (120, 150, 104, 255))
        x = 10
        for _, i in results:
            pv.alpha_composite(i, (x, ph - 10 - i.size[1]))
            x += i.size[0] + 10
        pv.resize((pw * 4, ph * 4), Image.NEAREST).save(sys.argv[2])
