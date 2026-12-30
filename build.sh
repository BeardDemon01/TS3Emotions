#!/bin/sh
# Usage : ./build.sh <dossier contenant les DLL du jeu>
set -e
D="$1"; mkdir -p build
mcs -noconfig -nostdlib -langversion:3 -optimize+ -target:library -out:build/EmotionsTS3.dll \
  -r:"$D/mscorlib.dll" -r:"$D/System.dll" -r:"$D/ScriptCore.dll" -r:"$D/SimIFace.dll" \
  -r:"$D/UI.dll" -r:"$D/Sims3GameplaySystems.dll" -r:"$D/Sims3GameplayObjects.dll" src/*.cs
python3 tools/make_package.py
