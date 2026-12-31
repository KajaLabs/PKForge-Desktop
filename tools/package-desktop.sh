#!/usr/bin/env bash
# Builds the desktop packages, .NET included: tools/package-desktop.sh OUTPUT [win-x64 linux-x64 osx-arm64 osx-x64]
set -euo pipefail
cd "$(dirname "$0")/.."
export AVALONIA_TELEMETRY_OPTOUT=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
out=$(mkdir -p "$1" && cd "$1" && pwd); shift
[ $# -gt 0 ] || set -- win-x64 linux-x64 osx-arm64 osx-x64
project=src/PKForge.Desktop/PKForge.Desktop.csproj
pack=src/PKForge.Desktop/Packaging
# VERSION: a number other than the project's. REPOSITORY: where the packages look for updates.
options=(-p:UpdateRepository="${REPOSITORY:-}" ${VERSION:+-p:DesktopVersion="$VERSION"})
version=$(dotnet msbuild $project "${options[@]}" -getProperty:Version)
for rid in "$@"; do
  work=$out/work/$rid
  [ ! -d "$work" ] || rm -r "$work"
  dotnet publish $project -c Release -r "$rid" --self-contained "${options[@]}" -p:DebugType=none -p:GenerateDocumentationFile=false -v q -o "$work/PKForge"
  find "$work/PKForge" -name '*.pdb' -delete
  cp LICENSE "$work/PKForge/LICENSE.txt"
  name=PKForge-desktop-$version-$rid
  case $rid in
    win-*) (cd "$work" && rm -f "$out/$name.zip" && zip -qr9 "$out/$name.zip" PKForge)
      # The installer, where NSIS is there to make it.
      if command -v makensis >/dev/null; then
        makensis -V2 -DVERSION="$version" -DSOURCE="$work/PKForge" -DOUT="$out/PKForge-desktop-$version-setup.exe" $pack/pkforge.nsi
      fi ;;
    osx-*)
      app=$work/PKForge.app/Contents
      mkdir -p "$app/Resources"
      mv "$work/PKForge" "$app/MacOS"
      cp $pack/pkforge.icns "$app/Resources/"
      sed "s/@VERSION@/$version/" $pack/Info.plist > "$app/Info.plist"
      tar -C "$work" -czf "$out/$name.tar.gz" PKForge.app ;;
    *)
      cp $pack/pkforge.png $pack/pkforge.desktop $pack/install.sh "$work/PKForge/"
      chmod +x "$work/PKForge/install.sh"
      tar -C "$work" -czf "$out/$name.tar.gz" PKForge ;;
  esac
  echo "$name ready"
done
