"""Draws the five Pasar Kota market stalls (80x72, hard alpha, no anti-aliasing) plus the prompt bubble.
Run from the project root:  python ArtSource/MarketStalls/draw_stalls.py [output folder]
Ingredient icons are cropped from the game's own sprites in Masakan/Bahan-Bahan."""
import math, os, random, sys
from PIL import Image, ImageDraw

W, H = 80, 72
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ING = os.path.join(ROOT, 'Assets/Sprite/Enviorement/Props/Masakan/Bahan-Bahan')
OUT = os.path.join(ROOT, 'Assets/Sprite/Enviorement/Props/Market-Stalls') if len(sys.argv) < 2 else sys.argv[1]

INK = (21, 25, 36)          # same dark navy as the City buildings' outline
WOOD = [(77, 43, 34), (110, 62, 40), (146, 88, 50), (183, 121, 70), (214, 160, 100)]
INSIDE = [(36, 28, 38), (48, 36, 44), (62, 46, 50)]
CREAM = (238, 224, 190)
WHITE = (240, 238, 230)


def mul(c, k):
    return tuple(max(0, min(255, int(round(v * k)))) for v in c[:3])


def shadow(c):  # cooler and darker, like the City palette
    return max(0, int(c[0] * .72)), max(0, int(c[1] * .70)), max(0, int(c[2] * .78))


class Layer:
    def __init__(self):
        self.im = Image.new('RGBA', (W, H), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.im)
        self.d.fontmode = '1'

    def px(self, x, y, c):
        if 0 <= x < W and 0 <= y < H:
            self.im.putpixel((x, y), tuple(c[:3]) + (255,))

    def rect(self, x0, y0, x1, y1, c):
        self.d.rectangle((x0, y0, x1, y1), fill=tuple(c[:3]) + (255,))

    def disc(self, x0, y0, x1, y1, c):
        self.d.ellipse((x0, y0, x1, y1), fill=tuple(c[:3]) + (255,))

    def poly(self, pts, c):
        self.d.polygon(pts, fill=tuple(c[:3]) + (255,))

    def line(self, pts, c):
        self.d.line(pts, fill=tuple(c[:3]) + (255,))

    def art(self, x, y, rows, pal):
        for j, r in enumerate(rows):
            for i, ch in enumerate(r):
                if ch in pal:
                    self.px(x + i, y + j, pal[ch])

    def clear(self, x, y):
        if 0 <= x < W and 0 <= y < H:
            self.im.putpixel((x, y), (0, 0, 0, 0))


class Stall:
    def __init__(self):
        self.im = Image.new('RGBA', (W, H), (0, 0, 0, 0))

    def stamp(self, layer, ink=INK):
        """Pastes a layer with a 1 px outline around its silhouette."""
        src, base = layer.im.load(), self.im.load()
        if ink:
            for y in range(H):
                for x in range(W):
                    if src[x, y][3]:
                        continue
                    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                        nx, ny = x + dx, y + dy
                        if 0 <= nx < W and 0 <= ny < H and src[nx, ny][3]:
                            base[x, y] = ink + (255,)
                            break
        for y in range(H):
            for x in range(W):
                if src[x, y][3]:
                    base[x, y] = src[x, y]

    def icon(self, name, x, bottom):
        """Places a game ingredient icon so that its lowest row is `bottom`."""
        im = Image.open(os.path.join(ING, name + '.png')).convert('RGBA')
        im = im.crop(im.getchannel('A').getbbox())
        l = Layer()
        l.im.paste(im, (x, bottom - im.height + 1), im)
        self.stamp(l)

    # ---------- structure ----------

    def frame(self, trim):
        l = Layer()  # back wall
        for x in range(11, 69):
            c = INSIDE[2] if (x - 11) % 8 else INSIDE[1]
            for y in range(20, 47):
                l.px(x, y, INSIDE[0] if y < 30 else (INSIDE[1] if y < 32 else c))
        self.stamp(l)
        l = Layer()  # shelf
        l.rect(12, 36, 67, 36, WOOD[3])
        l.rect(12, 37, 67, 38, WOOD[1])
        self.stamp(l)
        l = Layer()  # posts
        for x in (7, 70):
            l.rect(x, 20, x + 2, 60, WOOD[2])
            l.rect(x, 20, x, 60, WOOD[3])
            l.rect(x + 2, 20, x + 2, 60, WOOD[1])
        self.stamp(l)

    def counter(self, trim):
        l = Layer()
        l.poly([(8, 45), (71, 45), (76, 55), (3, 55)], WOOD[3])
        for k in range(1, 4):
            y = 45 + k * 3
            e = int(round((y - 45) * .5))
            l.line([(8 - e, y), (71 + e, y)], WOOD[2])
        l.line([(8, 45), (71, 45)], WOOD[2])
        l.rect(3, 55, 76, 56, WOOD[4])
        l.rect(3, 57, 76, 69, WOOD[2])
        for x in range(3, 77):
            if (x - 3) % 9 == 0:
                l.rect(x, 57, x, 69, WOOD[0])
            elif (x - 3) % 9 == 1:
                l.rect(x, 58, x, 68, WOOD[3])
        rnd = random.Random(7)
        for _ in range(16):
            x, y = rnd.randint(5, 73), rnd.randint(60, 67)
            l.rect(x, y, x + 1, y, WOOD[1])
        l.rect(3, 57, 76, 57, WOOD[1])
        l.rect(3, 68, 76, 69, WOOD[1])
        # painted cloth trim hanging over the front edge
        for x in range(3, 77):
            drop = 2 if (x - 3) % 6 in (0, 5) else 3
            for y in range(57, 57 + drop):
                l.px(x, y, trim if y < 59 else shadow(trim))
        self.stamp(l)

    # ---------- canopies ----------

    def awning(self, a, b, edge='round', top=4, n=9):
        l = Layer()
        low = 18
        for y in range(top, low + 1):
            t = (y - top) / float(low - top)
            xl, xr = int(round(14 - 12 * t)), int(round(65 + 12 * t))
            for x in range(xl, xr + 1):
                s = int((x - xl) * n / float(xr - xl + 1))
                c = a if s % 2 == 0 else b
                if y <= top + 1:
                    c = mul(c, 1.12)
                elif y >= low - 2:
                    c = mul(c, .9)
                l.px(x, y, c)
        l.rect(2, low + 1, 77, low + 1, INK)
        for x in range(2, 78):
            s = int((x - 2) * n / 76.0)
            x0, x1 = 2 + s * 76.0 / n, 2 + (s + 1) * 76.0 / n - 1
            u = (x - x0) / max(1.0, x1 - x0) * 2 - 1
            if edge == 'round':
                drop = 4 + int(round(3 * math.sqrt(max(0, 1 - u * u))))
            elif edge == 'point':
                drop = 3 + int(round(4 * (1 - abs(u))))
            else:  # wave
                drop = 5 + int(round(1.8 * math.sin((x - 2) * 2 * math.pi / 12.7)))
            c = a if s % 2 == 0 else b
            for y in range(low + 2, low + 2 + drop):
                l.px(x, y, shadow(c) if y == low + 2 or y >= low + drop else mul(c, .93))
        self.stamp(l)
        l = Layer()  # ridge pole
        l.rect(13, top - 1, 66, top - 1, WOOD[3])
        l.rect(13, top, 66, top, WOOD[1])
        self.stamp(l)

    def tent(self, cols):
        l = Layer()
        for y in range(3, 20):
            t = (y - 3) / 16.0
            half = 4 + 35 * (t ** 1.25)
            xl, xr = int(round(39.5 - half)), int(round(39.5 + half))
            for x in range(xl, xr + 1):
                s = min(6, int((x - xl) * 7 / float(xr - xl + 1)))
                c = cols[s % len(cols)]
                if s < 2:
                    c = mul(c, 1.1)
                elif s > 4:
                    c = shadow(c) if s == 6 else mul(c, .87)
                if y > 16:
                    c = mul(c, .9)
                l.px(x, y, c)
        l.rect(1, 20, 78, 20, INK)
        for x in range(1, 79):
            s = min(6, int((x - 1) * 7 / 78.0))
            x0, w = 1 + s * 78 / 7.0, 78 / 7.0
            u = abs((x - x0 - w / 2 + .5) / (w / 2))
            c = cols[s % len(cols)]
            for y in range(21, 24 + int(round(4 * (1 - u)))):
                l.px(x, y, shadow(c) if y == 21 else mul(c, .93))
        self.stamp(l)
        l = Layer()  # tassels, finial
        for s in range(7):
            x = int(round(1 + (s + .5) * 78 / 7.0))
            l.rect(x, 28, x, 29, (226, 176, 72))
        l.rect(39, 1, 40, 2, (226, 176, 72))
        self.stamp(l)

    def pagoda(self, a, b, gold):
        l = Layer()  # upper roof
        for y in range(2, 9):
            half = 14 + int((y - 2) * 1.6)
            for x in range(40 - half, 40 + half):
                l.px(x, y, mul(a, 1.15) if y < 4 else a)
        l.rect(16, 9, 63, 9, gold)
        self.stamp(l)
        l = Layer()  # lower roof with upturned corners
        for y in range(11, 20):
            half = 24 + int((y - 11) * 1.75)
            for x in range(40 - half, 40 + half):
                s = (x - 40 + half) // 8
                l.px(x, y, a if s % 2 else b)
        for x0, sgn in ((1, 1), (78, -1)):
            for i in range(6):
                for y in range(16 + i // 2, 20):
                    l.px(x0 + sgn * i, y, b)
        l.rect(2, 19, 77, 20, gold)
        for x in range(3, 77):
            drop = 3 if (x // 4) % 2 else 2
            l.rect(x, 21, x, 21 + drop, shadow(a))
        self.stamp(l)
        l = Layer()
        for x, y in ((24, 14), (55, 14), (40, 5)):
            l.art(x - 2, y - 2, ['..s..', '.sss.', 'sssss', '.sss.', '..s..'], {'s': gold})
        self.stamp(l, None)

    # ---------- props ----------

    def crate(self, x, w, heap):
        """Wooden crate standing on the counter; heap(layer, x, w) fills it."""
        l = Layer()
        heap(l, x, w)
        self.stamp(l)
        l = Layer()
        l.rect(x, 50, x + w - 1, 55, WOOD[3])
        l.rect(x, 52, x + w - 1, 52, WOOD[1])
        l.rect(x, 55, x + w - 1, 55, WOOD[1])
        l.rect(x, 50, x + 1, 55, WOOD[2])
        l.rect(x + w - 2, 50, x + w - 1, 55, WOOD[2])
        self.stamp(l)

    def jar(self, x, bottom, c, w=4, h=5, lid=WOOD[3]):
        l = Layer()
        l.rect(x, bottom - h + 1, x + w - 1, bottom, c)
        l.rect(x, bottom - h + 1, x, bottom, mul(c, 1.3))
        l.rect(x + w - 1, bottom - h + 2, x + w - 1, bottom, shadow(c))
        l.rect(x, bottom - h, x + w - 1, bottom - h, lid)
        self.stamp(l)

    def sack(self, x, bottom, w, h, c, fill):
        l = Layer()
        l.disc(x, bottom - h + 3, x + w - 1, bottom + 1, c)
        l.rect(x, bottom - h + 4, x + w - 1, bottom - 2, c)
        l.rect(x + 1, bottom - 1, x + w - 2, bottom, shadow(c))
        l.rect(x + w - 2, bottom - h + 5, x + w - 1, bottom - 2, shadow(c))
        l.disc(x, bottom - h, x + w - 1, bottom - h + 5, mul(c, .8))
        l.disc(x + 1, bottom - h - 1, x + w - 2, bottom - h + 3, fill)
        l.rect(x + 3, bottom - h, x + w - 6, bottom - h, mul(fill, 1.15))
        l.rect(x + 3, bottom - h + 7, x + w - 5, bottom - h + 7, mul(c, .86))
        self.stamp(l)

    def barrel(self, x, bottom, w, h, fill=None):
        l = Layer()
        l.rect(x + 1, bottom - h, x + w - 2, bottom, WOOD[2])
        l.rect(x, bottom - h + 3, x + w - 1, bottom - 2, WOOD[2])
        for i in range(2, w, 3):
            l.rect(x + i, bottom - h + 1, x + i, bottom, WOOD[1])
        l.rect(x + 1, bottom - h + 3, x + 1, bottom - 2, WOOD[4])
        for y in (bottom - h + 4, bottom - 3):
            l.rect(x, y, x + w - 1, y, (86, 98, 112))
        l.disc(x + 1, bottom - h - 2, x + w - 2, bottom - h + 2, WOOD[0])
        if fill:
            l.disc(x + 2, bottom - h - 1, x + w - 3, bottom - h + 1, fill)
        self.stamp(l)

    def cord(self, x, y0, y1):
        l = Layer()
        l.rect(x, y0, x, y1, (150, 120, 84))
        self.stamp(l, None)

    def balls(self, cols, r=3):
        def heap(l, x, w):
            rnd = random.Random(x)
            for row, y in ((1, 44), (0, 47)):
                for k, bx in enumerate(range(x + (1 if row else 0) + row, x + w - r - row, r + 1)):
                    c = cols[(k + row) % len(cols)]
                    l.disc(bx, y, bx + r, y + r, c)
                    l.px(bx + 1, y + 1, mul(c, 1.35))
                    l.px(bx + r, y + r - 1, shadow(c))
            l.rect(x + 1, 49, x + w - 2, 50, shadow(cols[0]))
        return heap

    def check(self):
        assert set(self.im.getchannel('A').tobytes()) <= {0, 255}

    def save(self, name):
        self.check()
        self.im.save(os.path.join(OUT, name + '.png'))


FISH = ['...bbbb....b', '.bbbbbbbb.bb', 'bkbbbbbbbbb.', 'wbwwwwwwb.bb', '..wwwww....b']


def fish(st, x, y, c, flip=False):
    l = Layer()
    rows = [r[::-1] for r in FISH] if flip else FISH
    l.art(x, y, rows, {'b': c, 'w': (214, 226, 228), 'k': INK})
    st.stamp(l)


def produce():
    s = Stall()
    s.frame(None)
    for x, c in ((14, (206, 92, 60)), (21, (120, 168, 70)), (28, (232, 190, 92)), (46, (206, 92, 60)), (53, (236, 224, 196)), (60, (120, 168, 70))):
        s.jar(x, 35, c, 5, 5)
    l = Layer()  # hanging garlic / onions
    for x in (36, 41):
        l.art(x - 1, 29, ['..g..', '..w..', '.www.', 'wwwdw', 'wwddw', '.www.'], {'w': (238, 224, 200), 'd': (204, 180, 160), 'g': (150, 168, 84)})
    s.stamp(l)
    s.counter((84, 148, 72))
    s.crate(7, 17, s.balls([(224, 160, 116), (240, 196, 156), (206, 138, 100)]))   # eggs
    s.icon('Rice', 27, 54)
    s.crate(46, 14, s.balls([(206, 62, 48), (226, 92, 56)]))                          # tomatoes

    def greens(l, x, w):
        for k, bx in enumerate(range(x, x + w - 4, 4)):
            l.disc(bx, 43 + k % 2, bx + 5, 49, (74, 142, 60) if k % 2 else (104, 176, 74))
            l.px(bx + 2, 45, (160, 212, 108))
            l.px(bx + 3, 47, (52, 108, 54))
        l.rect(x, 49, x + w - 1, 50, (52, 108, 54))
    s.crate(62, 12, greens)
    s.awning((88, 156, 74), CREAM, 'round')
    s.sack(4, 70, 13, 14, (206, 176, 124), (244, 240, 224))                            # rice sack
    l = Layer()  # basket of carrots
    for k in range(4):
        x = 59 + k * 3
        l.rect(x, 57, x + 1, 63, (226, 122, 44))
        l.px(x, 57, (246, 160, 80))
        l.rect(x, 54, x + 1, 56, (84, 160, 66))
    s.stamp(l)
    l = Layer()
    l.rect(57, 62, 72, 70, (176, 122, 62))
    for y in range(62, 71):
        for x in range(57, 73):
            if (x // 2 + y // 2) % 2:
                l.px(x, y, (140, 92, 46))
    l.rect(57, 62, 72, 62, (214, 164, 96))
    for x in (57, 72):
        l.clear(x, 70)
    s.stamp(l)
    s.save('Stall-1-Produce')


def butcher():
    s = Stall()
    s.frame(None)
    l = Layer()  # hanging rail
    l.rect(12, 28, 67, 28, (116, 128, 140))
    s.stamp(l)
    for x in (18, 30, 54, 63):
        s.cord(x, 29, 30)
    l = Layer()  # sausages
    for x, c in ((17, (176, 68, 52)), (29, (196, 88, 62))):
        for y in (31, 36, 41):
            l.disc(x - 1, y, x + 2, y + 4, c)
            l.px(x, y + 1, mul(c, 1.35))
    s.stamp(l)
    l = Layer()  # ham + plucked chicken
    l.disc(50, 31, 58, 41, (190, 84, 78))
    l.disc(51, 32, 55, 36, (216, 118, 104))
    l.rect(53, 42, 54, 44, (238, 226, 204))
    l.disc(61, 31, 66, 41, (238, 196, 146))
    l.rect(62, 42, 62, 44, (228, 160, 72))
    l.rect(65, 42, 65, 44, (228, 160, 72))
    l.rect(62, 33, 63, 35, (252, 222, 180))
    s.stamp(l)
    s.counter((188, 52, 48))
    l = Layer()  # butcher paper tray
    l.poly([(8, 48), (72, 48), (74, 54), (6, 54)], (232, 226, 212))
    l.line([(7, 54), (73, 54)], (196, 188, 176))
    s.stamp(l)
    s.icon('Beef', 10, 53)
    s.icon('Chicken', 27, 53)
    l = Layer()  # steaks, drumstick row
    for x in (44, 53):
        l.disc(x, 47, x + 7, 53, (186, 52, 58))
        l.disc(x + 2, 48, x + 5, 51, (222, 110, 106))
        l.rect(x, 52, x + 6, 52, (240, 214, 196))
    s.stamp(l)
    l = Layer()  # cleaver in block
    l.rect(63, 50, 71, 54, WOOD[1])
    l.rect(63, 50, 71, 50, WOOD[3])
    l.rect(65, 43, 69, 49, (176, 190, 200))
    l.rect(65, 43, 65, 49, (226, 234, 238))
    l.rect(67, 40, 68, 42, WOOD[2])
    s.stamp(l)
    s.awning((192, 48, 46), WHITE, 'point')
    l = Layer()  # chalkboard A-frame
    l.rect(4, 53, 18, 67, WOOD[3])
    l.rect(4, 53, 4, 70, WOOD[4])
    l.rect(6, 55, 16, 65, (44, 58, 56))
    l.rect(4, 68, 5, 70, WOOD[2])
    l.rect(17, 68, 18, 70, WOOD[2])
    s.stamp(l)
    l = Layer()
    l.rect(8, 57, 13, 57, (220, 224, 214))
    l.rect(8, 59, 11, 59, (240, 178, 88))
    l.rect(13, 59, 14, 59, (220, 224, 214))
    l.rect(8, 61, 12, 61, (220, 224, 214))
    l.rect(14, 61, 14, 61, (240, 178, 88))
    l.rect(8, 63, 10, 63, (226, 106, 96))
    s.stamp(l, None)
    l = Layer()  # crate of bones/meat box on the ground
    l.rect(59, 62, 74, 70, WOOD[3])
    for y in (64, 67, 70):
        l.rect(59, y, 74, y, WOOD[1])
    l.rect(59, 62, 60, 70, WOOD[2])
    l.rect(73, 62, 74, 70, WOOD[2])
    s.stamp(l)
    l = Layer()
    for x in (61, 66):
        l.disc(x, 57, x + 6, 62, (206, 92, 84))
        l.disc(x + 1, 58, x + 3, 60, (236, 148, 130))
    s.stamp(l)
    s.save('Stall-2-Butcher')


def seafood():
    s = Stall()
    s.frame(None)
    l = Layer()  # net on the back wall
    for y in range(26, 35):
        for x in range(27, 53):
            if (x + y) % 5 == 0 or (x - y) % 5 == 0:
                l.px(x, y, (118, 110, 98))
    s.stamp(l, None)
    for x in (16, 22, 57, 63):
        s.cord(x, 26, 29)
    l = Layer()  # hanging dried fish (vertical)
    for x, c in ((15, (170, 140, 96)), (21, (190, 160, 110)), (56, (120, 150, 170)), (62, (190, 160, 110))):
        l.rect(x, 30, x + 2, 38, c)
        l.rect(x, 31, x, 37, mul(c, 1.25))
        l.px(x + 1, 29, c)
        l.rect(x + 1, 39, x + 1, 39, c)
        l.rect(x, 40, x + 2, 40, shadow(c))
        l.px(x + 2, 31, INK)
    s.stamp(l)
    s.counter((58, 112, 176))
    for x0, x1 in ((6, 27), (30, 49), (52, 73)):  # ice trays
        l = Layer()
        l.rect(x0, 46, x1, 55, (96, 112, 130))
        l.rect(x0 + 1, 47, x1 - 1, 53, (196, 224, 234))
        rnd = random.Random(x0)
        for _ in range(22):
            l.px(rnd.randint(x0 + 1, x1 - 1), rnd.randint(47, 53), rnd.choice([(232, 246, 250), (160, 198, 216)]))
        s.stamp(l)
    fish(s, 8, 43, (84, 132, 170))
    fish(s, 13, 48, (196, 104, 88))
    s.icon('Seafood', 31, 53)
    l = Layer()  # clam shells
    for x in (44, 46):
        l.disc(x, 45 + (x - 44) * 2, x + 3, 48 + (x - 44) * 2, (232, 190, 168))
        l.px(x + 1, 46 + (x - 44) * 2, (250, 224, 206))
    s.stamp(l)
    fish(s, 54, 43, (120, 152, 110), True)
    s.awning((54, 110, 182), WHITE, 'wave')
    s.barrel(59, 70, 15, 15, (120, 178, 206))
    l = Layer()  # fish tails out of the barrel
    for x, c in ((62, (84, 132, 170)), (67, (196, 104, 88))):
        l.art(x, 50, ['c...c', 'cc.cc', '.ccc.', '..c..', '..c..'], {'c': c})
    s.stamp(l)
    l = Layer()  # crab crate on the ground
    l.rect(5, 62, 21, 70, WOOD[3])
    for y in (64, 67, 70):
        l.rect(5, y, 21, y, WOOD[1])
    l.rect(5, 62, 6, 70, WOOD[2])
    l.rect(20, 62, 21, 70, WOOD[2])
    s.stamp(l)
    l = Layer()
    l.art(7, 55, ['cc.......cc', 'c.c.....c.c', '.cc.k.k.cc.', '..ccccccc..', '.ccccccccc.', '..ccccccc..', '.c.c.c.c.c.'], {'c': (214, 84, 56), 'k': INK})
    s.stamp(l)
    s.save('Stall-3-Seafood')


def spices():
    s = Stall()
    s.frame(None)
    cols = [(214, 152, 46), (186, 60, 40), (116, 136, 58), (150, 88, 48), (226, 190, 104)]
    for k, x in enumerate(range(14, 64, 7)):
        s.jar(x, 35, cols[k % 5], 5, 6, (206, 190, 150))
    l = Layer()  # chili strings
    for x in (13, 65):
        for y in range(39, 46):
            l.px(x + (y % 2), y, (206, 48, 38))
            l.px(x + 1 - (y % 2), y, (150, 30, 34))
    s.stamp(l)
    s.counter((170, 92, 44))
    for x, c in ((6, (226, 168, 44)), (62, (178, 56, 38))):  # bowls with spice cones
        l = Layer()
        l.poly([(x + 5, 43), (x + 11, 50), (x, 50)], c)
        l.line([(x + 5, 43), (x + 2, 48)], mul(c, 1.25))
        l.poly([(x + 7, 46), (x + 11, 50), (x + 7, 50)], shadow(c))
        s.stamp(l)
        l = Layer()
        l.rect(x - 1, 50, x + 12, 51, (166, 92, 62))
        l.rect(x, 52, x + 11, 53, (140, 72, 50))
        l.rect(x + 2, 54, x + 9, 55, (112, 56, 44))
        s.stamp(l)
    s.icon('Bumbu', 20, 54)
    s.icon('Sambal', 35, 54)
    s.icon('Santan', 45, 55)
    s.tent([(176, 70, 44), (222, 158, 60), (126, 108, 60), (206, 110, 52)])
    for x, w, c in ((4, 12, (168, 92, 60)), (17, 9, (190, 116, 72))):  # clay pots
        l = Layer()
        h = w + 2
        l.disc(x, 70 - h + 2, x + w - 1, 71, c)
        l.rect(x + 1, 68, x + w - 2, 70, shadow(c))
        l.rect(x + 2, 70 - h, x + w - 3, 70 - h + 2, mul(c, .85))
        l.rect(x + 1, 70 - h, x + w - 2, 70 - h, mul(c, 1.2))
        l.rect(x + 2, 70 - h + 5, x + 3, 70 - h + 8, mul(c, 1.3))
        l.rect(x + 1, 66, x + w - 2, 66, (226, 190, 120))
        s.stamp(l)
    l = Layer()  # coconuts
    for x, y in ((58, 63), (67, 63)):
        l.disc(x, y, x + 8, y + 7, (110, 74, 50))
        l.rect(x + 2, y + 2, x + 3, y + 3, (150, 106, 72))
        l.px(x + 5, y + 5, (78, 50, 38))
    s.stamp(l)
    l = Layer()
    l.disc(62, 56, 71, 64, (110, 74, 50))
    l.disc(63, 57, 70, 62, (244, 240, 228))
    l.disc(65, 58, 68, 60, (214, 222, 218))
    s.stamp(l)
    s.save('Stall-4-Spices')


def specialty():
    s = Stall()
    gold = (232, 182, 76)
    s.frame(None)
    tomes = [(134, 52, 64), (64, 92, 128), (98, 124, 72), (164, 112, 56), (96, 70, 132)]
    x = 24
    k = 0
    while x < 56:  # book row
        h = 5 + (k * 2) % 3
        l = Layer()
        c = tomes[k % 5]
        l.rect(x, 36 - h, x + 2, 35, c)
        l.px(x + 1, 36 - h + 1, gold)
        s.stamp(l)
        x += 4
        k += 1
    s.counter((104, 74, 142))
    l = Layer()  # open recipe tome
    l.poly([(28, 47), (39, 49), (39, 55), (26, 53)], (238, 224, 188))
    l.poly([(41, 49), (52, 47), (54, 53), (41, 55)], (224, 206, 166))
    l.rect(40, 49, 40, 55, (134, 52, 64))
    for y in (49, 51):
        l.line([(30, y), (36, y + 1)], (140, 108, 84))
        l.line([(44, y + 1), (50, y)], (140, 108, 84))
    s.stamp(l)
    for x, c in ((8, (110, 206, 190)), (15, (214, 120, 190)), (59, (240, 196, 90))):  # glowing jars
        s.jar(x, 54, c, 6, 8, WOOD[2])
        l = Layer()
        l.rect(x + 2, 49, x + 3, 50, mul(c, 1.35))
        s.stamp(l, None)
    for y, c in ((52, (238, 220, 176)), (48, (226, 204, 156))):  # scrolls
        l = Layer()
        l.rect(66, y, 74, y + 2, c)
        l.rect(66, y + 2, 74, y + 2, shadow(c))
        l.rect(70, y, 70, y + 2, (176, 52, 52))
        l.rect(66, y, 66, y + 2, (250, 238, 206))
        s.stamp(l)
    s.pagoda((92, 62, 132), (122, 88, 160), gold)
    for x in (13, 62):  # hanging lanterns
        s.cord(x + 2, 25, 27)
        l = Layer()
        l.rect(x, 28, x + 4, 28, (150, 96, 44))
        l.rect(x - 1, 29, x + 5, 34, (246, 178, 72))
        l.rect(x + 1, 29, x + 3, 34, (255, 226, 138))
        l.rect(x, 35, x + 4, 35, (150, 96, 44))
        l.px(x + 2, 36, (206, 60, 50))
        s.stamp(l)
    l = Layer()  # hanging mystery sign
    l.rect(33, 25, 46, 32, WOOD[3])
    l.rect(33, 32, 46, 32, WOOD[1])
    l.rect(33, 25, 46, 25, WOOD[4])
    l.art(38, 26, ['.qq.', 'q..q', '..q.', '.q..', '....', '.q..'], {'q': (134, 52, 64)})
    s.stamp(l)
    s.sack(4, 70, 12, 13, (176, 140, 98), (196, 150, 84))
    s.sack(15, 70, 10, 10, (150, 116, 92), (120, 62, 52))
    l = Layer()  # treasure-style dry goods chest
    l.rect(57, 61, 74, 70, WOOD[2])
    l.rect(57, 58, 74, 61, WOOD[3])
    l.rect(58, 57, 73, 57, WOOD[4])
    l.rect(57, 62, 74, 62, WOOD[0])
    for x in (59, 71):
        l.rect(x, 57, x + 1, 70, gold)
    l.rect(64, 61, 67, 65, gold)
    l.rect(65, 63, 66, 64, INK)
    s.stamp(l)
    s.save('Stall-5-Specialty')


def bubble():
    """12x12 nine-slice plate for the world-space prompt (gold frame, Prussian fill)."""
    im = Image.new('RGBA', (12, 12), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rectangle((0, 0, 11, 11), fill=INK + (255,))
    d.rectangle((1, 1, 10, 10), fill=(0xFC, 0xBF, 0x49, 255))
    d.rectangle((2, 2, 9, 9), fill=(0x00, 0x30, 0x49, 255))
    for p in ((0, 0), (11, 0), (0, 11), (11, 11)):
        im.putpixel(p, (0, 0, 0, 0))
    im.save(os.path.join(OUT, 'Stall-Prompt-Plate.png'))


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    for f in (produce, butcher, seafood, spices, specialty, bubble):
        f()
    print('saved to', OUT)
