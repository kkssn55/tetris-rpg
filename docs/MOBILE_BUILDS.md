# GitHub Actions에서 모바일 테스트 앱 만들기

휴대폰에 설치해 조작을 확인하려면 Android APK를 사용하세요. Apple Silicon Mac에서는 iOS 시뮬레이터용 ZIP을 사용합니다. 기기용 iOS 결과물은 서명 전의 컴파일 확인용입니다.

두 앱은 Unity 프로젝트의 [전투와 퍼즐](../Assets/Starlit/Core), [화면과 입력](../Assets/Starlit/View), [수치](../Assets/Starlit/Resources/Balance.json), 그림과 효과음을 그대로 사용합니다. [공유 프로젝트](../Tools/Mobile/Shared/Starlit.Game.csproj)가 C# 파일을 직접 컴파일합니다. Android의 [View와 SoundPool](../Tools/Mobile/Android/MainActivity.cs), iOS의 [UIKit과 AVAudioPlayer](../Tools/Mobile/iOS/App.cs)가 화면, 터치, 생명주기와 소리를 처리합니다. HTML이나 네트워크 연결이 필요 없습니다.

**빌드 범위**는 .NET 10 네이티브 플레이 테스트입니다. Unity Editor, Grove 씬 로더, Unity Input System과 IL2CPP는 이 경로에서 실행되지 않습니다. Unity 배포본을 만들 때는 [README의 Unity 6 절차](../README.md#unity-6에서-열기)를 따릅니다.

## 다시 빌드

1. [Actions → Starlit Android APK and iOS playtests](https://github.com/kkssn55/tetris-rpg/actions/workflows/mobile-playtest.yml)에서 **Run workflow**를 누르고 `feat/emberfall-mobile` 브랜치를 선택합니다. 저장소 쓰기 권한이 필요합니다.
2. 공통 검사를 통과하면 Android와 iOS 작업이 각각 시작됩니다. **android**에서 APK 빌드와 실행, **ios**에서 두 앱의 빌드, **Run the Xcode 27.2 app on iOS 18**에서 시뮬레이터 실행 결과를 확인합니다. 실행 검사에 실패해도 빌드 파일은 남을 수 있습니다.
3. 실행 요약 하단의 **Artifacts**에서 내려받습니다. GitHub 로그인이 필요할 수 있습니다. Actions가 만든 바깥 ZIP을 먼저 풀면 아래 파일이 나옵니다. 보관 설정은 5일입니다.

| 아티팩트 | 안에 있는 파일 | 용도 |
| --- | --- | --- |
| `Starlit-Android` | `Starlit-Android.apk` | Android 8 이상 ARM64 기기 또는 x86_64 에뮬레이터 |
| `Starlit-iOS-Simulator` | `Starlit-iOS-Simulator.zip` | Apple Silicon Mac의 iOS Simulator에서 실행할 `Starlit.app` |
| `Starlit-iOS-Unsigned` | `Starlit-iOS-Unsigned.zip` | iPhone·iPad ARM64용 미서명 `Starlit.app`. 기기 설치 및 TestFlight 업로드 불가 |
| `Starlit-android-checks`, `Starlit-ios-checks` | PNG 및 TXT | Android 실행 화면, 패키지와 iOS 빌드 대상 정보 |
| `Starlit-iOS-screens` | PNG | 별도 시뮬레이터의 실행 화면 |

[워크플로](../.github/workflows/mobile-playtest.yml)는 수동 실행 전용입니다. [공통 검사](../.github/workflows/mobile-checks.yml)만 따로 실행해도 됩니다. 둘 다 공개 저장소에서만 실행하도록 조건을 걸었습니다. [GitHub의 공개 저장소 표준 러너](https://docs.github.com/en/actions/reference/runners/github-hosted-runners#standard-github-hosted-runners-for-public-repositories) 중 `ubuntu-24.04`에서 공통 검사와 Android, `xcode-27`에서 iOS 빌드, `macos-15`에서 시뮬레이터 실행을 담당합니다. [표준 러너 실행 시간은 무료](https://docs.github.com/en/billing/concepts/product-billing/github-actions)입니다. 대형 러너, 외부 빌드 서비스, 배포용 키, 사용자 계정 비밀값, 자동 병합 및 스토어 업로드를 사용하지 않습니다.

GitHub CLI로도 같은 작업을 시작할 수 있습니다.

```sh
gh workflow run mobile-playtest.yml --repo kkssn55/tetris-rpg --ref feat/emberfall-mobile
gh run list --repo kkssn55/tetris-rpg --workflow mobile-playtest.yml --limit 3
```

## Android 설치

다운로드한 APK를 기기에서 열어 테스트 앱을 설치하거나, USB 디버깅이 허용된 개발 기기에서 아래 명령을 사용합니다.

```sh
adb install -r Starlit-Android.apk
adb shell am start -W -n com.example.starlitgrove.playtest/.MainActivity
```

앱 이름은 **별솔의 등불**입니다. 식별자 `com.example.starlitgrove.playtest`로 Unity 개발본과 구분합니다. 임시 러너의 Android SDK가 만든 테스트 키로 서명합니다. 실행마다 서명 키가 달라질 수 있습니다. `INSTALL_FAILED_UPDATE_INCOMPATIBLE`이면 이전 **테스트 앱**의 로컬 데이터가 삭제되어도 되는지 확인한 뒤 해당 테스트 앱만 삭제하고 설치하세요. 배포용 키는 이 작업에서 만들거나 저장하지 않습니다.

## iOS 시뮬레이터 설치

Apple Silicon Mac에서 iPhone 시뮬레이터를 하나만 부팅합니다. Xcode 27.2에서 빌드한 시뮬레이터 앱의 최소 대상은 iOS 16입니다. GitHub 바깥 ZIP을 풀고 나온 파일을 기준으로 하며, 비어 있는 폴더에서 `ditto`를 사용해 실행 권한을 유지합니다.

```sh
set -e
ditto -x -k Starlit-iOS-Simulator.zip StarlitSimulator
for library in StarlitSimulator/Starlit.app/*.dylib; do
  codesign --verify --strict "$library"
done
codesign --verify --deep --strict StarlitSimulator/Starlit.app
xcrun simctl install booted StarlitSimulator/Starlit.app
xcrun simctl launch booted com.example.starlitgrove.playtest
```

시뮬레이터 앱은 로컬 실행을 위한 임시 서명을 사용합니다. 빌드 마지막에 앱 내부 라이브러리를 먼저 서명하고 앱 전체를 서명합니다. 이전 실행에서 받은 ZIP이 서명 검사에 실패하면 실행 검사까지 성공한 빌드를 새로 받으세요. [검증 기록](VERIFICATION.md#github-actions의-모바일-플레이-테스트)에서 빌드 커밋과 파일별 SHA-256을 확인할 수 있습니다.

기기용 앱은 iOS 16 이상을 대상으로 Xcode 27.2와 iPhoneOS SDK 27.2로 빌드하며, 인증서와 프로비저닝을 포함하지 않습니다. 무료 Personal Team으로 개인 기기에서 테스트할 때는 Unity 원본을 Xcode 프로젝트로 내보내고 Mac에서 빌드와 서명을 진행합니다. TestFlight에는 고유 Bundle ID, Apple Developer 팀의 배포 권한과 서명, App Store Connect 앱 등록이 필요합니다. [개인 기기 테스트와 배포 절차](../README.md#ios와-testflight)를 확인하세요.

## 로컬 재현

저장소 루트에서 Python 3.12와 [도구 의존성](../Tools/requirements.txt), [.NET SDK 10.0.405](../Tools/Mobile/global.json)를 준비합니다. 모바일 앱의 SDK는 공통 검사에 쓰는 .NET 8과 별도로 고정됩니다.

```sh
python3 -m pip install -r Tools/requirements.txt
python3 Tools/Mobile/prepare.py
cd Tools/Mobile
dotnet run --project Tests -c Release
```

- Android는 JDK 21 및 Android SDK 36과 Build Tools 36.0.0을 설치하고 `JAVA_HOME`과 `ANDROID_HOME`을 지정합니다. 같은 폴더에서 `dotnet workload install android --version 10.0.405.1` 다음 `bash build-android.sh`를 실행합니다.
- iOS는 Mac에서 [Xcode 27.2 호환 워크로드](https://github.com/dotnet/macios/releases/tag/dotnet-10.0.1xx-xcode27.2.10029)를 사용합니다. `DEVELOPER_DIR`을 Xcode 27.2의 `Contents/Developer`로 설정하고 `dotnet workload install ios --version 10.0.405.1` 다음 `bash build-ios.sh simulator`와 `bash build-ios.sh device`를 실행합니다.

결과는 저장소의 `Artifacts/Playtest`에 생성됩니다. [빌드 전 검사](../Tools/Mobile/Tests/Program.cs)에서 안전 영역 네 종류, 입력 변환, 스킬, 착지, 일시 정지, 재시작, 효과음 데이터를 검증합니다. 두 플랫폼 모두 [해당 런타임의 라이선스와 고지](../Tools/Mobile/notices.py)를 `RuntimeNotices.txt`로 앱 안에 포함합니다.

## 화면 검사가 확인하는 동작

1. [판정 검사](../Tools/Mobile/test_screens.py)는 4가지 높이에서 만든 28개 화면을 사용합니다. 일반 필드의 충전 상태와 사용할 수 있는 스킬 버튼을 구분합니다.
2. [Android 실행 검사](../Tools/Mobile/smoke.py)는 임시 에뮬레이터에 APK를 설치합니다. 금색 스킬 버튼이 나타나면 화면에서 좌표를 구해 Android 터치를 보내고 다음 화면을 확인합니다.
3. iOS는 Xcode 27.2에서 생성한 ZIP을 별도 Apple Silicon 호스트에서 받습니다. GitHub의 파일 검증과 시뮬레이터용 서명 검사를 거쳐 iOS 18에 설치합니다. 첫 교육용 자동 보조로 퍼즐을 엽니다. 빌드 호스트와 분리한 이유는 [GitHub 이미지의 iOS 27 시뮬레이터 부하 보고](https://github.com/actions/runner-images/issues/15553)와 같은 버전의 러너에서 앱 실행이 지연·실패한 기록 때문입니다. 이 단계에서 소스를 다시 빌드하지 않습니다.
4. 두 플랫폼에서 모두 세로 화면, 필드의 체력과 노을 배경, 그 아래 블록과 놓기 버튼이 보이는지 확인합니다. 실제 기기의 발열, 오디오와 제스처는 별도 점검이 필요합니다.

### Android 실행 화면

<p align="center">
  <img src="images/android-armed.png" alt="Android 15 정예전에서 스킬이 충전된 상태" width="36%">
  <img src="images/android-puzzle.png" alt="같은 위치의 전투와 그 아래 세로 낙하 퍼즐" width="36%">
</p>

[Android 15 에뮬레이터](https://github.com/kkssn55/tetris-rpg/actions/runs/50767171160/job/156660931768)에서 같은 판을 연속으로 캡처했습니다. 첫 화면의 금색 스킬 버튼을 누르면 두 번째 화면처럼 같은 전투 아래에서 첫 블록이 내려옵니다. 남은 15초 안에 10개를 먼저 놓아도 판이 끝납니다.

### iOS 실행 화면

<p align="center">
  <img src="images/ios-field.png" alt="iOS 18.6에서 솔비가 첫 적을 공격하는 장면" width="36%">
  <img src="images/ios-puzzle.png" alt="첫 정예전에서 상단 전투를 유지한 채 아래쪽으로 내려오는 블록" width="36%">
</p>

[iOS 18.6 시뮬레이터](https://github.com/kkssn55/tetris-rpg/actions/runs/50767171160/job/156663500961)에서 캡처한 iPhone SE 3세대 화면입니다. Xcode 27.2로 만든 ZIP을 다른 Mac에 내려받아 앱과 내부 라이브러리 11개의 서명을 각각 확인한 뒤 설치했습니다. 첫 화면은 일반 필드의 자동공격, 두 번째는 첫 정예전에서 입력 없이 연습 보조가 작동한 모습입니다. iOS 터치 제스처와 실제 기기 동작은 별도 확인이 필요합니다.
