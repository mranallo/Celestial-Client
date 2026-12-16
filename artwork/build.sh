#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
node artwork/eclipse.mjs
rm -rf build/solar/textures
cp -R artwork/solar-base/. build/solar/
node artwork/eclipse.mjs --solar
rm -rf build/button/textures
node artwork/eclipse.mjs --button
node artwork/eclipse.mjs --visuals
python3 - <<'PY'
from pathlib import Path
from zipfile import ZipFile,ZipInfo,ZIP_DEFLATED
for name,manifest in [('Eclipse','manifest'),('Solar','solar'),('Button','button')]:
    root=Path('build')/name.lower()
    with ZipFile('assets/Celestial-'+name+'.mcpack','w') as pack:
        pack.writestr(ZipInfo('manifest.json'), Path('artwork/'+manifest+'.json').read_bytes(),ZIP_DEFLATED)
        for file in sorted(root.rglob('*.png')):
            pack.writestr(ZipInfo(str(file.relative_to(root))),file.read_bytes(),ZIP_DEFLATED)
PY
python3 artwork/check.py
