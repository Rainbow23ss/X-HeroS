"""Alegreya Sans writes old-style numbers of uneven height; the game needs even ones. Points the ten digits at the font's own lining forms (allowed by the OFL; no reserved name).
python tools/ink/figures_of_fonts.py font.ttf ...   Needs: pip install fonttools"""
import sys
from fontTools.ttLib import TTFont
for p in sys.argv[1:]:
    t = TTFont(p); names = 'zero one two three four five six seven eight nine'.split()
    for c in t['cmap'].tables:
        for i, n in enumerate(names):
            if 48 + i in c.cmap: c.cmap[48 + i] = n + '.lf'
    t.save(p); print(p)
