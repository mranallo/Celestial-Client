#!/usr/bin/env bash
# Build locally by default. Only --publish uploads the two signed release assets.
set -euo pipefail
cd "$(dirname "$0")/.."
repo=${1:-}
repo=${repo#https://github.com/}
repo=${repo%/}
mode=${2:---build}
if [[ ! $repo =~ ^[A-Za-z0-9][A-Za-z0-9-]*/[A-Za-z0-9_][A-Za-z0-9_.-]*$ || ! $mode =~ ^--(build|publish)$ || $# -gt 2 ]]; then
    echo "Usage: windows/github-release.sh OWNER/REPO [--publish]" >&2
    exit 2
fi
if [[ ! -s "$HOME/.config/celestial-release/windows.pem" ]]; then
    echo "Restore the existing signing key before releasing an update." >&2
    exit 1
fi
export CELESTIAL_UPDATES="https://github.com/$repo/releases/latest/download"
version=$(cat windows/version)
if [[ $mode == --publish ]]; then
    gh=gh
    if [[ -x build/github/gh ]]; then gh="$PWD/build/github/gh"; fi
    "$gh" auth status --hostname github.com >/dev/null
    [[ $("$gh" repo view "$repo" --json visibility --jq .visibility) == PUBLIC ]] || {
        echo "The Windows updater needs a public release repository." >&2
        exit 1
    }
    latest=$("$gh" release list -R "$repo" --limit 100 --json tagName,isLatest --jq '.[]|select(.isLatest)|.tagName')
    if [[ -n $latest ]]; then
        python3 - "$latest" "$version" <<'PY'
import sys
old,new=[tuple(map(int,x.removeprefix('v').split('.'))) for x in sys.argv[1:]]
if new<=old: sys.exit('Increase windows/version before publishing another update.')
PY
    fi
fi
windows/test.sh
grep -Fq "Feed=\"$CELESTIAL_UPDATES\"" build/win/Release.cs
if [[ $mode == --build ]]; then
    echo "Local release ready in build/win for $repo. Nothing published."
    exit 0
fi
"$gh" release create "v$version" -R "$repo" --latest --title "Celestial Client $version for Windows" \
    --notes "Download Celestial.exe to play. Requires Minecraft for Windows. Celestial.release is used by the automatic updater." \
    build/win/Celestial.exe build/win/Celestial.release
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
for asset in Celestial.release Celestial.exe; do
    curl --proto '=https' -fsSL --retry 3 --retry-all-errors "$CELESTIAL_UPDATES/$asset" -o "$tmp/$asset"
    cmp "build/win/$asset" "$tmp/$asset"
done
echo "Verified download: $CELESTIAL_UPDATES/Celestial.exe"
