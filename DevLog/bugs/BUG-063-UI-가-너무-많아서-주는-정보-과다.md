# BUG-063 · UI 가 너무 많아서 주는 정보 과다

| 항목 | 값 |
|---|---|
| 상태 | 열림 |
| 심각도 | 보통 |
| 발견 | 2026-12-03 11:59 |
| 해결 | - |
| 씬 / 환경 | Shop · 에디터 · XR Device Simulator · 플레이 83.7s |
| 발견 커밋 | `842b34cf` (develop, 미커밋 변경 있음) |
| 해결 커밋 | - |
| 포트폴리오 |  |

## 1. 증상 (문제)
- **기대**: 시뮬레이터 게임처럼 내가 직접 이 환경에 있는 느낌이 듬
- **실제**: UI 가 너무 많아서 전달되는 정보가 많아 시뮬레이션 게임 같지가 않음

![before](../screenshots/BUG-063/before.png)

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
(미작성 — 고친 뒤 after 스크린샷: Shift+F9 후 /devlog bug BUG-063)

## 7. AI 협업
- 내가 한 일:
- AI가 제안한 것:
- 받아들임 / 고침 / 거절 — 이유:
- 관련 대화:

## 8. 배운 점
