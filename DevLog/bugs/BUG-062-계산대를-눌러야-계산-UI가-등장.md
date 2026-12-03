# BUG-062 · 계산대를 눌러야 계산 UI가 등장

| 항목 | 값 |
|---|---|
| 상태 | 고침 (Play 확인 전) |
| 심각도 | 보통 |
| 발견 | 2026-12-03 10:41 |
| 해결 | 2026-12-03 |
| 씬 / 환경 | Shop · 에디터 · XR Device Simulator · 플레이 390.2s |
| 발견 커밋 | `6e746fdb` (develop, 미커밋 변경 있음) |
| 해결 커밋 | `4a2dcdd4` (develop) |
| 포트폴리오 |  |

## 1. 증상 (문제)
- **기대**: 별도의 계산대 UI 가 아닌 바로 계산대에서 작업할수있음
- **실제**: 계산대를 보고 space 키를 누른 후에야 계산 모드 UI 로 변경되어 의도한 결제 방식이 진행

![before](../screenshots/BUG-062/before.png)

## 2. 재현 단계
1. 
2. 
3.

재현율: (미확인)

## 3. 콘솔 로그
```text
[10:34:31] Warning: XR: Error setting active audio output driver. Falling back to default.
    at UnityEngine.XR.Management.XRGeneralSettings:AttemptInitializeXRSDKOnLoad ()
[10:34:31] Warning: XR: Error setting active audio output driver. Falling back to default.
    at UnityEngine.XR.Management.XRGeneralSettings:AttemptInitializeXRSDKOnLoad ()
[10:35:40] Warning: Importer(NativeFormatImporter) generated inconsistent result for asset(guid:5e18ad8cd947aa44da76c751fc191202) "Assets/Resources/Fonts/NotoSansKR-Bold SDF.asset"
    at UnityEditor.AssetDatabase:ImportAsset (string)
[10:37:48] Warning: Importer(NativeFormatImporter) generated inconsistent result for asset(guid:6d69bdba17f93104cb6cadda284f88f6) "Assets/99. External Assets/Font/GmarketSans/GmarketSansTTFMedium SDF.asset"
    at UnityEditor.AssetDatabase:ImportAsset (string)
[10:38:36] Warning: Importer(NativeFormatImporter) generated inconsistent result for asset(guid:5e18ad8cd947aa44da76c751fc191202) "Assets/Resources/Fonts/NotoSansKR-Bold SDF.asset"
    at UnityEditor.AssetDatabase:ImportAsset (string)
```

## 4. 원인
- 자유 시점에서 `PcHand`의 `useDown`(왼쪽 클릭 · F · Space)을 계산대 진입 판정(`PcCheckoutInput.ConsumeClick`)에 그대로 넘겨, Space도 진입 키로 먹었음
- 왼쪽 클릭 진입은 포스기 · 거치대 · 봉투 · 물건을 정확히 조준해야만 됐음(`IsCheckoutPart`). 계산대 상판은 진입이 안 돼서 "Space를 눌러야 들어간다"로 보임
- (코드로 좁힌 원인, Play 재현은 확인 전)

## 5. 해결
- `PcHand`: 계산대 · 꽂이 진입에는 `leftDown`(왼쪽 클릭 눌림)만 넘김. Space · F는 진입에 안 씀
- `PcCheckoutInput`: 계산대 원점 1.1m 안을 조준해도 진입(`NearCounter`, 상판 포함). [결제] 같은 누름 버튼은 그대로 눌림
- 작업 자리 안: E 스캔 · 좌클릭 담기 · Space 결제 (덜 됐으면 `TryPay` 안내)

## 6. 결과
(미작성 — 고친 뒤 after 스크린샷: Shift+F9 후 /devlog bug BUG-062)

## 7. AI 협업
- 내가 한 일:
- AI가 제안한 것:
- 받아들임 / 고침 / 거절 — 이유:
- 관련 대화:

## 8. 배운 점
