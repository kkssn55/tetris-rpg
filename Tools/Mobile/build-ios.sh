#!/usr/bin/env bash
# Build a Simulator app and a device app independently. No Apple account or signing requests.
set -euo pipefail
cd "$(dirname "$0")"
export DEVELOPER_DIR="${DEVELOPER_DIR:-/Applications/Xcode_27.2.app/Contents/Developer}"
out="$PWD/../../Artifacts/Playtest"
mkdir -p "$out"
xcodebuild -version
sdk=$(xcrun --sdk iphoneos --show-sdk-version)
if [[ "$sdk" != 27.2* ]] || ! xcodebuild -version | grep -Eq '^Xcode 27\.2([. ]|$)'; then
    echo 'The pinned .NET iOS workload requires Xcode 27.2 and its SDK.' >&2
    exit 65
fi
case "${1:-}" in
  simulator) rid=iossimulator-arm64; name=Starlit-iOS-Simulator; platform=IOSSIMULATOR ;;
  device) rid=ios-arm64; name=Starlit-iOS-Unsigned; platform=IOS ;;
  *) echo 'Usage: build-ios.sh simulator|device' >&2; exit 64 ;;
esac
python3 notices.py iOS/Starlit.iOS.csproj "$rid"
dotnet build iOS/Starlit.iOS.csproj -c Release -r "$rid" \
    -p:EnableCodeSigning=false -p:CodesignRequireProvisioningProfile=false \
    -p:ArchiveOnBuild=false -p:BuildIpa=false
app="$PWD/iOS/bin/Release/net10.0-ios27.2/$rid/Starlit.app"
test -x "$app/Starlit"
test ! -e "$app/embedded.mobileprovision"
cmp "$app/RuntimeNotices.txt" "$out/../MobileAssets/RuntimeNotices.txt"
plutil -lint "$app/Info.plist"
test "$(/usr/libexec/PlistBuddy -c 'Print :CFBundleIdentifier' "$app/Info.plist")" = 'com.example.starlitgrove.playtest'
xcrun lipo -verify_arch arm64 "$app/Starlit"
xcrun vtool -show-build "$app/Starlit" > "$out/$name-build.txt"
cat "$out/$name-build.txt"
grep -Eq "platform[[:space:]]+$platform$" "$out/$name-build.txt"
if [[ "$1" == simulator ]]; then
    # An ad-hoc seal is local to the simulator. It is not distribution signing.
    codesign --force --deep --sign - --timestamp=none "$app"
    codesign --verify --deep --strict "$app"
fi
ditto -c -k --keepParent "$app" "$out/$name.zip"
