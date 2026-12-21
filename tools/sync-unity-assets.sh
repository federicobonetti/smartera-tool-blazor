#!/bin/bash
# Refreshes unity-assets/ from the Unity project next to this repo (../Hexagons), while Unity stays live (until M6).
# unity-assets/ keeps Unity's folder layout under Assets/ and holds only what the web app and the tests read, so the
# repo builds on its own (Netlify). Usage: tools/sync-unity-assets.sh [path to the Unity project's Assets folder]
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"
src="${1:-$root/../Hexagons/Assets}"
dst="$root/unity-assets"
[ -d "$src/StreamingAssets" ] || { echo "Unity Assets folder not found: $src" >&2; exit 1; }

copy() { # copy <folder under Assets> <file patterns...>
    local dir="$1"; shift
    mkdir -p "$dst/$dir"
    for pattern in "$@"; do
        for f in "$src/$dir"/$pattern; do [ -f "$f" ] && cp -p "$f" "$dst/$dir/"; done
    done
}

rm -rf "$dst"
copy StreamingAssets/Translations '*_ui.tsv' '*_missions.tsv' '*_badges.tsv' '*_cards.tsv' '*_SESAMQualitative.json' '*_SESAMQuantitative.json'
copy StreamingAssets 'SESAMPairwiseMap.json' 'sesamScoring.json' 'dimension-ingredient_mapping.json' '*save*.json'
copy StreamingAssets/CardImages '*.png'
for language in en it es fi bg bs sl; do copy "StreamingAssets/RQ/$language" '*.png'; done
copy Resources/Pictures '*.jpg'
copy Resources 'badge_*.png' '*_cookie.txt' # FIX-40: the privacy notice, per language (Unity: Cookies.cs)
copy UI/Images 'smartera_logo.png'
copy Plugins 'ColorManagerScriptableObject.asset'
echo "unity-assets: $(find "$dst" -type f | wc -l | tr -d ' ') files, $(du -sh "$dst" | cut -f1)"
