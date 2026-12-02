# BUG-032 · pc 화면 UI 클릭 불가

| 항목 | 값 |
|---|---|
| 상태 | 열림 |
| 심각도 | 치명 |
| 발견 | 2026-12-02 00:45 |
| 해결 | - |
| 씬 / 환경 | Shop · 에디터 · XR Device Simulator · 플레이 311.6s |
| 발견 커밋 | `20612e28` (claude/contest-pc-port-1201, 미커밋 변경 있음) |
| 해결 커밋 | - |
| 포트폴리오 |  |

## 1. 증상 (문제)
- **기대**: pc 화면으로 전환 되면서 ui 클릭이 가능해서 진열장에 세우거나 판매 가능
혹은 키보드로 상호작용 가능
- **실제**: 둘 다 전혀 안됨

![before](../screenshots/BUG-032/before.png)

## 2. 재현 단계
1. 
2. 
3.

재현율: (미확인)

## 3. 콘솔 로그
```text
[00:43:39] Warning: Importer(NativeFormatImporter) generated inconsistent result for asset(guid:6d69bdba17f93104cb6cadda284f88f6) "Assets/99. External Assets/Font/GmarketSans/GmarketSansTTFMedium SDF.asset"
    at UnityEditor.AssetDatabase:ImportAsset (string)
[00:44:48] Error: Coroutine couldn't be started because the the game object 'PackResultCards' is inactive!
    at UnityEngine.MonoBehaviour:StartCoroutine (System.Collections.IEnumerator)
[00:44:48] Warning: Importer(NativeFormatImporter) generated inconsistent result for asset(guid:5e18ad8cd947aa44da76c751fc191202) "Assets/Resources/Fonts/NotoSansKR-Bold SDF.asset"
    at UnityEditor.AssetDatabase:ImportAsset (string)
```

## 4. 원인
(미작성)

## 5. 해결
(미작성)

## 6. 결과
(미작성 — 고친 뒤 after 스크린샷: Shift+F9 후 /devlog bug BUG-032)

## 7. AI 협업
- 내가 한 일:
- AI가 제안한 것:
- 받아들임 / 고침 / 거절 — 이유:
- 관련 대화:

## 8. 배운 점
