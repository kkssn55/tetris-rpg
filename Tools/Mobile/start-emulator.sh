#!/usr/bin/env bash
# Only on a disposable public GitHub-hosted Linux runner.
set -euo pipefail
test "${RUNNER_ENVIRONMENT:-}" = github-hosted
export PATH="$ANDROID_HOME/cmdline-tools/latest/bin:$ANDROID_HOME/emulator:$ANDROID_HOME/platform-tools:$PATH"
export ANDROID_USER_HOME="$RUNNER_TEMP/starlit-android"
export ANDROID_EMULATOR_HOME="$ANDROID_USER_HOME"
export ANDROID_AVD_HOME="$ANDROID_USER_HOME/avd"
mkdir -p "$ANDROID_AVD_HOME"
image='system-images;android-35;default;x86_64'
test -c /dev/kvm
if [[ ! -w /dev/kvm ]]; then
    sudo setfacl -m "u:$(id -un):rw" /dev/kvm
fi
sdkmanager --install "emulator" "$image" > "$RUNNER_TEMP/install-sdk.log" || {
    tail -c 1500 "$RUNNER_TEMP/install-sdk.log"
    exit 1
}
echo no | avdmanager create avd --name starlit --package "$image" --device pixel_6 \
    --path "$ANDROID_AVD_HOME/starlit.avd"
test -s "$ANDROID_AVD_HOME/starlit.avd/config.ini"
# Retain the portrait aspect ratio at a lighter resolution for CPU rendering on CI.
config="$ANDROID_AVD_HOME/starlit.avd/config.ini"
sed -i -E '/^hw\.lcd\.(width|height|density)[[:space:]]*=/d' "$config"
printf 'hw.lcd.width=720\nhw.lcd.height=1600\nhw.lcd.density=280\n' >> "$config"
# New cmdline-tools and the emulator can default to different AVD index paths.
printf 'avd.ini.encoding=UTF-8\npath=%s\ntarget=android-35\n' "$ANDROID_AVD_HOME/starlit.avd" \
    > "$ANDROID_AVD_HOME/starlit.ini"
emulator -list-avds | grep -Fx starlit
adb start-server
emulator -avd starlit -no-window -no-snapshot -no-boot-anim -noaudio -gpu swiftshader \
    -no-metrics -cores 3 -memory 3072 > "$RUNNER_TEMP/android-emulator.log" 2>&1 &
emulator_pid=$!
trap 'adb emu kill >/dev/null 2>&1 || true' EXIT
deadline=$((SECONDS+300))
until [[ "$(timeout 10 adb shell getprop sys.boot_completed 2>/dev/null | tr -d "\r")" == 1 ]]; do
    if ! kill -0 "$emulator_pid" 2>/dev/null || (( SECONDS > deadline )); then
        tail -n 50 "$RUNNER_TEMP/android-emulator.log"
        exit 1
    fi
    sleep 2
done
adb shell wm dismiss-keyguard
adb shell wm size
# Let the Android launcher finish its first boot before switching activities.
if ! timeout 35 adb shell am wait-for-broadcast-idle; then
    echo 'Launcher is still busy. Checking the foreground game directly.'
fi
python3 Tools/Mobile/smoke.py android
