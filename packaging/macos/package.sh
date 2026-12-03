#!/bin/bash
# Builds Sambient.app (self-contained, no .NET install needed) and a drag-to-Applications DMG per architecture.
# Usage: packaging/macos/package.sh [version] [arch...]     e.g. packaging/macos/package.sh 1.0.0 arm64 x64
# Output: artifacts/Sambient-<version>-macos-<arch>.dmg
# The app is ad-hoc signed (no Apple Developer ID, not notarized): on first launch macOS asks to confirm opening it.
set -euo pipefail
cd "$(dirname "$0")/../.."
VERSION="${1:-1.0.0}"; shift || true
ARCHS=("${@:-arm64}")
HERE=packaging/macos
OUT=artifacts
mkdir -p "$OUT"

for ARCH in "${ARCHS[@]}"; do
  WORK="$OUT/work-$ARCH"
  rm -rf "$WORK"; mkdir -p "$WORK"
  echo "== publish osx-$ARCH"
  dotnet publish src/Sambient.App/Sambient.App.csproj -c Release -r "osx-$ARCH" --self-contained true \
    -p:Version="$VERSION" -p:DebugType=none -o "$WORK/publish" -v quiet -nologo

  APP="$WORK/dmg/Sambient.app"
  mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
  cp -R "$WORK/publish/." "$APP/Contents/MacOS/"
  cp "$HERE/Sambient.icns" "$APP/Contents/Resources/"
  sed "s/@VERSION@/$VERSION/g" "$HERE/Info.plist.in" > "$APP/Contents/Info.plist"
  plutil -lint "$APP/Contents/Info.plist" >/dev/null

  echo "== sign (ad-hoc)"
  codesign --force --deep --sign - "$APP"
  codesign --verify --deep --strict "$APP"

  echo "== dmg"
  ln -s /Applications "$WORK/dmg/Applications"
  DMG="$OUT/Sambient-$VERSION-macos-$ARCH.dmg"
  rm -f "$DMG"
  hdiutil create -quiet -volname "Sambient $VERSION" -srcfolder "$WORK/dmg" -fs HFS+ -format UDZO "$DMG"
  rm -rf "$WORK"
  shasum -a 256 "$DMG"
done
