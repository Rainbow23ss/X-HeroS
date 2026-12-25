#!/usr/bin/env bash
# Compiles Core, App, Meta and Battle against Unity's own DLLs without starting Unity. Takes seconds.
cd "$(dirname "$0")/.." || exit 2
E="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data"; OUT="Logs/check_$$"; mkdir -p "$OUT"; trap 'rm -rf "$OUT"' EXIT
CSC="$(ls -d "$E"/DotNetSdk/sdk/*/Roslyn/bincore/csc.dll | head -1)"; FAIL=0
build(){ # name dir refs...
  local name=$1 dir=$2; shift 2
  find "Assets/Scripts/$dir" -name '*.cs' | grep -q . || { echo "$name: no files"; return; }
  { echo "-nologo -nostdlib+ -target:library -langversion:9 -warn:0 -define:UNITY_STANDALONE_WIN -out:$OUT/$name.dll"
    echo "-r:\"$E/NetStandard/ref/2.1.0/netstandard.dll\""; for r in "$@"; do echo "-r:\"$r\""; done
    find "Assets/Scripts/$dir" -name '*.cs' | sed 's/.*/"&"/'; } > "$OUT/$name.rsp"
  if dotnet "$CSC" -noconfig "@$OUT/$name.rsp"; then echo "$name: ok"; else echo "$name: FAILED"; FAIL=1; fi; }
ENG=(); for f in "$E"/Managed/UnityEngine/UnityEngine*.dll; do ENG+=("$f"); done
UI="Library/ScriptAssemblies/UnityEngine.UI.dll"
build XHeroS.Core Core
build XHeroS.App App "$OUT/XHeroS.Core.dll" "$UI" "${ENG[@]}"
build XHeroS.Meta Meta "$OUT/XHeroS.Core.dll" "$OUT/XHeroS.App.dll" "$UI" "${ENG[@]}" &
P1=$!
build XHeroS.Battle Battle "$OUT/XHeroS.Core.dll" "$OUT/XHeroS.App.dll" "$UI" "${ENG[@]}" &
P2=$!
wait $P1; wait $P2; [ -f "$OUT/XHeroS.App.dll" ] || FAIL=1
exit $FAIL
