# BUG-027 · 불끄고 자기 눌렀는데 컴퓨터 UI 로 넘어감

| 항목 | 값 |
|---|---|
| 상태 | 고침 (Play 확인 전) |
| 심각도 | 치명 |
| 발견 | 2026-12-02 00:17 |
| 해결 | - |
| 씬 / 환경 | Shop · 에디터 · XR Device Simulator · 플레이 363.4s |
| 발견 커밋 | `20612e28` (claude/contest-pc-port-1201, 미커밋 변경 있음) |
| 해결 커밋 | - |
| 포트폴리오 | ⭐ |

## 1. 증상 (문제)
- **기대**: 불끄고 자기 눌렀을 때 다음날로 전환
- **실제**: 전환되지 않고 컴퓨터 화면 UI로 전환됨

![before](../screenshots/BUG-027/before.png)
![before-2](../screenshots/BUG-027/before-2.png)

## 2. 재현 단계
1. 
2. 
3.

재현율: (미확인)

## 3. 콘솔 로그
```text
[00:14:38] Warning: [RigTurnProbe] 입력 없이 리그가 돎: 최근 1초 -30도 (왼쪽), 왼 스틱 (0.00, 0.00) · 오른 스틱 (0.00, 0.00) | Near-Far Interactor: 쥔 것 없음 (-) | Near-Far Interactor: 쥔 것 없음 (-)
    at UnityEngine.Debug:LogWarning (object)
[00:14:42] Warning: [RigTurnProbe] 입력 없이 리그가 돎: 최근 1초 -30도 (왼쪽), 왼 스틱 (0.00, 0.00) · 오른 스틱 (0.00, 0.00) | Near-Far Interactor: 쥔 것 없음 (-) | Near-Far Interactor: 쥔 것 없음 (-)
    at UnityEngine.Debug:LogWarning (object)
[00:14:48] Warning: Importer(NativeFormatImporter) generated inconsistent result for asset(guid:6d69bdba17f93104cb6cadda284f88f6) "Assets/99. External Assets/Font/GmarketSans/GmarketSansTTFMedium SDF.asset"
    at UnityEditor.AssetDatabase:ImportAsset (string)
[00:16:49] Error: Coroutine couldn't be started because the the game object 'PackResultCards' is inactive!
    at UnityEngine.MonoBehaviour:StartCoroutine (System.Collections.IEnumerator)
[00:16:50] Warning: [RigTurnProbe] 입력 없이 리그가 돎: 최근 1초 +30도 (오른쪽), 왼 스틱 (0.00, 0.00) · 오른 스틱 (0.00, 0.00) | Near-Far Interactor: 쥔 것 없음 (-) | Near-Far Interactor: 쥔 것 없음 (-)
    at UnityEngine.Debug:LogWarning (object)
[00:16:54] Warning: [RigTurnProbe] 입력 없이 리그가 돎: 최근 1초 +30도 (오른쪽), 왼 스틱 (0.00, 0.00) · 오른 스틱 (0.00, 0.00) | Near-Far Interactor: 쥔 것 없음 (-) | Near-Far Interactor: 쥔 것 없음 (-)
    at UnityEngine.Debug:LogWarning (object)
[00:16:58] Warning: [RigTurnProbe] 입력 없이 리그가 돎: 최근 1초 -31도 (왼쪽), 왼 스틱 (0.00, 0.00) · 오른 스틱 (0.00, 0.00) | Near-Far Interactor: 쥔 것 없음 (-) | Near-Far Interactor: 쥔 것 없음 (-)
    at UnityEngine.Debug:LogWarning (object)
[00:17:24] Warning: [RigTurnProbe] 입력 없이 리그가 돎: 최근 1초 -30도 (왼쪽), 왼 스틱 (0.00, 0.00) · 오른 스틱 (0.00, 0.00) | Near-Far Interactor: 쥔 것 없음 (-) | Near-Far Interactor: 쥔 것 없음 (-)
    at UnityEngine.Debug:LogWarning (object)
[00:17:30] Warning: [RigTurnProbe] 입력 없이 리그가 돎: 최근 1초 -30도 (왼쪽), 왼 스틱 (0.00, 0.00) · 오른 스틱 (0.00, 0.00) | Near-Far Interactor: 쥔 것 없음 (-) | Near-Far Interactor: 쥔 것 없음 (-)
    at UnityEngine.Debug:LogWarning (object)
[00:17:43] Warning: [RigTurnProbe] 입력 없이 리그가 돎: 최근 1초 +31도 (오른쪽), 왼 스틱 (0.00, 0.00) · 오른 스틱 (0.00, 0.00) | Near-Far Interactor: 쥔 것 없음 (-) | Near-Far Interactor: 쥔 것 없음 (-)
    at UnityEngine.Debug:LogWarning (object)
```

## 4. 원인
PcFocusView.FindMonitor가 "모니터 화면 부모(ScreenParent) 아래 콜라이더면 모니터"로 봤는데, 화면 부모가 집 전체(Home)라 벽의 불 끄고 자기 스위치도 모니터로 잡혀 클릭이 화면 보기로 넘어감 (스위치는 눌리지 않음).

## 5. 해결
- 맞은 자리가 화면 가운데에서 "화면 대각선 절반 + 15cm" 안일 때만 모니터로 봄 (UI 히트 · 콜라이더 히트 둘 다)

## 6. 결과
(미작성 — 고친 뒤 after 스크린샷: Shift+F9 후 /devlog bug BUG-027)

## 7. AI 협업
- 내가 한 일:
- AI가 제안한 것:
- 받아들임 / 고침 / 거절 — 이유:
- 관련 대화:

## 8. 배운 점
