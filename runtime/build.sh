#!/bin/bash
set -eu
cd "$1"
mkdir -p cape-mod cape-api
# Only import the Android ABI symbols supplied by the launcher.
for lib in libc libEGL libGLESv2 libmcpelauncher_gamewindow liblog; do
    echo 'void placeholder(void){}' | gcc -x c -shared -nostdlib - -Wl,-soname,$lib.so -o cape-api/$lib.so
done
gcc -O2 -fPIC -fno-stack-protector -fno-builtin -shared -nostdlib "$2/cape.c" -Wl,--no-as-needed -Lcape-api -lc -lEGL -lGLESv2 -lmcpelauncher_gamewindow -llog -o cape-mod/libcelestial.so
