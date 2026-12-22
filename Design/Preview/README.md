# Design/Preview

게임 아트 시안과 움직이는 미리보기를 HTML/CSS로 모은 폴더다. 이 폴더가 시안의 기준이다. 규칙 문서는 [Design/](../README.md)에 있다.

## 실행 방법

움직이는 미리보기는 `dc-lite.js`를 불러와야 해서 로컬 서버로 연다. Python이 필요하다.

1. PowerShell에서 서버를 띄운다.

   ```powershell
   python -m http.server 8765 --directory D:\source\git\RandomDefense\Design\Preview
   ```

   프로젝트 폴더(`RandomDefense`)에서 실행한다면 경로를 줄여 써도 된다.

   ```powershell
   python -m http.server 8765 --directory Design/Preview
   ```

2. 브라우저에서 http://localhost:8765 를 연다.
3. 목록에서 보고 싶은 보드를 누른다.
4. 다 보면 서버를 띄운 창에서 `Ctrl+C`로 끈다.

`index.html`을 더블클릭해서 바로 열면 정적 시안은 보이지만, 움직이는 미리보기 중 `dc-lite.js`를 쓰는 것은 빈 화면이 된다. 이때는 위 방법으로 연다.

Claude Code 데스크톱 앱에서는 `.claude/launch.json`의 `design-preview` 설정으로 같은 서버를 띄울 수 있다.

## 들어 있는 것

| 파일 | 내용 | 종류 |
| --- | --- | --- |
| `index.html` | 보드 목록 | |
| `map-tiles.html` | 맵 타일 | 정적 |
| `common-ui.html` | 공통 UI | 정적 |
| `effect-frames.html` | 공통 이펙트 | 정적 |
| `boss-effect-frames.html` | 보스 이펙트 (보스 기믹 이펙트 4프레임) | 정적 |
| `effect-motion.html` | 공통 이펙트 모션 (이펙트마다 장별 설명과 시간, 잔디·돌바닥·흰색 배경 바꾸기) | 움직임 |
| `boss-effect-motion.html` | 보스 이펙트 모션 (보스 기믹 이펙트를 보스 그림과 겹쳐 장별 설명과 시간으로 재생, 보스 숨기기·배경 바꾸기) | 움직임 |
| `story-preview.html` | 오프닝 스토리 미리보기 (세로형, 첫 실행에만 홈 화면 전에 4컷, 누르거나 5초면 다음 컷, 오른쪽 위 건너뛰기 버튼, 홈 화면 톱니 → 스토리 다시 보기, 컷 네 장 목록) | 움직임 |
| `title-preview.html` | 홈 화면 미리보기 (세로형: 배경 일러스트 + 로고, 검은 화면에서 밝아짐, 게임 시작 → 난이도 3개, 오른쪽 위 톱니 → 설정 창의 스토리 다시 보기) | 움직임 |
| `combine-preview-portrait.html` | 화면 배치 미리보기 · 세로형 (위쪽 시간 바·몬스터 바와 웨이브 깃발, 탑 옆 결계석 5개, 기기 크기 선택으로 화면 비율 바꾸기, 배치 칸 6×3, 유닛 하나 선택·사거리·소환·조합표(히든은 결과와 재료 개수만), 맨 아래 버튼 줄(조합표·강화·미션(비활성)·배속·설정, 버튼 밑에 이름)과 그 위 가운데 마나 결정 카운터, 아래쪽 강화표(등급별 네모칸 4개), 고른 유닛 위에 판매, 아래에 지금 배치된 유닛으로 조합할 수 있는 직업 버튼, 유닛을 0.4초 꾹 누르면(둘레에 원이 차오름) 드래그로 이동·자리 바꿈(드래그 중 대기, 놓으면 다시 공격), 임시 버튼: 마나 결정 +100·보스 등장·특수공격(농부 풍작, 광부 돌 깨기, 과학자 부식, 곤충학자 곤충 채집)·결과 화면(난이도, 실패하면 웨이브 진척도 바, 다시하기·홈 화면으로), 정보 창 특수공격 줄·받은 버프 칸, 보스 체력바 왼쪽 프로필 원과 바 밑 보스 특수공격 아이콘 `icon_boss_split`(누르면 설명), 보스가 살아 있고 20초 남으면 바 밑 경고 글 깜박임) | 움직임 |
| `unit-swordsman.html` | 검사 · 기본과 공격 모션 (좌·우) | 왼쪽 방향 체크박스 |
| `unit-archer.html` | 궁수 · 기본과 공격 모션 (좌·우), 2026-12-09 새 몸으로 다시 맞춤 | 왼쪽 방향 체크박스 |
| `unit-farmer.html` | 농부 · 기본과 공격 모션 (좌·우), 2026-12-09 새 몸으로 다시 맞춤 | 왼쪽 방향 체크박스 |
| `unit-miner.html` | 광부 · 기본과 공격 모션 (좌·우), 2026-12-09 새 몸으로 다시 맞춤 | 왼쪽 방향 체크박스 |
| `unit-bodyguard.html` | 경호원 · 기본과 공격 모션 (좌·우) | 왼쪽 방향 체크박스 |
| `unit-entomologist.html` | 곤충학자 · 기본과 공격 모션 (좌·우) | 왼쪽 방향 체크박스 |
| `unit-scientist.html` | 과학자 · 기본과 공격 모션 (좌·우), 2026-12-09 시안 | 왼쪽 방향 체크박스 |
| `unit-businessman.html` | 사업가 · 기본과 공격 모션 (좌·우), 2026-12-09 시안 | 왼쪽 방향 체크박스 |
| `unit-geologist.html` | 지질학자 · 기본과 공격 모션 (좌·우), 2026-12-11 시안 | 왼쪽 방향 체크박스 |
| `unit-jeweler.html` | 보석상 · 기본과 공격 모션 (좌·우), 2026-12-15 시안 | 왼쪽 방향 체크박스 |
| `unit-chef.html` | 요리사 · 기본과 공격 모션 (좌·우), 2026-12-15 시안 | 왼쪽 방향 체크박스 |
| `unit-sniper.html` | 저격수 · 기본과 공격 모션 (좌·우), 2026-12-16 시안, 12-17 후드·투시경으로 고침 | 왼쪽 방향 체크박스 |
| `unit-beekeeper.html` | 양봉가 · 기본과 공격 모션 (좌·우), 2026-12-16 시안 | 왼쪽 방향 체크박스 |
| `unit-demolition-expert.html` | 폭파 전문가 · 기본과 공격 모션 (좌·우), 2026-12-17 시안. 특수공격 다이너마이트 폭발 `fx_demolition_expert_dynamite_1~4`·세로 `_v_1~4`(가로를 90° 돌림), 스킬 아이콘 `icon_skill_dynamite` | 왼쪽 방향 체크박스 |
| `unit-killer.html` | 킬러 · 기본과 공격 모션 (좌·우), 2026-12-17 시안. 검은 코트·사각 선글라스·마스크, 갈색 손잡이 검정 장우산을 앞손 한 손으로 펜싱처럼 찌름. 특수공격 타겟 지정 빨간 X 표식 `fx_killer_target_1~4` (32×32, 보스 머리 위, 반복), 스킬 아이콘 `icon_skill_target` | 왼쪽 방향 체크박스 |
| `unit-seed-researcher.html` | 종자 연구원 · 기본과 공격 모션 (좌·우), 2026-12-20 시안. 흰 가운·녹색 앞치마·씨앗 파우치, 초록 종자 발사기를 앞손 한 손으로 쏨. 특수공격 성장 촉진제 `fx_seed_researcher_growth_1~4` (32×32, 머리 위, 1회), 스킬 아이콘 `icon_skill_growth` | 왼쪽 방향 체크박스 |
| `unit-magician.html` | 마술사 · 기본과 공격 모션 (좌·우), 2026-12-21 시안. 빨간 띠 검은 실크햇·짧은 검은 머리, 검은 연미복·흰 셔츠·빨간 나비넥타이. 카드(`weapons/card`, 직접 그린 1px 칸 그림 2배)를 앞손 한 손으로 던짐, 공격 3은 카드가 손을 떠나 날아가고 공격 4(복귀)는 카드를 다시 드는 자세, 대기는 가슴 앞에 카드 5장 부채(`weapons/card_fan`). 특수공격 링 연결 마술 `fx_magician_link_1~4`(몸 앞)·`fx_magician_link_back_1~4`(몸 뒤) (128×128, 속박 1.5초 동안 3장 유지), 스킬 아이콘 `icon_skill_link` | 왼쪽 방향 체크박스 |
| `unit-gambler.html` | 도박사 · 기본과 공격 모션 (좌·우), 2026-12-21 시안. 주황 올백 머리·선글라스, 짙은 청록 꽃무늬 하와이안 셔츠·베이지 반바지·샌들·금 목걸이·금팔찌. 돈다발(`weapons/cash`, 직접 그린 1px 칸 그림 2배)을 앞손 한 손으로 후려침, 대기는 코밑에 대고 냄새를 맡음. 특수공격 올인 `fx_gambler_allin_coin_1~4`(1배 동전)·`_cash_1~4`(2배 돈다발)·`_bag_1~4`(3배 돈주머니) (32×32, 몸 가운데, 1회, 도박 버튼을 눌러 그 배수가 나왔을 때), 스킬 아이콘 `icon_skill_allin` | 왼쪽 방향 체크박스 |
| `unit-motion.html` | 직업별 공격 모션 (직업마다 공격 방식과 장별 설명, 게임과 같은 순서와 시간으로 재생) | 움직임 |
| `job-skill-motion.html` | 직업 특수공격 모션 (특수공격 이펙트를 직업 그림과 겹쳐 장별 설명과 시간으로 재생, 적에게 붙는 특수공격은 맞는 적과 체력바, 쌓이는 효과 숫자, 직업 숨기기·배경 바꾸기) | 움직임 |
| `unit-base-body.html` | 기본 몸 템플릿 (좌·우) | 정적 |
| `enemy-motion.html` | 적별 이동 모션 (적마다 이동 방식과 장별 설명, 게임과 같은 순서와 시간으로 재생) | 움직임 |
| `enemy-slime.html` | 슬라임 · 기본과 이동 모션 (좌·우) | 왼쪽 방향 체크박스 |
| `enemy-slime-king.html` | 슬라임 킹 (보스) · 기본과 이동 모션 (좌·우) | 왼쪽 방향 체크박스 |
| `enemy-goblin.html` | 고블린 · 기본과 이동 모션 (좌·우) | 왼쪽 방향 체크박스 |
| `enemy-goblin-chief.html` | 고블린 족장 (보스) · 기본과 이동 모션 (좌·우), 2026-12-03 시안 | 왼쪽 방향 체크박스 |
| `enemy-orc.html` | 오크 · 기본과 이동 모션 (좌·우), 2026-12-15 시안 | 왼쪽 방향 체크박스 |
| `enemy-orc-chief.html` | 오크 대장 (보스) · 기본과 이동 모션 (좌·우), 2026-12-15 시안 | 왼쪽 방향 체크박스 |
| `enemy-skeleton.html` | 스켈레톤 · 기본과 이동 모션 (좌·우), 2026-12-22 시안 | 왼쪽 방향 체크박스 |
| `enemy-lich.html` | 리치 (보스) · 기본과 이동 모션 (좌·우), 2026-12-22 시안 | 왼쪽 방향 체크박스 |
| `dc-lite.js` | 움직이는 미리보기용 작은 런타임 | |
| `assets/` | 보드에 쓰인 이미지 524장 (이름 규칙은 아래) | |

### 이미지 파일 이름

`assets/`의 이미지는 `units`(직업·적), `ui`(공통 UI), `effects`(이펙트), `maps`(맵), `title`(홈 화면), `story`(오프닝 스토리) 폴더로 나눴다. 파일 이름은 `<분류>_<이름>.png`로 지었다. 같은 그림이 여러 보드에 쓰이면 파일 하나를 같이 쓴다.

| 앞머리 | 폴더 | 내용 | 예 |
| --- | --- | --- | --- |
| `map_` | `maps/` | 맵 타일, 맵 오브젝트 (거대한 탑 `map_tower_colossal`, 결계석 `map_ward_stone_ok`·`_crack`·`_gone`, 웨이브 깃발 `map_wave_flag`) | `map_grass_1`, `map_path_corner` |
| `ui_` | `ui/` | 패널, 버튼, 틀 (웨이브 표지판 `ui_wave_sign`(지금 안 씀), 시간·몬스터 바 `ui_gauge_back`·`ui_gauge_fill_time`·`_monster`·`_danger`, 꾹 누르기 원 `ui_hold_ring_back`(빈 원)·`_fill`(금색)) | `ui_frame_panel` |
| `icon_` | `ui/` | UI 아이콘 | `icon_crystal`, `icon_pause` |
| `symbol_` | `ui/` | 조합표 기호 | `symbol_plus`, `symbol_question` |
| `fx_` | `effects/` | 이펙트 프레임 | `fx_sell_1` |
| `unit_` | `units/` | 직업 캐릭터 | `unit_archer_attack2_left`, `unit_base_body_right` |
| `enemy_` | `units/` | 적 캐릭터 | `enemy_slime_king_move3` |
| `story_` | `story/` | 오프닝 스토리 컷 (Canva로 만든 1264×1264를 1024×1024로 줄임) | `story_1` |

- `_left`는 왼쪽을 보는 반전본이다.
- `_game`은 게임 파일(`Assets/Art/Sprites/`)을 그대로 복사한 배경 없는 그림이다. 홈 화면 미리보기처럼 캐릭터를 배경 위에 올릴 때 쓴다.
- 게임에 들어간 파일(`Assets/Art/Sprites/`)과는 따로다. 이름이 비슷해도 크기나 배경이 다를 수 있다.
