# 배경음(BGM) 규칙

배경음을 만들고 게임에 넣을 때 따르는 규칙이다. 기준일 2026-12-29. 곡은 PixelLab 음악 생성(Tier 2 이상)으로 만든다.

## 1. 화면별 곡

| 화면 | 분위기 | 파일 | 상태 |
| --- | --- | --- | --- |
| 홈 화면 (타이틀) | "빰빰빠밤" 하는 가볍고 씩씩한 팡파르. 트럼펫·호른이 부르고 현악기 뜯는 소리와 나무 피리가 답한다. 작은 북으로 통통 튀는 행진. 라장조, 108BPM | `bgm_title.ogg` (29초) | **확정**, 2026-12-30 게임 반영. 예전 곡 `bgm_title.wav`(2026-12-26)는 쓰지 않음 |
| 메인화면 (싱글, 해 진 야영지) | 모닥불 앞에서 쉬는 조용하고 신비로운 밤. 기타·낮은 나무 피리·하프·낮은 현악기·가벼운 손북. 라단조, 약 75BPM | `bgm_lobby_single.ogg` (74초) | **확정**, 2026-12-29 게임 반영 |
| 메인화면 (멀티, 소환 제단) | 신비롭고 따뜻한 기다림. 높은 첼레스타·수정 종만으로 작게 시작하고 첼로·하프·낮은 북이 들어온다. 라단조, 92BPM으로 주문 | `bgm_lobby_multi_intro.ogg` (앞부분 43초, 한 번만) + `bgm_lobby_multi.ogg` (반복 81초). 미리보기는 둘을 이어 붙인 `bgm_lobby_multi_full.ogg` | **확정**, 2026-12-30 게임 반영 |
| 메인화면 (오늘의 차원문, 달의 천문대) | 별이 뜬 밤하늘, 호기심과 운명. 오르골·유리종·피치카토·하프·시계태엽 소리, 뒤에 옅은 신시사이저. 라단조에 밝은 장조가 살짝, 느린 왈츠(3/4), 88BPM으로 주문 | `bgm_lobby_daily.ogg` (63초) | **확정**, 2026-12-30 게임 반영 |
| 메인화면 (증강, 세 갈래 차원문) | 알쏭달쏭, 뭐가 나올지 모르는 호기심. 현악기 뜯는 소리가 살금살금 걷고, 낮은 클라리넷이 묻고 나무 피리가 끝맺지 않은 채 답한다. 하프·마림바·가벼운 손 타악기. 오르골·종소리는 다른 모드와 겹쳐서 뺀다. 라단조, 84BPM, 4/4 | `bgm_lobby_augment_intro.ogg` (앞부분 45초, 한 번만) + `bgm_lobby_augment.ogg` (반복 46초). 미리보기는 둘을 이어 붙인 `bgm_lobby_augment_full.ogg` | **확정**, 2026-12-31 게임 반영 (주문 문장은 [§7](#7-주문-문장)) |
| 게임 플레이 (웨이브 전투) | 귀엽고 경쾌한 긴장감. 현악기 뜯는 소리와 기타가 통통 튀는 반주, 손북 행진, 나무 피리와 호른이 짧은 멜로디를 주고받는다. 라단조, 112BPM | `bgm_game_intro.ogg` (앞부분 47초, 한 번만) + `bgm_game.ogg` (반복 68초). 미리보기는 둘을 이어 붙인 `bgm_game_full.ogg` | **확정**, 2026-12-30 게임 반영, 앞부분은 2026-12-31 추가 |

새 곡을 만들면 이 표에 한 줄 더한다.

## 2. 음악 규칙

- 톤은 게임 그림과 같다. 약간 가볍고 따뜻한 판타지. 무섭거나 슬프지 않게 ([DESIGN_GUIDE](DESIGN_GUIDE.md) §1).
- **노래(목소리)는 넣지 않는다.** 가사 없는 합창 소리도 안 된다. `style`에 합창을 적지 않고 `exclude`에 `choir`를 넣는다.
- 오래 들어도 지치지 않게 한다. 악기는 5개 안팎, 멜로디는 단순하게. 갑자기 커지는 곳, 큰 심벌즈, 날카로운 소리는 넣지 않는다.
- 악기는 어쿠스틱(기타, 피리, 하프, 현악기, 북)을 쓴다. 전자 기타와 신시사이저 멜로디는 쓰지 않는다.
- 곡끼리 이어지게 라단조를 기본으로 한다. 홈 화면만 밝은 팡파르라 라장조다 (으뜸음은 같은 레). 메인화면을 라장조로 만들었다가 라단조로 바꿨다 (2026-12-29). PixelLab이 주문한 조를 안 지킬 때가 있으니 만든 뒤 잰다. `style`을 "In D minor throughout"으로 시작하고 화음(Dm, Bb, Gm, Am)을 적고, `exclude`에 `major key, cheerful, bright`를 넣고, `style_weight` 0.75로 하면 잘 지킨다.
- 빠르기: 쉬는 화면 70~90BPM, 전투 100~130BPM, 보스 130~150BPM.
- 발소리, 불 소리 같은 효과음은 곡에 섞지 않는다.

## 3. 파일 규칙

| 항목 | 값 |
| --- | --- |
| 이름 | `bgm_<화면>.ogg`. 메인화면은 모드별로 나눈다: 싱글 `bgm_lobby_single`, 멀티 `bgm_lobby_multi`, 증강 `bgm_lobby_augment`, 오늘의 차원문 `bgm_lobby_daily`. 시안은 뒤에 번호를 붙인다 (`bgm_lobby_multi_1`) |
| 형식 | OGG, 48kHz, 스테레오. MP3는 앞뒤에 빈 소리가 붙어 반복할 때 끊기므로 넣지 않는다 |
| 길이 | 반복 구간 60~80초. 마디 중간에서 자르지 않는다 |
| 크기 | **-20 LUFS** (귀에 들리는 크기, 0.2까지 차이 허용). 곡마다 같게 해서 화면을 옮길 때 갑자기 커지지 않고 효과음이 묻히지 않게 한다. PixelLab 곡은 -14 LUFS쯤으로 크게 나오니 `level_bgm.py`로 낮춘다 |
| 홈 화면 예외 | 약 30초. 앞에 조용한 시작 없이 첫 박자부터 바로 나오고, 끝맺은 뒤 처음부터 다시 튼다 (반복 곡으로 바꾸지 않는다). `TitleScreen`이 직접 틀고, 스토리 중에는 멈추며, 화면이 어두워질 때 함께 줄인다 |
| 게임 플레이 예외 | **-24 LUFS**. 효과음이 앞에 들리도록 다른 화면보다 4dB 작게 한다. 효과음이 잘 들리는 1.5~5kHz를 3dB 비우고, 순간적으로 튀는 소리를 누른다 (`level_bgm.py ... --game`). 나중에 넣을 효과음은 이 곡과 함께 틀어 보고 크기를 정한다. 곡을 다시 키우지 않는다 |
| 크기 변화 | 5초씩 재서(RMS) 가장 큰 곳과 작은 곳의 차이가 6dB 안 |
| 반복 | 파일 전체가 끊김 없이 반복돼야 한다. `BgmPlayer`가 파일을 통째로 반복하므로 앞부분(intro)과 끝부분(outro)은 넣지 않는다. 시작을 살릴 곡만 앞부분을 `bgm_<화면>_intro.ogg`로 따로 두고, 둘을 이어 붙여 잰 크기로 **같은 비율만큼** 낮춘다 (따로 맞추면 이음새에서 크기가 튄다) |

## 4. 만드는 순서

1. `create_music`으로 2곡을 만든다 (10회). `length_s` 85, 노래 없음 (반복 구간은 주문보다 짧게 나온다. 90은 67~83초, 85는 69~74초, 70은 44~54초였다).
   - `style`: 어느 화면인지, 악기마다 맡은 일, 분위기, "Steady volume throughout, sparse arrangement that stays in the background"를 영어로 적는다.
   - `exclude`: `choir, fade out, loud cymbals, epic drums, electric guitar, synth lead, sudden dynamics, sound effects`. 전투·보스 곡은 `epic drums`를 뺀다.
   - 가수, 작곡가, 다른 게임 이름은 적지 않는다.
2. 두 곡을 미리보기에 넣고, **서로 다른 점을 알려 준 뒤 사용자가 고르게 한다.** 고르기 전에는 다음으로 넘어가지 않는다.
   - 파일을 재서 표로 비교한다: 조, 빠르기, 시작 부분, 음이 얼마나 잦은지, 크기(LUFS)와 5초 단위 음량 차이. 거의 같은 항목은 한 줄로 줄인다.
   - 추천 하나와 까닭을 적는다. 잰 값은 추정이고 직접 들은 것이 아니라고 밝힌다.
   - 이때는 원본 MP3를 임시로 넣어도 된다 (§3의 예외). 반복 곡이 나오면 지운다.
3. 사용자가 고른 곡을 `make_music_loop`로 반복 곡으로 만든다 (2개, 4회).
   - **"matches a recording in its catalog"로 거절되면 그 곡은 버린다.** 이미 있는 음원과 비슷하다는 뜻이라, 루프뿐 아니라 원본도 게임에 쓰지 않는다.
4. `get_music`의 `loop files`를 받아 `loop.ogg`만 쓴다. `Design/Preview/assets/bgm/level_bgm.py`로 -20 LUFS로 맞춘다 (쓰는 법은 파일 맨 위). 다시 저장할 때마다 음질이 조금 떨어지니 늘 받은 원본에서 만든다.
5. §3의 음량과 이음새를 확인한다.
6. `Design/Preview/assets/bgm/`에 넣고 §1 표와 [Preview/README](Preview/README.md)를 고친다.
7. 반복 곡 2개도 서로 다른 점을 알려 준다. 사용자가 들어 보고 고르면 게임에 넣는다. 고르지 않은 시안은 지운다.

## 5. 게임에 넣기

- 고른 파일을 `Assets/Audio/`에 §3의 이름으로 넣는다 (메인화면은 모드별 이름). 같은 화면의 옛 파일이 있으면 그 `.meta`의 이름만 바꿔 이어 쓴다. guid가 같아서 씬 연결이 유지된다.
- 에디터 스크립트에 적힌 파일 경로도 바꾼다 (메인화면은 `LobbySetup.AddBackground`).
- 재생은 `BgmPlayer`를 씬마다 하나 둔다. 음량은 설정 창의 배경음 슬라이더를 따른다. 게임 플레이는 `GameManager`가 시작할 때 `Play(0)`을 부른다 (HUD 배치가 `HUD`에 단다). 메인화면은 모드를 고를 때 `LobbyScreen`이 `Play(모드)`를 부르고, `songs`(모드 순서)의 곡이 나온다. 앞부분(`intro`)은 한 번만 틀고 `loop`를 반복한다. 비워 둔 모드는 소리가 없다.

## 6. 만든 기록

| 날짜 | 곡 | PixelLab 곡 id | 생성 |
| --- | --- | --- | --- |
| 2026-12-31 | 고르지 않은 `bgm_lobby_augment_5` / `bgm_lobby_augment` 확정 (`_6`. 3번을 반복 곡으로 변환. `intro.ogg`와 `loop.ogg`를 이어 붙임. 5번은 2215741번째 샘플, 6번은 2147753번째 샘플부터 반복) | `8df0117d-495f-4f4b-941b-520bb1743aec` / `bd050eb3-14fb-4a3f-962c-01165ffdbc1e` (원본 `76118dab-3c94-4df7-b1a0-a28cdf8f65eb`) | 4회 |
| 2026-12-31 | `bgm_lobby_augment_3` / `_4` (원본, 반복 곡 변환 전. 알쏭달쏭한 느낌. 3번을 고름) | `76118dab-3c94-4df7-b1a0-a28cdf8f65eb` / `6f977299-0482-467f-8d1e-9ad61a15a88a` | 10회 |
| 2026-12-31 | 고르지 않은 `bgm_lobby_augment_1` / `_2` (원본. 설렘과 결의 느낌이라 다시 만듦) | `7a117f1a-5316-4f21-a9c7-634ee58cf799` / `afb647c7-2e33-43c1-8142-6ec1ffe6fdc3` | 10회 |
| 2026-12-31 | `bgm_game_intro` (확정 곡의 `intro.ogg`. 필터·누르는 기준·키우는 비율은 `bgm_game`과 같게. 미리보기용 `_full`은 2269240번째 샘플, 47.276초부터 반복) | `c00223e5-6191-418f-ae9e-325c787e5583` | 0회 |
| 2026-12-30 | `bgm_game` (68초, 확정) / 고르지 않은 75초 | `c00223e5-6191-418f-ae9e-325c787e5583` / `2460bc96-8eea-4810-8d3c-ab4c0026b215` (원본 `c07eae6a-1957-4ccb-9841-e2141e8b0ccb`, 고르지 않은 원본 `21bd8d05-58e0-48bc-98f2-c977f33380a3`) | 14회 |
| 2026-12-30 | `bgm_title` (확정) / 고르지 않은 곡 | `d1ee1703-6f20-403d-9a2e-4a33e9e58736` / `ef49cb2b-051a-496e-9767-9272ac1bf00e` | 10회 |
| 2026-12-29 | 버림: 북 위주 홈 화면 곡. 무거워서 팡파르로 다시 만듦 | `de29cac9-2ed8-40ea-a40e-258ff9ff54fe` / `c6490cdc-dcd5-4eb3-9f65-bcd3a1e9d78b` | 10회 |
| 2026-12-29 | 버림: 홈 화면 "두둥" 효과음 | `b63d032f-8781-4e38-831a-9c21c860e689`, 저음 `26a54646-dc7e-40cc-9afd-8bd8d46e9f02` | 4회 |
| 2026-12-29 | `bgm_lobby_single` (74초, 확정) / 고르지 않은 69초 | `72937582-a03c-4ff9-890f-20af4e6118fd` / `e4369765-fd5b-406a-8f68-5451edf7ef90` (원본 `6fb33fcb-d3fc-4fc2-92ab-f6f108e1c5c1`, 고르지 않은 원본 `8e51deca-4667-4d51-9fa3-3e148f4c9f02`) | 14회 |
| 2026-12-29 | 버림: 54초·44초라 짧음 | `ed76b946-2b51-4f50-a278-890d8af8178a` / `e755c7e5-50b9-48fc-91db-caf644821ab1` (원본 `84d6271b-3135-4924-a6fc-ffe2c4bf9540`) | 14회 |
| 2026-12-29 | 버림: 80초·67초. 새 규칙으로 다시 만듦 | `d4d68345-8bbe-4470-a432-b8417636c638` / `fe0b2fb0-c1d9-4a5a-9852-dd827d1a285f` (원본 `bb23146a-de7d-473d-a2b6-c3a314c42afb`) | 14회 |
| 2026-12-29 | `bgm_lobby_multi_1` / `_2` (원본, 반복 곡 변환 전) | `2deafa45-482d-4180-8f80-5b9cd3d3bff0` / `8c6ad53b-3586-4c0f-a1c4-29a55f2a41b6` | 10회 |
| 2026-12-29 | `bgm_lobby_multi_3` / `_4` (원본, 반복 곡 변환 전. 합창 빼고 라단조 강하게) | `ed141c80-e4f2-412a-8957-9beed05c818e` / `d2ed27bf-0e01-472f-9a86-8be5bc484b53` | 10회 |
| 2026-12-29 | `bgm_lobby_multi_5` / `_6` (원본, 반복 곡 변환 전. 시작은 1·2번처럼, 긴 화음도 뺌) | `1b086517-4244-49ab-a336-a3e3ba48748f` / `6dd92990-d600-4c4e-9580-97f014d038de` | 10회 |
| 2026-12-29 | 고르지 않은 `bgm_lobby_multi_7` / `_8` (5번을 반복 곡으로 변환. 종소리 대목이 맨 앞에 오게 17번째 마디 뒤, 약 43초부터 돌려 놓음) | `4a91f066-5351-4e87-9e6c-e636b0aca760` / `56345de8-aa2f-4885-ba8a-9454bbce997b` (원본 `1b086517-4244-49ab-a336-a3e3ba48748f`) | 4회 |
| 2026-12-30 | `bgm_lobby_multi` 확정 (`_7`의 `intro.ogg`와 돌려 놓지 않은 `loop.ogg`. 미리보기용 `_full`은 2048557번째 샘플, 42.678초부터 반복) | `4a91f066-5351-4e87-9e6c-e636b0aca760` | 0회 |
| 2026-12-29 | `bgm_lobby_daily_1` / `_2` (원본, 반복 곡 변환 전. 1번을 고름) | `637861c7-df36-40ec-955f-99edb0b46d6a` / `c42e758b-9512-42c6-b1b0-77d557ceb8fd` | 10회 |
| 2026-12-30 | `bgm_lobby_daily` (63초, 확정) / 고르지 않은 63초 (1번을 반복 곡으로 변환. `loop.ogg`만 씀) | `8821e8ee-3162-44b4-9629-e9b919e9d62b` / `90a81376-0b2c-4966-8797-7f36cd8951f0` (원본 `637861c7-df36-40ec-955f-99edb0b46d6a`) | 4회 |
| 2026-12-29 | 버림: 라장조라 라단조로 다시 만듦 | `c6927379-4f18-4e7f-86fd-877c010f572c` / `f6057fbe-e963-4ca0-89fd-b844c53fbe16` (원본 `90ed9b0a-7ced-4f76-864e-795622778d76`) | 14회 |
| 2026-12-29 | 버림: 기존 음원과 비슷하다고 거절됨 | `1b1d7fab-7865-490c-8385-7e23a2c3a0c9` | 위에 포함 |

## 7. 주문 문장

### 증강 모드 메인화면 `bgm_lobby_augment`

2026-12-31 시안 3·4번에 쓴 문장. `length_s` 85, `style_weight` 0.75, 노래 없음.

`style`:

```text
In D minor throughout, staying in one key from start to end, chords Dm, Gm, Bb, A. Main menu music for a fantasy defense game: three mysterious portals float in the night sky and nobody knows what will come out. Curious, puzzling and playful, like peeking into a mystery box. 84 BPM, 4/4. Tiptoeing pizzicato strings play a sneaky, slightly syncopated bass pattern. A low clarinet asks a short winding question with chromatic neighbor notes, and a wooden flute answers with a phrase that stops on an unresolved note. Harp adds small rising ripples like something about to appear. Soft marimba and light hand percussion tick quietly, with little pauses that leave you guessing. Whimsical and mysterious, warm, not scary, not sad. Steady volume throughout, sparse arrangement that stays in the background.
```

`exclude`:

```text
choir, vocals, key change, major key, cheerful, bright, horror, fade out, loud cymbals, epic drums, electric guitar, synth lead, sudden dynamics, sound effects, music box, celesta, bells
```
