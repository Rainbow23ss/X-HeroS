"""Six looping tracks. Everything is mixed into a circular buffer, so tails and reverb run over the loop point."""
import os
import numpy as np
from sfx import SR, write, noise, T

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Resources', 'Audio', 'Music')
MIN, HIC, DOR, PHR = (0, 2, 3, 5, 7, 8, 10), (0, 1, 4, 5, 7, 8, 10), (0, 2, 3, 5, 7, 9, 10), (0, 1, 3, 5, 7, 8, 10)


def osc(f, d, amps, det=(0,), vib=0.0):
    t = T(d); o = np.zeros(len(t)); r = np.random.default_rng(int(f * 10))
    for c in det:
        ph = 2 * np.pi * f * 2 ** (c / 1200) * t + vib * np.sin(2 * np.pi * 5.2 * t) * np.minimum(1, t * 3)
        for i, a in enumerate(amps):
            if a and f * (i + 1) < 15000: o += a * np.sin((i + 1) * ph + r.uniform(0, 6.28))
    return o / (sum(amps) * len(det) ** .5)


def adsr(d, a, r, s=1.0, k=0.0): t = T(d); return np.minimum(1, t / a) * np.minimum(1, (d - t) / r) * (s + (1 - s) * np.exp(-k * t))
saw = lambda n, b=1.0: [1 / (i + 1) ** b for i in range(n)]


def string(f, d): d += .35; return osc(f, d, saw(12, 1.35), (-9, 0, 8)) * adsr(d, .16, .4)
def choir(f, d): d += .4; return osc(f, d, [1, .7, .5, .12, .06, .1, .08], (-7, 0, 9), .25) * adsr(d, .2, .45)
def pluck(f, d): d = 1.1; return osc(f, d, saw(14, .9), (0, 5)) * np.exp(-5 * T(d)) * adsr(d, .003, .1) + .4 * osc(f, d, [1, .4]) * np.exp(-2.5 * T(d)) * adsr(d, .003, .1)
def harp(f, d): d = 1.3; return osc(f, d, [1, .35, .15, .06]) * np.exp(-3.4 * T(d)) * adsr(d, .004, .2)
def bass(f, d): return np.tanh(1.8 * osc(f, d, saw(9, 1.15), (-4, 4)) * adsr(d, .006, .04, .55, 7)) * .9 + .5 * osc(f, d, [1]) * adsr(d, .006, .04)
def lead(f, d): d += .08; return np.tanh(1.5 * osc(f, d, [1, .2, .55, .1, .3, .05, .15, .03, .08], (-5, 5), .22)) * adsr(d, .02, .1, .75, 4)
def horn(f, d): d += .12; return osc(f, d, [1, .85, .6, .35, .2, .1, .05], (-4, 4), .12) * adsr(d, .05, .15, .85, 3)
def sweep(d, a, b, k): t = T(d); return np.sin(2 * np.pi * np.cumsum(a * (b / a) ** (1 - np.exp(-k * t))) / SR)


DR = {}
def drum(n):
    if n not in DR:
        e = lambda d, k: np.exp(-k * T(d)) * np.minimum(1, (d - T(d)) / .01)
        DR[n] = {'k': lambda: np.tanh(2.2 * sweep(.32, 170, 46, 34) * e(.32, 10)), 's': lambda: .7 * noise(.24, 2300, 1700, .6, 5) * e(.24, 17) + .6 * sweep(.24, 260, 170, 30) * e(.24, 20), 'h': lambda: noise(.06, 9000, None, 1.4, 7) * e(.06, 60),
                 'o': lambda: noise(.26, 8500, None, 1.4, 8) * e(.26, 13), 'd': lambda: np.tanh(1.8 * sweep(.6, 130, 58, 20) * e(.6, 6)), 't': lambda: .8 * noise(.07, 3200, None, 1, 4) * e(.07, 45) + .3 * sweep(.07, 700, 500, 20) * e(.07, 40), 'c': lambda: noise(1.6, 6500, 4500, .7, 12) * e(1.6, 3)}[n]()
    return DR[n]


class Song:
    def __init__(s, bpm, bars, root, scale, sig=4):
        s.b = 60 / bpm; s.sig, s.bars, s.root, s.scale = sig, bars, root, scale; s.n = int(round(bars * sig * s.b * SR)); s.dry = np.zeros((s.n, 2)); s.wet = np.zeros((s.n, 2)); s.c = {}
    def f(s, deg, o=0): q, r = divmod(deg, 7); return 440 * 2 ** ((s.root + s.scale[r] + 12 * (q + o) - 69) / 12)
    def put(s, beat, x, g, pan=0.0, rev=.2):
        i = int(beat * s.b * SR) % s.n; idx = np.arange(i, i + len(x)) % s.n; st = np.stack([x * g * (1 - max(0, pan)), x * g * (1 + min(0, pan))], 1)
        s.dry[idx] += st; s.wet[idx] += st * rev
    def note(s, ins, beat, dur, deg, o=0, g=.2, pan=0.0, rev=.25):
        k = (ins, dur, deg, o)
        if k not in s.c: s.c[k] = ins(s.f(deg, o), dur * s.b)
        s.put(beat, s.c[k], g, pan, rev)
    def line(s, ins, bar, text, o=0, g=.2, pan=0.0, rev=.3, legato=.95):
        """'4:1 5:.5 -:1' = degree:beats, '-' is a rest."""
        b = bar * s.sig
        for w in text.split():
            d, l = w.split(':'); l = float(l)
            if d != '-': s.note(ins, b, l * legato, int(d), o, g, pan, rev)
            b += l
        assert abs((b - bar * s.sig) % s.sig) < 1e-6, text
    def chords(s, ins, seq, bars, o=0, g=.08, each=1, notes=(0, 2, 4)):
        for i in bars:
            r = seq[(i // each) % len(seq)]
            if i % each == 0:
                for j, n in enumerate(notes): s.note(ins, i * s.sig, s.sig * each, r + n, o, g, (-.45, .45, 0, .25)[j % 4], .4)
    def arp(s, ins, seq, bars, pat, step=.5, o=0, g=.1, each=1, pan=.35):
        for i in bars:
            r = seq[(i // each) % len(seq)]
            for j in range(int(s.sig / step)):
                p = pat[j % len(pat)]
                if p is not None: s.note(ins, i * s.sig + j * step, step * .9, r + p, o, g * (1 if j % 2 == 0 else .75), pan * (-1) ** j, .3)
    def beat(me, bars, g=.5, **p):
        """One string per drum, sixteen steps a bar, x loud, o soft."""
        pan = dict(h=.25, o=.25, t=-.3, s=.05)
        for i in bars:
            for n, q in p.items():
                for j, c in enumerate(q.replace(' ', '')):
                    if c != '.': me.put(i * me.sig + j * me.sig / len(q.replace(' ', '')), drum(n), g * (1 if c == 'x' else .5) * dict(k=1, s=.75, h=.22, o=.25, d=.9, t=.4, c=.35)[n], pan.get(n, 0), dict(k=.03, s=.25, h=.05, o=.1, d=.3, t=.2, c=.4)[n])
    def save(s, name, rev=1.8, amt=.5, peak=.85):
        n = int(rev * SR); r = np.random.default_rng(3); out = s.dry.copy()
        for c in (0, 1):
            ir = r.standard_normal(n) * np.exp(-6.5 * np.arange(n) / n); F = np.fft.rfft(ir, s.n); F *= np.exp(-(np.fft.rfftfreq(s.n, 1 / SR) / 5200) ** 2); w = np.fft.irfft(np.fft.rfft(s.wet[:, c]) * F, s.n); out[:, c] += w / np.sqrt((ir ** 2).sum()) * amt * 1.6
        out -= out.mean(0); out /= np.sqrt((out ** 2).mean()) / .16; out = np.tanh(out * 1.1); write(os.path.join(OUT, name + '.wav'), out, peak)


def menu():
    s = Song(88, 24, 50, MIN); P = [0, 5, 2, 6]; s.chords(string, P, range(24), 0, .075); s.arp(harp, P, range(24), (0, 2, 4, 7, 4, 2, 4, 2), .5, 1, .1)
    for i in range(24): s.note(bass, i * 4, 3.8, P[i % 4], -1 if P[i % 4] < 5 else -2, .13)
    A = '4:1.5 3:.5 4:2 2:1.5 1:.5 0:2 2:1.5 3:.5 4:1 6:1 5:1.5 4:.5 3:2'; B = '7:1.5 6:.5 7:1 9:1 7:1 5:1 4:2 6:1.5 5:.5 4:1 2:1 3:2 1:2'
    s.line(horn, 4, A, 1, .15); s.line(horn, 8, A, 1, .16); s.line(horn, 12, B, 1, .17); s.line(horn, 16, B, 1, .17); s.line(harp, 20, A, 2, .14)
    s.chords(choir, P, range(8, 20), 1, .04); s.beat(range(4, 8), .35, d='x.....o.x.......'); s.beat(range(8, 20), .45, d='x..o..x.x..o..oo', t='..o...o...o...o.'); s.beat((8, 12, 16), .4, c='x...............'); s.save('menu')


def map_():
    s = Song(104, 28, 57, DOR); P = [0, 0, 3, 0, 6, 3, 0, 0]; s.chords(string, P, range(28), -1, .05); s.arp(pluck, P, range(28), (0, 4, 2, 4, 7, 4, 2, 4), .5, 0, .11)
    for i in range(28): s.note(bass, i * 4, 1.4, P[i % 8], -2, .14); s.note(bass, i * 4 + 2.5, 1.2, P[i % 8] + 4, -3, .11)
    A = '4:1 5:.5 4:.5 3:1 2:1 4:1.5 2:.5 0:2 3:1 4:.5 5:.5 6:1 5:1 4:4 6:1 7:.5 6:.5 5:1 4:1 5:1.5 3:.5 1:2 2:1 3:.5 2:.5 1:1 -1:1 0:4'
    s.line(pluck, 4, A, 1, .2); s.line(harp, 12, A, 1, .2); s.line(horn, 12, A, 0, .06); s.line(pluck, 20, A, 1, .2); s.beat(range(4, 28), .4, d='x.....x...x.....', t='..x.x..x..x.x.xo'); s.beat(range(12, 28), .3, h='x.o.x.o.x.o.x.oo'); s.save('map')


def battle_a():
    s = Song(140, 32, 52, PHR); P = [0, 0, 5, 6, 0, 0, 3, 1]; R = range(32); s.arp(bass, P, R, (0, 0, 7, 0, 0, 4, 0, 6), .5, -1, .19, pan=0); s.chords(string, P, R, 0, .055); s.arp(pluck, P, R, (7, None, 9, 7, None, 11, 9, 7), .5, 0, .07)
    A = '4:.75 4:.25 5:.5 4:.5 2:1 1:.5 0:.5 0:1.5 1:.5 2:1 4:1 5:.75 5:.25 7:.5 5:.5 4:1 2:1 6:1 5:.5 4:.5 3:1 1:1'; B = '7:1 9:.5 8:.5 7:1 4:1 7:.5 6:.5 5:.5 4:.5 5:2 3:1 5:.5 7:.5 10:1 9:1 8:1.5 7:.5 5:.5 4:.5 1:1'
    for b in (4, 8, 24): s.line(lead, b, A, 1, .15)
    for b in (16, 20): s.line(lead, b, B, 1, .15); s.line(horn, b, B, 0, .09)
    s.line(lead, 28, A, 1, .15); s.beat(range(0, 4), .5, k='x...x...x...x...', h='x.x.x.x.x.x.x.x.'); s.beat(range(4, 32), .5, k='x..x..x.x..x....', s='....x.......x..o', h='x.o.x.o.x.o.x.oo', d='x.....x...x.....'); s.beat((4, 12, 16, 24), .5, c='x...............'); s.beat((11, 15, 23, 31), .4, s='........x.xxxxxx'); s.save('battle_a', 1.2, .35)


def battle_b():
    s = Song(152, 32, 49, MIN); P = [0, 5, 6, 0, 3, 5, 6, 4]; R = range(32); s.arp(bass, P, R, (0, 0, 0, 7, 0, 0, 7, 4), .5, -1, .19, pan=0); s.chords(string, P, R, 0, .06); s.arp(harp, P, range(8, 32), (0, 2, 4, 7, 9, 7, 4, 2), .25, 1, .06)
    A = '0:1 2:.5 4:.5 7:1.5 6:.5 5:1 4:.5 5:.5 4:2 6:1 5:.5 6:.5 8:1 6:1 7:2 4:2'; B = '5:1.5 4:.5 3:1 2:1 7:1.5 6:.5 5:1 4:1 6:1 8:1 9:1 8:1 6:2 8:1 4:1'
    for b in (4, 12, 20, 28): s.line(lead, b, A, 1, .15)
    for b in (8, 16, 24): s.line(lead, b, B, 1, .15); s.line(horn, b, B, 0, .09)
    s.beat(range(0, 4), .5, d='x..x..x.x..x..x.', h='x.x.x.x.x.x.x.x.'); s.beat(range(4, 32), .5, k='x.....x.x.x.....', s='....x.......x...', h='xoxoxoxoxoxoxoxo', t='..x..x....x..x..'); s.beat((4, 12, 20, 28), .5, c='x...............'); s.beat((3, 15, 27), .4, s='x.x.x.x.xxxxxxxx'); s.save('battle_b', 1.2, .35)


def boss():
    s = Song(158, 40, 50, HIC); P = [0, 0, 1, 0, 0, 3, 1, 0]; R = range(40); s.arp(bass, P, R, (0, None, 0, 0, None, 0, 1, 0), .5, -1, .21, pan=0); s.chords(choir, P, R, 0, .085, 1, (0, 2, 4, 7)); s.chords(string, P, R, -1, .05); s.arp(string, P, range(8, 40), (7, 8, 7, 6), .25, 0, .035)
    A = '0:2 1:1 2:1 1:2 0:2 3:1.5 2:.5 1:1 2:1 0:4'; B = '4:1 5:.5 4:.5 3:1 2:1 4:1.5 5:.5 7:2 8:1 7:.5 6:.5 5:1 4:1 3:.5 2:.5 1:1 0:2'
    for b in (8, 12, 32): s.line(horn, b, A, 0, .17); s.line(horn, b, A, -1, .12)
    for b in (16, 20, 28, 36): s.line(lead, b, B, 1, .15); s.line(horn, b, B, 0, .1)
    s.beat(range(0, 8), .55, d='x..x..x...x.x...'); s.beat(range(8, 40), .55, k='x.x...x.x.x...x.', s='....x.......x.oo', h='x.o.x.o.x.o.x.o.', d='x..x..x...x.x...'); s.beat((0, 8, 16, 24, 32), .6, c='x...............'); s.beat((7, 15, 23, 27, 39), .45, s='x..x..x.xxxxxxxx'); s.save('boss', 2.0, .45)


def tower():
    s = Song(116, 28, 54, MIN); P = [0, 2, 5, 3]; R = range(28); s.chords(choir, P, R, 0, .06, 2); s.arp(harp, P, R, (0, 4, 7, 9, 11, 9, 7, 4), .25, 0, .11, 2); s.arp(harp, P, range(8, 28), (7, None, 11, None, 9, None), .5, 1, .06, 2)
    for i in range(28): s.note(bass, i * 4, 3.6, P[(i // 2) % 4], -1 if P[(i // 2) % 4] < 5 else -2, .13)
    A = '4:3 6:1 7:4 9:2 8:1 7:1 6:4 7:3 5:1 4:4 3:2 4:1 5:1 4:4'; s.line(horn, 4, A, 1, .13); s.line(string, 12, A, 1, .15); s.line(horn, 20, A, 1, .14); s.beat(range(4, 28), .4, k='x.......x.......', t='....o..x....o.x.', h='..x...x...x...x.'); s.beat(range(12, 28), .45, d='x..o..x...x..o..'); s.save('tower', 2.6, .6)


JOBS = [(n, ()) for n in ('menu', 'map_', 'battle_a', 'battle_b', 'boss', 'tower')]
