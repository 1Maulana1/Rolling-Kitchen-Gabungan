"""House interior (Rumah) v4: elevated top-down RPG view (three-quarter), layout from bg-rumah-v2.
Back walls show their face, furniture shows its top and its front. 960x540, hard pixels, 1 px outlines.
Run:  python ArtSource/Rumah/draw_rumah_v4.py [output folder]"""
import os, random, sys
from PIL import Image, ImageChops, ImageDraw, ImageEnhance

W, H = 960, 540
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.dirname(os.path.abspath(__file__))
rnd = random.Random(7)
INK = (42, 30, 34)
base = Image.new('RGBA', (W, H), (30, 26, 32, 255))

# ------------------------------------------------------------------ helpers

def c4(c):
    return tuple(c[:3]) + (255,)


def k(c, f):
    return tuple(max(0, min(255, int(round(v * f)))) for v in c[:3])


def layer():
    l = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    return l, ImageDraw.Draw(l)


def stamp(l, outline=True, shadow=(2, 3)):
    a = l.getchannel('A')
    grown = a
    if outline:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            grown = ImageChops.lighter(grown, ImageChops.offset(a, dx, dy))
    if shadow:
        s = ImageChops.subtract(ImageChops.offset(grown, *shadow), grown)
        base.paste(ImageEnhance.Brightness(base).enhance(0.78), (0, 0), s)
    if outline:
        base.paste(Image.new('RGBA', (W, H), c4(INK)), (0, 0), ImageChops.subtract(grown, a))
    base.alpha_composite(l)


def rect(d, box, c):
    d.rectangle(box, fill=c4(c))


def bevel(d, x0, y0, x1, y1, c):
    rect(d, (x0, y0, x1, y1), c)
    if x1 - x0 > 3 and y1 - y0 > 2:
        d.line((x0, y0, x1, y0), fill=c4(k(c, 1.15)))
        d.line((x0, y1, x1, y1), fill=c4(k(c, 0.85)))


def block(d, x0, y0, x1, ym, y1, top, front=None, seam=True):
    """Furniture box: top face y0..ym, front face ym..y1."""
    front = front or k(top, 0.78)
    rect(d, (x0, y0, x1, ym), top)
    d.line((x0, y0, x1, y0), fill=c4(k(top, 1.15)))
    rect(d, (x0, ym, x1, y1), front)
    if seam:
        d.line((x0, ym, x1, ym), fill=c4(k(front, 0.8)))
    d.line((x0, y1, x1, y1), fill=c4(k(front, 0.82)))


def oval(d, cx, cy, rx, ry, c, line=None):
    d.ellipse((cx - rx, cy - ry, cx + rx, cy + ry), fill=c4(c), outline=c4(line) if line else None)


def shadow_ellipse(cx, cy, rx, ry, f=0.78):
    m = Image.new('L', (W, H), 0)
    ImageDraw.Draw(m).ellipse((cx - rx, cy - ry, cx + rx, cy + ry), fill=255)
    base.paste(ImageEnhance.Brightness(base).enhance(f), (0, 0), m)


# ------------------------------------------------------------------ surfaces

def checker(x0, y0, x1, y1, s, a, b):
    d = ImageDraw.Draw(base)
    for y in range(y0, y1, s):
        for x in range(x0, x1, s):
            rect(d, (x, y, min(x + s, x1) - 1, min(y + s, y1) - 1), a if ((x - x0) // s + (y - y0) // s) % 2 == 0 else b)


def tiles(x0, y0, x1, y1, sx, sy, fill, grout):
    d = ImageDraw.Draw(base)
    rect(d, (x0, y0, x1 - 1, y1 - 1), fill)
    for x in range(x0, x1, sx):
        d.line((x, y0, x, y1 - 1), fill=c4(grout))
    for y in range(y0, y1, sy):
        d.line((x0, y, x1 - 1, y), fill=c4(grout))
    for y in range(y0, y1, sy):
        for x in range(x0, x1, sx):
            d.point((x + 2, y + 2), fill=c4(k(fill, 1.06)))


def planks(x0, y0, x1, y1, h, cols, seam):
    d = ImageDraw.Draw(base)
    for y in range(y0, y1, h):
        x = x0 - rnd.randrange(0, 90)
        yb = min(y + h, y1) - 1
        while x < x1:
            n = rnd.randrange(64, 140)
            c = rnd.choice(cols)
            xa, xb = max(x, x0), min(x + n, x1) - 1
            if xa <= xb:
                rect(d, (xa, y, xb, yb), c)
                d.line((xa, y, xb, y), fill=c4(k(c, 1.07)))
                for _ in range(n // 28):
                    gx = rnd.randrange(xa, xb + 1)
                    gy = rnd.randrange(y + 2, max(y + 3, yb - 1))
                    d.line((gx, gy, min(xb, gx + rnd.randrange(4, 14)), gy), fill=c4(k(c, 0.93)))
                if x + n < x1:
                    d.line((x + n, y, x + n, yb), fill=c4(seam))
            x += n + 1
        d.line((x0, yb, x1 - 1, yb), fill=c4(seam))


def wall_face(x0, y0, x1, y1, paint, wains=14):
    """Painted wall with a wooden wainscot along the bottom."""
    d = ImageDraw.Draw(base)
    rect(d, (x0, y0, x1, y1), paint)
    for x in range(x0, x1, 22):  # soft vertical boards
        d.line((x, y0, x, y1 - wains), fill=c4(k(paint, 0.94)))
    for _ in range((x1 - x0) // 40):
        x, y = rnd.randrange(x0 + 4, x1 - 10), rnd.randrange(y0 + 4, y1 - wains - 6)
        rect(d, (x, y, x + rnd.randrange(4, 10), y + 2), k(paint, 1.06))
    wc = (150, 96, 62)
    rect(d, (x0, y1 - wains, x1, y1), wc)
    d.line((x0, y1 - wains, x1, y1 - wains), fill=c4((182, 124, 82)))
    for x in range(x0 + 10, x1 - 24, 30):
        d.rectangle((x, y1 - wains + 3, x + 22, y1 - 3), outline=c4((128, 80, 52)))
    d.line((x0, y1, x1, y1), fill=c4((104, 64, 42)))


# ================================================================== build
FRAME, FRAME_HI, FRAME_LO = (176, 118, 76), (206, 148, 98), (128, 80, 52)

# Floors (they continue under door gaps)
checker(20, 64, 398, 207, 16, (242, 230, 204), (218, 186, 150))
tiles(408, 64, 586, 207, 12, 12, (204, 222, 232), (166, 190, 206))
planks(596, 64, 940, 207, 12, [(150, 96, 62), (142, 90, 58), (158, 102, 66)], (110, 68, 44))
planks(20, 250, 940, 520, 14, [(206, 148, 86), (198, 140, 80), (212, 156, 94)], (164, 110, 62))
for gx0, gx1, room in [(178, 226, 'k'), (466, 514, 'b'), (722, 770, 'r')]:
    pass  # floor under gaps is drawn by the rooms' floors (y up to 207) and the hall (from 250)

# Back wall faces of the upper rooms
d = ImageDraw.Draw(base)
tiles(20, 20, 398, 64, 12, 8, (238, 234, 224), (204, 198, 188))           # kitchen backsplash
rect(d, (20, 56, 398, 63), (150, 96, 62)); d.line((20, 56, 398, 56), fill=c4((182, 124, 82)))
tiles(408, 20, 586, 64, 10, 10, (186, 220, 226), (150, 190, 200))         # bathroom tiles
wall_face(596, 20, 940, 63, (112, 152, 188))                              # bedroom wall
# Hall back wall = front face of the room partition
wall_face(20, 207, 940, 249, (112, 152, 188), wains=16)

# Door openings through the partition (room floor visible, dark jambs)
for gx0, gx1, floor in [(178, 226, (230, 206, 176)), (466, 514, (196, 214, 226)), (722, 770, (150, 96, 62))]:
    rect(d, (gx0, 197, gx1, 249), k(floor, 0.9))
    for y in range(199, 249, 8):
        d.line((gx0, y, gx1, y), fill=c4(k(floor, 0.82)))
    rect(d, (gx0, 244, gx1, 249), (176, 124, 76))  # threshold
    l, ld = layer()
    rect(ld, (gx0 - 4, 197, gx0 - 1, 249), (126, 82, 54)); rect(ld, (gx1 + 1, 197, gx1 + 4, 249), (126, 82, 54))
    stamp(l, shadow=None)

# Wall caps (the thick wooden frame seen from above)
l, ld = layer()
caps = [(8, 8, 951, 19), (8, 8, 19, 531), (940, 8, 951, 531), (8, 520, 951, 531),
        (398, 8, 407, 206), (586, 8, 595, 206)]
for x0, x1 in [(20, 173), (231, 461), (519, 717), (775, 939)]:
    caps.append((x0, 197, x1, 206))
for r in caps:
    rect(ld, r, FRAME)
rect(ld, (880, 520, 931, 531), (0, 0, 0, 0))  # main entrance gap
la = l.getchannel('A')
for x0, y0, x1, y1 in caps:
    ld.line((x0 + 1, y0 + 1, x1 - 1, y0 + 1), fill=c4(FRAME_HI))
    ld.line((x0 + 1, y1, x1 - 1, y1), fill=c4(FRAME_LO))
rect(ld, (880, 519, 931, 531), (0, 0, 0, 0))
stamp(l, shadow=None)

# Main entrance: step and path outside, mat inside, open door
rect(d, (880, 520, 931, 539), (150, 148, 142))
d.line((880, 527, 931, 527), fill=c4((126, 124, 118))); d.line((880, 534, 931, 534), fill=c4((126, 124, 118)))
l, ld = layer()
block(ld, 884, 496, 926, 512, 516, (138, 96, 64), (112, 76, 52))
for x in range(888, 924, 5):
    ld.line((x, 498, x, 510), fill=c4((118, 80, 54)))
stamp(l, shadow=(1, 1))
l, ld = layer()
block(ld, 932, 470, 937, 474, 519, (196, 140, 88), (168, 114, 70))
rect(ld, (933, 492, 935, 494), (236, 200, 90))
stamp(l, shadow=(1, 1))

# ------------------------------------------------------------------ kitchen
# window, shelf, hanging pans on the backsplash
l, ld = layer()
rect(ld, (120, 24, 180, 48), (150, 104, 70)); rect(ld, (124, 28, 176, 44), (176, 220, 240))
ld.line((150, 28, 150, 44), fill=c4((150, 104, 70))); ld.line((126, 30, 134, 30), fill=c4((240, 250, 255)))
stamp(l, shadow=None)
l, ld = layer()
rect(ld, (196, 34, 262, 37), (150, 96, 62))
for i, c in enumerate([(206, 72, 56), (232, 176, 60), (94, 150, 80), (226, 120, 60)]):
    x = 200 + i * 15
    rect(ld, (x, 24, x + 9, 33), c); rect(ld, (x, 22, x + 9, 24), (150, 96, 62))
stamp(l, shadow=(1, 1))
l, ld = layer()
rect(ld, (282, 24, 344, 25), (120, 124, 136))
for x, r in [(292, 6), (312, 8), (334, 5)]:
    ld.line((x, 25, x, 30), fill=c4((120, 124, 136)))
    oval(ld, x, 30 + r, r, r - 1, (176, 182, 194)); oval(ld, x, 30 + r, r - 3, r - 4, (140, 146, 160))
stamp(l, shadow=(1, 1))
# fridge (tall, front face)
l, ld = layer()
block(ld, 24, 14, 64, 20, 104, (222, 228, 234), (204, 212, 222))
ld.line((24, 56, 64, 56), fill=c4((166, 176, 188)))
rect(ld, (58, 26, 60, 50), (150, 160, 172)); rect(ld, (58, 62, 60, 92), (150, 160, 172))
oval(ld, 34, 34, 3, 3, (206, 72, 56)); oval(ld, 44, 40, 3, 3, (232, 176, 60))
stamp(l)
# counter run: top + cabinet fronts
l, ld = layer()
block(ld, 66, 56, 397, 78, 104, (228, 212, 182), (176, 118, 76))
for x in range(66, 397, 37):
    ld.line((x, 80, x, 102), fill=c4((140, 92, 58)))
    rect(ld, (x + 16, 88, x + 21, 89), (226, 190, 120))
stamp(l)
l, ld = layer()  # stove: hob on top, oven in front
block(ld, 196, 58, 254, 78, 104, (56, 56, 66), (186, 190, 200))
for cx, cy in [(210, 64), (240, 64), (210, 73), (240, 73)]:
    ld.ellipse((cx - 7, cy - 3, cx + 7, cy + 3), outline=c4((120, 120, 134)))
rect(ld, (202, 84, 248, 100), (60, 62, 72)); ld.line((204, 86, 220, 86), fill=c4((110, 116, 130)))
for x in range(204, 250, 9):
    oval(ld, x, 81, 1, 1, (90, 94, 104))
stamp(l, shadow=None)
l, ld = layer()  # pot
block(ld, 230, 54, 250, 58, 66, (190, 196, 206), (160, 166, 178))
oval(ld, 240, 56, 8, 2, (226, 132, 56))
stamp(l, shadow=(1, 1))
l, ld = layer()  # sink and tap
rect(ld, (272, 60, 322, 74), (196, 204, 214)); ld.rounded_rectangle((278, 62, 316, 72), 3, fill=c4((150, 162, 178)))
rect(ld, (295, 48, 299, 61), (140, 148, 160)); rect(ld, (295, 48, 306, 51), (140, 148, 160))
stamp(l, shadow=None)
l, ld = layer()  # board with vegetables, fruit bowl
rect(ld, (334, 60, 374, 74), (206, 160, 108))
oval(ld, 344, 64, 5, 4, (214, 62, 50)); oval(ld, 358, 66, 5, 4, (92, 164, 72)); rect(ld, (342, 71, 366, 72), (206, 212, 220))
oval(ld, 100, 64, 14, 6, (232, 228, 216))
for cx, c in [(94, (214, 62, 50)), (102, (240, 160, 48)), (109, (120, 176, 72))]:
    oval(ld, cx, 60, 4, 4, c)
stamp(l, shadow=(1, 1))
# island with stools
l, ld = layer()
block(ld, 112, 122, 302, 148, 170, (182, 126, 78), (140, 92, 58))
for y in range(127, 146, 6):
    ld.line((116, y, 298, y), fill=c4((166, 112, 68)))
for x in range(112, 302, 38):
    ld.line((x + 19, 152, x + 19, 168), fill=c4((120, 78, 50)))
stamp(l)
l, ld = layer()
oval(ld, 138, 134, 11, 6, (238, 238, 234)); oval(ld, 138, 134, 7, 3, (236, 190, 70))
rect(ld, (168, 126, 208, 140), (246, 242, 230)); [ld.line((172, y, 202, y), fill=c4((150, 140, 130))) for y in (130, 134)]
block(ld, 236, 122, 286, 132, 142, (160, 110, 66), (128, 84, 52))
for cx, c in [(246, (214, 62, 50)), (258, (96, 168, 76)), (270, (240, 160, 48)), (280, (214, 62, 50))]:
    oval(ld, cx, 122, 5, 4, c); ld.point((cx - 2, 120), fill=c4(k(c, 1.35)))
stamp(l, shadow=(1, 1))
for x in (142, 206, 270):
    shadow_ellipse(x + 2, 196, 12, 4)
    l, ld = layer()
    rect(ld, (x - 8, 182, x - 6, 196), (112, 72, 46)); rect(ld, (x + 6, 182, x + 8, 196), (112, 72, 46))
    oval(ld, x, 180, 12, 5, (164, 110, 66)); rect(ld, (x - 12, 180, x + 12, 184), (132, 86, 52)); oval(ld, x, 178, 12, 5, (172, 118, 72))
    ld.line((x - 6, 176, x + 2, 176), fill=c4((204, 150, 98)))
    stamp(l, shadow=None)
l, ld = layer()  # bin
block(ld, 362, 170, 384, 176, 200, (126, 136, 152), (104, 114, 130))
ld.line((366, 182, 366, 196), fill=c4((88, 96, 110))); ld.line((380, 182, 380, 196), fill=c4((88, 96, 110)))
stamp(l)

# ------------------------------------------------------------------ bathroom
l, ld = layer()  # mirror
rect(ld, (420, 24, 456, 46), (150, 104, 70)); rect(ld, (423, 27, 453, 43), (196, 226, 236)); ld.line((425, 29, 434, 29), fill=c4((240, 250, 255)))
stamp(l, shadow=None)
l, ld = layer()  # vanity
block(ld, 412, 56, 466, 70, 98, (236, 232, 224), (176, 118, 76))
ld.ellipse((424, 58, 454, 68), fill=c4((168, 194, 212)))
rect(ld, (437, 50, 441, 59), (150, 158, 170))
ld.line((439, 74, 439, 96), fill=c4((140, 92, 58))); rect(ld, (432, 84, 434, 86), (226, 190, 120)); rect(ld, (444, 84, 446, 86), (226, 190, 120))
oval(ld, 460, 60, 3, 2, (240, 150, 170))
stamp(l)
l, ld = layer()  # bathtub against the back wall
ld.rounded_rectangle((480, 52, 584, 112), 8, fill=c4((240, 244, 248)))
ld.rounded_rectangle((488, 58, 576, 104), 6, fill=c4((92, 156, 202)))
ld.line((492, 62, 530, 62), fill=c4((150, 196, 228)))
for cx, cy in [(556, 92), (562, 86), (548, 88)]:
    oval(ld, cx, cy, 3, 3, (236, 246, 252))
rect(ld, (482, 110, 582, 128), (224, 230, 236)); ld.line((482, 110, 582, 110), fill=c4((200, 208, 216)))
rect(ld, (527, 44, 537, 54), (150, 158, 170))
stamp(l)
l, ld = layer()  # toilet facing the camera
block(ld, 416, 130, 446, 134, 148, (238, 242, 246), (220, 226, 232))
oval(ld, 431, 158, 15, 11, (238, 242, 246)); oval(ld, 431, 156, 11, 7, (176, 198, 214)); oval(ld, 431, 157, 7, 4, (146, 180, 204))
rect(ld, (425, 166, 437, 176), (224, 230, 236))
rect(ld, (420, 138, 424, 140), (160, 168, 178))
stamp(l)
l, ld = layer()  # bath mat
rect(ld, (494, 152, 552, 172), (92, 164, 96))
for x in range(498, 550, 6):
    ld.line((x, 154, x, 170), fill=c4((120, 190, 118)))
stamp(l, shadow=(1, 1))
l, ld = layer()  # towel rail on the partition
rect(ld, (409, 104, 414, 132), (226, 120, 104)); rect(ld, (409, 104, 414, 106), (246, 160, 140))
stamp(l, shadow=(1, 1))


def plant(cx, bottom, size=1.0):
    """Pot with a leafy plant, seen at the same angle as the furniture."""
    r = int(14 * size)
    shadow_ellipse(cx + 2, bottom, r + 2, 4)
    l, ld = layer()
    ld.polygon([(cx - r, bottom - r - 4), (cx + r, bottom - r - 4), (cx + r - 3, bottom), (cx - r + 3, bottom)], fill=c4((186, 96, 64)))
    rect(ld, (cx - r - 1, bottom - r - 7, cx + r + 1, bottom - r - 3), (206, 116, 80))
    ld.line((cx - r + 3, bottom - r, cx - r + 5, bottom - 3), fill=c4((214, 134, 96)))
    stamp(l, shadow=None)
    l, ld = layer()
    leaves = [(-1.4, -0.4), (1.4, -0.4), (-1.1, -1.0), (1.1, -1.0), (0, -0.7), (-0.6, -1.7), (0.6, -1.7), (0, -1.4), (0, -2.2)]
    for i, (ux, uy) in enumerate(leaves):
        lx, ly = cx + ux * r * 0.9, bottom - r - 6 + uy * r * 0.8
        c = (70, 150, 72) if i % 2 else (96, 178, 84)
        ld.ellipse((lx - r * 0.55, ly - r * 0.4, lx + r * 0.55, ly + r * 0.4), fill=c4(c))
        ld.line((lx - r * 0.3, ly - 1, lx + r * 0.2, ly - r * 0.25), fill=c4((140, 206, 118)))
    stamp(l, shadow=None)


plant(566, 200, 0.8)

# ------------------------------------------------------------------ bedroom
l, ld = layer()  # window
rect(ld, (704, 24, 770, 48), (150, 104, 70)); rect(ld, (708, 28, 766, 44), (176, 220, 240))
ld.line((737, 28, 737, 44), fill=c4((150, 104, 70))); ld.line((710, 30, 718, 30), fill=c4((240, 250, 255)))
rect(ld, (700, 22, 774, 24), (206, 74, 66))
stamp(l, shadow=None)
l, ld = layer()  # round rug (flattened ellipse)
oval(ld, 724, 168, 66, 30, (64, 116, 176))
ld.ellipse((670, 146, 778, 190), outline=c4((176, 206, 232)))
ld.ellipse((690, 156, 758, 180), outline=c4((176, 206, 232)))
oval(ld, 724, 168, 16, 7, (96, 148, 204))
stamp(l, shadow=None)
l, ld = layer()  # wardrobe (tall)
block(ld, 600, 14, 684, 22, 104, (150, 98, 64), (134, 86, 56))
ld.line((642, 24, 642, 100), fill=c4((100, 64, 42)))
for x0 in (606, 648):
    ld.rectangle((x0, 26, x0 + 30, 96), outline=c4((112, 72, 46)))
rect(ld, (636, 54, 638, 62), (226, 190, 120)); rect(ld, (646, 54, 648, 62), (226, 190, 120))
stamp(l)
l, ld = layer()  # desk + chair (chair seen from behind)
block(ld, 604, 140, 664, 152, 176, (158, 106, 68), (126, 82, 54))
rect(ld, (612, 142, 632, 150), (246, 242, 230))
oval(ld, 652, 136, 6, 4, (250, 216, 112)); rect(ld, (651, 140, 653, 147), (120, 84, 56))
stamp(l)
l, ld = layer()
rect(ld, (622, 168, 646, 172), (132, 86, 54)); block(ld, 622, 172, 646, 176, 190, (164, 110, 66), (134, 88, 56))
rect(ld, (624, 190, 626, 198), (112, 72, 46)); rect(ld, (642, 190, 644, 198), (112, 72, 46))
stamp(l)
l, ld = layer()  # side table + lamp
block(ld, 778, 70, 812, 80, 100, (150, 98, 64), (126, 82, 54))
rect(ld, (782, 86, 808, 87), (104, 66, 44)); rect(ld, (793, 90, 797, 91), (226, 190, 120))
rect(ld, (790, 56, 794, 70), (120, 84, 56))
ld.polygon([(784, 56), (800, 56), (797, 44), (787, 44)], fill=c4((250, 216, 112)))
ld.line((788, 46, 790, 54), fill=c4((255, 244, 196)))
rect(ld, (802, 66, 810, 70), (70, 110, 170))
stamp(l)
l, ld = layer()  # bed: headboard against the wall, mattress, footboard
block(ld, 818, 28, 934, 32, 60, (126, 82, 54), (112, 72, 48))
ld.rectangle((826, 36, 926, 56), outline=c4((96, 60, 40)))
stamp(l)
l, ld = layer()
rect(ld, (818, 60, 934, 172), (236, 230, 214))
stamp(l)
l, ld = layer()
for x0 in (826, 880):
    ld.rounded_rectangle((x0, 62, x0 + 46, 86), 5, fill=c4((248, 244, 234)))
    ld.line((x0 + 4, 65, x0 + 32, 65), fill=c4((255, 255, 250))); ld.line((x0 + 5, 83, x0 + 42, 83), fill=c4((214, 206, 190)))
stamp(l, shadow=(1, 1))
l, ld = layer()
rect(ld, (818, 94, 934, 176), (206, 66, 58)); rect(ld, (818, 94, 934, 104), (242, 238, 224))
ld.line((818, 105, 934, 105), fill=c4((176, 50, 44)))
for y in range(116, 172, 14):
    ld.line((822, y, 930, y), fill=c4((186, 56, 50)))
for x in range(832, 926, 18):
    for y in range(110, 172, 14):
        ld.point((x, y + 6), fill=c4((240, 160, 120)))
rect(ld, (818, 172, 934, 180), (184, 56, 50))
stamp(l, shadow=(1, 1))
l, ld = layer()
block(ld, 816, 178, 936, 182, 196, (126, 82, 54), (112, 72, 48))
stamp(l)

# ------------------------------------------------------------------ hall back wall decor
l, ld = layer()  # picture frames, clock, sconces
for x0, x1, art in [(300, 340, (120, 176, 120)), (560, 590, (226, 160, 96)), (820, 870, (150, 190, 220))]:
    rect(ld, (x0, 214, x1, 232), (150, 104, 70)); rect(ld, (x0 + 3, 217, x1 - 3, 229), art)
    ld.line((x0 + 4, 226, x1 - 6, 220), fill=c4(k(art, 0.8)))
oval(ld, 404, 222, 9, 9, (150, 104, 70)); oval(ld, 404, 222, 6, 6, (246, 240, 226))
ld.line((404, 222, 404, 218), fill=c4(INK)); ld.line((404, 222, 407, 223), fill=c4(INK))
for x in (258, 700):
    rect(ld, (x - 2, 222, x + 2, 230), (120, 84, 56)); oval(ld, x, 220, 5, 4, (250, 216, 112))
stamp(l, shadow=None)

# ------------------------------------------------------------------ living / dining
l, ld = layer()  # tall bookshelf against the hall wall
block(ld, 28, 200, 150, 206, 270, (150, 98, 64), (120, 76, 50))
cols = [(206, 72, 56), (64, 116, 176), (232, 176, 60), (94, 150, 80), (150, 96, 160), (226, 226, 214), (226, 120, 60)]
for sy in (210, 232, 252):
    rect(ld, (32, sy, 146, sy + 17), (82, 52, 36))
    x = 34
    while x < 142:
        w, h = rnd.choice((4, 5, 6)), rnd.randrange(12, 17)
        c = rnd.choice(cols)
        rect(ld, (x, sy + 17 - h, x + w - 1, sy + 17), c); ld.line((x, sy + 17 - h, x, sy + 17), fill=c4(k(c, 1.25)))
        x += w + rnd.choice((0, 1))
    rect(ld, (32, sy + 18, 146, sy + 19), (150, 98, 64))
stamp(l)
l, ld = layer()  # side table with the open recipe book
block(ld, 366, 268, 414, 280, 300, (156, 106, 68), (126, 82, 54))
rect(ld, (372, 264, 389, 276), (244, 236, 212)); rect(ld, (391, 264, 408, 276), (236, 226, 200))
for y in (267, 270, 273):
    ld.line((375, y, 386, y), fill=c4((140, 120, 110))); ld.line((394, y, 405, y), fill=c4((140, 120, 110)))
rect(ld, (389, 276, 391, 284), (206, 62, 56))
stamp(l)


def chair_back(cx, top):
    """Chair behind the table: backrest stands up, seat hidden by the table."""
    l, ld = layer()
    rect(ld, (cx - 12, top, cx + 12, top + 6), (140, 92, 56)); ld.line((cx - 12, top, cx + 12, top), fill=c4((176, 120, 76)))
    for x in (cx - 10, cx - 2, cx + 6):
        rect(ld, (x, top + 6, x + 3, top + 22), (124, 80, 50))
    stamp(l)


def chair_front(cx, seat):
    """Chair in front of the table, seen from behind: backrest in front of the seat."""
    l, ld = layer()
    block(ld, cx - 12, seat, cx + 12, seat + 6, seat + 10, (166, 112, 68), (134, 88, 56))
    rect(ld, (cx - 11, seat + 10, cx - 9, seat + 20), (112, 72, 46)); rect(ld, (cx + 9, seat + 10, cx + 11, seat + 20), (112, 72, 46))
    rect(ld, (cx - 12, seat + 2, cx + 12, seat + 16), (140, 92, 56))
    ld.line((cx - 12, seat + 2, cx + 12, seat + 2), fill=c4((176, 120, 76)))
    for x in (cx - 8, cx, cx + 8):
        ld.line((x, seat + 5, x, seat + 14), fill=c4((112, 72, 46)))
    stamp(l)


def chair_side(cx, seat, facing):
    l, ld = layer()
    block(ld, cx - 10, seat, cx + 10, seat + 8, seat + 12, (166, 112, 68), (134, 88, 56))
    bx = cx - 10 if facing == 'right' else cx + 7
    rect(ld, (bx, seat - 18, bx + 3, seat + 8), (124, 80, 50))
    rect(ld, (cx - 9, seat + 12, cx - 7, seat + 22), (112, 72, 46)); rect(ld, (cx + 7, seat + 12, cx + 9, seat + 22), (112, 72, 46))
    stamp(l)


for x in (240, 300):
    chair_back(x, 314)
chair_side(184, 362, 'right')
chair_side(356, 362, 'left')
l, ld = layer()  # dining table
block(ld, 198, 332, 342, 392, 404, (248, 242, 230), (140, 92, 58))
for x in range(198, 343, 12):
    ld.line((x, 332, x, 392), fill=c4((242, 156, 126)))
for y in range(332, 393, 10):
    ld.line((198, y, 342, y), fill=c4((242, 156, 126)))
for x in range(198, 343, 6):
    ld.point((x, 394), fill=c4((248, 242, 230)))
rect(ld, (202, 404, 206, 420), (112, 72, 46)); rect(ld, (334, 404, 338, 420), (112, 72, 46))
stamp(l)
l, ld = layer()
for cx, cy in [(236, 348), (304, 376)]:
    oval(ld, cx, cy, 12, 6, (238, 238, 234), (186, 190, 194)); oval(ld, cx, cy, 8, 3, (220, 178, 150))
oval(ld, 270, 360, 7, 6, (240, 160, 48)); ld.point((268, 357), fill=c4((255, 210, 120)))
block(ld, 296, 340, 304, 342, 350, (236, 236, 232), (206, 210, 214))
stamp(l, shadow=(1, 1))
for x in (240, 300):
    chair_front(x, 406)

l, ld = layer()  # TV console + TV
block(ld, 566, 258, 706, 266, 290, (126, 82, 54), (104, 66, 44))
for x in (600, 636, 672):
    ld.line((x, 268, x, 288), fill=c4((86, 54, 36)))
    rect(ld, (x - 18, 277, x - 15, 278), (226, 190, 120))
stamp(l)
l, ld = layer()
rect(ld, (588, 218, 684, 256), (40, 42, 52)); rect(ld, (592, 222, 680, 252), (58, 66, 86))
ld.line((596, 226, 620, 226), fill=c4((110, 126, 156))); ld.line((596, 226, 596, 238), fill=c4((110, 126, 156)))
rect(ld, (628, 256, 644, 262), (54, 56, 66))
stamp(l)
# floor lamp with a warm pool of light
shadow_ellipse(882, 304, 12, 4)
glow = Image.new('L', (W, H), 0)
ImageDraw.Draw(glow).ellipse((850, 280, 914, 318), fill=255)
base.paste(ImageEnhance.Brightness(base).enhance(1.12), (0, 0), glow)
l, ld = layer()
rect(ld, (880, 256, 882, 302), (90, 70, 56)); oval(ld, 881, 303, 8, 3, (90, 70, 56))
ld.polygon([(866, 258), (896, 258), (890, 238), (872, 238)], fill=c4((250, 210, 104)))
ld.line((874, 240, 870, 256), fill=c4((255, 240, 180)))
stamp(l)

l, ld = layer()  # living-room rug (flat)
rect(ld, (590, 312, 864, 474), (206, 62, 58))
ld.rectangle((598, 318, 856, 468), outline=c4((240, 180, 60)))
ld.rectangle((602, 322, 852, 464), outline=c4((168, 44, 46)))
ld.polygon([(727, 332), (812, 393), (727, 454), (642, 393)], fill=c4((168, 44, 46)))
ld.polygon([(727, 346), (794, 393), (727, 440), (660, 393)], fill=c4((240, 180, 60)))
ld.polygon([(727, 357), (778, 393), (727, 429), (676, 393)], fill=c4((206, 62, 58)))
for x in range(592, 864, 5):
    ld.point((x, 476), fill=c4((240, 214, 170)))
stamp(l, shadow=None)
l, ld = layer()  # coffee table
block(ld, 682, 366, 786, 390, 404, (150, 102, 66), (122, 80, 52))
rect(ld, (688, 404, 692, 414), (104, 66, 44)); rect(ld, (776, 404, 780, 414), (104, 66, 44))
stamp(l)
l, ld = layer()
oval(ld, 702, 374, 7, 6, (240, 160, 48)); ld.point((700, 371), fill=c4((255, 210, 120)))
rect(ld, (726, 370, 766, 384), (246, 242, 230)); ld.line((730, 375, 760, 375), fill=c4((150, 140, 130)))
block(ld, 772, 372, 780, 374, 384, (236, 236, 232), (206, 210, 214))
stamp(l, shadow=(1, 1))
l, ld = layer()  # sofa facing the TV: we see its back
rect(ld, (626, 430, 834, 446), (60, 128, 84))                       # seat, behind the back
ld.line((630, 432, 830, 432), fill=c4((92, 160, 104)))
block(ld, 620, 424, 644, 432, 494, (46, 108, 76), (36, 88, 64))     # arms
block(ld, 816, 424, 840, 432, 494, (46, 108, 76), (36, 88, 64))
ld.rounded_rectangle((640, 442, 820, 494), 6, fill=c4((40, 98, 70)))  # back
ld.line((646, 444, 814, 444), fill=c4((70, 140, 96)))
ld.line((730, 446, 730, 490), fill=c4((30, 78, 56)))
rect(ld, (650, 432, 670, 444), (240, 180, 60)); rect(ld, (790, 432, 810, 444), (240, 180, 60))
rect(ld, (626, 494, 630, 500), (32, 70, 52)); rect(ld, (830, 494, 834, 500), (32, 70, 52))
stamp(l)

for cx, b, s in ((60, 510, 1.15), (446, 510, 1.15), (862, 512, 1.0)):
    plant(cx, b, s)

img = base.convert('RGB')
img.save(os.path.join(OUT, 'bg-rumah-v4.png'))
img.resize((W * 2, H * 2), Image.NEAREST).save(os.path.join(OUT, 'bg-rumah-v4@1920.png'))
print('saved', OUT)
