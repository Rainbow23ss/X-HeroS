# Assets and their sources

Every figure, background, interface part, icon, logo and effect in the game is drawn by code in this project (`tools/ink/`). The only things taken from outside are the fonts.

| Asset | Made by | Licence | Used for |
|---|---|---|---|
| [Amarante](https://github.com/google/fonts/tree/main/ofl/amarante) | Sorkin Type | SIL OFL 1.1 | Large titles and buttons |
| [Alegreya Sans](https://github.com/google/fonts/tree/main/ofl/alegreyasans) | Huerta Tipográfica | SIL OFL 1.1 | All reading text; `tools/ink/figures_of_fonts.py` made its digits equally tall |
| [Metamorphous](https://github.com/google/fonts/tree/main/ofl/metamorphous) | Sorkin Type | SIL OFL 1.1 | Only the letter shapes of the logo (`tools/ink/fonts/`) |

The licence texts are next to the fonts. The OFL allows use in a commercial game; the fonts may not be sold on their own.

Looked at for ideas only (none of their files are in the game): [CC0 vector character set](https://opengameart.org/content/free-cc0-modular-animated-vector-characters-2d), [orc parts](https://opengameart.org/content/orc-parts-updated), [Art Nouveau frame](https://freesvg.org/artnouveau-border).

## Making them again
Needed: `pip install skia-python pillow numpy` (and `fonttools` for the digits of the font).

| Command | Makes |
|---|---|
| `python tools/ink/export.py [name...]` | Figures (`Resources/Figures`) and card portraits (`Art/Portraits`) |
| `python tools/ink/export.py skins` | Only the 70 skins (`tools/ink/skins.py`): `<model>_s1`, `<model>_s2`; give a name such as `hero_s1` for a single one |
| `python tools/ink/scenes.py [bg_1 ...]` | Layered backgrounds and the pedestal (`Resources/Scenes`) |
| `python tools/ink/ui.py` | Interface parts, logo, application icon (`Art/Ui`) |
| `python tools/ink/icons.py [name...]` | Icons (`Art/Icons`) |
| `python tools/ink/vfx.py` | Effect parts (`Art/Vfx`) |
| `python tools/art/build.py sfx music` | Sounds and music |
| `python tools/readme/pictures.py` | Pictures of the README (`docs/`), from the game's own art and screens |
