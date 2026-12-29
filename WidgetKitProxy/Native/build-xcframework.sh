#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
ROOT_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"
SRC="$SCRIPT_DIR/WidgetKitProxy.swift"
OUT="$ROOT_DIR/WidgetKitProxy.xcframework"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT

build_slice() {
    local sdk="$1"
    local target="$2"
    local dir="$3"
    local sdk_path
    sdk_path="$(xcrun --sdk "$sdk" --show-sdk-path)"

    local swiftmodule_dir="$dir/Modules/WidgetKitProxy.swiftmodule"
    local triple_name="$target"
    triple_name="${triple_name/15.0/}"

    mkdir -p "$dir/Headers" "$swiftmodule_dir"
    xcrun --sdk "$sdk" swiftc \
        -language-mode 5 \
        -emit-library \
        -emit-module \
        -emit-module-path "$swiftmodule_dir/${triple_name}.swiftmodule" \
        -emit-module-interface-path "$swiftmodule_dir/${triple_name}.swiftinterface" \
        -emit-objc-header-path "$dir/Headers/WidgetKitProxy-Swift.h" \
        -enable-library-evolution \
        -module-name WidgetKitProxy \
        -parse-as-library \
        -target "$target" \
        -sdk "$sdk_path" \
        -O \
        -Xlinker -install_name -Xlinker @rpath/WidgetKitProxy.framework/WidgetKitProxy \
        -Xlinker -compatibility_version -Xlinker 1 \
        -Xlinker -current_version -Xlinker 1 \
        -framework Foundation \
        -framework WidgetKit \
        -o "$dir/WidgetKitProxy" \
        "$SRC"
}

write_framework_metadata() {
    local dir="$1"
    local platform="$2"
    local min_os="15.0"

    cat > "$dir/Headers/WidgetKitProxy.h" <<'EOF'
#import <Foundation/Foundation.h>

FOUNDATION_EXPORT double WidgetKitProxyVersionNumber;
FOUNDATION_EXPORT const unsigned char WidgetKitProxyVersionString[];
EOF

    cat > "$dir/Modules/module.modulemap" <<'EOF'
framework module WidgetKitProxy {
  umbrella header "WidgetKitProxy.h"
  export *
  module * { export * }
}

module WidgetKitProxy.Swift {
  header "WidgetKitProxy-Swift.h"
  requires objc
}
EOF

    cat > "$dir/Info.plist" <<EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleDevelopmentRegion</key>
  <string>en</string>
  <key>CFBundleExecutable</key>
  <string>WidgetKitProxy</string>
  <key>CFBundleIdentifier</key>
  <string>io.github.vulcanova.WidgetKitProxy</string>
  <key>CFBundleInfoDictionaryVersion</key>
  <string>6.0</string>
  <key>CFBundleName</key>
  <string>WidgetKitProxy</string>
  <key>CFBundlePackageType</key>
  <string>FMWK</string>
  <key>CFBundleShortVersionString</key>
  <string>1.0</string>
  <key>CFBundleSupportedPlatforms</key>
  <array>
    <string>${platform}</string>
  </array>
  <key>CFBundleVersion</key>
  <string>1</string>
  <key>MinimumOSVersion</key>
  <string>${min_os}</string>
</dict>
</plist>
EOF
}

IOS_FW="$WORK/ios/WidgetKitProxy.framework"
SIM_ARM64_FW="$WORK/sim-arm64/WidgetKitProxy.framework"
SIM_X64_FW="$WORK/sim-x64/WidgetKitProxy.framework"
SIM_FW="$WORK/sim/WidgetKitProxy.framework"

build_slice iphoneos arm64-apple-ios15.0 "$IOS_FW"
write_framework_metadata "$IOS_FW" iPhoneOS

build_slice iphonesimulator arm64-apple-ios15.0-simulator "$SIM_ARM64_FW"
build_slice iphonesimulator x86_64-apple-ios15.0-simulator "$SIM_X64_FW"

mkdir -p "$SIM_FW/Headers" "$SIM_FW/Modules/WidgetKitProxy.swiftmodule"
lipo -create "$SIM_ARM64_FW/WidgetKitProxy" "$SIM_X64_FW/WidgetKitProxy" -output "$SIM_FW/WidgetKitProxy"
cp "$SIM_ARM64_FW/Modules/WidgetKitProxy.swiftmodule/"* "$SIM_FW/Modules/WidgetKitProxy.swiftmodule/"
cp "$SIM_X64_FW/Modules/WidgetKitProxy.swiftmodule/"* "$SIM_FW/Modules/WidgetKitProxy.swiftmodule/"

cat > "$SIM_FW/Headers/WidgetKitProxy-Swift.h" <<'EOF'
#if defined(__arm64__) && __arm64__
EOF
cat "$SIM_ARM64_FW/Headers/WidgetKitProxy-Swift.h" >> "$SIM_FW/Headers/WidgetKitProxy-Swift.h"
cat >> "$SIM_FW/Headers/WidgetKitProxy-Swift.h" <<'EOF'
#elif defined(__x86_64__) && __x86_64__
EOF
cat "$SIM_X64_FW/Headers/WidgetKitProxy-Swift.h" >> "$SIM_FW/Headers/WidgetKitProxy-Swift.h"
cat >> "$SIM_FW/Headers/WidgetKitProxy-Swift.h" <<'EOF'
#endif
EOF
write_framework_metadata "$SIM_FW" iPhoneSimulator

rm -rf "$OUT"
xcodebuild -create-xcframework \
    -framework "$IOS_FW" \
    -framework "$SIM_FW" \
    -output "$OUT"
