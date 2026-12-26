# X-HeroS: design and working rules

What was asked for: a Unity game that runs as an `.exe`; the core loop of Raid: Shadow Legends; a 2D cartoon-anime look from
start to finish: stylised 2D fantasy art, stained glass, Art Nouveau, thick lines and flat shadows, bone animation like
Spine/Live2D, a gothic Tim Burton mood. Automatic battles and buttons that pick the best. Tests always run without sound.
Code is written with Claude Code only; Antigravity only looks at pictures and listens to sounds (its limit is watched with `agy usage`).
Everything else below is the developer's decision and may be changed.

## Decisions
- Layered 2D scene, fixed camera, Built-in render pipeline (Linear colour), 1920x1080 reference, Windows x64, Mono.
- Every picture is drawn by code with Python + skia (`tools/ink/`), sounds are made with Python. Fonts have open licences (`docs/ASSETS.md`).
- One scene (`Main`), everything is built from code. uGUI, no TextMeshPro; fonts ship with the game (`Resources/Fonts`) and cover all Turkish letters.

## Art book
- Direction: the stained glass window of a gothic fairy tale. Thick ink lines of changing width, flat colour, one shadow, a thin light; shadows lean towards violet (`pen.py`: `form`, `line`, `glass`).
- Figures: large head, long thin body, big eyes; each has at least one piece of stained glass (cape, shield, skirt, body). The element colour is painted through a mask (`Paper.shader`).
- Surroundings: a sky of glass rings around the moon, crooked towers, curling branches, pointed windows, a stained glass rose on the floor. Layers: `sky, cloud, far, mid, glow, ground, front`; all are 24x12 units and drift slightly with the pointer.
- Interface: dark velvet panels, golden curls, a quarter rose window in the corners; cards and summoning stones have the shape of a church window. Parts: `panel, dialog, inset, panel_dark, beam, button, button_small, seal, slot, ribbon, crest, niche, ring, gem`.
- Type: Amarante for titles, Alegreya Sans for reading; cream on panels, outlined on pictures.
- Effects: flat shapes with hard edges. `Glow.shader` both shines and covers what is behind it; overlapping glows never burn out to white.
- Colours are written in one place: `App/Palette.cs`.
- What we avoid: soft airbrush, photo textures, 3D models, glows that hide a silhouette, big words popping up one after another.

## Language
- The game starts in English. Turkish can be chosen under Settings on the main menu. Every text is written in both languages on one line: `T("English|Türkçe")` (`Core/Lang.cs`). The `language` test catches missing translations. `XH_LANG=tr` runs the tour in Turkish.
- Characters have original names that lean towards English (Aldren, Faelan, Wren…); ids (`paladin`, `elf`) and saves did not change.

## Combat
- Up to 4 champions on the left, up to 4 enemies on the right; a stage has 1-2 waves. Everybody has a turn gauge that fills with speed; whoever fills it acts.
- Every champion has 3 skills (the first is ready every turn, the others have cooldowns); some have a passive and a leader aura. The leader is the first champion of the team.
- 8 elements: a strong element hits harder, a weak one softer. When effects and elements meet, a reaction follows (for example Wet + Lightning = Conduct); the list is in `Core/Statuses.cs`.
- Whether a harmful effect lands depends on Accuracy against Resistance. Bosses change phase as they lose health. Damage grows in battles that drag on.
- Keys: 1-2-3 skills, Tab target, click to target and confirm, Space speed (x1, x2, x3), T auto, Esc settings.

## Automatic battle and the "best" buttons
- The `Auto` button (top right in battle or T, on the campaign and team pages, in Settings) turns the same setting on and off, also in the middle of a battle. `Core/BattleAi.cs` decides.
- Teams are built only on the `Teams` tab of the Champions page: 6 saved teams and one auto team per mode (`GameState.Teams`); which mode fights with which team is in `GameState.Use`. Changing a saved team affects every mode that uses it. `Auto set all modes` builds the best team for every open mode with one click; the `Choose team` button on the stage panel, in the Arena and on the result screen changes the choice for that mode. The four teams of old saves move to the first saved teams (equal ones only once).
- `Auto best` looks at the mode (`GameSession.Prize`): three stars in the campaign, health left in the tower, the boss element and nobody falling in lairs, beating every remaining rival quickly in the arena. It never touches saved teams.
- `Auto best` weighs level and power together with synergy (`Core/Synergy.cs`: element bonds, reactions the team can trigger, roles) and tries the best 24 candidates in short mock battles. `Equip best` dresses one champion, `Dress strongest` the 12 strongest in order (the strongest chooses first).
- `Auto raise` levels the chosen champion: copies first, then weak ones of the same element; at the cap it also ranks up if gold and spares allow. It never touches champions that are in a team, locked, wearing gear or rare and single; it shows the list first.
- `Claim all` (Quests) takes main quest, bounty, achievement and star chest rewards together.
- `Suggest` in training picks cheap spares and always leaves four champions (`Core/AutoPilot.cs`, `Meta/ChampsPage.cs`).
- Multi-battle (`x10`) repeats a stage without showing the battles.

## Progress
- 35 champions (`Core/Fighters.cs`), 5 rarities, at least two Legendaries for every element. In training a copy gives double experience (and a skill level), the same element 1.5 times. Levels 1-60; rank goes up to 6 stars, ascension to 6 steps, skills to 4 levels. Training and ranking up spend spare champions.
- Summoning (`Core/Portal.cs`): seven stones. Green, Ancient, Sacred; Sun (Fire, Lightning, Earth, Light) and Moon (Ice, Wind, Water, Shadow); Twin (only copies of known champions), Star (always somebody new). The champion index shows unmet ones shut and locked. The odds on screen are the ones the player really has: when nobody of a rarity can answer, Twin asks everybody known and Star the nearest rarity (`Portal.Odds(g, s)`). Epic and Legendary have an upper limit of tries, and the last 8 champions summoned come seldom, the newest least of all (`GameState.Recent`). There is no energy and no real money.
- Gear: 6 slots, 14 sets (2 or 4 pieces); rarity and stars decide its strength, there are no upgrades. Gold spent on upgrades in old saves is paid back once.
- Campaign: 10 regions x 5 stages (the last one a boss), 3 difficulties, star chests. Arena page: the arena, 5 lairs (10 levels), the Endless Tower.
- Quests: a chain of main quests, 3 renewing bounties, achievements. A defeat gives Resolve: the team grows 5% stronger on that stage (up to 8 times).
- Camp chest (`Core/Camp.cs`): the team marches on while the game is closed; gold, experience, essence, gear and stones fill up over 12 hours. The yield depends on the furthest stage. The quick march gives 2 hours of loot once a day. The rules get the clock from outside.
- Element bond (`Bonds`): two of one element 4%, two pairs 8%, three 10%, four 15% health and attack; it also counts for arena rivals.
- Skins (`Core/Skins.cs`): every champion has a classic look and two skins, for looks only. Each skin opens in one of two ways, whichever comes first: paid with moon silk, or by mastering the champion.
  - Price (Common to Legendary): the first 50/60/70/85/100 silk or 25/30/36/44/52 mastery; the second twice the silk or three times the mastery.
  - Moon silk: 1 for every win that is watched; 3 for bosses, lairs and the arena; +1 for the first clear of a stage, +7 for the first win over a boss; 175 in all from main quests. Mastery: 1 per win, 2 for bosses, lairs and the arena; all copies share it and it is never lost.
  - Multi-battles give neither, because they are over at once. Bounties give no silk either, because multi-battles can fill them. The `skinpace` test makes sure that the first skin comes after 10-40 watched battles (15 on average now).
  - An old save without skins gets the silk of the stages it has cleared (200 at most) and, for every champion, mastery worth half its level.
- Save: `Application.persistentDataPath/save.json`, versioned; a damaged file falls back to the backup.

## Interface helpers
- The pointer (`App/Pointer.cs`) is drawn on its own canvas; Settings can switch back to the system pointer.
- Tooltip: `component.Hint(title, text)` (`App/Hint.cs`). Element icons are drawn with `ElBtn`; a click shows what they beat and what beats them.
- Pictures that move all the time go on the `UI.Alive` canvas and move with `Sway`, so the rest of the page is not rebuilt every frame.

## Folders

| Path | Contents |
|---|---|
| `Assets/Scripts/Core/` | Game rules, pure C# (no Unity needed) |
| `Assets/Scripts/App/` | Start-up, page changes, interface parts, sound, saving, settings |
| `Assets/Scripts/Meta/` | Menu, campaign, arena, team, champion, summoning, bag, shop, quest and result pages |
| `Assets/Scripts/Battle/` | Puppets, effects, battle stage, battle interface |
| `tools/ink/` | Python scripts that draw every picture (`pen`, `body` parts, `heroes`/`beasts` figures, `skins`, `scenes`, `ui`, `icons`, `vfx`) |
| `tools/art/` | Python scripts that make the sounds and the music |
| `tools/readme/` | Puts the pictures of the README together |
| `tests/` | Rules tests; `tests/saves/` holds one save per published version, and the `oldsaves` test checks that they carry over completely. The `windows` test fails when a window has no button that closes it. Company and product name must stay, because they name the save folder |

## Commands

- `bash tests/run.sh`: rules tests
- `python tools/ink/<export|scenes|ui|icons|vfx>.py [name...]`: draws the pictures again (details in `docs/ASSETS.md`); build again afterwards
- `bash tools/check.sh`: quick compile check
- `bash tools/unity.sh Build`: `Build/X-HeroS.exe` (Unity Hub must be open). With `XH_OUT=Builds/test` the build and the tours use another folder, so an open game is left alone
- `bash tools/tour.sh [filter]`: lets the exe walk through itself; pictures land in `Logs/tour/`. `moves` shows every move and effect, `gallery_` the ten regions, `playthrough` plays with the real buttons and tests the save, `meta_close` closes the gear window and the camp chest with their button, `auto_toggle` tries the Auto button, `fight_rebirth` plays an arena fight in which an enemy is raised and fails when it freezes, `meta_skins` tries on, buys and wears skins, `skins_all` shows all 70 skins on the stage, `meta_help` visits the tooltips, the element window, the pointer, the bulk buttons and the summoning show. Tours are always silent: the log says `XH_MUTED volume=0 playing=0`, and the script refuses to run a build that is not muted.
- `bash tools/package.sh <version>`: packs the built game into `Dist/` for the release page and removes the project path from it
- `python tools/readme/pictures.py`: README pictures from tour pictures (`film`, `poster`, `fight_boss`, `fight_group`, `meta_rich`, `skins_all`)

## Technical rules
- `Core` is pure C# 9, uses no `UnityEngine`, uses seeded random numbers and reports results as a list of events.
- `Meta` and `Battle` never call each other; both talk through the interfaces in `App`.
- Quick check: `bash tools/check.sh` (compiles without starting Unity, takes seconds; needs the `Library` folder of an earlier Unity run).
- Unity runs only through `bash tools/unity.sh ...`; one Unity at a time (a lock makes sure of it).
- Long jobs are split into independent parts that run side by side; measuring scripts finish in about a minute.
- git: commits and pushes only when asked for. `Library`, `Logs`, `Build` and test output stay out of the repository (`.gitignore`).

## Movement rules
- Every figure is built from one texture (`Figures/<name>.png`) and a list of bones and meshes (`<name>.json`); `Puppet.cs` bends the mesh with the bones every frame.
- `Figures.cs` holds size, gripping hand and moves. Moves are short texts: `"0.13!: arm 58 hand 116"` (second, `!` for a fast start, bone and angle). The moment of impact stays the same as in the battle rules.
- Feet stand on the ground with two-bone legs; cape, hair, skirt, tail and tentacles follow with springs; blinking and breathing happen by themselves. The bodies of the dragon, the slime and the spider are calculated separately.
- Texture sides are powers of two; otherwise Unity does not compress them and the build grows.
