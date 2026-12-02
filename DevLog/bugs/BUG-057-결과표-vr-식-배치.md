# BUG-057 · 결과표 vr 식 배치

| 항목 | 값 |
|---|---|
| 상태 | 고침 (Play 확인 전) |
| 심각도 | 보통 |
| 발견 | 2026-12-03 00:24 |
| 해결 | 2026-12-03 |
| 씬 / 환경 | Shop · 에디터 · XR Device Simulator · 플레이 59.1s |
| 발견 커밋 | `fa18aa92` (develop, 미커밋 변경 있음) |
| 해결 커밋 | - |
| 포트폴리오 |  |

## 1. 증상 (문제)
- **기대**: 기존에 결과는 2번째 사진위에 배치되어있음
- **실제**: 카드를 개봉한 마우스 포인터 기준으로 됨

![before](../screenshots/BUG-057/before.png)
![before-2](../screenshots/BUG-057/before-2.png)

## 2. 재현 단계
1. 
2. 
3.

재현율: (미확인)

## 3. 콘솔 로그
```text
[00:23:03] Warning: XR: Error setting active audio output driver. Falling back to default.
    at UnityEngine.XR.Management.XRGeneralSettings:AttemptInitializeXRSDKOnLoad ()
[00:23:03] Warning: XR: Error setting active audio output driver. Falling back to default.
    at UnityEngine.XR.Management.XRGeneralSettings:AttemptInitializeXRSDKOnLoad ()
```

## 4. 원인
- PC 결과판은 놓이는 순간 보던 화면 가운데(`BoxResultBoard.PlaceForPc`, 12-02 "화면 고정" 피드백)에 놓였음 → 개봉 때 마우스로 보던 방향에 따라 자리가 달라짐.
- VR은 계산대 기준점 위, 하이라이트 카드 줄 바로 위에 놓임. 사용자는 PC도 이 자리를 원함 (BUG-052 · 053의 "기대"와 같음).

## 5. 해결
- `BoxResultBoard`: `PlaceForPc`를 지우고 VR · PC 모두 `PlaceAboveHighlights`(기준점 위 9cm, 기준점 방향)로. 결과판이 채워지는 동안 시점 고정(BUG-052 수정)은 그대로.
- 화면을 꽉 채우는 결과판은 UI 개편 때 (사용자 12-03)

## 6. 결과
(Play 확인 전 — 확인 뒤 after 스크린샷: Shift+F9 후 /devlog bug BUG-057)

## 7. AI 협업
- 내가 한 일:
- AI가 제안한 것:
- 받아들임 / 고침 / 거절 — 이유:
- 관련 대화:

## 8. 배운 점
