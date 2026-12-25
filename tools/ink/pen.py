"""The pen: bold ink lines of changing weight, flat two-tone colour and leaded glass, drawn with skia.
Every form is drawn twice: once in colour, once into a mask (red = first element colour, green = second, blue = glow)."""
import math, random, skia

INK = (28, 17, 30)

SWAP = {}                                                                           # a skin's other colours, looked up as a number enters the pen
def rgb(c):
    if isinstance(c, int): c = SWAP.get(c, c); return ((c >> 16) & 255, (c >> 8) & 255, c & 255)
    return tuple(c)
def mix(a, b, t): a, b = rgb(a), rgb(b); return tuple(a[i] + (b[i] - a[i]) * t for i in range(3))
def dark(c, k=.42): return mix(mix(c, (34, 16, 58), k), (0, 0, 0), k * .18)        # shadows lean to violet
def lite(c, k=.42): return mix(c, (255, 246, 214), k)
def paint(c, a=1.0, **k): c = rgb(c); return skia.Paint(AntiAlias=True, Color=skia.Color(*[int(max(0, min(255, v))) for v in c], int(255 * a)), **k)
def rot(p, a, o=(0, 0)): s, c = math.sin(math.radians(a)), math.cos(math.radians(a)); x, y = p[0] - o[0], p[1] - o[1]; return (o[0] + x * c - y * s, o[1] + x * s + y * c)

# ---- curves
def _dirs(p, close):
    n = len(p); d = []
    for i in range(n):
        if len(p[i]) > 2 and p[i][2]: d.append((0, 0)); continue
        a = p[(i - 1) % n] if close or i > 0 else p[i]; b = p[(i + 1) % n] if close or i < n - 1 else p[i]
        x, y = b[0] - a[0], b[1] - a[1]; l = math.hypot(x, y) or 1; d.append((x / l, y / l))
    return d
def _segs(p, close, k=.36):
    d = _dirs(p, close); n = len(p)
    for i in range(n if close else n - 1):
        a, b = p[i], p[(i + 1) % n]; l = math.hypot(b[0] - a[0], b[1] - a[1]) * k; e = d[(i + 1) % n]
        yield (a[0], a[1]), (a[0] + d[i][0] * l, a[1] + d[i][1] * l), (b[0] - e[0] * l, b[1] - e[1] * l), (b[0], b[1])
def shape(p, close=True):
    """A soft outline through the points; a third value of 1 makes a point a corner."""
    b = skia.PathBuilder(); b.moveTo(p[0][0], p[0][1])
    for _, c, d, e in _segs(p, close): b.cubicTo(*c, *d, *e)
    if close: b.close()
    return b.detach()
def poly(p):
    b = skia.PathBuilder(); b.moveTo(*p[0][:2])
    for q in p[1:]: b.lineTo(*q[:2])
    b.close(); return b.detach()
def sample(p, step=5, close=False):
    out = []
    for a, b, c, d in _segs(p, close):
        n = max(3, int(math.dist(a, d) / step))
        for i in range(n):
            t = i / n; u = 1 - t; out.append(tuple(u ** 3 * a[j] + 3 * u * u * t * b[j] + 3 * u * t * t * c[j] + t ** 3 * d[j] for j in (0, 1)))
    out.append(p[0][:2] if close else p[-1][:2]); return out
def ribbon(p, width):
    """A body along a line; width is a function of 0..1."""
    q = sample(p, 4); n = len(q); l, r = [], []
    for i in range(n):
        a, b = q[max(0, i - 1)], q[min(n - 1, i + 1)]; x, y = b[0] - a[0], b[1] - a[1]; m = math.hypot(x, y) or 1; w = width(i / (n - 1)) / 2
        l.append((q[i][0] - y / m * w, q[i][1] + x / m * w)); r.append((q[i][0] + y / m * w, q[i][1] - x / m * w))
    return poly(l + r[::-1])
def tube(p, ws, cap=True):
    """A limb with a width at every point, evenly spread; round at the ends."""
    def w(t): t *= len(ws) - 1; i = min(int(t), len(ws) - 2); f = t - i; f = f * f * (3 - 2 * f); return ws[i] + (ws[i + 1] - ws[i]) * f
    b = ribbon(p, w)
    if cap:
        for q, v in ((p[0], ws[0]), (p[-1], ws[-1])):
            if v > 3: b = join(b, disc(q[0], q[1], v / 2))
    return b
def lock(p, w, belly=.35):
    """A strand: thick near its root, a sharp tip."""
    return ribbon(p, lambda t: w * (t / belly) ** .6 if t < belly else w * max(0, (1 - t) / (1 - belly)) ** .8)
def disc(x, y, r, ry=None): return skia.Path.Oval(skia.Rect.MakeLTRB(x - r, y - (ry or r), x + r, y + (ry or r)))
def box(x, y, w, h, r=0): return skia.Path.RRect(skia.RRect.MakeRectXY(skia.Rect.MakeXYWH(x, y, w, h), r, r))
def star(x, y, r, q, n=4, turn=0): return poly([(x + (r if i % 2 == 0 else q) * math.sin(i * math.pi / n + turn), y - (r if i % 2 == 0 else q) * math.cos(i * math.pi / n + turn)) for i in range(2 * n)])
def _by(p, m): q = skia.Path(p); q.transform(m); return q
def move(p, x, y): return _by(p, skia.Matrix.Translate(x, y))
def turn(p, a, x=0, y=0): m = skia.Matrix(); m.setRotate(a, x, y); return _by(p, m)
def size(p, k, x=0, y=0, ky=None): m = skia.Matrix(); m.setScale(k, k if ky is None else ky, x, y); return _by(p, m)
def join(*ps):
    r = ps[0]
    for q in ps[1:]: r = skia.Op(r, q, skia.PathOp.kUnion_PathOp) or r
    return r
def cut(a, b): return skia.Op(a, b, skia.PathOp.kDifference_PathOp) or a
def meet(a, b): return skia.Op(a, b, skia.PathOp.kIntersect_PathOp) or a
def spiral(x, y, r, turns=1.6, a0=0, way=1, end=.1): return [(x + r * (1 - (1 - end) * t) * math.cos(a0 + way * t * turns * 2 * math.pi), y + r * (1 - (1 - end) * t) * math.sin(a0 + way * t * turns * 2 * math.pi)) for t in [i / (turns * 10) for i in range(int(turns * 10) + 1)]]
def cells(box, n, seed, jitter=.9):
    """Shards that fill a box (Voronoi), as point lists."""
    r = random.Random(seed); x0, y0, x1, y1 = box; k = max(1, round(math.sqrt(n * (x1 - x0) / max(1, y1 - y0)))); m = max(1, round(n / k)); dots = []
    for j in range(m):
        for i in range(k): dots.append((x0 + (i + .5 + (.5 if j % 2 else 0) + r.uniform(-.5, .5) * jitter) * (x1 - x0) / k, y0 + (j + .5 + r.uniform(-.5, .5) * jitter) * (y1 - y0) / m))
    out = []
    for i, a in enumerate(dots):
        c = [(x0 - 9, y0 - 9), (x1 + 9, y0 - 9), (x1 + 9, y1 + 9), (x0 - 9, y1 + 9)]
        for j, b in enumerate(dots):
            if i == j or not c: continue
            nx, ny = b[0] - a[0], b[1] - a[1]; mid = ((a[0] + b[0]) / 2 * nx + (a[1] + b[1]) / 2 * ny); o = []
            for q in range(len(c)):
                p, s = c[q], c[(q + 1) % len(c)]; dp, ds = p[0] * nx + p[1] * ny - mid, s[0] * nx + s[1] * ny - mid
                if dp <= 0: o.append(p)
                if dp * ds < 0: t = dp / (dp - ds); o.append((p[0] + (s[0] - p[0]) * t, p[1] + (s[1] - p[1]) * t))
            c = o
        if len(c) > 2: out.append(c)
    return out

class Sheet:
    """One loose layer of a picture. Forms are remembered and drawn later at any size."""
    def __init__(s, name='', z=0, line=5): s.name, s.z, s.nib, s.ops, s.box, s.clips = name, z, line, [], None, []
    def _grow(s, r):
        r = (r.left(), r.top(), r.right(), r.bottom())
        for q in s.clips: c = q.getBounds(); r = (max(r[0], c.left()), max(r[1], c.top()), min(r[2], c.right()), min(r[3], c.bottom()))
        if r[0] < r[2] and r[1] < r[3]: s.box = r if s.box is None else (min(r[0], s.box[0]), min(r[1], s.box[1]), max(r[2], s.box[2]), max(r[3], s.box[3]))
    def raw(s, path, c, m=(0, 0, 0), a=1.0):
        s.ops.append((path, rgb(c), m, a, tuple(s.clips))); s._grow(path.getBounds())
    def clip(s, path): s.clips.append(path); return s
    def __enter__(s): return s
    def __exit__(s, *_): s.clips.pop()
    def outline(s, path, w=None, c=INK):
        w = s.nib if w is None else w
        if w <= 0: return
        p = paint(c, Style=skia.Paint.kStrokeAndFill_Style, StrokeWidth=w * 1.7, StrokeJoin=skia.Paint.kRound_Join); o = skia.Path(); p.getFillPath(path, o)
        s.raw(o, c); s.raw(move(o, -w * .28, w * .42), c)                          # the line is heavier where the light does not reach
    def form(s, path, c, m=(0, 0, 0), ink=None, sh=(11, -9), hi=(5, 4), k=.42, h=.42):
        """Ink around, one flat colour, one shadow, one thin light."""
        s.outline(path, ink); s.raw(path, c, m)
        if sh: s.raw(cut(path, move(path, *sh)), dark(c, k), m)
        if hi: s.raw(cut(path, move(path, -hi[0], hi[1])), lite(c, h), m)
        return path
    def line(s, p, w=5, c=INK, ends=(.1, .1), belly=.45, m=(0, 0, 0), a=1.0):
        """One stroke of the brush: thin, thick, thin."""
        def f(t): return w * (ends[0] + (1 - ends[0]) * math.sin(min(1, t / belly) * math.pi / 2) if t < belly else ends[1] + (1 - ends[1]) * math.cos((t - belly) / (1 - belly) * math.pi / 2))
        s.raw(ribbon(p, f), c, m, a)
    def glass(s, path, colors, n=14, seed=1, lead=4, m=(0, 0, 0), ink=None, sh=True, seamc=INK):
        """Coloured panes held by lead."""
        r = random.Random(seed); b = path.getBounds(); s.outline(path, ink); s.raw(path, seamc)
        with s.clip(path):
            for q in cells((b.left(), b.top(), b.right(), b.bottom()), n, seed):
                cx, cy = sum(p[0] for p in q) / len(q), sum(p[1] for p in q) / len(q); c = r.choice(colors); c = mix(c, (255, 250, 230), r.uniform(0, .22)); g = []
                for p in q: d = math.hypot(p[0] - cx, p[1] - cy) or 1; k = max(0, 1 - lead * .75 / d); g.append((cx + (p[0] - cx) * k, cy + (p[1] - cy) * k))
                g = poly(g); s.raw(g, c, m); s.raw(cut(g, move(g, 5, -4)), dark(c, .25), m)
        if sh: s.raw(cut(path, move(path, 14, -9)), (30, 12, 52), (0, 0, 0), .38)
        return path
    def bands(s, path, p, w, gap, c, m=(0, 0, 0)):
        """Stripes across a form: p is the line they are strung on."""
        q = sample(p, 2); acc = 0; last = q[0]; on = True; cur = [q[0]]
        with s.clip(path):
            for a in q[1:]:
                acc += math.dist(a, last); last = a; cur.append(a)
                if acc >= (w if on else gap):
                    if on: s.raw(ribbon([cur[0], cur[len(cur) // 2], cur[-1]], lambda t: 400), c, m)
                    acc, cur, on = 0, [a], not on
    def draw(s, canvas, mask=False):
        for path, c, m, a, clips in s.ops:
            canvas.save()
            for q in clips: canvas.clipPath(q, True)
            canvas.drawPath(path, paint([v * 255 for v in m] if mask else c, a)); canvas.restore()

def picture(sheets, w, h, k=1, x=0, y=0, back=None, mask=False):
    sf = skia.Surface(int(w * k), int(h * k)); c = sf.getCanvas(); c.clear(skia.Color(*rgb(back)) if back is not None else 0); c.scale(k, k); c.translate(-x, -y)
    for s in sorted(sheets, key=lambda s: s.z): s.draw(c, mask)
    return sf.makeImageSnapshot()

def tinted(sheets, w, h, k, x, y, first, second=None, glow=.35):
    """The picture with the element's colours laid over its masks, the way the game's shader does it."""
    import numpy as np
    c = picture(sheets, w, h, k, x, y).toarray(colorType=skia.kRGBA_8888_ColorType).astype(np.float32); m = picture(sheets, w, h, k, x, y, mask=True).toarray(colorType=skia.kRGBA_8888_ColorType).astype(np.float32) / 255
    for i, t in ((0, first), (1, second or first)): c[..., :3] *= 1 + m[..., i:i + 1] * (np.array(rgb(t), np.float32) / 255 - 1)
    c[..., :3] += m[..., 2:3] * glow * c[..., :3] * .6; return skia.Image.fromarray(np.ascontiguousarray(c.clip(0, 255).astype(np.uint8)), colorType=skia.kRGBA_8888_ColorType)

ART = __import__('os').path.join(__import__('os').path.dirname(__file__), '..', '..', 'Assets', 'Resources')
def store(sheets, w, h, name, x=0, y=0, ss=3, edge=INK):
    """Write a picture: drawn large, made small, and coloured under its clear parts so no pale rim can show."""
    import numpy as np, os; from PIL import Image
    a = picture(sheets if isinstance(sheets, list) else [sheets], w, h, ss, x, y).toarray(colorType=skia.kRGBA_8888_ColorType).astype(np.float32); a = a.reshape(h, ss, w, ss, 4).mean((1, 3)); v = a[..., 3:4]
    a[..., :3] = np.where(v > .5, a[..., :3] * 255 / np.maximum(v, .5), np.array(edge, np.float32)); p = os.path.join(ART, name + '.png'); os.makedirs(os.path.dirname(p), exist_ok=True); Image.fromarray(a.clip(0, 255).round().astype(np.uint8)).save(p)
