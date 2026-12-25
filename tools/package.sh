#!/usr/bin/env bash
# Usage: tools/package.sh 1.0    Packs the built game (tools/unity.sh Build) into Dist/X-HeroS-v1.0-Windows.zip for the release page.
cd "$(dirname "$0")/.." && [ -f Build/X-HeroS.exe ] && [ -n "$1" ] || { echo "usage: tools/package.sh <version>, after tools/unity.sh Build"; exit 2; }
mkdir -p Dist && python - "Dist/X-HeroS-v$1-Windows.zip" <<'PY'
import os, re, sys, zipfile
fonts = 'Assets/Resources/Fonts'
def clean(data):  # the compiler leaves the full path of the project, with the name of the Windows user, in every dll: keep only the file name
    return re.sub(rb'[A-Z]:\\[^\x00]{1,240}\\([^\\\x00]+\.pdb)', lambda m: m[1] + bytes(len(m[0]) - len(m[1])), data)
with zipfile.ZipFile(sys.argv[1], 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as z:
    for d, _, files in os.walk('Build'):
        if 'DoNotShip' in d or 'DontShip' in d: continue
        for f in files:
            p = os.path.join(d, f); to = os.path.join('X-HeroS', os.path.relpath(p, 'Build'))
            if f.startswith('XHeroS.') and f.endswith('.dll'): z.writestr(to, clean(open(p, 'rb').read()), zipfile.ZIP_DEFLATED, 9)
            else: z.write(p, to)
    for f in os.listdir(fonts):
        if f.endswith('OFL.txt'): z.write(os.path.join(fonts, f), 'X-HeroS/Font licences/' + f)
    print(sys.argv[1], len(z.namelist()), 'files')
print(os.path.getsize(sys.argv[1]) // 1048576, 'MB')
PY
