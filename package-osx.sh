#!/bin/bash

Arch="$1"
OutputPath="$2"
Version="$3"

FileName="v2rayN-${Arch}.zip"
wget -nv -O $FileName "https://github.com/2dust/v2rayN-core-bin/raw/refs/heads/master/$FileName"
7z x $FileName
cp -rf v2rayN-${Arch}/* $OutputPath

PackagePath="Xui-Die-Package-${Arch}"
mkdir -p "$PackagePath/Xui-Die.app/Contents/Resources"
cp -rf "$OutputPath" "$PackagePath/Xui-Die.app/Contents/MacOS"
cp -f "$PackagePath/Xui-Die.app/Contents/MacOS/Xui-Die.icns" "$PackagePath/Xui-Die.app/Contents/Resources/AppIcon.icns"
echo "When this file exists, app will not store configs under this folder" > "$PackagePath/Xui-Die.app/Contents/MacOS/NotStoreConfigHere.txt"
chmod +x "$PackagePath/Xui-Die.app/Contents/MacOS/Xui-Die"
chmod +x "$PackagePath/Xui-Die.app/Contents/MacOS/AmazTool"

cat >"$PackagePath/Xui-Die.app/Contents/Info.plist" <<-EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleDevelopmentRegion</key>
  <string>en</string>
  <key>CFBundleLocalizations</key>
  <array>
    <string>zh-Hans</string>
    <string>zh-Hant</string>
    <string>en</string>
    <string>fa</string>
    <string>fr</string>
    <string>ru</string>
    <string>hu</string>
  </array>
  <key>CFBundleDisplayName</key>
  <string>Xui-Die</string>
  <key>CFBundleExecutable</key>
  <string>Xui-Die</string>
  <key>CFBundleIconFile</key>
  <string>AppIcon</string>
  <key>CFBundleIconName</key>
  <string>AppIcon</string>
  <key>CFBundleIdentifier</key>
  <string>2dust.Xui-Die</string>
  <key>CFBundleName</key>
  <string>Xui-Die</string>
  <key>CFBundlePackageType</key>
  <string>APPL</string>
  <key>CFBundleShortVersionString</key>
  <string>${Version}</string>
  <key>CSResourcesFileMapped</key>
  <true/>
  <key>NSHighResolutionCapable</key>
  <true/>
  <key>LSMinimumSystemVersion</key>
  <string>13.6</string>
</dict>
</plist>
EOF

create-dmg \
    --volname "Xui-Die Installer" \
    --window-size 700 420 \
    --icon-size 100 \
    --icon "Xui-Die.app" 160 185 \
    --hide-extension "Xui-Die.app" \
    --app-drop-link 500 185 \
    "Xui-Die-${Arch}.dmg" \
    "$PackagePath/Xui-Die.app"
