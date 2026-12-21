# 별솔의 등불

여우 수호자 솔비와 함께 노을 숲길을 지키는 세로형 액션 퍼즐 RPG입니다. 필드에서는 자동으로 싸우며 T를 모읍니다. 정예전과 미니 보스전에서 **스킬 사용**을 누르면 전투 화면은 위에 그대로 남고 아래 조작판만 낙하 퍼즐로 바뀝니다.

<p align="center">
  <img src="docs/images/charged.png" alt="첫 정예전에서 스킬을 사용하기 직전" width="31%">
  <img src="docs/images/triple.png" alt="상단에 정예 적이 남아 있고 아래에서 세 칸 블록이 낙하하는 장면" width="31%">
  <img src="docs/images/bossboard.png" alt="가시뿔의 체력바와 하단 스킬 퍼즐이 동시에 보이는 장면" width="31%">
</p>

같은 C# 렌더러에서 캡처한 화면입니다. 왼쪽부터 정예전 스킬 대기, 세 줄 동시 삭제 연습, 미니 보스전입니다.

## 바로 플레이

[Starlit-preview.html](Starlit-preview.html)을 내려받아 최신 Chrome 또는 Edge에서 여세요. GitHub 파일 화면에서는 **Download raw file**을 사용합니다. 첫 터치나 클릭 이후 효과음이 켜집니다. 로컬 HTML 실행을 막는 환경에서는 저장소 루트에서 `python3 -m http.server 8080 --bind 127.0.0.1`을 실행하고 [로컬 미리보기](http://127.0.0.1:8080/Starlit-preview.html)를 여세요.

미리보기는 게임의 C# 규칙과 그리기 코드를 .NET WebAssembly로 컴파일했습니다. HTML 하나에 실행 파일, 설정, 한글 글리프, 그림, .NET 런타임 고지가 들어 있습니다. 서버 계정, 결제, 외부 CDN이 필요 없습니다. Unity의 입력 어댑터와 네이티브 빌드는 별도로 검증해야 합니다.

### GitHub에서 APK와 iOS 앱 받기

[모바일 빌드 목록](https://github.com/kkssn55/tetris-rpg/actions/workflows/mobile-playtest.yml)에서 성공한 실행을 열고 아래의 **Artifacts**를 확인하세요. GitHub는 파일을 5일간 보관합니다. 만료되면 저장소 쓰기 권한이 있는 사람이 **Run workflow**로 다시 만들 수 있습니다. [실행 화면과 설치 방법](docs/MOBILE_BUILDS.md)도 확인할 수 있습니다.

| 환경 | 내려받을 항목 | 실행 방법 |
| --- | --- | --- |
| Android 8 이상 ARM64 | `Starlit-Android` | ZIP을 풀고 안에 있는 APK를 설치 |
| Apple Silicon Mac | `Starlit-iOS-Simulator` | Xcode 27.2로 빌드한 앱을 [iOS Simulator에 설치](docs/MOBILE_BUILDS.md#ios-시뮬레이터-설치) |
| iPhone·iPad 기기용 컴파일 확인 | `Starlit-iOS-Unsigned` | 미서명 앱이므로 실제 기기에 설치하거나 TestFlight에 올릴 수 없음 |

공개 저장소의 무료 표준 러너에서 Unity 프로젝트의 공통 C# 코드와 자산을 .NET 10으로 직접 빌드합니다. 테스트 앱의 Android·iOS 입력과 출력은 플랫폼별로 구현했습니다. Unity 6의 씬과 IL2CPP를 쓰는 배포본은 아래 Unity 빌드 절차를 따릅니다.

### 첫 원정

1. 솔비가 공격하면 적이 쓰러지고 T가 나옵니다. 직접 누르거나 자동으로 모일 때까지 기다리세요. 일반 전투에서는 게이지가 가득 차도 계속 싸웁니다.
2. 정예가 나타나면 금색 **스킬 사용**을 누릅니다. 첫 연습은 불비꽃으로 한 줄, 두 번째 연습은 벼락실로 세 줄을 한 번에 지웁니다. 연습의 첫 수는 정답 열에 맞춰집니다.
3. 블록이 천천히 내려오는 동안 방향을 바꾸거나 회전하세요. 밝은 윤곽선은 착지할 자리입니다. **6열 × 10행**에서 **10개 배치 또는 15초** 중 먼저 도달하면 스킬이 한 번 발동합니다.
4. 한 줄 이상 지우면 선택한 아이템 효과가 붙습니다. 연속으로 지우면 콤보, 한 수에 두 줄을 지우면 추가 피해, 한 수에 **세 줄을 지우면 공격력 3배**입니다. 줄을 못 지우면 잔불 피해만 줍니다.
5. 강화 하나를 고르고 미니 보스 가시뿔과 싸우세요. **보스전에서는 T가 가득 찬 뒤에도 직접 스킬을 사용해야 합니다.** 여덟 아이템 중 원하는 것을 선택한 뒤 발동할 수 있습니다. 보스의 체력을 먼저 없애면 승리하고 솔비의 체력이 0이 되면 패배합니다. 두 결과 화면에서 모두 다시 시작할 수 있습니다.

| 동작 | 터치 또는 마우스 | 키보드 |
| --- | --- | --- |
| 스킬 사용 | 충전 후 금색 버튼 | `S` |
| 좌우 이동 | 화살표 또는 판 안에서 가로로 끌기 | `←` `→` |
| 시계 방향 회전 | 회전 | `↑` |
| 바로 놓기 | 놓기, 판의 열을 누르기 또는 판 안에서 손 떼기 | `Space` |
| 드래그 취소 | 판 밖에서 손 떼기 | |
| 일시 정지와 재개 | 우상단 버튼과 계속하기 | `Esc` |
| 소리와 재시작 | 정지 메뉴의 효과음, 처음부터 또는 결과 화면의 다시 도전 | 정지·결과 화면에서 `R` |

스킬 퍼즐 중 화면의 위쪽 ⅓에는 솔비와 적, 체력바가 유지됩니다. 적의 공격과 버프 소모는 멈추고 퍼즐 시계와 배경 애니메이션은 이어집니다. 일반 필드에서는 아이템을 눌러 설명을 볼 수 있습니다. [아이템 8종, 콤보 계산, 온보딩 보조와 임시 수치](docs/BALANCE.md)를 참고하세요.

## Unity 6에서 열기

1. [Unity Hub](https://unity.com/download)에서 **Unity 6.7 LTS 6000.7.1f1**을 설치합니다. [버전 고정 파일](ProjectSettings/ProjectVersion.txt)의 리비전은 `d6f3d73be958`입니다. 필요한 버전은 [Editor 아카이브](https://unity.com/releases/editor/archive)에서도 찾을 수 있습니다.
2. 대상에 맞춰 **Android Build Support**와 하위 SDK & NDK Tools, OpenJDK 또는 **iOS Build Support**를 추가합니다. 플레이만 하려면 활성화된 Editor가 필요합니다.
3. Hub의 **Projects → Add → Add project from disk**에서 `Assets`, `Packages`, `ProjectSettings`가 나란히 있는 루트 폴더를 선택합니다. 첫 임포트가 끝나면 `Assets/Starlit/Scenes/Grove.unity`를 엽니다.
4. **Game** 뷰를 세로 9:16으로 맞추고 Play를 누릅니다. **Starlit → Validate prototype**으로 씬, 설정, 아틀라스와 무입력 온보딩을 확인합니다. **Window → General → Test Runner**에서 EditMode와 PlayMode 테스트를 각각 실행합니다.

프로젝트는 Input System 6.7.0, Test Framework 1.9.0과 Unity 내장 패키지를 사용합니다. `Screen.safeArea` 안에 가로 270픽셀, 세로 432~600픽셀의 게임 화면을 맞추고 남는 영역은 여백으로 처리합니다. `Portrait`만 허용하며 터치 판정도 같은 좌표 변환을 사용합니다. 앱이 백그라운드로 가면 일시 정지합니다.

## 모바일 빌드에 필요한 값

| 항목 | 저장소 기본값 | 빌드하는 환경에서 확인할 값 |
| --- | --- | --- |
| 앱 식별자 | 양쪽 모두 `com.example.starlitgrove` | Android Package Name과 iOS Bundle Identifier를 소유한 고유 역도메인 값으로 변경 |
| 버전 | `0.1.0`, Android Version Code `1`, iOS Build `1` | 배포 때마다 해당 빌드 번호 증가 |
| 안드로이드 서명 | 개발 APK의 로컬 디버그 서명 | 배포용 키스토어 경로, 별칭 및 암호는 로컬에서 관리 |
| iOS 서명 | Team ID와 프로파일 값 비어 있음 | Apple Team, 배포 인증서 및 프로비저닝 또는 Xcode 자동 서명 |
| 배포 권한 | 연결된 계정 없음 | 기존 개발자 팀과 App Store Connect 권한, Bundle ID를 맞춘 앱 레코드 |

공개 저장소에 비밀값이 들어가지 않도록 키 파일과 암호는 프로젝트 밖에 보관하세요. 개인 설정을 변경한 뒤에는 커밋 전에 `ProjectSettings` 변경 내용을 확인합니다. 이 프로젝트의 빌드 메뉴는 로컬 결과물만 만듭니다.

### Android

1. **File → Build Profiles → Android → Switch Platform**으로 전환합니다. **Edit → Preferences → External Tools**에서 Hub의 Android SDK 36, NDK r27c, OpenJDK 17을 확인합니다. macOS에서는 Unity의 Settings 메뉴를 사용합니다.
2. **Player Settings**에서 식별자, 세로 방향, 최소 API 26, Target API 자동 선택, IL2CPP와 ARM64를 확인합니다. 개발 대상은 Android 8.0 이상의 ARM64 기기입니다.
3. **Starlit → Build → Android Development APK**를 실행하면 `Builds/Android/Starlit-<UTC>.apk`가 생성됩니다. 기기에서 USB 디버깅을 허용하고 `adb install -r 경로.apk`로 설치합니다.
4. 배포 후보는 Build Profiles에서 Development Build를 끄고 Build App Bundle을 켠 뒤 Publishing Settings에서 로컬 배포 키를 지정해 별도 AAB로 빌드합니다.

### iOS와 TestFlight

이 프로젝트의 배포 준비 기준은 **Xcode 27 이상과 iPhoneOS SDK 27 이상**입니다. Xcode 27의 호스트는 macOS Tahoe 26.6 이상입니다. 더 높은 버전은 [Apple 지원표](https://developer.apple.com/support/xcode/)에서 해당 호스트 조건을 확인하세요. 기기 배포 대상은 iOS/iPadOS 16.0 이상입니다. 빌드 SDK 버전과 설치 가능한 최소 OS 버전은 별개입니다.

**본인 기기에서 무료로 확인할 경우** 아래 1~5단계까지 로컬 Unity 프로젝트를 내보냅니다. Xcode에 본인의 Apple 계정으로 로그인한 뒤 **Personal Team**과 **Automatically manage signing**을 선택하세요. USB로 연결한 iPhone에서 개발자 모드를 허용하고 Xcode의 실행 대상을 해당 기기로 지정한 뒤 **Product → Run**을 실행합니다. Apple의 [Personal Team 안내](https://developer.apple.com/support/compare-memberships/)에 따르면 프로비저닝 프로파일은 7일 후 만료되어 다시 빌드하고 설치해야 합니다. 이 경로는 개인 기기 테스트 전용입니다. Apple 계정이나 인증서를 저장소에 올리지 마세요.

**TestFlight 배포**에는 Apple Developer Program에 등록된 팀과 App Store Connect 권한이 필요합니다. 6~7단계는 해당 권한이 있을 때만 진행합니다.

1. Mac에서 Xcode를 한 번 열어 필요한 구성 요소를 설치합니다. `xcodebuild -version`과 `xcrun --sdk iphoneos --show-sdk-version`으로 선택된 개발 도구를 확인합니다.
2. Unity에서 **File → Build Profiles → iOS → Switch Platform**을 선택합니다. **Player Settings**에서 고유 Bundle ID, Version과 Build, Device SDK, IL2CPP, 세로 방향과 아이콘을 확인합니다.
3. **Starlit → Build → Export iOS Release**를 실행합니다. 비어 있는 단일 레이어 아이콘 슬롯을 `Assets/Starlit/AppIcon.png`로 채우고 `Builds/iOS/<UTC>/Unity-iPhone.xcodeproj`를 만듭니다.
4. Mac에서 `bash Tools/Apple/check_ios.sh Builds/iOS/내보낸폴더`를 실행합니다. [검사 스크립트](Tools/Apple/check_ios.sh)는 Xcode와 SDK가 각각 27 이상인지 확인한 뒤 실제 기기용 Release를 서명 없이 컴파일합니다. 서명 검증과 업로드는 이 단계에 포함되지 않습니다.
5. 생성된 프로젝트를 Xcode로 열어 **Unity-iPhone → Signing & Capabilities**의 Team, Bundle ID, 서명 설정을 맞춥니다. UnityFramework의 관련 설정, 앱 아이콘, 빌드 번호, 개인정보 보호 매니페스트와 실제 사용 API도 확인합니다.
6. 배포 권한이 있는 환경에서 **Unity-iPhone** 스킴과 **Any iOS Device (arm64)**를 선택하고 **Product → Archive**를 실행합니다. Organizer에서 **Validate App**을 거쳐 **Distribute App → App Store Connect → Upload**를 선택합니다.
7. 처리 완료 후 App Store Connect의 **TestFlight** 탭에서 수출 규정 관련 문항과 테스트 정보를 확인하고 내부 테스트 그룹에 해당 빌드를 추가합니다. 외부 테스트에는 베타 심사가 필요할 수 있습니다.

GitHub의 Xcode 27.2 러너에서 컴파일한 것은 위의 .NET 플레이 테스트 앱입니다. 활성화된 Unity Editor가 없어 Unity의 Xcode 프로젝트 생성과 IL2CPP 빌드는 실행하지 못했습니다. 배포 서명과 TestFlight 업로드도 진행하지 않았습니다. [Unity 시스템 요구 사항](https://docs.unity3d.com/6000.7/Documentation/Manual/system-requirements.html)과 [TestFlight 안내](https://developer.apple.com/help/app-store-connect/test-a-beta-version/testflight-overview/)도 참고하세요.

## 코드와 검증

| 경로 | 역할 |
| --- | --- |
| [Core](Assets/Starlit/Core) | Unity 의존성이 없는 전투, 스킬, 보드, 낙하와 온보딩 |
| [Balance.json](Assets/Starlit/Resources/Balance.json) | `confirmed` 확정값과 `prototype` 임시값의 단일 원본 |
| [View](Assets/Starlit/View) | 공통 픽셀 렌더러, 레이아웃, 입력 판정, 효과음 합성 |
| [Runtime](Assets/Starlit/Runtime) | Unity 씬, 안전 영역, 터치·마우스, 오디오 출력 |
| [Editor](Assets/Starlit/Editor) | 검증과 Android·iOS 로컬 빌드 메뉴 |
| [Tests](Assets/Starlit/Tests) | 공통 규칙 테스트, Unity 임포트와 씬 테스트 |
| [Tools/Mobile](Tools/Mobile) | Unity C# 소스를 공유하는 Android·iOS 테스트 앱과 실행 검사 |
| [Tools](Tools) | 독립 테스트, 시뮬레이션, 아트와 브라우저 미리보기 생성 |

저장소 루트에서 .NET 8 SDK와 Python 3로 다음 검사를 실행할 수 있습니다.

```sh
dotnet run --project Tools/Checks -c Release
dotnet run --project Tools/Checks -c Release -- --trace
python3 -m pip install -r Tools/requirements.txt
python3 Tools/Art/make_atlas.py --check
python3 Tools/check_project.py
python3 Tools/visual_check.py
```

[재현 명령과 검증 결과](docs/VERIFICATION.md) · [픽셀아트 생성과 임포트](docs/ART.md) · [밸런스 및 가정](docs/BALANCE.md)
