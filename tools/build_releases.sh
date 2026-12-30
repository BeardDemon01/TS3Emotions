#!/bin/bash
# Usage : tools/build_releases.sh <dossier des DLL du jeu> <dossier de sortie>
# Prepare ce qui manque sur GitHub, un dossier par tag :
#  - une release en ligne sans EmotionsTS3.package : package compile depuis son tag ;
#  - une release en ligne dont le texte n'est pas celui de notes/<version>.md : notes.md ;
#  - la version de src/Log.cs si elle n'a pas encore de tag : package de build/, notes.md et le fichier "new".
set -euo pipefail
cd "$(dirname "$0")/.."
DLL="$(realpath "$1")"; mkdir -p "$2"; OUT="$(realpath "$2")"
REPO="${GITHUB_REPOSITORY:-BeardDemon01/TS3Emotions}"

missing=$(gh api "repos/$REPO/releases?per_page=100" \
  --jq '.[] | select(.draft | not) | select(all(.assets[]; .name != "EmotionsTS3.package")) | .tag_name')
for tag in $missing; do
  tree=$(mktemp -d)
  if git worktree add -q --detach "$tree" "refs/tags/$tag" && (cd "$tree" && ./build.sh "$DLL"); then
    mkdir -p "$OUT/$tag"; cp "$tree/build/EmotionsTS3.package" "$OUT/$tag/"
    echo "$tag : package pret"
  else
    echo "::warning::$tag ne se compile pas, sa release reste sans package."
  fi
  git worktree remove --force "$tree" || true
done

for tag in $(gh api "repos/$REPO/releases?per_page=100" --jq '.[] | select(.draft | not) | .tag_name'); do
  notes="notes/${tag#v}.md"
  [ -f "$notes" ] || continue
  if [ "$(gh api "repos/$REPO/releases/tags/$tag" --jq .body | tr -d '\r')" != "$(cat "$notes")" ]; then
    mkdir -p "$OUT/$tag"; cp "$notes" "$OUT/$tag/notes.md"
    echo "$tag : notes a mettre a jour"
  fi
done

version=$(sed -n 's/.*const string Version = "\([0-9.]*\)".*/\1/p' src/Log.cs)
[ -n "$version" ] || { echo "::error::Version introuvable dans src/Log.cs"; exit 1; }
if git rev-parse -q --verify "refs/tags/v$version" > /dev/null; then
  echo "v$version : deja publiee"
else
  mkdir -p "$OUT/v$version"; cp build/EmotionsTS3.package "$OUT/v$version/"; touch "$OUT/v$version/new"
  if [ -f "notes/$version.md" ]; then cp "notes/$version.md" "$OUT/v$version/notes.md"
  else
    echo "::warning::notes/$version.md manque, la release renvoie a la liste des commits."
    echo "Prototype release. See the [commit history](https://github.com/$REPO/commits/v$version)." > "$OUT/v$version/notes.md"
  fi
  echo "v$version : nouvelle release prete"
fi
