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
| `attack-trail-motion.html` | 기본공격 궤적·투사체 모션 (근거리 8명 공통 휘두르기·찌르기 `fx_melee_swing`·`fx_melee_thrust` 3장씩, 원거리 10명 투사체 `fx_<직업>_shot` 1장씩, 직업·적 방향·날아가는 시간 바꾸기, 2026-12-29 게임 반영) | 움직임 |
| `enemy-hit-motion.html` | 적 피격 이펙트 (적 공통·새 그림 없음, 2026-12-22 게임 반영. 피격: 맞는 순간 외곽선만 두고 몸이 빨갛게 번쩍임, 시간·간격·세기·맞는 횟수·색 조절, 느려진 적·끄고 비교. 처치: 하얗게 번쩍임 → 투명해짐 → 작은 결정, 다이너마이트 폭발과 겹쳐 보기, 시간 막대·마릿수·결정 크기 조절) | 움직임 |
| `story-preview.html` | 오프닝 스토리 미리보기 (세로형, 첫 실행에만 홈 화면 전에 4컷, 누르거나 5초면 다음 컷, 오른쪽 위 건너뛰기 버튼, 홈 화면 오른쪽 위 스토리 다시보기, 컷 네 장 목록) | 움직임 |
| `title-preview.html` | 홈 화면 미리보기 (세로형: 배경 일러스트 + 로고, 검은 화면에서 밝아짐, 아래 글자 입장하기 → 메인화면, 오른쪽 위 재생 아이콘 + 스토리 다시보기) | 움직임 |
| `sfx-preview.html` | 효과음 듣기 (확정한 소리 듣기, 배경음과 같이·연속으로 듣기) | 소리 |
| `lobby-preview.html` | 메인화면 미리보기 (세로형: 소환술사 머리 위(싱글은 발밑) 모드 변경 → 모드 창, 멀티를 고르면 배경이 소환 제단으로, 증강을 고르면 차원문 3개가 뜬 성벽 마당으로, 오늘의 차원문을 고르면 달의 천문대로, 게임 시작 → 같은 자리에 난이도 3개(오늘의 차원문은 오늘의 규칙이 보이고 바로 시작), 오른쪽 위 톱니 → 설정 창, 업적 창과 칭호 고르기, 기록 창, 닉네임 변경 창, 왼쪽 둥근 업적·기록·친구 추가 버튼은 준비 중 안내, 예시 기록·처음 켰을 때 바꿔 보기) | 움직임 |
| `assets/bgm/` | 규칙은 [BGM_GUIDE](../BGM_GUIDE.md). 메인화면 싱글 모드 `bgm_lobby_single.ogg`(라단조, 74초, PixelLab, 2026-12-29 게임 반영: `Assets/Audio/bgm_lobby_single.ogg`, `BgmPlayer`). 멀티 모드 `bgm_lobby_multi_full.ogg`(라단조, 124초, 앞부분 42.678초는 한 번만 틀고 뒤 81초를 반복, 2026-12-30 게임 반영: `Assets/Audio/bgm_lobby_multi_intro.ogg`와 `bgm_lobby_multi.ogg`). 증강 모드 `bgm_lobby_augment_full.ogg`(91초, 앞부분 44.745초는 한 번만 틀고 뒤 46초를 반복, 2026-12-31 게임 반영: `Assets/Audio/bgm_lobby_augment_intro.ogg`와 `bgm_lobby_augment.ogg`). 오늘의 차원문 `bgm_lobby_daily.ogg`(63초, 2026-12-30 게임 반영), 라단조, 파일 전체를 반복한다. 배경음 2026-12-26 시안. 홈 화면 팡파르 `bgm_title.ogg`(29초, 2026-12-30 게임 반영: `Assets/Audio/bgm_title.ogg`, `TitleScreen`). 예전 홈 화면 곡 `bgm_title.wav`(느리고 웅장한 라단조, 84BPM, 69초), 예전 메인화면 소리 `bgm_lobby.wav`(노래 없이 모닥불·귀뚜라미 소리, 60초, 2026-12-29부터 쓰지 않음). 둘 다 끊김 없이 반복된다. `make_bgm.py`를 고치고 다시 실행하면 새로 만들어진다. PixelLab 곡의 크기는 `level_bgm.py`로 -20 LUFS에 맞춘다. 게임 플레이 `bgm_game_full.ogg`(116초, 앞부분 47.276초는 한 번만 틀고 뒤 68초 `bgm_game.ogg`를 반복, 효과음 자리를 비우려고 -24 LUFS, 게임 반영: `Assets/Audio/bgm_game_intro.ogg`와 `bgm_game.ogg`, `BgmPlayer`)는 `combine-preview-portrait.html` 맨 위 버튼으로 듣는다. 미리보기 재생은 `bgm.js` | 소리 |
| `assets/sfx/` | 규칙은 [SFX_GUIDE](../SFX_GUIDE.md). 1차 효과음 `sfx_<무엇>.wav` 6개(2026-12-30, PixelLab, 게임 반영: `Assets/Resources/Sfx/`). `level_sfx.py`는 받은 WAV를 규칙에 맞추는 스크립트 |
| `loading-preview.html` | 로딩 화면 (세로형, 요리사·양봉가·광부·곤충학자 장면 4개를 한꺼번에 재생, 장면 480×320) | 움직임 |
| `augment-preview.html` | 증강 카드 창 미리보기, 2027-01-01 배치 확정·게임 반영 (세로형: 차원문 틀 224×320 3장 + 밑에 이름·종류·효과, 누르면 바로 고름, 다시 뽑기 고를 때마다 1번, 필드 보기로 창 내리기, 등급·가장 긴 글 바꿔 보기, 증강 39개. 아이콘은 종류별 6개 `icon_augment_*`, 뒤 필드는 어림 그림. 고른 증강 줄은 마나 결정 위 가운데 배치로 2027-01-02 확정·게임 반영) | 움직임 |
| `augment-effect.html` | 증강 게임 중 이미지 18장, 2027-01-01 확정 (`effects/fx_augment_spot`, `_dice_1~6`·`_dice_roll_1~2`, `_snow_1~4`(이어 깔기, 반투명), `_heavy_shot_1~4`(원래 투사체를 감쌈), `ui/ui_augment_roulette`). 폭탄 돌리기는 다이너마이트 폭발을 같이 씀 | 정적 + 움직임 |
| `multi-lobby-preview.html` | 멀티 메인화면·대기방 미리보기, 2026-12-24 시안 (세로형: 게임 시작 자리에 방 만들기 → 난이도 3개, 코드 입력 창, 들어가는 중 창, 대기방의 방 코드·복사, 참가자 4칸, 준비·게임 시작·나가기, 호스트에게만 10초 뒤 강퇴. 서버에 연결하지 않고 다른 사람의 행동은 버튼으로 흉내. 새 그림 없음) | 움직임 |
| `combine-preview-portrait.html` | 화면 배치 미리보기 · 세로형 (위쪽 시간 바·몬스터 바와 웨이브 깃발, 탑 옆 결계석 5개, 기기 크기 선택으로 화면 비율 바꾸기, 배치 칸 6×3, 유닛 하나 선택·사거리·소환·조합표(히든은 결과와 재료 개수만), 맨 아래 버튼 줄(조합표·강화·난입·배속·설정, 버튼 밑에 이름)과 그 위 가운데 마나 결정 카운터, 아래쪽 강화표(등급별 네모칸 4개), 같은 자리의 난입 창(붉은 문 5개 중 한 화면에 3칸, 좌우로 밀거나 양옆 화살표로 넘기기, 누르면 몬스터가 몸 뒤에 붉은 기운을 두르고 나와 길을 돌고 버튼에 남은 대기 초), 고른 유닛 위에 판매, 아래에 지금 배치된 유닛으로 조합할 수 있는 직업 버튼, 유닛을 0.4초 꾹 누르면(둘레에 원이 차오름) 드래그로 이동·자리 바꿈(드래그 중 대기, 놓으면 다시 공격), 임시 버튼: 난입 잡기·남은 시간 줄이기·대기 없애기·마나 결정 +100·보스 등장·특수공격(농부 풍작, 광부 돌 깨기, 과학자 부식, 곤충학자 곤충 채집)·결과 화면(난이도, 실패하면 웨이브 진척도 바, 다시하기·메인 화면으로), 정보 창 특수공격 줄·받은 버프 칸, 보스 체력바 왼쪽 프로필 원과 바 밑 보스 특수공격 아이콘 `icon_boss_split`(누르면 설명), 보스가 살아 있고 20초 남으면 바 밑 경고 글 깜박임) | 움직임 |
| `unit-swordsman.html` | 검사 · 기본과 공격 모션 6장 (좌·우) | 왼쪽 방향 체크박스 |
| `unit-archer.html` | 궁수 · 기본과 공격 모션 6장 (좌·우), 2026-12-09 새 몸으로 다시 맞춤 | 왼쪽 방향 체크박스 |
| `unit-farmer.html` | 농부 · 기본과 공격 모션 6장 (좌·우), 2026-12-09 새 몸으로 다시 맞춤 | 왼쪽 방향 체크박스 |
| `unit-miner.html` | 광부 · 기본과 공격 모션 6장 (좌·우), 2026-12-09 새 몸으로 다시 맞춤 | 왼쪽 방향 체크박스 |
| `unit-bodyguard.html` | 경호원 · 기본과 공격 모션 6장 (좌·우) | 왼쪽 방향 체크박스 |
| `unit-entomologist.html` | 곤충학자 · 기본과 공격 모션 6장 (좌·우) | 왼쪽 방향 체크박스 |
| `unit-scientist.html` | 과학자 · 기본과 공격 모션 6장 (좌·우), 2026-12-09 시안 | 왼쪽 방향 체크박스 |
| `unit-businessman.html` | 사업가 · 기본과 공격 모션 6장 (좌·우), 2026-12-09 시안 | 왼쪽 방향 체크박스 |
| `unit-geologist.html` | 지질학자 · 기본과 공격 모션 6장 (좌·우), 2026-12-11 시안 | 왼쪽 방향 체크박스 |
| `unit-jeweler.html` | 보석상 · 기본과 공격 모션 6장 (좌·우), 2026-12-15 시안 | 왼쪽 방향 체크박스 |
| `unit-chef.html` | 요리사 · 기본과 공격 모션 6장 (좌·우), 2026-12-15 시안 | 왼쪽 방향 체크박스 |
| `unit-sniper.html` | 저격수 · 기본과 공격 모션 6장 (좌·우), 2026-12-16 시안, 12-17 후드·투시경으로 고침 | 왼쪽 방향 체크박스 |
| `unit-beekeeper.html` | 양봉가 · 기본과 공격 모션 6장 (좌·우), 2026-12-16 시안 | 왼쪽 방향 체크박스 |
| `unit-demolition-expert.html` | 폭파 전문가 · 기본과 공격 모션 6장 (좌·우), 2026-12-17 시안. 특수공격 다이너마이트 폭발 `fx_demolition_expert_dynamite_1~4`·세로 `_v_1~4`(가로를 90° 돌림), 스킬 아이콘 `icon_skill_dynamite` | 왼쪽 방향 체크박스 |
| `unit-killer.html` | 킬러 · 기본과 공격 모션 6장 (좌·우), 2026-12-17 시안. 검은 코트·사각 선글라스·마스크, 갈색 손잡이 검정 장우산을 앞손 한 손으로 펜싱처럼 찌름. 특수공격 타겟 지정 빨간 X 표식 `fx_killer_target_1~4` (32×32, 보스 머리 위, 반복), 스킬 아이콘 `icon_skill_target` | 왼쪽 방향 체크박스 |
| `unit-seed-researcher.html` | 종자 연구원 · 기본과 공격 모션 6장 (좌·우), 2026-12-20 시안. 흰 가운·녹색 앞치마·씨앗 파우치, 초록 종자 발사기를 앞손 한 손으로 쏨. 특수공격 성장 촉진제 `fx_seed_researcher_growth_1~4` (32×32, 머리 위, 1회), 스킬 아이콘 `icon_skill_growth` | 왼쪽 방향 체크박스 |
| `unit-magician.html` | 마술사 · 기본과 공격 모션 6장 (좌·우), 2026-12-21 시안. 빨간 띠 검은 실크햇·짧은 검은 머리, 검은 연미복·흰 셔츠·빨간 나비넥타이. 카드(`weapons/card`, 직접 그린 1px 칸 그림 2배)를 앞손 한 손으로 던짐, 대기는 가슴 앞에 카드 5장 부채(`weapons/card_fan`). 특수공격 링 연결 마술 `fx_magician_link_1~4`(몸 앞)·`fx_magician_link_back_1~4`(몸 뒤) (128×128, 속박 1.5초 동안 3장 유지), 스킬 아이콘 `icon_skill_link` | 왼쪽 방향 체크박스 |
| `unit-gambler.html` | 도박사 · 기본과 공격 모션 6장 (좌·우), 2026-12-21 시안. 주황 올백 머리·선글라스, 짙은 청록 꽃무늬 하와이안 셔츠·베이지 반바지·샌들·금 목걸이·금팔찌. 돈다발(`weapons/cash`, 직접 그린 1px 칸 그림 2배)을 앞손 한 손으로 후려침, 대기는 코밑에 대고 냄새를 맡음. 특수공격 올인 `fx_gambler_allin_coin_1~4`(1배 동전)·`_cash_1~4`(2배 돈다발)·`_bag_1~4`(3배 돈주머니) (32×32, 몸 가운데, 1회, 도박 버튼을 눌러 그 배수가 나왔을 때), 스킬 아이콘 `icon_skill_allin` | 왼쪽 방향 체크박스 |
| `unit-swordsman-6f.html` | 검사 · 공격 모션 6장 (한손검 비스듬히 베기, 2026-12-24 확정, 게임 반영). 그림 `unit_swordsman_6f_1~6`, 대기 `unit_swordsman_6f_idle`(공격 6장에 안 들어감), 초당 60프레임 기준 유지 시간 3·4·3·2·4·4로 재생, 속도·쉬는 시간·멈춤 조절. 목록에는 없고 주소로 연다 (아래 `-6f` 페이지 모두 같음) | 움직임, 왼쪽 방향 체크박스 |
| `unit-archer-6f.html` | 궁수 · 공격 모션 6장 (활시위를 당겨 화살 쏘기, 2026-12-24 확정, 게임 반영). 그림 `unit_archer_6f_1~6`, 대기 `unit_archer_6f_idle`, 재생 방식은 검사 6장과 같음 | 움직임, 왼쪽 방향 체크박스 |
| `unit-farmer-6f.html` | 농부 · 공격 모션 6장 (삼지창을 두 손으로 찌르기, 2026-12-24 확정, 게임 반영). 그림 `unit_farmer_6f_1~6`, 대기 `unit_farmer_6f_idle`(원래 대기 그림에서 바깥 테두리만 4px로 맞춤), 재생 방식은 검사 6장과 같음 | 움직임, 왼쪽 방향 체크박스 |
| `unit-miner-6f.html` | 광부 · 공격 모션 6장 (곡괭이를 두 손으로 내려 찍기, 2026-12-24 확정, 게임 반영). 그림 `unit_miner_6f_1~6`, 대기 `unit_miner_6f_idle`(원래 빈손 대기 그림에서 바깥 테두리만 4px로 맞춤), 재생 방식은 검사 6장과 같음 | 움직임, 왼쪽 방향 체크박스 |
| `unit-scientist-6f.html` | 과학자 · 공격 모션 6장 (유리 플라스크 던지기, 2026-12-24 확정, 게임 반영). 그림 `unit_scientist_6f_1~6`, 대기 `unit_scientist_6f_idle`(원래 대기 그림에서 바깥 테두리만 4px로 맞춤), 재생 방식은 검사 6장과 같음 | 움직임, 왼쪽 방향 체크박스 |
| `unit-businessman-6f.html` | 사업가 · 공격 모션 6장 (서류 가방을 휘둘러 내려치기, 2026-12-24 확정, 게임 반영). 그림 `unit_businessman_6f_1~6`, 대기 `unit_businessman_6f_idle`(원래 대기 그림에서 바깥 테두리만 4px로 맞춤), 재생 방식은 검사 6장과 같음 | 움직임, 왼쪽 방향 체크박스 |
| `unit-bodyguard-6f.html` | 경호원 · 공격 모션 6장 (삼단봉을 앞 → 옆 → 뒤로 휘두르기, 2026-12-24 확정, 게임 반영). 그림 `unit_bodyguard_6f_1~6`, 대기 `unit_bodyguard_6f_idle`(원래 대기 그림에서 바깥 테두리만 4px로 맞춤), 재생 방식은 검사 6장과 같음 | 움직임, 왼쪽 방향 체크박스 |
| `unit-entomologist-6f.html` | 곤충학자 · 공격 모션 6장 (채집망으로 위에서 덮어씌우기, 2026-12-24 확정, 게임 반영). 그림 `unit_entomologist_6f_1~6`, 대기 `unit_entomologist_6f_idle`(원래 대기 그림에서 바깥 테두리만 고르게 다듬음), 재생 방식은 검사 6장과 같음 | 움직임, 왼쪽 방향 체크박스 |
| `unit-geologist-6f.html` | 지질학자 · 공격 모션 6장 (지질 망치로 땅을 두드리기, 2026-12-24 확정, 게임 반영). 그림 `unit_geologist_6f_1~6`, 대기 `unit_geologist_6f_idle`(원래 대기 그림에서 바깥 테두리만 4px로 맞춤), 재생 방식은 검사 6장과 같음 | 움직임, 왼쪽 방향 체크박스 |
| `unit-jeweler-6f.html` | 보석상 · 공격 모션 6장 (보석 한 줌을 가슴에서 앞으로 던지기, 2026-12-24 확정, 게임 반영). 그림 `unit_jeweler_6f_1~6`, 대기 `unit_jeweler_6f_idle`(원래 대기 그림과 같음), 재생 방식은 검사 6장과 같음 | 움직임, 왼쪽 방향 체크박스 |
| `unit-chef-6f.html` | 요리사 · 공격 모션 6장 (국자로 음식을 날리기, 2026-12-24 확정, 게임 반영). 그림 `unit_chef_6f_1~6`, 대기 `unit_chef_6f_idle`(원래 대기 그림에서 바깥 테두리만 4px로 맞춤), 재생 방식은 검사 6장과 같음 | 움직임, 왼쪽 방향 체크박스 |
| `unit-sniper-6f.html` | 저격수 · 공격 모션 6장 (저격총으로 조준해 쏘기, 2026-12-24 확정, 게임 반영). 그림 `unit_sniper_6f_1~6`, 대기 `unit_sniper_6f_idle`(원래 대기 자세에 길리슈트 한 벌을 입힘), 재생 방식은 검사 6장과 같음 | 움직임, 왼쪽 방향 체크박스 |
| `unit-beekeeper-6f.html` | 양봉가 · 공격 모션 6장 (벌통을 열어 벌떼를 풀어놓기, 2026-12-24 확정, 게임 반영). 그림 `unit_beekeeper_6f_1~6`, 대기 `unit_beekeeper_6f_idle`(원래 대기 그림에서 바깥 테두리만 4px로 맞춤), 재생 방식은 검사 6장과 같음 | 움직임, 왼쪽 방향 체크박스 |
| `unit-demolition-expert-6f.html` | 폭파 전문가 · 공격 모션 6장 (다이너마이트에 불을 붙여 던지기, 2026-12-24 확정, 게임 반영). 그림 `unit_demolition_expert_6f_1~6`, 대기 `unit_demolition_expert_6f_idle`(원래 대기 그림에서 바깥 테두리만 4px로 맞춤), 재생 방식은 검사 6장과 같음 | 움직임, 왼쪽 방향 체크박스 |
| `unit-killer-6f.html` | 킬러 · 공격 모션 6장 (우산 끝으로 찌르기, 2026-12-24 확정, 게임 반영). 그림 `unit_killer_6f_1~6`, 대기 `unit_killer_6f_idle`(원래 대기 그림에서 바깥 테두리만 4px로 맞춤), 재생 방식은 검사 6장과 같음 | 움직임, 왼쪽 방향 체크박스 |
| `unit-seed-researcher-6f.html` | 종자 연구원 · 공격 모션 6장 (종자 발사기로 씨앗 쏘기, 2026-12-24 확정, 게임 반영). 그림 `unit_seed_researcher_6f_1~6`, 대기 `unit_seed_researcher_6f_idle`(원래 대기 그림에서 바깥 테두리만 4px로 맞춤), 재생 방식은 검사 6장과 같음 | 움직임, 왼쪽 방향 체크박스 |
| `unit-magician-6f.html` | 마술사 · 공격 모션 6장 (카드 던지기, 2026-12-24 확정, 게임 반영). 그림 `unit_magician_6f_1~6`, 대기 `unit_magician_6f_idle`(원래 대기 그림에서 코 점을 지우고 바깥 테두리만 4px로 맞춤), 재생 방식은 검사 6장과 같음 | 움직임, 왼쪽 방향 체크박스 |
| `unit-gambler-6f.html` | 도박사 · 공격 모션 6장 (돈다발로 후려치기, 2026-12-24 확정, 게임 반영). 그림 `unit_gambler_6f_1~6`, 대기 `unit_gambler_6f_idle`(원래 대기 그림과 같음), 재생 방식은 검사 6장과 같음 | 움직임, 왼쪽 방향 체크박스 |
| `unit-motion.html` | 직업별 공격 모션 (직업마다 공격 방식과 장별 설명, 게임과 같은 순서와 시간으로 재생) | 움직임 |
| `job-skill-motion.html` | 직업 이펙트 모션 (특수공격 이펙트를 직업 그림과 겹쳐 장별 설명과 시간으로 재생, 적에게 붙는 특수공격은 맞는 적과 체력바, 쌓이는 효과 숫자, 직업 숨기기·배경 바꾸기) | 움직임 |
| `unit-base-body.html` | 기본 몸 템플릿 (좌·우) | 정적 |
| `enemy-motion.html` | 적별 이동 모션 (적마다 이동 방식과 장별 설명, 게임과 같은 순서와 시간으로 재생) | 움직임 |
| `enemy-slime.html` | 슬라임 · 기본과 이동 모션 (좌·우) | 왼쪽 방향 체크박스 |
| `enemy-slime-king.html` | 슬라임 킹 (보스) · 기본과 이동 모션 (좌·우) | 왼쪽 방향 체크박스 |
| `enemy-goblin.html` | 고블린 · 기본과 이동 모션 (좌·우) | 왼쪽 방향 체크박스 |
| `enemy-goblin-chief.html` | 고블린 족장 (보스) · 기본과 이동 모션 (좌·우), 2026-12-03 시안 | 왼쪽 방향 체크박스 |
| `enemy-orc.html` | 오크 · 기본과 이동 모션 (좌·우), 2026-12-15 시안 | 왼쪽 방향 체크박스 |
| `enemy-orc-chief.html` | 오크 대장 (보스) · 기본과 이동 모션 (좌·우), 2026-12-15 시안 | 왼쪽 방향 체크박스 |
| `enemy-skeleton.html` | 스켈레톤 · 기본과 이동 모션 (좌·우), 2026-12-22 게임 반영 | 왼쪽 방향 체크박스 |
| `enemy-golem.html` | 골렘 · 기본과 이동 모션 (좌·우), 2026-12-28 게임 반영 | 왼쪽 방향 체크박스 |
| `enemy-lich.html` | 리치 (보스) · 기본과 이동 모션 (좌·우), 2026-12-22 게임 반영 | 왼쪽 방향 체크박스 |
| `enemy-ancient-dragon.html` | 고대 드래곤 (보스) · 기본과 이동 모션 (좌·우), 2026-12-28 게임 반영 | 왼쪽 방향 체크박스 |
| `dc-lite.js` | 움직이는 미리보기용 작은 런타임 | |
| `assets/` | 보드에 쓰인 이미지 739장 (이름 규칙은 아래) | |

### 이미지 파일 이름

`assets/`의 이미지는 `units`(직업·적), `ui`(공통 UI), `effects`(이펙트), `maps`(맵), `title`(홈 화면), `story`(오프닝 스토리) 폴더로 나눴다. 파일 이름은 `<분류>_<이름>.png`로 지었다. 같은 그림이 여러 보드에 쓰이면 파일 하나를 같이 쓴다.

| 앞머리 | 폴더 | 내용 | 예 |
| --- | --- | --- | --- |
| `map_` | `maps/` | 맵 타일, 맵 오브젝트 (거대한 탑 `map_tower_colossal`, 결계석 `map_ward_stone_ok`·`_crack`·`_gone`, 웨이브 깃발 `map_wave_flag`) | `map_grass_1`, `map_path_corner` |
| `ui_` | `ui/` | 패널, 버튼, 틀 (웨이브 표지판 `ui_wave_sign`(지금 안 씀), 시간·몬스터 바 `ui_gauge_back`·`ui_gauge_fill_time`·`_monster`·`_danger`, 꾹 누르기 원 `ui_hold_ring_back`(빈 원)·`_fill`(금색), 음량 슬라이더 `ui_slider_knob`·`ui_gauge_fill_volume`, 증강 차원문 틀 `ui_augment_gate_silver`·`_gold`·`_prism`) | `ui_frame_panel` |
| `icon_` | `ui/` | UI 아이콘 | `icon_crystal`, `icon_pause`, `icon_view_prev`·`icon_view_next`(다른 사람 화면 보기. 버튼에 합친 그림은 `ui_btn_view_prev`·`_next`), 증강 종류 `icon_augment_attack`·`_economy`·`_defense`·`_summon`·`_control`·`_gamble` |
| `symbol_` | `ui/` | 조합표 기호 | `symbol_plus`, `symbol_question` |
| `fx_` | `effects/` | 이펙트 프레임 | `fx_sell_1` |
| `unit_` | `units/` | 직업 캐릭터 | `unit_archer_6f_2_left`, `unit_base_body_right` |
| `enemy_` | `units/` | 적 캐릭터 | `enemy_slime_king_move3` |
| `lobby_bg_` | `title/` | 메인화면 배경 시안 (야영지 1072×2000, 제단 944×1900, 증강 차원문 3개 `lobby_bg_gates` 944×1680(`_land`는 아래로 이어 944×2000, `_portal_1~3`은 차원문, `_swirl_mid_move`·`_swirl_side_move`는 가운데·양옆 소용돌이 32장 8×4), 예전 무한 방어 성벽 `lobby_bg_rampart` 720×1560(쓰지 않음), 오늘의 차원문 천문대 `lobby_bg_observatory` 923×2000(`_spin`은 돌리는 소용돌이 한 장). `_move`는 움직임: 모닥불 64×64·횃불 96×96 8장 가로, 소환문 176×288(성벽은 96×160) 32장 8×4. `_glow`는 깜박이는 불빛. 후보 목록은 `Design/LOBBY_BACKGROUND.md`, 배경만 보기 `lobby-bg.html`) | `lobby_bg_night` (합친 것), `lobby_bg_night_cloud` (층 하나) |
| `story_` | `story/` | 오프닝 스토리 컷 (Canva로 만든 1264×1264를 1024×1024로 줄임) | `story_1` |

- `_left`는 왼쪽을 보는 반전본이다.
- `_game`은 게임 파일(`Assets/Art/Sprites/`)을 그대로 복사한 배경 없는 그림이다. 홈 화면 미리보기처럼 캐릭터를 배경 위에 올릴 때 쓴다.
- 게임에 들어간 파일(`Assets/Art/Sprites/`)과는 따로다. 이름이 비슷해도 크기나 배경이 다를 수 있다.
