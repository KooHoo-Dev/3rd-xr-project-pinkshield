# BUG-072 · UI 정보가 여기서 너무 튀어나옴

| 항목 | 값 |
|---|---|
| 상태 | 고침 (Play 확인 전) |
| 심각도 | 보통 |
| 발견 | 2026-12-04 01:13 |
| 해결 | 2026-12-04 |
| 씬 / 환경 | Shop · 에디터 · XR Device Simulator · 플레이 134.9s |
| 발견 커밋 | `29d6a165` (develop, 미커밋 변경 있음) |
| 해결 커밋 | `54175ce5` · `793bf542` (DEC-055) |
| 포트폴리오 | 여러 시스템이 각자 띄우던 안내를 우선순위 큐 하나(PcBossQueue)로 모아 "한 번에 한 마디" — 같은 신호는 그대로, PC 그리기만 바꿈 |

## 1. 증상 (문제)
- **기대**: 차례차례 UI 등장하여 정보 전달이 중첩되지 않고 잘 이어짐
- **실제**: 쓰레기가 하나 떨어지자 같은 내용이 다섯 군데에 동시에 뜸 — 왼쪽 위 `치울 곳 1군데!` 배지, 할 일 카드(쓰레기 줍기 + [시간 멈춤]), 위 가운데 빨간 경고 띠, 오른쪽 보라 테스트 판에 다시 적힌 같은 알림, 아래 사장님 말풍선 (before 스크린샷)

![before](../screenshots/BUG-072/before.png)

## 2. 재현 단계
1. PC 모드 1일차 영업 중 계산 자리에 있음
2. 바닥에 쓰레기가 생김 (튜토리얼 쓰레기 단계)
3. 위 다섯 곳에 같은 안내가 동시에 뜸

재현율: 스크린샷 1회 (쓰레기가 생길 때마다 같은 경로, 코드 근거)

## 3. 콘솔 로그
```text
[01:10:49] Warning: XR: Error setting active audio output driver. Falling back to default.
    at UnityEngine.XR.Management.XRGeneralSettings:AttemptInitializeXRSDKOnLoad ()
[01:10:49] Warning: XR: Error setting active audio output driver. Falling back to default.
    at UnityEngine.XR.Management.XRGeneralSettings:AttemptInitializeXRSDKOnLoad ()
```

## 4. 원인
안내를 띄우는 곳이 여러 개이고 서로 차례를 몰랐습니다.
- `CleanupDirector`가 쓰레기를 만들면 알림(`RaiseNotice`)을 내고, 이 알림을 **위 알림 띠**(`PcNoticeBar`)와 **보라 테스트 판**(`PhaseDebugPanel`의 마지막 알림 줄)이 각자 받아 그렸습니다.
- **상태 카드**(`PcStatusBar`)는 남은 청소 수를 매 프레임 읽어 `치울 곳 N군데!` 배지를 영업 내내 띄웠습니다 (마감 청소 때는 벽 시계 `ShopTimerBoard`에도 같은 메모).
- 튜토리얼은 대사를 **아래 자막**에, 할 일을 **왼쪽 위 할 일 카드**(`PcObjective`)에 따로 띄웠고, 할 일이 없을 때는 **다음 할 일 판**(`PcNextStepBar`)이 같은 자리를 채웠습니다.
- 보라 테스트 판은 에디터에서 열린 채 시작해 화면 오른쪽 위 HUD와 겹쳐 보였습니다 (Release 빌드에서는 숨기는 코드가 빠져 열린 채였음).

## 5. 해결
- **채널 하나**: 아래 말풍선을 사장님 말풍선 한 줄로 (`PcSubtitle` + 순수 차례 `PcBossQueue`). 튜토리얼 단계는 마칠 때까지 남고, 경고 · 알림 · 사장님 한마디는 한 번에 하나(경고 > 알림, 같은 급은 먼저 온 것). 할 일 줄은 같은 말풍선 안에 `▶ …` → `✓ 완료!` (`PcTutorialCaption.Compose`).
- **겹친 HUD 없앰**: 왼쪽 위 치울 곳 배지 · 할 일 카드 · 다음 할 일 판, 위 알림 띠(알림은 말풍선 차례로 넘김), 보라 판의 알림 다시 적기 · 벽 시계 치울 곳 메모(PC만). 보라 판은 PC에서 닫힌 채 시작(`PcDebugPanelToggle`, 열기는 일시정지 메뉴).
- **쓰레기는 조건부 경고**: 쓰레기 생김 알림은 PC에서 띄우지 않고, `TrashNagRule` + `PcTrashNag`가 쓰레기가 남아 있을 때 ① 첫 물건 찍기(계산 시작) ② 새 쓰레기 뒤 20초 방치 ③ 퇴근 버튼(`GameMoment.ClockOutTried`)에만 사장님 경고. 때마다 쿨타임 30초, 방치 경고는 새 쓰레기마다 한 번.
- 추가 (`793bf542`): 튜토리얼 시간 멈춤(`IsHeld`)은 Time.timeScale을 쓰지 않아 방치 시간이 계속 흘렀음 → 튜토리얼이 직접 쓰레기를 가르치는 동안 경고가 그 대사를 덮을 수 있었음. 시간 멈춤 · 일시정지 동안은 세지도 말하지도 않게.
- 테스트: `PcBossChannelTests` (말풍선 차례 3 · 할 일 합치기 · 옵션 · 쓰레기 경고 2 · 디버그 판)

## 6. 결과
- EditMode 714/714 통과, PC 빌드 성공 (2026-12-04). **에디터 Play 확인 전** — after 스크린샷: Shift+F9 후 /devlog bug BUG-072
- 대가: 좋은 소식 알림은 튜토리얼 단계가 이어지면 기다리다(8초) 버려질 수 있습니다. 할 일 줄이 대사와 한 말풍선에 들어가 말풍선이 한두 줄 길어집니다.

## 7. AI 협업
- 내가 한 일: Play 중 F9로 스크린샷 기록, 겹친 UI 제거 · 사장님 말풍선 단일 채널 · 쓰레기 조건부 경고(계산 · 20초 · 퇴근) · 도배 방지를 요청
- AI가 제안한 것: 우선순위 차례 `PcBossQueue`(경고가 튜토리얼 단계를 잠깐 덮고 끝나면 단계로 돌아옴), "오른쪽 위 중복 문구"를 보라 판의 알림 다시 적기로 판단, 퇴근은 막지 않고 경고만, 튜토리얼 시간 멈춤 동안 경고 멈춤
- 받아들임 / 고침 / 거절 — 이유: (사용자 확인 전)
- 관련 대화: 12-04 세션 (worktree `soliloquy-speaker-dialogue-separation-4624c1`), [DEC-055](../decisions/DEC-055-PC-안내-경고는-사장님-말풍선-하나로-쓰레기는-조건부-경고-모달-때-호버-멈춤.md)

## 8. 배운 점
