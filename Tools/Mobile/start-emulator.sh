#!/usr/bin/env bash
# Only on a disposable public GitHub-hosted Linux runner.
set -euo pipefail
test "${RUNNER_ENVIRONMENT:-}" = github-hosted
export PATH="$ANDROID_HOME/cmdline-tools/latest/bin:$ANDROID_HOME/emulator:$ANDROID_HOME/platform-tools:$PATH"
image='system-images;android-35;default;x86_64'
test -c /dev/kvm
if [[ ! -w /dev/kvm ]]; then
    sudo setfacl -m "u:$(id -un):rw" /dev/kvm
fi
sdkmanager --install "emulator" "$image"
echo no | avdmanager create avd --name starlit --package "$image" --device pixel_6
emulator -avd starlit -no-window -no-snapshot -no-boot-anim -noaudio -gpu swiftshader_indirect \
    -no-metrics -cores 2 -memory 2048 > "$RUNNER_TEMP/android-emulator.log" 2>&1 &
trap 'adb emu kill >/dev/null 2>&1 || true' EXIT
if ! timeout 300 bash -c 'until [[ "$(adb shell getprop sys.boot_completed 2>/dev/null | tr -d "\r")" == 1 ]]; do sleep 2; done'; then
    tail -n 50 "$RUNNER_TEMP/android-emulator.log"
    exit 1
fi
adb shell input keyevent 82
python3 Tools/Mobile/smoke.py android
