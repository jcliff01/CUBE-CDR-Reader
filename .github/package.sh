#!/usr/bin/env bash
# Builds one ready-to-run download of the reader.
#   .github/package.sh <runtime> <output folder>
# Runtimes: win-x64, win-arm64, osx-arm64, osx-x64, linux-x64, linux-arm64.
# Build macOS downloads on a Mac: Apple silicon only runs signed programs, and .NET signs them there.
set -euo pipefail
rid=$1
out=$2
version=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' Directory.Build.props)
work=$(mktemp -d)
mkdir -p "$out"
out=$(cd "$out" && pwd)

dotnet publish src/CubeCdrReader/CubeCdrReader.csproj -c Release -r "$rid" --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true \
  -p:DebugType=none -o "$work/bin"

case "$rid" in
  win-*)
    cp "$work/bin/CUBE-CDR-Reader.exe" "$out/CUBE-CDR-Reader-Win-${rid#win-}.exe"
    ;;
  osx-*)
    arch=$([ "$rid" = osx-arm64 ] && echo AppleSilicon || echo Intel)
    app="$work/CUBE CDR Reader.app"
    mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
    cp "$work/bin/CUBE-CDR-Reader" "$app/Contents/MacOS/"
    cat > "$app/Contents/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleName</key><string>CUBE CDR Reader</string>
  <key>CFBundleDisplayName</key><string>CUBE CDR Reader</string>
  <key>CFBundleIdentifier</key><string>io.github.jcliff01.cube-cdr-reader</string>
  <key>CFBundleExecutable</key><string>CUBE-CDR-Reader</string>
  <key>CFBundlePackageType</key><string>APPL</string>
  <key>CFBundleVersion</key><string>$version</string>
  <key>CFBundleShortVersionString</key><string>$version</string>
  <key>LSMinimumSystemVersion</key><string>11.0</string>
  <key>NSHighResolutionCapable</key><true/>
</dict>
</plist>
PLIST
    codesign --force --deep --sign - "$app"
    (cd "$work" && ditto -c -k --keepParent "CUBE CDR Reader.app" "$out/CUBE-CDR-Reader-macOS-$arch.zip")
    ;;
  linux-*)
    mkdir "$work/CUBE-CDR-Reader"
    cp "$work/bin/CUBE-CDR-Reader" "$work/CUBE-CDR-Reader/"
    chmod +x "$work/CUBE-CDR-Reader/CUBE-CDR-Reader"
    tar -czf "$out/CUBE-CDR-Reader-Linux-${rid#linux-}.tar.gz" -C "$work" CUBE-CDR-Reader
    ;;
  *) echo "Unknown runtime $rid" >&2; exit 1 ;;
esac
ls -la "$out"
