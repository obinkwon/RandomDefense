# 퍼블리싱 가이드 (Unity 적용)

완성된 그림을 Unity 6.5 프로젝트에 넣고 화면에 조립하는 규칙이다. 값은 임포트 설정과 에디터 스크립트(`Assets/Scripts/Editor/`)에서 읽었다. 기준일 2026-12-08.

## 1. 폴더 구조

```
Assets/
  Art/Sprites/
    Units/                 직업 캐릭터 프레임
    Enemy/                 적 캐릭터 프레임
    Maps/Tiles/            맵 타일
    Maps/Objects/          맵 위 오브젝트 (tower)
    UI/                    버튼, 카운터, 패널, 기호, 표시
    Effects/               이펙트 프레임, 사거리
    Title/                 타이틀 배경, 로고
  Prefabs/UI/              UI 프리팹 (UiPrefabBuilder가 생성)
  Fonts/                   NotoSansKR + TMP SDF 에셋
  Resources/               EffectLibrary.asset
  Data/Maps/               DefaultMap.asset
  Scripts/Editor/          HudSetup, MapSetup, TitleSetup, UiPrefabBuilder, AppIconSetup
```

- 게임에 쓰는 결과물만 `Assets/Art/Sprites/`에 둔다. 시안은 `Design/Preview/`에 둔다.
- 새 분류가 생기면 `Sprites/` 아래에 폴더를 만들고 이 표에 추가한다.

## 2. 파일 이름

모두 소문자 + 밑줄(snake_case), `.png`.

| 종류 | 규칙 | 예 |
| --- | --- | --- |
| 직업 | `<id>_idle`, `<id>_attack1`~`4` | `archer_attack2.png` |
| 적 | `<id>_idle`, `<id>_move1`~`4` | `slime_move3.png` |
| 맵 타일 | `<이름>`, 변형은 `_1`, `_2` | `grass_1.png`, `path_corner.png` |
| 둥근 버튼 | `btn_<기능>` | `btn_pause.png`, `btn_normal_speed.png` |
| 아이콘 (32×32) | `icon_<대상>` | `icon_barrier.png`, `icon_summon.png` |
| 카운터 패널 | `counter_panel` | |
| 패널 | `panel_<모양>` | `panel_wide.png` |
| 9분할 틀 | `frame_<용도>` | `frame_panel.png` |
| 기호 | `symbol_<이름>` | `symbol_plus.png`, `symbol_lt.png` |
| 이펙트 | `fx_<상황>_<세부>_<1~4>` | `fx_combine_pick_1.png` |

- `<id>`는 밸런스 시트와 `Assets/Data/Jobs`의 id와 똑같이 쓴다. 다르면 소환에 나오지 않는다.
- 프리팹 이름은 PascalCase: `btn_normal_speed` → `Button_NormalSpeed`, `icon_barrier` → `Counter_Barrier`, `panel_wide` → `Panel_Wide`.
- 카운터 영어 이름: 마나 결정 `crystal`, 결계 `barrier`, 스테이지 `stage`, 시간 `time`, 몬스터 `monster`. 미리보기의 `icon_wave`는 게임에서 `icon_stage`(`Counter_Stage`)다.
- 미리보기 이름과 게임 이름이 다른 것: `symbol_chevron_left` → `symbol_lt`, `ui_unit_select` → `unit_select`, `ui_boss_band` → `boss_band`, `map_path_<방향>` → `path_*`, `unit_<id>_*` → `<id>_*`.

## 3. 텍스처 임포트 설정

| 항목 | 값 | 이유 |
| --- | --- | --- |
| Texture Type | Sprite (2D and UI) | |
| Sprite Mode | Single | |
| Filter Mode | **Point (no filter)** | 픽셀이 흐려지지 않게 |
| Compression | **None** | 픽셀 경계가 뭉개지지 않게 |
| Generate Mip Maps | 끔 | |
| Max Size | 2048 | |

### 분류별 PPU와 피벗

| 분류 | PPU | 피벗 |
| --- | --- | --- |
| 직업 | 109 | 발밑 (0.5, 0.0465) |
| 적 | 109 | 발밑. 세로 값은 적마다 다름 (아래) |
| 맵 타일 | 128 | 가운데 |
| 높은 소품 (128×192) | 128 | 아래에서 32px 위 가운데 |
| 받침 앞면 | 128 | 위 가운데 |
| 무너진 탑 (149×199) | 74.5 | 왼쪽 아래 (0, 0) |
| UI | 100 | 가운데 |
| 이펙트 (128×128: 소환, 판매, 적 처치, 조합 재료 선택) | 109 | 가운데. 조합 재료 선택은 (0.5, 0.289) |
| 이펙트 (192×192: 조합, 히든 조합) | 163.5 | 가운데 |
| 보스 이펙트: 고블린 족장 분노 시작 (128×128을 1.5배로) | 72.667 | 아래 가운데 (0.5, 0). 발밑에서 16px 위, 몸 뒤(정렬 -1) |
| 보스 이펙트: 고블린 족장 흙먼지 (64×64) | 109 | 아래 가운데 (0.5, 0). 발 뒤로 52px, 몸 뒤(정렬 -1), 왼쪽으로 가면 좌우 반전 |
| 보스 이펙트: 슬라임 킹 분열 (96×96) | 109 | 아래 가운데 (0.5, 0). 가는 쪽 앞 발밑에서 24px, 한 장 0.12초. 4번째 장에서 그 자리에 작은 슬라임 (`EnemyData` split 값, 체력은 직전 스테이지 일반 적). 보스가 죽으면 이펙트 지움 |
| 직업 특수공격: 농부 풍작 (32×32) | 109 | 아래 가운데 (0.5, 0). 스테이지가 바뀔 때 농부 발밑에서 90.5px 위, 0.15·0.15·0.15·0.3초. 글씨·숫자는 띄우지 않음 (2026-12-11 뺌) |
| 직업 특수공격: 사업가 이자 (32×32) | 109 | 농부 풍작과 같음. 아래 가운데 (0.5, 0). 스테이지가 끝날 때(다음 스테이지 시작 순간) 사업가 발밑에서 90.5px 위, 0.15·0.15·0.15·0.3초, 마나 결정 +1. 글씨·숫자는 띄우지 않음 |
| 직업 특수공격: 광부 곡괭이 깨기 (32×32) | 109 | 가운데. 처음 걸릴 때만 적 몸 가운데, 한 장 0.1초. 걸려 있는 동안 다시 맞으면 3초만 새로 시작 (물리 피해 +20%는 쌓이지 않음) |
| 직업 특수공격: 과학자 부식 (32×32) | 109 | 가운데. 곡괭이 깨기와 같은 방식 (처음 걸릴 때만 적 몸 가운데, 한 장 0.1초, 다시 맞으면 3초만 새로 시작, 마법 피해 +20%는 쌓이지 않음) |
| 직업 특수공격: 곤충학자 채집망 (32×32) | 109 | 가운데. 곡괭이 깨기와 같은 방식 (처음 걸릴 때만 적 몸 가운데, 한 장 0.1초, 다시 맞으면 2초만 새로 시작). 이동속도 -30% |
| 직업 특수공격: 경호원 집중 경호 (128×128) | 109 | 가운데 = 발밑, 몸 뒤(정렬 -1). 놓이자마자 한 번, 그 뒤 10초마다, 한 장 0.1초. 고리가 가장 클 때(3번째 장 폭 124px) 지름이 3칸(둘레 1.5칸 × 2)이 되게 약 2.64배 |
| 스킬 아이콘 `icon_skill_<이름>` (32×32, `UI/`) | 100 | 가운데. `JobData.skillIcon`. 정보 창 특수공격 칸 51px, 자세히 창 머리줄 51px |
| 유닛 선택 표시 (128×128) | 109 | 가운데 |
| 사거리 (256×256) | 128 | 가운데 |

- 원본에서 여백만 자르고 크기는 줄이지 않는다.
- 같은 캐릭터의 모든 프레임은 피벗을 같게 맞춘다. 새 적은 발바닥에서 4px 위.

| 적 | 기본 피벗 y | 이동 피벗 y |
| --- | --- | --- |
| 슬라임 | 0.0741 | 0.0571 |
| 고블린 | 0.0526 | 0.0649 |
| 슬라임 킹 | 0.0417 | 0.0336 |
| 고블린 족장 | 0.027 | 0.027 |

- 이펙트 PPU는 화면에 보일 크기에 맞춰 정한다. 새 이펙트를 넣으면 이 표에 적는다. 그림 크기를 바꾸면 PPU도 같이 바꾼다.
- 기존 파일은 덮어쓰고 `.meta`는 그대로 둔다. 새 파일은 같은 설정의 `.meta`를 새 GUID로 만든다.

## 4. 9-slice 패널

Sprite Editor에서 Border를 넣는다. `counter_panel`, `button_frame`, `frame_panel`은 Image Type **Tiled**(변을 반복), 나머지는 **Sliced**.

| 스프라이트 | 크기 | Border (L, B, R, T) |
| --- | --- | --- |
| `counter_panel` | 64×48 | 15, 15, 15, 15 |
| `button_frame` | 64×48 | 13, 13, 13, 13 |
| `frame_panel` | 64×48 | 13, 13, 13, 13 |
| `boss_name_banner` | 64×36 | 24, 0, 24, 0 |
| `panel_wide` | 400×172 | 42, 42, 42, 42 |
| `panel_long` | 396×106 | 47, 47, 47, 47 |
| `panel_steel` | 398×196 | 40, 40, 40, 40 |

- 모서리 장식이 Border 안에 들어가야 늘려도 찌그러지지 않는다.
- 그림 한 칸을 화면에서 몇 px로 그릴지는 `pixelsPerUnitMultiplier = 1 / 배율`로 정한다.

| 쓰는 곳 | 배율 |
| --- | --- |
| 기본 (위 카운터, 조합표·결과·설정 창) | 3.2 |
| 아래 카운터 (높이가 낮음) | 2.56 |
| 조합표 탭 | 2.7 |
| 조합표 카드, 재료 칩 | 1.6 |
| 보스 이름 배너 | 6.4 (타이틀 8) |

## 5. 프리팹 만들기

UI 프리팹은 손으로 만들지 않고 메뉴로 만든다. 손으로 고치면 다음 실행 때 덮어써진다.

1. 스프라이트를 `Assets/Art/Sprites/UI/`에 넣고 3, 4절 설정을 적용한다.
2. 새 버튼·카운터·패널이면 `UiPrefabBuilder.cs`의 이름 목록에 추가한다.
3. 메뉴 **RandomDefense › HUD 배치**를 실행한다. 프리팹을 새로 만든 뒤 HUD를 깐다. 씬을 저장한다.

| `UiPrefabBuilder`가 만드는 것 | 구성 |
| --- | --- |
| 둥근 버튼 (`play`, `pause`, `fast`, `normal_speed`, `settings`, `close`) | Image + Button, Preserve Aspect |
| 카운터 (`crystal`, `barrier`, `stage`, `time`, `monster`) | `counter_panel`(Tiled, 3.2배) + 왼쪽 `Icon` + 오른쪽 TMP `Value` |
| 돌 버튼 | `button_frame` 위에 글자 또는 아이콘+글자. 높이 102, 글자 32 |
| 패널 (`panel_wide`, `panel_long`, `panel_steel`) | Image Type Sliced |

32×32 아이콘은 칸에 맞춰 키운다. Point 필터라 픽셀이 뭉개지지 않는다.

## 6. HUD 배치 (세로형)

메뉴 **RandomDefense › HUD 배치**(`HudSetup.cs`)로 `InGame` 씬에 깐다. 타이틀은 **RandomDefense › 타이틀 씬 만들기**(`TitleSetup.cs`), 맵은 **RandomDefense › 맵 배치**(`MapSetup.cs`).

### Canvas Scaler

| 항목 | 값 |
| --- | --- |
| UI Scale Mode | Scale With Screen Size |
| Reference Resolution | **720×1560 (세로)** |
| Screen Match Mode | Expand (기준 크기가 화면 안에 다 들어감) |

- 기준은 `Design/Preview/combine-preview-portrait.html`(450×975)이다. **미리보기 px × 1.6 = 게임 px.** 맵 한 칸은 미리보기 90px = 게임 144px.
- 배치를 바꿀 때는 미리보기를 먼저 고치고, 같은 값에 1.6을 곱해 `HudSetup.cs`에 넣는다.

### 안전 영역 (노치·펀치홀·홈 바)

- HUD는 `SafeArea`가 `Screen.safeArea` 안에 맞춘다. 위 표의 위치는 화면 끝이 아니라 **안전 영역 끝** 기준이다.
- 카메라(`CameraFit`)도 안전 영역에 맞춘다: 안전 영역 폭 = 맵 5칸, 안전 영역 위쪽 끝 = 미리보기 화면 위쪽 끝. 그래서 HUD와 필드가 미리보기처럼 겹친다.
- 안전 영역 밖에는 필드 잔디가 보인다. 맵 배치가 맵 둘레에 사방 4칸 잔디를 더 깐다 (`MapSetup.GrassMargin`).
- 화면 전체를 덮어야 하는 칸(결과·일시정지·설정의 어둡게 가리기, 보스 등장 연출)은 `SafeAreaBleed`로 안전 영역 밖까지 늘린다.
- 홈 화면: 배경 그림과 처음 검은 화면은 화면 전체를 채운다. 로고와 버튼만 안전 영역 안에 둔다(`SafeArea` 묶음). 그래서 노치·홈 바 자리에도 하늘·땅 배경이 보이고, 로고는 노치만큼 내려오며 버튼은 홈 바 위로 올라간다.

### 지금 배치

| 요소 | 앵커 | 위치 | 크기 |
| --- | --- | --- | --- |
| 위 카운터 (결계·스테이지·시간) | 왼쪽 위 | x 13부터 198 간격, y -10 | 190×100 |
| `<` 메뉴 버튼 | 오른쪽 위 | x -13, y -10 | 100 |
| 펼친 메뉴 (설정·배속·일시정지) | 오른쪽 위 | `<` 아래 y -120부터 110 간격 | 100 |
| 직업 정보 | 위쪽 한 줄 | 직업을 고르면 위 카운터 자리를 덮음. 왼쪽: 대기 그림 칸 141×154 (모든 직업 같은 배율 1.725 = 미리보기 256 그림을 138px, 발을 칸 아래에, 몸 가운데를 칸 가운데에) 아래 이름(32, 길면 줄임). 가운데 세 줄: 등급 80 · 역할 147 · 공격 타입(물리/마법) 80 고정 폭 이름표, 오른쪽 끝에 판매 가격 / 피해량 · 공격속도 · 사거리 칸(162 · 187 · 118 고정, 이름표 + 숫자, 늘거나 준 값은 숫자 아래 초록·빨강) / 특수공격 칸 64×64 (스킬 아이콘 51, 없으면 이름 첫 글자, 특수공격 없으면 빈자리). 칸을 누르면 창 오른쪽 아래에서 13 아래에 특수공격 자세히(폭 480). 받은 버프▲ 칸(64×64, 오른쪽에서 106, 자리 고정, 받은 게 없으면 숨김)을 누르면 받은 것 목록(이름 왼쪽 · 값 오른쪽). 디버프▼ 칸은 아군에게 거는 디버프가 없어 아직 없음 | 폭 꽉 참 × 282 |
| 조합표 버튼 | 아래 줄 왼쪽 끝 | 바닥에서 130~230 | 100 |
| 아래 카운터 (마나 결정·몬스터) | 아래 줄 오른쪽 끝 | 몬스터 0, 마나 결정 -250 | 240×77 |
| 버튼 줄 (조합·판매·이동·취소) | 아래 | 바닥에서 10~120, 간격 10 | 폭 160 |
| 안내 글자 | 화면 가운데 | | 680×60 |

- 좌우 여백 13, 위 여백 10. 버튼 간격 10.
- 버튼 줄은 직업을 골랐을 때만 켠다.
- 눌리는 요소는 기준 해상도에서 77px 이상.

## 7. 글자 (TextMesh Pro)

| 항목 | 값 |
| --- | --- |
| 폰트 | Noto Sans KR Regular (`Assets/Fonts/NotoSansKR-Regular SDF.asset`) |
| 기본 색 | `#F3E6D0` |
| 외곽선 | `#1D140D`, 두께 0.2 |
| 크기 | 카운터·안내 29, 버튼 줄 26, 돌 버튼 32, 조합표 탭 26, 보스 이름 48 |

- 그림 안에 글자를 넣지 않는다. 버튼 라벨, 숫자, 보스 이름은 모두 TMP로 올린다.
- 새 글자가 SDF 아틀라스에 없으면 TMP Font Asset Creator로 다시 굽는다.

## 8. 상태 표현

| 상태 | 방법 |
| --- | --- |
| 조합 불가 (고른 직업 2개 미만) | 조합 버튼 CanvasGroup alpha 0.6 |
| 조합표 열림 | 조합표 버튼 Image.color (1, 0.85, 0.4) |
| 조합표 탭 꺼짐 | 탭 틀 Image.color (0.75, 0.75, 0.75) |
| 이동 모드 | 외곽선 `#2F7DE0` |

## 9. 메뉴 다시 실행

에디터 스크립트를 고치거나 그림을 바꾸면 해당 메뉴를 다시 실행하고 씬을 저장한다.

| 바꾼 것 | 실행할 메뉴 |
| --- | --- |
| UI 그림, `HudSetup.cs`, `UiPrefabBuilder.cs` | RandomDefense › HUD 배치 |
| 맵 타일, `DefaultMap.asset`, `MapSetup.cs` | RandomDefense › 맵 배치 |
| 타이틀 그림, `TitleSetup.cs` | RandomDefense › 타이틀 씬 만들기 |
| 앱 아이콘 | RandomDefense › 앱 아이콘 적용 |
| 이펙트 장 수 | `Assets/Resources/EffectLibrary.asset` 수정 |

## 10. 넣기 전 확인

- [ ] 배경이 투명하다 (바닥 타일 제외)
- [ ] Filter Mode Point, Compression None
- [ ] PPU와 피벗이 3절 표와 같다
- [ ] 같은 캐릭터의 프레임끼리 크기와 피벗이 같다
- [ ] 9-slice 패널에 Border를 넣었다
- [ ] 파일 이름이 규칙과 id에 맞다
- [ ] 메뉴를 다시 실행하고 씬을 저장했다
- [ ] 필요 아트 현황의 상태를 바꿨다
