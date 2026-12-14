for item in exe txt; do
  if [[ $item == exe ]]; then
    url=https://github.com/GameTechDev/PresentMon/releases/download/v2.6.1/PresentMon-2.6.1-x64.exe
    hash=809c339627136cb618b1c702a330045614d90bed42a9a4c74f0d817d8142845a
  else
    url=https://raw.githubusercontent.com/GameTechDev/PresentMon/v2.6.1/LICENSE.txt
    hash=4c949341b1893c8c6ad82f7fb4eedf622cd1fd9c22a9af8f19b2dac19d1947b6
  fi
  file="$out/PresentMon.$item"
  [[ -f $file ]] || curl -fsSL --retry 2 "$url" -o "$file"
  echo "$hash  $file" | sha256sum -c -
done
/usr/lib/qt6/rcc src/resources.qrc -o "$out/art.cpp"
g++ -fPIC -ffunction-sections -Wl,--gc-sections -std=c++17 -Isrc windows/art.cpp "$out/art.cpp" $(pkg-config --cflags --libs Qt6Gui) -o "$out/art"
"$out/art" "$out"
