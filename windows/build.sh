#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
out=build/win
mkdir -p "$out"
fetch() {
  local name=$1 version=$2 hash=$3 file="$out/$1.zip"
  if [[ ! -f "$file" ]]; then
    curl -fLsS --retry 2 "https://api.nuget.org/v3-flatcontainer/$name/$version/$name.$version.nupkg" -o "$file"
  fi
  echo "$hash  $file" | sha256sum -c -
  unzip -qo "$file" -d "$out"
}
fetch microsoft.net.compilers.toolset 4.14.0 941a9cf3ea618d88d01a3dd6b1a45a06bcf07716a9f81ce4031caa3edd24a845
fetch microsoft.netframework.referenceassemblies.net48 1.0.3 8a7e348538e7eb91351696911689f49e3d4f63f8bab517432bbe159b8b1104a2
g++ -fPIC -std=c++17 -Isrc windows/badges.cpp src/chat.cpp $(pkg-config --cflags --libs Qt6Gui) -o "$out/badges"
"$out/badges" "$out/pack" "${CELESTIAL_BADGES-TechnoLion44}"
cp windows/manifest.json "$out/pack/"
(cd "$out/pack" && python3 -m zipfile -c ../badges.mcpack manifest.json ui)
magick -background none -density 384 share/celestial.svg -define icon:auto-resize=256,128,64,48,32,16 "$out/app.ico"
fetch naudio 1.10.0 e4a80eed41dad794695f9c114432de4667d20bdfa80825aa94d159708cf29217
fetch nvorbis 0.8.6 cdd616a87786ca82dd9091ae8f457cff18dff8a8073eaf74a1d793d961d4fd13
source windows/deps.sh
python3 windows/release.py config
art=(-resource:assets/chat-grid.ttf,chat-grid.ttf -resource:assets/tracks.tsv,tracks.tsv)
for item in assets/visuals/*.{json,png} assets/visuals/blocks/*.png; do art+=("-resource:$item,${item#assets/}"); done
for file in assets/covers/*.jpg; do art+=("-resource:$file,${file##*/}"); done
magick -background none -density 384 share/celestial.svg -resize 192x192 "$out/watermark.png"
refs="$out/build/.NETFramework/v4.8"
dotnet --roll-forward Major "$out/tasks/netcore/bincore/csc.dll" -nologo -nostdlib -target:winexe -platform:anycpu -optimize+ -deterministic -win32icon:"$out/app.ico" \
  -resource:assets/Celestial-Eclipse.mcpack,Eclipse.mcpack -resource:assets/Celestial-Solar.mcpack,Solar.mcpack -resource:assets/Celestial-Button.mcpack,Button.mcpack -resource:"$out/watermark.png",watermark "${art[@]}" -r:"$refs"/{mscorlib,System,System.Core,System.Drawing,System.Windows.Forms,System.Web.Extensions,System.IO.Compression}.dll \
  -r:"$out/lib/net35/NAudio.dll" -r:"$out/lib/net35/NVorbis.dll" \
  -resource:"$out/lib/net35/NAudio.dll",NAudio -resource:"$out/lib/net35/NVorbis.dll",NVorbis \
  -resource:windows/NAudio-license.txt,NAudio-license -resource:windows/NVorbis-license.txt,NVorbis-license \
  -resource:"$out/banner.png",banner -resource:assets/happy-cat.gif,happy-cat.gif -resource:assets/pop-cat.gif,pop-cat.gif -resource:"$out/1.png",cape1 -resource:"$out/2.png",cape2 -resource:"$out/4.png",cape4 -resource:"$out/6.png",cape6 \
  -resource:"$out/PresentMon.exe",pm -resource:"$out/PresentMon.txt",pm-license \
  -resource:"$out/badges.mcpack",badges -out:"$out/Celestial.exe" windows/*.cs "$out/Release.cs"
python3 windows/release.py sign
