#!/usr/bin/env bash
# Usage: tools/unity.sh Import|Build     XH_OUT=Builds/test builds (and tours) in another folder while the game in Build is open.
# Runs one batch-mode Unity at a time (lock directory) and prints the useful log lines.
cd "$(dirname "$0")/.." || exit 2
METHOD="${1:-Import}"; LOCK=Temp_unity.lock; LOG="Logs/xh_$METHOD.log"; mkdir -p Logs
for i in $(seq 1 90); do mkdir "$LOCK" 2>/dev/null && break; [ "$i" = 90 ] && { echo "unity busy: $LOCK is held"; exit 3; }; sleep 1; done
trap 'rmdir "$LOCK"' EXIT
pipe(){ powershell.exe -NoProfile -Command '[IO.Directory]::GetFiles("\\.\pipe\") -like "*LicenseClient*"' | grep -q License; }
pipe || { powershell.exe -NoProfile -Command 'Start-Process "shell:AppsFolder\UnityTechnologies.UnityHub_2vrhnee42bhxm!UnityHub"'; for i in $(seq 1 20); do pipe && break; sleep 1; done; }
START=$SECONDS
"/c/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Unity.exe" -batchmode -projectPath "$(cygpath -w "$PWD")" -buildTarget Win64 -executeMethod "Tools.$METHOD" -logFile "$(cygpath -w "$PWD/$LOG")" >/dev/null 2>&1
CODE=$?
grep -E "error CS|XH_|No valid Unity|Exception:|Scripts have compiler errors" "$LOG" | sort -u | head -40
echo "unity $METHOD exit=$CODE $((SECONDS-START))s"; exit $CODE
