"""Rolling Kitchen - decorative market stalls for the City market (80x72, 1 px = 0.1 world unit).

Built on the existing Stall-1-Produce frame so roof bar, awning shape, posts and outline match the
original stalls exactly: the awning is recoloured, the interior/counter is redrawn, new goods are added.
Usage: python draw_market_stalls.py <Stall-1-Produce.png> <out_dir> [preview.png]
"""
import os
import sys

from PIL import Image

O = (21, 25, 36)          # outline used by the original stalls
BACK_TOP = (36, 28, 38)
BACK = (62, 46, 50)
BACK_LINE = (48, 36, 44)
WOOD_HI, WOOD, WOOD_MID, WOOD_DK, WOOD_GAP = (214, 160, 100), (183, 121, 70), (146, 88, 50), (110, 62, 40), (77, 43, 34)


def lum(c):
    return 0.3 * c[0] + 0.59 * c[1] + 0.11 * c[2]


def tone(base, ref, c):
    f = lum(c) / lum(ref)
    return tuple(max(0, min(255, int(v * f))) for v in base)


class Stall:
    def __init__(self, frame, primary, secondary, cloth):
        self.img = frame.copy()
        self.p = self.img.load()
        p = self.p
        # 1) recolour the awning (rows 2..26): green family -> primary, cream family -> secondary
        for y in range(0, 27):
            for x in range(80):
                r, g, b, a = p[x, y]
                if not a:
                    continue
                if g > r + 20 and g > b:
                    p[x, y] = tone(primary, (88, 156, 74), (r, g, b)) + (255,)
                elif r > 160 and abs(r - g) < 40 and abs(g - b) < 60:
                    p[x, y] = tone(secondary, (238, 224, 190), (r, g, b)) + (255,)
        # 2) clear interior between the posts and redraw back wall + shelf
        for y in range(27, 56):
            for x in range(11, 69):
                if y <= 35:
                    c = BACK_TOP
                elif y == 36:
                    c = WOOD
                elif y in (37, 38):
                    c = WOOD_DK
                elif y == 39:
                    c = O
                else:
                    c = BACK_LINE if (x - 11) % 8 == 0 else BACK
                self.set(x, y, c)
        # posts: rebuild the two post columns (original goods overlap them) and clear outside them
        post = {0: O, 1: WOOD, 2: WOOD_MID, 3: WOOD_DK, 4: O}
        for y in range(27, 56):
            for x in list(range(0, 11)) + list(range(69, 80)):
                if 6 <= x <= 10:
                    self.set(x, y, post[x - 6])
                elif 69 <= x <= 73:
                    self.set(x, y, post[x - 69])
                else:
                    p[x, y] = (0, 0, 0, 0)
        # 3) clear everything below the posts and redraw the counter
        for y in range(56, 72):
            for x in range(80):
                p[x, y] = (0, 0, 0, 0)
        for x in range(2, 78):
            self.set(x, 56, O)
            self.set(x, 70, O)
            for y in (57, 58):
                self.set(x, y, cloth[0] if y == 57 else cloth[1])
            for y in range(59, 70):
                u = (x - 3) % 9
                c = WOOD_GAP if u == 0 else WOOD if u == 1 else WOOD_MID
                if y == 59:
                    c = WOOD_DK
                if y == 69:
                    c = WOOD_DK
                self.set(x, y, c)
        for y in range(56, 71):
            self.set(2, y, O)
            self.set(77, y, O)
        # scalloped cloth edge
        for x in range(3, 77):
            if x % 4 == 1:
                self.set(x, 59, cloth[1])

    def set(self, x, y, c):
        if 0 <= x < 80 and 0 <= y < 72:
            self.p[x, y] = tuple(c[:3]) + (255,)

    def rect(self, x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.set(x, y, c)

    def box(self, x0, y0, x1, y1, fill, hi=None):
        """Outlined rectangle with a lighter top-left edge."""
        self.rect(x0, y0, x1, y1, O)
        self.rect(x0 + 1, y0 + 1, x1 - 1, y1 - 1, fill)
        if hi:
            self.rect(x0 + 1, y0 + 1, x1 - 1, y0 + 1, hi)

    def ball(self, cx, cy, r, base, hi, dk):
        for y in range(cy - r - 1, cy + r + 2):
            for x in range(cx - r - 1, cx + r + 2):
                d = (x - cx) ** 2 + (y - cy) ** 2
                if d <= r * r:
                    c = base
                    if (x - cx) + (y - cy) > r * 0.6:
                        c = dk
                    if (x - cx) <= -r * 0.3 and (y - cy) <= -r * 0.3:
                        c = hi
                    self.set(x, y, c)
                elif d <= (r + 1) ** 2:
                    self.set(x, y, O)

    def crate(self, x0, y1, w=14, h=7):
        self.box(x0, y1 - h, x0 + w, y1, WOOD_MID, WOOD)
        for x in range(x0 + 4, x0 + w, 4):
            self.set(x, y1 - 1, WOOD_DK)

    def jar(self, x0, y1, w, h, liquid, lid=(200, 200, 206)):
        self.rect(x0, y1 - h, x0 + w, y1, O)
        self.rect(x0 + 1, y1 - h + 3, x0 + w - 1, y1 - 1, liquid)
        self.rect(x0 + 1, y1 - h + 1, x0 + w - 1, y1 - h + 2, lid)
        self.rect(x0 + 1, y1 - h + 3, x0 + 1, y1 - 2, tuple(min(255, v + 60) for v in liquid))

    def shelf_items(self, items, y1=35, x0=13, gap=2):
        x = x0
        for w, h, fill, cap in items:
            if x + w > 67:
                break
            self.rect(x, y1 - h, x + w, y1, O)
            self.rect(x + 1, y1 - h + 1, x + w - 1, y1 - 1, fill)
            if cap:
                self.rect(x + 1, y1 - h + 1, x + w - 1, y1 - h + 1, cap)
            self.set(x + 1, y1 - h + 2, tuple(min(255, v + 50) for v in fill))
            x += w + gap

    def save(self, path):
        self.img.save(path)


# ---------------- the five designs ----------------
def fruit(frame):
    s = Stall(frame, (236, 134, 52), (250, 236, 200), ((248, 196, 92), (214, 150, 58)))
    s.shelf_items([(7, 8, (240, 208, 70), (120, 160, 60))] * 3 + [(8, 9, (214, 166, 72), (88, 150, 70))] * 3, gap=3)
    for i, x in enumerate((15, 33, 51)):  # crates of oranges / apples / limes
        s.crate(x, 55, 14, 6)
        col = [((246, 150, 50), (255, 196, 110), (200, 96, 30)), ((210, 50, 56), (250, 120, 110), (150, 30, 40)), ((120, 186, 70), (180, 226, 120), (70, 130, 50))][i]
        for k in range(4):
            s.ball(x + 2 + k * 3, 48, 2, *col)
    s.ball(10, 66, 5, (70, 140, 62), (120, 190, 90), (40, 96, 46))   # watermelon at the front
    for y in range(62, 71):
        s.set(10 + (y % 2), y, (40, 96, 46))
    s.crate(62, 70, 13, 7)
    for k in range(3):
        s.ball(65 + k * 4, 62, 2, (246, 220, 80), (255, 244, 160), (200, 160, 40))
    return s


def bakery(frame):
    s = Stall(frame, (226, 118, 150), (252, 238, 236), ((252, 238, 236), (220, 196, 196)))
    s.shelf_items([(8, 7, (210, 150, 90), (250, 230, 200))] * 6, gap=2)
    for x in (14, 28, 42):  # bread loaves
        s.rect(x, 48, x + 11, 55, O)
        s.rect(x + 1, 49, x + 10, 54, (204, 140, 74))
        s.rect(x + 1, 49, x + 10, 50, (232, 176, 104))
        for k in range(x + 3, x + 10, 3):
            s.set(k, 51, (150, 96, 48))
    s.rect(56, 44, 66, 55, O)                                           # layer cake
    s.rect(57, 45, 65, 54, (250, 230, 236))
    s.rect(57, 49, 65, 50, (226, 118, 150))
    s.set(61, 44, (210, 50, 56)); s.set(61, 43, O)
    s.rect(4, 61, 16, 70, O)                                            # basket of baguettes
    s.rect(5, 64, 15, 69, (196, 150, 96))
    for k in range(6, 15, 3):
        s.rect(k, 58, k + 1, 64, (214, 160, 90))
        s.set(k, 57, O)
    return s


def flowers(frame):
    s = Stall(frame, (56, 160, 156), (240, 246, 240), ((120, 186, 120), (84, 150, 90)))
    for k, x in enumerate(range(14, 66, 9)):  # potted plants on the shelf
        s.rect(x, 31, x + 6, 35, O)
        s.rect(x + 1, 32, x + 5, 34, (190, 104, 66))
        for dx in range(7):
            s.set(x + dx, 30 - (dx % 3 == 1), (84, 160, 80) if (dx + k) % 2 else (60, 128, 64))
    cols = [(232, 72, 96), (250, 210, 80), (196, 120, 220), (250, 250, 250), (246, 150, 60)]
    for i, x in enumerate((13, 24, 35, 46, 57)):  # buckets of flowers on the counter
        s.rect(x, 48, x + 9, 55, O)
        s.rect(x + 1, 49, x + 8, 54, (150, 160, 176))
        s.rect(x + 1, 49, x + 1, 54, (196, 204, 216))
        for dx in range(0, 10, 2):
            s.set(x + dx, 46, (60, 128, 64)); s.set(x + dx, 47, (60, 128, 64))
            c = cols[(i + dx // 2) % len(cols)]
            s.set(x + dx, 44, c); s.set(x + dx + 1, 45, c); s.set(x + dx - 1 if dx else x, 45, c)
            s.set(x + dx, 45, (255, 236, 140))
    s.rect(64, 60, 74, 70, O)                                          # bucket in front
    s.rect(65, 61, 73, 69, (150, 160, 176))
    for dx in range(0, 10, 2):
        s.set(64 + dx, 58, cols[dx // 2]); s.set(64 + dx, 59, (60, 128, 64))
    return s


def drinks(frame):
    s = Stall(frame, (236, 196, 64), (252, 248, 236), ((90, 170, 214), (60, 130, 180)))
    bottle = [(4, 10, (226, 60, 70), (240, 240, 240)), (4, 10, (90, 190, 120), (240, 240, 240)), (4, 10, (250, 170, 60), (240, 240, 240))]
    s.shelf_items(bottle * 3, gap=2)
    for x, liq in ((13, (226, 80, 110)), (27, (120, 200, 110)), (41, (250, 176, 70))):  # big drink dispensers
        s.jar(x, 55, 11, 13, liq)
        s.rect(x + 5, 55, x + 6, 55, (200, 200, 206))
    for x in range(55, 67, 4):  # glasses
        s.rect(x, 50, x + 3, 55, O)
        s.rect(x + 1, 51, x + 2, 54, (200, 230, 240))
    s.rect(4, 61, 18, 70, O)                                          # cooler box
    s.rect(5, 62, 17, 69, (60, 130, 200))
    s.rect(5, 62, 17, 63, (240, 240, 240))
    s.rect(9, 59, 13, 60, O)
    return s


def satay(frame):
    s = Stall(frame, (150, 44, 52), (244, 206, 96), ((60, 62, 70), (40, 42, 50)))
    for x in range(14, 66, 8):  # hanging lanterns / ketupat
        s.set(x + 2, 28, O)
        s.rect(x, 29, x + 4, 34, O)
        s.rect(x + 1, 30, x + 3, 33, (120, 170, 80) if x % 16 else (226, 180, 80))
    s.rect(14, 50, 52, 55, O)                                         # charcoal grill with skewers
    s.rect(15, 51, 51, 54, (70, 72, 80))
    for x in range(16, 51, 2):
        s.set(x, 51, (250, 120, 50) if x % 4 else (255, 200, 90))
    for x in range(17, 50, 4):
        s.rect(x, 45, x + 2, 49, (150, 82, 46))
        s.set(x + 1, 44, (200, 170, 120)); s.set(x + 1, 43, (200, 170, 120))
    for i, (x, y) in enumerate(((22, 41), (30, 40), (38, 41), (26, 37), (34, 36))):  # smoke
        s.set(x, y, (200, 200, 206)); s.set(x + 1, y - 1, (230, 230, 236))
    s.rect(56, 47, 66, 55, O)                                         # peanut sauce pot
    s.rect(57, 49, 65, 54, (90, 90, 96))
    s.rect(57, 48, 65, 48, (150, 90, 40))
    s.rect(4, 62, 15, 70, O)                                          # charcoal sack
    s.rect(5, 63, 14, 69, (180, 160, 120))
    s.rect(6, 60, 13, 62, (50, 50, 56))
    return s


if __name__ == "__main__":
    frame = Image.open(sys.argv[1]).convert("RGBA")
    out_dir = sys.argv[2]
    made = []
    for name, fn in (("Stall-Deco-Fruit", fruit), ("Stall-Deco-Bakery", bakery), ("Stall-Deco-Flowers", flowers),
                     ("Stall-Deco-Drinks", drinks), ("Stall-Deco-Satay", satay)):
        s = fn(frame)
        s.save(os.path.join(out_dir, name + ".png"))
        made.append(s.img)
        print(name)
    if len(sys.argv) > 3:
        pv = Image.new("RGBA", (84 * len(made), 76), (120, 130, 140, 255))
        for i, im in enumerate(made):
            pv.alpha_composite(im, (84 * i + 2, 2))
        pv.resize((pv.size[0] * 4, pv.size[1] * 4), Image.NEAREST).save(sys.argv[3])
