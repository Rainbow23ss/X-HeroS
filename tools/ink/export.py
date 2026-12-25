"""Figures for the game: one atlas of loose parts, one mask, and a mesh that hangs on bones.  python tools/ink/export.py [name ...]   "skins" stands for all the other clothes, hero_s1 for one of them
<name>.png colours, <name>_mask.png (red: first element, green: second, blue: glow), <name>.json bones and mesh.  Also the card pictures."""
import json, math, os, sys
from multiprocessing import Pool
import numpy as np, skia
from PIL import Image
sys.path.insert(0, os.path.dirname(__file__)); import heroes, beasts, skins, pen
ROOT = os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', 'Resources'); OUT, CARDS = os.path.join(ROOT, 'Figures'), os.path.join(ROOT, 'Art', 'Portraits')
NAMES = 'hero archer dancer elf monk orc paladin priest rogue seer smith warden witch harper briar captain maestro slime imp wolf golem wraith beetle knight shaman boss_ember boss_frost boss_storm boss_gale boss_quarry boss_tide boss_sun boss_umbra boss_chimera boss_void'.split()
WILD = 'slime imp wolf golem wraith beetle knight shaman'.split()
ELEMENTS = dict(fire=0xFF6E3C, ice=0x7FD8FA, lightning=0xFFD23F, wind=0x74E0A6, earth=0xC98F54, water=0x4C8DFA, light=0xFFEDB4, shadow=0x9C62FF)      # keep equal to Palette.cs
CARD = {'boss_storm': 'cakar', 'boss_tide': 'abra', 'boss_ember': 'narvok', 'boss_chimera': 'trivorax', 'boss_frost': 'isveth', 'boss_gale': 'zephyrax', 'boss_quarry': 'craghide', 'boss_sun': 'solmar', 'boss_umbra': 'nocthul', 'boss_void': 'malvoth', 'hero': 'alper'}
LIMBS = ('leg', 'arm', 'body', 'trunk', 'mane', 'legarm', 'legleg')
def make(n):
    if n in skins.S: return skins.wear(n)
    n = n[5:] if n.startswith('boss_') else n; return getattr(beasts, n)()

def pixels(sheet, k, box, mask=False):
    a = pen.picture([sheet], box[2] - box[0], box[3] - box[1], k, box[0], box[1], mask=mask).toarray(colorType=skia.kRGBA_8888_ColorType)
    return a
def weights(p, joints, soft):
    """Which two bones hold this point: found by its place along the line of joints."""
    if len(joints) == 1: return 0, 0, 0
    line = joints + [(2 * joints[-1][0] - joints[-2][0], 2 * joints[-1][1] - joints[-2][1])]; best = None; run = 0; at = []
    for i in range(len(line) - 1):
        a, b = line[i], line[i + 1]; dx, dy = b[0] - a[0], b[1] - a[1]; l = math.hypot(dx, dy) or 1; t = ((p[0] - a[0]) * dx + (p[1] - a[1]) * dy) / l; t = max(-1e4 if i == 0 else 0, min(1e4 if i == len(line) - 2 else l, t)); c = max(0, min(l, t)); d = math.hypot(p[0] - a[0] - dx / l * c, p[1] - a[1] - dy / l * c)
        if best is None or d < best[0] - .01: best = (d, run + t)
        at.append(run); run += l
    s = best[1]
    for i in range(1, len(joints)):
        r = soft if soft > 0 else min(at[i] - at[i - 1], (at[i + 1] if i + 1 < len(at) else run) - at[i]) * .5
        if s < at[i] + r:
            w = max(0, min(1, (s - at[i] + r) / (2 * r))); return i - 1, i, w * w * (3 - 2 * w)
    return len(joints) - 1, 0, 0

def figure(n):
    d = make(n); os.makedirs(OUT, exist_ok=True); sheets = [s for s in sorted(d.sheets, key=lambda s: s.z) if s.box]
    for s in sheets:                                                              # eyes and brows move on their own: blinking, looking, frowning
        if s.name in ('eyes', 'brows') and 'head' in d.bones: d.bone(s.name, s.bones[0], (s.box[0] + s.box[2]) / 2, (s.box[1] + s.box[3]) / 2); s.bones = (s.name,)
    boxes = [(math.floor(s.box[0]) - 7, math.floor(s.box[1]) - 7, math.ceil(s.box[2]) + 7, math.ceil(s.box[3]) + 7) for s in sheets]; high = min(b[1] for b in boxes) + 7
    order = sorted(range(len(sheets)), key=lambda i: -(boxes[i][3] - boxes[i][1])); k = 1.0
    while True:                                                                   # shelves, tallest first; the picture shrinks until it fits
        best = None
        for W in (1024, 2048):                                                   # powers of two: only those are packed small with their mip levels
            x = y = row = 0; place = {}
            for i in order:
                w, h = int((boxes[i][2] - boxes[i][0]) * k) + 2, int((boxes[i][3] - boxes[i][1]) * k) + 2
                if x + w > W: x, y, row = 0, y + row, 0
                place[i] = (x, y); x += w; row = max(row, h)
            H = 2 ** math.ceil(math.log2(y + row))
            if max(w for w in (int((b[2] - b[0]) * k) + 2 for b in boxes)) <= W and H <= 2048 and (best is None or W * H < best[0]): best = (W * H, W, H, place)
        if best and (n not in skins.S or best[0] <= 2 << 20): break              # a skin keeps to half the paper, there are so many
        k *= .95
    _, W, H, place = best; art, mask = np.zeros((H, W, 4), np.uint8), np.zeros((H, W, 3), np.uint8); names = list(d.bones); V, UV, B0, B1, BW, T = [], [], [], [], [], []
    for i, s in enumerate(sheets):
        b = boxes[i]; x, y = place[i]; a = pixels(s, k, b); m = pixels(s, k, b, True); h, w = a.shape[:2]; art[y:y + h, x:x + w] = a; mask[y:y + h, x:x + w] = m[..., :3]
        many = len(s.bones) > 1; step = 26 if many else 90; nx, ny = max(1, round((b[2] - b[0]) / step)), max(1, round((b[3] - b[1]) / step)); joints = [d.bones[q][1:] for q in s.bones]; ids = [names.index(q) for q in s.bones]
        soft = 26 if s.name[:3] in ('leg', 'arm') else 90 if s.name in ('body', 'trunk') else 0; grid = {}
        def at(c, r):
            if (c, r) not in grid:
                px, py = b[0] + (b[2] - b[0]) * c / nx, b[1] + (b[3] - b[1]) * r / ny; o, q, v = weights((px, py), joints, soft); grid[c, r] = len(V) // 2; V.extend((round(px, 1), round(py, 1))); UV.extend((round((x + (px - b[0]) * k) / W, 5), round(1 - (y + (py - b[1]) * k) / H, 5))); B0.append(ids[o]); B1.append(ids[q]); BW.append(round(v, 3))
            return grid[c, r]
        for r in range(ny):
            for c in range(nx):
                if a[int(h * r / ny):int(math.ceil(h * (r + 1) / ny)) + 1, int(w * c / nx):int(math.ceil(w * (c + 1) / nx)) + 1, 3].max() < 8: continue
                q = at(c, r), at(c + 1, r), at(c, r + 1), at(c + 1, r + 1); T.extend((q[0], q[1], q[2], q[1], q[3], q[2]))
    al = art[..., 3:4].astype(np.float32); rgb = np.where(al > 0, art[..., :3] * 255.0 / np.maximum(al, 1), np.array(pen.INK, np.float32)); Image.fromarray(np.concatenate([rgb.clip(0, 255), al], -1).astype(np.uint8)).save(os.path.join(OUT, n + '.png'))
    Image.fromarray(mask).resize((W // 2 // 4 * 4, H // 2 // 4 * 4), Image.BOX).save(os.path.join(OUT, n + '_mask.png'))
    at = lambda v, f: list(v) if v else list(f); j = lambda q: d.bones[q][1:] if q in d.bones else (0, 600)
    hand = getattr(d, 'hand', None) or j('hand_n'); chest = d.bones.get('chest'); hit = getattr(d, 'hit', None) or (chest[1], chest[2] - 60) if chest else getattr(d, 'hit', (0, 700))
    own = lambda p, want: names.index(want) if want in names else 0
    skull = [s.box[1] for s in sheets if s.name in ('head', 'hood')] or [high]; body = [s.box[1] for s in sheets if s.name not in ('weapon', 'staff', 'spikes') and s.name[:4] not in ('wing', 'cape', 'tail', 'halo')]; assert all(not d.bones[q][0] or names.index(d.bones[q][0]) < i for i, q in enumerate(names)), n
    json.dump(dict(top=round(min(skull) if not n.startswith('boss_quarry') else high), tall=round(990 - min(body)), bones=names, parent=[names.index(d.bones[q][0]) if d.bones[q][0] else -1 for q in names], x=[round(d.bones[q][1], 1) for q in names], y=[round(d.bones[q][2], 1) for q in names], verts=V, uv=UV, a=B0, b=B1, w=BW, tris=T,
        tip=[round(v) for v in at(getattr(d, 'tip', None), hand)], hit=[round(v) for v in hit], hand=[round(v) for v in hand], tipBone=own(0, 'hand_n' if 'hand_n' in names and n[:4] != 'wolf' else 'head'), hitBone=own(0, 'chest' if 'chest' in names else 'neck_2' if 'neck_2' in names else 'body'), handBone=own(0, 'hand_n' if 'hand_n' in names and n[:4] != 'wolf' else 'head')), open(os.path.join(OUT, n + '.json'), 'w'), separators=(',', ':'))
    return f'{n}: top {round(min(skull))} {W}x{H} k={k:.2f} {len(V) // 2} points, {len(T) // 3} triangles, {len(names)} bones'

FOCUS = {'slime': (20, 740, 640), 'beetle': (30, 700, 800), 'wolf': (236, 470, 480), 'golem': (0, 380, 640), 'boss_quarry': (0, 320, 760), 'boss_gale': (110, 240, 620), 'boss_tide': (10, 270, 640), 'smith': (0, 460, 540), 'shaman': (36, 420, 560), 'imp': (30, 400, 560), 'boss_frost': (6, 270, 560), 'boss_void': (0, 250, 620), 'boss_umbra': (0, 270, 640), 'boss_ember': (0, 300, 580), 'boss_sun': (0, 280, 600), 'boss_chimera': (10, 290, 660), 'boss_storm': (0, 290, 580), 'seer': (6, 240, 520), 'priest': (0, 270, 500), 'wraith': (0, 280, 560)}
def card(n):
    d = make(n); base = n[:-3] if n in skins.S else n; x, y, h = n in skins.S and skins.S[n][4] or FOCUS.get(base, (6, 280, 480)); w = h * 300 / 392; k = 392 / h * 2
    for e, c in (ELEMENTS.items() if n in WILD else ((None, 0xFFFFFF),)):
        im = pen.tinted(d.sheets, w, h, k, x - w / 2, y - h / 2, c, pen.mix(c, 0xFBF2DE, .2)).toarray(colorType=skia.kRGBA_8888_ColorType).astype(np.float32); a = im[..., 3:4]; im[..., :3] = np.where(a > 0, im[..., :3] * 255 / np.maximum(a, 1), np.array(pen.INK, np.float32)); im = Image.fromarray(im.clip(0, 255).astype(np.uint8)).resize((300, 392), Image.LANCZOS)
        for f in [CARD.get(base, base) + n[-3:]] if n in skins.S else [n + ('_' + e if e else '')] + ([CARD[n]] if n in CARD else []): im.save(os.path.join(CARDS, f + '.png')) if f != 'hero' else None
def both(n): r = figure(n); card(n); return r
if __name__ == '__main__':
    with Pool(4) as p:
        for r in p.imap(both, [q for a in sys.argv[1:] or NAMES + ['skins'] for q in (skins.S if a == 'skins' else (a,))]): print(r, flush=True)
