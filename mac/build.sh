#!/bin/zsh
# Builds "Griffouille.app" (Apple Silicon + Intel) and zips it for download.
# Needs: Xcode command line tools (swiftc) and Node.js (to build the web interface).
# Usage: ./build.sh            build + install in ~/Applications
#        ./build.sh --no-install   only build: build/Griffouille-Mac.zip
set -euo pipefail
cd "$(dirname "$0")"
APP="build/Griffouille.app"
rm -rf build
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources" build/Cat.iconset

# The settings window is a web app shared with the Windows version.
if [[ ! -f ../webui/dist/index.html ]]; then
  (cd ../webui && npm ci && npm run build)
fi
cp -R ../webui/dist "$APP/Contents/Resources/ui"
cp -R ../Sounds "$APP/Contents/Resources/Sounds"

# One app for Apple Silicon and Intel, macOS 14 and later.
pids=()
for arch in arm64 x86_64; do
  swiftc -O -wmo -target $arch-apple-macos14.0 -o build/Griffouille-$arch Sources/*.swift & pids+=($!)
done
for p in $pids; do wait $p; done
lipo -create build/Griffouille-arm64 build/Griffouille-x86_64 -output "$APP/Contents/MacOS/Griffouille"

for s in 16 32 128 256 512; do
  "$APP/Contents/MacOS/Griffouille" --icon $s build/Cat.iconset/icon_${s}x${s}.png &
  "$APP/Contents/MacOS/Griffouille" --icon $((s*2)) build/Cat.iconset/icon_${s}x${s}@2x.png &
done
wait
iconutil -c icns -o "$APP/Contents/Resources/Cat.icns" build/Cat.iconset

cat > "$APP/Contents/Info.plist" <<'PLIST'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleName</key><string>Griffouille</string>
    <key>CFBundleDisplayName</key><string>Griffouille</string>
    <key>CFBundleIdentifier</key><string>local.griffouille</string>
    <key>CFBundleExecutable</key><string>Griffouille</string>
    <key>CFBundleIconFile</key><string>Cat</string>
    <key>CFBundlePackageType</key><string>APPL</string>
    <key>CFBundleShortVersionString</key><string>1.2</string>
    <key>CFBundleVersion</key><string>5</string>
    <key>LSMinimumSystemVersion</key><string>14.0</string>
    <key>LSUIElement</key><true/>
    <key>NSHighResolutionCapable</key><true/>
</dict>
</plist>
PLIST
codesign --force --deep --sign - -r='designated => identifier "local.griffouille"' "$APP"
ditto -c -k --keepParent "$APP" build/Griffouille-Mac.zip
[[ "${1:-}" == "--no-install" ]] && { echo "Built: build/Griffouille-Mac.zip"; exit 0; }
mkdir -p ~/Applications
pkill -x Griffouille 2>/dev/null || true
rm -rf ~/Applications/Griffouille.app
cp -R "$APP" ~/Applications/
echo "Installed: ~/Applications/Griffouille.app"
