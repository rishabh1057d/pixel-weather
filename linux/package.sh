#!/bin/bash
# Builds the widget and the terminal version, and puts dist/PixelWeather-linux.tar.gz together: what a friend needs, and nothing else.
set -e; cd "$(dirname "$0")/.."; T="${PIXELWEATHER_TOOLS:-$HOME/pixelweather-build}"
bash linux/build.sh; bash linux/build.sh terminal; d=$(mktemp -d); o="$d/PixelWeather"; mkdir -p "$o" dist
# The licence of the .NET runtime that is built into the program comes with it, whichever SDK built it.
net=$(ls -d "$T"/packages/microsoft.netcore.app.runtime.nativeaot.linux-x64/*/ | sort -V | tail -1)
install -m 755 bin/linux/PixelWeather "$o/PixelWeather"
install -m 755 bin/linux/PixelWeatherTerminal "$o/PixelWeatherTerminal"
for f in docs/README-linux.txt:README.txt NOTICE.md:NOTICE.txt assets/OFL.txt:OFL.txt "${net}LICENSE.TXT:DOTNET-LICENSE.txt" "${net}THIRD-PARTY-NOTICES.TXT:DOTNET-NOTICES.txt"; do tr -d '\r' < "${f%%:*}" > "$o/${f##*:}"; done
tar --owner=0 --group=0 --numeric-owner -C "$d" -czf dist/PixelWeather-linux.tar.gz PixelWeather
tar -tvzf dist/PixelWeather-linux.tar.gz; ls -l dist/PixelWeather-linux.tar.gz
