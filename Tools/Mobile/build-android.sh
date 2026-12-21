#!/usr/bin/env bash
# Android playtest builds use the SDK's throwaway debug signing identity, never a release key.
set -euo pipefail
cd "$(dirname "$0")"
out="$PWD/../../Artifacts/Playtest"
tools="${ANDROID_HOME:?Android SDK required}/build-tools/36.0.0"
mkdir -p "$out"
python3 notices.py Android/Starlit.Android.csproj android-arm64
dotnet publish Android/Starlit.Android.csproj -c Release -o "$out/android"
apk="$out/android/com.example.starlitgrove.playtest-Signed.apk"
"$tools/apksigner" verify --verbose "$apk"
"$tools/zipalign" -c -P 16 4 "$apk"
unzip -p "$apk" assets/RuntimeNotices.txt | cmp - "$out/../MobileAssets/RuntimeNotices.txt"
"$tools/aapt" dump badging "$apk" > "$out/android-info.txt"
grep "^package: name='com.example.starlitgrove.playtest'" "$out/android-info.txt"
grep "^native-code:.*arm64-v8a.*x86_64" "$out/android-info.txt"
grep "^launchable-activity:" "$out/android-info.txt"
if grep -q "^uses-permission: name='android.permission.INTERNET'" "$out/android-info.txt"; then
    echo 'Unexpected Internet permission in offline playtest' >&2
    exit 1
fi
cp "$apk" "$out/Starlit-Android.apk"
