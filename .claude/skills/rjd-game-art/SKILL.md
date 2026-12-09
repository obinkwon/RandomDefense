---
name: "rjd-game-art"
description: "랜덤직업디펜스(RandomDefense)의 직업·적 스프라이트, 이펙트, 맵 타일, UI 아이콘·패널을 만들 때 프로젝트 Design/ 폴더 규칙대로 PixelLab으로 생성·직접 수정하고 Design/Preview 미리보기에 넣는다."
---

# 랜덤직업디펜스 게임 아트 제작

기준은 프로젝트의 **`Design/` 폴더**다. 작업 전에 필요한 문서를 읽고, 문서와 이 스킬이 다르면 문서를 따른다.

| 문서 | 볼 때 |
| --- | --- |
| `Design/DESIGN_GUIDE.md` | 항상. 원칙, 금지 규칙, 필요 아트 현황(§7) |
| `Design/STYLE_GUIDE.md` | 만들 에셋 종류의 절 (직업 §1, 적 §2, 아이콘 §3, 패널·표시 §4, 이펙트 §5, 맵 §6), 완성 전 확인 §7 |
| `Design/COLOR_PALETTE.md` | 색 값 |
| `Design/PIXEL_RULES.md` | 캔버스 크기, PPU, 피벗 |
| `Design/ASSET_WORKFLOW.md` | 만드는 순서, PixelLab 횟수 규칙, 미리보기 넣는 곳 |
| `Design/PUBLISHING_GUIDE.md` | 게임(`Assets/`)에 넣을 때 |
| `Design/REFERENCE_INDEX.md` | 기준 이미지, 파일 위치 |

## 1. 입력 확인

- 직업·적: 밸런스 시트(https://claude.ai/artifact/QNzGBGJyJkFYGCwtXKBQxu)의 '이미지' 시트에서 그 행(얼굴·의상·무기·공격 방식/이동 방식·이펙트)을 먼저 본다. 행이나 칸이 비어 있으면 만들기 전에 사용자에게 먼저 알린다.
- 무엇이 필요한지는 `Design/DESIGN_GUIDE.md` §7 필요 아트 현황을 본다.

## 2. 바탕(참고) 이미지

| 에셋 | 넣을 그림 (`Design/Preview/assets/`) |
| --- | --- |
| 직업 | `units/unit_base_body_right.png` 한 장. 이 그림을 바로 고쳐서 시작한다 (검사는 예전 몸이라 4직업을 다시 맞출 때까지 넣지 않음) |
| 사람형 적 | `units/unit_base_body_right.png` + 화풍은 `units/unit_swordsman_idle.png` |
| 비사람형 적 | `units/unit_swordsman_idle.png` |
| 아이콘 | `ui/icon_crystal.png` |
| 이펙트 | `effects/fx_summon_portal_4.png` |
| 맵 타일 | `maps/map_grass_1.png` + 앞에서 정한 타일 |

- 관련 없는 이전 시안은 넣지 않는다. 그대로 베껴서 새 그림이 안 나온다.

## 3. 만들기

- **새 그림만 PixelLab**으로 만든다. 눈·색·발 높이·장식 위치·이음새·색 줄이기·흐릿한 픽셀 지우기 같은 간단한 수정은 PixelLab을 쓰지 않고 픽셀을 직접 고친다.
- 가장 싼 도구부터 쓴다. 한 장 수정은 `edit_image_pixen`(1회) 먼저. **한 번에 5회 이상 드는 생성은 예상 횟수를 알리고 먼저 물어본다.**
- 하나씩 만들고 한 장씩 확인한다. 끝나면 쓴 횟수, 버린 횟수, 남은 횟수를 알린다.
- 처음부터 `PIXEL_RULES`의 크기로 만든다. 큰 그림을 줄여서 만들지 않는다. 크기를 바꿔야 하면 정수배·최근접 보간만.
- 직업·적·이펙트·소품은 투명 배경. 반투명 픽셀, 부드러운 번짐 금지.
- 직업 얼굴 표정·눈빛은 직업마다 바꾸지 않고 기본 몸 템플릿과 같게 한다.
- 직업은 **기본 몸 템플릿에 옷을 입히고 자세만 바꾸는 방식**으로 만든다. 처음부터 새로 그리는 생성 도구(`create_image_*`)는 쓰지 않는다. 기본 몸 업로드는 3일 뒤 사라지므로 새 작업 때 다시 올린다.
  1. 옷 입히기 (대기): 기본 몸을 `edit_image_pixen`으로 고쳐 시트의 머리카락·모자·의상·무기만 입힌다. 프롬프트에 "Keep face shape, eyes, head size, body size and feet pixel-identical"을 넣는다.
  2. 자세 바꾸기 (공격 4 → 1 → 2 → 3): 바로 앞 장을 고쳐 팔·무기 자세만 바꾼다. 프롬프트에 "Keep outfit, face, head size, body size and feet pixel-identical, change only the arms and weapon pose"를 넣는다.
- `edit_image_pixen`에 256 그림 전체를 넣으면 캐릭터를 10~12px 크게 다시 그린다. 그래서 **캐릭터 둘레만 잘라서** 넣고(무기 움직일 자리는 남김, 예: 176×208), 결과를 같은 자리에 다시 붙인다.
  - 옷 입히기는 머리를 빼고 목 아래만 잘라 고친 뒤, 기본 몸 머리에 붙이고 머리색만 직접 바꾼다.
  - 붙인 뒤 머리 꼭대기·발바닥 높이·발 x 위치가 대기와 같은지 재고, 밀렸으면 그만큼 옮긴다.
  - 머리 줄(목 위)은 대기 그림의 픽셀로 되돌린다. 무기·팔이 겹치는 쪽은 남긴다.
- 대기 그림이 나오면 기본 몸과 나란히 놓고 본다 (`STYLE_GUIDE` §1).
  - 눈: 세로 점 눈(256 그림에서 6×10px), 흰 반사광 없음. 커지거나 반사광이 있으면 직접 점 눈으로 바꾼다.
  - 테두리: 바깥 4px(256 그림). 2px로 얇으면 바깥에 검은 2px를 더 두른다.
  - 머리 크기·얼굴형·키가 다르면 버리고 다시 만든다.
- 공격 4장도 장마다 얼굴·눈·머리 크기가 대기와 같은지 본다.
- 이펙트(공통·보스·직업)는 `STYLE_GUIDE` §5를 따르고, 거기 있는 **PixelLab 설명 문장**을 매번 프롬프트에 붙인다. 보스 이펙트 색은 보스 몸 색.
- 프롬프트에는 `DESIGN_GUIDE` §5 금지 규칙을 붙인다 (글자·숫자·로고, 픽셀아트가 아닌 그림체, 의미에 맞지 않는 색, 군사 소품, 이모지).

## 4. 미리보기에 넣기

결과는 `Design/Preview/assets/`에 저장하고 미리보기 페이지에 카드(그림 + 이름 + 크기·용도 한 줄)를 추가한다.

| 에셋 | 페이지 |
| --- | --- |
| 직업 | `unit-<id>.html`, `unit-motion.html`, 얼굴은 `combine-preview-portrait.html`의 `FACE` |
| 적 | `enemy-<id>.html`, `enemy-motion.html` |
| UI (아이콘·버튼·패널) | `common-ui.html` (아이콘 원본만, 버튼에 합친 그림은 넣지 않음) |
| 공통 이펙트 | `effect-frames.html`, `effect-motion.html` |
| 보스 이펙트 | `boss-effect-frames.html`, `boss-effect-motion.html` |
| 맵 | `map-tiles.html` (3×3 이음새) |

- 파일 이름 규칙과 목록은 `Design/Preview/README.md`. 이미지를 더하면 README도 고친다.
- 화면 배치는 세로형(`combine-preview-portrait.html`)만 고친다.
- 미리보기 페이지를 브라우저로 열지 않는다. 확인은 사용자가 한다.

## 5. 끝나고 할 일

- `Design/DESIGN_GUIDE.md` §7 필요 아트 현황을 고친다.
- 게임에 넣기는 확인을 받은 뒤 `PUBLISHING_GUIDE`대로 한다. 넣었으면 다시 실행할 Unity 메뉴(HUD 배치, 맵 배치 등)와 씬 저장을 답변에 적는다.
- 커밋하지 않는다. 답변은 한국어로, 쉬운 말로 한다.
