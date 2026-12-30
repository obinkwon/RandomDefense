# 에셋 제작 절차

에셋 하나를 만들어 게임에 넣기까지의 순서다. 기준일 2026-12-08.

## 1. 전체 흐름

1. **할 일 확인**: [DESIGN_GUIDE §7 필요 아트 현황](DESIGN_GUIDE.md#7-필요-아트-현황)에서 만들 그림을 고른다.
2. **입력 확인**: 시트와 규칙을 읽는다 (§2).
3. **만들기**: PixelLab으로 처음 그림을 만들고, 간단한 수정은 픽셀을 직접 고친다 (§3).
4. **확인**: [STYLE_GUIDE](STYLE_GUIDE.md)와 [PIXEL_RULES](PIXEL_RULES.md) 기준과 각 규칙의 완성 전 확인 목록을 본다.
5. **미리보기에 넣기**: `Design/Preview/`에 넣고 확인을 받는다 (§4).
6. **게임에 넣기**: [PUBLISHING_GUIDE](PUBLISHING_GUIDE.md)대로 Unity에 넣는다.
7. **현황 고치기**: 필요 아트 현황의 상태를 "완료"로 바꾼다.

## 2. 입력 확인

| 에셋 | 먼저 볼 것 |
| --- | --- |
| 직업·적 | [직업 밸런스 시트](https://claude.ai/artifact/QNzGBGJyJkFYGCwtXKBQxu) '외형 이미지' 시트의 그 행 (얼굴·의상·무기)과 '공격/이동 이미지' 시트의 그 행 (직업 공격 방식·적 이동 방식, 대기 자세, 장면별 설명). 행이나 칸이 비어 있으면 만들기 전에 먼저 알린다 |
| 아이콘 | [STYLE_GUIDE §3](STYLE_GUIDE.md#3-아이콘) |
| 패널·표시 | [STYLE_GUIDE §4](STYLE_GUIDE.md#4-ui-패널과-표시) |
| 이펙트 (공통·보스·직업) | 밸런스 시트 '이펙트' 시트의 그 행 (발동 시점·표시 위치·연출 설명·크기·프레임 수·재생 방식(1회/지속)·주 색·메모)과 [STYLE_GUIDE §5](STYLE_GUIDE.md#5-공통-이펙트). 컨셉을 정하기 전에 연출 설명과 재생 방식을 먼저 맞춘다. 행이 비었거나, 칸끼리 어긋나거나(예: 연출은 "지속"인데 재생 방식은 "1회"), 받은 컨셉이 시트와 다르면 만들기 전에 먼저 묻는다 |
| 맵 타일 | [STYLE_GUIDE §6](STYLE_GUIDE.md#6-맵-타일) |

### 바탕(참고) 이미지

| 에셋 | 넣을 그림 |
| --- | --- |
| 직업 | 기본 몸 `unit_base_body_right.png` 한 장 (그 그림을 직접 고쳐서 시작). 검사는 예전 몸이라 4직업을 새 몸으로 맞출 때까지 넣지 않는다 |
| 사람형 적 | 기본 몸 `unit_base_body_right.png` (+ 화풍은 검사 `unit_swordsman_idle.png`) |
| 비사람형 적 | 검사 `unit_swordsman_idle.png` |
| 아이콘 | 마나 결정 `icon_crystal.png` |
| 이펙트 | 소환 차원문 `fx_summon_portal_4.png` |
| 맵 타일 | 잔디 1 `map_grass_1.png` + 앞에서 정한 타일 |

- 위치는 [REFERENCE_INDEX](REFERENCE_INDEX.md#기준-이미지).
- 관련 없는 이전 시안은 넣지 않는다 (그대로 베껴서 새 그림이 안 나온다).
- 직업 얼굴 표정·눈빛은 직업마다 따로 적지 않고 기본 몸 템플릿과 같게 한다.
- 직업은 **기본 몸에 옷을 입히고 자세만 바꾸는 방식**으로 만든다. 새로 그리는 생성 도구(`create_image_*`)는 쓰지 않고 `edit_image_pixen`으로 고친다.
  - 대기: 기본 몸 그림에 머리카락·모자·의상·무기만 입힌다. 프롬프트에 "Keep face shape, eyes, head size, body size and feet pixel-identical"을 넣는다.
  - 만들기 전에 자세표(무기 모양, 한 손·두 손, 장면별 무기 각도, 대기에 무기를 드는지)를 글로 먼저 확인받는다. 날 있는 무기는 베는 날이 적(화면 오른쪽)을 보게 한다.
  - 공격: 팔만 바꾼 빈 주먹 그림을 만든다. 프롬프트에 "Keep outfit, face, head size, body size and feet pixel-identical, change only the arms. Hands are empty, no tool"을 넣는다.
  - 무기는 PixelLab에 맡기지 않고, 직접 그린 무기를 각도만 바꿔 주먹에 붙인다 (장마다 같은 모양). 도구: `.claude/skills/rjd-game-art/scripts/` (`tool.ps1`, `img.ps1`, `finish.ps1`, 직업별 `jobs/*.json`).
  - 두 손 자세처럼 pixen이 두 번 못 그리면 더 돌리지 않는다. 한 장만 얻어 여러 장면에 재사용한다.
- `edit_image_pixen`에 256 그림 전체를 넣으면 캐릭터를 10~12px 크게 다시 그린다. 그래서 **캐릭터 둘레만 잘라서** 넣고(무기 움직일 자리는 남김, 예: 176×208), 결과를 같은 자리에 다시 붙인다.
  - 옷 입히기는 머리를 빼고 목 아래만 잘라 고친 뒤, 기본 몸 머리에 붙이고 머리색만 직접 바꾼다.
  - 붙인 뒤 머리 꼭대기·발바닥 높이·발 x 위치가 대기와 같은지 재고, 밀렸으면 그만큼 옮긴다.
  - 머리 줄(목 위)은 대기 그림의 픽셀로 되돌린다. 무기·팔이 겹치는 쪽은 남긴다.
- 대기 그림이 나오면 기본 몸과 나란히 놓고 얼굴형·눈·머리 크기·테두리를 본다. 눈이 커지거나 반사광이 생기면 기본 몸 눈으로 직접 바꾸고, 테두리가 얇으면 바깥 2px를 더 두른다. 머리 크기나 얼굴형이 달라졌으면 버리고 다시 만든다.

## 3. 만들기

### 원칙

- **새로 만들 때만 PixelLab**을 쓴다. 새 그림이나 크게 다시 그리는 그림은 모양이 단순해도 PixelLab으로 만든다.
- **간단한 수정은 직접** 한다. 눈, 색, 발 높이, 장식 위치, 아이콘 모양·외곽선·크기, 색 줄이기, 색표 맞추기, 흐릿한 픽셀 지우기, 중심·이음새 맞추기. 그림 자체를 손으로 새로 그리지는 않는다.
- **하나씩 만든다.** 한 장에 여러 개를 모아 만들지 않는다. 캔버스 가운데에 하나만 둔다.
- **처음부터 정한 크기로** 만든다 ([PIXEL_RULES §2](PIXEL_RULES.md#2-규격-표)). 큰 그림을 줄이지 않는다.
- 직업·적·이펙트·소품은 **투명 배경**으로 만든다. 바닥 타일은 칸을 꽉 채운다.
- 프롬프트에는 [금지 규칙](DESIGN_GUIDE.md#5-금지-규칙)을 붙인다.

### 에셋별 순서

| 에셋 | 순서 |
| --- | --- |
| 직업 | 기본 몸 → (옷 입히기) 기본(idle) → (자세 바꾸기) 공격 1 → 2 → 3 → 4(타격) → 5 → 6. 바로 앞 장을 고쳐서 다음 장을 만든다. 장마다 얼굴·눈·머리 크기가 대기와 같은지 본다 |
| 적 | 기본 → 이동 1 → 2 → 3 → 4. 4에서 1로 이어지는지 본다 |
| 아이콘 | 마나 결정을 기준으로 하나씩 |
| 이펙트 | 3장(가장 센 장)을 먼저 → 나머지 장을 맞춘다 |
| 맵 | 잔디 1 기준 → 길 직선 → 나머지 길 → 받침 → 소품 → 탑 |

### PixelLab 생성 횟수 아끼기

1. **가장 싼 도구부터.** 그림 한 장 수정은 `edit_image_pixen`(1회)을 먼저 쓴다. 결과가 나쁠 때만 `edit_image`(10회 이상)를 쓰고 이유를 알린다.
2. Pixen에 넣는 그림은 한 변 256px 이하, 가로·세로 4의 배수. 안 맞으면 투명 여백을 붙이고 크기는 바꾸지 않는다.
3. **한 번에 5회 이상 드는 생성은 먼저 물어본다.** 예상 횟수를 알리고 허락을 받는다.
4. **한 장씩 확인한다.** 첫 결과를 보고 다음 장을 만든다. 같은 요청을 한꺼번에 보내지 않는다.
5. **끝나면 알린다.** 쓴 횟수, 버린 횟수, 남은 횟수.

### 도구별 메모

| 도구 | 쓸 곳 | 주의 |
| --- | --- | --- |
| `create_tiles_pro` | 바닥 타일 (128×128, `top-down`, `outline_mode: segmentation`) | 이어지는 세트 기능(`tile_feature: tileset`)은 96px까지만 |
| `create_image_pixen` | 일반 그림 | 끝과 끝이 이어지지 않아 바닥 타일에는 안 씀 |
| `edit_image_pixen` | 한 장 수정 (1회) | 수정 뒤 가장자리에 띠가 생길 수 있어 타일은 다시 3×3으로 본다 |

- PixelLab 결과는 색이 흐릴 수 있다. 받은 뒤 [COLOR_PALETTE](COLOR_PALETTE.md) 색표에 맞춘다.
- AI 픽셀아트는 격자가 정확하지 않을 수 있다. 픽셀 크기가 고른지, 반투명 픽셀이 없는지 확인한다.

## 4. 미리보기에 넣기

| 에셋 | 파일 | 카드를 추가할 페이지 |
| --- | --- | --- |
| 직업 | `Design/Preview/assets/units/unit_<id>_*.png`, 얼굴 `unit_<id>_face.png` | `unit-<id>.html`, `unit-motion.html`, `combine-preview-portrait.html`의 `FACE` |
| 적 | `Design/Preview/assets/units/enemy_<id>_*.png` | `enemy-<id>.html`, `enemy-motion.html` |
| UI | `Design/Preview/assets/ui/` | `common-ui.html` |
| 공통 이펙트 | `Design/Preview/assets/effects/fx_<이름>.png` | `effect-frames.html`, `effect-motion.html` |
| 보스 이펙트 | `Design/Preview/assets/effects/fx_<보스>_<이름>.png` | `boss-effect-frames.html`, `boss-effect-motion.html` |
| 직업 특수공격 이펙트 | `Design/Preview/assets/effects/fx_<직업>_<이름>.png`, 아이콘 `ui/icon_skill_<이름>.png` | 이펙트와 스킬 아이콘은 같은 작업에서 한 세트로 만든다 (이펙트가 없는 특수공격도 아이콘은 만듦). 그 직업 보드 `unit-<id>.html`에 카드 추가(좌우 반전 제외 `data-noflip`), `job-skill-motion.html`, 정보 창은 `combine-preview-portrait.html`(`PJOB`에 직업 줄과 `sk` 아이콘·이름·설명 — 설명은 밸런스 시트 '특수공격 설명' 문구 그대로, 오른쪽 아래 네모 칸에 스킬 아이콘, 누르면 자세한 설명), 아이콘은 `common-ui.html`. 적에게 붙는 효과(디버프)는 처음 걸릴 때 적 몸에 4장만 (적 위에 따로 아이콘 표시 없음, 다시 맞으면 시간만 새로). 버프 직업이 주는 효과는 정보 창 오른쪽 아래에 걸쳐 붙는 칸으로 보인다 |
| 맵 | `Design/Preview/assets/maps/map_<이름>.png` | `map-tiles.html` (3×3 이음새) |

- 새 UI 그림은 `common-ui.html`, 새 이펙트 그림은 `effect-frames.html`에도 카드를 추가한다.
- 파일 이름 규칙은 `Design/Preview/README.md` "이미지 파일 이름"을 따른다. `_left`는 좌우 반전본, `_game`은 게임 파일 복사본이다.
- 미리보기는 로컬 서버로 연다 (`python -m http.server 8765 --directory Design/Preview`).
- 화면 배치는 세로형(`combine-preview-portrait.html`)만 고친다.

## 5. 저장 위치 요약

| 에셋 | 미리보기 | 게임 |
| --- | --- | --- |
| 직업 | `Design/Preview/assets/units/` | `Assets/Art/Sprites/Units/` |
| 적 | `Design/Preview/assets/units/` | `Assets/Art/Sprites/Enemy/` |
| UI·아이콘 | `Design/Preview/assets/ui/` | `Assets/Art/Sprites/UI/` |
| 이펙트 | `Design/Preview/assets/effects/` | `Assets/Art/Sprites/Effects/` |
| 맵 | `Design/Preview/assets/maps/` | `Assets/Art/Sprites/Maps/Tiles/`, `Maps/Objects/` |
| 타이틀 | – | `Assets/Art/Sprites/Title/` |

## 6. 맵 타일을 만든 방법

바닥 타일은 잔디 1, 길은 길 방법을 따른다.

### 잔디 1

| 단계 | 한 일 | 생성 |
| --- | --- | --- |
| 1 | `create_tiles_pro`로 128×128 잔디 후보 6장 (`top-down`, `outline_mode: segmentation`, 16색 이하). 6장 모두 이음새 없이 이어졌다 | 15회 |
| 2 | 후보 5를 골라 무늬는 두고 색만 잔디 6색으로 바꿈 | 없음 |
| 3 | `edit_image_pixen`으로 "짧은 풀잎을 고르게 더 넣어 줘". 2장 중 이음새가 맞는 1장을 고름 | 1회 |
| 4 | 수정본의 색을 다시 6색에 맞춤 | 없음 |

### 길

| 단계 | 한 일 | 생성 |
| --- | --- | --- |
| 1 | `create_tiles_pro`에 잔디 1을 `style_images`로 넣어 돌 바닥 후보 6장. 돌마다 밝은 면, 그림자, 어두운 틈으로 입체감 (처음 만든 평평한 돌은 잔디와 구별이 안 돼서 다시 만듦) | 15회 (+15회) |
| 2 | 잔디 1과 둥근 돌을 길의 폭대로 합쳐 직선을 만들고, `edit_image_pixen`으로 양쪽에 경계석 | 1회 (+시험 2회) |
| 3 | 직선과 가로 직선을 조각내 모서리, T자, 십자를 조립 | 없음 |
| 4 | 3장을 `edit_image_pixen`으로 다듬어 돌 이음매와 경계석 모서리를 고침 | 3회 |
| 5 | 다듬은 그림에서 돌 바닥 안쪽만 쓰고, 칸 테두리 4줄, 길 밖 잔디, 막힌 쪽 경계석은 조립본으로 되돌림. 색은 길 16색에 맞춤 (PixelLab이 막힌 쪽에 길을 더 그리거나 경계석을 지우는 일이 있음) | 없음 |
| 6 | 방향별 11장으로 나눔. 열린 쪽 칸 끝 24줄은 직선을 그대로, 가운데는 5를 돌려 돌 틈을 따라 이어 붙임. 열린 쪽 안의 경계석 조각은 옆 돌로 메우고 경계석 그림자를 모두 같게 | 없음 (직접 수정) |
