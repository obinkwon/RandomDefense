# Design

게임 아트를 만들고 Unity에 넣을 때 따르는 규칙과 미리보기 모음이다. 2026-12-08부터 이 폴더가 기준이다 (예전 `Guide/` 문서를 옮겨 정리하고 지웠다).

| 문서 | 누가 보나 | 내용 |
| --- | --- | --- |
| [DESIGN_GUIDE.md](DESIGN_GUIDE.md) | 모두 | 처음 볼 문서. 세계관·톤, 원칙, UI 조립, 금지 규칙, 필요 아트 현황 |
| [STYLE_GUIDE.md](STYLE_GUIDE.md) | 아트 제작자 | 직업·적·아이콘·패널·이펙트·맵 타일 그림체 규칙, 완성 전 확인 목록 |
| [COLOR_PALETTE.md](COLOR_PALETTE.md) | 아트 제작자 | 의미 색, 등급 색, UI 글자 색, 마나 파랑, 맵 팔레트 |
| [PIXEL_RULES.md](PIXEL_RULES.md) | 둘 다 | 캔버스 크기, PPU, 피벗, 외곽선, 투명도, 프레임 |
| [ASSET_WORKFLOW.md](ASSET_WORKFLOW.md) | 둘 다 | 에셋 하나를 만들어 미리보기에 넣기까지, PixelLab 사용 규칙 |
| [PUBLISHING_GUIDE.md](PUBLISHING_GUIDE.md) | Unity 작업자 | 폴더·이름, 임포트 설정, 9-slice, 프리팹, 세로형 HUD, 폰트 |
| [REFERENCE_INDEX.md](REFERENCE_INDEX.md) | 둘 다 | 기준 이미지, 미리보기 페이지, 파일 위치, 맵 글자 |
| [BGM_GUIDE.md](BGM_GUIDE.md) | 둘 다 | 배경음 분위기, 파일 규칙, PixelLab으로 만드는 순서, 게임에 넣기 |
| [SFX_GUIDE.md](SFX_GUIDE.md) | 둘 다 | 효과음 규칙: 소리 목록, 파일 규칙, 겹침 제한, 만드는 순서 |
| [LOBBY_BACKGROUND.md](LOBBY_BACKGROUND.md) | 디자인 | 메인화면 배경 후보와 조건 |
| [Preview/](Preview/README.md) | 둘 다 | 시안·움직이는 미리보기 (로컬 서버로 연다) |

기획서·요구사항·직업 조합·스토리 문서는 [Planning/](../Planning/README.md)에 있다.

미리보기 열기:

```powershell
python -m http.server 8765 --directory Design/Preview
```

→ http://localhost:8765

## 밸런스 시트

캐릭터 입력은 [랜덤 직업 디펜스 직업 밸런스 시트](https://claude.ai/artifact/QNzGBGJyJkFYGCwtXKBQxu)를 본다. 외형은 '외형 이미지' 시트, 직업 공격 모션과 적 이동 모션은 '공격/이동 이미지' 시트에 있다.
