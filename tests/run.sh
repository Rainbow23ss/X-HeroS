#!/usr/bin/env bash
# Rules tests without Unity. `bash tests/run.sh` runs everything; `bash tests/run.sh save quests` only the named suites; `list` shows the names.
cd "$(dirname "$0")" && dotnet build -c Release -v q --nologo -clp:ErrorsOnly 1>&2 && dotnet bin/Release/net9.0/XHeroS.Tests.dll "$@"
