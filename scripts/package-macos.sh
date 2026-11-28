#!/usr/bin/env bash
set -euo pipefail

# Builds and packages CampusMate v1.0.0 as a self-contained macOS Apple Silicon (osx-arm64) .app bundle + ZIP + optional DMG.
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT_DIR="$(cd "${SCRIPT_DIR}/.." && pwd)"
PROJECT_FILE="${ROOT_DIR}/CampusMate/CampusMate.csproj"
RELEASES_DIR="${ROOT_DIR}/releases"
PUBLISH_DIR="${RELEASES_DIR}/publish-osx-arm64"
APP_BUNDLE="${RELEASES_DIR}/CampusMate.app"
ZIP_ARCHIVE="${RELEASES_DIR}/CampusMate-1.0.0-osx-arm64.zip"
DMG_IMAGE="${RELEASES_DIR}/CampusMate-1.0.0-osx-arm64.dmg"
ICON_ICNS="${ROOT_DIR}/CampusMate/Assets/CampusMate.icns"

echo "==> Cleaning previous release staging directories..."
rm -rf "${PUBLISH_DIR}" "${APP_BUNDLE}" "${ZIP_ARCHIVE}" "${DMG_IMAGE}"
mkdir -p "${RELEASES_DIR}"

echo "==> Publishing self-contained single-file Release build for osx-arm64..."
dotnet publish "${PROJECT_FILE}" \
  -c Release \
  -r osx-arm64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:DebugType=None \
  -p:DebugSymbols=false \
  -o "${PUBLISH_DIR}"

echo "==> Stripping any accidental database or leftover symbol files from publish folder..."
find "${PUBLISH_DIR}" -type f \( -name "*.pdb" -o -name "*.db" -o -name "*.db-wal" -o -name "*.db-shm" \) -delete

echo "==> Assembling macOS .app bundle (${APP_BUNDLE})..."
mkdir -p "${APP_BUNDLE}/Contents/MacOS" "${APP_BUNDLE}/Contents/Resources"
cp -R "${PUBLISH_DIR}/." "${APP_BUNDLE}/Contents/MacOS/"
chmod +x "${APP_BUNDLE}/Contents/MacOS/CampusMate"
cp "${ICON_ICNS}" "${APP_BUNDLE}/Contents/Resources/CampusMate.icns"

cat > "${APP_BUNDLE}/Contents/Info.plist" <<'EOF'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleDevelopmentRegion</key>
    <string>en</string>
    <key>CFBundleDisplayName</key>
    <string>CampusMate</string>
    <key>CFBundleExecutable</key>
    <string>CampusMate</string>
    <key>CFBundleIconFile</key>
    <string>CampusMate</string>
    <key>CFBundleIdentifier</key>
    <string>com.campusmate.desktop</string>
    <key>CFBundleInfoDictionaryVersion</key>
    <string>6.0</string>
    <key>CFBundleName</key>
    <string>CampusMate</string>
    <key>CFBundlePackageType</key>
    <string>APPL</string>
    <key>CFBundleShortVersionString</key>
    <string>1.0.0</string>
    <key>CFBundleVersion</key>
    <string>1.0.0</string>
    <key>LSMinimumSystemVersion</key>
    <string>12.0</string>
    <key>NSHighResolutionCapable</key>
    <true/>
    <key>NSPrincipalClass</key>
    <string>NSApplication</string>
</dict>
</plist>
EOF

echo "==> Applying local ad-hoc signature (NOT Apple Developer ID notarized)..."
xattr -cr "${APP_BUNDLE}" 2>/dev/null || true
codesign --force --deep --sign - "${APP_BUNDLE}"

echo "==> Creating portable ZIP archive (${ZIP_ARCHIVE})..."
ditto -c -k --sequesterRsrc --keepParent "${APP_BUNDLE}" "${ZIP_ARCHIVE}"

echo "==> Creating compressed macOS DMG disk image (${DMG_IMAGE})..."
DMG_STAGE="$(mktemp -d)"
trap 'rm -rf "${DMG_STAGE:-}"' EXIT
cp -R "${APP_BUNDLE}" "${DMG_STAGE}/"
ln -s /Applications "${DMG_STAGE}/Applications"

if diskutil image create from --help >/dev/null 2>&1; then
  diskutil image create from \
    --format UDZO \
    --volumeName "CampusMate 1.0.0" \
    "${DMG_STAGE}" \
    "${DMG_IMAGE}"
elif command -v hdiutil >/dev/null 2>&1; then
  # Fallback for older macOS lacking `diskutil image create from`: pre-size with headroom to avoid tight container ENOSPC
  STAGE_MB="$(du -sm "${DMG_STAGE}" | awk '{print $1 + 48}')"
  hdiutil create \
    -megabytes "${STAGE_MB}" \
    -fs HFS+ \
    -volname "CampusMate 1.0.0" \
    -srcfolder "${DMG_STAGE}" \
    -ov \
    -format UDZO \
    "${DMG_IMAGE}"
fi

rm -rf "${DMG_STAGE}" "${PUBLISH_DIR}"

echo "==> Packaged artifacts ready inside ${RELEASES_DIR}:"
ls -lh "${RELEASES_DIR}"
