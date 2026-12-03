# BUG-071 · 오브젝트 UI 보임 현상

| 항목 | 값 |
|---|---|
| 상태 | 고침 (Play 확인 전) |
| 심각도 | 보통 |
| 발견 | 2026-12-04 01:11 |
| 해결 | 2026-12-04 |
| 씬 / 환경 | Shop · 에디터 · XR Device Simulator · 플레이 32.3s |
| 발견 커밋 | `29d6a165` (develop, 미커밋 변경 있음) |
| 해결 커밋 | `54175ce5` (DEC-055) |
| 포트폴리오 | 화면 UI 층(정렬 순서)과 "모달이 열렸는가" 판정을 한 곳(PcModalRule)으로 모아 여러 모달에서 같은 문제를 한 번에 막음 |

## 1. 증상 (문제)
- **기대**: 카드팩 오픈 시 판매진열대 UI 는 사라져야
- **실제**: 오브젝트 UI 가 그대로 남아있음

![before](../screenshots/BUG-071/before.png)

## 2. 재현 단계
1. PC 모드로 퇴근 후 카드팩을 뜯어 카드 넘기기 화면으로 들어감
2. 조준점(화면 가운데)이 카드 너머의 판매 진열대에 닿아 있음
3. 카드 위에 분홍 "판매 진열대 · 손님이 팩을 골라 가는 곳" 호버 이름표가 겹쳐 보임 (before 스크린샷)

재현율: 스크린샷 1회 (조준점이 진열대에 닿아 있으면 늘 나올 것으로 봄, 코드 근거)

## 3. 콘솔 로그
```text
[01:10:49] Warning: XR: Error setting active audio output driver. Falling back to default.
    at UnityEngine.XR.Management.XRGeneralSettings:AttemptInitializeXRSDKOnLoad ()
[01:10:49] Warning: XR: Error setting active audio output driver. Falling back to default.
    at UnityEngine.XR.Management.XRGeneralSettings:AttemptInitializeXRSDKOnLoad ()
```

## 4. 원인
- **호버 이름표가 모달을 몰랐음**: 조준점 아래 호버 카드(`PcCrosshair.UpdatePrompt` → `PcHoverInfo.Read`)는 카드 넘기기 · 개봉 결과판 · 바인더 · 계산 같은 화면이 열려 있어도 매 프레임 포인터 레이가 닿은 3D 물건의 이름을 읽어 띄웠습니다. 카드는 화면 가운데에 떠 있지만 레이는 그 뒤의 판매 진열대 콜라이더에 닿았습니다.
- **층이 맨 위였음**: 이름표 판이 슬라임 커서 캔버스(`PcUiLayers.Cursor` = 맨 위 바로 아래) 안에 있어서, 결과판 · 컴퓨터 화면(400) · 일시정지(500) 같은 모달 위로도 그려졌습니다.

## 5. 해결
- 순수 판정 `PcModalRule.BlocksWorldHover(PcKeyContext)`: 아래 키 줄이 쓰는 자리 판정이 일시정지 · 설정(Hidden) · 개봉 결과판(Result) · 카드 넘기기(Reveal) · 바인더 · 컴퓨터(Monitor) · 계산 자리(Checkout)면 true.
- `PcCrosshair`: 모달이면 호버를 읽지 않고(`PcHoverInfo.Read`를 부르지 않음), 이미 떠 있던 이름표도 같은 프레임에 숨깁니다.
- 이름표 판을 커서 캔버스에서 떼어 자기 층 `PcUiLayers.HoverLabel = 150`(자막 200 · 화면 400 · 모달 500보다 아래, overrideSorting 캔버스)에 둡니다. 판정이 빠지는 경우가 있어도 모달 위로는 뚫고 나오지 않습니다.
- 걷기 · 들기 · 꽂이 · 팩 뜯기 자리는 가리킨 물건 안내가 필요해 그대로 둡니다.
- 테스트: `PcBossChannelTests.Modal_BlocksWorldHover_AndLabelLayerSitsBelowModals`

## 6. 결과
- EditMode 714/714 통과, PC 빌드 성공 (2026-12-04). **에디터 Play 확인 전** — after 스크린샷: Shift+F9 후 /devlog bug BUG-071
- 대가: 계산 자리에서도 조준점 아래 키 안내("[좌클릭] 봉투에 담기" 등)가 꺼집니다. 키는 아래 키 줄에 그대로 있습니다.

## 7. AI 협업
- 내가 한 일: Play 중 F9로 스크린샷 · 증상 기록, 모달 때 호버 멈춤 · 라벨 정렬 순서를 모달보다 낮게 하라고 요청
- AI가 제안한 것: 모달마다 끄는 대신 키 줄 자리 판정 하나(`PcModalRule`)로 막기, 계산 자리도 모달로 묶기
- 받아들임 / 고침 / 거절 — 이유: (사용자 확인 전)
- 관련 대화: 12-04 세션 (worktree `soliloquy-speaker-dialogue-separation-4624c1`), [DEC-055](../decisions/DEC-055-PC-안내-경고는-사장님-말풍선-하나로-쓰레기는-조건부-경고-모달-때-호버-멈춤.md)

## 8. 배운 점
