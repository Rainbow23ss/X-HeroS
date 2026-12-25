"""The places: gothic glass and crooked ink, painted on loose sheets (sky, cloud, far, mid, glow, ground, front) of 2400 x 1200 points.
python tools/ink/scenes.py [name ...]   A sheet covers 24 x 12 units; the ground line of the fight lies at y = 905."""
import os, sys
sys.path.insert(0, os.path.dirname(__file__)); from pen import *
import numpy as np
from PIL import Image
OUT = os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', 'Resources', 'Scenes'); W, H, FLOOR = 2400, 1200, 905
def flo(x, z): k = 19 / (19 + z); return 1200 + x * 100 * k, 530 + 375 * k            # a point of the floor: x to the side, z into the picture
def wash(c, t, to=(255, 240, 220)): return mix(c, to, t)

class Loose(Sheet):
    """Forms give nothing back here, so several can stand in one line joined by 'or'."""
    def form(s, *a, **k): Sheet.form(s, *a, **k)
    def glass(s, *a, **k): Sheet.glass(s, *a, **k)
class Scene:
    def __init__(s, name): s.name = name; s.r = random.Random(name); s.sheets = {n: Loose(n, 0, 5) for n in ('sky', 'cloud', 'far', 'mid', 'ground', 'front')}; s.lights = []
    def __getattr__(s, n): return s.__dict__['sheets'][n]
    def light(s, x, y, r, c, a=.8): s.lights.append((x, y, r, rgb(c), a)); return s

    # ---- sky: panes of glass around the moon
    def heaven(s, cx, cy, cols, moon, R=150, lead=None, n=30, face=None):
        q = s.sky; lead = lead or dark(cols[-1], .5); q.raw(box(0, 0, W, H), lead); rings = [R, R * 1.7, R * 2.7, R * 4.1, R * 6, R * 8.6, R * 12, R * 17]; r = s.r
        for i in range(len(rings) - 1):
            m = n if i > 1 else n // 2; off = r.random()
            for j in range(m):
                a, b = (j + off) * 360 / m, (j + 1 + off) * 360 / m; v = 4.5 / rings[i] * 57; w = 4.5 / rings[i + 1] * 57; mid = r.uniform(-.06, .06) * rings[i + 1]; p = [rot((rings[i] + 4, 0), a + v), rot((rings[i] + 4, 0), b - v), rot((rings[i + 1] + mid - 4, 0), b - w), rot((rings[i + 1] - mid * .4 - 4, 0), a + w)]
                x, y = sum(k[0] for k in p) / 4 + cx, sum(k[1] for k in p) / 4 + cy
                if x < -300 or x > W + 300 or y < -300 or y > H + 200: continue
                t = max(0, min(.999, math.hypot(x - cx, (y - cy) * 1.2) / 1500)) * (len(cols) - 1); c = mix(cols[int(t)], cols[int(t) + 1], t - int(t)); c = mix(c, moon, max(0, .28 - i * .09)); c = mix(c, (255, 244, 224) if r.random() < .5 else (20, 10, 50), r.uniform(0, .085)); g = poly([(k[0] + cx, k[1] + cy) for k in p]); q.raw(g, c)
        q.raw(disc(cx, cy, R + 5), lead); q.raw(disc(cx, cy, R - 5), moon); q.raw(cut(disc(cx, cy, R - 5), disc(cx + R * .24, cy - R * .16, R * .98)), dark(moon, .22))
        if face: face(q, cx, cy, R)
        return s
    def clouds(s, y, c, n=5, k=1.0, a=.85):
        for i in range(n):
            x = W * (i + s.r.uniform(.1, .9)) / n; yy = y + s.r.uniform(-90, 90); w = s.r.uniform(150, 260) * k; puffs = [(-.62, -8, 40), (-.2, -34, 62), (.28, -20, 50), (.68, -4, 32)]; flip = s.r.choice((1, -1))
            for o in (-W, 0, W):
                if x + o + w * 1.6 < 0 or x + o - w * 1.6 > W: continue
                X = x + o; base = shape([(X - w * 1.25, yy + 20 * k, 1), (X - w * .7, yy - 6 * k), (X, yy - 14 * k), (X + w * .7, yy - 4 * k), (X + w * 1.3, yy + 18 * k, 1), (X + w * .5, yy + 32 * k), (X - w * .5, yy + 32 * k)]); f = join(base, *[disc(X + flip * v * w, yy + h * k, R * k) for v, h, R in puffs])
                s.cloud.raw(f, c, a=a); s.cloud.raw(cut(f, move(f, 0, -13 * k)), dark(c, .3), a=a * .8); s.cloud.raw(cut(f, move(f, 4, 6)), lite(c, .35), a=a)
                for v, h, R in puffs[:3]: s.cloud.line([(q[0], q[1]) for q in spiral(X + flip * v * w, yy + h * k, R * k * .74, 1.35, math.pi * (.75 if v < 0 else .25), 1 if v < 0 else -1)], 6 * k, dark(c, .5), a=a, ends=(.2, .6))
        return s

    # ---- crooked things
    def hill(s, q, pts, c, sh=(24, 26), ink=5, h=.25): q.form(shape([(-60, H + 80, 1), (-60, pts[0][1], 1)] + pts + [(W + 60, pts[-1][1], 1), (W + 60, H + 80, 1)]), c, ink=ink, sh=None, hi=(0, 7), h=h)
    def tower(s, q, x, y, w, h, c, lean=0, roof=None, lit=0xFFC65A, win=1, roofh=1.0, ink=5):
        """A tower that forgot what straight means: narrow waist, bent hat."""
        roof = roof or dark(c, .35); t = y - h; L = lean * h * .2; q.form(shape([(x - w * .5, y, 1), (x - w * .36 + L * .3, y - h * .5), (x - w * .5 + L, t, 1), (x + w * .5 + L, t, 1), (x + w * .36 + L * .3, y - h * .5), (x + w * .5, y, 1)]), c, ink=ink, sh=(w * .22, -3), hi=(3, 3)); R = h * .52 * roofh
        q.form(shape([(x - w * .72 + L, t + 6, 1), (x - w * .3 + L * 1.3, t - R * .42), (x + L * 1.7 + lean * R * .5, t - R, 1), (x + w * .34 + L * 1.3, t - R * .4), (x + w * .74 + L, t + 6, 1), (x + L, t + 16)]), roof, ink=ink, sh=(w * .3, -4), hi=(3, 3)); tip = (x + L * 1.7 + lean * R * .5, t - R)
        q.line(spiral(tip[0] + (15 if lean >= 0 else -15), tip[1] - 2, 15, 1.2, math.pi if lean >= 0 else 0, 1 if lean >= 0 else -1), 6, INK, (.9, .4))
        for i in range(3 if h > 260 else 2): yy = t + h * (.2 + .26 * i); q.line([(x - w * .3 + L * (1 - .3 * i), yy + 20), (x - w * .1 + L * (1 - .3 * i), yy + 24)], 4)
        if win: s.window(q, x + L * .72, t + h * .3, w * .3, w * .56, lit); s.light(x + L * .72, t + h * .18, w * 1.0, lit, .5)
        return tip
    def window(s, q, x, y, w, h, c, bars=True):
        g = shape([(x - w / 2, y, 1), (x - w / 2, y - h * .5), (x, y - h, 1), (x + w / 2, y - h * .5), (x + w / 2, y, 1)]); q.form(g, c, ink=5, sh=(w * .16, -3), hi=None)
        if bars: q.line([(x, y - h), (x, y)], 4, ends=(1, 1)); q.line([(x - w / 2, y - h * .45), (x + w / 2, y - h * .45)], 4, ends=(1, 1))
    def arch(s, q, x, y, w, h, stone, glass, seed=1, n=22, ink=6, rosec=None):
        """A tall church window: stone frame, tracery, coloured panes."""
        def a(k, d=0): return shape([(x - w / 2 * k, y - d, 1), (x - w / 2 * k, y - h * .55), (x, y - h * (1 - (1 - k) * .5) , 1), (x + w / 2 * k, y - h * .55), (x + w / 2 * k, y - d, 1)])
        q.form(a(1), stone, ink=ink, sh=(16, -7)); q.glass(a(.78, 14), glass, n, seed, 6, ink=5); q.line([(x, y - h * .62), (x, y - 14)], 9, ends=(1, 1)); q.line([(x - w * .39, y - h * .48), (x, y - h * .6), (x + w * .39, y - h * .48)], 7, ends=(1, 1))
        r = w * .15; q.form(disc(x, y - h * .74, r + 7), stone, ink=5, sh=None); [q.raw(poly([(x, y - h * .74), *[(x + r * math.sin(b), y - h * .74 - r * math.cos(b)) for b in (i * math.pi / 4 + .09, i * math.pi / 4 + .69)]]), glass[i % len(glass)]) for i in range(8)]
    def tree(s, q, x, y, h, seed, c, lean=0, leaves=None, ink=5, w=.13):
        """A bare tree whose branches curl up like iron."""
        r = random.Random(seed); parts, ends = [], []
        def limb(x, y, a, L, w, d):
            e = [(x, y)]; b = a
            for i in range(3): b += r.uniform(-24, 24); u = rot((L / 3, 0), b); e.append((e[-1][0] + u[0], e[-1][1] + u[1]))
            parts.append(ribbon(e, lambda t: w * (1 - t * .5)))
            if d == 0:
                k = 1 if math.cos(math.radians(b)) > 0 else -1; R = L * .34; n = rot((0, -k * R), b); cx, cy = e[-1][0] + n[0], e[-1][1] + n[1]; a0 = math.atan2(e[-1][1] - cy, e[-1][0] - cx); parts.append(ribbon(spiral(cx, cy, R, 1.25, a0, -k), lambda t: w * .5 * (1 - t * .6))); ends.append(e[-1]); return
            for i in range(2 if d < 3 else 3): limb(e[-1][0], e[-1][1], b + (i - (.5 if d < 3 else 1)) * r.uniform(44, 64), L * r.uniform(.6, .78), w * .55, d - 1)
        limb(x, y, -90 + lean, h * .42, h * w, 3); root = shape([(x - h * .16, y + 12, 1), (x - h * .05, y - h * .08), (x, y - h * .2), (x + h * .05, y - h * .08), (x + h * .17, y + 12, 1), (x + h * .05, y - 2), (x - h * .04, y)]); q.form(join(root, *parts), c, ink=ink, sh=(6, -4), hi=(3, 3), h=.22)
        if leaves: [q.form(lock([(ex, ey), (ex + r.uniform(-14, 14), ey + 18), (ex + r.uniform(-20, 20), ey + 40)], 22, .4), r.choice(leaves), ink=3, sh=None, hi=None) for ex, ey in ends for _ in range(2)]
    def lamp(s, q, x, y, h, c, side=1, k=1.0):
        """A lantern on a bent pole."""
        p = [(x, y), (x - side * 14 * k, y - h * .5), (x, y - h * .9), (x + side * 46 * k, y - h), (x + side * 84 * k, y - h * .9)]; q.outline(ribbon(p, lambda t: 13 * k * (1 - t * .5)), 5); q.raw(ribbon(p, lambda t: 13 * k * (1 - t * .5)), 0x3A2F48); q.line([(v[0], v[1]) for v in spiral(x + side * 20 * k, y - h * .8, 24 * k, 1.3, -math.pi / 2, side)], 8 * k, INK, (.9, .4)); lx, ly = x + side * 84 * k, y - h * .9; q.form(poly([(lx - 17 * k, ly + 16 * k), (lx + 17 * k, ly + 16 * k), (lx + 24 * k, ly + 60 * k), (lx - 24 * k, ly + 60 * k)]), c, ink=5, sh=(6, -4), hi=None); q.form(shape([(lx - 28 * k, ly + 18 * k, 1), (lx, ly - 14 * k, 1), (lx + 28 * k, ly + 18 * k, 1)]), 0x3A2F48, ink=4, sh=None); q.line([(lx, ly + 16 * k), (lx, ly + 60 * k)], 4, ends=(1, 1)); q.form(box(lx - 28 * k, ly + 58 * k, 56 * k, 10 * k, 3), 0x3A2F48, ink=4, sh=None, hi=None); s.light(lx, ly + 40 * k, 210 * k, c, .85)
    def spikes(s, q, x, y, n, w, h, c, seed=1, ink=5, up=True):
        r = random.Random(seed)
        for i in range(n): u = (i + .5) / n * 2 - 1; hh = h * (1 - abs(u) * .6) * r.uniform(.7, 1.15) * (1 if up else -1); X = x + u * w; ww = w / n * 1.3; L = u * w * .3; g = poly([(X - ww, y), (X - ww * .8 + L * .6, y - hh * .7), (X + L, y - hh), (X + ww * .8 + L * .6, y - hh * .72), (X + ww, y)]); q.form(g, c, ink=ink, sh=None, hi=None); q.raw(poly([(X - ww, y), (X - ww * .8 + L * .6, y - hh * .7), (X + L, y - hh), (X - ww * .1 + L * .5, y - hh * .66), (X - ww * .1, y)]), dark(c, .3)); q.line([(X - ww * .1, y), (X - ww * .1 + L * .5, y - hh * .66), (X + L, y - hh)], 3.6)
    def rock(s, q, x, y, w, h, c, seed=1, ink=5):
        r = random.Random(seed); n = 9; p = [(x + w * .5 * -math.cos(math.pi * i / (n - 1)) * r.uniform(.9, 1.1), y - h * math.sin(math.pi * i / (n - 1)) ** .7 * r.uniform(.85, 1.12)) for i in range(n)]; g = poly(p); q.form(g, c, ink=ink, sh=(w * .16, -h * .12), hi=(5, 6)); a = (x + r.uniform(-.1, .15) * w, y - h * .5); [q.line([a, ((a[0] + p[i][0]) / 2, (a[1] + p[i][1]) / 2 + 4), p[i]], 4, ends=(.2, .6)) for i in (2, 4, 6)]
    def column(s, q, x, y, w, h, c, broken=False, ink=5):
        top = y - h; q.form(shape([(x - w * .5, y, 1), (x - w * .4, y - h * .5), (x - w * .45, top, 1)] + ([(x - w * .1, top - 26, 1), (x + w * .1, top + 14, 1), (x + w * .3, top - 14, 1)] if broken else []) + [(x + w * .45, top + (10 if broken else 0), 1), (x + w * .4, y - h * .5), (x + w * .5, y, 1)]), c, ink=ink, sh=(w * .26, -3)); [q.line([(x + v * w, y - 20), (x + v * w * .84, y - h * .5), (x + v * w * .9, top + 34)], 4) for v in (-.2, .06, .28)]; q.form(box(x - w * .68, y - 20, w * 1.36, 26, 5), c, ink=ink, sh=(9, -6))
        if not broken: q.form(shape([(x - w * .78, top - 24, 1), (x + w * .78, top - 24, 1), (x + w * .56, top + 12), (x - w * .56, top + 12)]), c, ink=ink, sh=(9, -7)); [q.line(spiral(x + v * w * .6, top - 4, 17, 1.4, math.pi / 2, v), 5) for v in (-1, 1)]
    def banner(s, q, x, y, w, h, cols, seed=1): p = shape([(x - w / 2, y, 1), (x + w / 2, y, 1), (x + w * .46, y + h * .6), (x + w / 2, y + h, 1), (x, y + h * .82, 1), (x - w / 2, y + h, 1), (x - w * .46, y + h * .6)]); q.glass(p, cols, 12, seed, 5); q.form(box(x - w * .62, y - 9, w * 1.24, 14, 6), 0xC9983E, ink=4, sh=(3, -3))
    def fence(s, q, x0, x1, y, h, c, seed=1):
        r = random.Random(seed); n = max(2, int((x1 - x0) / 46))
        for i in range(n + 1): x = x0 + (x1 - x0) * i / n; hh = h * r.uniform(.8, 1.1); L = r.uniform(-10, 10); q.raw(ribbon([(x, y), (x + L * .4, y - hh * .5), (x + L, y - hh)], lambda t: 9), c); q.raw(shape([(x + L - 11, y - hh + 6, 1), (x + L, y - hh - 34, 1), (x + L + 11, y - hh + 6, 1)]), c)
        for k in (.3, .75): q.raw(ribbon([(x0 - 20, y - h * k), ((x0 + x1) / 2, y - h * k + 8), (x1 + 20, y - h * k)], lambda t: 8), c)
        for i in range(n): x = x0 + (x1 - x0) * (i + .5) / n; q.raw(ribbon(spiral(x, y - h * .52, 17, 1.3, r.random() * 6, r.choice((1, -1))), lambda t: 6 * (1 - t * .5)), c)

    # ---- floor: panes in true perspective, a wavy rim behind
    def floor(s, cols, seam, n=120, seed=3, rim=None, far=6.4, jitter=.9, tufts=None, rosec=None, ink=7):
        q = s.ground; r = random.Random(seed); edge = [(x, flo(0, far)[1] + r.uniform(-9, 9)) for x in range(-60, W + 100, 170)]; base = shape([(-60, H + 40, 1), (-60, edge[0][1], 1)] + edge + [(W + 60, edge[-1][1], 1), (W + 60, H + 40, 1)]); q.outline(base, 8); q.raw(base, seam)
        with q.clip(base):
            for c in cells((-20, -7, 20, far + 1.6), n, seed, jitter):
                cx, cz = sum(p[0] for p in c) / len(c), sum(p[1] for p in c) / len(c); g = []
                for p in c: d = math.hypot(p[0] - cx, p[1] - cz) or 1; k = max(0, 1 - .05 / d); g.append(flo(cx + (p[0] - cx) * k, cz + (p[1] - cz) * k))
                col = r.choice(cols); near = max(0, min(1, (cz + 7) / 14)); col = mix(dark(col, .42), col, .25 + .75 * near); g = poly(g); q.raw(g, col); q.raw(cut(g, move(g, 0, 5)), lite(col, .2)); 
            if rosec:                                                             # a rose laid into the floor
                for R0, R1, m, o in ((0, 1.1, 8, 0), (1.25, 2.6, 16, .5), (2.75, 3.3, 32, 0)):
                    for i in range(m): a = [((R0 + .02) if j in (0, 1) else R1, (i + o + (.04 if j in (0, 3) else .96)) * 2 * math.pi / m) for j in range(4)]; q.raw(poly([flo(v[0] * math.cos(v[1]), .8 + v[0] * math.sin(v[1])) for v in a]), mix(rosec[(i + int(R0)) % len(rosec)], seam, .2))
        if rim: [rim(q, x, y + 6, i) for i, (x, y) in enumerate(edge)]
        if tufts:
            for i in range(tufts[1]): x, y = flo(r.uniform(-13, 13), r.uniform(-6, far)); k = (y - 700) / 200; [q.form(lock([(x + j * 7 * k, y), (x + j * 12 * k, y - 20 * k), (x + j * 20 * k, y - (34 - abs(j) * 6) * k)], 11 * k, .3), tufts[0], ink=3, sh=None, hi=None) for j in (-2, 2, -1, 1, 0)]
        return s

    # ---- dark things close to the eye, in the corners
    def corner(s, c=0x140C1E, kind='branch', seed=1):
        q = s.front; r = random.Random(seed)
        for sd in (-1, 1):
            X = lambda v: W / 2 + sd * (W / 2 - v)
            if kind == 'branch':
                for a, L, y in ((4, 560, 40), (30, 420, 20), (-8, 330, 250)): p = [(X(-30), y), (X(L * .3), y + 40 + a), (X(L * .65), y + 10 + a * 2), (X(L), y + 56 + a * 2)]; q.raw(ribbon(p, lambda t: 40 * (1 - t) ** .8 + 5), c); [q.raw(ribbon(spiral(X(L * v), y + 74 + a * 2, 32, 1.5, -math.pi / 2, sd * w), lambda t: 10 * (1 - t * .6)), c) for v, w in ((.98, 1), (.6, -1))]
            if kind == 'vault':
                p = shape([(X(-40), -40, 1), (X(640), -40, 1), (X(420), 34), (X(230), 120), (X(110), 300), (X(70), 520, 1), (X(-40), 540, 1)]); q.raw(p, c); q.raw(ribbon([(X(640), 0), (X(420), 60), (X(250), 150), (X(135), 320), (X(96), 560)], lambda t: 13), c); [q.raw(ribbon(spiral(X(x), y, R, 1.5, math.pi, -sd), lambda t: 11 * (1 - t * .5)), c) for x, y, R in ((330, 138, 40), (180, 290, 34))]
            if kind == 'spikes': [q.raw(poly([(X(x - 40), -20), (X(x + 40), -20), (X(x + r.uniform(-12, 12)), h)]), c) for x, h in ((20, 330), (90, 220), (160, 270), (240, 130), (330, 180), (420, 80))]
            y = H + 20; q.raw(shape([(X(-40), y, 1), (X(-40), y - 170, 1), (X(120), y - 120), (X(330), y - 74), (X(560), y - 30), (X(700), y, 1)]), c)
            for i in range(9): x = r.uniform(0, 480); h = r.uniform(70, 170) * (1 - x / 700); b = y - 60 - 80 * (1 - x / 500); q.raw(lock([(X(x), b + 40), (X(x + 8), b - h * .5), (X(x + r.uniform(10, 50)), b - h)], 24, .3), c)
            q.raw(ribbon(spiral(X(300), y - 116, 38, 1.6, math.pi / 2, sd), lambda t: 12 * (1 - t * .6)), c); q.raw(ribbon(spiral(X(120), y - 196, 46, 1.6, math.pi / 2, -sd), lambda t: 13 * (1 - t * .6)), c)
        return s

    def save(s):
        os.makedirs(OUT, exist_ok=True)
        for n, q in s.sheets.items():
            if not q.ops: continue
            k = .5 if n in ('cloud',) else 2048 / W; im = picture([q], W, H, k).toarray(colorType=skia.kRGBA_8888_ColorType).astype(np.float32); h = im.shape[0] // 4 * 4; im = im[:h]; a = im[..., 3:4]; im[..., :3] = np.where(a > 0, im[..., :3] * 255 / np.maximum(a, 1), np.array(INK, np.float32)); im = Image.fromarray(im.clip(0, 255).astype(np.uint8)); (im.convert('RGB') if n == 'sky' else im).save(os.path.join(OUT, f'{s.name}_{n}.png'))
        w, h = 600, 300; y, x = np.mgrid[0:h, 0:w].astype(np.float32); g = np.zeros((h, w, 3), np.float32)
        for lx, ly, r, c, a in s.lights: d = np.clip(1 - np.hypot(x * 4 - lx, y * 4 - ly) / r, 0, 1)[..., None]; g = np.maximum(g, np.array(c, np.float32) * d * d * a)
        if s.lights: Image.fromarray(np.concatenate([g, np.full((h, w, 1), 255, np.float32)], -1).clip(0, 255).astype(np.uint8)).save(os.path.join(OUT, f'{s.name}_glow.png'))

# ---- the places
def bg_1():                                                                      # Ashen Forge
    s = Scene('bg_1'); s.heaven(1560, 300, [0xF08A4A, 0xC24B3A, 0x7E2F45, 0x4A2246, 0x2E1838], 0xFFD07A, 150).clouds(300, 0x5A2A48, 5, 1.2)
    f = s.far; s.hill(f, [(0, 700), (300, 560), (520, 640), (800, 700), (1100, 640), (1500, 720), (1900, 600), (2200, 660)], 0x5B2A4A); [s.tower(f, x, 720, w, h, 0x6A3350, l, 0x43203E, 0xFFB040, roofh=.7) for x, w, h, l in ((330, 90, 330, -.5), (470, 70, 250, .4), (1960, 100, 380, .5), (2110, 70, 260, -.4))]
    for x, w, h in ((900, 110, 340), (1050, 80, 260)): f.form(shape([(x - w * .6, 740, 1), (x - w * .36, 740 - h * .6), (x - w * .46, 740 - h, 1), (x + w * .46, 740 - h, 1), (x + w * .36, 740 - h * .6), (x + w * .6, 740, 1)]), 0x5E2C46, sh=(24, -4)); f.form(box(x - w * .56, 730 - h, w * 1.12, 26, 6), 0x43203E, sh=(8, -5)); s.light(x, 720 - h, 150, 0xFF8A3A, .9); [f.raw(disc(x + v * 24, 700 - h - i * 54, 34 + i * 12), 0x4A2440, a=.8 - i * .2) for i, v in enumerate((0, .6, 1.8))]
    m = s.mid; hx = 1200; m.form(shape([(760, 850, 1), (780, 560), (720, 470, 1), (1200, 250, 1), (1690, 480, 1), (1620, 560), (1640, 850, 1)]), 0x6D3B52, sh=(40, -10)); m.form(shape([(690, 490, 1), (900, 360), (1190, 190, 1), (1230, 190, 1), (1510, 370), (1720, 500, 1), (1690, 520, 1), (1210, 290, 1), (710, 516, 1)]), 0x3E2140, sh=(10, -8)); m.line(spiral(1240, 168, 30, 1.4, math.pi, 1), 9, INK, (.9, .4))
    for p in ([(800, 640), (1010, 652)], [(1420, 652), (1620, 640)], [(806, 780), (1030, 786)], [(1400, 786), (1626, 780)]): b = ribbon(p, lambda t: 22); m.outline(b, 5); m.raw(b, 0x4A2640)
    for x, y in ((840, 830), (960, 822), (1000, 700), (1450, 826), (1570, 832), (1440, 700), (1060, 480), (1340, 470), (840, 600), (1580, 600)): m.form(poly([(x - 30, y - 12), (x + 30, y - 12), (x + 32, y + 12), (x - 30, y + 12)]), 0x7F4A5E, ink=4, sh=(6, -4))
    for d in (-1, 1): m.line([(1210 + d * (150 + v[0]), 420 + v[1]) for v in spiral(0, 0, 46, 1.6, math.pi if d > 0 else 0, d)], 13, 0x3E2140, (.9, .5)); m.line([(1210 + d * 60, 372), (1210 + d * 190, 470), (1210 + d * 330, 520)], 12, 0x3E2140, (.7, .3))
    m.form(disc(1210, 372, 62), 0x8A5560, sh=(9, -7)); m.raw(disc(1210, 372, 50), INK); [m.raw(poly([(1210 + R * math.sin(T), 372 - R * math.cos(T)) for R, T in ((9, a + .1), (45, a + .06), (46, a + .39), (45, a + .72), (9, a + .68))]), (0xF6A23C, 0xE8602C, 0xFFD36A, 0xC23A30)[i % 4]) for i, a in enumerate(j * math.pi / 4 for j in range(8))]; s.light(1210, 372, 190, 0xFF9A3E, .6)
    s.arch(m, 1210, 860, 300, 430, 0x8A5560, (0xF6A23C, 0xE8602C, 0xFFD36A, 0xC23A30, 0xF08838), 4, 30); s.light(1210, 640, 420, 0xFF7A2E, .75); [s.window(m, x, 700, 90, 150, 0xF6A23C) or s.light(x, 630, 170, 0xFF9A3E, .6) for x in (900, 1520)]
    for x, k in ((560, 1), (1840, -1)): s.lamp(m, x, 850, 330, 0xFFC45A, k)
    [s.rock(m, x, 860, w, h, 0x5A3550, i) for i, (x, w, h) in enumerate(((250, 420, 200), (2200, 460, 230), (60, 260, 330), (2370, 240, 360)))]; m.form(shape([(330, 700, 1), (520, 700, 1), (500, 740), (456, 760), (470, 810, 1), (380, 810, 1), (396, 760), (340, 744)]), 0x5D6078, sh=(14, -8))
    return s.floor((0x7A4654, 0x874F55, 0x6D3E52, 0x915A58), 0x2B1630, 130, rim=None, rosec=(0xE8602C, 0xF6A23C, 0xB03A3A)).corner(0x190B1C, 'vault')

def bg_2():                                                                      # Rimefrost Pass
    s = Scene('bg_2'); s.heaven(760, 290, [0xCFEFF6, 0x93CDE8, 0x5F9AD0, 0x46659F, 0x353F78], 0xF7FBF4, 165).clouds(330, 0xB9DDF0, 5, 1.1, .7)
    f = s.far; [f.form(poly([(x - w, 860), (x - w * .4, 860 - h * .62), (x, 860 - h), (x + w * .34, 860 - h * .55), (x + w, 860)]), 0x7FA6D6, sh=(w * .4, -8)) or f.form(poly([(x - w * .2, 860 - h * .8), (x, 860 - h), (x + w * .17, 860 - h * .78), (x + w * .06, 860 - h * .7), (x - w * .04, 860 - h * .78), (x - w * .12, 860 - h * .7)]), 0xF2FAFC, ink=4, sh=(12, -4)) for x, w, h in ((180, 340, 520), (640, 300, 380), (1180, 380, 470), (1720, 330, 590), (2230, 360, 460))]; [s.tower(f, x, 830, w, h, 0x6E93C8, l, 0x4A66A6, 0xD8F6FF) for x, w, h, l in ((1420, 80, 330, .4), (1530, 100, 420, -.3), (1640, 70, 300, -.5))]
    m = s.mid; s.arch(m, 340, 870, 300, 540, 0x7EA2CF, (0xBEEBF7, 0x7FC4EC, 0x5C8FD8, 0xE4F8FA, 0x8FA6E6), 6, 34); s.light(340, 560, 330, 0x8FE0FA, .5); [s.spikes(m, x, 870, n, w, h, c, i) for i, (x, n, w, h, c) in enumerate(((90, 4, 150, 330, 0x9AD6F2), (640, 5, 170, 210, 0x86C6EC), (1980, 6, 260, 420, 0x9AD6F2), (2330, 4, 160, 520, 0x7DB8E4)))]; s.light(1980, 680, 300, 0xA8F0FF, .45); s.tree(m, 1680, 870, 520, 5, 0x55608F, -6); s.lamp(m, 900, 868, 300, 0xFFE2A0, -1)
    return s.floor((0xA9CDE8, 0xBCDDF0, 0x97BEE0, 0xCFE9F4), 0x4B649C, 110, seed=8).corner(0x1B2450, 'spikes')

def bg_3():                                                                      # Thunder Steppe
    s = Scene('bg_3'); s.heaven(1720, 270, [0xD9C6F0, 0x9A86D2, 0x6B5AB0, 0x453C86, 0x2B2660], 0xFFF2B0, 130).clouds(240, 0x3F3878, 7, 1.5, .92); s.clouds(420, 0x574E98, 5, 1.0, .8)
    f = s.far; s.hill(f, [(0, 680), (400, 610), (800, 690), (1200, 620), (1700, 700), (2100, 620), (2400, 680)], 0x5A4F96); b = [(1180, 150), (1130, 300), (1190, 290), (1110, 450), (1170, 440), (1090, 640)]; f.raw(ribbon([v + (1,) for v in b], lambda t: 16 * (1 - t) + 4), 0xFFF3A6); s.light(1140, 400, 420, 0xCFC0FF, .75); [f.form(poly([(x - 26, 870), (x - 30, 670 - h), (x + 18, 660 - h), (x + 30, 870)]), 0x4A4180, sh=(10, -3)) for x, h in ((980, 120), (1060, 170), (1150, 180), (1230, 140))]
    m = s.mid; s.hill(m, [(0, 800), (300, 760), (700, 830), (1300, 840), (1900, 790), (2400, 750)], 0x4B4584); [m.form(poly([(x - w, 850), (x - w * .86 + l, 850 - h), (x + w * .7 + l, 840 - h), (x + w, 850)]), 0x7A6FB0, sh=(26, -8)) or m.line([(x + v[0] + l * .5, 850 - h * .7 + v[1]) for v in spiral(0, 0, w * .5, 1.7)], 7, 0xFFE27A) or s.light(x + l * .5, 850 - h * .7, w * 2.2, 0xFFE27A, .4) for x, w, h, l in ((260, 76, 400, 24), (470, 56, 270, -18), (1940, 80, 430, -26), (2190, 60, 300, 20))]; m.form(shape([(196, 440, 1), (330, 408), (560, 560, 1), (548, 594, 1), (320, 452), (204, 476, 1)]), 0x8A7FBE, sh=(10, -8)); s.tree(m, 1560, 850, 470, 9, 0x35305E, 16); s.tree(m, 760, 850, 380, 21, 0x35305E, -18)
    return s.floor((0x7F7A5E, 0x8C855F, 0x716E60, 0x98905F), 0x3A3560, 90, seed=5, tufts=(0xD8B954, 60)).corner(0x16123A, 'branch')

def bg_4():                                                                      # Howling Canyon
    s = Scene('bg_4'); s.heaven(1200, 330, [0xF6F0C4, 0xB9E0B4, 0x74BFA8, 0x4A8E95, 0x335C7A], 0xFFF8D8, 150).clouds(360, 0xE4F2D8, 6, 1.1, .7)
    f = s.far; [f.form(shape([(x - w, 880, 1), (x - w * .7, 880 - h * .5), (x - w * .9, 880 - h, 1), (x + w * .8, 860 - h, 1), (x + w * .62, 880 - h * .45), (x + w, 880, 1)]), 0x5FA093, sh=(w * .5, -6)) or [f.line([(x - w * .8, 880 - h * k), (x, 890 - h * k), (x + w * .7, 876 - h * k)], 5, dark(0x5FA093, .5)) for k in (.3, .55, .8)] for x, w, h in ((560, 130, 420), (880, 90, 300), (1530, 110, 360), (1840, 150, 470))]; f.line([(690, 520), (800, 580), (900, 590)], 7); f.line([(970, 580), (1240, 660), (1430, 540)], 8); [f.line([(970 + i * 46, 580 + 76 * math.sin(i / 10 * math.pi) - i * 4), (970 + i * 46, 540 + 80 * math.sin(i / 10 * math.pi) - i * 4)], 4, ends=(1, 1)) for i in range(11)]
    m = s.mid
    for sd in (0, 1): X = lambda v: v if sd == 0 else W - v; m.form(shape([(X(-60), 900, 1), (X(-60), 60, 1), (X(210), 90, 1), (X(300), 190), (X(230), 330), (X(350), 470), (X(290), 620), (X(430), 760), (X(480), 900, 1)]), 0x7A7A66, sh=(34 if sd == 0 else 20, -14)); [m.line([(X(0), y), (X(130), y + 16), (X(250), y - 6)], 6) for y in (240, 380, 540, 690)]; [m.line([(X(20 + v[0] + 120), y + v[1]) for v in spiral(0, 0, 44, 1.8, 0, 1)], 7, 0xBFE8CC) for y in (310, 610)]
    s.lamp(m, 600, 868, 290, 0xD8FFB8, 1); s.tree(m, 1800, 870, 420, 14, 0x4A4A4E, -14, (0x8FD8A0, 0x5FB08A)); [m.form(tube([(x, y), (x + 60, y - 26 * k), (x + 150, y - 10)], (6, 6, 5)), 0xEFE3C6, ink=4, sh=None, hi=None) for x, y, k in ((700, 860, 1), (760, 866, 2))]
    return s.floor((0x9C9A78, 0xA8A582, 0x8E8E74, 0xB4AE86), 0x4A5A5A, 100, seed=12, tufts=(0x7FBF86, 34)).corner(0x17302E, 'branch', 4)

def bg_5():                                                                      # Forgotten Quarry
    s = Scene('bg_5'); s.heaven(560, 280, [0xF2C98A, 0xCB8660, 0x8E5560, 0x57405F, 0x33294E], 0xFFF0C0, 140).clouds(280, 0x8A5E62, 5, 1.0, .8)
    f = s.far; [f.form(poly([(x0, 880), (x0, y), (x1, y - 14), (x1 + 40, 880)]), c, sh=(30, -10)) or [f.line([(x0 + 20, y + d), (x1, y + d - 10)], 5, dark(c, .5)) for d in (50, 110)] for x0, x1, y, c in ((-40, 520, 480, 0x74506A), (420, 900, 590, 0x664862), (1500, 2000, 560, 0x664862), (1900, 2460, 420, 0x74506A))]; f.form(poly([(1206, 890), (1236, 330), (1262, 330), (1300, 890)]), 0x5E4350, sh=(12, -4)); f.form(poly([(1230, 350), (1236, 326), (1600, 400), (1596, 420)]), 0x5E4350, sh=(4, -5)); f.line([(1580, 410), (1584, 560)], 5, ends=(1, 1)); f.form(poly([(1550, 560), (1620, 560), (1606, 620), (1562, 620)]), 0x8C6058, sh=(10, -7))
    for x0, x1, y in ((0, 500, 700), (440, 900, 720), (1520, 1990, 690), (1930, 2400, 560), (1960, 2400, 700)): f.line([(x0, y), ((x0 + x1) / 2, y + 14), (x1, y - 4)], 5, 0x2E2038); [f.line([(x0 + (x1 - x0) * k, y - 100), (x0 + (x1 - x0) * k + 10, y - 4)], 4, 0x2E2038) for k in (.2, .55, .85)]
    s.arch(f, 1000, 880, 250, 440, 0x6E5470, (0xFFC24A, 0xE8803C, 0xB0506A, 0xFFE9B0, 0x8A5CB0), 23, 26); s.light(1000, 640, 330, 0xFFB050, .5); s.tower(f, 800, 880, 84, 420, 0x6E5470, -.4, 0x3A2A4C); s.tower(f, 1420, 880, 78, 330, 0x6E5470, .5, 0x3A2A4C)
    m = s.mid; [s.rock(m, x, 870, w, h, c, i) for i, (x, w, h, c) in enumerate(((150, 560, 430, 0x9A6E5E), (520, 300, 190, 0xA87A64), (2250, 620, 480, 0x9A6E5E), (1860, 300, 200, 0xA87A64)))]; m.form(shape([(80, 700, 1), (110, 590), (190, 540), (270, 590), (300, 700, 1)]), 0x2B1C2C, sh=None); [m.form(poly(p), 0x6A4334, sh=(6, -5)) for p in ([(60, 710), (76, 560), (104, 560), (92, 710)], [(286, 710), (278, 560), (306, 560), (322, 710)], [(56, 572), (52, 536), (330, 530), (330, 566)])]; s.light(190, 640, 200, 0xFFB050, .6); fx, fy = 2230, 610; [m.form(shape([(fx + v - 40, fy - 6, 1), (fx + v, fy - 26), (fx + v + 40, fy - 2, 1), (fx + v, fy + 16)]), 0xFFC24A, ink=6, sh=None, hi=None) or s.light(fx + v, fy, 110, 0xFFC24A, .8) for v in (-80, 80)]; m.line([(fx - 90, fy + 120), (fx, fy + 90), (fx + 100, fy + 126)], 11); m.form(poly([(fx - 20, fy + 10), (fx + 26, fy + 74), (fx - 26, fy + 74)]), 0x86604F, sh=(8, -4)); s.lamp(m, 740, 868, 280, 0xFFC45A, 1); s.lamp(m, 1660, 868, 300, 0xFFC45A, -1)
    m.form(poly([(960, 790), (1140, 790), (1116, 862), (984, 862)]), 0x6A4334, sh=(16, -8)); [m.form(disc(x, 866, 19), 0x5D6078, sh=(5, -4)) for x in (1000, 1100)]; s.spikes(m, 1050, 796, 4, 62, 60, 0xE8B45A, 3)
    return s.floor((0xA8805F, 0xB48A66, 0x99735A, 0xBF9870), 0x4A2F3C, 100, seed=21).corner(0x1E1220, 'spikes', 7)

def bg_6():                                                                      # Sunken Temple
    s = Scene('bg_6'); s.heaven(1200, 200, [0x9ADCD8, 0x56AEC4, 0x347CB0, 0x274F90, 0x1E3268], 0xE4F8EC, 160).clouds(300, 0x7CC8DC, 5, .9, .5)
    f = s.far; [s.column(f, x, 860, 70, h, 0x4E8DB8, b) for x, h, b in ((420, 430, 0), (640, 480, 0), (1000, 330, 1), (1460, 300, 1), (1770, 480, 0), (1990, 430, 0))]; f.form(shape([(330, 380, 1), (520, 330), (730, 360, 1), (730, 396, 1), (330, 420, 1)]), 0x4E8DB8, sh=(8, -8)); f.form(shape([(1700, 360, 1), (1880, 320), (2080, 390, 1), (2080, 424, 1), (1700, 396, 1)]), 0x4E8DB8, sh=(8, -8)); s.arch(f, 1220, 860, 260, 440, 0x5C9CC4, (0x9CF0E4, 0x4FB4DC, 0x3F74D0, 0xE8FFF2, 0x6FD6C0), 9, 26); s.light(1220, 640, 420, 0x7FE8F0, .6)
    m = s.mid; s.column(m, 200, 880, 130, 700, 0x5A8CA8); s.column(m, 2200, 880, 130, 720, 0x5A8CA8); s.column(m, 540, 876, 96, 250, 0x6A9CB2, True)
    for x, y, h, c, sd in ((380, 876, 200, 0xF0806A, 1), (1900, 878, 240, 0xE8689A, 2), (2050, 880, 150, 0xF6B25A, 3), (720, 876, 110, 0xE8689A, 4)): s.tree(m, x, y, h, sd, c, 0, None, 5, .16)
    m.form(shape([(1540, 876, 1), (1530, 800), (1560, 730), (1620, 706), (1680, 730), (1710, 800), (1700, 876, 1)]), 0xC9983E, sh=(22, -10)); m.form(box(1522, 846, 196, 26, 10), 0xC9983E, sh=(7, -6)); m.line([(1590, 720), (1572, 800), (1580, 840)], 5); [m.form(disc(x, y, r), 0xD8FBFF, ink=3.5, sh=(4, -3), hi=None) for x, y, r in ((840, 640, 16), (866, 590, 11), (1420, 560, 14), (1440, 500, 9), (320, 560, 12), (2070, 520, 15))]
    return s.floor((0x4F93A8, 0x5CA3B2, 0x4483A2, 0x6CB4B8), 0x1E3C6A, 130, seed=31, rosec=(0x9CF0E4, 0x4FB4DC, 0xF0B45A)).corner(0x0C1C44, 'vault')

def bg_7():                                                                      # Sun Palace, arena
    s = Scene('bg_7'); s.heaven(1200, 270, [0xFFF3C4, 0xF9D07E, 0xEFA45C, 0xC8745C, 0x8C5068], 0xFFFBE4, 190, face=lambda q, x, y, R: [q.raw(move(turn(poly([(-13, -R * 1.62), (0, -R * 1.98), (13, -R * 1.62)]), a), x, y), 0xFFF3C4) for a in range(0, 360, 15)]).clouds(330, 0xFFE3B0, 5, 1.0, .65)
    f = s.far; f.form(shape([(180, 880, 1), (200, 560, 1), (420, 500), (820, 560, 1), (820, 880, 1)]), 0xD99A62, sh=(30, -9)); f.form(shape([(1580, 880, 1), (1580, 560, 1), (1980, 500), (2200, 560, 1), (2220, 880, 1)]), 0xD99A62, sh=(30, -9)); [s.window(f, x, 760, 66, 130, 0x8C4A56, False) for x in (300, 420, 540, 660, 1740, 1860, 1980, 2100)]; [s.tower(f, x, 880, w, h, 0xE2AA6C, l, 0xB8563E, 0xFFF0B0) for x, w, h, l in ((880, 100, 480, -.2), (1520, 100, 480, .2))]
    m = s.mid; s.arch(m, 1200, 872, 360, 600, 0xF0CC8A, (0xFFE27A, 0xF6A23C, 0xE8602C, 0xFFF6D8, 0xF2C24A), 11, 40); s.light(1200, 560, 460, 0xFFD87A, .5); [s.column(m, x, 878, 110, h, 0xEBC68C) for x, h in ((330, 560), (640, 480), (1760, 480), (2070, 560))]; [s.banner(m, x, 420, 120, 330, (0xC9412E, 0xE8602C, 0xF6C445, 0xA02F36), i) for i, x in enumerate((486, 1916))]; [s.tree(m, x, 878, 300, i + 3, 0x8A5A44, 0, (0x7FA85A, 0x9CBF62)) for i, x in enumerate((130, 2280))]
    return s.floor((0xEBCB94, 0xF2D8A6, 0xE0BC84, 0xF7E2B8), 0x9A6248, 120, seed=41, rosec=(0xE8602C, 0xF6C445, 0xC9412E)).corner(0x4A1F2C, 'vault')

def bg_8():                                                                      # Gloomwood
    def face(q, x, y, R): [q.raw(disc(x + v, y - 18, 17, 25), 0x7A70A8) for v in (-46, 40)]; q.line([(x - 74, y + 34), (x, y + 74), (x + 70, y + 30)], 9, 0x7A70A8); [q.line([(x + v, y + 44 - abs(v) * .1), (x + v + 2, y + 74 - abs(v) * .3)], 5, 0x7A70A8) for v in (-44, -18, 10, 38)]
    s = Scene('bg_8'); s.heaven(1500, 290, [0xBFA8E8, 0x8870C4, 0x5A4A9C, 0x3A3070, 0x231C4C], 0xF6EFD6, 185, face=face).clouds(320, 0x4B3F86, 5, 1.2, .85)
    f = s.far; [s.tree(f, x, 860, h, i + 30, 0x3E3472, l) for i, (x, h, l) in enumerate(((260, 640, 6), (620, 520, -10), (1060, 560, 8), (1840, 600, -8), (2180, 660, 4)))]; s.hill(f, [(0, 800), (600, 780), (1200, 800), (1800, 780), (2400, 790)], 0x352C64); s.tower(f, 1290, 800, 90, 360, 0x4A3F80, .6, 0x2B2452, 0xFFC65A)
    m = s.mid; s.tree(m, 170, 880, 860, 61, 0x2A2246, 8, None, 6, .17); s.tree(m, 2260, 880, 900, 64, 0x2A2246, -8, None, 6, .17); s.lamp(m, 560, 872, 380, 0xFFC45A, 1, 1.15); s.lamp(m, 1840, 872, 340, 0xB07BFF, -1, 1.1)
    for x, k, c in ((420, 1, 0xB07BEA), (480, .6, 0xE87AB0), (1960, 1.1, 0x7FD6E8), (2040, .7, 0xB07BEA), (900, .55, 0x7FD6E8), (1640, .6, 0xE87AB0)): m.form(shape([(x - 14 * k, 880, 1), (x - 9 * k, 820 - 30 * k), (x + 9 * k, 820 - 30 * k), (x + 16 * k, 880, 1)]), 0xE9E0EE, sh=(6, -3)); m.form(shape([(x - 74 * k, 826 - 24 * k, 1), (x - 50 * k, 800 - 70 * k), (x + 4, 790 - 96 * k), (x + 54 * k, 800 - 66 * k), (x + 78 * k, 828 - 22 * k, 1), (x, 838 - 24 * k)]), c, sh=(14, -8)); [m.raw(disc(x + v * k, 800 - w * k, 9 * k), 0xF6EFE0) for v, w in ((-30, 44), (6, 66), (38, 40))]; s.light(x, 800 - 40 * k, 150 * k, c, .55)
    [m.form(shape([(x - 34, 880, 1), (x - 38, 800), (x, 764), (x + 36, 800), (x + 34, 880, 1)]), 0x5C5480, sh=(12, -6)) or m.line([(x - 14, 812), (x + 16, 812)], 5) or m.line([(x, 796), (x, 846)], 5) for x in (740, 1420, 1500)]
    return s.floor((0x4C4580, 0x564E8A, 0x423B74, 0x625896), 0x1C1640, 90, seed=51, tufts=(0x7A6AB8, 50)).corner(0x0C0820, 'branch', 9)

def bg_9():                                                                      # Chimera Pit
    s = Scene('bg_9'); s.heaven(1200, 250, [0xFFB25A, 0xD9583E, 0x923048, 0x571F4A, 0x341640], 0xFFE08A, 140).clouds(260, 0x6E2444, 6, 1.1, .85)
    f = s.far; [f.form(poly([(x - w, 880), (x - w * .5, 880 - h * .6), (x + l, 880 - h), (x + w * .5, 880 - h * .56), (x + w, 880)]), 0x6E2A4C, sh=(w * .4, -8)) for x, w, h, l in ((160, 190, 520, 30), (420, 130, 360, -30), (760, 150, 280, 20), (1640, 150, 300, -20), (1980, 140, 400, 30), (2260, 190, 560, -30))]
    for x in (980, 1420): f.raw(ribbon([(x, 480), (x + 14, 640), (x - 6, 880)], lambda t: 46 + 20 * t), 0xFF9A3A); f.raw(ribbon([(x + 6, 480), (x + 18, 640), (x, 880)], lambda t: 16 + 10 * t), 0xFFE08A); s.light(x, 700, 260, 0xFF7A2E, .8)
    m = s.mid; ribs = lambda sd: [m.form(tube([(W / 2 + sd * (760 + i * 150), 890), (W / 2 + sd * (900 + i * 130), 560 - i * 40), (W / 2 + sd * (740 + i * 120), 300 - i * 50), (W / 2 + sd * (560 + i * 130), 250 - i * 40)], (62, 52, 38, 10)), 0xE6D2B0, sh=(14, -9)) for i in range(3)]; ribs(-1); ribs(1); m.form(shape([(1040, 876, 1), (1010, 780), (1060, 690), (1180, 650), (1300, 690), (1350, 780), (1330, 830, 1), (1290, 826), (1286, 876, 1)]), 0xE6D2B0, sh=(30, -12)); [m.form(shape([(x - 40, 770), (x, 730), (x + 38, 766), (x + 20, 806), (x - 26, 806)]), 0x3A1430, sh=None, hi=None) or s.light(x, 770, 90, 0xFF7A2E, .8) for x in (1120, 1250)]; m.form(poly([(1184, 800), (1206, 846), (1164, 846)]), 0x3A1430, ink=4, sh=None, hi=None); [m.line([(x, 850), (x + 2, 876)], 6, ends=(1, 1)) for x in (1080, 1120, 1160, 1200, 1240)]; horn_ = lambda pts: m.form(tube(pts, (54, 40, 8)), 0xC9A878, sh=(10, -7)); horn_([(1050, 700), (920, 640), (900, 520)]); horn_([(1310, 700), (1440, 640), (1460, 520)])
    s.lamp(m, 640, 872, 300, 0xFF9A4A, -1); s.lamp(m, 1770, 872, 300, 0xFF9A4A, 1)
    return s.floor((0x8A3F4E, 0x974A50, 0x7A364C, 0xA5564E), 0x3A1238, 110, seed=61, rosec=(0xFF9A3A, 0xC23A30, 0xFFD36A)).corner(0x1C0820, 'spikes', 3)

def bg_10():                                                                     # Gate of the Void
    s = Scene('bg_10'); s.heaven(1200, 420, [0xE8C8FF, 0xA86BE0, 0x5E3BA8, 0x2E2266, 0x161238], 0x1A1030, 210, n=36, lead=0x120A2A); [s.sky.raw(star(s.r.uniform(0, W), s.r.uniform(0, 760), k * 3.4, k), 0xF6E8FF, a=.9) for k in [s.r.uniform(2, 5) for _ in range(70)]]; s.clouds(300, 0x3A2A70, 5, 1.1, .7)
    f = s.far; [f.form(shape([(x - w, y, 1), (x - w * .5, y + w * .5), (x, y + w * .9, 1), (x + w * .5, y + w * .44), (x + w, y - 6, 1), (x, y - 20)]), 0x4E3C88, sh=(24, -8)) or s.tower(f, x, y - 8, w * .5, w * 1.5, 0x5B4798, l, 0x2F2460, 0xD9A8FF) for x, y, w, l in ((330, 560, 130, .5), (690, 420, 80, -.4), (1720, 400, 86, .5), (2070, 580, 140, -.5))]
    m = s.mid
    for sd in (-1, 1): X = lambda v: 1200 + sd * v; m.form(shape([(X(330), 880, 1), (X(320), 560), (X(250), 330), (X(110), 170), (X(0), 90, 1), (X(0), 176, 1), (X(80), 240), (X(180), 370), (X(230), 570), (X(226), 880, 1)]), 0x5E4A96, sh=(20, -10)); [m.form(shape([(X(v), y, 1), (X(v + 60), y - 50), (X(v + 64), y - 120, 1), (X(v + 100), y - 40), (X(v + 40), y + 40, 1)]), 0x47367A, sh=(8, -7)) for v, y in ((322, 540), (240, 320), (110, 180))]; m.line([(X(v[0] + 276), v[1] + 700) for v in spiral(0, 0, 40, 1.7)], 8, 0xD9A8FF); m.line([(X(v[0] + 268), v[1] + 500) for v in spiral(0, 0, 30, 1.7)], 7, 0xD9A8FF); s.lamp(m, 1200 + sd * 560, 876, 330, 0xC98AFF, -sd)
    s.light(1200, 470, 560, 0xA05CF0, .75); [s.spikes(m, x, 880, 5, 170, h, 0x8A5CD8, i) for i, (x, h) in enumerate(((180, 330), (2220, 350), (900, 90), (1500, 90)))]; [s.light(x, 740, 260, 0xB07BFF, .5) for x in (180, 2220)]; m.form(star(1200, 96, 60, 20), 0xF2D8FF, sh=(8, -7)); s.light(1200, 96, 160, 0xF2D8FF, .8)
    return s.floor((0x4A3A84, 0x55448F, 0x3E3076, 0x6250A0), 0x150E34, 130, seed=71, rosec=(0xB07BFF, 0x6A4FD0, 0xF2D8FF)).corner(0x0A0620, 'vault')

def bg_tower():                                                                  # Endless Tower: a hall of windows
    s = Scene('bg_tower'); s.sky.raw(box(0, 0, W, H), 0x3E3560); r = s.r
    for y in range(0, 900, 74): [s.sky.raw(box(x + 3 + (52 if y // 74 % 2 else 0), y + 3, 98, 68, 8), mix(mix(0x5A4E80, 0x3A3260, y / 1000), (255, 240, 220), r.uniform(0, .06))) for x in range(-104, W, 104)]
    f = s.far; [s.arch(f, x, 850, 300, 640, 0x7A6C9E, c, i + 3, 34) or s.light(x, 540, 360, l, .5) for i, (x, c, l) in enumerate(((420, (0x7FC4EC, 0x5C8FD8, 0xBEEBF7, 0x8E7BE0), 0x8FC8FF), (1200, (0xFFE27A, 0xF6A23C, 0xE8602C, 0xFFF6D8), 0xFFD87A), (1980, (0xB07BEA, 0xE87AB0, 0x7A5AC8, 0xF0C8F0), 0xD09AFF)))]
    m = s.mid; [s.column(m, x, 880, 130, 760, 0x8677A6) for x in (110, 810, 1590, 2290)]; [m.form(shape([(a, 110, 1), (a + (b - a) * .2, 40), ((a + b) / 2, -10), (b - (b - a) * .2, 40), (b, 110, 1), (b, -60, 1), (a, -60, 1)]), 0x5D5082, sh=None) for a, b in ((110, 810), (810, 1590), (1590, 2290))]; [m.line([(x, -10), (x, 210)], 7, ends=(1, 1)) or m.form(shape([(x - 110, 236), (x, 200), (x + 110, 236), (x + 84, 262), (x - 84, 262)]), 0xC9983E, sh=(8, -6)) or [m.form(box(x + v - 7, 190, 14, 40, 4), 0xF6EFDC, ink=4, sh=(4, -2), hi=None) or m.form(shape([(x + v - 9, 184), (x + v, 150, 1), (x + v + 9, 184), (x + v, 192)]), 0xFFC24A, ink=4, sh=None, hi=None) or s.light(x + v, 176, 130, 0xFFC45A, .7) for v in (-84, -28, 28, 84)] for x in (640, 1760)]
    return s.floor((0x8C7EA8, 0x9A8CB4, 0x7C6E9C, 0xA99AC0), 0x352B58, 140, seed=81, rosec=(0xF6C445, 0xB07BEA, 0x7FC4EC)).corner(0x150E26, 'vault')

def bg_menu():                                                                   # The camp under the great moon
    s = Scene('bg_menu'); s.heaven(1290, 330, [0xF7D9C0, 0xD79AB8, 0x8E6DB8, 0x54509C, 0x322F6C], 0xFFF4D6, 215).clouds(300, 0x6E5AA4, 6, 1.2, .8)
    f = s.far; s.hill(f, [(0, 700), (380, 640), (760, 720), (1300, 760), (1800, 690), (2400, 640)], 0x5D4E94); [s.tower(f, x, y, w, h, 0x6A589E, l, 0x3F3570, 0xFFC65A) for x, y, w, h, l in ((1780, 720, 120, 470, .35), (1900, 710, 90, 340, -.4), (1660, 730, 80, 290, -.5), (2010, 700, 70, 250, .5), (300, 690, 80, 300, .5), (420, 700, 60, 220, -.4))]; f.form(shape([(1700, 740, 1), (1700, 600, 1), (1860, 590, 1), (1940, 600, 1), (1940, 740, 1)]), 0x5F4F94, sh=(16, -6))
    m = s.mid; s.hill(m, [(0, 800), (300, 790), (800, 840), (1500, 850), (2100, 800), (2400, 780)], 0x4A3F7C); s.tree(m, 150, 860, 800, 77, 0x2C2450, 8, (0xE8689A, 0xF29AB8, 0xC94A86), 6, .16); s.tree(m, 2290, 860, 760, 72, 0x2C2450, -10, (0xE8689A, 0xF29AB8, 0xC94A86), 6, .16)
    x = 640; m.form(shape([(x - 230, 866, 1), (x - 120, 640), (x, 500, 1), (x + 130, 640), (x + 240, 866, 1)]), 0xC9604A, sh=(50, -14)); m.glass(shape([(x - 80, 866, 1), (x - 40, 700), (x, 560, 1), (x + 50, 700), (x + 96, 866, 1)]), (0xF6C445, 0xE8602C, 0xFFE9A8, 0xC23A30), 18, 5, 6); s.light(x, 760, 280, 0xFFB050, .7); m.line(spiral(x + 16, 488, 22, 1.3, math.pi, 1), 7, INK, (.9, .4)); s.lamp(m, 960, 870, 330, 0xFFC45A, -1, 1.1); s.lamp(m, 1880, 868, 360, 0xFFC45A, 1, 1.1); s.fence(m, 1960, 2330, 868, 120, 0x2C2450, 3)
    return s.floor((0x6E6298, 0x7A6CA2, 0x615690, 0x887AAC), 0x2A2354, 110, seed=91, rosec=(0xF6C445, 0xE8689A, 0x7FC4EC), tufts=(0x8E7BC0, 26)).corner(0x120C28, 'branch', 5)

def pedestal():
    """A round step with a rose of glass, seen from the front."""
    q = Sheet('p', 0, 6); w, h = 700, 230; c = 0x8A7AA8; q.form(shape([(20, 90, 1), (30, 150), (120, 196), (350, 216), (580, 196), (670, 150), (680, 90, 1)]), c, sh=(30, -14)); q.form(disc(350, 90, 330, 76), 0xA596C0, sh=(20, -9)); q.outline(disc(350, 88, 288, 62), 5); q.raw(disc(350, 88, 288, 62), 0x2A2040)
    for R0, R1, m, o in ((.02, .34, 8, 0), (.38, .72, 16, .5), (.76, .98, 32, 0)):
        for i in range(m): a = [(R0 if j < 2 else R1, (i + o + (.05 if j in (0, 3) else .95)) * 2 * math.pi / m) for j in range(4)]; q.raw(poly([(350 + 288 * v[0] * math.cos(v[1]), 88 + 62 * v[0] * math.sin(v[1])) for v in a]), (0xF6C445, 0xE8689A, 0x7FC4EC, 0xB07BEA)[(i + int(R0 * 9)) % 4])
    [q.line([(v[0] + x, v[1] + y) for v in spiral(0, 0, 17, 1.5, math.pi, 1 if x < 350 else -1)], 5, 0xF0D59A) for x, y in ((120, 156), (210, 176), (490, 176), (580, 156))]; q.line([(270, 188), (350, 194), (430, 188)], 5, 0xF0D59A)
    im = picture([q], w, h, 1).toarray(colorType=skia.kRGBA_8888_ColorType).astype(np.float32); im = np.pad(im, ((0, 232 - h), (0, 0), (0, 0))); a = im[..., 3:4]; im[..., :3] = np.where(a > 0, im[..., :3] * 255 / np.maximum(a, 1), np.array(INK, np.float32)); Image.fromarray(im.clip(0, 255).astype(np.uint8)).save(os.path.join(OUT, 'pedestal.png'))

NAMES = [f'bg_{i}' for i in range(1, 11)] + ['bg_tower', 'bg_menu']
def one(n): os.makedirs(OUT, exist_ok=True); pedestal() if n == 'pedestal' else globals()[n]().save(); return n
if __name__ == '__main__':
    from multiprocessing import Pool
    with Pool(4) as p:
        for n in p.imap(one, sys.argv[1:] or NAMES + ['pedestal']): print(n, flush=True)
