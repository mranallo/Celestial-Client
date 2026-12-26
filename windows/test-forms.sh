#!/usr/bin/env bash
# Run after windows/test.sh with a WinForms-capable Mono and a disposable display.
set -euo pipefail
cd "$(dirname "$0")/.."
o=build/win
r="$o/build/.NETFramework/v4.8"
art=()
for item in assets/visuals/*.{json,png} assets/visuals/blocks/*.png; do art+=("-resource:$item,${item#assets/}"); done
for f in assets/covers/*.jpg; do art+=("-resource:$f,${f##*/}"); done
dotnet --roll-forward Major "$o/tasks/netcore/bincore/csc.dll" -nologo -nostdlib -target:exe -main:Smoke \
  -out:build/Smoke.exe -r:"$r"/{mscorlib,System,System.Core,System.Drawing,System.Windows.Forms,System.Web.Extensions,System.IO.Compression}.dll \
  -r:"$o/lib/net35/NAudio.dll" -r:"$o/lib/net35/NVorbis.dll" windows/*.cs "$o/Release.cs" tests/windows-smoke.cs \
  -resource:"$o/banner.png",banner -resource:"$o/watermark.png",watermark -resource:"$o/1.png",cape1 -resource:"$o/2.png",cape2 -resource:"$o/4.png",cape4 -resource:"$o/6.png",cape6 \
  -resource:assets/chat-grid.ttf,chat-grid.ttf -resource:assets/tracks.tsv,tracks.tsv "${art[@]}" -resource:assets/happy-cat.gif,happy-cat.gif -resource:assets/pop-cat.gif,pop-cat.gif \
  -resource:assets/Celestial-Eclipse.mcpack,Eclipse.mcpack -resource:assets/Celestial-Solar.mcpack,Solar.mcpack -resource:assets/Celestial-Button.mcpack,Button.mcpack
export MONO_PATH="$PWD/$o/lib/net35${MONO_PATH:+:$MONO_PATH}"
"${CELESTIAL_MONO:-mono}" build/Smoke.exe
