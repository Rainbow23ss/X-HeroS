"""Sound effects, synthesised with numpy. Mono, 44.1 kHz, 16 bit."""
import os, wave
import numpy as np

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Resources', 'Audio', 'Sfx')


def write(path, x, peak):
    x = np.asarray(x, float); x = x / (np.abs(x).max() + 1e-9) * peak
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with wave.open(path, 'wb') as w:
        w.setnchannels(1 if x.ndim == 1 else 2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype('<i2').tobytes())


def T(d): return np.arange(int(d * SR)) / SR
def env(d, a=.004, k=5.0): t = T(d); return np.minimum(1, t / a) * np.exp(-k * t / d) * np.minimum(1, (d - t) / .008)
def swell(d, p=2.0): t = T(d) / d; return t ** p * np.minimum(1, (1 - t) * 30)


def tone(d, f0, f1=None, k=1.0, harm=(1,), vib=0):
    """Sweep from f0 to f1; k bends the sweep, harm lists overtone strengths."""
    t = T(d) / d; f = f0 * ((f1 or f0) / f0) ** (t ** k) * (1 + vib * np.sin(2 * np.pi * 7 * t * d)); ph = 2 * np.pi * np.cumsum(f) / SR
    return sum(a * np.sin(ph * (i + 1)) for i, a in enumerate(harm)) / sum(harm)


def fm(d, f, ratio, depth, k=5.0): t = T(d); return np.sin(2 * np.pi * f * t + depth * np.exp(-k * t / d) * np.sin(2 * np.pi * f * ratio * t))


def noise(d, f0, f1=None, q=1.0, seed=1, k=1.0):
    """Noise through a band that moves from f0 to f1; larger q is narrower."""
    n = int(d * SR); r = np.random.default_rng(seed); N, H = 1024, 256; w = np.hanning(N); out = np.zeros(n + 2 * N); fr = np.fft.rfftfreq(N, 1 / SR) + 1
    src = r.standard_normal(n + 2 * N)
    for i in range(0, n + N, H):
        c = f0 * ((f1 or f0) / f0) ** (min(1, i / n) ** k); out[i:i + N] += np.fft.irfft(np.fft.rfft(src[i:i + N] * w) * np.exp(-(np.log2(fr / c) * q) ** 2)) * w
    x = out[N // 2:n + N // 2]; return x / (np.abs(x).max() + 1e-9)


def mix(*parts):
    """(start seconds, gain, samples) laid over each other."""
    n = max(int(s * SR) + len(x) for s, g, x in parts); o = np.zeros(n)
    for s, g, x in parts: i = int(s * SR); o[i:i + len(x)] += g * x
    return o


def drive(x, g=2.0): return np.tanh(x * g) / np.tanh(g)


def room(x, d=.5, g=.25, seed=9):
    n = int(d * SR); ir = np.random.default_rng(seed).standard_normal(n) * np.exp(-6 * np.arange(n) / n); ir /= np.sqrt((ir ** 2).sum()); m = len(x) + n; k = 1 << (m - 1).bit_length()
    y = np.fft.irfft(np.fft.rfft(x, k) * np.fft.rfft(ir, k), k)[:m]; y[:len(x)] += x / g * .9; return y * np.minimum(1, (m - np.arange(m)) / 800)


def bell(f, d=.6, k=6): return tone(d, f, harm=(1, .3, .12, .05)) * env(d, .002, k)
def thump(d=.25, f0=160, f1=42, k=5): return tone(d, f0, f1, .45) * env(d, .002, k)
def boom(d=.7, f0=120, f1=30): return drive(tone(d, f0, f1, .4) * env(d, .002, 4), 2.5)
def clang(f, d=.5, dep=5): return (fm(d, f, 1.41, dep) + .6 * fm(d, f * 1.83, 2.76, dep * .6)) * env(d, .001, 7)
def whoosh(d=.28, a=500, b=3200, seed=3): t = T(d) / d; return noise(d, a, b, 1.4, seed) * np.sin(np.pi * t ** .7) ** 1.6
def arp(fs, step, d=.45, k=6): return mix(*[(i * step, 1, bell(f, d, k)) for i, f in enumerate(fs)])
def crackle(d, n, seed, lo=1500, hi=7000):
    r = np.random.default_rng(seed); return mix((0, 0, np.zeros(int(d * SR))), *[(r.uniform(0, d - .05), r.uniform(.3, 1), noise(.03, r.uniform(lo, hi), None, 1.2, seed + i) * env(.03, .001, 6)) for i in range(n)])


def fire(d, s): return noise(d, 500, 1400, .8, s) * env(d, .03, 3) + .5 * crackle(d, 14, s)
def ice(d, s): r = np.random.default_rng(s); return mix((0, .3, noise(d, 6000, 3000, 1.5, s) * env(d, .005, 5)), *[(r.uniform(0, d * .4), .5, bell(r.uniform(1800, 4200), .35, 8)) for i in range(7)])
def zap(d, s):
    t = T(d); r = np.random.default_rng(s); g = np.repeat(r.random(int(d * 90) + 2), int(SR / 90))[:len(t)]; return drive((np.sign(np.sin(2 * np.pi * (90 + 500 * g) * t)) * .5 + noise(d, 3500, 1800, .7, s)) * g, 2) * env(d, .002, 4)
def wind(d, s): t = T(d); return noise(d, 500, 1900, 2.4, s, .6) * np.sin(np.pi * t / d) ** .8 * (.8 + .2 * np.sin(40 * t))
def rock(d, s): r = np.random.default_rng(s); return mix((0, 1, boom(d, 100, 35)), (0, .6, noise(d, 500, 180, .9, s) * env(d, .003, 5)), *[(r.uniform(.05, d * .6), .4, noise(.07, r.uniform(300, 1100), None, 1.6, s + i) * env(.07, .001, 5)) for i in range(7)])
def water(d, s): r = np.random.default_rng(s); return mix((0, .6, noise(d, 700, 2200, .9, s) * env(d, .03, 4)), *[(r.uniform(0, d * .7), .4, tone(.08, r.uniform(350, 700), r.uniform(900, 1700)) * env(.08, .01, 3)) for i in range(9)])
def light(d, s): return mix(*[(i * .03, .5, bell(f, d - .15, 4)) for i, f in enumerate((880, 1109, 1319, 1760, 2217))])
def shadow(d, s): return mix((0, .8, tone(d, 150, 62, 1, (1, .6, .5, .3), .03) * env(d, .06, 3)), (0, .5, noise(d, 900, 250, 1.4, s) * env(d, .1, 3)), (0, .3, fm(d, 98, 1.06, 6) * env(d, .05, 3)))


EL = dict(fire=fire, ice=ice, lightning=zap, wind=wind, earth=rock, water=water, light=light, shadow=shadow)
C = [261.63 * 2 ** (i / 12) for i in range(37)]


def all_sounds():
    s = {}
    s['ui_hover'] = (.25, tone(.05, 900, 1100) * env(.05, .004, 4)); s['ui_click'] = (.45, mix((0, 1, thump(.07, 420, 180)), (0, .5, bell(1300, .09))))
    s['ui_back'] = (.4, mix((0, 1, tone(.09, 620, 330) * env(.09)), )); s['ui_error'] = (.45, mix((0, 1, tone(.12, 190, harm=(1, .6, .5, .4)) * env(.12, .004, 3)), (.13, 1, tone(.16, 150, harm=(1, .6, .5, .4)) * env(.16, .004, 3))))
    s['ui_equip'] = (.55, mix((0, 1, clang(520, .3, 3)), (.05, .6, thump(.15)))); s['ui_upgrade'] = (.6, room(mix((0, 1, clang(700, .35, 4)), (.16, 1, clang(880, .35, 4)), (.32, .8, arp((C[12], C[16], C[19], C[24]), .05))), .5, .3))
    s['ui_buy'] = (.5, mix(*[(i * .055, .7, bell(f, .2, 7)) for i, f in enumerate((2100, 2600, 2350, 3100))])); s['ui_claim'] = (.6, room(arp((C[7], C[12], C[16], C[19], C[24]), .06, .5), .6, .3))
    s['level_up'] = (.75, room(mix((0, .8, arp((C[0], C[4], C[7], C[12], C[16], C[19], C[24]), .075, .8, 4)), (.5, .5, tone(1, C[12], harm=(1, .5, .3)) * env(1, .05, 3)), (.5, .4, tone(1, C[19], harm=(1, .5, .3)) * env(1, .05, 3))), 1, .35))
    s['unlock'] = (.7, room(mix((0, .5, whoosh(.4, 400, 4000)), (.3, 1, clang(330, .8, 4)), (.36, .8, arp((C[9], C[14], C[18], C[21], C[26]), .07, .7, 4))), 1, .35))
    br = lambda d, f: drive(tone(d, f, harm=(1, .8, .7, .55, .4, .3, .2), vib=.004) * np.minimum(1, T(d) / .03) * np.minimum(1, (d - T(d)) / .12), 1.5)
    s['victory'] = (.8, room(mix(*[(t, .35, br(d, f / 2)) for t, d, fs in ((0, .16, (C[12], C[7], C[4])), (.18, .16, (C[12], C[7], C[4])), (.36, .16, (C[12], C[7], C[4])), (.54, .42, (C[15], C[10], C[7])), (1.0, .36, (C[14], C[10], C[5])), (1.4, 1.3, (C[16], C[12], C[7], C[0]))) for f in fs], (1.4, .8, boom(.8)), (0, .4, thump()), (.54, .4, thump())), 1.2, .35))
    s['defeat'] = (.7, room(mix(*[(t, .4, br(d, f / 2)) for t, d, fs in ((0, .5, (C[12], C[8], C[3])), (.55, .5, (C[10], C[7], C[3])), (1.1, 1.4, (C[8], C[3], C[0]))) for f in fs], (1.1, .9, boom(1))), 1.3, .4))
    for i, (n, f) in enumerate(EL.items()):
        s['cast_' + n] = (.6, room(mix((0, .55, whoosh(.45, 300, 2200, i + 2)), (.08, 1, f(.55, 20 + i))), .5, .3)); s['hit_' + n] = (.8, room(mix((0, 1, thump(.22, 190, 45)), (0, .9, f(.42, 40 + i)), (0, .4, noise(.05, 3000, 1200, .6, i) * env(.05, .001, 4))), .35, .4))
    s['slash'] = (.65, mix((0, 1, whoosh(.2, 900, 5000)), (.05, .25, clang(1900, .2, 2)))); s['slash_heavy'] = (.8, room(mix((0, 1, whoosh(.3, 350, 3800)), (.12, .8, boom(.4, 150, 40)), (.12, .35, clang(950, .4, 4))), .4, .4)); s['barrage'] = (.55, mix((0, 1, whoosh(.11, 1200, 5200, 6)), (.03, .5, thump(.08, 300, 90))))
    s['block'] = (.75, mix((0, 1, thump(.18, 230, 70)), (0, .6, clang(420, .28, 5)), (0, .5, noise(.06, 1800, None, .7) * env(.06, .001, 4))))
    s['guard_up'] = (.6, room(mix((0, .7, tone(.5, 180, 520, .6, (1, .5, .3)) * env(.5, .05, 3)), (.1, .4, bell(1046, .5)), (.1, .3, bell(1568, .5))), .5, .3)); s['crit'] = (.85, room(mix((0, 1, boom(.5, 220, 38)), (0, .7, clang(1500, .35, 7)), (0, .5, noise(.12, 5000, 900, .6) * env(.12, .001, 4))), .5, .45))
    s['hit_weak'] = (.65, mix((0, .8, thump(.16, 260, 70)), (.02, .6, bell(1760, .3)), (.07, .6, bell(2637, .3)))); s['break'] = (.95, room(mix((0, 1, boom(.8, 170, 28)), (0, .8, crackle(.6, 34, 5, 2000, 9000)), (0, .7, clang(640, .8, 9)), (.05, .5, noise(.6, 5000, 700, .7) * env(.6, .002, 5))), .9, .45)); s['stagger'] = (.5, tone(.5, 500, 240, 1, (1, .4), .09) * env(.5, .02, 2.5))
    s['windup'] = (.45, mix((0, 1, tone(.45, 150, 420, 1.4, (1, .4, .3)) * swell(.45, 1.6)), (0, .5, noise(.45, 700, 3500, 1.8) * swell(.45)))); s['enemy_die'] = (.75, room(mix((0, .8, tone(.5, 380, 55, .7, (1, .6, .4, .3)) * env(.5, .004, 3)), (.05, .7, noise(.5, 2200, 250, .9) * env(.5, .01, 4)), (.1, .5, thump(.3))), .5, .4))
    n = T(1.5); s['boss_roar'] = (.95, room(drive(tone(1.5, 95, 52, 1.2, (1, .9, .8, .6, .5, .4, .3), .05) * (1 + .6 * np.sin(2 * np.pi * 31 * n)) * np.sin(np.pi * (n / 1.5) ** .5) + .5 * noise(1.5, 700, 260, 1.1) * np.sin(np.pi * (n / 1.5) ** .5), 2.5), 1, .5))
    s['ult_charge'] = (.7, mix((0, 1, tone(1, 110, 880, 1.8, (1, .5, .35, .2)) * swell(1, 1.3)), (0, .7, noise(1, 400, 6000, 1.5) * swell(1, 2)), (0, .3, tone(1, 220, 1760, 1.8) * swell(1, 1.5)))); s['ult_release'] = (1, room(mix((0, 1, boom(1.3, 190, 24)), (0, .8, noise(1.1, 4000, 180, .6) * env(1.1, .003, 4)), (0, .5, clang(300, 1, 9)), (.02, .4, whoosh(.6, 3000, 300))), 1.2, .5))
    s['heal'] = (.55, room(arp((C[12], C[16], C[21], C[24], C[28]), .07, .7, 4), .8, .35))
    s['turn_ready'] = (.45, room(mix((0, 1, bell(C[19], .4)), (.08, 1, bell(C[24], .5))), .4, .3))
    s['reaction'] = (.85, room(mix((0, .8, boom(.6, 260, 40)), (0, .6, zap(.35, 77)), (.05, .6, arp((C[20], C[26], C[32]), .035, .4))), .6, .4)); s['wave'] = (.6, room(mix((0, 1, boom(.6, 130, 45)), (.22, .9, boom(.6, 130, 45))), .7, .4)); s['star'] = (.6, room(mix((0, 1, bell(C[28], .5)), (0, .6, thump(.12, 300, 90)), (.03, .5, bell(C[35], .5))), .5, .3))
    return s


def make():
    for n, (p, x) in all_sounds().items(): write(os.path.join(OUT, n + '.wav'), x, p)


JOBS = [('make', ())]
