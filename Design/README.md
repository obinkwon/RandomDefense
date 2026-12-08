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
| [Preview/](Preview/README.md) | 둘 다 | 시안·움직이는 미리보기 (로컬 서버로 연다) |

기획서·요구사항·직업 조합·스토리 문서는 [Planning/](../Planning/README.md)에 있다.

미리보기 열기:

```powershell
python -m http.server 8765 --directory Design/Preview
```

→ http://localhost:8765

## 원본 아티팩트

처음 만든 원본으로만 남겨 둔다. 규칙을 바꿀 때는 이 폴더만 고치며, 아티팩트는 따로 정리하기로 할 때만 고친다.

- [랜덤직업디펜스 게임 아트 가이드](https://claude.ai/artifact/CDzjQP4G558tzmo9NZ11KX): DESIGN_GUIDE, ASSET_WORKFLOW의 원본
- [랜덤직업디펜스 공통 에셋 시안](https://claude.ai/artifact/4ygj7CdBxSzBh1sEBHUc6B): 맵 타일, 공통 UI, 이펙트, "게임 에셋으로 넣는 방법" 보드
- [랜덤직업디펜스 공통 이펙트 시안](https://claude.ai/artifact/AECsTxR9qBGtAPKMsXAQjR): 옮기지 않음 (무시)
- [랜덤직업디펜스 유닛 스프라이트 시안](https://claude.ai/artifact/3n834QooZHAmmsEQVhNgF9): Preview `unit-*.html`
- [랜덤직업디펜스 적유닛 스프라이트 시안](https://claude.ai/artifact/THxC7tKB28HyBCAGFuHrtN): Preview `enemy-*.html`
- [RandomDefense 필요 아트](https://claude.ai/artifact/BjDH88WM4psFhtp5toP6Kr): DESIGN_GUIDE §7의 원본
- [랜덤 직업 디펜스 직업 밸런스 시트](https://claude.ai/artifact/QNzGBGJyJkFYGCwtXKBQxu): 캐릭터 외형·모션 입력 (지금도 기준)
