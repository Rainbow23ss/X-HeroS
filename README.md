<p align="center">
  <img src="docs/social.png" alt="X-HeroS: gather champions, build your team, finish the campaign. A free turn-based fantasy RPG for Windows">
</p>

<p align="center">
  Collect 35 champions, combine their elements and fight your way through a gothic world of stained glass.
</p>

<p align="center"><a href="https://github.com/Rainbow23ss/X-HeroS/releases/latest"><img src="docs/download.png" alt="Download X-HeroS for Windows 10/11, 64-bit" width="380"></a></p>

<p align="center"><a href="#play">Play</a> · <a href="#features">Features</a> · <a href="#screenshots">Screenshots</a> · <a href="#how-to-play">How to play</a> · <a href="#seeing-windows-protected-your-pc">Windows warning?</a> · <a href="#build">Build it yourself</a></p>

<p align="center">
  <img src="docs/gameplay.gif" alt="A battle: an archer, a swordsman, a tide seer and a witch fight a stone golem, a knight and a spider" width="720">
</p>

## Play

1. Go to the [**Releases**](../../releases/latest) page and download **`X-HeroS-v1.1-Windows.zip`**.
2. Right-click the file, choose **Extract All** and open the new folder.
3. Double-click **`X-HeroS.exe`**.

Keep all the files of the folder together: the game needs them. Requires 64-bit Windows 10 or 11.

## Features

**Fight**

- Turn-based battles for teams of four, with 3 skills for every champion, passives and leader auras
- 8 elements that beat each other, and reactions when they meet: Wet + Lightning = Conduct
- Bosses that change when they are hurt
- Play every move yourself, or press **Auto**; speed up to x3

**Collect**

- 35 champions in 5 rarities, from a friendly slime to three-headed terrors
- 2 extra skins for every champion, opened by playing. Skins only change the look
- 14 gear sets for 6 slots, training, ranks, ascension and skill books

**Explore**

- A campaign of 10 regions with 50 stages and 3 difficulties
- The arena, 5 lairs with 10 levels each and the Endless Tower
- Quests, bounties, achievements and a camp chest that fills up while you are away

**Relaxed**

- No energy, no ads, no real money, no account and no internet needed
- Buttons that pick the best team and the best gear for you
- English and Turkish

## Screenshots

| Battle | Boss |
| :---: | :---: |
| ![Ice crystals hit three enemies in the Bell Tower](docs/battle.png) | ![Rowan prepares Volcano Strike against Craghide, the Walking Mountain](docs/boss.png) |
| **Champions** | **Skins** |
| ![The champion page with stats, training and power](docs/champions.png) | ![The skins of Nocthul, wearing Red Nightmare](docs/skins.png) |
| **Campaign** | **Summoning** |
| ![The campaign map of Rimefrost Pass](docs/map.png) | ![The Ancient Stone with its chances on screen](docs/summon.png) |

## How to play

- **Use a skill:** click it or press **1**, **2**, **3**, then click an enemy. **Tab** changes the target.
- **Auto battle:** the **Auto** button or **T**. **Speed:** **Space**. **Settings:** **Esc**.
- Put champions of the same element in a team for a bond, or mix elements for reactions.
- Win stages for gold, gear and summoning stones, then summon, train and dress your champions.
- Stuck on a stage? Every defeat gives Resolve, which makes your team stronger on that stage.

The game starts in English. For Turkish, open **Settings** on the main menu and click the button next to **Language / Dil**. Progress is saved automatically on your PC.

## Seeing "Windows protected your PC"?

The first time you open X-HeroS, Windows may show a blue warning. Here is how to get past it:

![Step 1: click "More info". Step 2: check that the app is X-HeroS.exe, then click "Run anyway".](docs/windows-warning.png)

**Why does this happen?** Windows can show this for new downloads that have no paid code-signing certificate, so it does not
recognise the publisher. Only continue if you downloaded the file from this repository. The full source code is here if you
would like to check it, or you can [build it yourself](#build) instead.

**Türkçe Windows'ta:** önce **Ek bilgi**, sonra **Yine de çalıştır** düğmesine bas.

## Build

Needs Unity 6000.7.1f1. Open the project folder in Unity Hub and use **File > Build Profiles**, or in Git Bash:

    bash tools/unity.sh Build

The game appears at `Build/X-HeroS.exe`. The rules tests run without Unity and need the .NET 9 SDK:

    bash tests/run.sh

How everything works is written down in [docs/DESIGN.md](docs/DESIGN.md).

## Credits

- Pictures, animations, music and sound effects are made with code in this repository (`tools/`)
- Fonts: Amarante, Alegreya Sans and Metamorphous (SIL Open Font License 1.1), see [docs/ASSETS.md](docs/ASSETS.md)

Found a bug or have an idea? [Open an issue](https://github.com/Rainbow23ss/X-HeroS/issues).
