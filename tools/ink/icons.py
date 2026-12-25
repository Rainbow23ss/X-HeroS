"""Icons, 256 px, inked by hand. Grey ones take their colour in the game, the others carry their own. python tools/ink/icons.py [name ...]"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__)); from pen import *
G, W, D = 0xE4DFE8, 0xFFFFFF, 0x9C93A6
GOLD, RUBY, BLUE, GREEN, WOOD, VIOLET, BONE, STEEL = 0xF0B94E, 0xC93A4C, 0x4F7FD8, 0x4FB07C, 0x9A5E3C, 0x8A5CD6, 0xF6EAD0, 0xC9D0E0
ICONS = {}
def icon(f): ICONS[f.__name__] = f; return f
def P(r, a): return (r * math.sin(math.radians(a)), -r * math.cos(math.radians(a)))
def flip(p): return [(-q[0], *q[1:]) for q in p]
def curl(s, x, y, r, a=0, way=1, w=7, c=INK, turns=1.4): s.line(spiral(x, y, r, turns, a, way), w, c, (.8, .5))
def plus(r, w, x=0, y=0): return poly([(x - w, y - r), (x + w, y - r), (x + w, y - w), (x + r, y - w), (x + r, y + w), (x + w, y + w), (x + w, y + r), (x - w, y + r), (x - w, y + w), (x - r, y + w), (x - r, y - w), (x - w, y - w)])
def shield(k=1, x=0, y=0): return shape([(x + a * k, y + b * k, *c) for a, b, *c in ((0, -108, 1), (40, -88), (88, -86, 1), (92, -10), (58, 66), (0, 112, 1), (-58, 66), (-92, -10), (-88, -86, 1), (-40, -88))])
FLAME = [(14, -116, 1), (24, -66), (66, -24), (82, 34), (52, 92), (0, 110), (-54, 92), (-84, 38), (-70, -14), (-46, -52, 1), (-34, -14), (-14, -56)]
BOLT = [(34, -116, 1), (-64, 12, 1), (-12, 16, 1), (-40, 116, 1), (68, -26, 1), (14, -30, 1), (62, -112, 1)]
DROP = [(4, -114, 1), (34, -46), (76, 24), (58, 86), (0, 110), (-58, 86), (-74, 24), (-34, -44)]

# ---- elements and shapes of attack
@icon
def el_fire(s): s.form(shape(FLAME), G, sh=(18, -8)); s.raw(shape([(q[0] * .5 - 2, q[1] * .5 + 46, *q[2:]) for q in FLAME]), W); curl(s, 0, 62, 20, 2, 1, 6, D)
@icon
def el_water(s): s.form(shape(DROP), G, sh=(18, -8)); curl(s, 4, 38, 34, 2.4, 1, 9, D); s.line([(-46, 20), (-30, -16), (-12, -44)], 10, W)
@icon
def el_lightning(s): s.form(poly(BOLT), G, sh=(14, -5)); s.raw(poly([(34, -104), (-44, 4), (-20, 6), (48, -104)]), W)
@icon
def el_wind(s):
    for p, w in (([(-108, 30), (-30, 38), (50, 28)] + spiral(56, -20, 48, 1.3, 1.5, -1), 26), ([(-104, -26), (-60, -22)] + spiral(-34, -58, 36, 1.3, 1.5, -1), 21), ([(-70, 76), (0, 80)] + spiral(42, 62, 26, 1.2, 1.9, -1)[::1], 18)): q = ribbon(p, lambda t: w * (.35 + .65 * math.sin(min(1, t / .4) * math.pi / 2)) * (1 - .45 * t)); s.outline(q); s.ops, o = s.ops, None; s.raw(q, G); s.raw(cut(q, move(q, 0, -5)), D)
@icon
def el_ice(s):
    for a in range(30, 390, 60): s.form(poly([P(16, a - 90), P(56, a - 14), P(74, a), P(56, a + 14), P(16, a + 90)]), D, sh=None, hi=None)
    for a in range(0, 360, 60): g = poly([(0, 0), P(66, a - 17), P(116, a), P(66, a + 17)]); s.form(g, W, sh=None, hi=None); s.raw(poly([(0, 0), P(116, a), P(66, a + 17)]), D)
    s.form(disc(0, 0, 20), W, sh=(6, -5), hi=None)
@icon
def el_earth(s):
    s.form(poly([(-112, 96), (-78, 6), (-44, -16), (-14, -104), (30, -74), (58, 2), (88, 18), (112, 96)]), G, sh=(30, -8)); s.raw(poly([(-14, -100), (28, -72), (16, -24), (-22, -30)]), W); s.line([(-22, -30), (-8, 24), (-38, 90)], 8); s.line([(16, -24), (36, 34), (24, 92)], 7); curl(s, -66, 62, 20, 3, 1, 7)
@icon
def el_light(s):
    for i in range(16): a = i * 22.5; r = 118 if i % 2 == 0 else 86; s.form(poly([P(46, a - 11), P(r, a), P(46, a + 11)]), W if i % 2 == 0 else D, sh=None, hi=None)
    s.form(disc(0, 0, 52), W, sh=(12, -10), hi=None); curl(s, 0, 2, 28, 1, 1, 8, D)
@icon
def el_shadow(s): m = cut(disc(-8, 0, 104), disc(40, -26, 84)); s.form(m, G, sh=(0, -12)); s.form(star(52, -28, 44, 13), W, sh=None, hi=None); curl(s, -66, 28, 18, 0, 1, 7, D)
@icon
def form_slash(s):
    for x, y, k in ((22, 22, 1), (-26, -20, .68)): s.form(shape([(x + a * k, y + b * k, *c) for a, b, *c in ((78, -112, 1), (70, -10), (10, 60), (-104, 76, 1), (-20, 86), (70, 50), (98, -40))]), W if k == 1 else G, sh=(8, -8))
@icon
def form_burst(s): s.form(poly([P((112 if i % 4 == 0 else 92) if i % 2 == 0 else 52, i * 20) for i in range(18)]), G, sh=(14, -10)); s.form(star(0, 0, 52, 24, 8, .2), W, ink=5, sh=None, hi=None)
@icon
def form_barrage(s):
    for x, y in ((-18, -70), (14, 0), (-18, 70)): s.form(poly([(x - 88, y - 24), (x - 70, y - 10), (x + 24, y - 10), (x + 16, y - 32), (x + 96, y), (x + 16, y + 32), (x + 24, y + 10), (x - 70, y + 10), (x - 88, y + 24), (x - 76, y)]), W if y == 0 else G, sh=(0, -10))
@icon
def form_guard(s): s.form(shield(), G, sh=(18, -10)); s.form(shield(.62), W, ink=5, sh=(12, -7), hi=None); s.line([(0, -60), (0, 62)], 7); s.line([(-52, -10), (0, -4), (52, -10)], 7)
@icon
def form_ultimate(s): s.form(cut(disc(0, 0, 74), disc(0, 0, 54)), D, sh=None, hi=None); s.form(star(0, 0, 122, 26), W, sh=None, hi=None); [s.raw(poly([(0, 0), P(122, a), P(26, a + 45)]), D) for a in (0, 90, 180, 270)]; s.form(disc(0, 0, 17), W, ink=5, sh=(5, -4), hi=None)

# ---- roles
def blade(s, a, k=1.0, c=G, g=G, x=0, y=0, h=G):
    T = lambda q: move(turn(size(q, k), a), x, y); s.form(T(poly([(-15, 44), (-17, -92), (0, -122), (17, -92), (15, 44)])), c, sh=(9, 0)); s.raw(T(poly([(-3, 40), (-3, -92), (3, -92), (3, 40)])), D); s.form(T(box(-8, 60, 16, 42, 4)), h, sh=(5, 0)); s.form(T(shape([(-50, 40, 1), (-30, 50), (0, 42), (30, 50), (50, 40, 1), (40, 66), (0, 64), (-40, 66)])), g, sh=(0, -5)); s.form(T(disc(0, 110, 14)), g, sh=(5, -4))
@icon
def role_attack(s): blade(s, 45, .98); blade(s, -45, .98)
@icon
def role_defense(s): s.form(shield(), G, sh=(18, -10)); s.form(shield(.6), W, ink=5, sh=(12, -7), hi=None); s.raw(star(0, -4, 40, 14), D)
@icon
def role_health(s): s.form(shape([(0, 104, 1), (-84, 28), (-108, -30), (-84, -84), (-34, -90), (0, -52, 1), (34, -90), (84, -84), (108, -30), (84, 28)]), G, sh=(20, -10)); s.line([(-80, -28), (-70, -58), (-42, -66)], 13, W); curl(s, 44, -10, 26, 3, 1, 8, D)
@icon
def role_support(s): s.form(plus(106, 38), G, sh=(12, -10)); s.raw(star(0, 0, 52, 18), W); s.raw(star(0, 0, 24, 8), D)

# ---- gear
@icon
def slot_weapon(s): blade(s, 45, 1.12)
@icon
def slot_shield(s): form_guard(s)
@icon
def slot_helm(s): s.form(shape([(-84, 96, 1), (-92, 10), (-66, -68), (0, -98), (66, -68), (92, 10), (84, 96, 1), (30, 104, 1), (22, 20, 1), (0, 6), (-22, 20, 1), (-30, 104, 1)]), G, sh=(20, -8)); s.form(shape([(-14, -8, 1), (-12, -90), (6, -122), (34, -118), (16, -96), (14, -8, 1), (0, 6, 1)]), W, sh=(7, -4)); s.raw(shape([(-70, 14), (-46, 0), (-26, 14, 1), (-44, 28)]), INK); s.raw(shape([(70, 14), (46, 0), (26, 14, 1), (44, 28)]), INK)
@icon
def slot_gloves(s): s.form(shape([(-52, 52, 1), (-62, 6), (-100, -20), (-104, -52), (-78, -56), (-50, -26, 1), (-56, -92), (-30, -104), (-16, -50, 1), (-14, -108), (14, -112), (20, -52, 1), (32, -100), (56, -96), (54, -44, 1), (70, -78), (92, -64), (78, 0), (62, 52, 1)]), G, sh=(16, -8)); s.form(shape([(-70, 48, 1), (0, 58), (78, 46, 1), (70, 106, 1), (0, 114), (-60, 108, 1)]), W, sh=(14, -10)); [s.line([(x, -48), (x + 2, -14)], 6) for x in (-16, 20, 52)]
@icon
def slot_armor(s): s.form(shape([(-44, -100, 1), (0, -72), (44, -100, 1), (100, -84, 1), (106, -30), (72, -14, 1), (76, 60), (52, 98), (0, 112, 1), (-52, 98), (-76, 60), (-72, -14, 1), (-106, -30), (-100, -84, 1)]), G, sh=(18, -8)); s.line([(0, -66), (0, 104)], 8); s.line([(-58, 24), (-26, 40), (0, 28), (26, 40), (58, 24)], 7); [curl(s, x, -12, 20, 1, w, 7, D) for x, w in ((-36, 1), (36, -1))]
@icon
def slot_boots(s): s.form(shape([(-64, -98, 1), (26, -98, 1), (20, -10), (40, 26), (96, 44), (112, 70), (124, 44, 1), (118, 92, 1), (-62, 92, 1), (-50, 0)]), G, sh=(18, -8)); s.form(shape([(-74, -112, 1), (36, -112, 1), (30, -74, 1), (-68, -74, 1)]), W, sh=(12, -8)); s.form(shape([(-68, 86, 1), (120, 88, 1), (106, 110, 1), (-66, 110, 1)]), D, sh=None, hi=None); curl(s, -12, 40, 20, 0, 1, 7, D)

# ---- states
def arrow(up, w=1): d = -1 if up else 1; return poly([(0, d * 108), (-70 * w, d * 22), (-30 * w, d * 22), (-30 * w, -d * 104), (30 * w, -d * 104), (30 * w, d * 22), (70 * w, d * 22)])
@icon
def st_airborne(s): s.form(move(size(arrow(True), .72), 0, -40), W, sh=(8, -6)); [s.form(disc(0, y, r, 13), G, sh=(0, -6)) for y, r in ((44, 74), (74, 48), (100, 24))]
@icon
def st_bleed(s): s.form(shape(DROP), G, sh=(18, -8)); [s.line([(x + 18, -10), (x, 30), (x - 16, 76)], 14) for x in (-28, 6, 40)]
@icon
def st_bomb(s): s.form(disc(-12, 26, 82), G, sh=(20, -14)); s.form(turn(box(16, -72, 44, 30, 5), 38, 38, -57), D, sh=None); s.line([(48, -66), (66, -96), (92, -84)], 11, INK, (1, .8)); s.form(star(98, -80, 32, 12, 5), W, ink=5, sh=None, hi=None); s.line([(-66, 20), (-54, -14), (-24, -30)], 12, W)
@icon
def st_burn(s): el_fire(s)
@icon
def st_chill(s):
    for a in range(0, 180, 60): q = turn(box(-10, -112, 20, 224, 8), a); s.outline(q)
    for a in range(0, 360, 60):
        for d in (-1, 1): q = tube([P(62, a), P(94, a + d * 24)], (15, 13)); s.outline(q); s.raw(q, G)
    for a in range(0, 180, 60): s.raw(turn(box(-10, -112, 20, 224, 8), a), W); s.raw(turn(box(3, -112, 7, 224, 3), a), D)
@icon
def st_crack(s): s.form(shield(), G, sh=(18, -10)); s.raw(poly([(-8, -108), (24, -100), (-2, -48), (34, -20), (4, 22), (24, 52), (2, 112), (-8, 58), (-26, 24), (8, -14), (-28, -40)]), INK)
def skull(s, c=G):
    s.form(shape([(-36, 108, 1), (-42, 66), (-88, 40), (-98, -26), (-60, -92), (0, -108), (60, -92), (98, -26), (88, 40), (42, 66), (36, 108, 1)]), c, sh=(20, -10)); [s.raw(shape([(x - 32, -6), (x, -36), (x + 32, -8), (x + 18, 30), (x - 20, 28)]), INK) for x in (-42, 42)]; s.raw(shape([(0, 24, 1), (13, 52, 1), (-13, 52, 1)]), INK); [s.line([(x, 74), (x, 106)], 8, ends=(1, 1)) for x in (-18, 0, 18)]
@icon
def st_curse(s): skull(s); curl(s, 0, -72, 18, 1, 1, 7)
@icon
def skull_(s): skull(s, BONE)
def eye(s): s.form(shape([(-114, 0, 1), (-54, -56), (0, -68), (54, -56), (114, 0, 1), (54, 54), (0, 66), (-54, 54)]), G, sh=(0, -14)); s.form(disc(0, -2, 42), W, sh=None, hi=None); s.raw(disc(0, -2, 20), INK); s.raw(disc(-8, -10, 7), W)
@icon
def st_dazzle(s): eye(s); s.form(turn(box(-15, -124, 30, 248, 4), 42), W, sh=(8, 0))
@icon
def st_focus(s): eye(s); s.form(star(76, -72, 42, 12), W, ink=6, sh=None, hi=None)
@icon
def st_evasion(s): [s.form(shape([(x - 44, 108, 1), (x - 46, 10), (x - 22, -34), (x - 30, -70), (x, -106), (x + 30, -70), (x + 22, -34), (x + 46, 10), (x + 44, 108, 1)]), c, sh=(12, -5)) for x, c in ((-54, 0x7D748A), (-6, 0xB4ACC0), (46, W))]
@icon
def st_fortify(s): role_defense(s)
@icon
def st_frozen(s): [(s.form(poly([(x - w, 106), (x - w * 1.1, b), (x + t, a), (x + w, b + 14), (x + w, 106)]), G, sh=None, hi=None), s.raw(poly([(x - w, 106), (x - w * 1.1, b), (x + t, a), (x - 2, b + 24), (x - 2, 106)]), W), s.raw(poly([(x + w * .4, 106), (x + w * .4, b + 18), (x + w, b + 14), (x + w, 106)]), D)) for x, w, a, b, t in ((-66, 28, -18, 30, -14), (66, 28, 0, 40, 14), (0, 38, -116, -44, 0))]
@icon
def st_haste(s): [s.form(poly([(x - 34, -92), (x + 4, -92), (x + 50, 0), (x + 4, 92), (x - 34, 92), (x + 8, 0)]), c, sh=(0, -10)) for x, c in ((-64, D), (-6, G), (54, W))]
@icon
def st_mark(s): s.form(disc(0, 0, 84), G, sh=(14, -10)); s.raw(disc(0, 0, 54), INK); s.raw(disc(0, 0, 24), W); [s.form(turn(box(-11, -120, 22, 58, 4), a), W, ink=6, sh=None) for a in (0, 90, 180, 270)]
@icon
def st_might(s): blade(s, 0, .9, x=-36, y=10); s.form(move(size(arrow(True), .62), 56, 14), W, sh=(8, -6))
@icon
def st_regen(s): s.form(plus(84, 30, -14, 20), G, sh=(10, -8)); s.form(plus(40, 14, 74, -70), W, ink=6, sh=None)
@icon
def st_riposte(s): s.form(shield(.84, -14, 10), G, sh=(16, -9)); blade(s, 42, .84, W, x=26, y=-10)
@icon
def st_shock(s): el_lightning(s)
@icon
def st_stun(s): s.form(cut(disc(0, 52, 92, 34), disc(0, 46, 62, 17)), G, sh=(0, -8)); [s.form(star(x, y, r, r * .42, 5), W, sh=(5, -4), hi=None) for x, y, r in ((-68, -14, 42), (66, -20, 42), (0, -62, 54))]
@icon
def st_taunt(s): s.form(poly([(-104, -26), (-46, -26), (30, -90), (30, 90), (-46, 26), (-104, 26)]), G, sh=(12, -10)); s.form(poly([(-82, 34), (-44, 34), (-30, 98), (-66, 98)]), D, sh=None); [(s.outline(q, 6), s.raw(q, W)) for q in [tube(p, (11, 15)) for p in ([(54, -46), (104, -76)], [(58, 0), (116, 0)], [(54, 46), (104, 76)])]]
@icon
def st_ward(s): s.form(disc(0, 0, 108), G, sh=(16, -12)); s.raw(disc(0, 0, 80), INK); s.form(shield(.58, 0, 0), W, ink=0, sh=(12, -8), hi=None)
@icon
def st_weaken(s): s.form(arrow(False), G, sh=(14, -8)); s.line([(0, -92), (-12, -50), (10, -20), (-6, 24)], 8)
@icon
def st_wet(s): [s.form(shape([(x + a * k, y + b * k, *c) for a, b, *c in DROP]), c0, sh=(8, -5)) for x, y, k, c0 in ((-54, -28, .56, G), (56, -34, .56, G), (2, 44, .6, W))]

# ---- plain signs
@icon
def star_(s): g = star(0, 6, 118, 52, 5); s.form(g, G, sh=(0, 0), hi=None); [s.raw(poly([(0, 6), (118 * math.sin(i * .4 * math.pi), 6 - 118 * math.cos(i * .4 * math.pi)), (52 * math.sin((i * .4 + .2) * math.pi), 6 - 52 * math.cos((i * .4 + .2) * math.pi))]), D if i in (1, 2) else 0xC4BCCC) for i in range(5)]; s.raw(poly([(0, 6), (0, -112), (-30, -36)]), W)
@icon
def check(s): s.form(poly([(-106, 8), (-70, -30), (-28, 14), (74, -96), (110, -60), (-26, 88)]), G, sh=(4, -14))
@icon
def lock_(s): s.form(cut(shape([(-62, -10, 1), (-62, -70), (0, -116), (62, -70), (62, -10, 1)]), shape([(-32, -4, 1), (-32, -58), (0, -84), (32, -58), (32, -4, 1)])), D, sh=(8, -5)); s.form(shape([(-88, -20, 1), (0, -28), (88, -20, 1), (82, 60), (60, 100), (0, 112), (-60, 100), (-82, 60)]), G, sh=(18, -10)); s.raw(disc(0, 24, 20), INK); s.raw(poly([(-8, 30), (8, 30), (15, 74), (-15, 74)]), INK)
@icon
def music(s): s.form(shape([(-40, 66, 1), (-40, -84, 1), (84, -112, 1), (84, 40, 1), (56, 40, 1), (56, -56, 1), (-12, -40, 1), (-12, 66, 1)]), G, sh=(8, -8)); [s.form(turn(disc(x, y, 38, 28), -20, x, y), W, sh=(9, -8)) for x, y in ((-46, 74), (50, 48))]
@icon
def sound(s): s.form(poly([(-104, -36), (-52, -36), (14, -96), (14, 96), (-52, 36), (-104, 36)]), G, sh=(12, -10)); [(s.outline(q, 7), s.raw(q, W)) for q in (ribbon([P(r, a) for a in range(50, 134, 8)], lambda t: 17 * math.sin(math.pi * (.15 + t * .7)) ** .5) for r in (62, 104))]
@icon
def settings(s): g = poly([P(116 if (i % 4) in (1, 2) else 84, i * 11.25 + 5) for i in range(32)]); s.form(g, G, sh=(16, -10)); s.raw(disc(0, 0, 46), INK); s.raw(star(0, 0, 44, 14, 4), W)
@icon
def achievement(s):
    for d in (-1, 1): p = [(d * 50, -70), (d * 104, -76), (d * 104, -14), (d * 40, 14)]; q = ribbon(p, lambda t: 18); s.outline(q); s.raw(q, GOLD)
    s.form(shape([(-68, -104, 1), (68, -104, 1), (60, -20), (20, 34), (14, 72, 1), (-14, 72, 1), (-20, 34), (-60, -20)]), GOLD, sh=(18, -6)); s.form(shape([(-58, 74, 1), (58, 74, 1), (68, 108, 1), (-68, 108, 1)]), WOOD, sh=(12, -8)); s.glass(shape([(-32, -72, 1), (0, -88), (32, -72, 1), (26, -24), (0, 6, 1), (-26, -24)]), (RUBY, 0xE8602C, VIOLET, 0xFFE08A), 7, 3, 4, ink=4)
@icon
def arena(s): blade(s, 45, 1, STEEL, GOLD, h=WOOD); blade(s, -45, 1, STEEL, GOLD, h=WOOD); s.form(shield(.6, 0, -4), GOLD, sh=(8, -6)); s.glass(shield(.45, 0, -4), (RUBY, 0xE8602C, 0xA02840, AMBER), 7, 5, 4, ink=3)
AMBER = 0xF0A03C
@icon
def bag(s): q = ribbon([(-36, -64), (-32, -110), (32, -110), (36, -64)], lambda t: 17); s.outline(q); s.raw(q, 0x6E3E2C); s.form(shape([(-72, -66, 1), (72, -66, 1), (102, 40), (80, 104), (0, 112), (-80, 104), (-102, 40)]), 0xA8683E, sh=(20, -10)); s.form(shape([(-80, -72, 1), (80, -72, 1), (92, -6), (40, 30), (0, 38, 1), (-40, 30), (-92, -6)]), 0xC07C48, sh=(16, -8)); s.form(shape([(0, 14, 1), (20, 38), (0, 64, 1), (-20, 38)]), GOLD, ink=6, sh=(6, -4)); [curl(s, d * 56, 72, 18, 1, d, 7, 0x6E3E2C) for d in (-1, 1)]
@icon
def book(s): s.form(poly([(-86, -92), (78, -104), (98, 82), (-66, 104)]), BONE, sh=(8, -12)); s.form(poly([(-92, -104), (76, -112), (92, 64), (-76, 84)]), 0x4B4AA8, sh=(16, -8)); s.form(poly([(-92, -104), (-64, -106), (-48, 82), (-76, 84)]), 0x33307C, ink=5, sh=None, hi=None); s.form(disc(14, -18, 48), GOLD, ink=5, sh=(8, -6)); [s.raw(poly([(14 + r * math.sin(b), -18 - r * math.cos(b)) for r, b in ((8, a + .1), (38, a + .1), (38, a + .68), (8, a + .68))]), c) for a, c in ((i * math.pi / 4, (RUBY, AMBER, VIOLET, 0x3FA79A)[i % 4]) for i in range(8))]
@icon
def chest(s):
    s.form(shape([(-104, -8, 1), (-100, -70), (-50, -104), (50, -104), (100, -70), (104, -8, 1)]), WOOD, sh=(18, -8)); s.raw(shape([(-92, -8, 1), (-60, -30), (0, -38), (60, -30), (92, -8, 1), (92, 12, 1), (-92, 12, 1)]), 0xFFD978); [s.raw(disc(x, y, 13), c) for x, y, c in ((-52, -18, 0xF0A03C), (-14, -26, 0xFFF0B8), (24, -22, 0xF0A03C), (60, -14, 0xFFF0B8))]; s.form(poly([(-18, -44), (0, -62), (20, -44), (0, -16)]), 0x5AC8E0, ink=5, sh=(7, -3)); s.form(shape([(-106, 6, 1), (106, 6, 1), (98, 100, 1), (0, 108), (-98, 100, 1)]), 0xA8683E, sh=(20, -10))
    for x in (-74, 74): s.form(poly([(x - 13, 4), (x + 13, 4), (x + 12, 102), (x - 12, 102)]), GOLD, ink=5, sh=(7, 0)); s.form(shape([(x - 13, -10, 1), (x - 12, -86), (x + 12, -86), (x + 13, -10, 1)]), GOLD, ink=5, sh=(7, 0))
    s.form(shape([(0, 2, 1), (26, 30), (0, 72, 1), (-26, 30)]), GOLD, sh=(8, -5)); s.raw(disc(0, 28, 8), INK); s.raw(poly([(-4, 30), (4, 30), (7, 52), (-7, 52)]), INK)
@icon
def crown(s): s.form(shape([(-90, 60, 1), (-108, -52, 1), (-50, -2), (-34, -62, 1), (0, -104, 1), (34, -62, 1), (50, -2), (108, -52, 1), (90, 60, 1)]), GOLD, sh=(16, -8)); s.form(shape([(-94, 52, 1), (0, 64), (94, 52, 1), (88, 92, 1), (0, 104), (-88, 92, 1)]), 0xD8923A, sh=(12, -8)); [s.form(disc(x, y, 14), c, ink=5, sh=(5, -4)) for x, y, c in ((-108, -58, RUBY), (0, -108, 0x3FA79A), (108, -58, RUBY))]; s.form(shape([(0, -40, 1), (18, -8), (0, 32, 1), (-18, -8)]), RUBY, ink=5, sh=(6, -4)); [curl(s, d * 44, 32, 14, 1, d, 6, 0x9A5A20) for d in (-1, 1)]
@icon
def gold(s):
    for x, y in ((-50, 42), (52, 46), (0, -44)): s.form(disc(x, y, 58), 0xD8923A, sh=None, hi=None); s.raw(disc(x - 1, y - 5, 54), GOLD); s.raw(cut(disc(x - 1, y - 5, 44), disc(x + 3, y - 8, 41)), 0xB06E28); s.raw(star(x, y - 5, 32, 10), 0xFFF0B8); s.raw(poly([(x, y - 5), (x, y + 27), (x + 7, y + 2)]), 0xB06E28)
@icon
def hero(s): s.form(shape([(-92, 112, 1), (-82, 62), (-30, 44), (30, 44), (82, 62), (92, 112, 1)]), RUBY, sh=(16, -8)); s.form(shape([(-52, -40), (52, -40), (54, 8), (0, 62), (-54, 8)]), 0xF2C6A0, sh=(14, -6)); s.form(poly([(-74, -14), (-104, -48), (-62, -54), (-76, -104), (-28, -76), (4, -122), (28, -76), (78, -100), (62, -52), (98, -34), (58, -14), (30, -38), (4, -18), (-22, -40), (-48, -14)]), 0xE9ECF6, sh=(12, -8)); [s.raw(disc(x, 8, 8, 12), INK) for x in (-20, 26)]; s.line([(-10, 36), (6, 40), (22, 32)], 7); s.form(shape([(-46, 58, 1), (0, 74), (48, 56, 1), (56, 84), (0, 100), (-54, 86)]), 0xF0762E, ink=6, sh=(8, -6))
@icon
def lair(s): s.form(shape([(-112, 104, 1), (-100, 10), (-60, -62), (-20, -84), (0, -112, 1), (24, -84), (66, -58), (102, 14), (112, 104, 1)]), 0x7D6CA8, sh=(20, -8)); s.raw(shape([(-62, 104, 1), (-60, 20), (0, -50, 1), (60, 20), (62, 104, 1)]), INK); [s.raw(shape([(x - 16, 14, 1), (x + 4, 6), (x + 14, 22, 1), (x, 30)] if x < 0 else [(x + 16, 14, 1), (x - 4, 6), (x - 14, 22, 1), (x, 30)]), 0xFFB23E) for x in (-24, 24)]; [s.raw(poly([(x - 9, 50), (x + 9, 50), (x, 78)]), BONE) for x in (-34, -12, 12, 34)]; [curl(s, d * 82, 46, 18, 1, d, 7) for d in (-1, 1)]
@icon
def map_(s): s.form(poly([(-108, -72), (-38, -96), (34, -70), (106, -94), (106, 74), (34, 98), (-38, 72), (-108, 96)]), 0xE9CF98, sh=(0, -12)); s.raw(poly([(-38, -96), (34, -70), (34, 98), (-38, 72)]), 0xC9A66E); s.line([(-38, -94), (-38, 72)], 5, ends=(1, 1)); s.line([(34, -70), (34, 96)], 5, ends=(1, 1)); s.line([(-88, 58), (-54, 14), (-16, 34), (12, -4), (48, 14)], 11, RUBY, (1, 1)); curl(s, -70, -30, 18, 0, 1, 7, 0x9A6E3C); s.form(shape([(62, 26, 1), (34, -26), (40, -62), (62, -74), (84, -62), (90, -26)]), RUBY, sh=(9, -5)); s.raw(disc(62, -40, 11), BONE)
@icon
def medal(s): s.form(poly([(-62, -114), (-18, -114), (16, -10), (-30, -4)]), RUBY, sh=(10, 0)); s.form(poly([(62, -114), (18, -114), (-16, -10), (30, -4)]), BLUE, sh=(10, 0)); s.form(disc(0, 42, 68), GOLD, sh=(14, -10)); s.raw(disc(0, 42, 50), 0xC27E30); s.form(star(0, 42, 46, 19, 5), 0xFFE9A8, ink=4, sh=None, hi=None)
@icon
def portal(s):
    s.form(shape([(-80, 108, 1), (-86, -10), (-50, -74), (0, -116, 1), (50, -74), (86, -10), (80, 108, 1)]), 0x6A5AA0, sh=(14, -6)); g = shape([(-56, 108, 1), (-60, -4), (-34, -54), (0, -84, 1), (34, -54), (60, -4), (56, 108, 1)]); s.outline(g, 5); s.raw(g, 0x6A3FC0); s.raw(shape([(-34, 104, 1), (-36, 10), (0, -46), (36, 10), (34, 104, 1)]), 0xA874F0); s.raw(shape([(-14, 100, 1), (-14, 26), (0, -4), (14, 26), (14, 100, 1)]), 0xF6E6FF); curl(s, 0, 40, 24, 2, 1, 7, 0x8A54DC); [s.form(star(x, y, 20, 6), 0xFFE08A, ink=4, sh=None, hi=None) for x, y in ((-92, -70), (92, -64), (100, 30), (-102, 34))]
@icon
def power(s): s.form(poly([P((116 if i % 4 == 0 else 86) if i % 2 == 0 else 48, i * 22.5) for i in range(16)]), 0xF0762E, sh=(14, -10)); s.form(star(0, 0, 58, 24, 6), 0xFFE08A, ink=5, sh=(7, -5), hi=None)
@icon
def quest(s): s.form(shape([(-74, -84, 1), (74, -84, 1), (68, 0), (76, 88, 1), (-76, 88, 1), (-68, 0)]), BONE, sh=(14, 0)); [s.form(box(-96, y, 192, 32, 15), 0xD8A860, sh=(0, -9)) for y in (-110, 78)]; s.line([(-48, -44), (0, -48), (46, -44)], 10, 0x7A4A34); s.line([(-48, -10), (0, -14), (40, -10)], 10, 0x7A4A34); s.line([(-48, 24), (-20, 20), (6, 24)], 10, 0x7A4A34); s.form(disc(42, 44, 25), RUBY, ink=6, sh=(7, -5)); s.raw(star(42, 44, 15, 5), 0xFFD0B0)
@icon
def shard(s): [(s.form(poly([(x - w, 104), (x - w * 1.15 + t * .5, b), (x + t, a), (x + w + t * .4, b + 14), (x + w, 104)]), c, sh=None, hi=None), s.raw(poly([(x - w, 104), (x - w * 1.15 + t * .5, b), (x + t, a), (x - 2 + t * .4, b + 26), (x - 2, 104)]), lite(c, .5))) for x, w, a, b, t, c in ((-62, 24, -14, 30, -26, 0x6FC8E8), (62, 24, -2, 40, 26, 0xE88AB8), (0, 36, -116, -40, 4, VIOLET))]
@icon
def shop(s):
    s.form(poly([(-82, -20), (82, -20), (82, 106), (-82, 106)]), 0xB87A4C, sh=(14, 0)); s.form(shape([(-22, 106, 1), (-24, 42), (4, 14, 1), (32, 42), (30, 106, 1)]), 0x4A2A3C, ink=5, sh=None, hi=None); s.raw(disc(20, 66, 5), GOLD)
    for i in range(5): x = -104 + i * 41.6; s.form(shape([(x * .82, -100, 1), ((x + 41.6) * .82, -100, 1), (x + 41.6, -22, 1), (x + 38, 6), (x + 20.8, 14), (x + 3, 6), (x, -22, 1)]), (RUBY, BONE)[i % 2], ink=5, sh=(0, -10), hi=None)
def gem(s, c): s.form(poly([(-68, -84), (68, -84), (110, -28), (0, 110), (-110, -28)]), c, sh=None, hi=None); f = [(poly([(-68, -84), (-34, -28), (-110, -28)]), .35), (poly([(-68, -84), (0, -84), (-34, -28)]), .62), (poly([(0, -84), (68, -84), (34, -28)]), .4), (poly([(-34, -28), (34, -28), (0, -84)]), .8), (poly([(-110, -28), (-34, -28), (0, 110)]), .18)]; [s.raw(p, lite(c, k)) for p, k in f]; s.raw(poly([(34, -28), (110, -28), (0, 110)]), dark(c, .45)); s.raw(poly([(68, -84), (110, -28), (34, -28)]), dark(c, .2)); [s.line(p, 4.5, ends=(1, 1)) for p in ([(-110, -28), (110, -28)], [(-34, -28), (0, 110)], [(34, -28), (0, 110)], [(-68, -84), (-34, -28)], [(-34, -28), (0, -84)], [(0, -84), (34, -28)], [(34, -28), (68, -84)])]
def facets(s, pts, c, mid=(0, 0), order=(.62, .35, .15, 0, -.3, -.45, -.25, .1), glow=0):
    """A cut stone: every side is a triangle to the middle with its own light."""
    s.form(poly(pts), c, (0, 0, glow), sh=None, hi=None)
    for j in range(len(pts)): k = order[j % len(order)]; s.raw(poly([pts[j], pts[(j + 1) % len(pts)], mid]), lite(c, k) if k >= 0 else dark(c, -k)); 
    for p in pts: s.line([p, mid], 4, ends=(1, .6))
@icon
def stone_green(s): c = 0x3FB070; s.form(shape([(-20, -104), (44, -92), (96, -30), (92, 44), (40, 98), (-42, 100), (-100, 48), (-98, -34)]), c, sh=(22, -14)); s.raw(shape([(-58, -52), (-10, -78), (28, -62), (-12, -40), (-52, -8), (-72, -18)]), lite(c, .7)); s.line([(10, -96), (24, -40), (-10, 6), (14, 52), (2, 96)], 6); s.line([(-10, 6), (-60, 30), (-92, 30)], 5); s.line([(24, -40), (90, -20)], 5); s.form(shape([(-16, 34, 1), (-6, -18), (36, -40, 1), (40, 4), (14, 34)]), lite(c, .5), ink=5, sh=(6, -4), hi=None); s.line([(-14, 34), (10, 4), (30, -28)], 4)
@icon
def stone_ancient(s): c = 0x4A7CE0; facets(s, [(0, -120), (52, -78), (60, 40), (22, 116), (-28, 112), (-62, 34), (-50, -80)], c, (0, -40), (.65, .1, -.25, -.45, -.2, .15, .45)); s.raw(poly([(-30, -28), (34, -30), (36, 50), (-34, 48)]), dark(c, .35)); [s.line(p, 11, 0xBFE6FF, (.8, .8)) for p in ([(-8, -18), (-8, 40)], [(-8, -16), (20, 2)], [(-8, 10), (20, 28)])]
@icon
def stone_sacred(s): s.form(cut(disc(0, 0, 118), disc(0, 0, 96)), GOLD, sh=(7, -6)); [s.form(move(turn(shape([(-13, -92, 1), (0, -126, 1), (13, -92, 1)]), a), 0, 0), GOLD, ink=5, sh=None, hi=None) for a in range(0, 360, 90)]; facets(s, [P(84, a) for a in range(0, 360, 45)], 0xF0A83C, (0, 0)); facets(s, [P(42, a + 22) for a in range(0, 360, 45)], 0xFFE9A8, (0, 0))
@icon
def stone_sun(s): [s.form(turn(shape([(-20, -66, 1), (-13, -92), (6 * (1 if i % 2 else -1), -124, 1), (13, -90), (20, -66, 1)]), i * 36), 0xF7C23C if i % 2 else 0xF07A2C, sh=(5, -4), hi=None) for i in range(10)]; s.form(disc(0, 0, 74), GOLD, sh=(9, -8)); s.glass(disc(0, 0, 60), (0xF6912E, 0xFFD25A, 0xE8542E, 0xFFF0B4), 12, 4, 6); s.form(disc(0, 0, 24), 0xFFF0B4, sh=(5, -4))
@icon
def stone_moon(s): c = 0x7E8FE8; m = cut(disc(-6, 0, 112), disc(38, -22, 88)); s.form(m, c, sh=None, hi=None); s.glass(m, (0x7E8FE8, 0xB7C4FA, 0x5A5FC0, 0xE6ECFF, 0x4E86C8), 16, 6, 6); s.form(star(46, -18, 48, 17), 0xF4F2FF, sh=(6, -5)); s.form(star(80, 58, 22, 8), 0xF6D98A, ink=5, sh=None, hi=None)
@icon
def stone_twin(s):
    for q, a, c in ((1, 24, 0xE06AA8), (-1, -24, 0x3FB9C4)): f = lambda p: [(p[0] * math.cos(math.radians(a)) - p[1] * math.sin(math.radians(a)) + q * 36, p[0] * math.sin(math.radians(a)) + p[1] * math.cos(math.radians(a)) + 8)]; facets(s, [f(p)[0] for p in ((0, -118), (34, -70), (36, 56), (0, 96), (-36, 56), (-34, -70))], c, f((0, -30))[0], (.1, -.35, -.45, -.1, .3, .65))
    s.form(tube([(-62, 58), (0, 76), (62, 58)], (26, 30, 26)), GOLD, sh=(3, -8)); s.form(disc(0, 74, 15), RUBY, ink=5, sh=(4, -3))
@icon
def stone_star(s):
    p = [P(122 if i % 2 == 0 else 56, i * 36) for i in range(10)]; p = [(x, y + 8) for x, y in p]; facets(s, p, 0xB45CE8, (0, 8), (-.1, .45, -.4, -.15, -.5, .15, -.2, .6, .1, .7)); s.form(star(0, 8, 40, 15), 0xFFF3FF, ink=5, sh=None, hi=None); s.form(star(84, -92, 24, 8), 0xFFE08A, ink=5, sh=None, hi=None)
@icon
def team(s): [(s.form(shape([(x - 46 * k, 104, 1), (x - 42 * k, 40), (x, 18), (x + 42 * k, 40), (x + 46 * k, 104, 1)]), c, sh=(12, -7)), s.form(disc(x, y, 36 * k), 0xF2C6A0, sh=(9, -7)), s.form(shape([(x - 40 * k, y + 4, 1), (x - 34 * k, y - 34 * k), (x, y - 56 * k, 1), (x + 34 * k, y - 34 * k), (x + 40 * k, y + 4, 1), (x, y - 14 * k)]), h, sh=(8, -5))) for x, y, k, c, h in ((-62, -30, .9, 0x4F7FD8, 0x5A3A2C), (62, -30, .9, 0x4FB07C, 0xF0B94E), (0, -14, 1.12, RUBY, 0xE9ECF6))]
@icon
def tower(s): s.form(shape([(-56, 108, 1), (-40, 20), (-50, -34, 1), (54, -34, 1), (42, 20), (60, 108, 1)]), 0x8A78BC, sh=(18, 0)); s.form(shape([(-76, -26, 1), (-30, -64), (8, -120, 1), (36, -64), (80, -26, 1), (0, -14)]), 0x4B3A84, sh=(16, -6)); s.line(spiral(22, -114, 13, 1.2, 3.1, 1), 8, ends=(.9, .5)); s.form(shape([(-16, 34, 1), (-16, 4), (0, -14, 1), (18, 4), (18, 34, 1)]), 0xFFC65A, ink=5, sh=None, hi=None); s.line([(1, -10), (1, 34)], 4, ends=(1, 1)); s.raw(shape([(-18, 108, 1), (-18, 74), (2, 54, 1), (22, 74), (22, 108, 1)]), INK)

@icon
def silk(s):
    y = 0xD7E2FF; s.line([(58, 44), (96, 58), (108, 88), (84, 108), (52, 100)], 13, 0xAFC2F5); s.form(shape([(-52, -66, 1), (52, -66, 1), (66, 0), (52, 66, 1), (-52, 66, 1), (-66, 0)]), y, sh=(18, -4))
    for i in range(5): s.line([(-58 + abs(i - 2) * 3, -46 + i * 23 + 6), (0, -46 + i * 23 + 11), (58 - abs(i - 2) * 3, -46 + i * 23 - 4)], 5, 0x8FA6E8)
    for k in (-1, 1): s.form(box(-78, 84 * k - 18, 156, 36, 14), 0x7E6CC8, sh=(0, -8))
    m = cut(disc(-2, 0, 40), disc(16, -10, 32)); s.form(m, GOLD, ink=6, sh=None, hi=None)
@icon
def mastery(s):
    for k in (-1, 1):
        s.line([(k * 18, 106), (k * 72, 78), (k * 100, 18), (k * 84, -52)], 9, 0x2E7D55)
        for x, y, a in ((58, 88, 70), (92, 48, 35), (104, 0, 8), (98, -46, -18), (74, -86, -42)): s.form(move(turn(shape([(0, -34, 1), (17, 0), (0, 32, 1), (-17, 0)]), a * k), x * k, y), GREEN, ink=6, sh=(5, -3), hi=None)
    s.form(star(0, 2, 70, 31, 5), GOLD, sh=(8, -6))

if __name__ == '__main__':
    for n, f in ICONS.items():
        n = n.rstrip('_')
        if len(sys.argv) > 1 and n not in sys.argv[1:]: continue
        s = Sheet(n, 0, 7); f(s); store(s, 256, 256, f'Art/Icons/{n}', -128, -128, 2)
    print(len(ICONS), 'icons')
