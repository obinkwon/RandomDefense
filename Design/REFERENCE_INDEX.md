# 참고 목록

기준 이미지, 파일 위치, 원본 문서를 모았다. 새 에셋은 항상 기준 이미지 옆에 놓고 맞춘다.

## 기준 이미지

| 기준 | 파일 또는 Canva 미디어 ID | 무엇을 맞추나 |
| --- | --- | --- |
| 검사 기본 | `Design/Preview/assets/units/unit_swordsman_idle.png` | 화풍 전체 (픽셀 밀도, 외곽선, 음영, 색감). 적 유닛 그리는 방식 |
| 기본 몸 템플릿 | `Design/Preview/assets/units/unit_base_body_right.png` (128×128을 2배로 키운 256×256) | 직업과 사람형 적의 몸 비율, 얼굴 |
| 기본 몸 (게임 임시) | `Assets/Art/Sprites/Units/placeholder_job.png` (56×86) | 위와 같은 그림을 자른 것 |
| 마나 결정 아이콘 | `Design/Preview/assets/ui/icon_crystal.png` | 아이콘 15개의 기준 |
| 소환 이펙트 | `fx_summon_portal_1~4.png` (특히 `_4`) | 공통 이펙트 크기·외곽선·명암·결. PixelLab 바탕 이미지 |
| 잔디 1 | `Design/Preview/assets/maps/map_grass_1.png` | 맵 타일 색·밝기·질감 |
| 공통 UI v5 | Canva `MAHb-dJs_H8` | UI 테두리, 버튼, 패널 |
| 맵 타일 v4 | Canva `MAHbz4fwMdk` | 맵 분위기 (시안 단계) |

관련 없는 이전 시안은 참고 이미지로 넣지 않는다.

## 미리보기 페이지 (`Design/Preview/`)

| 페이지 | 용도 |
| --- | --- |
| `common-ui.html` | 공통 UI: 아이콘 15개, 패널, 표시. 새 UI 그림은 여기 카드 추가 |
| `effect-frames.html` | 공통 이펙트 프레임. 새 이펙트 그림은 여기 카드 추가 |
| `effect-motion.html` | 이펙트 재생. 장 수나 시간이 바뀌면 고친다 |
| `boss-effect-frames.html`, `boss-effect-motion.html` | 보스 이펙트 |
| `map-tiles.html` | 타일 3×3 이음새 확인 |
| `combine-preview-portrait.html` | 세로형 화면 배치. 직업 얼굴은 `FACE`에 id 추가 |

## 파일 위치

| 에셋 | 미리보기 | 게임 |
| --- | --- | --- |
| 직업 | `Design/Preview/assets/units/unit_<id>_*.png` | `Assets/Art/Sprites/Units/<id>_*.png` |
| 적 | `Design/Preview/assets/units/enemy_<id>_*.png` | `Assets/Art/Sprites/Enemy/<id>_*.png` |
| 직업 얼굴 | `Design/Preview/assets/units/unit_<id>_face.png` | (게임은 idle에서 잘라 씀) |
| UI 아이콘 | `Design/Preview/assets/ui/icon_<대상>.png` | `Assets/Art/Sprites/UI/icon_<대상>.png` |
| 조합표 기호 | `Design/Preview/assets/ui/symbol_*.png` | `Assets/Art/Sprites/UI/symbol_lt.png`, `symbol_plus.png`, `symbol_question.png` |
| 둥근 버튼 | – | `Assets/Art/Sprites/UI/btn_<동작>.png` (테두리+아이콘 한 장) |
| 표시 | `Design/Preview/assets/ui/ui_unit_select.png`, `ui_boss_band.png` | `Assets/Art/Sprites/UI/unit_select.png`, `boss_band.png` |
| 이펙트 | `Design/Preview/assets/effects/fx_<이름>.png` | `Assets/Art/Sprites/Effects/fx_<이름>.png` |
| 바닥 타일·소품 | `Design/Preview/assets/maps/map_<이름>.png` | `Assets/Art/Sprites/Maps/Tiles/<이름>.png` |
| 무너진 탑 | – | `Assets/Art/Sprites/Maps/Objects/tower.png` |

- 게임 파일을 바꿀 때는 기존 파일을 덮어쓰고 `.meta`는 그대로 둔다. 새 파일은 같은 설정의 `.meta`를 새 GUID로 만든다.
- 미리보기 이름 `map_path_<방향>`은 게임에서 `path_*` 이름을 쓴다.

## 게임 데이터와 코드

| 파일 | 내용 |
| --- | --- |
| `Assets/Resources/EffectLibrary.asset` | 이펙트 장 목록. 장 수가 바뀌면 고친다. 보스 경고 띠도 여기서 가져온다 |
| `Assets/Data/Maps/DefaultMap.asset` | 어떤 타일을 어느 칸에 쓰는지. 타일을 추가·삭제하면 고친다 |
| `Assets/Scripts/UI/RecipeTablePanel.cs` | 등급 색, UI 텍스트 색, 조합표 얼굴 자르기(`Face`) |
| 메뉴 **RandomDefense > 맵 배치** | 타일을 바꾼 뒤 다시 실행하고 씬을 저장 |

## 맵 글자와 타일

| 글자 | 타일 |
| --- | --- |
| `.` | 잔디 `grass_1` (`grass_2~3`은 필요하면) |
| `=` | 길 11장 (`path_vertical`, `path_horizontal`, `path_corner`, `path_corner_sw/nw/ne`, `path_t`, `path_t_nes/esw/nsw`, `path_cross`) |
| `R` | 적 출발점 `rift` |
| `S`, `#` | 배치 받침 `pedestal_plain` (`#`은 놓을 수 없음, 0.55배 어둡게) |
| `T` | 나무 `tree` |
| `B` | 덤불 `bush` |
| `K` | 바위 `rocks` |
| `D` | 마른 나무 `dead_tree` |
| `C` | 마나 결정 `crystal` |
| `r`, `u` | 잔해 `rubble_1~2` |

## 원본 문서 (`Guide/`)

| 문서 | 이 폴더에서 정리한 곳 |
| --- | --- |
| `01_디자인_가이드.md` | DESIGN_GUIDE, COLOR_PALETTE, PIXEL_RULES §6~7 |
| `02_퍼블리싱_가이드.md` | PUBLISHING_GUIDE (세로형 HUD로 고침) |
| `03_에셋_제작_절차.md` | ASSET_WORKFLOW (예전 Canva·캔버스 방식 뺌) |
| `04_필요_아트_현황.md` | DESIGN_GUIDE §7 |
| `05_직업_유닛_UI_규칙.md` | STYLE_GUIDE §1, PIXEL_RULES §3 |
| `06_적_유닛_UI_규칙.md` | STYLE_GUIDE §2, PIXEL_RULES §3 |
| `07_카운터_아이콘_규칙.md` | STYLE_GUIDE §3, PIXEL_RULES §4 |
| `08_공통_이펙트_규칙.md` | STYLE_GUIDE §5, PIXEL_RULES §5 |
| `09_맵_타일_규칙.md` | STYLE_GUIDE §6, COLOR_PALETTE §6, PIXEL_RULES §8 |

제작 절차와 PixelLab 생성 횟수 규칙은 [ASSET_WORKFLOW](ASSET_WORKFLOW.md), Unity 적용은 [PUBLISHING_GUIDE](PUBLISHING_GUIDE.md), 잔디·길을 만든 자세한 과정은 `Guide/09` "잔디 1을 만든 방법", "길을 만든 방법"을 본다. 원본 아티팩트: [RandomDefense 필요 아트](https://claude.ai/artifact/BjDH88WM4psFhtp5toP6Kr) (지금은 `Guide/04`가 기준).
