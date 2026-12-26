#!/usr/bin/env bash
# Usage: tools/tour.sh [filter]    Runs the built exe through the self-check steps whose name contains the filter.
# Every run writes to a new folder, Logs/tour/<filter>_<time>, so nothing old has to be deleted.
cd "$(dirname "$0")/.." || exit 2
# Self-checks are silent. An old build without the mute is refused, so no test ever makes a sound.
grep -qaP 'X\x00H\x00_\x00M\x00U\x00T\x00E\x00D' "${XH_OUT:-Build}/X-HeroS_Data/Managed/XHeroS.App.dll" || { echo "tour: this build is not muted, run tools/unity.sh Build first"; exit 4; }
F="${1:-all}"; D="Logs/tour/${F}_$(date +%H%M%S)"; mkdir -p "$D"
A=(); [ "$F" != all ] && A=(-xhonly "$F")
timeout "${XH_TIMEOUT:-100}" "./${XH_OUT:-Build}/X-HeroS.exe" -screen-fullscreen 0 -screen-width "${XH_W:-1920}" -screen-height "${XH_H:-1080}" \
  -xhtour "$(cygpath -w "$PWD/$D")" "${A[@]}" -logFile "$(cygpath -w "$PWD/$D/player.log")" >/dev/null 2>&1
CODE=$?; grep -aE "XH_|Exception|^Error" "$D/player.log" | sort | uniq -c | sort -rn | head -40
echo "tour $F exit=$CODE folder=$D pictures=$(ls "$D" | grep -c png)"; exit $CODE
