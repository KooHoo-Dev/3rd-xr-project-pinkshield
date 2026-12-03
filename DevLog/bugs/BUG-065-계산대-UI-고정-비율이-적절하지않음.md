# BUG-065 · 계산대 UI 고정 비율이 적절하지않음

| 항목 | 값 |
|---|---|
| 상태 | 고침 (Play 확인 전) |
| 심각도 | 보통 |
| 발견 | 2026-12-03 12:55 |
| 해결 | - |
| 씬 / 환경 | Shop · 에디터 · XR Device Simulator · 플레이 442.1s |
| 발견 커밋 | `842b34cf` (develop, 미커밋 변경 있음) |
| 해결 커밋 | - |
| 포트폴리오 |  |

## 1. 증상 (문제)
- **기대**: 손님의 전신과 함께 계산 하는 장면
- **실제**: 얼굴이 잘린 화면 고정으로 되어 어색함,  일반 모드에서 피규어를 집을 때 오브젝트가 갑자기 커짐

![before](../screenshots/BUG-065/before.png)
![before-2](../screenshots/BUG-065/before-2.png)

## 2. 재현 단계
1. 
2. 
3.

재현율: (미확인)

## 3. 콘솔 로그
```text
[11:58:37] Warning: Cannot throw a kinematic Rigidbody since updating the velocity and angular velocity of a kinematic Rigidbody is not supported. Disable Throw On Detach or Is Kinematic to fix this issue.
    at UnityEngine.XR.Interaction.Toolkit.XRInteractionManager:LateUpdate () (at ./Library/PackageCache/com.unity.xr.interaction.toolkit@63ca3b7ce776/Runtime/Interaction/XRInteractionManager.cs:734)
```

## 4. 원인
- 계산대 시점은 `Pc/PcCheckoutFraming.cs`가 정함. 계산대를 **40°로 내려다보고**, 계산대 부품 전체 너비(+여유)가 화면에 들어오게 카메라를 뒤로 물림 → 위에서 멀리 내려다보는 화면이라 화면 위쪽에 있는 손님 얼굴이 잘림 (추정 — 거리 로그 없이 스크린샷으로 판단).
- 스크린샷은 `842b34cf`(0-12 계산대 시점 수정 전) 기준. 0-12 수정(판 가로 아래한도 1.6m · 여백 1.25 · 거리 아래한도 1.0m)은 오히려 더 멀어지는 쪽이었음.

## 5. 해결
- `PcCheckoutFraming` 상수만 조정 (눈높이 · 가깝게): 내려다보는 각 40° → **22°**, 여유 0.3 → 0.15m, 판 가로 아래한도 1.6 → 1.2m, 여백 1.25 → 1.05, 거리 아래한도 1.0 → 0.8m, **거리 위한도 1.3m 새로** (계산대가 넓어도 더 물러나지 않음, 양 끝은 조금 잘릴 수 있음).
- 콘솔 `[PcCheckout] 계산대 시점: 거리 …` 줄에 거리 범위 · 내려다보는 각도도 찍음.
- 테스트: `PcCheckoutFramingTests`에 위한도 · 눈높이 2개 추가.

## 6. 결과
(미작성 — 고친 뒤 after 스크린샷: Shift+F9 후 /devlog bug BUG-065)

## 7. AI 협업
- 내가 한 일: 학원 PC에서 Play · F9 촬영, 기대 장면("손님 전신과 함께 계산") 적음. 집 PC에서 "가까운 눈높이 거리로" 조정 요청
- AI가 제안한 것: 각도를 낮추고 거리 위한도를 두는 상수 조정 (값은 Claude가 정함, Play로 체감 확인 필요)
- 받아들임 / 고침 / 거절 — 이유:
- 관련 대화:

## 8. 배운 점
