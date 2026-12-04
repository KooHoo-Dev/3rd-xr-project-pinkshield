# BUG-071 · 오브젝트 UI 보임 현상

| 항목 | 값 |
|---|---|
| 상태 | 고침 (Play 확인 전) |
| 심각도 | 보통 |
| 발견 | 2026-12-04 01:11 |
| 해결 | 2026-12-04 |
| 씬 / 환경 | Shop · 에디터 · XR Device Simulator · 플레이 32.3s |
| 발견 커밋 | `29d6a165` (develop, 미커밋 변경 있음) |
| 해결 커밋 | `54175ce5` (DEC-055), 보탬 `2cddd439` |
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
- **보탬 (1차 수정 뒤 코드 점검에서 찾은 빈틈, Play 재현은 아님)**:
  - **판정이 한 프레임 늦을 수 있었음**: 1차 수정은 아래 키 줄(`PcKeyDock.Context`)이 기억한 자리만 봤습니다. 키 줄과 커서는 둘 다 `LateUpdate`에서 갱신하는데 둘 중 누가 먼저 도는지 정해져 있지 않아, 커서가 먼저 돌면 넘기기에 들어간 첫 프레임은 아직 "걷기"로 읽혔습니다. HUD(`PcHud`)가 없으면 아예 막지 못했습니다.
  - **카드 묶음을 늦게 찾았음**: `PcRig`가 `CardRevealer`를 30프레임마다 한 번씩만 찾아, 첫 개봉 때 넘기기 판정(`hand.Revealing`)이 늦을 수 있었습니다.
  - **커서는 계속 반응했음**: 넘기기 · 결과판 중에도 슬라임 커서가 뒤쪽 3D 물건에 "잡을 수 있음" 얼굴로 반응했습니다.

## 5. 해결
- 순수 판정 `PcModalRule.BlocksWorldHover(PcKeyContext)`: 아래 키 줄이 쓰는 자리 판정이 일시정지 · 설정(Hidden) · 개봉 결과판(Result) · 카드 넘기기(Reveal) · 바인더 · 컴퓨터(Monitor) · 계산 자리(Checkout)면 true.
- `PcCrosshair`: 모달이면 호버를 읽지 않고(`PcHoverInfo.Read`를 부르지 않음), 이미 떠 있던 이름표도 같은 프레임에 숨깁니다.
- 이름표 판을 커서 캔버스에서 떼어 자기 층 `PcUiLayers.HoverLabel = 150`(자막 200 · 화면 400 · 모달 500보다 아래, overrideSorting 캔버스)에 둡니다. 판정이 빠지는 경우가 있어도 모달 위로는 뚫고 나오지 않습니다.
- 걷기 · 들기 · 꽂이 · 팩 뜯기 자리는 가리킨 물건 안내가 필요해 그대로 둡니다.
- 테스트: `PcBossChannelTests.Modal_BlocksWorldHover_AndLabelLayerSitsBelowModals`
- **보탬 (`2cddd439`)**:
  - `PcModalRule.BlocksWorldHover(dockContext, revealing, resultShown)`: 키 줄 자리에 더해 넘기는 중(`hand.Revealing` = `CardRevealer.IsBusy`, `PcRig`가 `Update`에서 넣음) · 팩 결과판(`PcPackResultView.Visible`)을 그 프레임 값으로 직접 봅니다.
  - `PcCrosshair.ClearHover()`: 모달에 들어가는 프레임에 이름표를 숨기고 가리킨 대상 기억(`promptShown`)도 비웁니다. 모달이 끝나면 다시 읽어 새로 띄웁니다.
  - `PcModalRule.IgnoresWorldTargets`: 넘기기 · 결과판 · 일시정지 동안 커서가 뒤쪽 3D 물건에 반응하지 않습니다. 계산 자리는 스캐너 · 상품을 직접 다뤄 그대로 둡니다.
  - `PcRig`가 `CardRevealer`를 `Start`에서 바로 찾아 둡니다.
  - 테스트: `PcModalHoverTests` 4개 (키 줄이 늦어도 막는지 · 막지 않을 자리 · 계산 자리 커서 · `ClearHover`)

## 6. 결과
- EditMode 714/714 통과, PC 빌드 성공 (2026-12-04). **에디터 Play 확인 전** — after 스크린샷: Shift+F9 후 /devlog bug BUG-071
- 보탬 뒤 EditMode 718/718 통과 (2026-12-04). 역시 **Play 확인 전** — 진열대를 가리켜 이름표를 띄운 채 개봉에 들어가 바로 사라지는지, 결과판을 닫은 뒤 다시 나오는지 볼 것
- 대가: 계산 자리에서도 조준점 아래 키 안내("[좌클릭] 봉투에 담기" 등)가 꺼집니다. 키는 아래 키 줄에 그대로 있습니다.

## 7. AI 협업
- 내가 한 일: Play 중 F9로 스크린샷 · 증상 기록, 모달 때 호버 멈춤 · 라벨 정렬 순서를 모달보다 낮게 하라고 요청
- AI가 제안한 것: 모달마다 끄는 대신 키 줄 자리 판정 하나(`PcModalRule`)로 막기, 계산 자리도 모달로 묶기
- 받아들임 / 고침 / 거절 — 이유: (사용자 확인 전)
- 관련 대화: 12-04 세션 (worktree `soliloquy-speaker-dialogue-separation-4624c1`), [DEC-055](../decisions/DEC-055-PC-안내-경고는-사장님-말풍선-하나로-쓰레기는-조건부-경고-모달-때-호버-멈춤.md)

## 8. 배운 점
