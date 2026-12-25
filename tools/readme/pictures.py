"""The pictures of the README and of the release page, put together from the game's own art and from tour pictures.

    bash tools/tour.sh poster ; XH_W=960 XH_H=540 bash tools/tour.sh film        (and the tours named in SHOTS)
    python tools/readme/pictures.py

Takes the newest picture of every name in Logs/tour and writes docs/*.png and docs/gameplay.gif. Needs only pillow."""
import glob, os
from PIL import Image, ImageChops, ImageDraw, ImageFont

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
ART, FONTS, DOCS = (os.path.join(ROOT, *p) for p in (('Assets', 'Resources', 'Art', 'Ui'), ('Assets', 'Resources', 'Fonts'), ('docs',)))
VELVET, DEEP, GOLD, BONE, STEEL, INK = (46, 35, 72), (26, 18, 40), (243, 190, 92), (249, 239, 217), (191, 179, 210), (20, 12, 30)
SHOTS = dict(battle='group_hit', boss='boss_t5', champions='rich_champs', summon='rich_portal', map='rich_map', skins='wear_nocthul_1')  # docs name = tour picture
BORDERS = {l.split()[0]: tuple(map(int, l.split()[1:])) for l in open(os.path.join(ART, 'borders.txt'))}

def font(size, title=False): return ImageFont.truetype(os.path.join(FONTS, 'Amarante-Regular.ttf' if title else 'AlegreyaSans-Bold.ttf'), size)
def art(name): return Image.open(os.path.join(ART, name + '.png')).convert('RGBA')
def newest(name):
    found = glob.glob(os.path.join(ROOT, 'Logs', 'tour', '*', name + '.png'))
    found = [f for f in found if Image.open(f).size in ((1920, 1080), (960, 540))]  # somebody may have resized the window
    if not found: raise SystemExit(f'no 16:9 tour picture {name}.png')
    return max(found, key=os.path.getmtime)

def board(name, w, h, tint=None, k=1.0):
    """A part of the interface stretched like in the game: corners keep their size."""
    im = art(name); l, t, r, b = BORDERS[name]; W, H = im.size; out = Image.new('RGBA', (w, h)); L, T, R, B = (round(v * k) for v in (l, t, r, b))
    for (x0, x1), (X0, X1) in zip(((0, l), (l, W - r), (W - r, W)), ((0, L), (L, w - R), (w - R, w))):
        for (y0, y1), (Y0, Y1) in zip(((0, t), (t, H - b), (H - b, H)), ((0, T), (T, h - B), (h - B, h))):
            out.paste(im.crop((x0, y0, x1, y1)).resize((X1 - X0, Y1 - Y0), Image.LANCZOS), (X0, Y0))
    if tint: a = out.getchannel('A'); out = ImageChops.multiply(out.convert('RGB'), Image.new('RGB', out.size, tint)).convert('RGBA'); out.putalpha(a)
    return out

def words(im, xy, text, size, fill=BONE, title=False, anchor='mm', stroke=0):
    ImageDraw.Draw(im).text(xy, text, font=font(size, title), fill=fill, anchor=anchor, stroke_width=stroke, stroke_fill=INK)

def poster():
    im = Image.open(newest('poster')).convert('RGB'); w, h = im.size; k = 1280 / w; im = im.resize((1280, round(h * k)), Image.LANCZOS); y = (im.height - 640) // 2; im = im.crop((0, y, 1280, y + 640)).convert('RGBA')
    shade = Image.linear_gradient('L').rotate(-90).resize((720, 640)).point(lambda v: round(v * .8)); im.paste(Image.new('RGBA', shade.size, DEEP + (255,)), (0, 0), shade)  # dark on the left, for the words
    logo = art('logo'); logo = logo.resize((560, round(logo.height * 560 / logo.width)), Image.LANCZOS); im.alpha_composite(logo, (48, 150))
    words(im, (328, 344), 'Gather champions. Build your team.', 34, BONE, stroke=3); words(im, (328, 388), 'Finish the campaign.', 34, BONE, stroke=3)
    words(im, (328, 446), 'free turn-based fantasy RPG for Windows', 26, GOLD, stroke=3); im.convert('RGB').save(os.path.join(DOCS, 'social.png'), optimize=True)

def download():
    im = board('button', 760, 132, GOLD, 1.3); words(im, (380, 50), 'Download for Windows', 50, INK, True); words(im, (380, 95), 'free  ·  Windows 10/11, 64-bit  ·  unzip and play', 25, (74, 44, 20)); im.save(os.path.join(DOCS, 'download.png'), optimize=True)

def warning():
    im = Image.new('RGBA', (1500, 640), DEEP + (255,)); d = ImageDraw.Draw(im); blue = (16, 40, 105)
    for n, (x, head) in enumerate(((40, 'Click "More info"'), (780, 'Click "Run anyway"')), 1):
        words(im, (x, 52), f'Step {n}', 46, GOLD, True, 'lm'); words(im, (x + 150, 54), head, 34, BONE, anchor='lm'); im.alpha_composite(board('panel', 680, 500), (x, 100)); d.rectangle((x + 22, 122, x + 657, 577), blue)
        words(im, (x + 56, 172), 'Windows protected your PC', 42, 'white', anchor='lm')
        for i, line in enumerate(('Microsoft Defender SmartScreen prevented an', 'unrecognized app from starting. Running this app', 'might put your PC at risk.')): words(im, (x + 56, 232 + i * 34), line, 27, (200, 214, 245), anchor='lm')
        def mark(box, text): d.rounded_rectangle(box, 8, outline=GOLD, width=5); words(im, ((box[0] + box[2]) // 2, (box[1] + box[3]) // 2), text, 28, 'white')
        def off(box): d.rectangle(box, outline=(140, 165, 225), width=2); words(im, ((box[0] + box[2]) // 2, (box[1] + box[3]) // 2), "Don't run", 28, (220, 228, 250))
        if n == 1: mark((x + 46, 336, x + 206, 388), 'More info')
        else: words(im, (x + 56, 356), 'App:  X-HeroS.exe', 28, 'white', anchor='lm'); words(im, (x + 56, 392), 'Publisher:  Unknown publisher', 28, 'white', anchor='lm'); mark((x + 226, 494, x + 426, 550), 'Run anyway')
        off((x + 446, 494, x + 626, 550))
    im.convert('RGB').save(os.path.join(DOCS, 'windows-warning.png'), optimize=True)

def film():
    names = sorted(glob.glob(os.path.join(os.path.dirname(newest('film_000')), 'film_*.png')))[:80]; fr = [Image.open(n).convert('RGB').resize((640, 360), Image.LANCZOS) for n in names]
    for i in range(1, len(fr)):  # a pixel that hardly changed keeps its old colour: the file gets a third of the size
        same = max_of(ImageChops.difference(fr[i], fr[i - 1])).point(lambda v: 255 if v < 14 else 0); fr[i].paste(fr[i - 1], (0, 0), same)
    strip = Image.new('RGB', (640, 360 * 6)); [strip.paste(fr[i * (len(fr) - 1) // 5], (0, 360 * i)) for i in range(6)]; pal = strip.quantize(224, Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)  # one palette, no dither: flat art stays flat and small
    out = [f.quantize(palette=pal, dither=Image.Dither.NONE) for f in fr]; out[0].save(os.path.join(DOCS, 'gameplay.gif'), save_all=True, append_images=out[1:], duration=80, loop=0, disposal=1)

def max_of(im): r, g, b = im.split(); return ImageChops.lighter(ImageChops.lighter(r, g), b)

def shots():
    for name, shot in SHOTS.items(): Image.open(newest(shot)).convert('RGB').resize((1280, 720), Image.LANCZOS).quantize(256, Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).save(os.path.join(DOCS, name + '.png'), optimize=True)

if __name__ == '__main__':
    for step in (download, warning, poster, film, shots): step()
    for f in sorted(os.listdir(DOCS)): print(f, os.path.getsize(os.path.join(DOCS, f)) // 1024, 'KB')
