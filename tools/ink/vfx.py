"""Pieces of effects, 256 px: flat, hard-edged shapes in white and two greys; the game gives them their colour. python tools/ink/vfx.py"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__)); from pen import *
import numpy as np
from PIL import Image
W, M, L = 0xFFFFFF, .7, .3
def P(r, a): return (r * math.sin(math.radians(a)), -r * math.cos(math.radians(a)))
def save(n, s, edge=(255, 255, 255)): store(s, 256, 256, f'Art/Vfx/{n}', -128, -128, 2, edge)
def new(): return Sheet('', 0, 6)
def layers(s, f, ks=((1, L), (.82, M), (.58, 1))): [s.raw(f(k), W, a=a) for k, a in ks]
def soft(n, f, size_=256): y, x = np.mgrid[0:size_, 0:size_] / (size_ - 1) * 2 - 1; r = np.hypot(x, y); im = np.full((size_, size_, 4), 255, np.uint8); im[..., 3] = (f(r).clip(0, 1) * 255).astype(np.uint8); Image.fromarray(im).save(os.path.join(ART, 'Art', 'Vfx', n + '.png'))
def edged(s, first, w=5):
    """Ink around the outer form, so fire and blades stay drawings."""
    s.outline(first, w); return first
step = lambda r, at, w=.012: np.clip((at - r) / w + .5, 0, 1)

def rings():
    soft('glow', lambda r: np.clip(1 - r, 0, 1) ** 2.2); soft('circle', lambda r: step(r, .99)); soft('shadow', lambda r: .62 * step(r, .97, .05) + .38 * step(r, .78, .05))
    soft('circle_05', lambda r: .16 * np.clip(1 - r, 0, 1) + .2 * step(r, .62, .03) + .3 * step(r, .44, .03) + .5 * step(r, .28, .03)); Image.new('RGBA', (16, 16), (255,) * 4).save(os.path.join(ART, 'Art', 'Vfx', 'white.png'))
    s = new(); s.raw(cut(disc(0, 0, 112), disc(0, 0, 92)), W); s.raw(cut(disc(0, 0, 84), disc(0, 0, 60)), W, a=L); [s.raw(poly([P(60, a), P(84, a - 5), P(90, a), P(84, a + 5)]), W, a=M) for a in range(0, 360, 30)]; save('circle_01', s)
    s = new(); s.raw(cut(disc(0, 0, 104), disc(0, 0, 90)), W); s.raw(cut(disc(0, 0, 82), disc(0, 0, 77)), W, a=M); save('circle_02', s)
    s = new(); s.raw(cut(disc(0, 0, 116), disc(0, 0, 110)), W); s.raw(cut(disc(0, 0, 70), disc(0, 0, 65)), W)
    for i in range(12): s.raw(poly([P(74, i * 30 + 3), P(102, i * 30 + 2), P(108, i * 30 + 15), P(102, i * 30 + 28), P(74, i * 30 + 27)]), W, a=M if i % 2 else L)
    [s.raw(poly([P(62, a - 24), P(22, a), P(62, a + 24)]), W, a=M) for a in range(0, 360, 60)]; save('magic_02', s)
    s = new(); s.raw(cut(disc(0, 0, 84), disc(0, 0, 75)), W); [s.raw(poly([P(60, a), P(86, a - 8), P(124, a), P(86, a + 8)]), W) for a in (0, 90, 180, 270)]; [s.raw(ribbon([(P(98, a)[0] + q[0], P(98, a)[1] + q[1]) for q in spiral(0, 0, 15, 1.3, math.radians(a))], lambda t: 6 * (1 - t * .5)), W, a=M) for a in (45, 135, 225, 315)]; save('magic_03', s)
    s = new(); layers(s, lambda k: size(star(0, 0, 120, 46), k)); save('magic_05', s)
    s = new(); [s.raw(poly([P(a, i * 360 / n + 1.5), P(b, i * 360 / n + 1.5), P(b * 1.01, (i + .5) * 360 / n), P(b, (i + 1) * 360 / n - 1.5), P(a, (i + 1) * 360 / n - 1.5)]), W, a=(L, M)[(i + n) % 2]) for a, b, n in ((14, 50, 8), (56, 86, 16), (92, 118, 24)) for i in range(n)]; save('light_02', s)

def tongue(r, x, y, h, w, a, bend): return lock([(x, y), (x + P(h * .4, a)[0] + bend * w * .4, y + P(h * .4, a)[1]), (x + P(h, a)[0] - bend * w * .3, y + P(h, a)[1])], w, .34)
def fires():
    for n, sd, k in (('fire_01', 1, 11), ('fire_02', 2, 9)):
        r = random.Random(sd); s = new(); T = [(i * 360 / k + r.uniform(-9, 9), r.uniform(.72, 1), r.choice((-1, 1))) for i in range(k)]
        for q, a in ((.96, L), (.74, M), (.5, 1)): s.raw((edged if q > .9 else lambda _, g: g)(s, join(disc(0, 0, 58 * q), *[tongue(r, *P(30 * q, t[0]), 88 * t[1] * q, 52 * q, t[0] + t[2] * 14, t[2]) for t in T])), W, a=a)
        save(n, s)
    for n, sd in (('flame_01', 3), ('flame_02', 4), ('flame_03', 5), ('flame_04', 6)):
        r = random.Random(sd); s = new(); d = 1 if sd % 2 else -1; A = [(8, -114, 1), (26, -58), (66, -10), (74, 46), (36, 92), (-8, 98), (-58, 78), (-78, 28), (-60, -20), (-40, -62, 1), (-20, -22)]
        for q, a in ((.96, L), (.74, M), (.5, 1)): s.raw((edged if q > .9 else lambda _, g: g)(s, shape([(d * x * q + r.uniform(-4, 4), y * q + (1 - q) * 48, *c) for x, y, *c in A])), W, a=a)
        s.raw(ribbon(spiral(6 * d, 52, 22, 1.4, 1, d), lambda t: 8 * (1 - t * .6)), INK, a=.35); save(n, s)
    for n, sd in (('flame_05', 1), ('flame_06', -1)): s = new(); layers(s, lambda k: lock([(0, 60 * k), (sd * 26 * k, 0), (-sd * 12 * k, -100 * k)], 56 * k, .3)); save(n, s)
    for n, sd, w in (('muzzle_01', 1, .7), ('muzzle_02', 2, 1), ('muzzle_04', 3, .85)):
        r = random.Random(sd); s = new(); T = [(x * 54 * w, r.uniform(.8, 1.04) * (1 - abs(x) * .42), r.choice((-1, 1))) for x in (-1, -.55, -.15, .25, .6, 1)]
        for q, a in ((.96, L), (.78, M), (.56, 1)): s.raw((edged if q > .9 else lambda _, g: g)(s, join(disc(0, 108, 58 * w * q, 13 * q), *[tongue(r, x * q, 112, 226 * h * q, 60 * w * q, x * .16, d) for x, h, d in T])), W, a=a)
        save(n, s)
def bursts():
    for n, k, a, b in (('scorch_01', 16, 118, 34), ('scorch_02', 22, 120, 40), ('scorch_03', 13, 112, 58)): r = random.Random(k); R = [r.uniform(.6, 1) for _ in range(k)]; s = new(); layers(s, lambda q: poly([P((a * R[i // 2] if i % 2 == 0 else b) * q, i * 180 / k) for i in range(2 * k)])); save(n, s)
    for n, k, a, b, o in (('star_05', 8, 104, 40, 0), ('star_06', 4, 118, 17, 0), ('star_07', 4, 124, 22, 0), ('star_08', 8, 122, 20, 0), ('star_09', 6, 122, 44, 0)):
        s = new(); s.raw(star(0, 0, a, b, k), W, a=M if n in ('star_05', 'star_09') else 1); s.raw(star(0, 0, a * .62, b * .7, k), W)
        if n == 'star_07': s.raw(star(0, 0, 62, 15, 4, math.pi / 4), W)
        if n in ('star_08', 'star_09'): s.raw(cut(disc(0, 0, 66), disc(0, 0, 59)), W, a=M)
        save(n, s)
def cuts():
    for n, w, turn_ in (('slash_02', 1, 180), ('slash_04', .72, 0)):
        s = new()
        for q, a in ((1, L), (.7, M), (.42, 1)): s.raw(turn(shape([P(112, -88)[:2] + (1,), P(112, -44), P(112, 0), P(112, 44), P(112, 88)[:2] + (1,), P(112 - 30 * w * q, 40), P(112 - 52 * w * q, 0), P(112 - 30 * w * q, -40)]), turn_), W, a=a)
        s.raw(turn(ribbon([P(120, x) for x in range(-60, 61, 12)], lambda t: 5 * math.sin(math.pi * t)), turn_), W); save(n, move_all(s, 0, 40 if turn_ == 0 else -40))
    for n, w in (('trace_01', 12), ('trace_06', 30), ('trace_07', 38)): s = new(); layers(s, lambda k: shape([(0, -124, 1), (w * k * .5, -30), (0, 124, 1), (-w * k * .5, -30)]) if n != 'trace_07' else shape([(-w * k * .5, -128, 1), (w * k * .5, -128, 1), (w * k * .5, 0), (w * k * .5, 128, 1), (-w * k * .5, 128, 1), (-w * k * .5, 0)])); save(n, s)
    for n, k in (('twirl_01', 1), ('twirl_02', 2), ('twirl_03', 3)):
        s = new()
        for j in range(k):
            o = j * 2 * math.pi / k; q = spiral(0, 0, 112, .92, o, 1, .28); s.raw(ribbon(q, lambda t: 34 * math.sin(math.pi * min(1, t * 1.04)) ** .7 * (1 - t * .5) + .5), W, a=M); s.raw(ribbon([(x * .96, y * .96) for x, y in q], lambda t: 15 * math.sin(math.pi * min(1, t * 1.04)) * (1 - t * .5) + .5), W)
        save(n, s)
def move_all(s, x, y): s.ops = [(move(p, x, y), *o) for p, *o in s.ops]; return s
def smokes():
    for n, sd, k, ro, rr in (('smoke_03', 3, 5, 44, 26), ('smoke_04', 4, 8, 56, 46), ('smoke_05', 5, 7, 54, 44), ('smoke_06', 6, 6, 50, 42), ('smoke_07', 7, 7, 52, 48), ('smoke_08', 8, 8, 60, 42), ('smoke_10', 10, 11, 78, 30)):
        r = random.Random(sd); B = [(*P(ro * r.uniform(.85, 1.12), i * 360 / k + r.uniform(-8, 8)), rr * r.uniform(.75, 1.2)) for i in range(k)]; hole = n in ('smoke_10', 'smoke_03'); s = new(); g = join(*[disc(x, y, q) for x, y, q in B], *([] if hole else [disc(0, 0, 56)]))
        s.raw(g, 0xC8C0CC); s.raw(meet(g, move(g, -9, -13)), W); [s.raw(ribbon([(x + a, y + b) for a, b in spiral(0, 0, q * .56, 1.3, r.random() * 6, r.choice((1, -1)))], lambda t: 7 * (1 - t * .6)), 0x8E8498) for x, y, q in B[::2] if q > 24]; save(n, s)
def bolt(r, a, b, w, n=6):
    d = math.dist(a, b); nx, ny = -(b[1] - a[1]) / d, (b[0] - a[0]) / d; p = [a] + [(a[0] + (b[0] - a[0]) * (i / n) + nx * o, a[1] + (b[1] - a[1]) * (i / n) + ny * o) for i in range(1, n) for o in [r.uniform(.4, 1) * (1 if i % 2 else -1) * d * .09]] + [b]
    return p, poly([(x + nx * w * (1 - .6 * i / n), y + ny * w * (1 - .6 * i / n)) for i, (x, y) in enumerate(p)] + [(x - nx * w * (1 - .6 * i / n), y - ny * w * (1 - .6 * i / n)) for i, (x, y) in reversed(list(enumerate(p)))])
def bolts():
    for i in range(1, 5):
        r = random.Random(i); s = new()
        for j in range(4 + i % 2): a = j * 360 / (4 + i % 2) + r.uniform(-16, 16); p, g = bolt(r, P(14, a + 180), P(r.uniform(88, 122), a), 8, 5); s.outline(g, 5, 0xFFFFFF); s.ops[-1] = (*s.ops[-1][:3], 0, ()); s.ops[-2] = (*s.ops[-2][:3], L, ()); s.raw(g, W); q = p[3]; _, h = bolt(r, q, (q[0] + P(40, a + 50)[0], q[1] + P(40, a + 50)[1]), 4, 3); s.raw(h, W)
        save(f'spark_0{i}', s)
    for n, sd in (('spark_05', 11), ('spark_06', 12)):
        r = random.Random(sd); s = new(); p, g = bolt(r, (0, -128), (0, 128), 11, 9); wide = poly([(x * 1, y) for x, y in [(q[0] - 20, q[1]) for q in p] + [(q[0] + 20, q[1]) for q in p[::-1]]]); s.raw(wide, W, a=L); s.raw(poly([(q[0] - 9, q[1]) for q in p] + [(q[0] + 9, q[1]) for q in p[::-1]]), W)
        for k in (2, 4, 6): d = r.choice((-1, 1)); _, h = bolt(r, p[k], (p[k][0] + d * r.uniform(40, 72), p[k][1] + r.uniform(30, 56)), 6, 3); s.raw(h, W)
        save(n, s)
def solids():
    s = Sheet('', 0, 7); s.form(shape([(0, -110, 1), (34, -30), (54, 36), (0, 88), (-54, 36), (-34, -30)]), 0xEEF2FA, sh=(12, -8)); s.line([(-26, 30), (-20, 2), (-8, -22)], 11, W); save('drop', s, INK)
    s = Sheet('', 0, 7); s.form(poly([(-86, 14), (-52, -78), (24, -96), (88, -40), (92, 44), (34, 92), (-56, 84)]), 0xE4DEE6, sh=(24, -16)); s.line([(24, -94), (4, -20), (46, 40)], 7); s.line([(4, -20), (-80, 12)], 5); save('rock', s, INK)
    s = Sheet('', 0, 6); s.form(poly([(0, -118), (32, -28), (20, 70), (0, 116), (-26, 60), (-34, -20)]), 0xF4F2FA, sh=None, hi=None); s.raw(poly([(0, -118), (32, -28), (20, 70), (0, 116), (4, -10)]), 0xB4ACC4); s.line([(0, -116), (4, -10), (0, 112)], 5); save('shard', s, INK)
    for i in range(1, 4):
        r = random.Random(i); s = Sheet('', 0, 6)
        for x, w, h, l in sorted([(0, 30, 236, r.uniform(-14, 14)), (-46, 22, r.uniform(110, 160), -30), (46, 22, r.uniform(100, 170), 30)], key=lambda q: -abs(q[0])): g = poly([(x - w, 126), (x - w * 1.05 + l * .6, 126 - h * .62), (x + l, 126 - h), (x + w + l * .6, 126 - h * .58), (x + w, 126)]); s.form(g, 0xF6F4FC, sh=None, hi=None); m = (x + l * .6 + 2, 126 - h * .55); s.raw(poly([(x + l, 126 - h), (x + w + l * .6, 126 - h * .58), (x + w, 126), (x + 2, 126), m]), 0xAEA6C2); s.line([(x + 2, 126), m, (x + l, 126 - h)], 4.5)
        save(f'spike_ice_{i}', s, INK); r = random.Random(i + 9); s = Sheet('', 0, 7)
        for x, w, h, l in ((-50, 30, r.uniform(90, 130), -22), (50, 30, r.uniform(80, 140), 22), (0, 44, 226, r.uniform(-16, 16))): g = poly([(x - w, 126), (x - w * .9 + l * .3, 126 - h * .5), (x - w * .4 + l * .8, 126 - h * .84), (x + l, 126 - h), (x + w * .5 + l * .8, 126 - h * .78), (x + w * .86 + l * .4, 126 - h * .4), (x + w, 126)]); s.form(g, 0xE8E2EA, sh=(w * .7, -4), hi=(4, 4)); s.line([(x + l, 126 - h), (x + l * .4 - 4, 126 - h * .55), (x + 8, 126 - h * .2)], 6); s.line([(x - w * .8, 126 - h * .36), (x - 4, 126 - h * .3)], 5)
        save(f'spike_rock_{i}', s, INK)
if __name__ == '__main__': rings(); fires(); bursts(); cuts(); smokes(); bolts(); solids()
