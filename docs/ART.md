# 픽셀아트와 소리

노을 숲길, 여우 솔비, 가시뿔, 가시 짐승과 나방, 여덟 아이템은 이 프로젝트의 정수 좌표 드로잉 코드로 만든 원본입니다. 사용할 수 있는 픽셀아트 전용 무료 스킬이나 플러그인을 찾지 못해 스크립트로 제작했습니다. 외부 게임 이미지와 폰트 파일, 유료 에셋을 포함하지 않습니다.

## 생성 과정

저장소 루트에서 Python 3와 [도구 의존성](../Tools/requirements.txt)을 사용합니다. 결과물은 저장소에 포함되어 있어 Unity 재생 때 Python은 필요 없습니다.

```sh
python3 -m pip install -r Tools/requirements.txt
python3 Tools/Art/make_atlas.py
python3 Tools/Art/make_atlas.py --check
```

| 소스 | 그리는 내용 |
| --- | --- |
| [pixels.py](../Tools/Art/pixels.py) | 점, 선, 타원, 다각형과 색 혼합 |
| [world.py](../Tools/Art/world.py) | 노을과 산맥, 수목, 석교. 뒷배경과 발판을 따로 배치해 짧은 화면에서도 해와 전투가 함께 보임 |
| [actors.py](../Tools/Art/actors.py) | 솔비의 대기·공격 동작, 적·보스의 동작, 앱 아이콘 |
| [emblems.py](../Tools/Art/emblems.py) | T와 8개 스킬의 고유 도안 |
| [glyphs.py](../Tools/Art/glyphs.py) | 한글 자모를 조합한 글자와 영문, 숫자, 기호 |
| [make_atlas.py](../Tools/Art/make_atlas.py) | 텍스처와 좌표표 생성, 재생성 결과 비교 |

[Atlas.png](../Assets/Starlit/Resources/Atlas.png)는 512×512 RGBA 이미지입니다. [AtlasMap.txt](../Assets/Starlit/Resources/AtlasMap.txt)는 왼쪽 위를 원점으로 이름과 x, y, 가로, 세로를 기록합니다. 렌더러가 이 표를 사용하므로 Unity의 Sprite Editor에서 수동으로 자를 필요가 없습니다. [AppIcon.png](../Assets/Starlit/AppIcon.png)는 알파가 없는 1024×1024 RGB 이미지입니다.

### Unity 임포트

| 항목 | Atlas.png 설정 |
| --- | --- |
| Texture Type | Default, 2D |
| Filter Mode | **Point (no filter)** |
| Wrap Mode | Clamp |
| Read/Write | Enabled |
| Generate Mip Maps | Off |
| Max Size | 512 |
| Non Power of 2 | None |
| Format | RGBA 32 bit |
| Compression | None, Crunch 끔 |
| Alpha | 원본 알파 사용, Alpha Is Transparency 끔 |

[임포트 설정 파일](../Assets/Starlit/Resources/Atlas.png.meta)을 함께 커밋합니다. CPU에서 원본 RGBA 바이트를 읽으므로 모바일 플랫폼별 압축 오버라이드를 켜지 마세요. [StarlitGame](../Assets/Starlit/Runtime/StarlitGame.cs)의 출력 텍스처도 Point와 Clamp를 사용합니다. 앱 아이콘은 [별도 설정](../Assets/Starlit/AppIcon.png.meta)으로 최대 1024를 유지합니다.

게임 문구가 바뀌면 `make_atlas.py`가 `View`의 C# 문자열과 `Balance.json`에서 필요한 한글을 다시 수집합니다. 신규 기호는 `glyphs.py`의 도안을 확인하세요. 새 그림과 좌표표를 만든 뒤 미리보기도 `python3 Tools/Preview/build.py`로 다시 패키징합니다. `python3 Tools/check_project.py`가 영역 겹침과 경계, 빈 그림, 한글 누락, 미리보기와의 불일치를 확인합니다.

## 효과음

[Chimes.cs](../Assets/Starlit/View/Chimes.cs)는 22,050Hz 모노 파형을 합성합니다. 공격과 피격, T 획득, 착지, 한 줄과 세 줄 삭제, 발동, 보스전과 승패가 서로 다른 신호를 냅니다. 소리는 일시 정지 메뉴에서 켜거나 끕니다. 브라우저는 첫 사용자 입력 후에 오디오 출력을 시작합니다.
