# BUG-066 · 카드 결과도 UI canvas 에서 바로 나오게 할것 (제안)

| 항목 | 값 |
|---|---|
| 상태 | 열림 |
| 심각도 | 보통 |
| 발견 | 2026-12-03 12:59 |
| 해결 | - |
| 씬 / 환경 | Shop · 에디터 · XR Device Simulator · 플레이 597.9s |
| 발견 커밋 | `842b34cf` (develop, 미커밋 변경 있음) |
| 해결 커밋 | - |
| 포트폴리오 |  |

## 1. 증상 (문제)
- **기대**: 카드 10팩을 개봉한 직후 카드 팩 개봉 결과를 바로 확인할 수 있음
- **실제**: 못움직이는 상황에서 계산대 앞 고정 UI 에서만 카드팩 개봉결과를 보게 되어서 불편함

![before](../screenshots/BUG-066/before.png)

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
(미작성)

## 5. 해결
(미작성)

## 6. 결과
(미작성 — 고친 뒤 after 스크린샷: Shift+F9 후 /devlog bug BUG-066)

## 7. AI 협업
- 내가 한 일:
- AI가 제안한 것:
- 받아들임 / 고침 / 거절 — 이유:
- 관련 대화:

## 8. 배운 점
