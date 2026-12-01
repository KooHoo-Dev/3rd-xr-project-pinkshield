# VR → PC 포팅 설계안 (2026-12-01)

> 목적: 공모전([신청 문서 설계](공모전_신청문서_설계.md)) 심사위원이 **헤드셋 없이 PC에서** 7일 한 판을 끝까지 할 수 있게. 마감 12.15. 18:00 → 빌드는 **12.12.까지**.
> 원칙: **VR판을 깨지 않는다.** 같은 씬 · 같은 규칙 코드를 쓰고, "입력과 몸(리그)"만 플랫폼별로 바꿉니다.

---

## 1. 지금 구조에서 PC로 옮기기 쉬운 점 · 어려운 점

**쉬운 점** — 처음부터 "규칙과 VR 화면을 나눔"(시스템설계 1장)으로 만들어서, 확률 · 정산 · 점수 · 경제 · 튜토리얼 진행은 순수 C#이라 손댈 일이 없습니다. 말풍선 · 자막 자리도 `Camera.main` 기준(`HeadPose`, `CaptionPlacement`)이라 PC 카메라에서도 그대로 동작합니다.

**어려운 점** — 손 동작이 곧 재미인 곳들입니다. 12-01 기준 XR 입력을 직접 쓰는 런타임 파일은 약 50개이고, 다음처럼 나뉩니다.

| 묶음 | 파일 (예) | PC에서 |
|---|---|---|
| A. XRI 물건 (잡기 · 소켓) | 카드 · 팩 · 쓰레기 · 대걸레 · 스캐너의 `XRGrabInteractable`, `ShelfSlotSocket`, `BinderCoverSocket` | **그대로** — PC용 인터랙터가 잡게 함 (2장) |
| B. 손 찾기 · 진동 | `HandFinder`, `Haptics`, `GrabSound` | 손 = PC 인터랙터, 진동 = 아무것도 안 함 |
| C. 두 손 제스처 | `TearGestureOpen`(왼손 쥐고 오른손으로 긋기), `RevealInput`(트리거 = 다음 카드), `RayPullAssist`, `ActivatePackOpen` | **PC 입력으로 바꿈** (3장) |
| D. 몸 · 공간 | `PlayerHeightCalibrator`, `PlayAreaGuard`, `PlayerMoveRules`, `RigTurnProbe`, `PlayerFootsteps`, `HeldBodyGuard` | 키 맞춤 끔, 나머지는 PC 이동에 맞춤 |
| E. 손에 붙은 UI | `WristWallet`(손목 지갑), `PokeButton`(손가락 버튼) | 지갑 = 키(Tab)로, 버튼 = 클릭 |

---

## 2. 방식 고르기 — [결정 필요] (추천: B)

| | A. XR Interaction Simulator로 빌드 | **B. PC 전용 리그 + XRI 인터랙터 재사용 (추천)** | C. PC판 코드를 새로 |
|---|---|---|---|
| 방법 | XRI 샘플의 시뮬레이터(이미 `Samples/`에 있음)를 빌드에 넣어 키보드로 가상 컨트롤러를 움직임 | 1인칭 카메라 + 마우스 레이 인터랙터 하나를 "오른손"으로 삼고, 손 제스처만 PC 입력 어댑터로 | 잡기 · 개봉을 마우스용으로 새로 짬 |
| 시간 | 1일 | 5~6일 | 2주+ |
| 조작감 | 나쁨 (키 조합으로 손을 움직여야 해 심사위원이 못 함) | 일반 PC 시뮬레이션 게임과 같음 | 가장 좋음 |
| VR판 영향 | 없음 | 적음 (어댑터 뒤에 숨김) | 큼 (코드 두 벌) |

→ **B**: 마감 안에 되고, XRI 물건(A 묶음)을 다시 짜지 않으며, 계획서에 "한 코드로 VR · PC 둘 다"라고 쓸 수 있습니다. A는 B가 늦어질 때의 **비상안**으로만 둡니다.

---

## 3. PC 조작 설계 (B안)

### 3-1. 조작키 표 (빌드 `읽어주세요.txt`와 같게)

| 동작 | VR | PC |
|---|---|---|
| 이동 · 둘러보기 | 왼쪽 스틱 · 고개 | WASD · 마우스 (커서 잠금) |
| 집기 · 놓기 | 그립 | **왼쪽 클릭** (누르는 동안 쥠 → 떼면 놓음) |
| 쥔 물건 쓰기 (스캔 · 개봉 · 다음 카드) | 트리거 | **오른쪽 클릭** |
| 쥔 물건 돌려 보기 (팩 단서 확인) | 손목 돌리기 | **R 누른 채 마우스** · 휠 = 가까이/멀리 |
| 버튼 누르기 (결제 · 퇴근 · 상자 열기) | 손가락 찌르기 | 버튼을 보고 **왼쪽 클릭** (꾹 누르기 버튼은 꾹 클릭) |
| 팩 뜯기 | 왼손 쥐고 오른손으로 긋기 | 팩을 들면 정면에 고정 → **왼쪽 클릭 누른 채 좌우로 끌기** |
| 카드 넘기기 / 건너뛰기 | 트리거 / 꾹 | **클릭 · 스페이스** / 꾹 |
| 보유 재화 | 왼손 손목 보기 | **Tab** 누르는 동안 화면 왼쪽 아래 지갑 카드 |
| 일시정지 | 메뉴 버튼 | **Esc** (커서 풀림) |
| 멀리 있는 물건 당기기 | 반대 손 트리거 | 필요 없음 (손이 하나라 쥐면 바로 앞으로 옴) |

### 3-2. PC 리그 (`PcPlayerRig` 프리팹, 새로 만듦)

```text
PcPlayerRig            CharacterController (키 1.6m 눈높이 = 매장 기준과 같게) + PcMoveLook
  Main Camera          (MainCamera 태그 — HeadPose · 자막 · 말풍선이 이것을 씀)
    PcHand             NearFarInteractor(또는 XRRayInteractor): 화면 가운데 레이, 쥔 물건 자리(Attach)는 카메라 앞 0.45m
                       입력 = InputSystem_Actions의 PC 맵 (왼쪽 클릭 = 선택, 오른쪽 클릭 = 활성)
  Crosshair (화면 가운데 점, 쥘 수 있는 물건 위면 손 모양 — 기존 InteractableOutline 반응을 그대로 씀)
```
- 손이 하나뿐이라, "왼손 쥐고 오른손으로 …" 하는 두 손 동작은 3-3처럼 한 손 동작으로 바꿉니다.
- XRI 인터랙터는 XR 기기 없이도 Input System 액션으로 움직이므로 A 묶음 물건은 그대로 잡힙니다. **[확인 필요]** 1단계 첫날 빈 씬에서 카드 하나로 확인.

### 3-3. 손 제스처 바꾸기 — "입력 어댑터" 하나로

새 인터페이스 `IPlayerHands`(가칭)를 두고, 게임 코드는 손 대신 이것에게 묻습니다.

```csharp
public interface IPlayerHands
{
    IXRSelectInteractor Primary { get; }    // VR: 오른손, PC: PcHand
    IXRSelectInteractor Secondary { get; }  // VR: 왼손, PC: PcHand (같은 것)
    bool UsePressed { get; }                // VR: 트리거, PC: 오른쪽 클릭 / 스페이스
    bool UseHeld { get; }
    Vector3? CutPoint(Plane packFace);      // 팩 자르는 지점. VR: 손끝 · 레이, PC: 마우스 레이가 팩 면에 닿는 점
    void Buzz(float strength, float seconds); // PC: 아무것도 안 함
}
```
- `VrHands`(지금 `HandFinder` · `Haptics`를 감쌈)와 `PcHands` 두 구현. 고칠 곳은 C · B 묶음 파일의 "손을 얻는 줄"뿐이라 VR 동작은 그대로입니다.
- **팩 뜯기**: `TearGestureOpen`은 이미 "자르는 지점 = 손끝, 아니면 레이가 팩 면에 닿는 점"(BUG-002)이라, PC에서는 `CutPoint`가 마우스 레이를 돌려주면 그대로 동작. 팩 쥐기 조건(왼손 그립)만 "PcHand로 쥠"으로.
- **카드 넘기기**: `RevealInput`의 트리거 → `UsePressed/UseHeld`. 꾹 누르기 판정 `HoldToSkipTimer`(순수, 테스트됨)는 그대로.
- **손목 지갑**: `WristWallet`은 PC에서 끄고, 같은 `WalletCard`를 화면 고정 위치에 Tab 동안 표시(새 클래스 `PcWalletHud`).
- **손가락 버튼**: `PokeButton`은 이미 "손가락 · 레이 모두 같음"이므로 PcHand 레이 클릭으로 눌리는지만 확인. `XRPokeFilter` 때문에 안 눌리면 PC에서 필터를 끔.

### 3-4. VR · PC 고르기

- 시작할 때 `PlatformBoot`(새 클래스)가 XR 기기가 켜졌는지(`XRSettings.isDeviceActive`, 또는 실행 인자 `-pc`) 보고 **XR Origin을 끄고 PcPlayerRig를 켬**. 씬에 두 리그를 함께 두고 하나만 켜는 방식이라 씬 변경은 "PcPlayerRig 한 개 추가"뿐입니다 (CLAUDE.md 씬 저장 규칙: 원래 폴더에서, 그날 커밋).
- XROrigin을 직접 찾는 코드(`PlayAreaGuard`, `PlayerFootsteps`, `CleanupDirector` 등)는 "플레이어 몸 Transform"을 `PlatformBoot`에서 받도록 바꿈.
- 빌드 설정: **Windows 빌드 대상에서는 XR Plug-in Management의 OpenXR을 끔**(Android 쪽은 그대로). 이렇게 하면 PC 빌드가 헤드셋을 찾지 않음.

---

## 4. 화면 · 연출 손볼 곳

| 곳 | VR 기준 | PC에서 |
|---|---|---|
| 자막 · 혼잣말 자리 | 1m 앞, 12° 아래, 왼쪽 18° | 화면 FOV가 넓지 않아 **왼쪽 18° → 10°**, 거리 그대로. 상수는 `CaptionPlacement`에 PC 값 하나 추가 |
| 글자 크기 | 1m에서 읽히게 | 1920×1080 기준 확인, 작으면 PC에서만 1.2배 |
| 멀미 대책 (스냅 회전 · 뒤돌기 끄기) | 필요 | 필요 없음 — `PlayerMoveRules`는 PC에서 일시정지 중 이동 막기만 |
| 키 맞춤 · 놀이 영역 | 필요 | `PlayerHeightCalibrator` 끔, `PlayAreaGuard`는 도로 떨어짐 방지만 |
| 그래픽 | Quest 성능 기준 | PC는 여유가 있으니 그림자 · 안티에일리어싱만 한 단계 올림 (선택) |
| 해상도 · 창 모드 | — | 시작 시 1920×1080 창 모드, Alt+Enter 전체 화면 |

---

## 5. 단계와 일정

| 단계 | 날짜 | 할 일 | 끝난 기준 |
|---|---|---|---|
| P0 | 12.2. | 빈 씬에서 PcHand로 카드 잡기 · 놓기 · 소켓 꽂기 확인 | B안이 되는지 확정 (안 되면 A안으로) |
| P1 | 12.3.~12.4. | `PcPlayerRig` · `PcMoveLook` · `PlatformBoot`, 빌드 설정 | Windows 빌드가 가게에서 걷고 물건을 쥠 |
| P2 | 12.5.~12.7. | `IPlayerHands` + `VrHands` · `PcHands`, 팩 뜯기 · 카드 넘기기 · 스캐너 · 청소 · 버튼 | 1일차 튜토리얼을 PC로 끝까지 |
| P3 | 12.8. | 지갑 HUD · 일시정지(Esc · 커서) · 자막 자리 · 튜토리얼 문구 PC판("트리거" → "오른쪽 클릭") | 7일 한 판 끝까지 |
| P4 | 12.9.~12.11. | 플레이 테스트(다른 사람 1명 이상), 버그 수정, **VR판 회귀 확인**(Quest 빌드 한 번) | 확인 목록 통과 |
| P5 | 12.12. | 최종 빌드 · zip · 읽어주세요 · 플레이 영상 녹화 | 공모전 결과물 준비 끝 |

- **튜토리얼 문구**: `TutorialDefaults`의 "트리거 · 그립 · 손목" 같은 VR 말을 PC 말로 바꿔야 합니다. 문구를 플랫폼별 두 벌 두는 대신 `{USE}` · `{GRAB}` 같은 자리 글자를 넣고 플랫폼이 채우게 하는 것을 추천 (문구 수정 한 곳).
- **새 클래스는 새 파일** (CLAUDE.md 거대 클래스 방지): `PcPlayerRig`/`PcMoveLook`/`PlatformBoot`/`IPlayerHands`/`VrHands`/`PcHands`/`PcWalletHud`. 기존 300줄 넘는 클래스(`TearGestureOpen` 230줄 등은 해당 없음)는 손을 얻는 줄만 바꿈.

## 6. 테스트

- **EditMode (순수 계산)**: 마우스 끌기 거리 → 자른 비율, 플랫폼 고르기(인자 · 기기 유무 → VR/PC), 튜토리얼 자리 글자 채우기.
- **Play 확인 목록** (P4에 한 번에): 잡기 · 놓기 · 소켓, 팩 고르기(돌려 보기로 접힌 팩 보임), 뜯기, 카드 넘기기 · 건너뛰기, 상자 10팩, 바코드 찍기, 청소 3종, 결제 · 퇴근 꾹 버튼, 집 컴퓨터 넘기기, 지갑, 일시정지, 7일 최종 정산.
- **VR 회귀**: Quest 빌드로 1일차 + 팩 뜯기만이라도 확인 (VR판이 계획서의 "성장 가능성" 근거이므로 깨지면 안 됨).

## 7. [결정 필요] 정리

1. 방식 B(추천) / A
2. 쥐기: **누르는 동안 쥠(추천, VR 그립과 같음)** / 클릭으로 쥐고 다시 클릭으로 놓기
3. PC판 이름 · 빌드 파일 이름
4. 마우스 감도 · 키 바꾸기 설정 화면을 넣을지 (추천: 이번엔 감도만)
