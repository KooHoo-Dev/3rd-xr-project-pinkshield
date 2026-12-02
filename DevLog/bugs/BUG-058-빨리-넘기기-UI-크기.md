# BUG-058 · 빨리 넘기기 UI 크기

| 항목 | 값 |
|---|---|
| 상태 | 고침 (Play 확인 전) |
| 심각도 | 보통 |
| 발견 | 2026-12-03 00:25 |
| 해결 | 2026-12-03 |
| 씬 / 환경 | Shop · 에디터 · XR Device Simulator · 플레이 149.0s |
| 발견 커밋 | `fa18aa92` (develop, 미커밋 변경 있음) |
| 해결 커밋 | - |
| 포트폴리오 |  |

## 1. 증상 (문제)
- **기대**: 카드 넘기기 UI가 적당한 크기로 카드 사진 밑에서 연출됨
- **실제**: 카드 개봉 연출 크기가 커지면서 카드 넘기기 UI가 가려짐 
카드 넘기기 UI를 작게 줄여도 될듯 함

![before](../screenshots/BUG-058/before.png)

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
- PC 카드는 화면 높이의 65%(`PcRevealLayout.CardScreen`) → 카드 아래 빈자리는 화면의 17.5%(0.35m 거리에서 약 7cm).
- 건너뛰기 게이지는 VR 크기 그대로(둥근 판 7cm + 아래 문구 판, 합쳐 약 11cm)이고 가운데가 카드 아랫변 1.2cm 아래 → 둥근 판 윗부분은 카드에 가리고 문구는 화면 밖.

## 5. 해결
- `PcRevealLayout`: `GaugeScreen`(둥근 판 지름 = 화면 높이의 12%) · `GaugeGapScreen`(1.5%) · `ViewHeightAtCard`(카드 배율로 화면 높이 계산) 추가.
- `RevealInput.GaugePose`: PC는 게이지 배율을 화면 비율로 정하고 카드 아랫변 바로 아래에. 게이지를 만들 때 PC는 문구를 옆으로(`UseSideLabel`).
- `SkipHoldGauge`: `UseSideLabel`(문구를 둥근 판 오른쪽에, 묶음 가운데 맞춤) · `Show`에 배율. VR · 퇴근 버튼 게이지는 그대로 (89줄 → 115줄)

## 6. 결과
(Play 확인 전 — 확인 뒤 after 스크린샷: Shift+F9 후 /devlog bug BUG-058)

## 7. AI 협업
- 내가 한 일:
- AI가 제안한 것:
- 받아들임 / 고침 / 거절 — 이유:
- 관련 대화:

## 8. 배운 점
