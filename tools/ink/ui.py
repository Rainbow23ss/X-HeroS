"""The interface: dark velvet, whiplash lines of gold, corners of leaded glass, cards like church windows. python tools/ink/ui.py"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__)); from pen import *
VELVET, VELVET_LOW, DEEP, GOLD, GOLD_LOW = 0x2E2348, 0x3D305E, 0x1A1228, 0xE9BC62, 0x9A6B36
RUBY, AMBER, TEAL, VIOLET, ROSE, SKY = 0xC23A4A, 0xF0A03C, 0x3FA79A, 0x7A55C8, 0xE2789C, 0x5AA6E0
GLASS = (RUBY, AMBER, TEAL, VIOLET, ROSE, SKY)
BORD = dict(panel=(46,) * 4, panel_dark=(26,) * 4, inset=(26,) * 4, beam=(56, 20, 56, 40), button=(40, 38, 40, 34), button_small=(30, 28, 30, 26), slot=(24,) * 4, bar_frame=(16, 14, 16, 14), bar_fill=(10, 9, 10, 9), tab=(34, 10, 34, 34), dialog=(94,) * 4, seal=(17, 17, 17, 18), ribbon=(76, 0, 76, 0), tile_foot=(24, 28, 24, 24))

def ogee(x0, y0, x1, y1, r, tip=0):
    """A box whose corners bend inwards and end in small points, like a printed frame of 1900."""
    p = []
    for cx, cy, sx, sy in ((x0, y0, 1, 1), (x1, y0, -1, 1), (x1, y1, -1, -1), (x0, y1, 1, -1)):
        a, b = (cx, cy + sy * r), (cx + sx * r, cy); m = (cx + sx * r * .52, cy + sy * r * .52); p += [(*a, 1), (*m, 0), (*b, 1)] if sx * sy > 0 else [(*b, 1), (*m, 0), (*a, 1)]
    return shape(p)
def flat(p): return cut(p, box(-900, -900, 1, 1))
def corner(s, x, y, sx, sy, r, cols, k=1.0, curl=True):
    """A quarter of a rose window in a corner, and the gold line that grows out of it."""
    fan = poly([(x, y)] + [(x + sx * r * math.cos(a), y + sy * r * math.sin(a)) for a in [i * math.pi / 24 for i in range(13)]]); s.outline(fan, 3.2 * k); s.raw(fan, GOLD)
    for ring, (a, b, n) in enumerate(((.12, .46, 2), (.54, .88, 3))):
        for i in range(n):
            t = [(i + .1) * math.pi / 2 / n, (i + .9) * math.pi / 2 / n]; q = [(x + sx * (r * R * math.cos(T) + 2 * k), y + sy * (r * R * math.sin(T) + 2 * k)) for R, T in ((a, t[0]), (b, t[0]), (b * 1.03, sum(t) / 2), (b, t[1]), (a, t[1]))]; s.raw(poly(q), INK); s.raw(size(poly(q), .84, sum(v[0] for v in q) / 5, sum(v[1] for v in q) / 5), cols[(i + ring * 2) % len(cols)])
    if curl:
        for u in (0, 1):
            P = lambda a, b: (x + sx * a, y + sy * b) if u == 0 else (x + sx * b, y + sy * a); s.line([P(r + 2, 5 * k), P(r + 14 * k, 6 * k), P(r + 24 * k, 11 * k), P(r + 23 * k, 17 * k), P(r + 17 * k, 15 * k)], 3.4 * k, GOLD, (.7, .5))
def corners(s, x0, y0, x1, y1, r, k=1.0, curl=True):
    for i, (x, y, sx, sy) in enumerate(((x0, y0, 1, 1), (x1, y0, -1, 1), (x1, y1, -1, -1), (x0, y1, 1, -1))): corner(s, x, y, sx, sy, r, (GLASS[i % 2], GLASS[1 - i % 2], GLASS[2 + i % 2], GLASS[4]), k, curl)

def board(n, w, cut_, r, k, line):
    s = Sheet(n, 0, 3); g = ogee(5, 4, w - 5, w - 7, cut_); s.raw(move(g, 0, 3), INK, a=.55); s.outline(g, 3.4); s.raw(g, GOLD); s.raw(cut(g, move(g, 0, -1.6)), lite(GOLD, .7)); s.raw(cut(g, move(g, 0, 1.8)), GOLD_LOW)
    i = ogee(5 + line, 4 + line, w - 5 - line, w - 7 - line, cut_); s.outline(i, 1.6); s.raw(i, VELVET); s.raw(cut(i, move(i, 0, 3)), DEEP)
    j = ogee(12 + line, 11 + line, w - 12 - line, w - 14 - line, cut_ * .9); s.raw(cut(j, ogee(13.4 + line, 12.4 + line, w - 13.4 - line, w - 15.4 - line, cut_ * .9)), GOLD_LOW, a=.8)
    corners(s, 5, 4, w - 5, w - 7, r, k, k > 1); store(s, w, w, f'Art/Ui/{n}')

def key(n, w, h, c, foot):
    """A button in grey; the game gives it its colour. The ends bend like a lily leaf."""
    s = Sheet(n, 0, 3.4); g = shape([(4, 4 + c, 1), (4 + c * .5, 4 + c * .5), (4 + c, 3, 1), (w / 2, 3), (w - 4 - c, 3, 1), (w - 4 - c * .5, 4 + c * .5), (w - 4, 4 + c, 1), (w - 4, h / 2), (w - 4, h - 7 - c, 1), (w - 4 - c * .5, h - 7 - c * .5), (w - 4 - c, h - 6, 1), (w / 2, h - 6), (4 + c, h - 6, 1), (4 + c * .5, h - 7 - c * .5), (4, h - 7 - c, 1), (4, h / 2)])
    s.outline(g, 4); s.raw(g, 0xF4F1F6); s.raw(cut(g, move(g, 0, -foot)), 0x8E8498); s.raw(meet(g, box(0, 0, w, h * .36)), 0xFFFFFF, a=.8); q = size(g, 1 - 13 / w, w / 2, h / 2 - foot / 2, 1 - (13 + foot) / h); s.raw(cut(q, size(q, 1 - 3.4 / w, w / 2, h / 2 - foot / 2, 1 - 3.4 / h)), 0xB9B0C0)
    k = h / 96
    for sx in (0, 1):
        X = lambda v: v if sx == 0 else w - v; y = h / 2 - foot / 2
        for d in (1, -1): s.line([(X(9 * k), y), (X(15 * k), y - d * 11 * k), (X(24 * k), y - d * 13 * k), (X(27 * k), y - d * 6 * k), (X(21 * k), y - d * 5 * k)], 3.4 * k, 0x8E8498, (.6, .5))
        s.raw(star(X(10 * k), y, 6 * k, 2.6 * k), 0x8E8498)
    store(s, w, h, f'Art/Ui/{n}')

def kit():
    board('panel', 160, 10, 21, .8, 4.4); board('dialog', 224, 16, 50, 1.35, 6.4)
    s = Sheet('', 0, 3); g = ogee(3, 2, 93, 92, 11); s.raw(g, DEEP, a=.78); s.raw(cut(g, ogee(4.6, 3.6, 91.4, 90.4, 11)), GOLD_LOW, a=.9); store(s, 96, 96, 'Art/Ui/panel_dark')
    s = Sheet('', 0, 3); g = ogee(3, 3, 93, 93, 9); s.raw(g, INK); s.raw(ogee(4.6, 4.6, 91.4, 91.4, 9), GOLD_LOW); g = ogee(6, 6, 90, 90, 9); s.raw(g, VELVET_LOW); s.raw(cut(g, move(g, 0, 3)), VELVET); [s.raw(star(x, y, 5, 2), GOLD) for x in (13.5, 82.5) for y in (13.5, 82.5)]; store(s, 96, 96, 'Art/Ui/inset')
    s = Sheet('', 0, 3); g = ogee(3, 6, 125, 150, 16); s.outline(g, 4); s.raw(g, GOLD); s.raw(cut(g, move(g, 0, 2)), lite(GOLD, .6)); g = ogee(7, 10, 121, 146, 16); s.outline(g, 1.6); s.raw(g, VELVET); s.raw(box(9, 50, 110, 60), DEEP, a=.55); corner(s, 3, 6, 1, 1, 24, (RUBY, AMBER, TEAL), .9); corner(s, 125, 6, -1, 1, 24, (AMBER, RUBY, VIOLET), .9); store(s, 128, 96, 'Art/Ui/beam')
    s = Sheet('', 0, 3); g = ogee(3, 2, 93, 91, 9); s.outline(g, 3); s.raw(g, 0xFFFFFF); s.raw(cut(g, move(g, 0, -3)), 0x9A90A4); g = ogee(8, 7, 88, 86, 8); s.outline(g, 2); s.raw(g, 0x7C7288); s.raw(cut(g, move(g, 0, 5)), 0x585064); s.raw(cut(g, box(0, 0, 96, 50)), 0x6C6278); store(s, 96, 96, 'Art/Ui/slot')
    key('button', 128, 96, 13, 6); key('button_small', 96, 72, 10, 5)
    s = Sheet('', 0, 3); g = ogee(3, 3, 45, 39, 8); s.outline(g, 3); s.raw(g, 0xF4F1F6); s.raw(cut(g, move(g, 0, -4)), 0x9A90A4); s.raw(meet(g, box(0, 0, 48, 14)), 0xFFFFFF); store(s, 48, 44, 'Art/Ui/seal')   # small tags and numbers
    s = Sheet('', 0, 3); g = box(2, 2, 60, 36, 17); s.raw(box(.5, .5, 63, 39, 19), INK); s.raw(g, GOLD_LOW); s.raw(box(4, 4, 56, 32, 15), DEEP); store(s, 64, 40, 'Art/Ui/bar_frame')
    s = Sheet('', 0, 3); g = box(0, 0, 48, 28, 12); s.raw(g, 0xC6BECC); s.raw(meet(g, box(0, 17, 48, 12)), 0x94899E); s.raw(box(6, 4, 36, 3, 1.5), 0xFFFFFF); store(s, 48, 28, 'Art/Ui/bar_fill', edge=(240, 240, 240))
    s = Sheet('', 0, 3); g = shape([(4, 84, 1), (4, 40), (16, 22), (34, 10), (56, 4), (78, 10), (96, 22), (108, 40), (108, 84, 1)]); s.outline(g, 4); s.raw(g, 0xF4F1F6); g = size(g, .9, 56, 82); s.raw(cut(g, size(g, .97, 56, 84)), 0xA9A0B2); store(s, 112, 80, 'Art/Ui/tab')
    ribbon(); niche(); crest(); cards(); round_()
    with open(os.path.join(ART, 'Art', 'Ui', 'borders.txt'), 'w') as f: f.writelines(f"{k} {' '.join(map(str, v))}\n" for k, v in BORD.items())

def niche():
    """A wide church window in grey glass; the summoning stones stand in it."""
    w, h = 420, 232; s = Sheet('', 0, 4); r = random.Random(6); g = shape([(10, h - 6, 1), (10, 130), (90, 62), (w / 2, 6, 1), (w - 90, 62), (w - 10, 130), (w - 10, h - 6, 1)]); s.outline(g, 4); s.raw(g, 0xE9E2EC); s.raw(cut(g, move(g, 0, -4)), 0x9A90A4); i = size(g, .945, w / 2, h - 10); s.outline(i, 2); s.raw(i, INK); cx, cy = w / 2, 132
    with s.clip(size(i, .985, w / 2, h - 12)):
        for a, b, n, o in ((0, 84, 1, 0), (90, 118, 24, 0), (124, 172, 18, .5), (178, 260, 18, 0)):
            if n == 1: s.raw(disc(cx, cy, b), 0x8C829A); s.raw(disc(cx, cy, 66), 0xA79DB4); continue
            for j in range(n): t0, t1 = (j + o) * 2 * math.pi / n + 2 / a, (j + 1 + o) * 2 * math.pi / n - 2 / a; v = r.uniform(70, 150) if a > 100 else r.uniform(150, 215); s.raw(poly([(cx + R * math.cos(T), cy + R * math.sin(T)) for R, T in ((a, t0), (b, t0), (b * 1.01, (t0 + t1) / 2), (b, t1), (a, t1))]), (v, v * .95, v * 1.04))
    for d in (-1, 1): q = ribbon_([(cx + d * v[0], v[1]) for v in spiral(178, 206, 22, 1.4, math.pi, 1)], 6); s.outline(q, 2.4); s.raw(q, 0xFFFFFF)
    q = ogee(130, h - 26, w - 130, h - 2, 7); s.outline(q, 3); s.raw(q, 0xE9E2EC); s.raw(cut(q, move(q, 0, -6)), 0x9A90A4); store(s, w, h, 'Art/Ui/niche')

def ribbon():
    s = Sheet('', 0, 3.6); w, h = 256, 84
    for sx in (0, 1):
        X = lambda v: v if sx == 0 else w - v; t = shape([(X(8), 18, 1), (X(60), 16, 1), (X(60), 78, 1), (X(8), 80, 1), (X(24), 49, 1)]); s.glass(t, (RUBY, 0x8E2440, AMBER, VIOLET), 7, 4 + sx, 3, sh=False); s.raw(poly([(X(36), 66), (X(62), 66), (X(62), 79)]), INK)
    g = shape([(34, 6, 1), (50, 3), (128, 3), (206, 3), (222, 6, 1), (222, 66, 1), (206, 69), (128, 69), (50, 69), (34, 66, 1)]); s.outline(g, 4); s.raw(g, GOLD); g = size(g, .955, 128, 36, .87); s.outline(g, 1.4); s.raw(g, 0xA82E44); s.raw(meet(g, box(0, 44, w, 40)), 0x8A2340)
    for sx in (0, 1): X = lambda v: v if sx == 0 else w - v; [s.line([(X(42), 36), (X(50), 36 - d * 14), (X(62), 36 - d * 16), (X(66), 36 - d * 8), (X(59), 36 - d * 6)], 3.6, GOLD, (.6, .5)) for d in (1, -1)]
    store(s, w, h, 'Art/Ui/ribbon')

def crest():
    s = Sheet('', 0, 3.4); cx, cy = 88, 36; arms = []
    for d in (-1, 1): arms += [lock([(cx, cy + 6), (cx + d * 28, cy + 14), (cx + d * 56, cy + 2), (cx + d * 82, cy + 10)], 11, .3), lock([(cx, cy), (cx + d * 24, cy - 10), (cx + d * 44, cy - 4)], 9, .3), ribbon_(spiral(cx + d * 34, cy + 22, 9, 1.3, -math.pi / 2, d), 4)]
    s.form(join(*arms), GOLD, sh=(0, -3), hi=(0, 2)); s.form(shape([(cx, 2, 1), (cx + 22, 26), (cx, 66, 1), (cx - 22, 26)]), GOLD, sh=(7, -4)); g = shape([(cx, 10, 1), (cx + 15, 27), (cx, 56, 1), (cx - 15, 27)]); s.outline(g, 2.4); s.raw(g, TEAL); s.raw(poly([(cx, 10), (cx, 32), (cx - 15, 27)]), 0x9BE6D8); s.raw(poly([(cx, 32), (cx + 16, 27), (cx, 56)]), 0x246A70); s.line([(cx, 10), (cx, 56)], 2, ends=(1, 1)); s.line([(cx - 15, 27), (cx, 32), (cx + 15, 27)], 2, ends=(1, 1)); store(s, 176, 72, 'Art/Ui/crest')
def ribbon_(p, w): return ribbon_path(p, lambda t: w * (1 - t * .5))
ribbon_path = __import__('pen').ribbon

def window(m, w=200, h=260):
    """The outline of a champion card: a church window."""
    return shape([(m, h * .2, 1), (w * .2, h * .085 + m * .6), (w / 2, m, 1), (w * .8, h * .085 + m * .6), (w - m, h * .2, 1), (w - m, h * .6), (w - m, h - m - 13, 1), (w * .75, h - m - 7), (w / 2, h - m, 1), (w * .25, h - m - 7), (m, h - m - 13, 1), (m, h * .6)])
def cards():
    w, h = 200, 260; cx, cy = 100, 100; r = random.Random(4); g = window(5); s = Sheet(); s.raw(g, 0x241C2C)
    with s.clip(g):
        for a, b, n, o, lo, hi in ((0, 64, 1, 0, 230, 240), (68, 84, 20, 0, 214, 250), (88, 128, 14, .3, 128, 186), (132, 176, 16, .1, 104, 156), (180, 250, 14, .5, 84, 128)):
            if n == 1: s.raw(disc(cx, cy, b), 0xE8E6EA); s.raw(cut(disc(cx, cy, b), disc(cx + 12, cy - 9, b)), 0xC4C0CA); continue
            for i in range(n): t = [(i + o) * 2 * math.pi / n + 1.6 / a, (i + 1 + o) * 2 * math.pi / n - 1.6 / a]; v = r.uniform(lo, hi); u = [t[0] + 1.2 / b, (t[0] + t[1]) / 2, t[1] - 1.2 / b]; s.raw(poly([(cx + R * math.cos(T), cy + R * math.sin(T)) for R, T in ((a, t[0]), (b, u[0]), (b, u[1]), (b, u[2]), (a, t[1]))]), (v, v, v + 3))
    store(s, w, h, 'Art/Ui/card_back')
    s = Sheet()
    with s.clip(g): s.raw(shape([(-20, 176, 1), (30, 190), (100, 172), (170, 190), (220, 176, 1), (220, 300, 1), (-20, 300, 1)]), 0x1E1430, a=.86); s.line([(-10, 178), (30, 190), (100, 172), (170, 190), (210, 178)], 3, GOLD, (1, 1), a=.85)
    store(s, w, h, 'Art/Ui/card_foot')
    s = Sheet('', 0, 2.6); o, i = window(4), window(13); b = cut(o, i); s.raw(cut(window(1.6), window(15.6)), INK); s.raw(b, 0xF6F3F8); s.raw(cut(b, move(o, 0, -3)), 0xA79DB2); s.raw(cut(b, move(b, 3, 0)), 0xFFFFFF)
    for d in (-1, 1): p = [(cx + d * 86, 74), (cx + d * 70, 46), (cx + d * 44, 40), (cx + d * 40, 54), (cx + d * 52, 56)]; s.outline(ribbon_(p, 5), 2); s.raw(ribbon_(p, 5), 0xE6E0EA)
    for y, k in ((9, 1), (h - 9, 1.1)): q = shape([(cx, y - 11 * k, 1), (cx + 9 * k, y), (cx, y + 11 * k, 1), (cx - 9 * k, y)]); s.outline(q, 2.4); s.raw(q, 0xFFFFFF); s.raw(size(q, .5, cx, y), 0xA79DB2)
    store(s, w, h, 'Art/Ui/card_rim')
    s = Sheet()
    with s.clip(ogee(2, 2, 94, 94, 8)): s.raw(box(0, 73, 96, 25), 0x1E1430, a=.84); s.raw(box(0, 71, 96, 2), GOLD, a=.8)
    store(s, 96, 96, 'Art/Ui/tile_foot')

def round_():
    s = Sheet('', 0, 3); s.raw(disc(80, 80, 78), INK); s.raw(disc(80, 80, 75), 0xF6F3F8); s.raw(cut(disc(80, 80, 75), disc(80, 76, 75)), 0xA79DB2); s.raw(disc(80, 80, 66), INK); s.raw(disc(80, 80, 63.5), 0x4A3F5C)
    for i in range(12): a, b = (i + .07) * math.pi / 6, (i + .93) * math.pi / 6; s.raw(poly([(80 + R * math.cos(T), 80 + R * math.sin(T)) for R, T in ((48, a), (62, a), (62.6, (a + b) / 2), (62, b), (48, b))]), (0x7D7290, 0x6A5F7E)[i % 2])
    s.raw(disc(80, 80, 45), 0x33294A)
    for i in range(4): x, y = 80 + 70 * math.cos(i * math.pi / 2), 80 + 70 * math.sin(i * math.pi / 2); s.raw(star(x, y, 12, 6), INK); s.raw(star(x, y, 8.6, 4), 0xFFFFFF)
    store(s, 160, 160, 'Art/Ui/ring')
    s = Sheet(); s.raw(disc(32, 32, 31), INK); s.raw(disc(32, 32, 29), GOLD); s.raw(cut(disc(32, 32, 29), disc(32, 30, 29)), GOLD_LOW); s.raw(disc(32, 32, 24.5), INK); s.raw(disc(32, 32, 23), VELVET_LOW); s.raw(cut(disc(32, 32, 23), disc(35, 29, 23)), DEEP); store(s, 64, 64, 'Art/Ui/gem')

def letters(text, size_, small, gap):
    f = skia.Typeface.MakeFromFile(os.path.join(os.path.dirname(__file__), 'fonts', 'Metamorphous.ttf')); x, out = 0, []
    for ch in text: q = skia.Font(f, size_ if ch.isupper() else small); g = q.textToGlyphs(ch)[0]; p = q.getPath(g); b = p.getBounds(); out.append((ch, move(p, x - b.left(), 0))); x += b.width() + gap
    return out
def logo():
    """The name as a row of windows: gold lead, glass inside the letters, a moon behind."""
    s = Sheet('', 0, 7); L = letters('X-HeroS', 330, 300, 16); X, Y = 60, 275; cols = {'X': (RUBY, 0xE8602C, AMBER), '-': (GOLD,), 'H': (AMBER, 0xF6C445, 0xE8602C), 'e': (TEAL, 0x7FD6C0, SKY), 'r': (SKY, 0x5C6FD8, 0x8FD0F0), 'o': (VIOLET, 0xB07BEA, ROSE), 'S': (ROSE, RUBY, VIOLET)}
    allp = join(*[move(p, X, Y) for _, p in L]); b = allp.getBounds(); w = int(b.right() + 60) // 4 * 4; s.outline(allp, 27); s.outline(allp, 18, GOLD_LOW); s.outline(move(allp, 0, -2), 14, GOLD); s.outline(allp, 6)
    for i, (ch, p) in enumerate(L): s.glass(move(p, X, Y), cols[ch], 26 if ch != '-' else 3, 11 + i, 4, ink=0, sh=False); q = move(p, X, Y); s.raw(cut(q, move(q, -5, 6)), 0xFFF8E4, a=.55); s.raw(cut(q, move(q, 6, -7)), 0x2A1040, a=.34)
    for d, x in ((-1, b.left() - 6), (1, b.right() + 6)):
        p = [(x, 262), (x + d * 24, 292), (w / 2 + d * w * .3, 312), (w / 2 + d * w * .16, 300), (w / 2 + d * 40, 308)]; q = spiral(x + d * 16, 236, 24, 1.5, math.pi / 2, -d); [s.outline(ribbon_(v, 9), 6) for v in (p, q)]; [s.raw(ribbon_(v, 9), GOLD) for v in (p, q)]
    s.form(star(w / 2, 306, 26, 9), GOLD, sh=(5, -4), ink=6); store(s, w, 340, 'Art/Ui/logo', ss=2); print('logo', w, 340)

def pointer():
    """The mouse pointer: a gilded leaf blade with a glass heart. Its tip lies at 14, 10 of 128."""
    s = Sheet('', 0, 7); b = shape([(14, 10, 1), (50, 26), (96, 50, 1), (66, 60), (58, 92, 1), (30, 56)]); s.form(b, 0xF2E3BC, sh=(-9, -9), hi=None); s.form(tube([(60, 58), (78, 80), (104, 100)], (17, 13, 8)), GOLD, sh=(-3, -4), hi=None); s.form(disc(106, 102, 9), RUBY, ink=5, sh=(-2, -3), hi=None)
    s.line([(26, 20), (44, 38), (58, 54)], 5, GOLD, ends=(.3, .8)); store(s, 128, 128, 'Art/Ui/cursor', ss=3)
    g = Sheet('', 0, 0); g.raw(shape([(48, 26, 1), (62, 48), (48, 74, 1), (34, 48)]), 0xFFFFFF); g.raw(shape([(48, 30, 1), (56, 48), (48, 66, 1), (46, 46)]), 0xD8CDE8); store(g, 96, 96, 'Art/Ui/cursor_gem', ss=3)

def appicon():
    """The hero's head in a rose window."""
    import heroes, body
    s = Sheet('', -900, 10); w = 1024; s.raw(box(0, 0, w, w), 0x241A3C); c = 512
    for a, b, n, o in ((250, 330, 12, 0), (345, 440, 16, .5), (455, 560, 20, 0), (575, 760, 20, .5)):
        for i in range(n): t0, t1 = (i + o) * 2 * math.pi / n + 7 / a, (i + 1 + o) * 2 * math.pi / n - 7 / a; k = (i * 5 + n) % 6; s.raw(poly([(c + R * math.cos(T), c + R * math.sin(T)) for R, T in ((a, t0), (b, t0), (b * 1.01, (t0 + t1) / 2), (b, t1), (a, t1))]), mix(((AMBER, RUBY, 0xE8602C, VIOLET, 0xF6C445, ROSE))[k], 0x241A3C, min(.5, (a - 250) / 700)))
    s.raw(disc(c, c, 236), 0xFFE9B8); s.raw(cut(disc(c, c, 236), disc(c + 40, c - 30, 236)), 0xF0C070)
    from PIL import Image; import json; p = Image.open(os.path.join(ART, 'Art', 'Portraits', 'alper.png')).convert('RGBA'); store(s, w, w, 'Art/Ui/appicon', ss=1); im = Image.open(os.path.join(ART, 'Art', 'Ui', 'appicon.png')).convert('RGB'); q = p.resize((1010, 1313), Image.LANCZOS); im.paste(q, (7, 40), q); im.save(os.path.join(ART, 'Art', 'Ui', 'appicon.png'))

if __name__ == '__main__':
    if sys.argv[1:]: [globals()[n]() for n in sys.argv[1:]]
    else: kit(); logo(); pointer(); appicon()
