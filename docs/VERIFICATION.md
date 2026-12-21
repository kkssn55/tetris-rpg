# 검증 기록과 재현 방법

2026-12-21에 Linux 환경에서 [게임 및 미리보기 수정본](https://github.com/kkssn55/tetris-rpg/commit/a518d45e8f3283a61fc8d473f2f7fdc2019137b7)을 검사했습니다. 실행 위치는 저장소 루트입니다.

| 검사 | 확인한 범위와 결과 |
| --- | --- |
| .NET 8.0.428 | 공통 규칙, 입력, 화면 좌표, 오디오 등 44개 통과 |
| 실제 전투 시뮬레이션 | 3가지 강화 × 8종의 아이템에서 총 12,312판이 모두 승리 또는 패배로 종료 |
| 렌더링 | 높이 432, 480, 540, 600마다 21개 상태를 렌더링해 총 84장 생성. 스킬 발동 전후 상단을 12회 픽셀 단위로 비교해 일치 |
| HTML | Chromium 터치·마우스 두 경로 통과. 터치에서 승리, 마우스에서 패배를 관찰하고 각각 재시작과 크기 변경 확인 |
| Unity C# 정적 컴파일 | 6000.7.1f1의 실제 참조 라이브러리, Roslyn, .NET Standard 2.1, C# 9로 8개 대상 통과. 경고는 오류로 처리 |
| Unity 직렬화와 자산 | GUID 43개, 씬과 프로젝트 YAML 12개, JSON·asmdef 9개, 내장 패키지 15개와 스프라이트·글자 영역 223개 검사 통과 |
| 미리보기 일치 여부 | HTML 안 15개 리소스 압축 해제, 설정·텍스처·영역표 대조, SDK 설정과 프로젝트 XML 파싱 통과 |
| iOS 사전 검사 | 셸 문법과 모의 명령을 사용한 Xcode·SDK 버전 조합 7개 통과 |
| Unity Test Runner | 새로 복제한 프로젝트에서 EditMode 실행을 시도했으나 유효한 Editor 라이선스가 없어 시작 단계에서 종료 코드 198. PlayMode도 미실행 |
| 네이티브 환경 | Android APK/AAB, iOS 내보내기, Xcode 27 컴파일·서명·Archive, 기기 테스트 및 TestFlight 업로드 미실행 |

## 공통 C# 테스트

```sh
dotnet run --project Tools/Checks -c Release
dotnet run --project Tools/Checks -c Release -- --trace
dotnet run --project Tools/Checks -c Release -- --simulate 256
```

- [규칙 테스트](../Assets/Starlit/Tests/Editor/RulesSpec.cs)는 고정 수치, 실제 보드 충돌과 압축, 2,048개 난수 보드의 셀 보존, 착지 지연과 자동 고정, 연속 삭제·두 줄·세 줄의 차이, 시간과 블록 수 제한, 아이템별 효과, 강화, 승패와 재시작을 검사합니다.
- 일반전에서 T가 가득 차도 퍼즐이 열리지 않는지, 정예전에만 스킬 보조가 있는지, 보스전에서 기다려도 수동 스킬이 유지되는지 검사합니다. 긴 프레임, 무입력, 무작위 연타와 전투 불능에 가까운 조건에서 온보딩 순서를 확인합니다.
- [화면 테스트](../Assets/Starlit/Tests/Editor/ViewSpec.cs)는 노치와 여백이 있는 좌표, 432~600 사이의 모든 정수 높이, 드래그·취소, 버튼 영역, 정지와 재시작을 다룹니다. 실제 아틀라스를 사용하는 `VerifyBattlePixels`는 아래 렌더링 검사와 Unity의 임포트 테스트에서도 호출됩니다.
- `--trace`에서 무입력으로 82.47초에 미니 보스가 등장합니다. [시점별 기록과 보조 규칙](BALANCE.md)을 참고하세요.

### 시뮬레이션 해석

[Simulation.cs](../Tools/Checks/Simulation.cs)는 강화 3종과 아이템 8종의 24가지 조합을 실행합니다. 강화는 선택창이 나타나고 2초 후에 고릅니다. 매 판 360초 안에 종료되는지, 온보딩을 빠짐없이 거쳤는지, 지정한 강화와 장비가 유지되는지 확인합니다.

| 입력 패턴 | 승리 / 실행 |
| --- | --- |
| 정예전 보조 후 보스전에서 스킬을 사용하지 않음 | 0 / 24 |
| 스킬 사용 후 무작위 열과 회전으로 배치 | 4,010 / 6,144 |
| 스킬 사용 후 현재 블록의 줄 삭제와 빈틈을 평가해 배치 | 6,144 / 6,144 |

이 실행에서 가장 늦은 보스 등장은 76.60초, 가장 긴 원정은 268.22초였습니다. 자동 배치 전략의 결과로 사람의 실제 승률을 추정할 수 없습니다. 장비 조합별 편차와 난이도는 모바일 플레이 테스트로 조정할 항목입니다.

## 자산과 화면

```sh
python3 -m pip install -r Tools/requirements.txt
python3 Tools/Art/make_atlas.py --check
python3 Tools/check_project.py
python3 Tools/visual_check.py
```

`Artifacts/<높이>`에 원본 PPM과 정수 3배 PNG가 만들어집니다. `charged`, `triple`, `bossboard`는 README와 같은 게임 화면입니다. `stored`는 일반 전투에서 충전을 보유한 상태이고 `skill`은 보스전에서 플레이어가 아직 스킬을 쓰지 않은 상태입니다.

## HTML 재생성과 브라우저 확인

이미 저장된 HTML을 실행하는 데는 빌드 도구가 필요 없습니다. 재생성하려면 Python 의존성 외에 [global.json](../Tools/Preview/global.json)과 일치하는 .NET SDK 8.0.428 및 WebAssembly 빌드 도구를 사용합니다. 최초 설치와 빌드에는 패키지 다운로드가 필요할 수 있습니다.

```sh
(cd Tools/Preview && dotnet workload install wasm-tools --skip-manifest-update)
python3 Tools/Preview/build.py
python3 Tools/check_project.py
```

[빌더](../Tools/Preview/build.py)는 `Core`와 `View`의 실제 소스를 컴파일하고 설정과 아틀라스, .NET 런타임의 라이선스 및 제3자 고지를 포함합니다. C# 소스를 고친 경우 `--skip-build`를 사용하지 마세요.

브라우저 자동 검사는 선택 사항입니다. Playwright 1.62.0과 로컬 Chromium을 사용했습니다.

```sh
python3 -m pip install playwright==1.62.0
python3 Tools/Preview/smoke.py --chromium /usr/bin/chromium
```

[브라우저 테스트](../Tools/Preview/smoke.py)는 393×852 터치 화면과 1180×760 데스크톱을 각각 검사하고 마지막에 400×915로 변경합니다. 브라우저 정책상 `file://` 직접 열기가 차단되어 오프라인 컨텍스트에서 첫 로컬 URL 요청에 저장된 HTML 바이트를 제공했습니다. HTTP 서버를 띄우지 않았고 다른 HTTP 요청이나 페이지 오류가 있으면 실패합니다. 모바일 Safari와 실제 파일 열기 동작은 기기 확인이 남아 있습니다.

## Unity와 플랫폼 확인

Editor 배포본의 `Data` 폴더가 있으면 [compile_unity.py](../Tools/compile_unity.py)로 아래 검사를 할 수 있습니다. 이 검사는 6.7 배포본의 2D 프로젝트 템플릿에 포함된 Input System과 Test Runner DLL을 사용합니다.

```sh
python3 Tools/compile_unity.py "$UNITY_HOME/Data"
bash -n Tools/Apple/check_ios.sh
python3 Tools/Apple/test_preflight.py
```

컴파일 대상은 Core, View, Android 정의 런타임, iOS 정의 런타임, Editor 정의 런타임, PlayMode 테스트, EditMode 테스트, Editor 도구입니다. 플랫폼 정의를 달리한 C# 컴파일로는 IL2CPP와 네이티브 링커, 실제 터치와 서명 결과를 확인할 수 없습니다. [iOS 사전 검사 테스트](../Tools/Apple/test_preflight.py)는 임시 디렉터리에 모의 `xcodebuild`와 `xcrun`을 만들어 잘못된 버전의 거부와 무서명 옵션 전달을 확인합니다.

활성화된 Unity에서 아래 명령을 실행할 수 있습니다. `UNITY`에는 Editor 실행 파일의 절대 경로를 지정하고, 동일 프로젝트를 연 다른 Editor는 먼저 종료합니다. 대상별 빌드 모듈과 식별자 값은 [README](../README.md)를 따릅니다.

```sh
mkdir -p Artifacts
"$UNITY" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform EditMode \
  -testResults "$PWD/Artifacts/edit.xml" -logFile "$PWD/Artifacts/edit.log"
"$UNITY" -batchmode -projectPath "$PWD" -runTests -testPlatform PlayMode \
  -testResults "$PWD/Artifacts/play.xml" -logFile "$PWD/Artifacts/play.log"
"$UNITY" -batchmode -quit -projectPath "$PWD" -buildTarget Android \
  -executeMethod Starlit.Build.MobileBuild.AndroidDevelopment -logFile "$PWD/Artifacts/android.log"
"$UNITY" -batchmode -quit -projectPath "$PWD" -buildTarget iOS \
  -executeMethod Starlit.Build.MobileBuild.ExportIOS -logFile "$PWD/Artifacts/ios.log"
```

### 실기 확인 목록

- [ ] Android ARM64와 iPhone에서 세로 고정, 카메라 컷아웃, 홈 인디케이터, 화면 가장자리의 화살표와 놓기 버튼 확인
- [ ] iPad에서 세로 여백, 백그라운드 복귀와 재개, 오디오 중단과 음소거 유지 확인
- [ ] 실제 기기에서 10번째 배치, 15초 경계, 터치 취소, 느린 낙하와 조작 반응, 메모리와 발열 측정
- [ ] 보스전의 게이지 보유와 수동 스킬, 강화 3종과 아이템 8종 조합의 난이도 점검
- [ ] Xcode 27 이상에서 기기용 Release 무서명 컴파일, 서명 후 기기 실행, Archive 검증, 배포 권한과 개인정보 문항 검토
