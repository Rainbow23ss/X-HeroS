"""Other clothes for the champions: two for each.  A skin is the same drawing in other colours, some parts taken off and others put on.
Colours are swapped where they enter the pen, so shadows and lights follow by themselves.  wear('hero_s1') gives a doll like heroes.hero()."""
from beasts import *
import pen, beasts as _beasts
def to(old, new): return dict(zip(old, new))

# ------------------------------------------------------------------ parts, all placed by the bones
def ready(d):
    """Parts below look for joints in d.at; squat figures have moved since."""
    d.at = {k: v[1:] for k, v in d.bones.items()}; return d
def on(d, name, z, k=1.0, bone='head'): return Doubled(d.sheet(name, z, bone, line=5), *d.at[bone], k)
def bloom(s, x, y, r, c, core=0xF7C83C, seed=0):
    """An open blossom: five round petals."""
    for i in range(5): a = i * 72 + seed * 25; px, py = x + math.sin(math.radians(a)) * r * .56, y - math.cos(math.radians(a)) * r * .56; s.form(disc(px, py, r * .52), c, ink=4, sh=(r * .16, -r * .12), hi=None)
    [s.raw(disc(x + math.sin(math.radians(i * 72 + seed * 25)) * r * .5, y - math.cos(math.radians(i * 72 + seed * 25)) * r * .5, r * .42), c) for i in range(5)]; s.form(disc(x, y, r * .3), core, ink=3, sh=(3, -2), hi=None)
def low(d): return d.at['chest'][1] - 545

def crown(d, c=GOLD, gem=0xE0405E, k=1.0, y=0, x=0, z=64, tall=1.0):
    T = on(d, 'crown', z, k); t = lambda p: [(a + x, -150 + y + (b + 150) * tall) + tuple(q) for a, b, *q in p]
    T.form(shape(t([(-78, -140), (-92, -236, 1), (-52, -192, 1), (-34, -268, 1), (-4, -204, 1), (16, -286, 1), (36, -206, 1), (62, -266, 1), (74, -194, 1), (108, -232, 1), (94, -142), (8, -120)])), c, sh=(12, -8))
    T.form(shape(t([(-82, -160), (8, -142), (98, -162), (96, -136), (8, -114), (-80, -132)])), lite(c, .25), sh=(5, -5)); [T.form(disc(a + x, b + y, 10), gem, (0, 0, .5), ink=4, sh=(3, -3), hi=None) for a, b in ((-46, -140), (12, -130), (66, -142))]
    [T.form(disc(a + x, -150 + y + (b + 150) * tall, 8), gem, (0, 0, .5), ink=3.5, sh=None, hi=(2, 2)) for a, b in ((-92, -240), (-34, -272), (16, -290), (62, -270), (108, -236))]
def tophat(d, c, band, k=1.0, y=0, tilt=-6, flower_=None):
    T = on(d, 'hat', 64, k); r = lambda p: move(turn(p, tilt), 6, y)
    T.form(r(shape([(-66, -190, 1), (-76, -330, 1), (0, -316), (80, -336, 1), (66, -190, 1), (0, -172)])), c, sh=(20, -8)); T.form(r(shape([(-70, -222), (0, -206), (72, -222), (68, -186), (0, -168), (-68, -188)])), band, sh=(8, -6))
    T.form(r(shape([(-136, -190, 1), (-60, -186), (0, -178), (62, -186), (136, -196, 1), (96, -156), (0, -140), (-96, -152)])), c, sh=(6, -14))
    if flower_ is not None: x, yy = rot((-46, -198), tilt); flower(T, x + 6, yy + y, 34, flower_, 2)
def frostcap(d, c, fur, k=1.0, y=0):
    """A soft cap with a rim of fur; its tip hangs behind."""
    T = on(d, 'hat', 64, k); T.form(shape([(-84, -140 + y), (-86, -206 + y), (-30, -262 + y), (-96, -268 + y), (-150, -214 + y), (-168, -150 + y, 1), (-196, -206 + y), (-168, -290 + y), (-76, -330 + y), (30, -300 + y), (86, -222 + y), (96, -146 + y), (0, -130 + y)]), c, sh=(18, -10)); T.line([(-40, -262 + y), (0, -250 + y), (30, -216 + y)], 5)
    T.form(join(*[disc(x, yy + y, 25) for x, yy in ((-80, -140), (-50, -130), (-18, -126), (14, -125), (46, -129), (76, -136), (98, -146))]), fur, sh=(7, -8)); T.form(disc(-172, -146 + y, 30), fur, sh=(9, -7))
def chefhat(d, k=1.0, y=0, c=0xF6F2E8):
    T = on(d, 'hat', 64, k); T.form(join(disc(-64, -272 + y, 52), disc(-8, -304 + y, 60), disc(60, -278 + y, 54), poly([(-72, -180 + y), (-90, -260 + y), (96, -262 + y), (78, -182 + y)])), c, sh=(18, -12))
    [T.line([(x, -190 + y), (x * 1.1, -236 + y)], 4.5, dark(c, .45)) for x in (-40, 6, 48)]; T.form(shape([(-80, -196 + y, 1), (6, -178 + y), (88, -198 + y, 1), (92, -146 + y, 1), (6, -124 + y), (-78, -142 + y, 1)]), lite(c, .4), sh=(9, -8))
def straw(d, c=0xE3B95C, band=0xB8432C, k=1.0, y=0):
    T = on(d, 'hat', 64, k); p = shape([(-210, -120 + y, 1), (-90, -190 + y), (10, -262 + y, 1), (110, -194 + y), (222, -134 + y, 1), (110, -112 + y), (6, -100 + y), (-110, -104 + y)]); T.form(p, c, sh=(24, -14))
    with T.clip(p):
        for i in range(-8, 9): T.line([(10, -266 + y), (10 + i * 15, -190 + y), (10 + i * 31, -96 + y)], 3.6, dark(c, .45), ends=(.4, .8))
        T.raw(shape([(-108, -174 + y), (8, -156 + y), (124, -182 + y), (138, -166 + y), (8, -136 + y), (-124, -158 + y)]), band)
def robin(d, c, feather, k=1.0, y=0):
    T = on(d, 'hat', 64, k); T.form(lock([(-40, -190 + y), (-110, -260 + y), (-190, -262 + y)], 34, .5), feather, sh=(6, -6)); T.line([(-44, -194 + y), (-108, -254 + y), (-176, -260 + y)], 3.4)
    T.form(shape([(-84, -146 + y), (-70, -214 + y), (0, -256 + y), (64, -222 + y), (98, -168 + y), (182, -146 + y, 1), (80, -126 + y), (0, -128 + y)]), c, sh=(16, -10)); T.form(shape([(-108, -168 + y, 1), (-40, -154 + y), (60, -154 + y), (190, -148 + y, 1), (80, -120 + y), (-40, -118 + y), (-110, -134 + y, 1)]), lite(c, .18), sh=(6, -10))
def jester(d, a, b, k=1.0, y=0):
    T = on(d, 'hat', 64, k); q = [([(-40, -150 + y), (-110, -240 + y), (-170, -230 + y), (-190, -150 + y)], 90, a), ([(50, -150 + y), (130, -250 + y), (190, -230 + y), (204, -156 + y)], 84, b), ([(0, -160 + y), (-14, -270 + y), (30, -330 + y), (90, -326 + y)], 84, mix(a, b, .5))]
    for p, w, c in q: T.form(lock(p, w, .22), c, sh=(10, -8)); T.form(disc(*p[-1], 17), GOLD, (0, 0, .2), ink=4, sh=(5, -4))
    T.form(shape([(-88, -166 + y), (0, -150 + y), (92, -168 + y), (92, -132 + y), (0, -112 + y), (-84, -130 + y)]), GOLD, sh=(6, -6))
def mushroom(d, c, spot=0xF8EFDC, k=1.0, y=0):
    T = on(d, 'hat', 64, k); T.form(shape([(-120, -146 + y), (0, -120 + y), (136, -150 + y), (90, -118 + y), (0, -96 + y), (-84, -112 + y)]), spot, sh=(6, -8)); p = shape([(-168, -140 + y, 1), (-150, -230 + y), (-60, -312 + y), (50, -314 + y), (150, -240 + y), (184, -146 + y, 1), (90, -138 + y), (0, -128 + y), (-90, -134 + y)]); T.form(p, c, sh=(28, -16))
    with T.clip(p): [T.form(disc(x, yy + y, r, r * .82), spot, ink=4, sh=(5, -4), hi=None) for x, yy, r in ((-100, -210, 26), (-20, -270, 34), (60, -200, 28), (120, -240, 22), (-34, -178, 18), (140, -168, 18))]
def jelly(d, c, k=1.0, y=0):
    """The bell of a jellyfish; its arms trail behind."""
    n = d.sheet('hairj', 13, *d.chain('hairj', 'head', [(d.at['head'][0] - 50, d.at['head'][1] - 150 * k), (d.at['head'][0] - 96, d.at['head'][1] + 20), (d.at['head'][0] - 120, d.at['head'][1] + 190)])); x0, y0 = d.at['head']
    for i in range(5): n.form(ribbon([(x0 - 100 + i * 26, y0 - 150 * k), (x0 - 130 + i * 22, y0 - 20), (x0 - 96 + i * 16, y0 + 90), (x0 - 150 + i * 28, y0 + 230 - i * 18)], lambda t: 20 * (1 - t) + 5), c if i % 2 else lite(c, .3), (0, 0, .45), ink=4, sh=(4, -3), hi=None)
    T = on(d, 'hat', 64, k); p = shape([(-116, -150 + y, 1), (-112, -240 + y), (-40, -312 + y), (50, -312 + y), (118, -244 + y), (130, -156 + y, 1), (92, -138 + y), (58, -154 + y), (22, -134 + y), (-16, -150 + y), (-52, -132 + y), (-86, -152 + y)]); T.form(p, c, (0, 0, .4), sh=(22, -14))
    with T.clip(p): [T.raw(disc(x, yy + y, r), lite(c, .75), (0, 0, .9)) for x, yy, r in ((-60, -220, 12), (-10, -264, 9), (40, -216, 14), (86, -236, 8), (0, -190, 8))]
def goggles(d, frame_, lens, k=1.0, y=0):
    T = on(d, 'goggles', 64, k); T.form(shape([(-80, -176 + y), (0, -170 + y), (92, -184 + y), (94, -156 + y), (0, -138 + y), (-80, -146 + y)]), LEATHER, sh=(5, -6))
    for x, r in ((14, 32), (74, 27)): T.form(disc(x, -164 + y, r), frame_, sh=(6, -5)); T.form(disc(x, -164 + y, r * .62), lens, (0, 0, .6), ink=4, sh=(4, -4)); T.raw(disc(x - 6, -172 + y, r * .18), 0xFFFFFF)
def mask(d, c, k=1.0, rim=GOLD, left=False):
    """Over the upper face, under the eyes."""
    T = on(d, 'mask', 56.5, k); T.form(shape([(-64, -118, 1), (-10, -126), (38, -114), (88, -132, 1), (92, -86), (74, -58), (50, -66), (38, -78), (20, -60), (-14, -54), (-44, -74)] if not left else [(-64, -128, 1), (-10, -140), (44, -128, 1), (38, -70), (52, -44), (24, -22, 1), (-16, -40), (-50, -78)]), c, ink=4, sh=(6, -6))
def wreath(d, colors, k=1.0, y=0, leaf=0x5FA35A, r=27, n=5):
    T = on(d, 'wreath', 64, k); at = [(-74 + 166 * i / (n - 1), -168 + y + 20 * math.cos((i / (n - 1) - .5) * 3.1)) for i in range(n)]
    for i, (x, yy) in enumerate(at): [T.form(lock([(x, yy), (x + a, yy - b), (x + a * 2, yy - b * 1.5)], 20, .6), leaf if a > 0 else dark(leaf, .2), ink=4, sh=(3, -3), hi=None) for a, b in ((-15, 22), (15, 20), (-20, -10))]
    for i, (x, yy) in enumerate(at): bloom(T, x, yy, r * (1.15 if i % 2 == 0 else .85), colors[i % len(colors)], seed=i)
def leaves(d, colors, k=1.0, y=0):
    T = on(d, 'wreath', 64, k); [T.form(lock([(x, yy + y), (x + a * .5, yy - 34 + y), (x + a, yy - 58 + y)], 28, .6), colors[i % len(colors)], sh=(5, -4), hi=(2, 2)) for i, (x, yy, a) in enumerate(((-72, -140, -56), (-54, -158, -44), (-32, -170, -28), (-6, -176, -8), (22, -176, 12), (48, -172, 30), (70, -160, 46), (86, -142, 54)))]
def ears(d, c, inner, k=1.0, y=0, tall=100, z=59):
    T = on(d, 'ears', z, k)
    for x, a in ((-46, -24), (58, 16)): p = lambda q: turn(move(shape([(-36 * q, 24, 1), (-20 * q, -tall * .5 * q), (0, -tall * q, 1), (24 * q, -tall * .5 * q), (36 * q, 24, 1)]), x, -176 + y), a, x, -176 + y); T.form(p(1), c, sh=(9, -7)); T.form(p(.6), inner, ink=3, sh=None, hi=None)
def antlers(d, c, k=1.0, y=0):
    T = on(d, 'antler', 63, k)
    for q, w in (([(-40, -190), (-96, -236), (-108, -300), (-60, -354)], 26), ([(-94, -236), (-150, -250), (-180, -300)], 18), ([(-106, -290), (-150, -322), (-150, -366)], 16), ([(44, -196), (92, -236), (112, -296), (84, -350)], 24), ([(92, -236), (140, -246), (172, -292)], 17), ([(108, -290), (150, -318), (156, -358)], 15)): T.form(ribbon([(x, yy + y) for x, yy in q], lambda t: w * (1 - t * .75)), c, sh=(5, -5))
def horns(d, c, k=1.0, y=0, big=1.0, rings=5, z=63, kind='up'):
    T = on(d, 'horns', z, k); f = lambda p: [(x if abs(x) < 80 else x * big, (yy + 170) * big - 170 + y) for x, yy in p]
    P = dict(up=(([(-46, -170), (-130, -176), (-176, -240), (-124, -320)], 52), ([(70, -172), (142, -184), (174, -246), (122, -316)], 45)), ram=(([(-44, -180), (-130, -240), (-190, -170), (-150, -90), (-104, -120)], 58), ([(66, -180), (140, -236), (190, -170), (160, -96), (118, -124)], 48)), back=(([(-20, -190), (-90, -250), (-180, -260), (-250, -220)], 46), ([(46, -196), (10, -276), (-70, -310), (-150, -300)], 40)))[kind]
    for p, w in P: horn(T, f(p), w * (.6 + .4 * big), c, rings)
def band(d, c=GOLD, gem=None, k=1.0, y=0):
    T = on(d, 'band', 64, k); T.form(shape([(-72, -156 + y), (0, -178 + y), (84, -162 + y), (82, -142 + y), (0, -156 + y), (-70, -134 + y)]), c, sh=(4, -4))
    if gem is not None: T.form(star(16, -166 + y, 26, 12), gem, (0, 0, .7), ink=4, sh=None)
def cloth(d, c, k=1.0, y=0):
    """A scarf tied around the brow; two ends fly behind."""
    x, yy = d.at['head']; t = d.sheet('hairt', 53, *d.chain('hairt', 'head', [(x - 66 * k, yy - 150 * k + y), (x - 130 * k, yy - 120 * k + y), (x - 196 * k, yy - 128 * k + y)])); t.form(join(lock([(x - 60 * k, yy - 146 * k + y), (x - 126 * k, yy - 104 * k + y), (x - 216 * k, yy - 122 * k + y)], 34 * k, .5), lock([(x - 60 * k, yy - 146 * k + y), (x - 116 * k, yy - 70 * k + y), (x - 176 * k, yy - 50 * k + y)], 28 * k, .5)), c, sh=(5, -6))
    T = on(d, 'cloth', 62, k); T.form(shape([(-78, -160 + y), (0, -172 + y), (90, -164 + y), (92, -126 + y), (0, -128 + y), (-72, -112 + y)]), c, sh=(6, -7)); T.form(disc(-74, -138 + y, 17), c, sh=(4, -4))

def halo(d, c, kind='rays', gem=None, x=16, y=246, r=146, n=12, glow=.5):
    y += low(d); d.bone('spin_h', 'chest', x, y); h = d.sheet('halo', 3, 'spin_h')
    if kind == 'rays': [h.form(move(turn(poly([(-13, -r + 4), (0, -r - 62 + 24 * (i % 2)), (13, -r + 4)]), i * 360 / n), x, y), c, (0, 0, glow), sh=(4, -3), hi=None) for i in range(n)]
    if kind == 'bolts': [h.form(move(turn(poly([(-9, -r), (13, -r - 42), (-3, -r - 40), (15, -r - 88), (-16, -r - 36), (0, -r - 38)]), i * 360 / n), x, y), c, (0, 0, glow), ink=4, sh=None, hi=None) for i in range(n)]
    if kind == 'ice': [shard(h, *[p + q for p, q in zip((x, y), rot((0, -r), i * 360 / n))], 30, 74 - 26 * (i % 2), i * 360 / n, c, glow=glow) for i in range(n)]
    ring = [(x + r * math.cos(a * math.pi / 30), y + r * math.sin(a * math.pi / 30)) for a in range(61)]; h.form(ribbon(ring, lambda t: 18), c, (0, 0, glow), sh=(4, -4))
    for i in range(n):
        q = [p + v for p, v in zip((x, y), rot((0, -r), (i + .5) * 360 / n))]
        if kind == 'stars': h.form(star(*q, 34 if i % 2 else 22, 11 if i % 2 else 8), gem or c, (0, 0, glow), ink=4, sh=None, hi=None)
        if kind == 'flowers': bloom(h, *q, 34 if i % 2 else 26, (gem or (c,))[i % len(gem or (c,))], seed=i)
        if kind == 'gears': h.form(turn(box(q[0] - 15, q[1] - 15, 30, 30, 3), i * 360 / n + 15, *q), c, sh=(5, -4), hi=None)
        if kind == 'skulls': h.form(join(disc(q[0], q[1] - 4, 20), box(q[0] - 10, q[1] + 6, 20, 16, 4)), gem or BONE, sh=(5, -4)); [h.raw(disc(q[0] + v, q[1] - 3, 5), INK) for v in (-8, 8)]
def moon(d, c, x=-30, y=230, r=170, glow=.6, stars=True, a=0):
    y += low(d); d.bone('hover_m', 'chest', x, y); h = d.sheet('halo2', 2, 'hover_m'); h.form(turn(cut(disc(x, y, r), disc(x + r * .42, y - r * .16, r * .82)), a, x, y), c, (0, 0, glow), sh=(12, -8))
    if stars: [h.form(star(x + u, y + v, q, q * .34), c, (0, 0, glow), ink=4, sh=None, hi=None) for u, v, q in ((r * .9, -r * .7, 26), (r * .62, -r * 1.02, 16), (r * 1.06, -r * .14, 15))]
def feathers(d, c, c2, k=1.0, n=7, up=-150, y=410):
    y += low(d); wing(d, 'l', -40, y, 1.15 * k, c, c2, 5, n, up); wing(d, 'r', 60, y, 1.0 * k, dark(c, .18), dark(c2, .18), 4, n, up)
def bat(d, bone_, colors, k=1.0, y=400, seed=5, n=16):
    """Skin between long fingers."""
    y += low(d)
    for side, f, x, z in (('l', -1, -40, 5), ('r', 1, 60, 4)):
        q = d.bone('flap_' + side, 'chest', x, y) and d.sheet('wing_' + side, z, 'flap_' + side); P = lambda a, b: (x + f * a * k, y + b * k); tips = [(130, -210), (250, -120), (262, 10), (190, 110)]; e = [P(0, 0) + (1,), P(70, -110), P(*tips[0]) + (1,)]
        for i in range(3): a, b = tips[i], tips[i + 1]; e += [P((a[0] + b[0]) / 2 * .8, (a[1] + b[1]) / 2 * .8), P(*b) + (1,)]
        q.glass(shape(e + [P(80, 70)]), colors, n, seed); [q.form(lock([P(0, 0), P(t[0] * .5, t[1] * .5 - 26), P(*t)], 24 * k, .3), bone_, sh=(4, -4)) for t in tips]
def butterfly(d, a, b, dot, k=1.0, y=430):
    y += low(d)
    for side, f, x, z in (('l', -1, -34, 5), ('r', 1, 50, 4)):
        q = d.bone('flap_' + side, 'chest', x, y) and d.sheet('wing_' + side, z, 'flap_' + side); P = lambda *p: [(x + f * v[0] * k, y + v[1] * k) + tuple(v[2:]) for v in p]
        up, dn = shape(P((0, 0, 1), (60, -150), (180, -250), (270, -210), (250, -90), (140, -10))), shape(P((0, 0, 1), (120, 10), (220, 60), (210, 170), (120, 210, 1), (50, 110)))
        for p, c in ((dn, b), (up, a)): q.form(p, c, (0, 0, .15), sh=(16, -10)); w = size(p, .62, *P((60, -30 if c == a else 40))[0]); q.form(w, lite(c, .5), (0, 0, .2), ink=4, sh=None, hi=None)
        [q.form(disc(*P(v)[0], r * k), dot, (0, 0, .4), ink=4, sh=(4, -3), hi=None) for v, r in (((214, -196), 20), ((226, -130), 13), ((168, 140), 16))]; [q.line(P((10, -10), v), 4) for v in ((150, -150), (190, -80), (140, 110))]
def crystals(d, c, k=1.0, y=430, glow=.5):
    y += low(d); s = d.sheet('halo3', 6, 'chest'); [shard(s, x, y + v, 46 * k, h * k, a, c, glow=glow) for x, v, h, a in ((-70, 0, 190, -62), (-64, -20, 240, -40), (-30, -30, 210, -20), (80, 0, 170, 60), (70, -20, 210, 38))]
def ruff(d, c, k=1.0, y=0, z=50):
    """A collar of fur."""
    x, yy = d.at['neck'][0] - 4, d.at['neck'][1] + 18 + y; n = d.sheet('ruff', z, 'neck'); r = random.Random(4); p = []
    for i in range(26): a = i * 2 * math.pi / 26; q = (1.0 if i % 2 else .74) * r.uniform(.94, 1.08); p.append((x + math.cos(a) * 104 * k * q, yy + math.sin(a) * 50 * k * q, i % 2))
    n.form(shape(p), c, sh=(14, -10)); [n.line([(x + a * k, yy + 6), (x + a * 1.3 * k, yy + 26 * k)], 4, dark(c, .5)) for a in (-54, -20, 16, 50)]
def shawl(d, c, trim=None, k=1.0):
    y = d.at['neck'][1]; n = d.sheet('shawl', 49, 'neck', 'chest'); p = shape([(-44 * k, y - 4), (-104 * k, y + 34), (-124 * k, y + 92, 1), (-60 * k, y + 74), (6, y + 122, 1), (70 * k, y + 72), (128 * k, y + 88, 1), (112 * k, y + 30), (56 * k, y - 8), (6, y + 14)]); n.form(p, c, sh=(14, -12))
    if trim is not None: n.line([(-116 * k, y + 78), (-60 * k, y + 60), (6, y + 104), (68 * k, y + 58), (120 * k, y + 74)], 9, trim, ends=(1, 1))
def bigcape(d, colors=None, c=0, seed=3, k=1.0, n=40, name='cape'):
    y = low(d); f = 1000 - 0; cape(d, [(-10, 392 + y), (-80, 540 + y * .8), (-130, 720 + y * .5), (-190, 890)], (120 * k, 200 * k, 240 * k, 260 * k), c, 0, name=name, glass=colors, seed=seed, n=n, z=7)
def brush(d, c, tip, k=1.0):
    y = low(d); t = d.sheet('tailb', 9, *d.chain('tailb', 'hips', [(-30, 610 + y), (-130, 690 + y), (-210, 640 + y), (-250, 520 + y)])); p = lock([(-24, 610 + y), (-150, 740 + y), (-260, 640 + y), (-250, 470 + y)], 120 * k, .62); t.form(p, c, sh=(20, -10))
    with t.clip(p): t.raw(shape([(-330, 430 + y), (-150, 430 + y), (-180, 560 + y, 1), (-220, 530 + y), (-240, 580 + y, 1), (-280, 540 + y), (-330, 590 + y, 1)]), tip)
def emblem(d, c, kind='star', x=10, y=452, r=40, glow=.4):
    y += low(d); s = d.sheet('emblem', 47, 'chest'); s.form(star(x, y, r, r * .34) if kind == 'star' else disc(x, y, r * .7) if kind == 'gem' else cut(disc(x, y, r * .8), disc(x + r * .34, y - r * .14, r * .62)), c, (0, 0, glow), ink=4, sh=(5, -4))
def beard(d, c, k=1.0, long=1.0):
    T = on(d, 'beard', 60.5, k); mane(T, c, [(-54, -66, 1), (-34, -40), (10, -44), (30, -36), (50, -38), (74, -44), (84, -62, 1), (80, -10), (46, 40 * long, 1), (0, 24), (-38, -10)], [([(24, 0), (34, 70 * long), (14, 150 * long)], 62), ([(0, -6), (-6, 50 * long), (-26, 100 * long)], 44), ([(50, -6), (64, 40 * long), (60, 90 * long)], 40)], [[(10, 0), (22, 60 * long), (16, 110 * long)], [(44, 0), (48, 50 * long)]])

# ---- what sits on a staff; t places points along it, x and y are its end
def rod(d, a, up, down, c, w, top, wrap=GOLD): d.sheets = [s for s in d.sheets if s.name != 'weapon']; return staff(d, a, up, down, c, w, top=top, wrap=wrap)
def t_moon(c, g=.7): return lambda s, x, y, t: s.form(cut(disc(x, y - 46, 52), disc(x + 24, y - 58, 42)), c, (0, 0, g), sh=(6, -5))
def t_flower(c, leaf=0x5FA35A): return lambda s, x, y, t: ([s.form(lock([(x, y), (x + a, y - 10), (x + a * 1.9, y - 44)], 26, .6), leaf, ink=4, sh=(4, -3)) for a in (-34, 34)], bloom(s, x, y - 44, 54, c, seed=1))
def t_star(c): return lambda s, x, y, t: s.form(star(x, y - 40, 58, 24, 5), c, (0, 0, .8), sh=(6, -5))
def t_snow(c, c2=0xFFFFFF): return lambda s, x, y, t: ([s.form(move(turn(join(box(-6, -66, 12, 66, 3), poly([(-20, -56), (0, -36), (20, -56), (20, -42), (0, -22), (-20, -42)])), a), x, y - 50), c, (0, 0, .6), ink=4, sh=None, hi=None) for a in range(0, 360, 60)], s.form(disc(x, y - 50, 15), c2, (0, 0, .8), ink=4, sh=None))
def t_flame(a, b): return lambda s, x, y, t: (s.form(shape([(x - 40, y + 10), (x - 52, y - 40), (x - 26, y - 70), (x - 30, y - 120, 1), (x + 6, y - 90), (x + 22, y - 146, 1), (x + 34, y - 80), (x + 54, y - 40), (x + 38, y + 10)]), a, (0, 0, .8), sh=(10, -4)), s.form(shape([(x - 18, y + 6), (x - 20, y - 30), (x + 4, y - 74, 1), (x + 22, y - 26), (x + 16, y + 8)]), b, (0, 0, .9), ink=0, sh=None, hi=None))
def t_candy(a, b):
    def top(s, x, y, t):
        p = [(x, y + 20), (x - 2, y - 60), (x + 26, y - 104), (x + 66, y - 96), (x + 74, y - 52)]; g = tube(p, (24, 24, 24, 24, 24)); s.form(g, a, sh=None); s.bands(g, p, 15, 15, b); s.outline(cut(g, size(g, .999)), 0)
    return top
def t_pumpkin(s, x, y, t):
    [s.form(disc(x + a, y - 40, r, 40), 0xF0882A, sh=(8, -6), hi=None) for a, r in ((-30, 26), (30, 26), (0, 30))]; s.form(shape([(x - 8, y - 78, 1), (x - 4, y - 104), (x + 18, y - 110, 1), (x + 10, y - 78, 1)]), 0x5F7A34, ink=4, sh=None); [s.raw(poly([(x + a - 11, y - 36), (x + a, y - 56), (x + a + 11, y - 36)]), 0xFFE36A, (0, 0, 1)) for a in (-18, 20)]; s.raw(poly([(x - 30, y - 26), (x - 14, y - 20), (x - 4, y - 28), (x + 8, y - 20), (x + 20, y - 28), (x + 34, y - 26), (x + 14, y - 8), (x - 12, y - 8)]), 0xFFE36A, (0, 0, 1))
def t_gear(c, c2): return lambda s, x, y, t: ([s.form(move(turn(box(-12, -62, 24, 26, 3), a), x, y - 44), c, sh=(4, -3), hi=None) for a in range(0, 360, 45)], s.form(disc(x, y - 44, 46), c, sh=(9, -7)), s.form(disc(x, y - 44, 22), c2, (0, 0, .7), ink=4, sh=(5, -4)))
def t_skull(c, eye_=0x7FF0C8, horn_=None): return lambda s, x, y, t: ([s.form(lock([(x + a * .5, y - 70), (x + a, y - 100), (x + a * 1.1, y - 146)], 20, .2), horn_, ink=4, sh=(3, -3)) for a in ((-46, 46) if horn_ else ())], s.form(join(disc(x, y - 52, 44), box(x - 24, y - 30, 48, 36, 8)), c, sh=(10, -8)), [s.form(disc(x + a, y - 50, 12), INK, ink=0, sh=None, hi=None) or s.raw(disc(x + a, y - 50, 6), eye_, (0, 0, 1)) for a in (-16, 20)], [s.line([(x + a, y - 14), (x + a, y + 4)], 4) for a in (-10, 2, 14)])
def t_crystal(c): return lambda s, x, y, t: [shard(s, x, y + 8, 42, h, a, c, glow=.7) for a, h in ((-36, 70), (36, 70), (0, 122))]
def t_trident(c, gem): return lambda s, x, y, t: (s.form(join(tube(t([(300, 0), (410, 0)]), (12, 6)), lock(t([(300, 0), (310, 54), (396, 46)]), 22, .4), lock(t([(300, 0), (310, -54), (396, -46)]), 22, .4)), c, sh=(5, -4)), s.form(disc(*t([(296, 0)])[0], 19), gem, (0, 0, .7), ink=4, sh=None))

# ------------------------------------------------------------------ the wardrobe
S = {}
def skin(name, swap=None, drop=(), tint=None, focus=None):
    """tint: the colours that stand in for those of the element."""
    def keep(f): S[name] = (swap or {}, drop, tint, f, focus); return f
    return keep
def wear(name):
    swap, drop, tint, add, _ = S[name]; base = name[:-3]; f = base[5:] if base.startswith('boss_') else base; pen.SWAP = swap
    try: d = getattr(_beasts, f)()
    finally: pen.SWAP = {}
    for s in d.sheets:                                                            # nothing of the element is left: the skin has its own colours
        o = []
        for p, c, m, a, cl in s.ops:
            for q, t in ((m[0], (tint or (None,))[0]), (m[1], (tint or (None, None))[-1])):
                if q and t is not None and c != INK: t = rgb(t); c = tuple(c[i] * (1 + q * (t[i] / 255 - 1)) for i in range(3))
            o.append((p, c, (0, 0, m[2]), a, cl))
        s.ops = o
    d.sheets = [s for s in d.sheets if s.name not in drop]; add(ready(d)); return d
def bald(d):
    """The slime without its leaf and horn."""
    s = next(s for s in d.sheets if s.name == 'body'); s.ops = [o for o in s.ops if not (o[0].getBounds().left() > 20 and o[0].getBounds().bottom() < 650)]
def glowing(d, names, g): 
    for s in d.sheets:
        if s.name in names: s.ops = [(p, c, (0, 0, g) if c != INK else m, a, cl) for p, c, m, a, cl in s.ops]

ICE_, EMBER_, DUSK_ = (0x9BE4FF, 0x5AB4F0, 0xDDF6FF, 0x3D74C8, 0xBFEAFF), (0xFF7A2E, 0xF9B93C, 0xD8362A, 0x7E1F30, 0xFFE08A), (0x2B3466, 0x4A5FA8, 0x1B2146, 0x8FA8E8, 0x5E4A9A)
PINK_, MINT_, ROYAL_ = (0xF7A8C4, 0xFFD3E0, 0xE8779F, 0xFBE7EE, 0xC9DE9A), (0x9FE8D0, 0xFFC4DA, 0xD9F7EA, 0xF79ABF, 0xFFF3C9), (0xF4D06A, 0xB8322E, 0xFFF0C0, 0x8C1F2E, 0xE9A23C)
BLOOD_, GHOST_, OBSID_ = (0xB3202E, 0x5E1220, 0xE0405E, 0x2E1018, 0x8C1F3A), (0x7FF0C8, 0x2E7A6E, 0xC8FFE8, 0x1C4A4C, 0x57C9A8), (0x2A2430, 0x4A3A44, 0xFF7A2E, 0x1C1822, 0x6A2E28)
FALL_, GRAPE_, TOXIC_ = (0xC9582A, 0xE8A23C, 0x8C3B2A, 0xF2C85A, 0x7A8A3A), (0x7A3FB8, 0xC48CF0, 0x4A2578, 0xE8C4FF, 0x5B5FD0), (0x7ED43A, 0x3E7A2E, 0xC8F06A, 0x5B2E7A, 0x2A4A2E)
SNOW_, SILVER_, SAND_ = (0xF2F6FA, 0xC9DCEC, 0xFFFFFF, 0xA5C3DC, 0xDCE9F4), (0xDCE4F0, 0x8FA0BC, 0xF4F8FF, 0x5E6F92, 0xB8C6DC), (0xE2733C, 0xF2B25A, 0xB8325A, 0xFFE0A0, 0xD9507A)

@skin('hero_s1', {0x3A3346: 0x2C4A78, 0xF0672E: 0x5AC8F2, 0x7E2C34: 0xDDEFF8, 0x6B3A2E: 0x3A4C66, 0x7A4433: 0x45597A, 0x9A5D3C: 0xE8F0F6, 0x8A5136: 0xD5E2EC, 0xA9552F: 0x8FB4D4, 0xEDEAF2: 0xBDE8FA, 0xF0762A: 0x3FA9E8, 0xFF8A3A: 0x6FE0FF, 0xFF7A30: 0x6FE0FF, 0xC9CEDB: 0xD8F0FA, 0x453B4C: 0x33405C, GOLD: 0xC9D6E4, **to(WARM, ICE_)})
def f(d): ruff(d, 0xF1F6FA, .92)
@skin('hero_s2', {0x3A3346: 0xF4EBDA, 0xF0672E: 0xE03A2A, 0x7E2C34: 0xB8261F, 0x6B3A2E: 0xB8261F, 0x7A4433: 0xC8302A, 0x453B4C: 0x8A2A2A, 0x9A5D3C: GOLD, 0x8A5136: 0xB8261F, 0xA9552F: 0xF2B33C, 0xEDEAF2: 0xF0522A, 0x8F8A9A: 0x8C2A1C, 0xF0762A: 0xF2A02A, 0xC9CEDB: 0xFFE9B0, 0xFF8A3A: 0xFF5A1E, **to(WARM, ROYAL_)}, ('scarf',))
def f(d): feathers(d, 0xF2552A, 0xFFC24A, 1.0); emblem(d, 0xFFC24A)
@skin('archer_s1', {0x3F8F52: 0xB5542A, 0x2F7A46: 0x8C3A24, 0x3E9E6B: 0xC9582A, 0xD9481F: 0x6A3A24, 0xA8371E: 0x4A2818, 0x46A35A: 0xB0702A, 0xE9E2CC: 0xF0DDB8, 0xD9603B: 0x5E8A3E, **to(LEAF, FALL_)}, focus=(6, 280, 520))
def f(d): robin(d, 0x5E7A34, 0xE8482E)
@skin('archer_s2', {0x3F8F52: 0x33468C, 0x2F7A46: 0x27356E, 0xD9481F: 0xDCE6F6, 0xA8371E: 0x8FA0C4, 0x46A35A: 0x5AA8F0, 0x8A5136: 0x8796B8, 0x8A5634: 0x3C4A78, 0xA0693E: 0x323E68, 0xB0774A: 0xDCE4F0, 0x6B5A3E: 0x27304F, 0x7A4A2E: 0x3C4A78, GOLD: 0xD8E4F4, 0xE9E2CC: 0xE4ECF8, 0xF4E9CE: 0x9FE4FF, 0x5F3826: 0x323E68, 0xD9603B: 0x5AA8F0, **to(LEAF, DUSK_)})
def f(d): moon(d, 0xF4F1D8, -40, 250, 176); band(d, 0xDCE4F0, 0x8FD8FF)
@skin('dancer_s1', {0xC9A4E0: 0xC88A5C, 0x2FA37C: 0xC8324E, 0x3C6E5A: 0x8C2438, 0x2B2340: 0x3A1E1A, 0x3A2F58: 0x4E2A22, 0x59E0A0: 0xF0B23C, 0xBFEBD6: 0xFFE3B0, 0xD6F5E4: 0xFFF0CC, **to(LEAF, SAND_)}, ('horns',))
def f(d): band(d, GOLD, 0xE8486A); T = on(d, 'rose', 65); flower(T, -58, -166, 42, 0xE8486A, 1)
@skin('dancer_s2', {0xC9A4E0: 0xF2D8EE, 0x2FA37C: 0x5A7BE0, 0x3C6E5A: 0x4A5AB8, 0x2B2340: 0xE58AB8, 0x3A2F58: 0xF2A0C8, 0x59E0A0: 0xE05AA8, 0xE9C860: 0xFFD8F0, 0xE6C98A: 0xFFF0C8, 0xBFEBD6: 0xE0D8FF, 0xD6F5E4: 0xF0E8FF, **to(LEAF, MINT_)}, ('veil', 'horns'))
def f(d): butterfly(d, 0x7A8CF0, 0xF28AC0, 0xFFE9A0, 1.05); T = on(d, 'feelers', 63); [T.line([(a, -190), (a * 1.6, -270), (a * 2.6 + 10, -310)], 9, ends=(.8, .7)) or T.form(disc(a * 2.6 + 10, -312, 13), 0xFFE9A0, (0, 0, .5), ink=4, sh=None) for a in (-20, 44)]; band(d, GOLD, 0xF28AC0)
@skin('elf_s1', {0x2F7C8C: 0x8E3A26, 0xDCE8F0: 0xC8682E, 0xE8F1F6: 0xDB7A36, 0xAFC4D2: 0x7A3A1C, 0xCDEBF6: 0x8A5A38, 0x57C7F0: 0xF2A62E, 0x57B7DD: 0xD9662A, 0x3FA9E0: 0xA0702A, 0xEAF3F7: 0xF6E4C0, 0x31505F: 0x5A3426, 0x274350: 0x4A2A20, 0x7A8CA0: 0x6A4632, 0x8FE0FA: 0xF7B03C, **to(FROST, FALL_)})
def f(d): leaves(d, (0xE8862A, 0xC9402A, 0xF2B83C, 0x8A9A3A))
@skin('elf_s2', {0x2F7C8C: 0x2B2A66, 0xEAF3F7: 0x4A4AA0, 0xCDEBF6: 0xF2CE6A, 0x57C7F0: 0xFFE9A0, 0x57B7DD: 0xFFE28A, 0x31505F: 0x232250, 0x274350: 0x1E1C44, 0x3FA9E0: 0x8A6AF0, 0x7A8CA0: 0xD9A83C, 0x8FE0FA: 0xFFE28A, 0xE8F1F6: 0xD8D4F8, 0xDCE8F0: 0xB8B2EC, **to(FROST, DUSK_)})
def f(d): halo(d, 0xF2CE6A, 'stars', 0xFFF0B0, n=10, r=160)
@skin('monk_s1', {0xE8B030: 0x4A6A9A, 0x5B4FA8: 0xB8432C, 0x6E5FC4: 0xD05A38, 0x2B2030: 0x4A3A34, 0x8C3B2E: 0xE0C07A, 0xFFE36A: 0xFFB04A}, ('knot',), focus=(6, 280, 520))
def f(d): straw(d)
@skin('monk_s2', {0xE8B030: 0xF4F0E4, 0x5B4FA8: 0xE0A22E, 0x6E5FC4: 0xFFD84A, 0x2B2030: 0xF0F2F8, 0x8C3B2E: 0x3F5AC0, 0x7A4A2E: 0x9A7A3A, 0x8A5634: 0xB08A40, 0xE3A877: 0xD89A6C, 0x6B4030: 0xF0E6CC})
def f(d): halo(d, 0xFFD84A, 'bolts', n=10); shawl(d, 0xF4F0E4, GOLD, .9)
@skin('orc_s1', {0xC9382E: 0xE8E2D4, 0x6B4630: 0x2A2E3C, 0x5D6078: 0xE6E2D6, 0xB59A78: 0xD8433A, 0xEFE3C6: 0xD8433A, 0x5F4636: 0x3E4A60, 0x7A5236: 0x2E3240, 0xD9C8AC: 0xF2EEE2, **to(WARM, (0xF4F0E6, 0xE6E0D2, 0xFFFFFF, 0xD8433A, 0xF0EADC))}, ('fur', 'hair'), focus=(6, 262, 540))
def f(d):
    chefhat(d); y = low(d); t = d.sheet('apron', 45, 'chest', 'hips'); t.form(shape([(-46, 420 + y, 1), (62, 416 + y, 1), (74, 560 + y), (90, 730 + y, 1), (0, 752 + y), (-84, 734 + y, 1), (-66, 560 + y)]), 0xF6F2E8, sh=(18, -8)); t.form(box(-30, 610 + y, 80, 60, 8), 0xE4DDCC, sh=(7, -5)); t.line([(-60, 572 + y), (8, 582 + y), (72, 568 + y)], 8, 0xD8433A, ends=(1, 1)); n = d.sheet('scarfk', 50, 'neck'); n.form(shape([(-60, 372 + y), (6, 392 + y), (74, 368 + y), (66, 404 + y), (30, 416 + y), (44, 462 + y, 1), (12, 440 + y), (-18, 458 + y, 1), (-8, 414 + y), (-50, 404 + y)]), 0xD8433A, sh=(7, -6))
@skin('orc_s2', {0x7DA24A: 0xB04A34, 0x5D6078: 0x3A2E30, 0xB59A78: 0xE8DCC0, 0xC9382E: 0xFFB43A, 0xB9C3D3: 0xEFE3C6, 0x6B4630: 0x4A2A24, 0xF08A2A: 0xFFD23C, 0x2B2028: 0x1C1418, 0x5F4636: 0x3A2A2A, 0x7A5236: 0x4A3430, 0x5A3B34: 0x3A2622, **to(WARM, OBSID_)})
def f(d): horns(d, BONE, 1, 14, 1.12); bigcape(d, OBSID_, seed=5); ruff(d, 0x5A3E36, 1.12, 4); T = on(d, 'warpaint', 56.4); [T.raw(poly([(x, -52), (x + 16, -56), (x + 10, -18)]), 0xF6EBD0) for x in (4, 26, 58)]
@skin('paladin_s1', {0xE9E2D2: 0x3A4058, 0xF4E9CE: 0x28305A, 0xCFC8BC: 0x2E3448, GOLD: 0xC9D6EA, 0xE07A32: 0x9FD0FF, 0xE8662A: 0x6FC0FF, 0x6A3B26: 0x24242E, 0x5A3424: 0x1C1C26, 0x9A6B3C: 0x20263E, 0x8C7B6A: 0x23283C, 0x7A5A2A: 0x4A90D8, 0xF6B53A: 0x8FD8FF, **to(SUN, DUSK_)})
def f(d): moon(d, 0xDCE8FF, -30, 230, 180)
@skin('paladin_s2', {0xE9E2D2: 0xB8302C, 0xF4E9CE: 0x5A1820, 0xCFC8BC: 0x9A2626, 0x8C7B6A: 0x3A1C22, 0xE8662A: 0xFFD24A, 0xE07A32: 0xFFD24A, 0x9A6B3C: 0x3A1C22, 0x6A3B26: 0x2A1A1A, 0x6A4334: 0x3A1C22, 0xC9CEDB: 0x4A3A44, **to(SUN, (0xE8542A, 0xF9B93C, 0x8C1F2E, 0xFFE08A, 0x5E1220))})
def f(d): horns(d, 0xF2D8A0, .96, 8, .95, kind='back'); bat(d, 0x7A2226, (0xB8302C, 0x8C1F2E, 0xD9542E), 1.05); band(d, GOLD, 0xFFB43A, .96)
@skin('priest_s1', {0xF7EEDC: 0xF9E3EA, 0xE8A93E: 0x8CC47A, 0xE9D6AE: 0xBFE0A8, GOLD: 0x9FCF8A, 0xF0C24F: 0xD98A5A, 0xF6CC5C: 0xE89C6A, 0xB9812C: 0x9A5A34, 0xE8662A: 0xF06A9A, 0x3F8FC9: 0x4FA860, 0xD9A441: 0x7A9A5A, 0xC98B4A: 0xE88AA8, 0xF6C445: 0xF7A8C4, **to(SUN, PINK_)}, ('halo', 'weapon'))
def f(d): halo(d, 0x8CC47A, 'flowers', (0xF7A8C4, 0xFFF3D8, 0xE8779F)); wreath(d, (0xF7A8C4, 0xFFF3D8, 0xE8779F)); rod(d, -97, 330, 330, 0x7A9A5A, 13, t_flower(0xF28AAE), 0xFFF4CF)
@skin('priest_s2', {0xF7EEDC: 0x2E2A3E, 0xE9D6AE: 0x3A2A48, 0xF0C24F: 0xD8D4E8, 0xF6CC5C: 0xEEEAF8, 0xB9812C: 0x8A84A0, 0xE8662A: 0xFF4A3A, 0x3F8FC9: 0xE0503A, 0xE8A93E: 0xE0A02E, 0xF4CBA4: 0xF2D8CC, 0xF9D8B8: 0xF4DED2, 0xC98B4A: 0x4A3A5A, **to(SUN, (0x8C1F2E, 0xE0503A, 0x3A1A2A, 0xFFC24A, 0x5E1828))})
def f(d): feathers(d, 0x2E2A3E, 0x6A2A3A, .95); emblem(d, 0xFF4A3A, 'gem', 8, 426, 30)
@skin('rogue_s1', {0x33294A: 0xC8502A, 0x8B4FD0: 0xF7E4C8, 0x6A4A96: 0x7A2E20, 0x7E58B0: 0xF0A04A, 0x543C6C: 0x4A2A24, 0x2A2438: 0x3A2824, 0x6E4C9A: 0xF0D8B0, 0x4A3560: 0x5A2E24, 0xB56BF5: 0xFFA02E, 0x5F3826: 0x4A2A24, 0xCFC4E8: 0xFFE8D0, **to(NIGHT, FALL_)})
def f(d): ears(d, 0xC8502A, 0xF7E4C8, 1, 0, 96, 62); brush(d, 0xD9602E, 0xFBF0DC)
@skin('rogue_s2', {0x33294A: 0xE6EEF4, 0x8B4FD0: 0x5AD8E0, 0x6A4A96: 0xA8C4D4, 0x7E58B0: 0x8FE4EA, 0x543C6C: 0x8AA4B8, 0x2A2438: 0xC2D2DE, 0x6E4C9A: 0xD8F4F6, 0x4A3560: 0xB4CAD8, 0xB56BF5: 0x4AF0F0, 0x5F3826: 0x7A94A8, 0x241B30: 0x5A7488, GOLD: 0xB8D0DC, 0xCFC4E8: 0xF0FFFF, 0xD9B79A: 0xDCE8EE, **to(NIGHT, GHOST_)})
def f(d): crystals(d, 0x7FF0EE, .85); emblem(d, 0x5AF0F0, 'moon', 8, 450, 40)
@skin('seer_s1', {0x9FD3C4: 0xF2C8A8, 0x1F5C8C: 0xD8486A, 0x2E7DB4: 0xF06A80, 0x15405E: 0x8C2A48, 0x2D66B8: 0xF08A4A, 0x7FE0E2: 0xFFD9A0, 0xF0806A: 0x5FD8C8, 0x2FA7E0: 0x2FB8A0, 0x2C6FC4: 0xD8486A, 0x5FC8F0: 0xFFB08A, 0x4F7D8C: 0xB86A5A, 0x2C6E8E: 0xD8685A, **to(SEA, (0xF06A5A, 0xFFB08A, 0xC8385A, 0xFFE0B8, 0xF08A9A))})
def f(d): T = on(d, 'shell', 65); bloom(T, -56, -150, 38, 0xFFE0B8, 0xF06A5A)
@skin('seer_s2', {0x9FD3C4: 0x6A78C0, 0x1F5C8C: 0x241A48, 0x2E7DB4: 0x33265E, 0x15405E: 0x1A1234, 0x2D66B8: 0x2A2058, 0x7FE0E2: 0x5AF0E0, 0x2FA7E0: 0x5AF0E0, 0x5FC8F0: 0x7AF8E8, 0xE8FBFF: 0xFFFFFF, GOLD: 0x8A7AD8, 0x4F7D8C: 0x3A2E6A, 0x2C6E8E: 0x2A2058, 0xF6EFE0: 0xBFFFF4, **to(SEA, (0x2E2466, 0x5AF0E0, 0x1E1844, 0x9A7AF0, 0x4A3A9A))}, ('coral',), focus=(6, 250, 540))
def f(d): jelly(d, 0x8A6AE8)
@skin('smith_s1', {0xD04A22: 0xF4F2EC, 0xA8301C: 0xD8D4CC, 0xB9A98E: 0xC8302C, 0x7A4A30: 0xA82626, 0x5D6078: 0xF0ECE2, 0x5D4636: 0x3E5A3A, 0x6B5040: 0x4A6A44, 0x9A7A55: 0xF4F0E6, 0x8A6A4A: 0xE4E0D6, 0x5A4A56: 0x8C2222, 0x7FC8D8: 0xBFE8F8}, ('cap',), focus=(-6, 440, 580))
def f(d): frostcap(d, 0xC8302C, 0xF6F4EE, 1.12); T = on(d, 'holly', 65, 1.12); [T.form(lock([(30, -138), (30 + a, -160), (30 + a * 2, -162)], 22, .5), 0x3E8A4A, ink=4, sh=(3, -3)) for a in (-22, 22)]; [T.form(disc(30 + a, -140, 9), 0xE8382E, ink=3.5, sh=None) for a in (-8, 9)]
@skin('smith_s2', {0xD04A22: 0xFF7A1E, 0xA8301C: 0xD8481A, 0xEDB488: 0x5A4048, 0xE07060: 0xFF8A3A, 0xB9A98E: 0x3A2C32, 0x7A4A30: 0x2A2026, 0x5D6078: 0x3E343C, 0x8C93A8: 0x4A3E48, 0xB98A3E: 0xFF9A2E, 0xE0A65A: 0xFFE08A, 0x5D4636: 0x2A2228, 0x6B5040: 0x342A30, 0x9A7A55: 0xD9662A, 0x8A6A4A: 0xB8502A, 0x5A7A3A: 0xFFB02E, 0x5A4A56: 0x2E262C, 0xB9C3D3: 0xFF8A2E, 0x9A9FB4: 0xFF8A2E}, ('cap',), focus=(0, 440, 560))
def f(d): crown(d, 0xF2A63A, 0xFF5A1E, 1.12, 6); glowing(d, ('hair',), .6)
@skin('warden_s1', {0x7C6E66: 0xD4E2EE, 0x9A7B4C: 0x5E86B8, 0x6FA34A: 0x7FD0F4, 0x8A5C34: 0x4A6A98, 0xA97842: 0x6E92C0, 0x5A4A40: 0x3E5270, 0xC6F070: 0x8FE8FF, 0x5A3B34: 0x4A5A78, GOLD: 0xB8CCE0, **to(CLAY, SNOW_)})
def f(d): ruff(d, 0xF8FAFC, 1.12)
@skin('warden_s2', {0x7C6E66: 0x5E7A44, 0x9A7B4C: 0x8A6236, 0x6FA34A: 0xE8C84A, 0x8A5C34: 0x3E5A30, 0xA97842: 0x54783E, 0x5A4A40: 0x3A4A2C, 0xC6F070: 0xFFE36A, 0xEFE3C6: 0x9A7042, **to(CLAY, LEAF)}, focus=(6, 262, 540))
def f(d):
    T = on(d, 'shrooms', 65); [T.form(lock([(x, y), (x + a * .5, y - 20), (x + a, y - 30)], 24, .55), c, ink=4, sh=(4, -3)) for x, y, a, c in ((-128, -200, -46, 0x7CC45A), (-146, -250, -44, 0xA8D86A), (-132, -290, 44, 0x7CC45A), (134, -206, 44, 0x7CC45A), (148, -256, 42, 0xA8D86A), (130, -296, -40, 0x7CC45A))]; bloom(T, -134, -326, 24, 0xFFF3D8); bloom(T, 126, -322, 22, 0xF7A8C4, seed=1)
    for x, yy, r, c in ((-40, -196, 26, 0xE0503A), (-10, -210, 18, 0xF0A040), (-66, -178, 17, 0xF0A040)): T.form(box(x - r * .3, yy - 4, r * .6, 24, 4), 0xF4E6C8, ink=4, sh=(3, -2), hi=None); T.form(shape([(x - r, yy, 1), (x - r * .7, yy - r * .8), (x + r * .7, yy - r * .8), (x + r, yy, 1), (x, yy + 5)]), c, ink=4, sh=(6, -4)); T.raw(disc(x - 4, yy - r * .5, r * .16), 0xFFF6E0)
@skin('witch_s1', {0x2F2440: 0x3A1420, 0x3B2A52: 0x5A1A28, 0x8B4FD0: 0xC8283C, 0xC9A4F0: 0xFF9A8A, 0x5A2F86: 0x8C1C2C, 0x6A3FA6: 0xB02236, 0x3A2A55: 0x5E1626, 0xB07BEA: 0xE8504A, 0x7A5AA8: 0xA83A44, 0xA45CF0: 0xF0402E, 0xD9B8FF: 0xFF7A5A, 0x2A2138: 0xE4DCE0, 0x1E1628: 0x8A7A84, 0x4A3440: 0x3A2024, **to(NIGHT, BLOOD_)})
def f(d): moon(d, 0xE8483A, -30, 260, 176, stars=False)
@skin('witch_s2', {0x2F2440: 0xF28AB4, 0x3B2A52: 0xE8648F, 0x8B4FD0: 0x8FE0C8, 0xC9A4F0: 0xFFF6E0, 0x5A2F86: 0x6FCFB0, 0x6A3FA6: 0xFFF0F4, 0x3A2A55: 0xF78FBA, 0xB07BEA: 0x9FE8D0, 0x7A5AA8: 0xFFD3E4, 0xA45CF0: 0x4FBFA8, 0x2A2138: 0x7FD8C4, 0x1E1628: 0x3E9A88, 0xE6D3DE: 0xF9DCC8, 0xEBD9E4: 0xFBE2D0, **to(NIGHT, MINT_)}, ('weapon',))
def f(d): rod(d, -96, 300, 330, 0xFFF6F0, 16, t_candy(0xFFFFFF, 0xE8406A), 0xE8406A)
@skin('harper_s1', {0x2F9C86: 0xE07A9E, 0xEFF6EE: 0xFFF4F2, 0x276E63: 0xA84468, 0xE9D9A6: 0x6A3A34, 0xB99E62: 0x4A2624, 0x7CCF8A: 0xF9B4CC, 0x3E9E6B: 0xE8779F, 0x3FC48E: 0xC8486E, 0x9FF0C0: 0xFFD3E4, 0xDCE7DC: 0xF6E0E2, GOLD: 0x9A5A3E, **to(LEAF, PINK_)}, ('laurel',))
def f(d): wreath(d, (0xFFD3E4, 0xF28AAE), 1, 4, 0x7A9A5A, 24, 6)
@skin('harper_s2', {0x2F9C86: 0xF4F6FA, 0xEFF6EE: 0x2A2C3A, 0x276E63: 0x2E3040, 0xE9D9A6: 0x23222E, 0xB99E62: 0x1A1A24, 0x7CCF8A: 0xF8FAFF, 0x3E9E6B: 0xD8DEEA, 0x3FC48E: 0x7A8CC8, 0x9FF0C0: 0xE8F0FF, 0xDCE7DC: 0x3A3C4C, **to(LEAF, SNOW_)}, ('wing_a', 'wing_b'))
def f(d): d.bones.pop('flap_l', 0); d.bones.pop('flap_r', 0); feathers(d, 0xFBFCFF, 0xC9D4E6, 1.1)
@skin('briar_s1', {0x2C2230: 0xDDE8F2, 0xA8263F: 0x7FB4DC, 0xE0607A: 0x9FD0F0, 0xB82E4A: 0xF4F8FC, 0x2A1C28: 0xE8E2D2, 0x33222F: 0xF6F0DE, 0x4E7F46: 0x8FB8A8, 0x5E1E30: 0x5A88B4, 0x67B04A: 0x4A9AE0, 0xE7D9E4: 0xE8F6FF, 0xE0405E: 0x7FD8FF, 0x9C1E38: 0xC86A80, GOLD: 0xC2D0DE, **to(ROSE, (0xF4F8FC, 0xBFDDF0, 0x7FA8CC, 0xFFFFFF, 0xA8CFC0))})
def f(d): T = on(d, 'frost', 66); [t_snow(0x9FE4FF)(T, x, y, None) for x, y in ((-60, -150),)]; halo(d, 0xBFE4F8, 'ice', y=250, r=170, n=10, glow=.3)
@skin('briar_s2', {0x2C2230: 0x2A2440, 0xA8263F: 0x4E8A34, 0xE0607A: 0xA8F05A, 0xB82E4A: 0x8A4AC0, 0x2A1C28: 0x4A7A34, 0x33222F: 0x5E9A3E, 0x4E7F46: 0x8FD84A, 0x5E1E30: 0x3E2A5A, 0x67B04A: 0xC87AF0, 0xE0405E: 0x9FF04A, 0x9C1E38: 0x6A2E8A, 0xEBDCE4: 0xDCE8D0, **to(ROSE, TOXIC_)})
def f(d): butterfly(d, 0x7A3FB0, 0x5FA83A, 0xD8FF7A, .85)
@skin('captain_s1', {0x23406A: 0xF2EEE4, 0x182C4C: 0xB8282E, 0xE4DCC6: 0xFFFDF6, 0x86B7AE: 0xD8A078, 0x3F6E78: 0x6A4632, 0x2E4A52: 0x4A3022, 0x9FE3DA: 0x9A6A4A, 0x5FE0F0: 0x6A9AC8, 0x9A8A6E: 0xE8E2D2, 0x332B38: 0x2A2A38, 0x2C6FC4: 0xFFFFFF, 0x45B7D8: 0xE8E2D2, 0xBFF6F2: 0xFBF3E4, **to(SEA, (0xB8282E, 0xE04A3E, 0x7E1A26, 0xF2B84A, 0xD8383A))})
def f(d): y = 0; s = d.sheet('sashk', 46, 'chest'); s.form(shape([(-66, 398, 1), (-30, 384, 1), (66, 540, 1), (44, 572, 1)]), 0xB8282E, sh=(8, -5)); s.line([(-50, 392), (54, 552)], 5, GOLD, ends=(1, 1)); [s.form(star(x, v, 17, 7, 5), GOLD, (0, 0, .3), ink=3.5, sh=None, hi=None) for x, v in ((52, 436), (60, 474))]
@skin('captain_s2', {0x23406A: 0x1E4A4A, 0x182C4C: 0x173838, 0xE4DCC6: 0xB8FFE0, 0x86B7AE: 0x9AE8C8, 0x3F6E78: 0x5AD8A8, 0x2E4A52: 0x2E8A70, 0x9FE3DA: 0xD8FFF0, 0x5FE0F0: 0xB8FF9A, 0x9A8A6E: 0x3E6A62, 0x332B38: 0x1A2E30, 0x8C5A2E: 0x2E5A52, 0xA96F3A: 0x3E7A6A, 0x7A3E2A: 0x2E5A52, 0x2C6FC4: 0x7FF0C8, 0x45B7D8: 0xC8FFE8, 0xCFE4EA: 0xD8FFF0, GOLD: 0x7ACFA8, 0xBFF6F2: 0xE8FFD8, **to(SEA, GHOST_)})
def f(d): halo(d, 0x7FF0C8, 'skulls', 0xE8FFF4, n=8, r=170); glowing(d, ('hair', 'cape'), .35)
@skin('maestro_s1', {0x2C2850: 0x2A1A22, 0x5B4FA8: 0xB8283A, 0xF6D24A: 0xE84A4A, 0x1C1830: 0x1A1016, 0x231E3A: 0x24161C, 0x3A3270: 0x7A1C2C, 0x8472D6: 0xD8505A, 0xECE9FA: 0x2E2228, 0xE8E6F6: 0x3A2A30, 0xB9B4DC: 0x2E2228, 0xF2B92E: 0xE0502E, 0xFFF0A8: 0xFFC8A0}, ('hair', 'hairb', 'halo'), focus=(6, 262, 540))
def f(d): T = on(d, 'hair', 60); mane(T, 0x2E2228, [(-70, -70, 1), (-88, -150), (-40, -206), (28, -214), (82, -180), (90, -140, 1), (60, -160), (20, -160), (-26, -136), (-50, -90)], [([(-40, -150), (-84, -90), (-76, -20)], 46), ([(-30, -150), (-66, -80), (-40, -30)], 34)]); tophat(d, 0x2A1A22, 0xB8283A, 1, 8); mask(d, 0xF8F2E6, 1, left=True)
@skin('maestro_s2', {0x2C2850: 0x6A4630, 0x5B4FA8: 0xC88A3A, 0xF6D24A: 0x6FE0D8, 0x1C1830: 0x3A2A22, 0x231E3A: 0x443026, 0x3A3270: 0x8A5A34, 0x8472D6: 0xE0B05A, 0xECE9FA: 0xD98A4A, 0xE8E6F6: 0xA85A2A, 0xB9B4DC: 0xA85A2A, 0xF2B92E: 0x3FB8B0, 0xFFF0A8: 0xD8FFF8}, ('halo',))
def f(d): halo(d, 0xC8923E, 'gears', n=12, r=150, glow=.1); goggles(d, 0xC8923E, 0x6FE0D8)
@skin('slime_s1', {0x7CC47A: 0xE8303E, 0xEFE3C6: 0xF8E0B0}, tint=(0xF78AAE,))
def f(d):
    bald(d); s = d.sheet('cream', 58, 'head'); s.form(join(*[disc(x, y, r) for x, y, r in ((-60, 566, 44), (0, 520, 50), (66, 520, 48), (120, 566, 44), (30, 560, 60), (24, 470, 42), (60, 478, 34))]), 0xFFF6EA, sh=(16, -10)); [s.form(turn(box(x, y, 26, 9, 4), a, x, y), c, ink=3, sh=None, hi=None) for x, y, a, c in ((-60, 560, 30, 0x6FC8F0), (0, 566, -20, 0xF7C83C), (70, 556, 50, 0x8CD86A), (110, 580, -40, 0xE8506A), (30, 520, 10, 0xB07AF0))]
    s.form(disc(44, 420, 36), 0xE0283A, sh=(10, -8)); s.line([(46, 390), (60, 340), (100, 310)], 8, 0x5E8A3A, ends=(1, .6)); s.raw(disc(32, 408, 8), 0xFFFFFF)
@skin('slime_s2', {0x7CC47A: 0x9A6AE8, 0xEFE3C6: 0xF7D86A}, tint=(0xA8E04A,))
def f(d):
    bald(d); s = d.sheet('crown', 58, 'head'); q = lambda p: [(70 + (x - 10) * 1.35, 470 + (y + 140) * 1.25) + tuple(k) for x, y, *k in p]
    s.form(shape(q([(-78, -100), (-92, -196, 1), (-52, -152, 1), (-34, -228, 1), (-4, -164, 1), (16, -246, 1), (36, -166, 1), (62, -226, 1), (74, -154, 1), (108, -192, 1), (94, -102), (8, -80)])), GOLD, sh=(14, -10)); [s.form(disc(*q([(x, y)])[0], 14), c, (0, 0, .4), ink=4, sh=(4, -3)) for x, y, c in ((-46, -112, 0xE0405E), (8, -102, 0x5AB4F0), (64, -114, 0xE0405E))]
    c = d.sheet('robe', 41, 'body'); p = shape([(-196, 700, 1), (-262, 850), (-276, 990, 1), (-150, 996), (-90, 990, 1), (-130, 860), (-120, 730)]); c.form(p, 0xB8283A, sh=(16, -8)); c.form(join(*[disc(x, y, 24) for x, y in ((-120, 730), (-126, 770), (-130, 812), (-126, 856), (-116, 900), (-104, 944), (-92, 980))]), 0xFBF4E4, sh=(7, -6)); [c.raw(disc(x, y, 6), INK) for x, y in ((-122, 750), (-128, 830), (-110, 920))]
    m = d.sheet('stache', 58, 'head'); m.form(join(lock([(92, 812), (40, 796), (-10, 830)], 34, .4), lock([(92, 812), (140, 794), (196, 818)], 34, .4)), 0x5A3A8A, sh=(5, -5))
@skin('imp_s1', {0x5A3B4A: 0x4A3FA8, 0x8A5136: GOLD, 0x5D6078: GOLD, 0x7A5036: 0x4A3FA8, 0xB9C3D3: 0xF7D86A, 0xF7D23A: 0x3FA8E0}, ('horns',), tint=(0xE8604A, 0xF7B03C), focus=(30, 380, 620))
def f(d): jester(d, 0x4A3FA8, 0xC8283A, 1.2, 14); ruff(d, 0xF7D86A, .8, 6)
@skin('imp_s2', {0x5A3B4A: 0x2E3A4E, 0x8A5136: 0x5A3A2A, 0xEFE3C6: 0xF7E0A0, 0xF7D23A: 0xFFE36A}, tint=(0x4FB884, 0xF2D06A), focus=(30, 400, 560))
def f(d): bat(d, 0x2E8A60, (0x7CE0A8, 0x4FB884, 0xF2D06A), .8, 420)
@skin('wolf_s1', {0x4A4C62: 0x4A2E34, 0xD5D8E6: 0xF2C08A}, tint=(0xFF7A2E,))
def f(d): b = d.sheet('fire', 38, 'hips', 'chest'); [b.form(lock([(x, y), (x - 20, y - h * .5), (x - 60, y - h)], w, .3), c, (0, 0, .8), sh=(6, -5)) for x, y, h, w, c in ((-170, 590, 120, 60, 0xF0522A), (-110, 570, 160, 64, 0xFF9A2E), (-40, 565, 180, 66, 0xF0522A), (30, 560, 170, 62, 0xFF9A2E), (100, 540, 150, 58, 0xF0522A))]
@skin('wolf_s2', {0x4A4C62: 0xE8ECF6, 0xD5D8E6: 0xFFFFFF}, tint=(0xD8E4FF,))
def f(d):
    m = d.bone('hover_m', 'chest', -40, 470) and d.sheet('halo2', 2, 'hover_m'); m.form(cut(disc(-60, 460, 170), disc(10, 420, 140)), 0xF7E6A0, (0, 0, .7), sh=(12, -8)); [m.form(star(x, y, r, r * .34), 0xF7E6A0, (0, 0, .7), ink=4, sh=None, hi=None) for x, y, r in ((60, 330, 28), (110, 400, 16), (10, 290, 15))]
    c = d.sheet('collar', 51, 'neck'); c.form(shape([(96, 452, 1), (150, 520), (214, 604, 1), (238, 584, 1), (184, 500), (126, 432, 1)]), GOLD, sh=(6, -6)); c.form(star(196, 560, 32, 12), 0x5AB4F0, (0, 0, .7), ink=4, sh=None); T = d.sheet('mark', 56.5, 'head'); T.raw(cut(disc(214, 420, 20), disc(224, 414, 16)), 0x5AB4F0, (0, 0, .8))
@skin('golem_s1', {0xA8A2A6: 0xF2F7FC}, tint=(0xFFFFFF,), focus=(0, 350, 720))
def f(d):
    T = on(d, 'nose', 58); T.form(poly([(48, -92), (54, -62), (150, -66)]), 0xF08A2E, sh=(6, -5)); tophat(d, 0x33323E, 0xC8302C, 1.15, 14); n = d.sheet('scarfk', 60, 'neck'); y = d.at['neck'][1]; n.form(shape([(-86, y - 4), (10, y + 22), (108, y - 10), (112, y + 30), (10, y + 62), (-90, y + 38)]), 0xC8302C, sh=(10, -10)); n.form(shape([(40, y + 34, 1), (88, y + 24, 1), (104, y + 150, 1), (54, y + 158, 1)]), 0xC8302C, sh=(9, -6)); [n.line([(x, y + 6), (x + 6, y + 48)], 10, 0xF4F0E6, ends=(1, 1)) for x in (-60, -10, 44, 84)]
    b = d.sheet('buttons', 47, 'chest'); [b.form(disc(20, y + v, 15), 0x33323E, ink=4, sh=(4, -4)) for v in (110, 164, 214)]
    for s in d.sheets:
        if s.name in ('back', 'armf', 'armn', 'pad_n', 'body'): pass
@skin('golem_s2', {0xA8A2A6: 0x8A72B8}, tint=(0xF2A8FF,))
def f(d): crystals(d, 0xE88AF8, 1.15, 420, .7); T = on(d, 'gems', 62); [shard(T, x, y, 34, h, a, 0xF2A8FF, glow=.7) for x, y, h, a in ((-40, -176, 90, -24), (0, -190, 126, -6), (44, -184, 100, 14), (78, -166, 66, 32))]
@skin('wraith_s1', {0x8E8A9C: 0x4A4256, 0x120C18: 0x2A1410, 0x4A3440: 0x5A3A2A}, ('eyes',), tint=(0xF0A050, 0xE8762A))
def f(d):
    T = on(d, 'pumpkin', 60); [T.form(disc(x, -92, r, 92), 0xF0882A, sh=(18, -8), hi=(4, 4)) for x, r in ((-62, 58), (92, 56), (-22, 60), (56, 58), (18, 56))]; T.form(shape([(6, -178, 1), (0, -226), (-34, -252, 1), (6, -262), (36, -228), (34, -178, 1)]), 0x6A8A3A, sh=(7, -5)); E = on(d, 'eyes', 61); [E.form(poly(p), 0xFFE36A, (0, 0, 1), ink=4, sh=None, hi=None) for p in ([(-26, -88), (2, -134), (24, -88)], [(56, -88), (80, -134), (104, -88)], [(-34, -64), (-8, -48), (8, -62), (30, -44), (50, -62), (72, -46), (92, -62), (116, -66), (84, -16), (36, -4), (-8, -18)])]
@skin('wraith_s2', {0x8E8A9C: 0x2E2A38, 0x120C18: 0x0C0810, 0x4A3440: 0xD9A83C, 0xEFE3C6: 0xF2CE6A, 0x5A3B4A: 0x8A6A2A}, tint=(0xFFD87A, 0xF2C45A))
def f(d): feathers(d, 0x2E2A38, 0xD9A83C, .95); halo(d, 0xF2CE6A, 'rays', y=260, r=150)
@skin('beetle_s1', {0x3A3046: 0x2A2430, 0x4C405C: 0x33303E}, tint=(0xE8382E,))
def f(d): a = d.sheet('dots', 41, 'abdomen'); [a.form(disc(x, y, r, r * .92), 0x241E2A, ink=4, sh=None, hi=(4, 3)) for x, y, r in ((-160, 596, 40), (-62, 612, 36), (-218, 690, 32), (-120, 712, 44), (-34, 704, 26))]; T = d.sheet('feelers', 55, 'head'); [T.line([(190 + v, 610), (210 + v * 2, 540), (250 + v * 2, 510)], 9, ends=(.8, .6)) or T.form(disc(252 + v * 2, 508, 13), 0xE8382E, ink=4, sh=None) for v in (-20, 24)]
@skin('beetle_s2', {0x3A3046: 0xF2ECF6, 0x4C405C: 0xFFFFFF, 0xF2EAD8: 0xF2CE6A}, tint=(0xF28AD0,))
def f(d): T = d.sheet('crown', 58, 'head'); T.form(shape([(104, 624), (84, 540, 1), (122, 576, 1), (140, 510, 1), (168, 566, 1), (192, 500, 1), (210, 566, 1), (246, 520, 1), (240, 582, 1), (276, 560, 1), (244, 640), (170, 606)]), GOLD, sh=(9, -7)); [T.form(disc(x, y, 9), 0xE0509A, (0, 0, .5), ink=3.5, sh=None) for x, y in ((130, 604), (176, 594), (222, 608))]
@skin('knight_s1', {0xD9DDE8: 0x3A3A48, 0x4A4E62: 0x23232E, GOLD: 0xB8323A, 0xDDE3EE: 0x5A5A6A, 0xFFFFFF: 0xFF4A3A, 0x8A5136: 0x23232E}, tint=(0xC8283A, 0x8C1F2E))
def f(d): horns(d, 0x23232E, 1, 10, .9)
@skin('knight_s2', {0xD9DDE8: 0xF0C24A, 0x4A4E62: 0x8C2A2A, GOLD: 0xFFF0C8, 0x8A5136: 0x8C2A2A, 0xFFFFFF: 0xFFF6D0}, tint=(0xE0402E, 0xD8382E))
def f(d): ruff(d, 0xD9742A, 1.15); T = on(d, 'crest', 60); T.form(star(20, -166, 30, 12), 0xE0402E, (0, 0, .4), ink=4, sh=(4, -4))
@skin('shaman_s1', {0xB8432C: 0x6A8A4A, 0x9DAE4E: 0xC8B48A, 0x7A4A30: 0x5A4A34, 0xE0A040: 0xE0503A, 0xF0762A: 0x5E8A3A, 0x5A3B34: 0x6A5034, **to(WARM, (0x7A9A4A, 0xA8C46A, 0x54783E, 0xD9E0A0, 0x8A6A3E))}, ('hair', 'weapon'), focus=(36, 390, 600))
def f(d): mushroom(d, 0xE0452E, k=1.2, y=22); rod(d, -95, 230, 300, 0x6A5034, 16, lambda s, x, y, t: (s.form(box(x - 12, y - 40, 24, 50, 6), 0xF4E6C8, sh=(5, -3)), s.form(shape([(x - 56, y - 34, 1), (x - 40, y - 84), (x + 40, y - 84), (x + 56, y - 34, 1), (x, y - 24)]), 0x5AC8D8, (0, 0, .7), sh=(12, -8)), [s.raw(disc(x + a, y - b, 7), 0xE8FFFF, (0, 0, .9)) for a, b in ((-22, 56), (8, 68), (28, 50))]))
@skin('shaman_s2', {0xB8432C: 0x3A3458, 0x9DAE4E: 0x7A9AA8, 0x7A4A30: 0x2A2844, 0xE0A040: 0xE8E0CC, 0xF0762A: 0x5AF0E0, 0xF0672E: 0x3FB8E8, 0xFFE08A: 0xD8FFFF, 0xE8662A: 0xF4ECD8, 0xF7B03C: 0x5AD8E8, 0xD9422B: 0xF4ECD8, GOLD: 0xD8CCB0, 0xF9C860: 0x9FE8F0, 0x5A3B34: 0xD8CCB0, **{k: v for k, v in to(WARM, (0x2E4A7A, 0x3FB8E8, 0x5A7ACF, 0x23234A, 0x9FE8F0)).items() if k not in (0xF0672E, 0xD9422B)}}, focus=(36, 400, 580))
def f(d): horns(d, BONE, 1.15, 14, .85, kind='ram'); T = on(d, 'paint', 56.4, 1.23); T.raw(shape([(-20, -110), (30, -104), (90, -114), (92, -70), (40, -60), (-16, -66)]), 0xF4ECD8, a=.8)
@skin('boss_ember_s1', {0x4A3A40: 0x5E6E84, 0x5A434A: 0x7486A0, 0xFF8A2E: 0x6FE4FF, 0x33262C: 0x3A4658, 0xE8501F: 0x3FA0E0, 0xFFD060: 0xD0F6FF, 0xFFB040: 0x8FF0FF, 0xE08A3A: 0xC2D0DE, 0xB5602C: 0x8A9AAE, 0xC46A30: 0x9AAABE, 0x6B3428: 0x34507A, 0x2E2228: 0xC8D4E0, 0x3A2830: 0x2E3A4C, 0x3A2430: 0x28344A, 0x2A1C22: 0x2A3444, 0xFFD070: 0xD0F6FF, **to(WARM, ICE_)})
def f(d): crystals(d, 0x8FE4FF, .95, 420, .6)
@skin('boss_ember_s2', {0x4A3A40: 0xC8902E, 0x5A434A: 0xE0A83E, 0xFF8A2E: 0xFFF6C0, 0x33262C: 0x7A4A1E, 0xE8501F: 0xFFF0A0, 0xFFD060: 0xFFFFFF, 0xE08A3A: 0xFFF0C8, 0xB5602C: 0xB8322A, 0xC46A30: 0xC83A2E, 0x6B3428: 0xA82A26, 0x2E2228: 0xFFF4D8, 0x5D6078: 0xE8DCC0, 0x3A2830: 0x7A2A22, **to(WARM, ROYAL_)})
def f(d): halo(d, 0xFFD24A, 'rays', y=240, r=164, n=14); crown(d, 0xFFF0C0, 0xE0402E, .8, -28)
@skin('boss_frost_s1', {0x9FDCF6: 0x8FD88A, 0xCFE4F6: 0xF6D8C8, 0xEAF4FA: 0xF2C07A, 0xF2F9FC: 0xF9D08A, 0x4F7FC4: 0xE88AA8, 0xE7F6FC: 0xFFF0F4, 0xEFF8FD: 0xFBFFF0, 0x5DA6DC: 0x7ABF6A, 0x5C78C8: 0xD8567A, 0x4FB4F0: 0x4FA860, 0x8FE0FA: 0xF7A8C4, 0x9FB8D0: 0x7A9A5A, 0x7FB8E6: 0xBFE0A8, 0xA9D8F2: 0xF7C8D8, 0x8E9BE8: 0xF2A0B8, 0x5C86CE: 0x8CC47A, 0x8FAEC8: 0xB8823A, 0xBFE9FA: 0xF7A8C4, **to((0x7C8FE0, 0xBFE7F2, 0x9BD8F0, 0xD9F3FA), (0x8CC47A, 0xFFD3E0, 0xF7A8C4, 0xFFF3D8))})
def f(d): wreath(d, (0xF28AAE, 0xFFF3D8, 0xF7C83C), 1, 16, r=30)
@skin('boss_frost_s2', {0x9FDCF6: 0x6A4AC0, 0xCFE4F6: 0xA898D8, 0xEAF4FA: 0x2A2440, 0xF2F9FC: 0x362E52, 0x4F7FC4: 0x2E2450, 0xE7F6FC: 0xF07AE0, 0xEFF8FD: 0x3A2E62, 0x5DA6DC: 0xE05AD0, 0x5C78C8: 0xE05AD0, 0x4FB4F0: 0xFF7AE8, 0x8FE0FA: 0xF08AF0, 0x9FB8D0: 0x4A3A78, 0x7FB8E6: 0x4A3A90, 0xA9D8F2: 0x6A4AC0, 0x8E9BE8: 0x3A2A70, 0x5C86CE: 0x2A2050, 0x8FAEC8: 0x1E1A30, 0xBFE9FA: 0xC070F0, **to((0x7C8FE0, 0xBFE7F2, 0x9BD8F0, 0xD9F3FA), (0x4A2E90, 0xE88AF0, 0x7A4AD0, 0x2E2258))})
def f(d): crystals(d, 0xC060F0, 1.1, 410, .6)
@skin('boss_storm_s1', {0x5B4A5E: 0xDCE6F0, 0x7A6480: 0xF6FAFE, 0x6A5670: 0xEAF2FA, 0x54445A: 0xC2D2E4, 0x9A8C98: 0xB8C8D8, 0xF3EBDD: 0xFFFFFF, 0xE9B440: 0x6FB8E8, 0xC99434: 0x4A8AC0, 0xC98F62: 0xE0BCA0, 0xF2B234: 0x5A6A80, 0xC98524: 0x3E4C60, 0x4B3F8C: 0x2E5A9A, 0x5B4FA8: 0x3E74BC, 0xE8B440: 0xD0DEEC, 0xF0C060: 0xE8F2FA, 0xD9A53A: 0xB0C4D8, 0xE0B050: 0xC8D8E6, 0xFFE36A: 0xA0F0FF, 0xFFC83A: 0xFFC83A, 0x4B3F6C: 0x3A5070, 0xE9A22E: 0x7AB8E0, **to((0xFFF0A8, 0x8472D6, 0xF6D24A), (0xF4FAFF, 0x6FA8E0, 0xB8DCF4))})
def f(d): ruff(d, 0xFFFFFF, 1.15, 6)
@skin('boss_storm_s2', {0x5B4A5E: 0x23202E, 0x7A6480: 0x3A3448, 0x6A5670: 0x2A2636, 0x54445A: 0x1E1A28, 0x9A8C98: 0x4A445A, 0xF3EBDD: 0x33303E, 0xE9B440: 0x9A5AF0, 0xC99434: 0x6A3AB0, 0xC98F62: 0x8A7A98, 0xF2B234: 0x5A5468, 0xC98524: 0x3E384C, 0x4B3F8C: 0x3A1E5E, 0x5B4FA8: 0x4E2A7A, 0xE8B440: 0x2E2A3A, 0xF0C060: 0x3A3648, 0xD9A53A: 0x24202E, 0xE0B050: 0x2E2A38, 0xFFE36A: 0xD8A0FF, 0xFFC83A: 0xE05AFF, 0x4B3F6C: 0x23202E, 0xE9A22E: 0x8A4AE0, **to((0xFFF0A8, 0x8472D6, 0xF6D24A), (0xC48CF0, 0x4A2578, 0x7A3FB8))})
def f(d): moon(d, 0xC48CF0, -20, 220, 190); emblem(d, 0xD8A0FF, 'moon', 8, 456, 40)
@skin('boss_gale_s1', {0x2F8F7E: 0xE8829E, 0xE6D59A: 0xFFF2EC, 0x7CE0B8: 0xFFC8DA, 0xE6C98A: 0x8A5A4A, 0xFFE36A: 0x8FD86A})
def f(d):
    T = d.sheet('blossom', 57.5, 'head'); [bloom(T, x, y, r, c, seed=i) for i, (x, y, r, c) in enumerate(((70, 116, 34, 0xFFF4F2), (30, 142, 26, 0xF7A8C4), (112, 98, 24, 0xF7A8C4)))]
    f = d.sheet('petals', 47, 'neck_2'); [f.form(shape([(x, y, 1), (x + 18, y - 14), (x + 34, y, 1), (x + 16, y + 12)]), 0xFFD3E0, ink=4, sh=None) for x, y in ((-230, 640), (-250, 460), (120, 560), (60, 440), (170, 700))]
@skin('boss_gale_s2', {0x2F8F7E: 0xC8302A, 0xE6D59A: 0xF7D070, 0x7CE0B8: 0xF2A62E, 0xE6C98A: 0xFFF0C8, 0xFFE36A: 0xFFF6A0})
def f(d):
    T = d.sheet('crown', 57.5, 'head'); T.form(shape([(20, 130), (2, 56, 1), (44, 86, 1), (56, 26, 1), (84, 74, 1), (112, 16, 1), (126, 70, 1), (166, 40, 1), (156, 108), (90, 100)]), GOLD, sh=(8, -6)); [T.form(disc(x, y, 9), 0x5AC8F0, (0, 0, .6), ink=3.5, sh=None) for x, y in ((46, 108), (90, 92), (132, 92))]
    M = d.sheet('mane', 55, 'head'); [M.form(lock([(56, 190), (10 - i * 6, 190 + i * 30), (-50 - i * 6, 200 + i * 44)], 44, .4), c, sh=(6, -5)) for i, c in enumerate((0xF2A62E, 0xFFD870, 0xF2A62E))]; x, y = 352, 246; P = d.bone('hover_p', 'jaw', x, y) and d.sheet('pearl', 59, 'hover_p'); P.form(disc(x + 40, y + 34, 38), 0xFFF6DC, (0, 0, .8), sh=(10, -8)); P.raw(disc(x + 28, y + 20, 10), 0xFFFFFF, (0, 0, .9))
@skin('boss_quarry_s1', {0x9A8C84: 0x9A7E6A, 0x857870: 0x84695A, 0x7CA64E: 0xD9702A, 0x7CB65A: 0xF2A83C, 0x6A9444: 0xB84A24, 0xE8C0D8: 0xF7D86A, 0x8C4A5E: 0x5E7A3E, 0xF2F4F6: 0xF2A83C, 0xFFC24A: 0xFFE08A, 0x5A3B34: 0x4A2E24})
def f(d): leaves(d, (0xE8862A, 0xC9402A, 0xF2B83C), 1, 6)
@skin('boss_quarry_s2', {0x9A8C84: 0x3E363E, 0x857870: 0x332C34, 0x7CA64E: 0xFF6A1E, 0x7CB65A: 0xFFB03C, 0x6A9444: 0xD8401E, 0xE8C0D8: 0xFFE98A, 0x8C4A5E: 0xB82E22, 0xF2F4F6: 0xFFC24A, 0xD9C7A6: 0x5A4A50, 0xFFC24A: 0xFFF0A0, 0x5A3B34: 0x241C22, 0xFFD98A: 0xFFF0A0})
def f(d):
    [s.ops.__setitem__(slice(None), [(p, c, (0, 0, .7) if c != INK and c[0] > c[2] * 2.2 and c[0] > 150 else m, a, cl) for p, c, m, a, cl in s.ops]) for s in d.sheets]; b = d.sheet('halo3', 11, 'chest'); y = low(d)
    [b.form(lock([(x, 250 + y), (x + a * .4, 170 + y), (x + a, 90 + y - abs(a) * -.2)], w, .35), c, (0, 0, .8), sh=(8, -6)) for x, a, w, c in ((-70, -50, 70, 0xF0522A), (-20, 10, 84, 0xFF9A2E), (30, 50, 64, 0xF0522A))]
@skin('boss_tide_s1', {0x2F7F96: 0xE0607A, 0x9FE3DA: 0xFFE0C8, 0x1D4C72: 0xA83A5E, 0x5FC8F0: 0xFFF0B0, 0xF0806A: 0x5FD8C8, 0x3F5E72: 0x8A4A5A, 0xFFC04A: 0x5FE0D0, **to(SEA, (0xF06A5A, 0xFFB08A, 0xC8385A, 0xFFE0B8, 0xF08A9A))})
def f(d): T = on(d, 'shell', 65); bloom(T, -66, -196, 34, 0xFFE0B8, 0x5FD8C8); bloom(T, -34, -172, 24, 0xF7A8C4, 0x5FD8C8, 1); shawl(d, 0xF08A9A, 0xFFE0C8, .96)
@skin('boss_tide_s2', {0x2F7F96: 0x2A2450, 0x9FE3DA: 0x5AFFE8, 0x1D4C72: 0x1C1838, 0x5FC8F0: 0x7AFFF0, 0xF0806A: 0xFF7AE0, 0x3F5E72: 0x1E1A3C, 0xFFC04A: 0xB8FFF0, GOLD: 0x8A7AE8, **to(SEA, (0x2E2466, 0x5AF0E0, 0x1E1844, 0x9A7AF0, 0x4A3A9A))})
def f(d): [s.ops.__setitem__(slice(None), [(p, c, (0, 0, .9) if c == rgb(0x5AFFE8) or c == rgb(0x7AFFF0) else m, a, cl) for p, c, m, a, cl in s.ops]) for s in d.sheets]; jx = halo(d, 0x5AF0E0, 'stars', 0xB8FFF8, n=9, r=168)
@skin('boss_sun_s1', {0xE3A93A: 0xB8C6DC, 0xF3E7CC: 0x4A64A8, 0xF6C445: 0xE8F0FC, GOLD: 0xD0DCEE, 0xC9412E: 0x2B3A7A, 0x8C5A2E: 0x3A4668, 0xE8662A: 0x6FC8FF, 0xFFF6C0: 0xA8ECFF, 0xF6E2A8: 0xE4F0FF, **to((0xFBE59A, 0xEE8B3A, 0xFFF4CF, 0xD9603B), (0x8FB4E8, 0x3A5AA8, 0xF0F6FF, 0x5A7AD0))})
def f(d): moon(d, 0xE4EEFF, 14, 246, 210, stars=False)
@skin('boss_sun_s2', {0xE3A93A: 0x33293A, 0xF3E7CC: 0x5E1C24, 0xF6C445: 0xE8402A, GOLD: 0x8A2A2A, 0xC9412E: 0x231A28, 0x8C5A2E: 0x1E1822, 0xE8662A: 0xFFB43A, 0xFFF6C0: 0xFF5A3A, 0xF6E2A8: 0x4A3A48, 0xFFFFFF: 0xFF6A3A, **to((0xFBE59A, 0xEE8B3A, 0xFFF4CF, 0xD9603B), (0x8C1F2E, 0xE0503A, 0x3A1A2A, 0x5E1828))})
def f(d): feathers(d, 0x2A2230, 0x8A2A2A, 1.05)
@skin('boss_umbra_s1', {0x3B2C58: 0x4A1A26, 0x241A38: 0x2A1018, 0x7A5AB8: 0xC8303E, 0xE9DDF2: 0xF6E2D0, 0x4A3570: 0x6A1E2C, 0x6A4F9C: 0x9A2A38, 0xD9CCE8: 0xF2DCD0, 0x5B4A78: 0x3A1A20, 0xF2B8FF: 0xFFC23A, 0x33234E: 0x5A1420, 0x2A1838: 0x2A0C12, **to(NIGHT, BLOOD_), 0x8B4FD0: 0xE0503A})
def f(d): moon(d, 0xE8483A, -10, 220, 190, stars=False); emblem(d, 0xFFC23A, 'gem', 6, 440, 26)
@skin('boss_umbra_s2', {0x3B2C58: 0x8AA8E8, 0x241A38: 0x6A88D0, 0x7A5AB8: 0xF7B8D8, 0xE9DDF2: 0xFFFFFF, 0x4A3570: 0xF7C8E0, 0x6A4F9C: 0xFFF6E8, 0xD9CCE8: 0xFFF2F6, 0x5B4A78: 0xF9E0A0, 0xF2B8FF: 0x5A78D8, 0x33234E: 0x7A88C8, 0x2A1838: 0x8A4A6A, 0xF6F0E2: 0xFFFFFF, **to(NIGHT, (0xF7B8D8, 0xBFD8FF, 0xFFF3C9, 0x9FC0F8, 0xE0C8FF))}, ('horns',), focus=(-10, 236, 680))
def f(d): frostcap(d, 0x6A88E0, 0xFFFFFF, .98, -34); T = on(d, 'capstars', 65); [T.form(star(x, y, 17, 7, 5), 0xFFE9A0, (0, 0, .5), ink=3.5, sh=None, hi=None) for x, y in ((-30, -258), (30, -238), (-110, -324))]
@skin('boss_chimera_s1', {0xB5713E: 0xDCE4EE, 0x8A5230: 0x9AB0C8, 0xE8B66A: 0xF8FBFF, 0xF6DCA8: 0xFFFFFF, 0xC9402A: 0x7FA8D8, 0xF08A2E: 0xE8F2FC, 0xD9B03A: 0x6F9AD0, 0xE8C04A: 0x8FB8E8, 0xC9982E: 0x4A72A8, 0x5D8F4E: 0x7AB8C8, 0x6FA35C: 0x9AD8E4, 0x7A3344: 0x5A7AB0, 0xB84A34: 0x9AC0E8, 0x8E3B4A: 0x6A8AC0, 0xD9603B: 0xB8D8F4, 0xFF8A2E: 0x4AB8FF, 0x8E3020: 0x4A6A98, 0x4A2430: 0x3A4460, 0xD9342E: 0x4A8AD0})
def f(d): halo(d, 0x9FDCF6, 'ice', y=250, r=176, n=12)
@skin('boss_chimera_s2', {0xB5713E: 0x3E9A7A, 0x8A5230: 0xC8923A, 0xE8B66A: 0xA8E0C0, 0xF6DCA8: 0xD8F4E0, 0xC9402A: 0xD9A02E, 0xF08A2E: 0xF7D06A, 0xD9B03A: 0x2E8A70, 0xE8C04A: 0x4FB894, 0xC9982E: 0x1E6A54, 0xBFD8E8: 0xE8DCB8, 0x8FC6E8: 0xD9A83C, 0xDCEBF4: 0xF6EFD8, 0x5D8F4E: 0xD9A83C, 0x6FA35C: 0xF2C85A, 0x7A3344: 0xB87A2A, 0xB84A34: 0xF2C85A, 0x8E3B4A: 0xC88A2E, 0xD9603B: 0xF7DC8A, 0xFF8A2E: 0xFF5A3A, 0x8E3020: 0x8A5A1E})
def f(d): emblem(d, 0xFF5A3A, 'gem', 8, 470, 44); shawl(d, 0xF2C85A, 0xFFF0C8, 1.12)
@skin('boss_void_s1', {0x2C2442: 0x3A1820, 0x1E182E: 0x24101A, 0x3F3460: 0x5E1E2C, 0xA56BF0: 0xFF4A3A, 0x7A54C0: 0xB82A34, 0x3A2C5E: 0x5A1622, 0xBDB2D6: 0xE8D4C4, 0xE0B0FF: 0xFFB03A, 0x6B5A86: 0x7A2A32, 0x4A3F6C: 0x4A1E28, **to((0x2E2260, 0x15102A, 0x5B2E93, 0x1B1536, 0x8B4FD0), (0x5E1220, 0x2E1018, 0xB3202E, 0x1E0A10, 0xE0405E))})
def f(d): moon(d, 0xE8382E, -10, 230, 196, stars=False)
@skin('boss_void_s2', {0x2C2442: 0xF0E8D8, 0x1E182E: 0xD8C8A8, 0x3F3460: 0xE0A83A, 0xA56BF0: 0x6FC8FF, 0x7A54C0: 0xE9B44C, 0x3A2C5E: 0xB8322E, 0xBDB2D6: 0xF6EAD8, 0xE0B0FF: 0x8FE4FF, 0x6B5A86: 0xF2C24A, 0x4A3F6C: 0xD8E4F0, **to((0x2E2260, 0x15102A, 0x5B2E93, 0x1B1536, 0x8B4FD0), (0xB8322E, 0x8C1F2E, 0xF4D06A, 0x7A1A26, 0xFFF0C0))})
def f(d): halo(d, 0xF6CE5A, 'rays', y=246, r=160, n=14); ruff(d, 0xFFFFFF, 1.2, 4)
