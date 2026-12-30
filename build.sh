#!/bin/sh
# Usage : ./build.sh [dossier contenant les DLL du jeu]
# Sans dossier, les DLL sont telechargees une fois dans build/dll.
set -e
cd "$(dirname "$0")"
D="${1:-build/dll}"; mkdir -p build
[ -n "$1" ] || python3 tools/fetch_dlls.py "$D"
mcs -noconfig -nostdlib -langversion:3 -optimize+ -target:library -out:build/EmotionsTS3.dll \
  -r:"$D/mscorlib.dll" -r:"$D/System.dll" -r:"$D/ScriptCore.dll" -r:"$D/SimIFace.dll" \
  -r:"$D/UI.dll" -r:"$D/Sims3GameplaySystems.dll" -r:"$D/Sims3GameplayObjects.dll" src/*.cs
python3 tools/make_package.py
