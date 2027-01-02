#!/bin/bash
# Banc d'essai : execute le mod avec les vraies classes du jeu, sans le jeu. Tout se passe dans build/banc.
# Usage : tests/banc/lancer.sh <cas> [dossier des DLL du jeu, sinon telechargees dans build/dll]
#   rivaux      Rivaux.cs : rivalites et treves
#   regles      Bench.cs, Extensions.cs, Deuil.cs et Petits.cs
#   sauvegardes une partie de chaque release publiee se recharge avec le code actuel (il faut les tags git)
#   extremes    cas absurdes. TAILLE=1 par defaut ; BASE=origin/main compare temps et memoire avec cette version
# Demande mono-mcs, mono-runtime et libmono-cecil-private-cil.
set -euo pipefail
cd "$(dirname "$0")/../.."
ROOT=$PWD; CASE="${1:-}"; DLL="${2:-build/dll}"
[ -n "${2:-}" ] || python3 tools/fetch_dlls.py "$DLL"
DLL=$(realpath "$DLL"); WORK="$ROOT/build/banc/$CASE"
NAMES="ScriptCore SimIFace UI Sims3GameplaySystems Sims3GameplayObjects"
REFS="-r:System.Xml.dll"; for n in $NAMES; do REFS="$REFS -r:$n.dll"; done

prepare() { # copie des DLL avec leurs membres rendus publics
  rm -rf "$WORK"; mkdir -p "$WORK/run"; ln -s "$DLL" "$WORK/run/lib"; ln -s "$ROOT" "$WORK/EmotionsTS3"
  cp "$(find /usr/lib/mono/gac/Mono.Cecil -name Mono.Cecil.dll | sort -V | tail -1)" "$WORK/run/"
  cd "$WORK/run"; mcs -out:Pub.exe -r:Mono.Cecil.dll "$ROOT/tests/banc/Pub.cs"
  # shellcheck disable=SC2086
  mono Pub.exe "$@" $NAMES > /dev/null
}
build() { # build <sortie> <classe principale> <dossier src> <fichiers du banc...>
  local out=$1 main=$2 src=$3; shift 3
  # shellcheck disable=SC2086
  mcs -nowarn:0168,0219,0414,0649,0169,0162,0618 $REFS -out:"$out" -main:"$main" "$src"/*.cs "${@/#/$ROOT/tests/banc/}"
}
sources() { mkdir -p "$2"; git -C "$ROOT" archive "$1" src | tar -x -C "$2"; } # sources <version> <dossier>

case "$CASE" in
  regles)
    prepare
    python3 "$ROOT/tools/make_addon.py" --xml "$ROOT/docs/exemple/Exemple_Souvenir.xml" Exemple_Souvenir.xml
    python3 "$ROOT/tools/make_addon.py" --xml "$ROOT/docs/exemple/Exemple_Animation.xml" Exemple_Animation.xml
    python3 "$ROOT/tools/make_addon.py" --xml "$ROOT/docs/exemple/Exemple_Reglages.xml" Exemple_Reglages.xml
    python3 "$ROOT/tools/make_addon.py" --xml "$ROOT/docs/exemple/Exemple_Attirances.xml" Exemple_Attirances.xml
    build Bench.exe B "$ROOT/src" Bench.cs Extensions.cs; build Extensions.exe ExtensionBench "$ROOT/src" Bench.cs Extensions.cs; build Deuil.exe GriefBench "$ROOT/src" Monde.cs Sauvegarde.cs Deuil.cs; build Petits.exe LittleBench "$ROOT/src" Monde.cs Sauvegarde.cs Petits.cs
    status=0; mono --debug Bench.exe || status=1; mono --debug Extensions.exe || status=1; mono --debug Deuil.exe || status=1; mono --debug Petits.exe || status=1; exit $status ;;
  rivaux)
    prepare -simple
    build Rivaux.exe Rivaux "$ROOT/src" Monde.cs Sauvegarde.cs Rivaux.cs; mono --debug Rivaux.exe ;;
  sauvegardes)
    prepare -simple
    tags=$(git -C "$ROOT" tag -l 'v*' | sort -V); [ -n "$tags" ] || { echo "ECHEC aucun tag git : recuperer l'historique complet"; exit 1; }
    for tag in $tags; do
      sources "$tag" "old/$tag"; build "$tag.exe" SaveWriter "old/$tag/src" Sauvegarde.cs; mono "$tag.exe" "$tag.save"
    done
    build Anciennes.exe OldSaves "$ROOT/src" Monde.cs Sauvegarde.cs Anciennes.cs
    mono --debug Anciennes.exe v*.save ;;
  extremes)
    prepare -simple
    bench="Monde.cs Sauvegarde.cs Extremes.cs"
    # shellcheck disable=SC2086
    build new.exe CasExtremes "$ROOT/src" $bench
    if [ -n "${BASE:-}" ]; then
      sources "$BASE" base
      # shellcheck disable=SC2086
      if ! build base.exe CasExtremes base/src $bench; then echo "::warning::$BASE ne se compile pas avec ce banc : pas de comparaison."; rm -f base.exe; fi
    fi
    python3 "$ROOT/tests/banc/comparer.py" "${TAILLE:-1}" new.exe $([ -f base.exe ] && echo base.exe) ;;
  *) sed -n '2,9p' "$ROOT/tests/banc/lancer.sh"; exit 2 ;;
esac
