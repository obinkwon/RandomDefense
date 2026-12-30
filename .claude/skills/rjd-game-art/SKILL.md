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

- 직업·적: 밸런스 시트(https://claude.ai/artifact/QNzGBGJyJkFYGCwtXKBQxu)의 '외형 이미지' 시트에서 그 행(얼굴·의상·무기)을, '공격/이동 이미지' 시트에서 그 행(직업 공격 방식·적 이동 방식, 대기 자세, 장면별 설명)을 먼저 본다. 행이나 칸이 비어 있으면 만들기 전에 사용자에게 먼저 알린다.
- 이펙트(공통·보스·직업): 같은 밸런스 시트의 **'이펙트' 시트**에서 그 행(발동 시점·표시 위치·연출 설명·크기·프레임 수·재생 방식 1회/지속·주 색·메모)을 먼저 본다. 컨셉은 연출 설명과 재생 방식에 맞춘다. 행이 비었거나, 칸끼리 어긋나거나(연출 "지속"인데 재생 "1회" 등), 받은 컨셉이 시트와 다르면 만들기 전에 사용자에게 먼저 묻는다.
- 무엇이 필요한지는 `Design/DESIGN_GUIDE.md` §7 필요 아트 현황을 본다.
- **직업은 만들기 전에 자세표를 글로 먼저 확인받는다.** 무기 모양, 한 손·두 손, 장면별 무기 각도·위치, 대기에 무기를 드는지. 예: "대기 빈손 / 공격4 두 손 세워 쥠 0° / 공격1 뒤로 15° / 공격2 앞 45° / 공격3 앞 90°(끝으로 찍기)". 날 있는 무기는 베는 날이 적(화면 오른쪽)을 보게 한다. 다시 만드는 일을 줄이려는 것이다.

## 2. 바탕(참고) 이미지

| 에셋 | 넣을 그림 (`Design/Preview/assets/`) |
| --- | --- |
| 직업 | `units/unit_base_body_right.png` 한 장. 이 그림을 바로 고쳐서 시작한다 |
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
  2. 자세 바꾸기: 팔만 바꾼 **빈 주먹** 그림을 만든다 (프롬프트에 "Keep outfit, face, head size, body size and feet pixel-identical, change only the arms. Hands are empty, no tool"). 뒷팔·머리는 대기 픽셀로 되돌린다.
  3. 무기 붙이기: **무기는 PixelLab에 맡기지 않는다** (장마다 모양·손이 달라짐). `scripts/tool.ps1`로 직접 그린 무기를 각도만 바꿔 주먹에 붙인다 (아래 '도구 스크립트'). 사용자가 PixelLab 무기를 원하면 PixelLab으로 작은 무기 **한 장**만 만들고(`create_image_pixen` 24×24 등) `weapons/<이름>.png`로 두어 똑같이 각도만 바꿔 붙인다 (폭파 전문가 다이너마이트).
  - 두 손 자세는 pixen이 잘 못 그린다. 두 번 실패하면 더 돌리지 말고, 곡괭이를 원하는 자리에 먼저 놓은 안내 그림을 넣거나, 예전 그림을 옆에 붙인 한 장(edit_image, 약 15회, 먼저 물어봄)으로 **두 손 팔 한 장만** 얻어 여러 장면에 재사용한다.
- `edit_image_pixen`에 256 그림 전체를 넣으면 캐릭터를 10~12px 크게 다시 그린다. 그래서 **캐릭터 둘레만 잘라서** 넣고(무기 움직일 자리는 남김, 예: 176×208), 결과를 같은 자리에 다시 붙인다.
  - 옷 입히기는 머리를 빼고 목 아래만 잘라 고친 뒤, 기본 몸 머리에 붙이고 머리색만 직접 바꾼다.
  - 붙인 뒤 머리 꼭대기·발바닥 높이·발 x 위치가 대기와 같은지 재고, 밀렸으면 그만큼 옮긴다.
  - 머리 줄(목 위)은 대기 그림의 픽셀로 되돌린다. 무기·팔이 겹치는 쪽은 남긴다.
- 대기 그림이 나오면 기본 몸과 나란히 놓고 본다 (`STYLE_GUIDE` §1).
  - 눈: 세로 점 눈(256 그림에서 6×10px), 흰 반사광 없음. 커지거나 반사광이 있으면 직접 점 눈으로 바꾼다.
  - 코·입: 직업 유닛은 그리지 않는다 (`STYLE_GUIDE` §1). PixelLab이 그리면 둘레 살색으로 직접 지운다. 공격 4장도 같이.
  - 테두리: 바깥 4px(256 그림). 2px로 얇으면 바깥에 검은 2px를 더 두른다 (`img.ps1 thick`, 공격 4장도 같이).
  - 머리 크기·얼굴형·키가 다르면 버리고 다시 만든다.
- 공격 4장도 장마다 얼굴·눈·머리 크기가 대기와 같은지 본다.
- 손가락은 그리지 않는다. 쥐고 있다·들고 있다·놓았다만 알아보면 되고, 손 모양 때문에 다시 생성하지 않는다 (`STYLE_GUIDE` §1).
- 이펙트(공통·보스·직업)는 `STYLE_GUIDE` §5를 따르고, 거기 있는 **PixelLab 설명 문장**을 매번 프롬프트에 붙인다. 보스 이펙트 색은 보스 몸 색.
- 프롬프트에는 `DESIGN_GUIDE` §5 금지 규칙을 붙인다 (글자·숫자·로고, 픽셀아트가 아닌 그림체, 의미에 맞지 않는 색, 군사 소품, 이모지).

## 도구 스크립트 (`.claude/skills/rjd-game-art/scripts/`)

PowerShell 도구로 실행한다 (`& "<경로>\img.ps1" ...`). 경로는 절대경로로 준다. 작업 파일은 scratchpad에 두고, 스크립트를 새로 짜지 말고 이것을 쓴다. 고칠 점이 생기면 이 스크립트를 고친다.

| 파일 | 하는 일 |
| --- | --- |
| `img.ps1` | info, blank, crop, paste, region(사각형 되돌리기), solid(불투명만 되돌리기), diff, flip, fist(주먹 복사), gray(회색 장갑·옷 픽셀만 되돌리기), skin(살색 손만 되돌리고 둘레 2px 검은 선, 무기 위로 손 올리기. 24px 이하 살색 조각은 무시), zoom(확대 확인 그림), rot90(90° 돌리기), thick(얇은 바깥 테두리에 검은 2px 더 두르기), outline(두께와 상관없이 바깥 전체에 검은 px 더 두르기, 보스 테두리 6px 맞출 때. 적 바깥선은 일반 4px·보스 6px, `STYLE_GUIDE` §2), map(글자 지도로 픽셀 확인), edge(이펙트 바깥 2줄을 검정 #010000으로), colors(색 개수), swap(한 색 바꾸기, 색 줄이기 뒤 검정 맞춤), pal(고른 색으로 맞추기, 자동 색 줄이기가 불꽃·반짝임 같은 작은 색을 지울 때), parts(떨어진 조각 세기·작은 조각 지우기) |
| `tool.ps1` | 무기 그리기. `put`(한 장), `build jobs\<직업>.json <작업폴더>`(설정대로 여러 장), `preview`(각도별 모양 확인) |
| `weapons/*.txt` | 3px 칸 무기 그림 (`pitchfork` 삼지창 대기용·`pitchfork_atk` 공격용(쥐는 곳만 다름), `sickle` 낫, `hoe` 호미, 양봉가 `beehive`·`beehive_open`·`hive_lid`·`glove`·`bee`). 첫 줄 `grip x y`. 곡괭이(`pickaxe`)·지질 망치(`hammer`)·저격총(`rifle`, 0° = 총구 오른쪽 수평, 쥐는 곳 = 뒷손 손잡이)은 모양 계산이라 각도 자유. `weapons/<이름>.png` + `<이름>.grip`(`grip x y scale s`, 원본 픽셀 좌표)은 PixelLab 작은 무기 그림: 칸 단위 최근접 회전 후 s배, 바깥 검은 2px 더 (`dynamite`·`dynamite_lit`, 킬러 우산 `umbrella`·종자 연구원 발사기 `seed_launcher`(0° = 총구 오른쪽)는 `<이름>_src.txt` 글자 그림에서 직접 만든 PNG, `textpng.ps1 <src.txt> <out.png>`), 각도 자유. 검은 장갑처럼 살색이 아닌 손은 `skin` 대신 옛 무기를 지우고 `behind`로 그려 주먹이 손잡이 위에 오게 한다 |
| `jobs/*.json` | 직업별 무기·장면별 각도·쥐는 곳·모드 기록 (`miner`, `farmer`, `geologist`, `sniper`, `beekeeper`, `magician`, `gambler`). 마술사 카드 `card`(10×14칸 글자 그림, `textpng.ps1`)·부채 `card_fan`은 `fan.ps1`로 카드를 각도별로 돌려 한 장으로 합침 (겹친 무기를 따로 붙이면 바깥 4px 선이 뒤 카드를 덮음). 새 직업도 여기에 적고 `build`로 만든다 |
| `togame.ps1` | 적은 `togame.ps1 <적id> -enemy` (`enemy_<id>_idle·move1~4` → `Assets/Art/Sprites/Enemy/<id>_*.png`, .meta 없으면 새 GUID로 만들고 출력 → `Assets/Data/Enemies/<이름>.asset`의 `idleSprite`·`moveFrames`에 넣음). `togame.ps1 <직업>`: 미리보기 256 그림 7장(`unit_<id>_6f_idle`, `_1~6`)을 게임용으로 절반 크기(최근접)로 줄이고 몸 가운데(x=128) 기준으로 잘라 `Assets/Art/Sprites/Units/<직업>_*.png`에 저장, .meta 기준점 y = 4/높이. **게임에 넣을 때 256 그림을 그대로 복사하지 말고 이것을 쓴다** (그대로 넣으면 두 배로 커짐) |
| `trail.ps1` | `trail.ps1 <scripts\weapons> <출력폴더>`: 기본공격 공통 궤적(휘두르기·찌르기) 3장씩을 PixelLab 원본 `weapons/trail_swing.png`·`trail_thrust.png`에서 만듦. 길이·장별 굵기는 파일 아래쪽 값 |
| `projectile.ps1` | `projectile.ps1 <Preview\assets> <scripts\weapons> <출력폴더>`: 원거리 직업 10명의 투사체 `fx_<직업>_shot`을 물건을 지우기 전 공격 그림 `weapons/shot_src/`에서 떼어 절반 크기로 만듦. 떼는 자리는 파일 아래쪽 표. 미리보기 공격 그림에는 날아가는 물건을 그리지 않는다 (`jobs/*_6f.json`으로 다시 만들면 물건이 되살아나니 다시 지운다) (지질학자 돌은 `weapons/stone.png`, 저격수는 찌르기 궤적 3번 장) |
| `rings.ps1` | `rings.ps1 <출력폴더>`: 마술사 링 연결 마술 이펙트 4장(몸 앞·몸 뒤 따로)을 경호원 고리(`fx_bodyguard_guard_2`)에서 만듦. 링 위치·기울기는 파일 안 표 |
| `allin.ps1` | `allin.ps1 <scripts\weapons> <출력폴더>`: 도박사 올인 이펙트 3종(동전·돈다발·돈주머니) 4장씩을 PixelLab 조각 `weapons/allin_*.png`에서 만듦. 조각을 20·24·16칸으로 작게 뽑아 32칸 안에 움직일 자리를 남기는 방식 |
| `hand.ps1` | 무기 위로 손 올리기: 씨앗점에서 이어진 살색(주먹)을 찾아 검은 선과 함께 무기 위에 덮고, 무기와 닿는 곳은 검은 2px을 긋는다. `img.ps1 skin`보다 얼룩이 적음 (도박사) |
| `evenline.ps1` | 바깥 테두리가 4px보다 얇은 곳만 검정으로 채워 4px로 맞춤 (2·3px가 섞인 그림용, `thick`은 무조건 2px씩 더함). 무기까지 다 붙인 뒤 마지막에 5장 모두 돌린다. 발바닥이 얇으면 발바닥 높이는 두고 안쪽을 검정으로 |
| `finish.ps1` | `finish.ps1 <직업> <작업폴더> idle=a.png attack1=b.png ... -sheet <out>`: assets 저장, `_left` 반전, 얼굴, 반투명·발바닥 229 검사, 확인 시트 한 장 |

- 모드: `front`(앞), `behind`(빈 곳만, 머리·몸 뒤로), `mixed`(쥐는 곳 가까이만 앞, 날은 뒤). 두 손이면 `tail` 44 이상으로 손잡이가 두 주먹을 지나게 한다.
- PowerShell 함정: 변수 이름은 대소문자를 안 가린다(`$P`와 `$p`는 같은 변수). 음수 인자는 매개변수 이름으로 읽히니 각도는 330처럼 쓴다.

## 토큰 아끼기

- **직업 하나에 대화 하나.** 긴 대화는 매번 앞 내용을 다시 읽어 비싸다. 규칙은 이 스킬과 메모에 남아 있다.
- **확인 그림은 단계마다 한 장만** 본다 (`finish.ps1 -sheet`). 확대 그림은 문제가 보일 때만, 수치 확인은 `img.ps1 info`·`map` 글자로 한다.
- 스크립트 출력은 짧게 둔다. 오류가 나면 같은 명령을 여러 번 돌리지 말고 원인(경로, 변수 이름)을 먼저 본다.
- 비싼 생성(edit_image 등)을 장마다 되풀이하지 않는다. 한 장 얻은 자세를 재활용한다.

## 4. 미리보기에 넣기

결과는 `Design/Preview/assets/`에 저장하고 미리보기 페이지에 카드(그림 + 이름 + 크기·용도 한 줄)를 추가한다.

| 에셋 | 페이지 |
| --- | --- |
| 직업 | `unit-<id>.html`, `unit-motion.html`, 얼굴은 `combine-preview-portrait.html`의 `FACE` |
| 적 | `enemy-<id>.html`, `enemy-motion.html` |
| UI (아이콘·버튼·패널) | `common-ui.html` (아이콘 원본만, 버튼에 합친 그림은 넣지 않음) |
| 공통 이펙트 | `effect-frames.html`, `effect-motion.html` |
| 보스 이펙트 | `boss-effect-frames.html`, `boss-effect-motion.html` |
| 직업 특수공격 이펙트 | **스킬 아이콘 `icon_skill_<이름>`(32×32, `STYLE_GUIDE` §3)을 같은 작업에서 한 세트로 만든다** (이펙트가 없는 특수공격도 아이콘은 만듦). 그 직업 보드 `unit-<id>.html`에 카드(그림에 `data-noflip`), `job-skill-motion.html` (EFFECTS에 한 줄 추가), 스킬 아이콘(32×32)은 `common-ui.html`, 정보 창 특수공격은 `combine-preview-portrait.html`의 오른쪽 아래 네모 칸 (`PJOB`에 직업 줄과 `sk` 아이콘·이름·설명 — 설명은 밸런스 시트 '특수공격 설명' 문구 그대로, `PUBLISHING_GUIDE` §6, 누르면 자세한 설명). 적에게 붙는 디버프는 적 몸에 4장(처음 걸릴 때만)만, 적 위 아이콘 표시는 만들지 않음. 모션 페이지에서는 EFFECTS에 `unit`을 적 그림, `hp`를 체력바 높이로. 버프는 정보 창 오른쪽 아래에 걸친 칸 |
| 맵 | `map-tiles.html` (3×3 이음새) |

- 파일 이름 규칙과 목록은 `Design/Preview/README.md`. 이미지를 더하면 README도 고친다.
- 새 페이지(`unit-<id>.html` 등)를 만들면 `Design/Preview/index.html` 목록에도 카드 한 줄을 넣는다.
- 화면 배치는 세로형(`combine-preview-portrait.html`)만 고친다.
- 미리보기 페이지를 브라우저로 열지 않는다. 확인은 사용자가 한다.

## 5. 끝나고 할 일

- `Design/DESIGN_GUIDE.md` §7 필요 아트 현황을 고친다.
- 게임에 넣기는 확인을 받은 뒤 `PUBLISHING_GUIDE`대로 한다. 넣었으면 다시 실행할 Unity 메뉴(HUD 배치, 맵 배치 등)와 씬 저장을 답변에 적는다.
- 커밋하지 않는다. 답변은 한국어로, 쉬운 말로 한다.
