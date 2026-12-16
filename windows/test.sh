#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
windows/build.sh
out=build/win
runtime=$(dotnet --list-runtimes | awk '/^Microsoft.NETCore.App 10\./{gsub(/[][]/,"",$3);print $3"/"$2}' | tail -1)
refs=()
for lib in "$runtime"/*.dll; do refs+=("-r:$lib"); done
dotnet --roll-forward Major "$out/tasks/netcore/bincore/csc.dll" -nologo -nostdlib \
  "${refs[@]}" -nowarn:SYSLIB0014 \
  -out:"$out/test.dll" windows/{Tile,Fps,Player,Updates}.cs "$out/Release.cs" tests/windows-layout.cs
echo '{"runtimeOptions":{"framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"},"tfm":"net10.0"}}' > "$out/test.runtimeconfig.json"
dotnet "$out/test.dll"
python3 - <<'PY'
import json,zipfile,pathlib
d=pathlib.Path('build/win')
exe=(d/'Celestial.exe').read_bytes()
assert exe.startswith(b'MZ') and (d/'badges.mcpack').read_bytes() in exe
for asset in [d/'banner.png',d/'4.png',d/'6.png',pathlib.Path('assets/pop-cat.gif'),pathlib.Path('assets/happy-cat.gif'),*pathlib.Path('assets').glob('Celestial-*.mcpack')]:
    assert asset.read_bytes() in exe,asset
assert all(x.encode('utf-16-le') not in exe for x in ('Chat badges','chatNames','namesInput','Combos','Copy solo command'))
with zipfile.ZipFile(d/'badges.mcpack') as z:
    assert set(z.namelist())=={'manifest.json','ui/','ui/chat_screen.json','ui/hud_screen.json'}
    for n in z.namelist():
        if n.endswith('.json'): json.loads(z.read(n))
print('Windows package checks passed')
PY
