"""People: a head, a trunk and limbs in the standing pose, each on a loose sheet that hangs on bones."""
from pen import *
GOLD, STEEL, IRON, LEATHER, BONE = 0xE9B44C, 0xB9C3D3, 0x5D6078, 0x6A4334, 0xEFE3C6

class Doll:
    """Bones are points in the picture (x right, y down, feet near 1000); sheets are glued to one bone or bent along a chain."""
    def __init__(s, name, tall=1000): s.name, s.tall, s.bones, s.sheets, s.at = name, tall, {}, [], {}
    def bone(s, name, parent, x, y): s.bones[name] = (parent, x, y); return s
    def sheet(s, name, z, *bones, line=5): q = Sheet(name, z, line); q.bones = bones; s.sheets.append(q); return q
    def chain(s, name, parent, pts):
        """Loose joints that trail behind: capes, hair, tails."""
        for i, p in enumerate(pts): s.bone(f'{name}_{i}', parent if i == 0 else f'{name}_{i - 1}', *p[:2])
        return [f'{name}_{i}' for i in range(len(pts))]

def frame(d, near=((-104, 486), (-128, 574)), far=((112, 480), (128, 566)), wide=1.0, hip=1.0, low=0, drop=0):
    """The skeleton of a person. near and far: elbow and wrist of the two arms."""
    sn, sf = (-62 * wide, 402 + low), (72 * wide, 396 + low)
    for n, p, x, y in (('hips', '', 0, 610), ('chest', 'hips', 2, 545), ('neck', 'chest', 12, 374 + low), ('head', 'neck', 16, 352 + low),
                       ('arm_n', 'chest', *sn), ('fore_n', 'arm_n', *near[0]), ('hand_n', 'fore_n', *near[1]), ('arm_f', 'chest', *sf), ('fore_f', 'arm_f', *far[0]), ('hand_f', 'fore_f', *far[1]),
                       ('leg_n', 'hips', -30 * hip, 618), ('shin_n', 'leg_n', -52 * hip, 772), ('foot_n', 'shin_n', -66 * hip, 930), ('leg_f', 'hips', 32 * hip, 616), ('shin_f', 'leg_f', 64 * hip, 764), ('foot_f', 'shin_f', 76 * hip, 912)): d.bone(n, p, x, y + (drop * {'l': 1, 's': .5, 'f': 0}[n[0]] if n[:3] in ('leg', 'shi', 'foo') else 0))
    d.at = {k: v[1:] for k, v in d.bones.items()}; return d
def squat(d, y):
    """Short legs: everything above them comes down. frame() has already put the legs where they belong."""
    for q in d.sheets:
        if q.name[:3] != 'leg': q.ops = [(move(p, 0, y), c, m, a, tuple(move(k, 0, y) for k in cl)) for p, c, m, a, cl in q.ops]; q.box = q.box and (q.box[0], q.box[1] + y, q.box[2], q.box[3] + y)
    d.bones = {k: v if k[:3] in ('leg', 'shi', 'foo') else (v[0], v[1], v[2] + y) for k, v in d.bones.items()}; d.tip = (d.tip[0], d.tip[1] + y); return d

def leg(d, side, cloth, boot, ws=(74, 56, 38), top=.42, tall=.0, toe=92, cuff=None, heel=True, z=None, line=5):
    """A leg with a pointed boot. top: how far down the shin the boot starts."""
    a, b, c = (d.at[k + side] for k in ('leg_', 'shin_', 'foot_')); s = d.sheet('leg' + side, z or (34 if side == 'n' else 30), 'leg_' + side, 'shin_' + side, 'foot_' + side, line=line); k = 1 if side == 'n' else .93
    s.form(tube([a, b, c], [w * k for w in ws]), cloth if side == 'n' else dark(cloth, .22)); s.line([(b[0] - 14, b[1] - 18), (b[0] + 6, b[1] - 8), (b[0] + 18, b[1] - 16)], 4)
    t = (b[0] + (c[0] - b[0]) * top, b[1] + (c[1] - b[1]) * top); col = boot if side == 'n' else dark(boot, .2); w0 = (ws[1] + (ws[2] - ws[1]) * top) * k
    x, y = c; g = y + 58
    shaft = shape([(t[0] - w0 * .62, t[1] - 10, 1), (x - ws[2] * .56, y - 30), (x - ws[2] * .72, y + 24), (x - ws[2] * .66, g, 1), (x + toe * .5, g, 1), (x + toe * k, g - 7, 1), (x + toe * .52, y + 26), (x + ws[2] * .52, y - 12), (t[0] + w0 * .62, t[1] - 16, 1)])
    s.form(shaft, col); s.line([(x - ws[2] * .5, y - 6), (x, y + 6), (x + ws[2] * .5, y - 10)], 4); s.line([(x + 6, g - 10), (x + toe * .5, g - 12), (x + toe * .85, g - 9)], 3)
    if heel: s.form(poly([(x - ws[2] * .66, g - 4), (x - ws[2] * .1, g - 4), (x - ws[2] * .3, g + 9), (x - ws[2] * .7, g + 9)]), dark(col, .5), sh=None, hi=None)
    if cuff is not None:
        s.form(shape([(t[0] - w0 * .74, t[1] - 24, 1), (t[0], t[1] - 14), (t[0] + w0 * .76, t[1] - 32, 1), (t[0] + w0 * .68, t[1] + 6, 1), (t[0], t[1] + 18), (t[0] - w0 * .66, t[1] + 12, 1)]), cuff)
    return s

def fist(s, x, y, a, skin, r=24):
    """A closed hand seen from the side; a: direction of the knuckles."""
    p = shape([rot(q, a) for q in ((-r * .8, -r * .8), (r * .5, -r * .95), (r * 1.05, -r * .3), (r * .95, r * .7), (0, r * .95), (-r * .95, r * .4))]); s.form(move(p, x, y), skin, sh=(7, -6), hi=(3, 3))
    for i in (-.25, .3): s.line([(x + q[0], y + q[1]) for q in (rot((r * .25, r * i), a), rot((r * .95, r * (i - .05)), a))], 3.4)
    return p

def arm(d, side, sleeve, skin, glove=None, ws=(54, 42, 30), z=None, hand=True, cuff=None, line=5, bare=0, r=24, extra=None):
    a, b, c = (d.at[k + side] for k in ('arm_', 'fore_', 'hand_')); s = d.sheet('arm' + side, z or (74 if side == 'n' else 20), 'arm_' + side, 'fore_' + side, 'hand_' + side, line=line); f = (lambda c: c) if side == 'n' else (lambda c: dark(c, .22))
    s.form(tube([a, b, c], ws), f(sleeve))
    ang = math.degrees(math.atan2(c[1] - b[1], c[0] - b[0]))
    if glove is not None:
        t = .3; p = (b[0] + (c[0] - b[0]) * t, b[1] + (c[1] - b[1]) * t); s.form(tube([p, ((p[0] + c[0]) / 2, (p[1] + c[1]) / 2), c], (ws[1] * 1.12, ws[1] * .95, ws[2] * 1.12), cap=False), f(glove))
    if cuff is not None:
        n = rot((0, 1), ang); q = (b[0] + (c[0] - b[0]) * .34, b[1] + (c[1] - b[1]) * .34); w = ws[1] * .74; u = rot((1, 0), ang)
        s.form(poly([(q[0] + n[0] * w - u[0] * 9, q[1] + n[1] * w - u[1] * 9), (q[0] - n[0] * w - u[0] * 9, q[1] - n[1] * w - u[1] * 9), (q[0] - n[0] * w * .92 + u[0] * 9, q[1] - n[1] * w * .92 + u[1] * 9), (q[0] + n[0] * w * .92 + u[0] * 9, q[1] + n[1] * w * .92 + u[1] * 9)]), f(cuff), sh=(5, -4), hi=(2, 2))
    if extra: extra(s, a, b, c)
    if hand: fist(s, c[0] + u0(ang)[0] * r * .7, c[1] + u0(ang)[1] * r * .7, ang, f(glove if glove is not None and hand == 'glove' else skin), r)
    return s
def u0(a): return math.cos(math.radians(a)), math.sin(math.radians(a))

# ---- the head; its own origin is the top of the neck, chin at about y = 0
def eye(s, x, y, w, h, iris, tilt=0, lid=0, lash=1.0, glow=0, white=0xFBF3E4, look=.1, shadow=None):
    """An eye of the drawn kind: heavy lash, tall iris, two lights. tilt lifts the outer corner, lid closes it from above."""
    o = -1 if w > 0 else 1; w = abs(w); L, R = x - w / 2, x + w / 2; tl, tr = (-tilt, tilt) if o < 0 else (tilt, -tilt)
    top = [(L, y + h * .1 + tl), (x - w * .22, y - h * .5 + lid + tl * .5), (x + w * .24, y - h * .48 + lid + tr * .5), (R, y + h * .06 + tr)]
    if shadow is not None: s.raw(shape([(L - 5, y + h * .22 + tl), (x - w * .2, y - h * .78 + lid), (x + w * .3, y - h * .74 + lid), (R + 6, y + tr), (x + w * .2, y + h * .66), (x - w * .2, y + h * .64)]), shadow, a=.55)
    ball = shape([(p[0], p[1], i in (0, 3)) for i, p in enumerate(top)] + [(x + w * .22, y + h * .44), (x - w * .16, y + h * .46)])
    s.raw(ball, white if not glow else iris, (0, 0, glow))
    with s.clip(ball):
        ix = x + w * look; s.raw(disc(ix, y + h * .02, w * .27, h * .5), dark(iris, .5), (0, 0, glow)); s.raw(disc(ix, y + h * .1, w * .2, h * .38), iris, (0, 0, glow))
        if not glow: s.raw(disc(ix, y + h * .02, w * .1, h * .2), INK)
        s.raw(disc(ix - w * .1, y - h * .16, w * .085, h * .13), (255, 255, 255)); s.raw(disc(ix + w * .12, y + h * .25, w * .05, h * .07), (255, 255, 255), a=.85)
        s.raw(move(shape(top + [(R + 9, y - h), (L - 9, y - h)]), 0, 0), INK, a=0)
    k = 8.5 * lash; out = L if o < 0 else R; flick = (out + o * (9 * lash if lash > 1 else 2), y + h * .1 - 7 * lash + (tl if o < 0 else tr)); pts = ([flick] + top) if o < 0 else (top + [flick]); s.line(pts, k, ends=(.25, .3), belly=.4)
    s.line([(x - w * .3, y + h * .46), (x + w * .05, y + h * .52), (x + w * .32, y + h * .4)], 2.8)

def brow(s, x, y, w, c, a=0, t=9): s.line([rot((x - w / 2, y), a, (x, y)), rot((x, y - 6), a, (x, y)), rot((x + w / 2, y + 2), a, (x, y))], t, dark(c, .45), ends=(.35, .1), belly=.35)

FACE = [(-62, -96), (-54, -48), (-20, -14), (30, 12), (52, -6), (74, -42), (84, -78), (80, -118), (66, -166), (8, -196), (-56, -170), (-76, -126)]
def head(d, skin, iris, hair, k=1.0, jaw=0, brows=(0, 0), tilt=3, lid=0, lash=.7, mouth='calm', ear='man', shadow=None, glow=0, face=None, nose=1, brow_t=9, eyes=True, eh=1.0, white=0xFBF3E4, neck=True, neck_w=42, z=56, mark=None, blush=.12, bald=False):
    """k: size of the head. jaw > 0 makes the chin broad, < 0 pointed."""
    ox, oy = d.at['head']; h = d.sheet('head', z, 'head', line=5 / k); e = d.sheet('eyes', z + 1, 'head', line=4 / k); T = Doubled(h, ox, oy, k); E = Doubled(e, ox, oy, k); R = Doubled(d.sheet('brows', 61, 'head', line=4 / k), ox, oy, k)
    if neck: n = d.sheet('neck', 48, 'neck'); n.form(tube([(ox - 6, oy + 48), (ox + 2, oy - 26)], (neck_w * 1.2, neck_w)), dark(skin, .3), sh=(9, -5), hi=None)
    if ear == 'elf': T.form(shape([(-52, -96, 1), (-92, -120), (-150, -168, 1), (-104, -84), (-58, -62, 1)]), skin); T.line([(-62, -90), (-96, -112), (-126, -142)], 4)
    f = [(p[0] + (jaw * (.6 if p[0] > 20 else -.6) if -60 < p[1] < 0 else 0), p[1]) for p in (face or FACE)]; path = shape(f); T.form(path, skin, sh=(17, -9), hi=None, k=.3)
    if ear == 'man': T.form(shape([(-56, -104, 1), (-76, -112), (-82, -86), (-66, -62), (-54, -62, 1)]), skin, sh=(6, -4), hi=None); T.line([(-62, -98), (-72, -94), (-66, -78)], 3)
    with T.clip(path):
        T.raw(shape([(60, -40), (84, -52), (90, -30), (70, -22)]), (214, 84, 96), a=blush); T.raw(shape([(-20, -36), (8, -46), (18, -30), (-6, -22)]), (214, 84, 96), a=blush * .8)
        if not bald: T.raw(shape([(-70, -200), (90, -200), (92, -132), (60, -124), (20, -130), (-20, -122), (-50, -104), (-74, -60)]), dark(skin, .32), a=.8)      # the hair keeps the brow in the dark
        if mark: mark(T)
    if nose: T.raw(poly([(54, -86), (68, -45), (54, -40)]), dark(skin, .28)); T.line([(56, -70), (70, -45), (58, -39)], 4.6, ends=(.05, .4), belly=.7)
    m = {'calm': [(30, -25), (46, -21), (60, -26)], 'smile': [(26, -30), (44, -18), (62, -31)], 'grim': [(30, -20), (46, -25), (60, -19)], 'smirk': [(28, -22), (46, -20), (64, -33)]}.get(mouth)
    if m: T.line(m, 5, ends=(.2, .2)); T.line([(40, -12), (48, -11), (54, -13)], 2.6, dark(skin, .5))
    if mouth == 'open': q = T.form(shape([(28, -30, 1), (46, -34), (64, -32, 1), (56, -12), (38, -10)]), 0x6B1D2A, ink=3.5, sh=None, hi=None)
    if mouth == 'grit': T.form(shape([(26, -32, 1), (46, -30), (66, -34, 1), (60, -16, 1), (44, -13), (30, -16, 1)]), 0xF4EBDC, ink=3.5, sh=None, hi=None); T.line([(28, -24), (46, -22), (62, -25)], 3); [T.line([(x, -31), (x + 1, -15)], 2.4) for x in (36, 46, 55)]
    if mouth == 'tusks': T.line([(20, -22), (46, -27), (68, -24)], 6); [T.form(shape([(x - 7, -22, 1), (x + 1, -48, 1), (x + 8, -22, 1)]), 0xF3E7C8, ink=3.5, sh=(3, -2), hi=None) for x in (28, 62)]
    if eyes: eye(E, 13, -80, 44, 42 * eh, iris, tilt, lid, lash, glow, white, shadow=shadow); eye(E, 67, -82, -28, 40 * eh, iris, tilt, lid, lash, glow, white, look=.04, shadow=shadow)
    if brow_t: brow(R, 10, -118, 54, hair, brows[0], brow_t); brow(R, 68, -118, 32, hair, -brows[1] if len(brows) > 1 else 0, brow_t * .85)
    return T, E

class Doubled:
    """Draws on a sheet from another origin and at another size."""
    def __init__(s, sheet, x, y, k=1.0, flip=False): s.s, s.x, s.y, s.k = sheet, x, y, k; s.m = skia.Matrix(); s.m.setScale(-k if flip else k, k); s.m.postTranslate(x, y); s.f = -1 if flip else 1
    def p(s, path): return _by_(path, s.m)
    def q(s, pts): return [(s.x + v[0] * s.k * s.f, s.y + v[1] * s.k) + tuple(v[2:]) for v in pts]
    def form(s, path, c, *a, ink=None, sh=(11, -9), hi=(5, 4), **k): f = lambda v: v and (v[0] * s.k, v[1] * s.k); s.s.form(s.p(path), c, *a, ink=(s.s.nib if ink is None else ink) * s.k, sh=f(sh), hi=f(hi), **k); return path
    def raw(s, path, c, *a, **k): s.s.raw(s.p(path), c, *a, **k)
    def line(s, pts, w=5, *a, **k): s.s.line(s.q(pts), w * s.k, *a, **k)
    def glass(s, path, *a, ink=None, lead=4, **k): s.s.glass(s.p(path), *a, ink=(s.s.nib if ink is None else ink) * s.k, lead=lead * s.k, **k)
    def clip(s, path): s.s.clip(s.p(path)); return s
    def outline(s, path, w=None, c=INK): s.s.outline(s.p(path), (s.s.nib if w is None else w) * s.k, c)
    def __enter__(s): return s
    def __exit__(s, *_): s.s.clips.pop()
def _by_(p, m): q = skia.Path(p); q.transform(m); return q

def mane(T, c, cap, locks, lines=(), m=(0, 0, 0), sh=(12, -8)):
    """Hair as one mass: a cap and strands with sharp tips, then a few strokes along the flow."""
    parts = ([shape(cap)] if cap else []) + [lock(p, w) for p, w in locks]; whole = join(*parts); T.form(whole, c, m, sh=sh, hi=(4, 5))
    for l in lines: T.line(l, 4, dark(c, .55), m=m)
    return whole

def cape(d, pts, widths, c, lining=None, z=8, name='cape', parent='chest', glass=None, m=(0, 0, 0), jag=True, seed=1, folds=2, line=5.5, n=16):
    """Cloth down the back: pts is its middle line from the shoulders to the hem."""
    ch = d.chain(name, parent, pts); s = d.sheet(name, z, *ch, line=line); q = sample(pts, 6)
    def w(t): t *= len(widths) - 1; i = min(int(t), len(widths) - 2); f = t - i; return widths[i] + (widths[i + 1] - widths[i]) * f
    body = ribbon(pts, w); a, b = q[-6], q[-1]; dx, dy = b[0] - a[0], b[1] - a[1]; l = math.hypot(dx, dy); ux, uy = dx / l, dy / l; W = widths[-1]
    if jag:                                                                       # a hem of long teeth
        k = 5; t = [(b[0] - uy * W * v, b[1] + ux * W * v) for v in [i / k - .5 for i in range(k + 1)]]; r = random.Random(seed); hem = [(t[0][0] - ux * 20, t[0][1] - uy * 20)]
        for i in range(k): m0 = ((t[i][0] + t[i + 1][0]) / 2, (t[i][1] + t[i + 1][1]) / 2); L = r.uniform(26, 62); hem += [t[i], (m0[0] + ux * L, m0[1] + uy * L)]
        hem += [t[-1], (t[-1][0] - ux * 20, t[-1][1] - uy * 20)]; body = join(body, poly(hem))
    if glass: s.glass(body, glass, n, seed, 5, m)
    else: s.form(body, c, m, sh=(20, -10))
    for i in range(folds):
        v = (i + 1) / (folds + 1) - .5; f = []
        for j in range(2, len(q), max(1, len(q) // 7)): a, b2 = q[max(0, j - 1)], q[min(len(q) - 1, j + 1)]; dx, dy = b2[0] - a[0], b2[1] - a[1]; l = math.hypot(dx, dy) or 1; ww = w(j / len(q)) * v; f.append((q[j][0] - dy / l * ww, q[j][1] + dx / l * ww))
        if len(f) > 2: s.line(f[1:], 6 if not glass else 7, INK if glass else dark(c, .6), ends=(.05, .3), belly=.8)
    return s

def sword(d, a, L, w=34, blade=STEEL, edge=None, guard=GOLD, grip=0x3A2430, side='n', z=72, tip=.16, glow=0, m=(0, 0, 0), name='weapon', kind='long', gem=None):
    """a: direction of the blade in degrees (0 = right, -90 = up)."""
    x, y = d.at['hand_' + side]; b = d.at['fore_' + side]; g = math.degrees(math.atan2(y - b[1], x - b[0])); x += u0(g)[0] * 17; y += u0(g)[1] * 17
    s = d.sheet(name, z, 'hand_' + side); T = lambda p: move(turn(p, a), x, y); t = lambda p: [(x + v[0], y + v[1]) for v in (rot(q, a) for q in p)]
    s.form(T(box(-44, -7, 84, 14, 5)), grip, sh=(3, -3), hi=None); s.form(T(disc(-48, 0, 12)), guard, sh=(4, -4), hi=(2, 2))
    if kind == 'long': p = poly([(38, -w * .42), (L * (1 - tip), -w * .5), (L, 0), (L * (1 - tip), w * .5), (38, w * .42)])
    elif kind == 'curved': p = shape([(36, -w * .3, 1), (L * .5, -w * .7), (L, -w * 1.6, 1), (L * .62, w * .35), (36, w * .4, 1)])
    else: p = shape([(36, -w * .5, 1), (L * .4, -w * .36), (L * .8, -w * .62), (L, 0, 1), (L * .8, w * .62), (L * .4, w * .36), (36, w * .5, 1)])
    s.form(T(p), blade, m, sh=None, hi=None)
    if kind != 'curved':
        with s.clip(T(p)): s.raw(T(poly([(30, 0), (L, 0), (L, w), (30, w)])), dark(blade, .3), m)
        s.line(t([(46, 0), (L * .5, 0), (L * .93, 0)]), 4, ends=(.5, .1))
    if edge is not None:
        with s.clip(T(p)): s.raw(cut(T(p), move(size(T(p), .985, x, y), *[v * w * .2 for v in rot((0, 1), a)])), edge, (0, 0, glow)); s.raw(cut(T(p), move(T(p), *[-v * w * .17 for v in rot((0, 1), a)])), edge, (0, 0, glow))
    s.form(T(shape([(26, -w * 1.15, 1), (44, -w * .5), (44, w * .5), (26, w * 1.15, 1), (28, w * .4), (28, -w * .4)])), guard, sh=(5, -4), hi=(2, 2))
    if gem is not None: s.form(T(star(35, 0, 15, 8)), gem, (0, 0, .6), ink=3, sh=None, hi=None)
    d.tip = t([(L, 0)])[0]; return s

# ---- clothes
def trunk(d, c, kind='man', m=(0, 0, 0), sh=(20, -8), z=40, wide=1.0, waist=1.0, line=5):
    s = d.sheet('body', z, 'chest', 'hips', line=line); n = d.at['neck'][1] - 374; W, V = wide, waist
    if kind == 'man': p = [(-34 * W, 372 + n), (-84 * W, 392 + n), (-72 * W, 470), (-46 * V, 556), (-58, 640, 1), (60, 640, 1), (46 * V, 552), (80 * W, 462), (92 * W, 388 + n), (42 * W, 368 + n)]
    else: p = [(-24 * W, 374 + n), (-70 * W, 392 + n), (-62 * W, 452), (-34 * V, 536), (-56, 640, 1), (58, 640, 1), (32 * V, 532), (74 * W, 470), (70 * W, 432), (80 * W, 388 + n), (34 * W, 370 + n)]
    s.form(shape(p), c, m, sh=sh); s.path = shape(p); return s
def belt(s, c=0x8A5136, y=566, w=60, buckle=GOLD, m=(0, 0, 0)):
    s.form(shape([(-w, y, 1), (0, y + 14), (w - 2, y - 4, 1), (w + 2, y + 24, 1), (0, y + 44), (-w - 4, y + 32, 1)]), c, m, sh=(6, -6))
    if buckle is not None: s.form(turn(box(-4, y + 5, 38, 36, 7), 0), buckle, sh=(6, -5)); s.form(box(6, y + 14, 18, 18, 3), dark(c, .3), ink=3, sh=None, hi=None)
def robe(d, c, top=62, hem=190, end=962, m=(0, 0, 0), trim=None, stripes=None, glass=None, z=44, lean=-20, folds=4, name='robe', slit=False, y=592, jag=0, seed=1, n=20, line=5):
    """A long skirt that swings from the hips."""
    ch = d.chain(name, 'hips', [(0, y), (lean * .4, y + (end - y) * .5), (lean, end)]); s = d.sheet(name, z, *ch, line=line); L, R, k = lean - hem, lean + hem, (end - y); r = random.Random(seed)
    bot = [(L, end - 14, 1), (L + hem * .5, end + 10), (lean, end + 16), (R - hem * .45, end + 8), (R, end - 20, 1)]
    if jag:
        bot = []; t = 9
        for i in range(t): x = L + (R - L) * i / (t - 1); bot.append((x, end - (0 if i % 2 else jag * r.uniform(.5, 1.1)), 1))
    p = shape([(-top, y, 1), (-top - (hem - top) * .28 + lean * .3, y + k * .34), (L + hem * .16, y + k * .76)] + bot + [(R - hem * .16, y + k * .74), (top + (hem - top) * .24 + lean * .3, y + k * .32), (top, y - 4, 1), (0, y + 12)])
    if glass: s.glass(p, glass, n, seed, 5, m)
    else: s.form(p, c, m, sh=(24, -8))
    if stripes is not None:
        with s.clip(p):
            for i in range(-3, 4):
                a, b = i * top / 3.4, i * hem / 3.4; w0, w1 = top / 6.5, hem / 6.5; s.raw(poly([(a - w0 / 2, y - 6), (a + w0 / 2, y - 6), (b + lean + w1 / 2, end + 30), (b + lean - w1 / 2, end + 30)]), stripes, m)
            s.raw(cut(p, move(p, 26, -8)), (28, 12, 50), a=.4)
    for i in range(folds): t = (i + .7) / folds * 2 - 1; s.line([(t * top * .7, y + k * .16), (t * hem * .52 + lean * .5, y + k * .55), (t * hem * .8 + lean, end - 26)], 5.5, dark(c, .62) if not glass else INK, ends=(.05, .4), belly=.8)
    if trim is not None:
        with s.clip(p): s.raw(shape([(L - 20, end - 52), (lean, end - 26), (R + 20, end - 58), (R + 30, end + 40, 1), (L - 30, end + 40, 1)]), trim); s.line([(L - 10, end - 50), (lean, end - 25), (R + 10, end - 56)], 6, ends=(1, 1))
        s.outline(cut(p, size(p, .999)), 0)
    return s
def pads(d, side, c, layers=3, spike=None, trim=None, k=1.0, z=None, m=(0, 0, 0)):
    x, y = d.at['arm_' + side]; p = d.sheet('pad_' + side, z or (76 if side == 'n' else 41), 'arm_' + side); f = 1 if side == 'n' else -1
    for i in range(layers):
        q = -22 * i; g = shape([(x + v[0] * f * k, y + v[1] * k) + v[2:] for v in ((-54 + i * 5, 26 + q, 1), (-52 + i * 4, -14 + q), (-2, -40 + q), (42 - i * 3, -16 + q), (44 - i * 4, 20 + q, 1), (0, 8 + q))]); p.form(g, mix(c, (255, 240, 210), i * .1), m, sh=(10, -8))
        if trim is not None: p.line([(x + v[0] * f * k, y + v[1] * k) for v in ((-50 + i * 5, 21 + q), (0, 3 + q), (41 - i * 4, 15 + q))], 7, trim, ends=(.8, .8))
    if spike is not None:
        for a, b in ((-30, 116), (6, 86)): p.form(lock([(x + a * f * k, y - (layers - 1) * 20 * k - 14), (x + (a - 18) * f * k, y - (layers - 1) * 20 * k - b * .6), (x + (a - 20) * f * k, y - (layers - 1) * 20 * k - b)], 30 * k, .15), spike, sh=(5, -3))
    return p
def rose(s, x, y, r, colors, n=12, m=(0, 0, 0), lead=5, rim=GOLD, seed=2, core=None):
    """A round church window."""
    q = random.Random(seed); s.form(disc(x, y, r), rim, sh=(8, -6)); s.raw(disc(x, y, r * .9), INK)
    for j, (a, b, k) in enumerate(((.66, .87, n), (.3, .62, n // 2))):
        for i in range(k):
            t0, t1 = (i + (.5 if j else 0)) * 2 * math.pi / k, (i + 1 + (.5 if j else 0)) * 2 * math.pi / k; g = lead / r; mid = (t0 + t1) / 2; P = lambda t, u: (x + r * u * math.cos(t), y + r * u * math.sin(t))
            pane = shape([P(t0 + g / b, a, ) + (1,), P(t0 + g / b, b * .94) + (1,), P(mid, b * 1.02), P(t1 - g / b, b * .94) + (1,), P(t1 - g / b, a) + (1,), P(mid, a * (1.05 if j == 0 else .8))]); c = mix(colors[(i + j) % len(colors)], (255, 250, 230), q.uniform(0, .25)); s.raw(pane, c, m); s.raw(cut(pane, move(pane, 5, -4)), dark(c, .25), m)
    s.form(disc(x, y, r * .2), core or colors[0], m, ink=lead, sh=(6, -4))
def staff(d, a, up, down, c=0x5A3B34, w=15, side='n', z=72, crook=None, top=None, wrap=GOLD):
    """A long shaft through the hand; top draws what sits on its end."""
    x, y = d.at['hand_' + side]; b = d.at['fore_' + side]; g = math.degrees(math.atan2(y - b[1], x - b[0])); x += u0(g)[0] * 16; y += u0(g)[1] * 16; s = d.sheet('weapon', z, 'hand_' + side)
    t = lambda p: [(x + v[0], y + v[1]) + tuple(q[2:]) for q in p for v in (rot(q, a),)]
    s.form(tube(t([(-down, 0), (-down * .4, 4), (up * .4, -3), (up, 0)]), (w * .8, w, w, w * .95)), c, sh=(4, -3), hi=(2, 2))
    if crook: s.form(tube(t(crook), [w] * (len(crook) - 1) + [w * .4]), c, sh=(4, -3), hi=(2, 2))
    if wrap is not None:
        for v in (up * .82, 46, -40): s.form(tube(t([(v - 6, 0), (v + 6, 0)]), (w * 1.5, w * 1.5), cap=False), wrap, ink=4, sh=(3, -2), hi=None)
    d.tip = t([(up, 0)])[0]
    if top: top(s, *d.tip, t)
    return s
def shard(s, x, y, w, h, a, c, m=(0, 0, 0), glow=.5, ink=None):
    """A cut crystal, three facets."""
    f = lambda p: poly([(x + v[0], y + v[1]) for v in (rot(q, a) for q in p)]); s.form(f([(-w / 2, 0), (-w * .42, -h * .62), (0, -h), (w * .46, -h * .56), (w / 2, 0)]), c, m[:2] + (glow,), ink=ink, sh=None, hi=None)
    s.raw(f([(-w / 2, 0), (-w * .42, -h * .62), (0, -h), (-w * .1, -h * .5), (-w * .12, 0)]), dark(c, .35), m[:2] + (glow * .5,)); s.raw(f([(w * .46, -h * .56), (w / 2, 0), (w * .24, 0), (w * .22, -h * .5), (0, -h)]), lite(c, .5), m[:2] + (glow,)); s.line([(x + v[0], y + v[1]) for v in (rot(q, a) for q in ((0, -h * .94), (-w * .1, -h * .5), (-w * .12, -2)))], 2.6)
def horn(T, p, w, c=BONE, rings=4, m=(0, 0, 0)):
    b = lock(p, w, .06); T.form(b, c, m, sh=(6, -6), hi=(3, 3)); q = sample(p, 3)
    for i in range(1, rings + 1): j = int(len(q) * i / (rings + 2)); a, e = q[j], q[min(len(q) - 1, j + 3)]; dx, dy = e[0] - a[0], e[1] - a[1]; l = math.hypot(dx, dy) or 1; v = w * .42 * (1 - i / (rings + 2)); T.line([(a[0] - dy / l * v, a[1] + dx / l * v), (a[0] + dx / l * 5, a[1] + dy / l * 5), (a[0] + dy / l * v, a[1] - dx / l * v)], 3.4)
def curl(T, x, y, r, w, c=INK, turns=1.4, a0=0, way=1): T.line(spiral(x, y, r, turns, a0, way), w, c, ends=(.25, .7), belly=.6)
