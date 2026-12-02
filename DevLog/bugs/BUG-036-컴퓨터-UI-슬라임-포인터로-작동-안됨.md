# BUG-036 · 컴퓨터 UI 슬라임 포인터로 작동 안됨

| 항목 | 값 |
|---|---|
| 상태 | 고침 (Play 확인 전) |
| 심각도 | 치명 |
| 발견 | 2026-12-02 11:55 |
| 해결 | 2026-12-02 |
| 씬 / 환경 | Shop · 에디터 · XR Device Simulator · 플레이 372.8s |
| 발견 커밋 | `c7b41e74` (claude/contest-pc-port-1201, 미커밋 변경 있음) |
| 해결 커밋 | `71ad81f8` (claude/contest-pc-port-1201) |
| 포트폴리오 |  |

## 1. 증상 (문제)
- **기대**: 마우스 포인터와 클릭으로 UI 버튼을 클릭하여 판매등록 및 다른 기능을
- **실제**: 마우스 포인터로 클릭해도 아무런 반응이 없음

![before](../screenshots/BUG-036/before.png)

## 2. 재현 단계
1. 
2. 
3.

재현율: (미확인)

## 3. 콘솔 로그
```text
[11:48:24] Warning: XR: Error setting active audio output driver. Falling back to default.
    at UnityEngine.XR.Management.XRGeneralSettings:AttemptInitializeXRSDKOnLoad ()
[11:48:24] Warning: XR: Error setting active audio output driver. Falling back to default.
    at UnityEngine.XR.Management.XRGeneralSettings:AttemptInitializeXRSDKOnLoad ()
[11:49:05] Error: Coroutine couldn't be started because the the game object 'PackResultCards' is inactive!
    at UnityEngine.MonoBehaviour:StartCoroutine (System.Collections.IEnumerator)
[11:53:57] Error: Coroutine couldn't be started because the the game object 'PackResultCards' is inactive!
    at UnityEngine.MonoBehaviour:StartCoroutine (System.Collections.IEnumerator)
[11:54:06] Error: Coroutine couldn't be started because the the game object 'PackResultCards' is inactive!
    at UnityEngine.MonoBehaviour:StartCoroutine (System.Collections.IEnumerator)
[11:54:15] Error: Coroutine couldn't be started because the the game object 'PackResultCards' is inactive!
    at UnityEngine.MonoBehaviour:StartCoroutine (System.Collections.IEnumerator)
[11:54:28] Error: Coroutine couldn't be started because the the game object 'PackResultCards' is inactive!
    at UnityEngine.MonoBehaviour:StartCoroutine (System.Collections.IEnumerator)
[11:54:33] Error: Coroutine couldn't be started because the the game object 'PackResultCards' is inactive!
    at UnityEngine.MonoBehaviour:StartCoroutine (System.Collections.IEnumerator)
```

## 4. 원인
- PC 화면 보기(`PcFocusView`)는 들어갈 때 입력 범위를 `PcScreenInput.Begin(navRoot)`로 넘기고, `PcScreenInput`은 그 아래 캔버스에 마우스용 `GraphicRaycaster`를 붙이고 버튼을 모아 방향키 · Enter로 고르게 함.
- 모니터는 `navRoot = HomeComputer` 오브젝트였는데, 화면 캔버스(바탕화면 · 작업 표시줄 · 창)는 그 **아래가 아니라 화면 부모(`community.parent`) 아래**에 만들어짐. 판매 · 진열 판(`SalesShowcasePage`)은 바인더 옆 판을 옮겨 온 것이라 더더욱 밖에 있음.
- 그래서 범위 안 캔버스 · 버튼이 0개 → 레이캐스터가 안 붙어 마우스 클릭 무반응, 고를 버튼이 없어 키보드도 무반응, 금 테도 안 그려짐. **BUG-032와 같은 원인** (바인더는 캔버스 자체를 넘겨 영향 없음).
- EventSystem(`XRUIInputModule`)은 원인이 아님: 마우스 입력 켜짐 · 기본 마우스 동작 대체 사용 켜짐을 확인.

## 5. 해결
- `IComputerPage.CollectRoots` · `CanvasPage`가 자기 캔버스 목록을 알려 줌 (나중에 `Add`한 판매 · 진열 판 포함)
- `HomeComputer.CollectScreenRoots`: chrome(바탕화면 · 작업 표시줄 · 옆 버튼) + 쪽마다의 캔버스
- `PcScreenInput.Begin(IReadOnlyList<Transform>)`: 여러 범위를 받음. "범위 안인가" 판정은 `InRange` 한 곳. 캔버스 · 버튼이 범위끼리 겹쳐도 한 번만(클릭 판정을 두 번 넓히지 않게). `Begin(Transform)`은 그대로 둠(바인더 · 일시정지 메뉴)
- `PcFocusView.FindMonitor`가 그 목록을 넘김. 레이캐스터를 붙였다 되돌리는 흐름 · 화면 밖 ◀▶ 빼기 · 일시정지 중 멈춤은 그대로
- 테스트: `PcRackDropTests.CanvasPage_CollectsItsCanvases`

## 6. 결과
(미작성 — 고친 뒤 after 스크린샷: Shift+F9 후 /devlog bug BUG-036)

## 7. AI 협업
- 내가 한 일:
- AI가 제안한 것:
- 받아들임 / 고침 / 거절 — 이유:
- 관련 대화:

## 8. 배운 점
