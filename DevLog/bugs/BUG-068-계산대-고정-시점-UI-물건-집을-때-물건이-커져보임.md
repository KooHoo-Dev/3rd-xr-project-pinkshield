# BUG-068 · 계산대 고정 시점 UI 물건 집을 때 물건이 커져보임

| 항목 | 값 |
|---|---|
| 상태 | 열림 |
| 심각도 | 보통 |
| 발견 | 2026-12-03 13:03 |
| 해결 | - |
| 씬 / 환경 | Shop · 에디터 · XR Device Simulator · 플레이 845.6s |
| 발견 커밋 | `842b34cf` (develop, 미커밋 변경 있음) |
| 해결 커밋 | - |
| 포트폴리오 |  |

## 1. 증상 (문제)
- **기대**: (미작성)
- **실제**: 계산대 UI 고정 시점 시 물건이 엄청 커짐

![before](../screenshots/BUG-068/before.png)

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
- 아직 따로 보지 않음. 스크린샷은 `842b34cf` 기준(그 뒤 0-12에서 계산대 물건 클릭 = 봉투로 담기 · 끌기로 바뀜).
- 12-03 오후 BUG-065 수정으로 카메라가 가까워져(거리 0.8~1.3m) 물건이 조금 더 크게 보일 수 있음 → Play로 함께 확인.

## 5. 해결
(미작성)

## 6. 결과
(미작성 — 고친 뒤 after 스크린샷: Shift+F9 후 /devlog bug BUG-068)

## 7. AI 협업
- 내가 한 일:
- AI가 제안한 것:
- 받아들임 / 고침 / 거절 — 이유:
- 관련 대화:

## 8. 배운 점
