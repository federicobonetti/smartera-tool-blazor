#!/bin/bash
# M1-2: checks that every Unity save loads, migrates and saves identically in the trimmed web build and in .NET.
# Usage: tools/save-check.sh [output folder]. The saves are only read; copies go to the output folder.
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"
assets="$root/../Hexagons/Assets/StreamingAssets"
out="${1:-$(mktemp -d)}"
chrome="${CHROME:-/Applications/Google Chrome.app/Contents/MacOS/Google Chrome}"
port="${PORT:-5198}"
mkdir -p "$out"

echo "1/3 Expected results from .NET"
SAVE_CHECK_OUT="$out/expected.json" dotnet test "$root/tests/Smartera.Core.Tests" --filter SaveProbeTests > "$out/test.log" 2>&1 || { tail -30 "$out/test.log"; exit 1; }

echo "2/3 Trimmed Release publish"
dotnet publish "$root/src/Smartera.Web" -c Release -p:SaveCheck=true --artifacts-path "$out/artifacts" -o "$out/site" > "$out/publish.log" 2>&1 || { tail -30 "$out/publish.log"; exit 1; }
www="$out/site/wwwroot"
mkdir -p "$www/save-check/saves"
cp "$out/expected.json" "$assets/Translations/en_missions.tsv" "$assets/Translations/en_badges.tsv" "$www/save-check/"
cp "$assets"/*save*.json "$www/save-check/saves/"

echo "3/3 Headless Chrome"
python3 - "$www" "$port" > "$out/server.log" 2>&1 <<'PY' &
import http.server, os, sys
class Handler(http.server.SimpleHTTPRequestHandler):
    def translate_path(self, path):
        found = super().translate_path(path)
        # Page routes have no file: serve the app, as the real host does.
        return found if os.path.isfile(found) or "." in os.path.basename(found) else os.path.join(self.directory, "index.html")
os.chdir(sys.argv[1])
# The app requests ~80 files at once; the default queue of 5 resets connections.
http.server.ThreadingHTTPServer.request_queue_size = 256
http.server.ThreadingHTTPServer(("127.0.0.1", int(sys.argv[2])), Handler).serve_forever()
PY
server=$!
trap 'kill $server 2>/dev/null || true' EXIT
sleep 1
"$chrome" --headless=new --disable-gpu --no-first-run --user-data-dir="$out/chrome" --virtual-time-budget=60000 \
    --dump-dom "http://127.0.0.1:$port/save-check" > "$out/dom.html" 2> "$out/chrome.log"

python3 - "$out/dom.html" <<'PY'
import html, re, sys
dom = open(sys.argv[1], encoding="utf-8").read()
text = lambda s: html.unescape(re.sub(r"<[^>]+>", " ", s)).strip()
for row in re.findall(r'<tr class="result".*?</tr>', dom, re.S): print(text(row))
summary = re.search(r'<p id="summary".*?</p>', dom, re.S)
summary = text(summary.group(0)) if summary else "The page did not load"
print(summary)
m = re.match(r"Done: (\d+)/(\d+) passed", summary)
sys.exit(0 if m and m[1] == m[2] != "0" else 1)
PY
