# Screen contract

Shared code lives in `Assets/Scripts/App/`.

## Pages (`Router.Register<T>("name")`, `Router.Go("name", arg)`)
| Name | Folder | arg |
|---|---|---|
| `menu` | `Meta/` | - |
| `map` | `Meta/` | - |
| `modes`, `team`, `champs`, `portal`, `bag`, `shop`, `quests`, `index` | `Meta/` | - |
| `result` | `Meta/` | `BattleResult` |
| `battle` | `Battle/` | - (`Game.Session.Battle`, `Game.Session.BattleStage`) |

## Flow
1. Map: `Game.Session.StartStage(id)`; if `Ok`, `Router.Go("battle")`, otherwise `UI.Toast(Reason)`.
2. After the battle: `Game.FinishBattle()` (saves and opens the `result` page). Leaving: `Game.LeaveBattle()`.
3. `Game.Save()` after every menu action that changes the state.

## Shared rules
- Skill rules, numbers and texts are read from `Core`; the interface never does its own maths.
- Colours come from `Palette` only. Numbers and bars change smoothly. Every click makes a sound (`UI.Button` does that).
- The battle stands still while `Router.ModalOpen` is true. Pause window: `Settings.Open("Leave the battle", Game.LeaveBattle)`.
- With `Settings.Shake` off the screen never shakes.
- Battle fills in `Showcase.OnShow/OnHide`: the given background and living champions appear behind see-through menu pages.
- Text is at least 20 points at 1920x1080 and never leaves its box.

## Checks
- Every screen joins the tour with `Tour.Add("name", steps)` and takes a picture with `Tour.Shot("name")`.
- `bash tools/check.sh` (seconds) -> `bash tools/unity.sh Build` (about 20-90 s, one Unity at a time) -> `bash tools/tour.sh <filter>`.
- Pictures land in `Logs/tour/<filter>_<time>/` (the script prints the path).
