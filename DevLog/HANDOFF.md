# 인계 노트 — 다른 PC에서 이어서 작업하기

> 마지막 갱신: 2026-12-03 늦은 밤 (접힌 팩 대사 · 3초 멈춤 안내 · 흰 말풍선, 0-16) · 그 전: 2026-12-03 밤 (PC 시안 흐름 덮개: SlimeOS 장바구니 · 바인더 여유분 정리, 0-15) · 그 전: 2026-12-03 (학원 PC 마무리: 버그 카드 BUG-063~069 · 039 정리, 0-13) · 그 전: 2026-12-03 밤 늦게 (집 PC: UI 개편 마무리 — 계산대 시점 · 개봉 뒤 막힘 · 화면 가운데 결과판, 0-12) · 그 전: 12-03 밤 (UI 개편 1단계 HUD · 키 줄, 0-11) · 2026-12-03 (집 PC: 학원 PC 작업 자리 1~5단계 · BUG-047 · 062 + 리팩토링 Step 1~3을 develop에 합침, Claude) · **Play 확인 전** · (이전 갱신 12-02 오후: BUG-035~041)
> 하루 한 일은 [일일 노트 12-03](daily/2026-12-03.md) (전날 기록: [12-01](daily/2026-12-01.md)), 설계는 [시스템 설계 한눈에 보기](../Assets/98.%20Doc/시스템설계_한눈에_보기.md)를 봅니다.

## 0. 다음에 바로 할 일

### 0-16) 12-03 늦은 밤: 접힌 팩 대사 · 3초 멈춤 안내 · 흰 말풍선 — 최신 · **Play 확인 전**
- 버그 [BUG-070](bugs/BUG-070-PC-접힌-팩-2초-호버에도-사장님-시크릿-대사가-안-나옴.md), 결정 [DEC-053](decisions/DEC-053-PC-3초-멈춤-안내와-화면-흰-말풍선-머리-위-통일.md). EditMode **692/692**, 컴파일 오류 0. VR · 씬 · 프리팹 그대로, 새 단축키 없음.
- Play 확인 (PC):
  1. 퇴근 후 접힌 팩을 집어 눈앞에 띄우고 오른쪽 위 접힌 모서리에 포인터 2초 → 화면 아래 흰 말풍선 "사장님 · 영업비밀을 알아채버렸군…" (벗어나면 처음부터, 누르는 중엔 멈춤)
  2. 팩 뜯기 Space 꾹 0.5초 · 좌클릭 끌기 240px · 우클릭 내려놓기 · 단클릭 카드 넘기기 그대로
  3. 아무것도 안 하고 3초 → 다음 행동 대상에 분홍 외곽선 + 단서 칩 (영업 중 손님 대기 = 계산대, 치울 것 = 가장 가까운 것, 퇴근 후 = 무료 팩, 집 = 바인더). 마우스를 살짝 움직이거나 키를 누르면 바로 꺼짐
  4. 튜토리얼 할 일 카드가 떠 있을 때 · 일시정지 · 옵션 "다음 할 일 안내" 끔이면 멈춤 안내가 안 나옴
  5. 손님 말풍선: 머리 바로 위 작은 흰 말풍선 + 꼬리, 멀리 있어도 같은 크기, 손님이 뒤에 있으면 안 보임
  6. 손님이 화면 왼쪽 위에 있어도 SLIME PAY 카드 · 할 일 판 · 화면 위 띠를 가리지 않음 (비키면 꼬리 숨김)
  7. 혼잣말(퇴근 · 아침 · 가게 밖)이 같은 흰 말풍선 모양(하늘 "혼잣말" 이름표)으로 화면 아래
  8. 계산대 E 스캔 · Space 결제 · 스캐너 원위치, 결과판 좌클릭 닫기 그대로
- 고칠 곳: 말풍선 크기 · 색 `PcTalkStyle`, 비킬 여백 · 위 띠 `PcTalkLayer`(Margin · TopReserve), 멈춤 시간 `PcIdleHint.Seconds`, 호버 여유 `PcFoldHover.SlackPx`.

### 0-15) 12-03 밤: PC 시안 흐름 덮개 (SlimeOS 장바구니 · 바인더 여유분 정리) · **Play 확인 전**
- 결정: [DEC-052](decisions/DEC-052-PC-시안-흐름은-PC에서만-붙는-덮개로-SlimeOS-장바구니-바인더-여유분-정리.md). DEC-051(다른 세션, `PcMockupDress` 시안 톤) 위에 얹음. VR 판 · 공용 상태 · 씬은 그대로. EditMode **685/685**, 컴파일 오류 0.
- Play 확인 (PC):
  1. 집 모니터 홈쇼핑 쪽: 상품 칸이 왼쪽으로 좁아지고 칸마다 [담기], 오른쪽에 "장바구니 · 배송 관리" 칸 (총 발주 금액 · 주문 후 예상 잔액, 모자라면 빨강)
  2. [담기] → 목록에 들어가고 버튼이 [빼기], 목록의 [빼기]로도 뺌, [일괄 발주하기 (N)] → 돈이 줄고 상품 리본이 "배송 중"
  3. 아래 "배송 단계": 주문함 → (초인종) 도착 → (상자 열기) 개봉함, 지금 단계만 노란 띠
  4. 가격 버튼 두 번 눌러 바로 사기도 그대로 됨
  5. 창 제목 줄 · 버튼 잉크 테, 커뮤니티 예보 · 인기 · 분위기가 분홍 왼쪽 띠 게시글 칸 (DEC-051 잉크 테와 두 겹으로 보이지 않는지)
  6. 바인더에서 카드를 고르면 왼쪽 클립보드 판: 위 "판매 등록 a/b칸 · 진열장 c/d칸", 돔 마크 · 노란 가격표, [레어 이하 여유분 정리](두 번 눌러 팔기, 카드마다 1장 남음), 글자 · 버튼이 판 안에 들어가는지
  7. A/D · 방향키 넘김, Esc/우클릭으로 나가기 그대로
  8. Esc 휴식 메뉴: 제목 옆 "N일차 HH:MM"(영업 중) · "N일차 · 집", 덮개가 더 어둡고 버튼에 잉크 테, 클릭 · 방향키 · Enter 그대로
  9. VR(또는 VR 모드)에서 모니터 · 바인더 · 휴식 판이 예전 모양 그대로
- 고칠 곳: 장바구니 칸 크기 `PcOrderCartPanel` 위 상수(Split · Col*), 버튼 색은 `PcUiTone`, 판 톤은 `PcMockupDress`.

### 0-14) 집 PC 12-03 오후: 계산대 시점 눈높이 · 가깝게 (BUG-065) · **Play 확인 전**
- `Pc/PcCheckoutFraming` 상수만 바꿈 (다른 조작 · 파일은 그대로): 내려다보는 각 **40° → 22°** · 여유 0.3 → 0.15m · 판 가로 아래한도 1.6 → 1.2m · 여백 1.25 → 1.05 · 거리 아래한도 1.0 → **0.8m** · 거리 위한도 **1.3m 새로**.
- 콘솔 `[PcCheckout] 계산대 시점: 거리 1.xx m (0.8~1.3) · 내려다봄 22° · …` — 아직 멀거나 가까우면 이 줄 + F9를 남겨 주세요. 고칠 곳은 이 파일 위쪽 상수 (가까이: `MaxDistance` ↓, 더 눈높이: `PitchDeg` ↓).
- Play 확인:
  1. 계산대를 왼쪽 클릭하면 손님 얼굴 · 상반신과 계산대(포스기 · 스캐너 · 봉투)가 함께 보임 (BUG-065 after F9)
  2. 물건이 너무 크게 보이지 않는지 (BUG-068 — 카메라가 가까워져 함께 확인)
  3. E 꾹 스캐너 · 좌클릭 스캔/담기 · Space 결제 · Esc/우클릭으로 나오면 스캐너 제자리
- 그다음: 0-12 Play 확인 10개 · BUG-069 · 064 · 066 · 063

### 0-13) 학원 PC 12-03 낮: 마무리 · 인계 (버그 카드 정리만, 코드 변경 없음)
- 한 일: 학원 PC에서 Play하며 남긴 버그 카드 **BUG-063 ~ 069 · BUG-039**(stash에 있던 것)를 `develop`에 올림. 카드는 모두 "열림"(원인 아직 안 봄), 스크린샷은 `screenshots/BUG-0xx/before.png`.
  - BUG-063 UI가 너무 많아서 주는 정보 과다 · 064 카드 팩 깐 후 이미지 잔존 · **065 계산대 UI 고정 비율이 적절하지 않음** · 066 카드 결과도 UI canvas에서 바로 나오게 (제안) · 067 제안) (제목만 있음, 카드 내용 확인) · **068 계산대 고정 시점 UI에서 물건 집을 때 물건이 커져 보임** · 069 카드 개봉 결과 화면 후 딜레이 · 039 10팩 카드팩 오픈 연출 안 보임
- **집에서 이어볼 것 (1순위): 계산대 시점 거리 체감 조정** — BUG-065 · 068. `Pc/PcCheckoutFraming`(0-12)의 상수(판 가로 1.6m · 카메라 거리 하한 1.0m · 여백 1.25)가 한 곳. 콘솔 `[PcCheckout] 계산대 시점: 거리 …` 줄과 F9 화면으로 체감 비교.
- 그다음: BUG-069 개봉 결과 딜레이 · 064 이미지 잔존 · 066 · 063 확인, 0-12의 Play 확인 10개.
- **일부러 안 올린 것** (Unity가 저절로 바꾼 파일): `NotoSansKR-Regular SDF.asset` · `OpenXRPackageSettings.asset` · `SoundBank.asset`. 글꼴 SDF 변경은 stash에 남아 있음(`git stash list`의 `!!GitHub_Desktop<develop>`) — 필요 없으면 버려도 됩니다.
- 지킨 것: PC 조작(좌클릭 진입 · Esc/우클릭 해제, 계산대 E 스캐너 · Space 결제, `PcPackTear` 0.5초/240px, A/D · 방향키, `PcMopPose` · `TrashSpot`)은 손대지 않음.

### 0-12) 집 PC 12-03 밤 늦게: UI 개편 마무리 (계산대 시점 · 개봉 뒤 막힘 · 화면 가운데 결과판) — 최신 · **Play 확인 전**
- 결정: [DEC-048](decisions/DEC-048-PC-개봉-결과는-화면-가운데-2D-판-결과판은-막지-않음.md). 커밋 `58eb41f3`(코드) · `aeea23f4`(.meta). EditMode **634/634**, 컴파일 오류 0.
- 계산대 시점: `Pc/PcCheckoutFraming` — 부품 렌더러 크기 포함, 판 가로 1.6m · 카메라 거리 1.0m 아래한도, 여백 1.25. 계산대에 들어갈 때 콘솔에 `[PcCheckout] 계산대 시점: 거리 …` 한 줄 → **그래도 크게 보이면 이 줄과 F9 화면을 남겨 주세요** (상수는 이 파일 위쪽 한 곳).
- 개봉 뒤 막힘: PC는 마지막 카드 직후 바로 결과 단계(시점 · 걷기 자유). `PackResultConfirm`(결과판 확인 대기) 삭제.
- 결과판: `UI/Hud/PcPackResultView`(1팩 · 상자) + 공통 틀 `PcCenterPanel` · `PcCenterPanelLayout` · `PcCenterSlot`(2단계 `PcCheckoutPanel`도 이 틀 · 자리를 씀) · 카드 칸 `PcResultCardTile`. PC · VR 나누기는 `Presentation/RevealResultRouter`.
- Play 확인:
  1. 계산대를 왼쪽 클릭하면 계산대 전체가 알맞은 크기로 보이고 물건이 비대해 보이지 않음 (F9 after)
  2. 계산 자리: E 꾹 스캐너 · 좌클릭 스캔/담기 · Space 결제 · Esc/우클릭으로 나오면 스캐너 제자리 (BUG-047 · 062)
  3. 팩 뜯기 0.5초 꾹 또는 240px 끌기, 그냥 클릭은 한 장 넘기기
  4. 마지막 카드를 넘기자마자 고개 돌리기 · 걷기가 됨, 결과판이 화면 가운데
  5. 결과판이 왼쪽 위 상태 카드 · 할 일 · 아래 키 줄 · 오른쪽 위 [돌아가기]와 겹치지 않음 (창 크기를 바꿔서도)
  6. 결과판 닫기: 판 위 좌클릭 · Space(판만 닫힘) · Esc(휴식 메뉴 안 열림) · 우클릭/E. 0.75m 걸어가거나 작업 자리에 들어가거나 새 팩을 열면 저절로 닫힘. 키 줄에 "결과 닫기"
  7. 10팩 상자: 결과판이 화면 가운데(하이라이트 카드 5장 + 팩별 한 줄 + 합계), 계산대 위 월드 결과판은 PC에서 안 뜸. 카드 더미는 계산대에 남음
  8. 결과판과 계산 안내가 동시에 안 뜸
  9. 바인더 A/D · 방향키, 대걸레, 쓰레기 줍기 그대로
  10. 다시 확인 후 카드 닫기: BUG-031 · 042 · 043 · 044 · 045 (모두 "고침, Play 확인 전"으로 정리함), BUG-032(PC 화면 UI 클릭)
- 남은 열린 버그 (원인 아직 안 봄): BUG-030 시작 화면 · 059 말풍선/시계 겹침 · 060 액자 비율 · **061 손님 렌더링(높음)** · 046 카드 그림 배경(PC 결과판 카드 칸만 배경을 그림, 3D 카드 · 바인더는 그대로)
- 다음: UI 개편 2단계 `PcCheckoutPanel` (`PcCenterPanel` 틀 + `PcCenterSlot.Claim`)

### 0-11) 집 PC 12-03 밤: PC UI 개편 1단계 (HUD · 키 줄 · 옛 문구 정정) · **Play 확인 전**
- 계획: 1 HUD · 키 안내 → 2 계산 모드 UI(`PcCheckoutPanel`) → 3 알림 · 돈 팝업 → 4 바인더 · 컴퓨터 화면. 결정은 [DEC-047](decisions/DEC-047-PC-HUD는-시안-단축키-대신-지금-조작-유지-지갑은-상시-표시.md).
- 새 클래스: `PcKeyGuide`(자리별 키 목록, 순수 C#) · `PcKeyDock`(화면 맨 아래 키 줄) · `PcStatusBar`(왼쪽 위 돈 · 날짜 · 시계 · 마감 막대 · 치울 곳). `PcHud`가 만듦.
- Play 확인:
  1. 영업 중 왼쪽 위에 SLIME PAY 카드: 돈 · N일차 · 시계 · 마감 막대. 30초 남으면 시계가 빨갛게 깜빡임. 치울 곳이 있으면 "치울 곳 N군데!"
  2. 퇴근 뒤 · 집에서는 돈 · 날짜만. 타이틀 · 모니터/바인더 화면 보기에서는 카드가 숨음
  3. 할 일 카드(튜토리얼)가 상태 카드 바로 아래에 겹치지 않고 뜸
  4. 화면 맨 아래 키 줄이 자리마다 바뀜: 걷기 / 물건 쥠 / 계산 자리(E 꾹 · 좌클릭 · Space 결제) / 팩 꽂이 / 팩 뜯기(Space 꾹 · 드래그) / 카드 넘기기 / 바인더(A/D) / 모니터. 일시정지 중엔 안 보임
  5. 계산 자리 아래 옛 안내 한 줄은 없어지고, 결제할 수 있을 때 큰 `[Space] 결제 완료` 판은 그대로
  6. 계산대 스캐너 이름표가 PC에서 "스캐너 (E 꾹)", 포스기 화면 마지막 줄이 "Space로 결제하세요"
  7. 1일차 튜토리얼 팩 뜯기 · 첫 계산 대사가 새 조작(Space 꾹 또는 끌기 · 계산대 클릭 → E 꾹 · Space 결제)으로 나옴
- 손대지 않음: 대걸레 · 쓰레기 · `TearGestureOpen` · `CardRevealer` · 씬 · 프리팹.

### 0-10) 학원 PC 12-03: PC 작업 자리 (어지럼 줄이기) — 최신 · 브랜치 `develop`
- **집 PC**: `git pull` (develop). Unity 열어 컴파일 오류 0개 → Test Runner EditMode 전체 (새 테스트 포함). **Play 확인은 아직 전부 안 함.**
- 설계: 정밀 작업(계산 · 팩 개봉 · 바인더 · 꽂이)은 시점을 고정하고 커서를 풀어 월드를 직접 조작. 대걸레(`PcMopPose`) · 쓰레기(`TrashPaper`)는 그대로.

| 단계 | 내용 | 주요 파일 | 커밋 |
|---|---|---|---|
| 1 | 작업 자리 공통 (고정 시점 + 3D 레이, Esc · 우클릭 나가기) | `Pc/PcStation` · `PcFocusView.Begin` | `edef7ee6` |
| 2 | 바인더: 휠 · A/D · ←→ · 양 끝 클릭 (모니터에서는 A/D 이동 그대로) | `Pc/PcBinderNav` | `3cd438ca` |
| 3 | 팩 개봉: 시점 고정, Space 0.8초 꾹(떼면 0.25초 되감김) 또는 좌클릭 드래그, 결과판 Space/클릭으로 닫기 | `Pc/PcPackTear` · `Presentation/PackResultConfirm` · `TearGestureOpen` 344줄 | `5edcb489` |
| 4 | 계산대: 빈손 좌클릭 진입, E 스캐너, 좌클릭/드래그 담기, Space 결제 | `Pc/PcCheckoutInput` · `PcScannerHold` · `PcCheckoutRules` | `17951528` |
| 5 | 팩 꽂이: 좌클릭 꽂기 · 우클릭 꺼내기 · Esc 나가기 (우클릭이 꺼내기라 Esc만) | `Pc/PcRackInput` · `PackRack.TakeOut` | `40abe8b3` |
| 수정 | 테스트 asmdef에 `Unity.InputSystem` (CS0012) | `Tests/CardShop.Tests.asmdef` | `1732b724` |
| 수정 | E 즉시 집기/놓기 · 이 계산대의 봉투 사용 · E 중에도 담기/결제 | `PcScannerHold` · `CheckoutCounter.Bag` | `52cac956` |
| 수정 | Space는 항상 `TryPay`(안내) · PC는 스캐너 놓으면 즉시 제자리 (BUG-047) | `BarcodeScanner.ReturnSeconds` | `6e746fdb` |
| 수정 | 진입은 왼쪽 클릭만(Space · F 진입 제거), 계산대 상판 클릭도 진입 (BUG-062) | `PcHand` · `PcCheckoutInput` | `4a2dcdd4` |

- `CardRevealer` 399줄 그대로 (결과판 확인은 `PackResultPanel` 쪽에 붙임). 300줄 점검: `TearGestureOpen` 313 → 344줄(맡은 일 안).
- **Play 확인 순서**
  1. 영업 중 계산대 상판 · 포스기 · 봉투 · 물건 좌클릭 → 작업 시점 진입. Space로는 진입 안 됨 (BUG-062)
  2. E 누르는 순간 스캐너 들림, 떼면 거치대로 바로 (BUG-047), 좌클릭 스캔
  3. 찍은 물건 좌클릭 또는 봉투로 드래그 → 담김. 안 찍은 물건은 안내
  4. Space: 다 담기면 결제, 덜 됐으면 안내. Esc · 우클릭 나가기
  5. 팩: 우클릭 집기 → 시점 고정 → Space 꾹/드래그 뜯기 → Space/클릭 한 장씩 → 마지막에 결과판 닫고 자유 시점
  6. 바인더: 휠 · A/D · ←→ · 양 끝 클릭. 모니터 화면의 A/D 버튼 이동은 그대로
  7. 꽂이: 좌클릭 진입 → 팩 꽂기 → 우클릭 꺼내기 → Esc
- **조정 손잡이**: `PcCheckoutInput.ViewPitchDeg` 40 · `PadMeters` 0.3 · `NearCounterMeters` 1.1 / `PcRackInput.ViewPitchDeg` 20 · `PadMeters` 0.25 / `PcCheckoutRules.BagExpand` 0.4 · `DragPixels` 10 / `PcPackTear` 0.5초 · 0.25초 · 240px (12-03 집 PC: 0.8초 · 360px에서 줄임) / `PcBinderNav.EdgeFraction` 0.07
- **알아 둘 것 · 남은 것**
  - 스캐너 즉시 복귀는 작업 자리 안만이 아니라 PC 전체에 적용 (`BarcodeScanner`가 작업 자리를 모름)
  - 손으로 끌어 옮긴 물건은 날아가는 연출 없이 봉투 자리에 놓임
  - 모니터 · 바인더 보기(`PcFocusView`)는 아직 Space · F로도 들어감 (건드리지 않음)
  - **카드 진열대(`ShelfController`)는 씬 구조를 본 뒤 따로** (아직 안 함)
  - 계산대 · 꽂이 카메라 각도 · 거리는 Play에서 보고 조정
- **커밋 정리 (이 PC 12-03 마감)**: 새 `.meta`와 DevLog(BUG-059~062 카드 · 스크린샷 · INDEX)를 따로 커밋. 폰트 `*SDF.asset` · `OpenXRPackageSettings.asset` · XR Origin 샘플 프리팹 변경은 실행 중 저절로 바뀐 것이라 커밋에서 뺌(되돌려도 됨)
- **버그 카드**: BUG-047 · 062 = 고침 (Play 확인 전). BUG-059 · 060 · 061 = 열림 (사용자 카드, 원인 아직 안 봄). 결정 기록(`/devlog` DEC) · 일일 노트(`/devlog day`) 아직 안 씀 — Play 확인 뒤 작성 권장

### 0-9) 집 PC 12-03: unity-core-framework 리팩토링 Step 1~3 — **develop에 합침 · Play 확인 전**
- 인계 문서 5개(총괄 실행 지시서 · Step 1/2/3 · 테스트 기준)대로 [unity-core-framework](https://github.com/pinkshield/My-Develop-notebook/tree/main/unity-core-framework)의 `Core.Pure`(이벤트 버스 · 상태 기계 · 저장 · 오브젝트 풀)에 연결. 브랜치 `refactor/unity-core-framework`에서 작업 → **develop에 그대로 이어 붙임(fast-forward, `7bcbb79d`)**.
- 규칙: 순수 규칙(`BinderFilter` · `BinderSort` · `BinderCursor` · `OrderCart` · `UpgradeState` · `SpareSales`) · 경제 수치 · `SoundId` 번호 그대로. 씬 · 프리팹 · `[SerializeField]` 이름 · 레이어 · 애니메이터 파라미터 안 바꿈.
- EditMode: 시작 512(실패 1, 새 폴더 첫 가져오기 때 `SoundBank.asset` 자동 변경 탓) → Step 1 538 → Step 2 555/555 → **Step 3 586/586**.

| Step | 커밋 | 한 일 | 새 테스트 |
|---|---|---|---|
| 1 경제 · 영업 루프 | `f847eea8` | `Framework/Core/Pure` 복사(asmdef `Core.Pure`). `ShopEconomy`(정산 하루 한 번 · 업그레이드 · 장바구니 · 남는 카드 팔기 · 저장 `SaveSection`) · `EconomyEvents`(`MoneyChanged` · `EconomyTransaction`) · `BusinessClock` · `ShopClockFace` · `PhaseRouter`(`StateMachine`) · `GameContext.Bus`. 지갑 · 집 컴퓨터 · 전광판 시계가 버스 구독 | `Step1_EconomyTests` 26 |
| 2 카드 · 팩 · 바인더 | `83e5b9bd` | 프레임워크 `ObjectPool` 추가. `RevealPool`(카드 풀, 두 번 반납 무시) · `TearCut`(팩 자르기 계산) · `CardEvents`(`PackOpened` · `CollectionChanged`) · `BinderView` 버스 구독 · `PackResultPanel/Cards` 꺼진 채 코루틴 오류 막기 · `BoxOpenEffect` 배열 재사용 | `Step2_CardBinderTests` 17 |
| 3 손님 · 도둑 · 청소 · 소리 | `7bcbb79d` | `UnitFsm`(상태 기계 + 상태에 묶인 타이머) · 손님 상태에 `Paid` · `Angry` · `Gone` 추가 · `ThiefFsm` · `KeyedPool`(손님 몸 = 외형별, 쓰레기 = 모양별) · 중앙 오디오 `SoundRequested` → `SoundRelay`(91~93 · 청소 · 피격 · 환호) · `BroomHitCheck`(쿨다운 0.5초 · 거르기) · `ScrubProgress` · 이벤트 `CustomerPurchased` · `CustomerLeftAngry` · `ThiefEvent` · `CleanupCompleted` | `Step3_AiCleaningTests` 31 |

- **300줄 넘는 파일 (모두 맡은 일 안)**: `GamePhases` 313 → 305 · `BinderView` 298 → 304 · `ThiefDirector` 307 → 328 · `CustomerDirector` 306 → 309 · `CleanupDirector` 293 → 319.
- **아직 버스로 옮기지 않은 것**: 손님 목소리(`Sfx.PlayFirst`, 고른 클립 이름이 필요) · 일반 UI 효과음. `OrderCart` · `SpareSales`는 서비스는 있지만 UI에서 부르는 곳이 아직 없음.
- **작업 폴더에 커밋 안 하고 남은 것** (실행 중 Unity가 저절로 바꾼 것, 되돌려도 됨): `NotoSansKR-Regular SDF.asset` · `OpenXRPackageSettings.asset`, 그리고 `Assets/98. Doc/PC_KBM_*.meta` 2개(문서 meta, 커밋할지 결정).
- worktree `.claude/worktrees/step1-shop-economy-e4bd27`는 develop에 다 들어가서 지워도 됨.

**내일 할 일 — Play 확인 (리팩토링이 끝나서 한 번에)** · 결과는 ✅ / ❌ + 메모, ❌는 F9 카드
1. 영업 중 전광판 시계 숫자 · 막대, 30초 남으면 빨갛게 깜빡임, 청소 메모지
2. 정산 금액이 하루에 한 번만 들어오는지
3. 손목 지갑(PC는 Tab) 숫자 굴림 · 진동 · +$ 표시
4. 집 컴퓨터 작업 표시줄 돈 표시
5. 상점 업그레이드 구매 · "모두 팔기"
6. 팩 자르기: VR 레이로 긋기 / PC는 Space 꾹(**0.5초**) 또는 좌클릭한 채 오른쪽으로 끌기(**240px**) → 자르기, 떼면 0.25초 되감기. **그냥 클릭은 안 잘림**(카드 넘기기용) — 12-03 합치기에서 바뀜 (`TearCut` = VR, `PcPackTear` = PC)
7. 처음 여는 팩의 결과판이 Console 오류 없이 뜨는지
8. 상자 10팩 연속 개봉
9. 바인더 칸과 "내 자산" 갱신 (업그레이드를 사면 바로 바뀌어야 함)
10. 손님 재사용: 하루를 두 번 이상 돌려도 다시 나온 손님의 키 · 걷기 · 말풍선이 정상, 지난 손님 손짓이 안 이어짐
11. 도둑을 잡은 뒤 · 놓친 뒤, 그 몸이 다음 손님으로 나올 때 복면 · 검은 옷이 없음
12. 빗자루: VR은 한 번 휘두르면 한 번만 맞음, PC는 좌클릭 휘두를 때만 맞음
13. 쓰레기: 깡통 · 종이를 버린 뒤 다음 쓰레기가 다시 잡힘 · 크기 · 높이 정상 · 소리(81 · 92 · 93)
14. 얼룩: VR · PC 모두 문지르면 지워지고 청소 소리 한 번 + 보너스 알림
15. 손님 기분: 결제 손님은 인사 후, 화난 손님은 화낸 뒤 나감 · 도둑 잡으면 박수 · 환호

- 이상이 있으면 먼저 볼 곳: 손님 상태가 안 바뀌면 Console의 `[CustomerAgent] … 전이는 없습니다` 경고(전이표 `CustomerFsm.CanChange`) · 소리가 안 나면 `SoundRelay`(GameContext가 만듦) · 손님 모습이 이상하면 `CustomerBodyFactory.Create`(풀에서 꺼낼 때 크기 · `Animator.Rebind`).
- 그 다음: 0-8의 BUG-040 · 041 등 남은 Play 확인, 열린 버그 BUG-030 · 031 · 039.

### 0-8) 학원 PC 12-02: PC 버그 BUG-035 ~ 041
- 브랜치 `claude/contest-pc-port-1201`. EditMode **470/470 통과** (12-02 오후, Unity 배치. 458 + 새 12). **에디터 Play 확인은 아직**.

| 버그 | 한 일 | 커밋 |
|---|---|---|
| BUG-035 시계 불일치 | 벽시계 삭제, 영업 시각은 전광판 시계(`ShopTimerBoard`) 하나로, `ShopClock.cs` 삭제 — [DEC-045](decisions/DEC-045-벽시계는-빼고-영업-시각은-전광판-시계로.md) | `71ad81f8` ✅ 푸시됨 |
| BUG-036 (+032) 컴퓨터 화면 클릭 | `IComputerPage.CollectRoots` · `HomeComputer.CollectScreenRoots` → `PcScreenInput.Begin(여러 범위)` | `71ad81f8` ✅ |
| BUG-037 대걸레 자세 · 문지르기 | 새 `PcMopPose`(자세를 바로 계산), `PcMopSwing` 문지르기, `StainSpot` 목록 | `71ad81f8` ✅ |
| BUG-038 떨어진 팩 진열 | 새 `PcRackDrop` (빈 칸 보고 좌클릭 꽂기) | `71ad81f8` ✅ |
| PackResultCards 코루틴 오류 | `PackResultPanel`: `Place` 먼저, `cards.Show` 나중 | `71ad81f8` ✅ |
| (기록) DEC-045 · 035~038 카드에 커밋 번호 | | `e073c447` ✅ 푸시됨 |
| **BUG-040** 시점 상하 어지러움 · 스캐너 출렁임 | 새 `Pc/PcLook`(기본 0.07°/칸 · 위아래 0.85배 · 위 70° / 아래 75° · 다시 잠근 뒤 2프레임 버림 · 한 프레임 최대 20°), 새 `Pc/PcScannerAim`(되먹임 없이 한 번에), `PcRig` 239줄 그대로 · `PcHand` 261 → 247줄 | `4980026c` ✅ 푸시됨 |
| **BUG-041** 종이 쓰레기에서 깡통 소리 | `GrabKind.TrashPaper` · `GrabSoundRules.TrashKind/DropSound/Fallback`, `SoundId` 91 · 92 · 93, `Sfx.PlayOr`, `GrabSound.Play`로 모음, `SoundBank.asset` 종이 클립 이동 | `4980026c` ✅ 푸시됨 |

- **`4980026c`에 넣은 파일 (BUG-040 · 041)**
  - 고침: `Runtime/Cleanup/CleanupDirector.cs` · `Cleanup/TrashSpot.cs` · `Data/SoundBank.cs` · `Interaction/GrabSound.cs` · `Interaction/ImpactSound.cs` · `Interaction/Pc/PcHand.cs` · `Interaction/Pc/PcRig.cs` · `Logic/GrabSoundRules.cs` · `Presentation/Sfx.cs` · `Tests/GrabSoundRulesTests.cs` · `Assets/Resources/SoundBank.asset` · `DevLog/INDEX.md` · `DevLog/HANDOFF.md`
  - 새로 (`.meta` 포함): `Pc/PcLook.cs` · `Pc/PcScannerAim.cs` · `Tests/PcLookTests.cs` · `Tests/PcScannerAimTests.cs` · `Tests/TrashSoundBankTests.cs` · `DevLog/bugs/BUG-040-…md` · `DevLog/bugs/BUG-041-…md`
- **커밋에서 뺀 파일** (학원 PC 작업 폴더에만 남음 · 실행 · 배치 중에 저절로 바뀐 것, 되돌려도 됨)
  - `Assets/Resources/Fonts/NotoSansKR-Bold SDF.asset`
  - `Assets/99. External Assets/Font/Noto_Sans_KR/NotoSansKR-Regular SDF.asset` (Regular는 `Resources/Fonts`가 아니라 이 경로)
  - `Assets/XR/Settings/OpenXRPackageSettings.asset`
  - `DevLog/screenshots/_inbox/20261202-120056-152.png` (BUG-037 두 번째 before 사진으로 보임 — 12:00:56, 대걸레가 누운 장면. 옮길지 사용자 결정)
- **손대지 않음**: `DevLog/bugs/BUG-039-…md` · `DevLog/screenshots/BUG-039/` (사용자가 만든 카드, 열림). `INDEX.md`의 BUG-039 줄도 사용자가 넣은 것이라 커밋에서 뺌 (학원 PC 작업 폴더에만 있음 — 카드와 같이 커밋할 것)
- `stash@{0}` "academy-xr-sim-1202" = 학원 PC 시뮬레이터 설정 (학원 PC에만 의미 있음, 커밋 안 함)
- **BUG-041 확인할 가정**: `TrashDrop_03`이 종이 클립이라고 보고 93번 칸으로 옮김 (`사운드_에셋_후보.md`에 번호 기록이 없음). 틀리면 `SoundBank.asset`의 13 · 93 칸 클립과 `TrashSoundBankTests.PaperClips` 이름을 같이 고침

**남은 작업 순서**
1. ~~BUG-040 · 041 커밋 · 카드에 커밋 번호~~ 끝 (`4980026c` · 번호 기록 커밋). 집 PC: `git switch claude/contest-pc-port-1201` → `git pull`
2. Play (PC 방식) 확인
   - BUG-040: 좌우로 움직일 때 위아래 꿀렁임 없음 · 위 70° / 아래 75°에서 멈춤 · 화면 보기 · Esc 메뉴 · Alt+Tab 뒤 시점 안 튐 · 스캐너 들고 빨리 돌려도 안 출렁이고 레이저가 조준점에 닿아 스캔 · 기본 감도가 느리면 Esc 메뉴 감도 버튼
   - BUG-041: 종이 · 신문 · 커피컵 = 생길 때 · 집을 때 · 떨어질 때 · 통에 넣을 때 종이 소리, 캔 = 깡통 소리. **청취: 종이를 통에 넣을 때 `TrashDrop_03`이 종이인지, 캔을 넣을 때 `_01 · 02 · 04 · 05`에 종이가 안 섞였는지**
   - BUG-035: 벽시계 없음 · 1일차 영업 시작 대사 "전광판 시계가 16:00이 되면…" + 전광판 강조
   - BUG-036 (+032): 모니터 화면 판매 등록 · 진열장 · 탭 · ◀▶ 마우스 클릭, 방향키 · Enter · 금 테, Esc · 우클릭 나가기, Esc 메뉴 중 뒤 화면 안 눌림, 바인더 그대로
   - BUG-037: 빨리 돌려도 대걸레 안 돎 · 얼룩 위 `[좌클릭 꾹] 문지르기` 앞뒤로 문지름 + 소리 + 지워짐 · 다른 곳 좌클릭 휘두르기 · 도둑은 휘둘러야만 맞음
   - BUG-038: 떨어진 팩 우클릭으로 집고 빈 칸 보면 `[좌클릭] 빈 칸에 꽂기` → 꽂힘 소리 · messy-1 정지 풀림 · 만석이면 안내 없음 · 봉투 · 쓰레기통 그대로
   - PackResultCards: 팩 열 때 Console에 `inactive` 오류 없음 · 결과판 카드가 하나씩 나타남
3. 통과분 `Shift+F9` after 스크린샷 → BUG-035 ~ 038 · 040 · 041 카드 6절 결과 · 상태 `해결` · INDEX 상태 칸 (`/devlog bug BUG-0xx`)
- 열린 버그: BUG-030 · 031 (원인 아직 안 봄), BUG-039 (10팩 개봉 연출이 화면 위로 — 사용자 카드, 원인 아직 안 봄)

### 0-7) PC 모드 UI/UX 전면 개편 (12-01 ~ 12-02 새벽, 최신) — **커밋 · Play 확인 전**
- 브랜치 `claude/contest-pc-port-1201` · 하루 정리: [일일 노트 12-01](daily/2026-12-01.md) · 설계: [PC_UI_전면개편_설계_1201](../Assets/98.%20Doc/PC_UI_전면개편_설계_1201.md) · 예전 확인 목록: [PC포팅_Play_확인목록_12-01](PC포팅_Play_확인목록_12-01.md)
- **커밋됨**: `886692ff` PC 포팅 · `556bb3a7` 설계 meta · `9c6a526d` 카드 앞면(BUG-025) · `20612e28` 글꼴 아틀라스
- **커밋 안 함 (작업 폴더에 그대로)**: 아래 전부. 런타임 컴파일 오류 0개까지만 확인, **에디터 Play는 아직** (12-02 새벽 Play에서 나온 피드백만 반영)

| 묶음 | 파일 (새 = ★) | 상태 |
|---|---|---|
| 0단계 월드 글자 빠짐 | ★`UI/Skin/TmpOnTop` · `TextPlate` · `WorldUiOnTop` · `NoticeToast`(한 파일에 1단계 줄도 섞임 — 커밋 때 나눠 담기) | 스크린샷으로 글자 보임만 확인. 버그 카드 없음 → BUG-035로 쓸 것 |
| 1단계 화면 고정 HUD | ★`UI/Hud/` (`PcUiLayers` · `HudKit` · `HudBox` · `PcSubtitle` · `PcObjective` · `PcNoticeBar` · `PcHud`) · ★`Logic/NoticeQueue` · ★`Tests/NoticeQueueTests` · ★`Tutorial/ITutorialCaption` · ★`PcTutorialCaption` · `TutorialCaption` · `TutorialView` · `DayTransition` · `PlayAreaGuard` | Play 전. NoticeQueue는 Unity 밖 단독 실행 11/11, EditMode 러너는 아직 |
| 컴퓨터 · 바인더 화면 입력 | ★`Pc/PcScreenInput` · `PcFocusView` | Play 전 (BUG-032 "PC 화면 UI 클릭 불가"가 이 수정 뒤에 다시 나왔는지 먼저 확인) |
| 팩 열기 새 흐름 | `TearGestureOpen` · `PcRig` · ★`Core/ScreenPose` · `CardRevealer.IsFlipping` · `BoxOpening` | 우클릭 → 정면 **살짝 위(6%)** · **1.6배** (처음 +20% · 1.3배에서 BUG-026으로 바꿈) → Space 꾹 0.8초 자르기 · 떼면 0.25초 되감기 → Space · 좌클릭 넘기기 · 넘기는 동안 시점 고정 |
| 봉투 · 쓰레기 · 키 안내 | ★`Pc/PcBagDrop` · ★`PcTrashDrop` · ★`PcAim` · ★`PcMopSwing` · `PcHand` · `PcCrosshair` · `Broom` · `ThiefDirector` · `TutorialPcText` | 쓰레기 줍기 1.8m · 주운 쓰레기 오른쪽 아래 0.6배(BUG-033) · 대걸레 좌클릭 휘두르기 때만 도둑 맞음(BUG-034) |
| 시작 · 메뉴 · 클릭 판정 | `PcRig.ResetLook` · `DayTransition` · `RigTurnProbe`(PC는 안 붙음) · ★`UI/Hud/PcPauseScreen` · `PauseMenu` · `PcFocusView`(BUG-027) | 일시정지 메뉴 화면 고정 + 방향키/Space · 손 레이 SphereCast 3.5cm · 화면 버튼 판정 18% 넓힘 · 쓰레기통 투명 상자(Ignore Raycast) 레이 통과 |

- **버그 카드**: 026 · 027 · 028 · 029 · 033 · 034 = 고침 (Play 확인 전, 4 · 5절 작성, 6절 결과 · after 스크린샷 비어 있음) / 030 · 031 · 032 = 열림 (원인 아직 안 봄) / 034는 ⭐ 후보로 INDEX에 올림
- **다음 세션 순서**
  1. Play (PC 방식) — 아래 순서로, 이상하면 F9 카드
     - 시작: 타이틀 → 가게 시선 수평
     - Esc 메뉴: 화면 가운데 · 금 테 · ↑↓ · Space · 마우스 · 닫은 Space가 게임으로 안 샘
     - 집 모니터 · 바인더: 마우스 클릭 · 방향키 + Enter · Esc (BUG-032 재확인)
     - 1일차 선물 팩: 우클릭 → 정면 살짝 위 · 1.6배 → Space 꾹 · 떼면 되감김 → Space · 클릭 넘기기 → 시점 풀림 (BUG-026 · 031)
     - 첫 계산: 찍은 물건 들고 봉투 조준 → `[좌클릭] 봉투에 담기`
     - 쓰레기: 1.8m 밖 안내 없음 · 통 옆 쓰레기 잡힘 · 오른쪽 아래 작게 보임 · 통 좌클릭 버리기 · 우클릭 내려놓기 (BUG-033)
     - 도둑: 겨누기만 하면 안 맞음 · 좌클릭 휘두르면 맞음 · 얼룩 닦기 그대로 (BUG-034)
     - 10팩 상자 버튼: 카드 묶음이 화면 가운데 · 끝까지 넘기면 시점 풀림 (BUG-028 · 029)
     - 집: 불 끄고 자기 스위치 → 다음 날, 모니터 클릭 → 컴퓨터 화면 (BUG-027)
     - Unity Test Runner EditMode 전체 (NoticeQueueTests 포함)
  2. 남은 열린 버그 BUG-030(게임 시작 화면) · 031 · 032
  3. Play 통과분 Shift+F9 after → 카드 6절 · 상태 `해결` · INDEX
  4. 커밋을 묶음별로 나누기: ① 0단계 TmpOnTop + BUG-035 카드 ② 1단계 HUD ③ 조작 · 버그 수정(BUG-026~034) — `NoticeToast`는 줄 단위로 나눔. `DevLog/screenshots/_inbox/` 사진 2장은 어느 카드 것인지 확인
  5. 설계서 나머지 단계: 입력 상태 관리(PcInputMode) · 운영체제 슬라임 커서 · 모니터 화면 캔버스 전체 교체 · 물건 조준점 아래 매달기 · 튜토리얼 문구도 `PcAim` 키 이름에서 만들기
- **조정 손잡이** (값만 바꾸면 됨): `ScreenPose.PcRaise` 0.06 · `TearGestureOpen.pcPresentScale` 1.6 · `PcHand.HitRadius` 0.035 · `PcScreenInput.PadRatio` 0.18 · `PcTrashDrop.PickReach` 1.8 / `CarryScale` 0.6 · `PcMopSwing` 폭 0.9m · 0.3초 · `PcPauseScreen.FitHeight` 0.62
- **주의**: `CardRevealer` 399줄 — 더 고치려면 나눌지 먼저 물어볼 것. 일시정지 메뉴는 PC에서 판을 화면 캔버스로 **옮기므로** 판 안에 3D 글자(TextMeshPro)가 있으면 안 보일 수 있음

**지금 상태**: 11-18 작업이 모두 `main`에 있고, 배치 모드로 `Rebuild Street Blocks Prefab` → `Build Shop Scene`까지 실행해 커밋함(`730494d`). EditMode **180/180 통과**. 에디터 Play · 실기기 확인은 전부 아직.
- 다시 빌드할 때 배치 모드 진입점: `CardShop.EditorTools.Interior.InteriorBuilder.RebuildBlocksAndSceneFromCommandLine` (거리 보강 프리팹 + 씬 한 번에). 씬만이면 `CardShop.EditorTools.ShopSceneBuilder.Build`
- 배치 모드 실행 뒤 `Assets/XR/Settings/OpenXRPackageSettings.asset`이 fileID 순서만 바뀌어 수정됨으로 뜸 → 되돌리면 됨(커밋 안 함)

### 0-6) 튜토리얼 (11-19 밤 ~ 11-20 새벽, 다른 세션 · 최신)
- 설계: [튜토리얼_설계](../Assets/98.%20Doc/튜토리얼_설계.md) (12장 = 구현 현황) · 결정: [DEC-026](decisions/DEC-026-튜토리얼은-처음-생길-때-안내하고-정지는-2번만.md)
- 커밋: 설계 `11f26b1` → 구현 1·2묶음 `3e12cb6` → main 병합 · push `b69df88`
- **씬을 다시 빌드하지 않아도 됨**: `TutorialDirector.Install`(`RuntimeInitializeOnLoadMethod`)이 씬이 열리면 스스로 생김. 하이라이트 이름표 · 카운터 메모 · 일시정지 메뉴 [안내 다시 보기 / 건너뛰기] · 타이틀 [안내 켬/끔]도 실행 중에 붙음
- 흐름: Intro 사장님 선물 팩(잡기 · 자르기 · 넘기기) → 영업. **게임 정지는 2번**: 1일차 첫 계산(물건 1개), 3일차 첫 도둑. 정지는 `GameFlow.IsHeld`(시간만 멈춤, 메뉴 안 뜸). 기다림 · 정지 단계는 120초 안전 시간
- 데이터: `CampaignConfig.asset` 1일차 청소 = 쓰레기만
- **Play 확인 전**: 설계서 11장 목록. 특히 ① 첫 계산 정지 중 메뉴가 안 뜨고 찍기 · 봉투가 되는지 ② Intro 뒤 계산대 카드 더미가 치워지는지 ③ 일시정지 메뉴 버튼 6개가 겹치지 않는지
- 300줄 규칙: `CardRevealer`(420줄)에 알림 2줄만 추가, 나누기는 안 함
- DEC-026 "이유" 칸은 사용자
- (11-20 추가) 3묶음: 정지 중 조명 낮추기 · 잠그기 선택지 · 접힌 팩 발견 대사 · 조작 안내 판 · 알바 수칙 포스터. Play 확인은 설계서 12-1

### 0-5) 11-19 밤 · 사용자 수면 중 작업 (사용자가 고른 8개 + 추가)
아침에 먼저 볼 것: [확인 목록](리팩토링_Play_확인목록.md) **H 절** (H1~H8), 그다음 G 절 남은 칸.

| 작업 | 커밋 | 비고 |
|---|---|---|
| 기록: BUG-014~016 · DEC-021~025 | `155a43a` | 각 카드 "이유" · "배운 점" 칸은 사용자 |
| 레어 이하 모두 팔기 (견적 → 4초 안에 한 번 더) | `ef0e607` | `SalesRules` 테스트 1개 |
| 왼손 손목 보유 재화 `WristWallet` | `1a00455` | 손목 안쪽(엄지 쪽) 기준. 반대면 인스펙터에서 자리 · 각도 |
| 도둑: 맞으면 전신 휘청(Stun01) + 검은 옷 | `3e2ea62` | `Customer.controller` 다시 만듦(Reaction 레이어). 복장 = 몸 전체 어둡게(에셋 교체 아님) |
| 쓰레기 소품 4종 (캔 · 종이 · 신문 · 커피컵) | `8119c74` | |
| 사운드 연결 틀 (SoundBank 33칸 · BGM · 발소리) | `a264c3b` | 소리 파일은 없음 → [사운드 에셋 후보](사운드_에셋_후보.md) |
| BinderView 나누기 397 → 288줄 | `14361f6` | 테스트 6개 |
| 씬 다시 빌드 | `16b3d33` | |
| (추가) 도둑 길이 대기 줄을 스치지 않게 | `eaa2378` | 테스트 1개 |
| (추가) 디버그 패널: 도둑 지금 등장 · 손님 1명 지금 | `2f7cdab` | 아침 Play 확인용 |
| (추가) 제안서: [UI 테마 · 간판 · 첫 등장 연출](UI테마_간판_타이틀연출_제안.md) | `24a5070` | **결정 필요**: 테마 · 간판 · 가게 이름 · 첫 등장 |

### 0-4) 11-19 플레이 피드백 반영 (최신, `80a353b`)
- 하루 정리: [일일 노트 11-19](daily/2026-11-19.md) · 무엇을 왜: [플레이피드백_11-19_작업계획](플레이피드백_11-19_작업계획.md) · 확인: [리팩토링 Play 확인 목록](리팩토링_Play_확인목록.md) G 절
- `CustomerDirector` 436 → 276줄 + 손님 동선 개편(진열대 뒤 구매 2칸 + 창가 대기 줄). 씬은 사용자가 Build Shop Scene 다시 실행함(Buy_ · BrowseWait_ 지점 있음)
- 씬을 다시 빌드하지 않아도 되게 스스로 붙는 컴포넌트 2개: `PlayerMoveRules`(XR Origin), `FreePackOffer`(선반 오브젝트) — `RuntimeInitializeOnLoadMethod`
- **Play 확인 남음**: G2 · G4 · G5 · G7 · G13 · G15~G21, E1~E3, F1 · F6 · F7
- 커밋 안 함: `Prompts/튜토리얼_하이라이트_VR.md` (다른 세션에서 만든 프롬프트, 사용자 판단)
- 해석해서 만든 것 (맞는지 확인 필요): "대기 줄이 없으면 계산대로 바로" = 구매 대기 줄 없음 → 오른쪽 길 + 빈 계산대 → 곧장, "상자 카드 팩 진열 때 등급 연출" = 하이라이트 카드

### 0-1) 코드 리뷰 + 리팩토링 1·2·3단계 + CardRevealer 개선 (11-18 밤, Claude)
게임 코드(Runtime) 전체를 리뷰하고 1·2·3단계를 진행함. **Play 확인은 리팩토링이 다 끝난 뒤 한 번에 → [리팩토링 Play 확인 목록](리팩토링_Play_확인목록.md)**
- **3단계 (구조)**: 카드 더미 장부를 `Presentation/CounterPile`(순수 C#, 테스트 7개)로, 카드 오브젝트 재사용을 `Presentation/CardRevealPool`로 `CardRevealer`에서 떼어 냄. 계산대 줄 칸 순서는 `Logic/CustomerLine`(테스트 5개, "떠나는 손님은 걸어 나갈 때까지 칸 유지" 규칙)으로. 결과판 · 더미 정보 팝업은 개봉 흐름과 붙어 있어 `CardRevealer`에 남김. EditMode 198/198
- **CardRevealer 개선 1번 (AI-005 계획)**: 카운터 더미 모양(날려 쌓기 · 옆면 덩어리 · 보관함 연출)을 `Presentation/CounterPileView`로 뗌 (863 → 779줄). 2번 완료: 트리거 한 번 · 꾹 누르기 · 게이지 · 진동을 `Presentation/RevealInput`으로 뗌 (779 → 733줄). 3번 완료: 등급 연출(소리 · 진동 · 폭죽 · 레전더리 흔들림 · 갓팩 예고)을 `Presentation/RevealFx`로 뗌 (733 → 680줄). 4번 완료: 눈앞 카드 묶음(채우기 · 솟아오르기 · 당기기 · 건너뛰기)을 `Presentation/RevealStack`으로 뗌 (680 → 617줄). 5번 완료: 상자 결과판 → `BoxResultBoard`, 더미 정보 판 → `PileInfoPopup` (617 → 561줄). **AI-005 계획 끝**: `CardRevealer`는 개봉 진행 순서(①개봉 → ②넘기기 → ③결과) · 페이즈 반응 · 전체 정리만 맡음. 이어서 설정값 48개를 부품마다 인스펙터 묶음(`[Serializable] Settings`)으로 옮김 — 씬 값이 모두 기본값과 같아 잃는 값 없음 (561 → 415줄). 개봉 진행은 코루틴 유지(Awaitable은 취소 신호를 모든 단계에 넘겨야 해 버그 위험만 커짐). `SceneSetupTests`의 "비워도 되는 필드" 판정이 중첩 묶음 경로도 따라가게 고침
- **고친 버그 9개**: 일시정지 중 찍기 · 봉투 · 청소가 되던 것(빠른 계산 보너스 꼼수), 상자 뒤 단일 팩 더미가 10cm 떠 쌓이던 것(`pileIndex`), 건너뛰기 안내 "유니크 이상" → "갓팩"(DEC-004), 1일차 아침 "어제는…" 대사, 화면 전환 중 "처음부터 다시"가 메뉴만 닫던 것, 들고 있던 진열 팩이 정리 때 슬롯 아래로 떨어지던 것, 걸어오는 동안 손님 인내심이 닳던 것, 인기 배율 1.3일 때 가격 1원 모자라던 것(테스트 추가), 건너뛴 카드가 날아가는 중에 잡히던 것
- **지운 것 (약 −240줄)**: 카드 뒤집기 코드, 팩 · 상자 빛줄기 · 특수 팩 예고 · 아치 배치(DEC-004로 꺼져 있던 것), `BinderStash`(PileStashed와 중복), 듣는 곳 없는 이벤트(`PacksOpened` · `CustomerServed` · `Wallet.Changed`), 안 쓰는 속성들, 테스트 전용 `ServeCustomer` · `TryDisplay`, 디버그 `hideInRelease`
- **합친 것**: 대사 읽기 3곳 → `Core/LineParser`, "마지막 날" 판단 → `CampaignConfig.IsLastDay`, 바인더 카드 날리기 → `CardRevealView.FlyTo` 재사용
- 남겨 둔 것: `ActivatePackOpen`(설계서 7-2 예비 개봉 방식, 지울지는 사용자 결정), 눈높이 다시 맞추기 3곳(뒤처리가 서로 달라 합치지 않음)

### 0-2) 사용자 이동 중 혼자 한 일 (11-18 밤, Claude)
- **분리 회귀 검토**: 오늘 나눈 `CardRevealer`를 분리 전(`7556d58`)과 길마다 비교 → 의도하지 않은 동작 변화 없음. 잠재 문제 1건 수정(`CounterPile.TakeAll`이 날아가는 상자 카드 장부까지 지우던 것, 지금은 닿지 않는 경로), 인스펙터 실시간 조정이 부품에 반영되는지 테스트로 고정(`SettingsLiveTuningTests`)
- **일차 진행 테스트 4개** (`DayProgressTests`): 마지막 날 판단 · 하루 넘기기 · 마지막 날에만 진열 카드 반환
- 손님 이동 계산 매 프레임 할당 제거(`CustomerSteering`), 컴파일 경고 0개 확인. EditMode **204/204**
- **결정 필요 (사용자)**:
  - [큰 클래스 나누기 제안](../Assets/98.%20Doc/큰_클래스_나누기_제안.md): ThiefDirector → CustomerDirector → BinderView 순서 제안 (300줄 규칙이라 코드는 안 건드림)
  - 설정 묶음에서 같은 값이 두 곳이 됨: 결과함 높이 · 글자 크기(`resultPanelHeight/FontSize` ↔ `pileInfoSettings.Height/FontSize`), 카운터 카드 크기(`pileSettings.CounterScale` ↔ `boardSettings.CardScale`). 지금 값은 같음. 한 값으로 묶을지, 따로 조정할 수 있게 둘지
  - 보관함 연출 교체 지점(`CardRevealer.Stash` 공개 속성)을 쓰는 곳이 없어 지움 → 바인더 연출을 따로 넣을 계획이 있으면 `CounterPileView`에 다시 열면 됨

### 0-3) ThiefDirector 분리 (11-19, [큰 클래스 나누기 제안](../Assets/98.%20Doc/큰_클래스_나누기_제안.md) 1순위)
- 369 → 266줄. 팩 상태 플래그 3개(`carrying` · `packDropped` · `stolenToday`)를 `Logic/FreePackState`(Home · Carried · Dropped · Stolen · Gone, 순수 C#)로, 등장 타이머를 `Logic/SpawnClock`(순수, 손님도 나중에 같이 씀)으로, 팩 옮기기를 `Customers/FreePackHolder`, 복면 · 키 · 손을 `Customers/ThiefBody`로. 테스트 `FreePackStateTests` 13개
- 인스펙터 값 · 연결은 그대로 두어 씬을 다시 빌드하지 않음 (Unity가 열려 있었음)
- **EditMode는 아직 못 돌림** (Unity 에디터가 열려 있어 배치 실행 불가). 컴파일은 세 묶음 모두 오류 · 경고 0. Play 확인은 목록 F1~F7

### 1) 마지막 빌드 테스트 피드백 반영 (사용자가 외출 후 전달 예정)

### 2) Play / 실기기에서 볼 것
- **P1 한 판 완주 (11-18 저녁, 커밋 전/후 확인)**: 앱 시작 → 가게 앞 인도(노을빛)에 서서 타이틀 판이 보이는지 · 글자 크기 · 판 거리(1.4m) → [영업 시작] 페이드 후 계산대 자리 → 1일차 바로 영업(인트로 자동) → 정산 판(카운터 위) 숫자 · [확인] → … → 최종 판 → [타이틀로] 페이드 후 다시 인도. 일시정지 "처음부터 다시"도 페이드로 인도로 가는지. **Release 빌드에서 디버그 패널 없이** 끝까지 가는지가 핵심
  - 판 위치는 `ShopLayout.TitleSpawnPos` · `TitleBoardPos` · `ResultBoardPos`
  - **디버그 패널은 기기(Development 빌드)에서 숨긴 채 시작**: 왼손 메뉴 버튼 → 일시정지 메뉴 [디버그 패널 보이기/숨기기]로 켜고 끔(계산대 오른쪽 고정 자리). 에디터에서는 켜진 채 시작, Release 빌드에는 버튼 · 패널 모두 없음
- **카드 도둑** ([설계](../Assets/98.%20Doc/카드도둑_설계.md) 6장): 복면 위치 · 크기 · 앞쪽, 달리기 동작, 빗자루 크기 · 휘두르기 판정(머리 속도 1 m/s), 무료 팩 받침이 상자 열기 · 퇴근 버튼과 안 겹치는지, 떨어진 팩을 레이저로 줍기 쉬운지
  - 빨리 보려면 `CampaignConfig.asset`의 Thief `firstDay`를 잠시 1로 (등장 = 영업 시간 25~60% 사이)
- **4차 피드백**: 물건 쥐고도 회전 · 이동, 구름 말풍선 모양 · 크기, 퇴근 혼잣말 두 줄, 차 바퀴 회전 방향
- **거리**: `Road_Bare_01` 타일 크기 · 높이가 `Road_01`과 맞는지(가운데 구간은 5mm 위로 덮음), 차선 위치, 안개(35~85m) 색이 하늘과 어울리는지, 차 최대 5대
- **3차 피드백**: 부드러운 회전(60도/초), 청소 놓을 곳 표시(`DropHint`, 들어가면 초록), 청소 물건 잡기 · 놓으면 떨어짐, 청소 자리(시야 위주 · 0.9m 간격), 손님끼리 피해 걷기, 언제나 일시정지
- **2차 피드백**: 카드팩 빨리 넘기기 1.5초, 바인더 속성 탭(오늘 인기 속성 ★)
- **청소** ([구현 메모](../Assets/98.%20Doc/청소시스템_구현_메모.md)): 쓰레기 · 흐트러진 팩, 마감 정리 30초, 진행 패널 "마감 정리 n초 · 청소 n곳"
- **계산** ([확장 설계](../Assets/98.%20Doc/계산시스템_확장_설계.md) 10장): 찍기 → 봉투 → 결제, 물건 4칸 간격(18cm) · 포스기 글자 · 결제 버튼 위치, 봉투 위치, 상자 크기 겹침, 빠른 계산 기준이 빠듯한지, 정산 로그 "빠른 계산 N건 · 떠난 손님 N명"
  - 피규어 · 상자는 2 · 3일차부터 → 1일차에 보려면 `ShopItemConfig.asset`의 `firstDay`를 잠시 1로
- **1차 피드백** ([설계](../Assets/98.%20Doc/기기테스트_피드백_설계.md)): 계산대 물건 높이(BUG-011), 손님 줄 · 통로(BUG-012), 집 위치 (0, 0, −60), `StreetLife`
- **눈높이 · 경계** (BUG-008 · 009): 앉아서 시작 → 일어서기 → 헤드셋 벗었다 쓰기 / 앱 다시 실행 / 스틱 이동 후에도 1.6m인지, 일시정지 메뉴 "눈높이 다시 맞추기", 인도 끝 · 도로 쪽 · 골목에서 혼잣말 · 잠금 2초가 적당한지
- 확인 후 버그 카드 BUG-008~012에 결과 · after 사진. before 사진은 영상 원본(구글 드라이브)에서 캡처해 `DevLog/screenshots/BUG-NNN/before.png`

### 3) 사용자가 채우거나 정할 것
- **결정 기록 "이유" 칸**: [DEC-011](decisions/DEC-011-계산-확장은-합계-자동과-봉투-담기로.md) · 새 초안 [DEC-016](decisions/DEC-016-거리-끝은-막지-않고-도로-연장과-안개로.md) 거리 끝 · [DEC-017](decisions/DEC-017-쥔-물건의-스틱-조작을-끄고-이동-회전을-우선.md) 쥔 물건 스틱 · [DEC-018](decisions/DEC-018-청소-물건은-놓으면-그-자리에-떨어짐.md) 청소 물건 떨어짐 · [DEC-019](decisions/DEC-019-카드-도둑은-무료-팩을-훔치고-빗자루로-잡음.md) 카드 도둑
- **일일 노트 11-18** "AI 협업" 표의 (채우기) 칸
- **결정 대기**: I1 · I2 진열대 + 떨어진 물건 정리 ([기기테스트_피드백_설계](../Assets/98.%20Doc/기기테스트_피드백_설계.md) 5장), 청소 메모 2장 C1(소켓 대신 놓기 판정) · C2(팩 꽂이 위치)

### 4) 다음 구현 후보 (2026-11-18 우선순위 재조정 — 근거: [타이틀연출_손님_설계](../Assets/98.%20Doc/타이틀연출_손님_설계.md) 0장)
발견: 출시(Release) 빌드는 디버그 패널이 꺼져 **타이틀 · 인트로 · 정산 · 최종에서 넘어갈 방법이 없음** → 한 판이 끝까지 안 돎.

| 순위 | 작업 | 이유 |
|---|---|---|
| P1 | ✅ 코드 완료 (Play · 실기기 확인 전) **디버그 없이 한 판 완주**: 실시간 타이틀(가게 앞 인도 + 타이틀 판) · 인트로 자동 진행 · 정산 판 · 최종 판. `TitleBoard` · `SettlementBoard` · `FinalBoard`(`PhaseBoard`), `ResultTexts`, `PhaseBoardBuilder`, `DayTransition` 구역 3개. EditMode 186/186 | 시연 · 포트폴리오 영상의 시작과 끝. 막힌 진행 해소 |
| P2 | 튜토리얼 (인트로 페이즈: 사장님 첫 팩 · 업무 소개) | 처음 해 보는 사람이 시연에서 막히지 않게 |
| P3 | 경계 앞 라바콘 · 바리케이드 (눈에 보이는 경계) | 작고 체감 큼. 타이틀에서 인도에 서므로 함께 보임 |
| P4 | 타이틀 비행 영상 (Cinemachine + Recorder로 Shop 씬 거리 녹화 → 곡면 스크린 → 디졸브) | P1만으로 타이틀은 완성. 연출 덧붙임 |
| P5 | 커브 착시 (DEC-016에서 미룸) · 계산 확장 7단계 키패드 | 후반 · 선택 |

### 참고: 11-18 한 일 (자세한 것은 [일일 노트](daily/2026-11-18.md))
- 손님 · 바코드 계산, 가게 · 집 인테리어, 카드 구성 변경
- 기기 테스트 버그 BUG-008~010, 1~4차 기기 피드백(BUG-011~013), [리팩토링](리팩토링%20정리%20결과.md) 1~3차
- 계산 확장 1~6단계(DEC-011~013), 청소 2종 + 마감 정리(DEC-014), 손님 물결(DEC-015), 카드 도둑(DEC-019)
- 위치 기억: 씬에서 손으로 옮긴 계산대 물건 · 손님 지점은 `PlacementKey` / `PlacementMemory`로 `Build Shop Scene`을 다시 실행해도 유지

## 1. 지금 상태 (한 줄 요약)
7일 루프가 돌고, 영업(손님 · 계산 · 청소 · 카드 도둑) → 퇴근 후 개봉 · 바인더 · 판매 등록 → 집까지 코드가 들어가 있습니다. 11-18 작업은 **에디터 Play · 실기기 확인 전**입니다. 정산 화면 · 튜토리얼은 아직 없습니다.

| 영역 | 상태 |
|---|---|
| 데이터 (SO, 카드 50장 CSV) | ✅ 완료 |
| 흐름 (페이즈 7개, 일시정지 · 집 페이즈) | ✅ |
| 팩 확률 · 선반 · 개봉 규칙 · 상자 | ✅ 완료, 테스트로 고정 |
| 자르기 개봉 · 한 장씩 넘기기 · 상자 일괄 연출 | ✅ 실기기 확인함 (상자 연출 · 빨리 넘기기 1.5초는 확인 전) |
| 등급별 연출 (빛 · 소리 · 파티클) | ⏳ 멈춤 · 진동 · NEW 배지. 소리 클립은 아직 없음 |
| 바인더 · 판매 등록 · 커뮤니티 | ✅ 코드 완료 (바인더 속성 탭 포함) |
| 손님 · 계산 (장바구니 · 포스기 · 봉투 · 품목 · 계산 평가) | ✅ 코드 완료, 실기기 확인 전 |
| 청소 (쓰레기 · 팩 정리 + 마감 정리) | ✅ 코드 완료, 실기기 확인 전 |
| 카드 도둑 | ✅ 코드 완료, Play · 실기기 확인 전 |
| 거리 · 집 (거리 보강 · 차 · 행인 · 안개) | ✅ 코드 완료, 렌더 · 실기기 확인 전 |
| 카드 캐릭터 그림 | ⏳ 30/50장. 배경(`BG/`) 0장 |
| 정산 화면 · 튜토리얼 | ❌ 시작 전 (정산은 로그만) |

## 2. 다른 PC 준비
1. **저장소 받기**: 이 PC에서 push한 뒤 `git pull` (오늘 커밋은 아직 push 전일 수 있음 — `git log origin/main..main`으로 확인)
2. **Unity 6000.3.15f1** + Android Build Support(OpenJDK · SDK · NDK 포함) 설치. 다른 버전으로 열면 패키지·씬이 바뀔 수 있습니다.
3. 처음 열 때 `Library/`를 새로 만드느라 오래 걸립니다. XRI Starter Assets 샘플은 저장소에 들어 있어 따로 임포트하지 않아도 됩니다.
4. 열고 나서 확인
   - `Tools > CardShop > Validate Data` → 오류 0개 (경고 1건 "아트 누락"은 배경 그림이 아직 없어서 정상)
   - Test Runner(EditMode) → 180개 통과 (2026-11-18 기준)
   - `Assets/00. Scenes/Shop.unity`를 열고 Play
5. **Quest 연결**: 헤드셋 개발자 모드 · USB 디버깅 허용. adb가 `unauthorized`면 헤드셋 개발자 설정에서 USB 디버깅 권한을 취소하고, 다시 꽂아 **RSA 키 지문이 있는 창**에서 허용합니다.
   - 빠른 테스트: Quest Link / Air Link로 연결하고 에디터에서 Play
   - 빌드: `Tools > CardShop > Quest > Build APK (Development)` (처음 한 번은 `Apply Build Settings`)
6. **Claude 작업 환경** (저장소 밖이라 따로 챙길 것)
   - `/devlog` 스킬은 저장소 `.claude/skills/devlog/`에 있어 그대로 동작합니다.
   - 대화 기록 `~/claude-worklog`는 별도 저장소입니다. 다른 PC에도 clone하고 `install.py`로 설치해야 이어서 기록됩니다.
   - Claude 메모리(PC별 저장)에 있던 규칙 하나는 새 PC에서 다시 알려 줍니다: **"버그를 보고하면 고치기 전에 before 스크린샷(F9 / Shift+F9)부터 요청"**

## 3. 테스트하는 법 (지금 기준)
- 개봉은 **퇴근 후 페이즈에서만** 됩니다. 디버그 패널의 `퇴근 전으로 건너뛰기`를 누르고 테스트합니다.
- 팩 열기: **왼손 그립**으로 선반 팩을 잡으면 눈앞에 뜸 → **오른손 트리거**를 누른 채 윗부분 흰 선을 따라 그음(손끝 또는 레이저) → 70%면 개봉
- 카드 넘기기: **오른손 트리거**를 누를 때마다 맨 앞 카드가 카운터로 날아감
- 에디터 시뮬레이터(키보드·마우스): Shift를 누르고 있으면 왼손, 떼면 오른손으로 입력이 갑니다. "왼손 그립 유지 + 오른손 트리거"는 **빠른 동작 토글**(`` ` ``로 그립 선택 → Space로 켜기)로 그립을 켜 둔 뒤 오른손 트리거를 누릅니다.
- 원하는 결과 강제: 디버그 패널 `다음 팩: 갓팩 / 레전더리 확정 / 유니크 히트`
- 시점이 낮거나 높으면 디버그 패널 `눈높이 맞추기 (1.6m)`

## 4. 확인이 남은 것 (먼저 할 일)
- [ ] **Quest 실기기(또는 Link)에서 자르기 · 넘기기 확인** → BUG-001 · 002 · 003 상태를 "해결"로 확정, after 사진 추가 -> 사진 촬영 완료 (해결됨 )
- [ ] 여러 번 연속 개봉해도 카드 묶음이 눈앞에 나오는지 (BUG-003 재확인) -> 정상 작동
- [ ] 자르기 판정 범위(위아래 4cm, 앞뒤 8cm)가 실제 손에 맞는지. 값은 `Pack.prefab`의 `TearGestureOpen`에서 조정 - 정상 작동
- [ ] 눈높이 보정이 서서·앉아서 모두 자연스러운지 -> 자연스러움
- [ ] NEW 배지가 카드 오른쪽 위에 잘 보이는지(크기·위치는 `CardRevealView.CreateNewBadge`), 유니크 진동 2번이 구분되는지 -> new 가 너무 커서 카드가 잘 안보임 더 작게 표시
- [ ] 카드 아트: 새 수퍼레어(3차) 프롬프트로 생성해 몸 모양이 지켜지는지 (DEC-002 "다시 보면" 채우기)
- [ ] **적용한 카드 그림 29장이 카드 위에서 어떻게 보이는지** 에디터에서 확인. 특히 레전더리(F-L · W-L · E-L)는 프레임 밖으로 튀어나오는 등급이라 위치 · 크기가 어긋나면 `CardRarityStyles.asset`의 `charScale` · `charOffsetY` 조정
- [ ] 누끼 결과 중 남은 흠: E-SR 돌 뒤 작은 밝은 조각과 바닥 점 1개, F-L 몸 아래 주황빛(불빛 반사로 보고 남김)

## 5. 다음 작업 (설계 문서 기준 순서)
**시연 피드백 반영** — 분석·설계·구현 현황은 [`시연피드백_분석과_설계.md`](../Assets/98.%20Doc/시연피드백_분석과_설계.md) (7장까지, 구현 현황은 "구현 현황" 목록).
- 구현함(Unity 확인 전 포함): NEW 배지(BUG-004·006) · 접힘(얇은 호일 팩 + 윗띠 모서리 9mm) · 카드·팩 크기/거리 · UI 간격·호버(BUG-005) · 일시정지 메뉴 · **집 페이즈**(페이드 1.3초+암전 0.8초, 집 구역, 침대, 조명) · 아침 대사(전날 카드팩 결과별 `MorningLines` + `MorningLineSet` SO)
- **먼저 할 일**: `Build Pack Prefab` → `Build Shop Scene` 다시 실행 → 테스트(EditMode) 통과 확인 → Quest 빌드로 확인(페이드 · 말풍선 겹침 해소 · 메뉴 버튼 바인딩 · NEW 배지 · 접힘 모서리). 버그 카드 BUG-004 · 005 · 006은 "열림" 상태(원인·해결만 기록) — 확인 후 결과 · after 사진 추가
- **아침 대사 문장**은 Opus로 생성: [`아침대사_생성_가이드.md`](../Assets/98.%20Doc/아침대사_생성_가이드.md) → `MorningLineSet.asset`의 Lines 칸에 `기분|문장` 줄로 붙여 넣기
- 다음 구현 순서(문서 7-6): ~~② 바인더(보관함 = 바인더)~~ ✅ 코드 완료(2026-11-17, `Build Shop Scene` 다시 실행 · Unity 확인 전) → ~~③ 판매 등록(진열 수퍼레어 이상 / 즉시 판매 전 등급·기준가 60%)~~ ✅ 코드 완료(2026-11-17, `SalesRules` + `SalesPanel`, `Build Shop Scene` 다시 실행 · 테스트 · Unity 확인 전) → ④ 커뮤니티(오늘·내일 인기 속성 예보) **[완료: 코드 작성, Unity 컴파일·실기기 확인 전. `CommunityBoard` + `CommunityScreen`]** → ~~개봉 맛(윗부분 뜯김·카드 더미·결과함)~~ ✅ 코드 완료(2026-11-17, `PackTearEffect` · `CardPileLayout` · `PackResultPanel` · `ICardStash`, `Build Pack Prefab` 다시 실행 권장 · 테스트 · Unity 확인 전. 바인더 연결은 `CardRevealer.Stash`에 넣기만 하면 됨) → ~~상자 일괄 연출(한 장씩 + 스킵, 유니크·레전더리 강제 공개, 갓팩 별도 연출)~~ ✅ 코드 완료(2026-11-17, `CardRevealer.PackSequence` 단일·상자 통일 + `RevealQueue` · `HoldToSkipTimer` · `BoxOpenEffect` · `SkipHoldGauge` · `RevealBurst`, `BoxRevealTests` 추가. 빌드 메뉴 재실행 불필요(실행 중 생성) · 테스트 · Unity 컴파일 · 실기기 확인 전). 선생님 제안(개봉대·입체 배치·홀로그램 셰이더)은 설계만 끝, 구현 여부는 사용자 결정 대기
- 접힘 발견 보상(사장님 혼잣말 "영업비밀을 알아채버렸군…")은 사장님 대사 시스템이 생길 때 구현

개봉 연출 남은 것 (`Assets/98. Doc/카드팩_개봉연출_설계.md` 6장)
1. 등급별 효과음 클립 구해서 `Assets/02. Data/Configs/RarityRevealProfile.asset`의 `sound` 칸에 넣기 (코드는 연결됨)
2. 5번째 카드 빛샘, 특수 팩(갓팩·확정팩) 예고
3. 찢는 소리, 팩 윗부분 떨어지는 연출
4. 상자 50장 요약 화면

카드 아트 (`Assets/98. Doc/카드아트_Gemini_프롬프트_가이드.md`)
1. 남은 캐릭터 생성: A-U · A-L, 자연(N) 8장, 필드 · 간식 (공기·필드·간식 줄은 퇴고만 했고 생성 결과로는 아직 확인 전)
2. 누끼 → `DevLog/tools/card-nukki.ps1`로 `Char/<ID>_char.png` 만들기 → `Tools > CardShop > Import Cards CSV`
3. 배경 그림(`BG/`, CSV의 `bg` 열) 생성

그다음 설계서 일정 (`Assets/98. Doc/카드깡_시스템설계서_v1.md` 11장)
- 3일차: 등급 셰이더 → 바인더(표지 소켓 1개 자동 배치)
- 4일차: 손님 · 결제 · 청소 2종 · 정산 → 판매 진열대 (판매 규칙은 `Context.Sales`에 있음: `TryDisplay` · `ServeCustomer` · 하루 끝 `ReturnUnsold`는 DayEnd에서 자동)
- 5일차: 7일 캠페인 연결 → 점수 · 최종 화면 → 튜토리얼 → 시뮬레이터로 수치 재검증

## 6. 결정 대기
- [잠정] 카드 넘기기: 오른손 트리거 vs 집어 빼기(Grab) — 오른손 트리거로 카드 넘기기. 
- [잠정] 단일 팩 카드: 앞면 묶음(Pocket식) vs 뒷면으로 내고 한 장씩 뒤집기 — "5번째 빛샘"과 함께 검토
- 왼손잡이 설정(들기·자르기 손 바꾸기)을 넣을지 

## 7. 알아 둘 것
- MonoBehaviour는 **파일 하나에 클래스 하나, 파일 이름 = 클래스 이름**. 어기면 프리팹에서 조용히 Missing Script가 됩니다(BUG-001). 회귀 테스트 `PackPrefab_HasNoMissingScriptsAndOpenMethod`가 잡아 줍니다.
- Rigidbody가 있는 물체를 스크립트로 순간이동시킬 때는 `Teleport()`처럼 Transform과 Rigidbody를 **함께** 옮깁니다(BUG-003).
- **11-20부터 `Shop.unity`가 원본**입니다. 씬에서 직접 다듬고, 새 기능의 오브젝트 · 참조도 씬에 직접 넣습니다(빠진 연결은 `SceneSetupTests`가 잡음). 빌더는 `Tools > CardShop > 초기화 > Rebuild Shop Scene`으로 옮겨 초기화용으로만 남겼습니다 — 실행하면 거리 디테일 같은 손 작업이 사라지고 이름표(PlacementKey) · 자리표 위치만 되살아납니다.
- `NotoSansKR-Regular SDF.asset`은 다이내믹 폰트라 새 글자를 쓰면 저절로 바뀝니다. 커밋에 섞여도 정상입니다.
- **카드 그림 누끼**: Gemini는 투명 PNG를 잘 못 만들고, 배경을 지워도 바닥 그림자가 불투명한 회색으로 남습니다. `DevLog/tools/card-nukki.ps1`
  - `-Mode dark`: 어두운 단색 배경(공기 속성) · `-Mode light`: 흰색·밝은 회색 배경 · `-Mode shadow`: 이미 투명한 그림의 그림자만
  - 결과는 먼저 `-OutDir`로 임시 폴더에 뽑아 어두운 배경 위에서 눈으로 확인한 뒤 `Char/`에 넣습니다. 그림마다 그림자 기준값 조정이 필요할 수 있습니다(스크립트 머리말에 지난번 값).
  - 파일 이름은 CSV id의 `-`를 `_`로 바꾼 `<ID>_char.png`. CSV의 `char` 열은 이미 이 이름이라 CSV는 고치지 않아도 됩니다.
- 버그 사진: Unity Play 중 Shift+F9 → `DevLog/screenshots/_inbox/`, Unity 밖은 Win+Shift+S 후 `DevLog/tools/devlog-paste.ps1`.



## 8. 현재 빌드 시연 피드백:

### 카드 관련 피드백
- 카드팩을 까는 과정 중에 보여지는 카드가 보여지는 카드가 너무 작다.(카드팩을 까는 경험의 생동감이 없음)  ->카드 팩 열때 배치를 조금 더 앞으로 배치 (크게 보이기 위함) 다른 제안사항 확인 요망
- 새로운 카드가 나왔을 때 나오는 new 가 너무 커서 카드를 보는데 방해가 된다. (사이즈 줄이기)
- 카드팩 접힌 정도가 아주 작게 표현되어 자세히 봐야 눈치 챌수 있는 정도로 변경 (카드 오픈 했을 때의 연출이 아직 부족해서 카드 팩 까는 맛이 덜함)
- 카드팩을 뜯었을 때 뜯어지는 윗 부분 연출
- (선생님 피드백) 카드팩을 집었을 때 플레이어 눈앞에 바로 이동하는게 아니라, 지정된 위치로 이동하는 걸로 제안 -> 

### 카드팩 오픈 시스템 추가 설계
- 카드팩을 모두 다 열었을 때 카드를 확인 하는 방법이 데스크에서 보여지는 게 아니라, 카드팩을 다 열면 카드팩 결과함 UI 에서 바로 확인 가능한 구조로 시스템 설계
- 깐 카드팩의 카드들은 책상 위에 차곡히 쌓이고, 플레이어가 오른쪽 트리거로 쌓인 카드팩을 내 카드백 보관함에 넣을 수 있다.
- 10팩 카드팩 열었을 때 텍스트로 보여지는 방식이 아니라, 열팩을 한번에 까는 모습을 보여주고 한장씩 넘기는 방식으로 연출 변경 (빠르게 넘기기는 오른쪽 컨트롤러 트리거 3초 이상 꾹 눌렀을때  가능)



#### 게임 진행 관련 피드백
- quest 실행 후 플레이 하지 않아 기기 기동이 멈춘 후 재실행 하면 게임이 일시 정지 됨 -> 일시 정지 되어 이어서 플레이가 불가능 -> 다시 시작 하는 UI 버튼 구현
- UI 가 위 아래가 너무 붙어서 잘못 누르는 경우가 생김 (상하 간격 조금 더 벌리기)
- UI 를 raycast로 쐈을 때 피드백이 거의 없어서 어떤 UI 를 선택하는지 구분이 안됨 -> UI 에 컨트롤러 raycast 가 닿았을 때 확실한 피드백 주기 (색깔 변경 등)

### 시연하면서 하면서 생긴 이슈

1. 구현되었으면 했지만 이미 구현이 되어있었다. (왼쪽 컨트롤러로 집으면 카드팩 혹은 카드를 뒤집거나 다른 면을 볼수 있다 : 구현 안해도 됨, 이미 기능이있음 오른쪽 컨트롤러 그립을 잡으면 카드를 뒤집거나 다른면을 볼수 있었음)



### 선생님의 팁

vr 세이더 연출 - 홀로그램 화 처럼 셰이더를 구성하는 게 VR에는 잘 구현 될 수 있음 , 내 생각:  평면이 아닌 입체적인 UI 로 표현해서 카드 팩 배치를 구현하는게 더 좋겠다. 

