#!/bin/bash
# Builds the Linux program into bin/linux/. It needs gcc, zlib's development files and the .NET 10 SDK:
# the one in $PIXELWEATHER_TOOLS/sdk (or ~/pixelweather-build/sdk), else the `dotnet` on the PATH.
# With "terminal" it builds the terminal version instead, with "tests" the test program.
set -e
here="$(cd "$(dirname "$0")/.." && pwd)"
tools="${PIXELWEATHER_TOOLS:-$HOME/pixelweather-build}"
dotnet="$tools/sdk/dotnet"; [ -x "$dotnet" ] || dotnet=dotnet
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 DOTNET_GENERATE_ASPNET_CERTIFICATE=false NUGET_PACKAGES="$tools/packages"
what=linux/PixelWeather.csproj; name=PixelWeather
[ "$1" = terminal ] && what=terminal/PixelWeatherTerminal.csproj && name=PixelWeatherTerminal
[ "$1" = tests ] && what=linux/tests/Tests.csproj && name=Tests
# In a copy on Linux' own disk, which is many times faster than building on Windows'.
work="$tools/work-$name"; mkdir -p "$work" "$here/bin/linux"
rm -r "$work/src" "$work/linux" "$work/tests" "$work/assets" "$work/terminal" 2>/dev/null || true
cp -r "$here/src" "$here/linux" "$here/assets" "$here/terminal" "$work/"; mkdir -p "$work/tests"; cp "$here"/tests/*.cs "$work/tests/"
cd "$work"
gcc -O2 -c linux/older.c -o older.o
source=(); [ -d "$tools/nuget" ] && source=(-p:RestoreAdditionalProjectSources="$tools/nuget")
"$dotnet" publish "$what" -c Release -o "$work/out" --nologo -v quiet "${source[@]}" -p:OlderObject="$work/older.o" -p:BaseIntermediateOutputPath="$work/obj/" -p:BaseOutputPath="$work/bin/"
cp "$work/out/$name" "$here/bin/linux/$name"
need=$(objdump -T "$work/out/$name" | grep -oE 'GLIBC_[0-9.]+' | sort -Vu | tail -1)
[ "$need" = GLIBC_2.34 ] || { echo "It would need $need"; exit 1; }
ls -l "$here/bin/linux/$name" | awk '{print "Built bin/linux/'$name' (" $5 " bytes)"}'
