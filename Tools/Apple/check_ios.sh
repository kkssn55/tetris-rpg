#!/bin/bash
# Unsigned release compile, no account access, archive, upload or installation.
set -euo pipefail

if [[ $# != 1 ]]; then
    echo '사용법: bash Tools/Apple/check_ios.sh Builds/iOS/내보낸폴더' >&2
    exit 64
fi
if ! command -v xcodebuild >/dev/null || ! command -v xcrun >/dev/null; then
    echo 'macOS에서 Xcode 27 이상을 선택한 뒤 실행하세요.' >&2
    exit 69
fi
xcode_version=$(xcodebuild -version | awk '/^Xcode / { print $2 }')
sdk_version=$(xcrun --sdk iphoneos --show-sdk-version)
if [[ ! $xcode_version =~ ^[0-9]+([.][0-9]+)*$ ]] || (( ${xcode_version%%.*} < 27 )); then
    echo "Xcode 27 이상이 필요합니다. 현재 버전 $xcode_version" >&2
    exit 65
fi
if [[ ! $sdk_version =~ ^[0-9]+([.][0-9]+)*$ ]] || (( ${sdk_version%%.*} < 27 )); then
    echo "iPhoneOS SDK 27 이상이 필요합니다. 현재 버전 $sdk_version" >&2
    exit 65
fi
project="$1/Unity-iPhone.xcodeproj"
if [[ ! -f "$project/project.pbxproj" ]]; then
    echo "Xcode 프로젝트를 찾지 못했습니다. $project" >&2
    exit 66
fi
printf 'Xcode %s / iPhoneOS %s\n' "$xcode_version" "$sdk_version"
xcodebuild -project "$project" -scheme Unity-iPhone -configuration Release \
    -destination 'generic/platform=iOS' -sdk iphoneos \
    -derivedDataPath "$1/DerivedData" CODE_SIGNING_ALLOWED=NO CODE_SIGNING_REQUIRED=NO build
