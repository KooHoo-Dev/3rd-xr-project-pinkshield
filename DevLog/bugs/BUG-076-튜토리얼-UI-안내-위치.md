# BUG-076 · 튜토리얼 UI 안내 위치

| 항목 | 값 |
|---|---|
| 상태 | 열림 |
| 심각도 | 보통 |
| 발견 | 2026-12-04 17:29 |
| 해결 | - |
| 씬 / 환경 | Shop · 에디터 · XR Device Simulator · 플레이 68.0s |
| 발견 커밋 | `aea57662` (develop, 미커밋 변경 있음) |
| 해결 커밋 | - |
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
(미작성)

## 5. 해결
(미작성)

## 6. 결과
(미작성 — 고친 뒤 after 스크린샷: Shift+F9 후 /devlog bug BUG-076)

## 7. AI 협업
- 내가 한 일:
- AI가 제안한 것:
- 받아들임 / 고침 / 거절 — 이유:
- 관련 대화:

## 8. 배운 점
