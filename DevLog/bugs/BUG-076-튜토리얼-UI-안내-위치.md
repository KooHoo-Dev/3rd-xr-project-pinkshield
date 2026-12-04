# BUG-076 · 튜토리얼 UI 안내 위치

| 항목 | 값 |
|---|---|
| 상태 | 해결 |
| 심각도 | 보통 |
| 발견 | 2026-12-04 17:29 |
| 해결 | 2026-12-04 |
| 씬 / 환경 | Shop · 에디터 · XR Device Simulator · 플레이 68.0s |
| 발견 커밋 | `aea57662` (develop, 미커밋 변경 있음) |
| 해결 커밋 | `cf0fdea7` · `ea999592` |
| 포트폴리오 |  |

## 1. 증상 (문제)
- **기대**: (미작성)
- **실제**: UI 가 계산대에 가려져서 바코드 찍을 곳이 안보임. 
차라리 좌측하단이나 Slime Pay 밑에다가 배치하는게 나을지도 ..
결제 완료 UI 가 튜토리얼 UI 를 덮어서 잘 안보임 (크기 줄이고 위치 조정할것)

![before](../screenshots/BUG-076/before.png)
![before-2](../screenshots/BUG-076/before-2.png)

## 2. 재현 단계
1. 
2. 
3.

재현율: (미확인)

## 3. 콘솔 로그
```text
[17:28:38] Warning: Importer(NativeFormatImporter) generated inconsistent result for asset(guid:6d69bdba17f93104cb6cadda284f88f6) "Assets/99. External Assets/Font/GmarketSans/GmarketSansTTFMedium SDF.asset"
    at UnityEditor.AssetDatabase:ImportAsset (string)
[17:29:09] Warning: Importer(NativeFormatImporter) generated inconsistent result for asset(guid:5e18ad8cd947aa44da76c751fc191202) "Assets/Resources/Fonts/NotoSansKR-Bold SDF.asset"
    at UnityEditor.AssetDatabase:ImportAsset (string)
```

## 4. 원인
- PC 계산 자리에서 사장님 말풍선 · 혼잣말 줄이 화면 **아래 가운데**(글자 29 · 최대 폭 1080)에 떠서, 계산대 위 바코드 찍을 물건 · 스캐너 쪽 시야를 가렸음.
- `[Space] 결제 완료` 판도 같은 아래 가운데(760×96 · 글자 44)에 떠서 튜토리얼 말풍선과 겹쳤음.
- 처음 고칠 때 왼쪽 아래 · 오른쪽 아래 구석으로 옮겼지만, 스크린샷으로 다시 보니 왼쪽 아래 = 포스기 · 버튼, 오른쪽 아래 = 봉투라 구석도 가렸음.

## 5. 해결
- 계산 자리에 있는 동안만 자리를 바꿈 (자리 계산은 순수 C# `PcSubtitleLayout` 한 곳):
  - 사장님 말풍선 · 혼잣말: **SLIME PAY 카드 바로 아래**(왼쪽 위), 글자 25 · 최대 폭 520. 켜진 판 높이를 매 프레임 따라감.
  - `[Space] 결제 완료` 판: **오른쪽 위 주문 쪽지 바로 아래**, 쪽지와 같은 폭 380 · 높이 64 · 글자 32.
- `HudBox.Restyle`로 글자 · 폭을 바꾸고, 손님 말풍선이 사장님 말풍선도 비켜 감. PcBossQueue 단일 차례 · PcModalRule · 씬 · 프리팹은 그대로.
- 4:3 화면에서 최대 폭 620이 화면 가운데까지 닿는 것을 테스트로 찾아 520으로 줄임.

## 6. 결과
- `PcSubtitleLayoutTests`: 4:3 ~ 21:9에서 두 판이 겹치지 않고 화면 아래 420px · 가운데 띠를 비움.
- 2026-12-04 사용자 Play 확인 완료.

![after](../screenshots/BUG-076/after.png)

## 7. AI 협업
- 내가 한 일:
- AI가 제안한 것:
- 받아들임 / 고침 / 거절 — 이유:
- 관련 대화:

## 8. 배운 점
