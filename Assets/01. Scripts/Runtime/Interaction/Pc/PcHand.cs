using CardShop.Customers;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC의 "손" 하나 (PC_포팅_설계 3-2): 카메라 가운데에서 나가는 XRI 레이 인터랙터.
    /// 오른손(handedness = Right)으로 등록하므로 HandFinder · 카드 넘기기 · 팩 자르기 등 "오른손 트리거"를 읽는 코드가 그대로 동작합니다.
    /// - 오른쪽 클릭 · E = 집기(그립): 클릭으로 집고 다시 클릭으로 놓음(<see cref="PcGrabButton"/>) (12-01 키 조율: FPS식)
    /// - 왼쪽 클릭 · F · 스페이스 = 쓰기(트리거): 스캔 · 카드 넘기기 · 누름 버튼. 쥔 물건 + 봉투 · 쓰레기통 조준 = 넣기, 빈손 + 쓰레기 = 줍기 (<see cref="PcAim"/>)
    ///   빈손으로 누름 버튼(XRSimpleInteractable: 결제 · 퇴근 · 상자 열기)을 가리키고 누르면 그 버튼을 누르는 동안 선택
    /// - 쥔 물건: 화면 앞 HoldDistance에 들고, R을 누른 채 마우스로 돌려 보기, 휠로 가까이 · 멀리
    /// - 레이 방향은 PcRig가 정함(<see cref="SetPointer"/>): 둘러볼 때 화면 가운데, 일시정지 메뉴에서는 마우스 자리 (슬라임 커서와 같은 곳)
    /// - 대걸레(Broom)만 예외: 눈앞에 들면 머리가 바닥에 안 닿으므로, 머리가 조준점이 가리키는 곳(바닥 얼룩 · 도둑)으로 감
    /// </summary>
    public sealed class PcHand : MonoBehaviour
    {
        const float Reach = 3f;                 // 이 거리 안의 물건만 잡힘 (m) — 가게 안 한 걸음 정도
        const float HitRadius = 0.035f;         // 조준 판정 반지름 (m). 0이면 픽셀 단위로 맞춰야 함
        const float HoldDistance = 0.45f;       // 쥔 물건 거리 (팩을 눈앞에 들 때와 같게)
        const float MinHold = 0.25f, MaxHold = 0.8f;
        const float HoldDrop = 0.06f;           // 살펴볼 때(R): 가운데에서 조금 아래
        // 평소 쥔 자리: 화면 오른쪽 아래 (12-01, 슈퍼마켓 시뮬레이터 · FPS처럼). 예전엔 가운데 6cm 아래라 스캐너 · 쓰레기가 조준점과 앞을 가렸음
        static readonly Vector2 HoldSide = new Vector2(0.17f, -0.15f);
        static readonly Vector2 TrashSide = new Vector2(0.2f, -0.19f); // 쓰레기: 더 구석 (작게 줄여 들므로 보이기는 함)
        const float InspectBlendSpeed = 8f;     // 오른쪽 아래 ↔ 가운데 옮겨 가는 빠르기 (1/초)
        const float RotateDegPerPixel = 0.4f;
        const float WheelStep = 0.05f;          // 휠 한 칸 = 5cm

        XRRayInteractor ray;
        Transform holdPoint;
        readonly PcGrabButton grab = new PcGrabButton();
        float holdDistance = HoldDistance;
        bool pressingButton;                    // 쓰기 키로 누름 버튼을 누르는 중
        readonly PcMopSwing mopSwing = new PcMopSwing();
        readonly PcScannerHold scannerHold = new PcScannerHold();
        bool mopScrubbing;                      // 얼룩을 보며 왼쪽 클릭을 누르는 중 (BUG-037 문지르기)
        bool blocked;                           // 커서를 다시 잠근 클릭: 버튼을 뗄 때까지 입력 무시
        bool pickingTrash;                      // 왼쪽 클릭으로 쓰레기를 줍는 중 (뗄 때까지 "집기"로 넘김)
        float inspect;                          // 0 = 오른쪽 아래, 1 = 가운데 (R로 살펴보는 중)
        LayerMask physicsMask;                  // 원래 물건 레이 대상 (메뉴 동안은 비움)
        readonly RaycastHit[] hits = new RaycastHit[16];

        public XRRayInteractor Interactor => ray;
        /// <summary>모니터 · 바인더 화면 보기 (PcRig가 넣음). 클릭을 XRI보다 먼저 받음</summary>
        public PcFocusView Focus { get; set; }
        /// <summary>계산 작업 자리 (PcRig가 넣음). 계산대를 빈손으로 클릭하면 들어감</summary>
        public PcCheckoutInput Checkout { get; set; }
        /// <summary>팩 꽂이 작업 자리 (PcRig가 넣음). 꽂이를 클릭하면 들어감</summary>
        public PcRackInput Rack { get; set; }
        /// <summary>슬라임 커서 화면 자리 (px, PcRig가 매 프레임 넣음)</summary>
        public Vector2 PointerScreen { get; set; }
        /// <summary>R을 누른 채 쥔 물건을 돌리는 중 (이때는 마우스로 둘러보지 않음)</summary>
        public bool IsRotating { get; private set; }
        /// <summary>카드를 뜯고 넘기는 중 (PcRig가 매 프레임 넣음). 이때 왼쪽 클릭은 언제나 "넘기기" —
        /// 카드 뒤에 있는 누름 버튼을 조준해도 버튼 누르기로 빠지지 않게 (BUG-050)</summary>
        public bool Revealing { get; set; }
        /// <summary>물건을 쥐고 있음 (화면 아래 키 줄 PcKeyDock이 읽음)</summary>
        public bool Holding { get; private set; }

        /// <summary>카메라 밑에 손을 만듭니다.</summary>
        /// <param name="interactionLayers">VR 오른손과 같은 상호작용 레이어 (텔레포트 바닥 같은 것은 잡지 않게)</param>
        public static PcHand Create(Transform camera, InteractionLayerMask interactionLayers)
        {
            var go = new GameObject("PcHand");
            go.SetActive(false); // 설정을 마친 뒤 켜야 인터랙터가 기본값으로 먼저 등록되지 않음
            go.transform.SetParent(camera, false);

            var hand = go.AddComponent<PcHand>();
            hand.holdPoint = new GameObject("PcHoldPoint").transform;
            hand.holdPoint.SetParent(camera, false); // 메뉴에서 레이가 마우스를 따라 돌아도 쥔 물건은 눈앞 그대로
            hand.holdPoint.localPosition = new Vector3(0f, -HoldDrop, HoldDistance);

            XRRayInteractor r = hand.ray = go.AddComponent<XRRayInteractor>();
            r.handedness = InteractorHandedness.Right;
            r.interactionLayers = interactionLayers;
            r.lineType = XRRayInteractor.LineType.StraightLine;
            r.maxRaycastDistance = Reach;
            r.useForceGrab = true;                 // 집으면 손(holdPoint)으로 옴
            r.manipulateAttachTransform = false;   // 손 자리는 이 클래스가 정함
            r.attachTransform = hand.holdPoint;
            r.enableUIInteraction = true;          // 컴퓨터 화면 · 일시정지 메뉴
            r.selectActionTrigger = XRBaseInputInteractor.InputTriggerType.State;
            r.selectInput.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue;
            r.activateInput.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue;
            r.uiPressInput.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue;
            // 12-02 널널한 클릭: 가는 선 대신 반지름 HitRadius 구로 쏨 → 조준점이 물건 가장자리에서 조금 벗어나도 잡힘
            r.hitDetectionType = XRRayInteractor.HitDetectionType.SphereCast;
            r.sphereCastRadius = HitRadius;
            // Ignore Raycast 층(쓰레기통 "올라타기 막기" 투명 상자 등)은 레이가 지나감 — 그 상자가 통 옆 쓰레기를 가려 계산대 쪽 쓰레기가 안 잡혔음
            r.raycastMask &= ~(1 << 2);
            hand.physicsMask = r.raycastMask;
            go.SetActive(true);
            PcInputLog.Attach(hand); // 클릭 진단 로그 (F8, 출시 빌드에서는 빠짐)
            return hand;
        }

        /// <summary>레이 방향(카메라 기준)과 메뉴 여부. 메뉴 동안은 물건을 가리키지 않고 화면(UI)만 가리킴</summary>
        public void SetPointer(Quaternion localAim, bool menu)
        {
            transform.localRotation = localAim;
            if (ray != null) ray.raycastMask = menu ? (LayerMask)0 : physicsMask;
        }

        /// <summary>쥔 물건을 게임이 놓게 함 (Esc로 작업 자리를 나올 때). 집기 기억을 지우고 선택 값을 바로 꺼서 곧바로 다시 집지 않게</summary>
        public void DropGrab()
        {
            grab.Drop();
            ray.selectInput.QueueManualState(false, 0f);
        }

        /// <summary>지금 누르고 있는 버튼 · 키를 뗄 때까지 입력을 무시 (커서를 다시 잠근 클릭)</summary>
        public void BlockUntilRelease() => blocked = true;

        void Update()
        {
            Mouse mouse = Mouse.current;
            Keyboard keys = Keyboard.current;
            if (mouse == null) return;

            bool k = keys != null;
            bool grabDown = mouse.rightButton.wasPressedThisFrame || (k && keys.eKey.wasPressedThisFrame);
            bool useDown = mouse.leftButton.wasPressedThisFrame || (k && (keys.fKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame));
            // 한 프레임 안에 눌렀다 뗀 짧은 클릭도 한 프레임은 누른 것으로 (XRI는 넘긴 값을 다음 프레임에 읽음)
            bool grabHeld = grabDown || mouse.rightButton.isPressed || (k && keys.eKey.isPressed);
            bool useHeld = useDown || mouse.leftButton.isPressed || (k && (keys.fKey.isPressed || keys.spaceKey.isPressed));
            // 계산 작업 자리(12-03): E = 스캐너 들기(집기 아님), Space = 결제(쓰기 아님). 우클릭 · 좌클릭 · F는 그대로
            PcStation station = Focus != null ? Focus.Station : null;
            bool eTool = k && station != null && station.EHoldsScanner;
            if (eTool)
            {
                grabDown = mouse.rightButton.wasPressedThisFrame;
                grabHeld = grabDown || mouse.rightButton.isPressed;
            }
            if (k && station != null && station.SpaceIsPay)
            {
                useDown = mouse.leftButton.wasPressedThisFrame || keys.fKey.wasPressedThisFrame;
                useHeld = useDown || mouse.leftButton.isPressed || keys.fKey.isPressed;
            }
            bool rawGrabDown = grabDown, rawUseDown = useDown, wasBlocked = blocked; // 진단 로그용 (막히기 전 값)
            if (blocked)
            {
                if (!grabHeld && !useHeld) blocked = false;
                grabDown = grabHeld = useDown = useHeld = false;
            }
            // 화면 가운데 판(개봉 결과판)이 떠 있으면 좌클릭은 판이 씀 (닫기 · 튕김 방지). 다른 키는 판과 상관없이 그대로 (12-03 ①, DEC-049)
            if (useDown && mouse.leftButton.wasPressedThisFrame && CardShop.UI.Hud.PcCenterSlot.Press(PointerScreen))
            {
                blocked = true;
                grabDown = grabHeld = useDown = useHeld = false;
            }

            bool toolHeld = eTool && scannerHold.Update(ray, keys.eKey.isPressed && !blocked); // E 누르는 동안 스캐너 들기
            if (station != null && station.RightClickTakesBack && mouse.rightButton.wasPressedThisFrame && !blocked) PcRackDrop.TakeBack(ray); // 꽂이: 우클릭 = 꺼내기
            bool holding = HoldingGrab();
            // 조준점이 지금 할 수 있는 일 — 왼쪽 클릭 처리와 조준점 안내가 같은 값을 씀 (PcAim, 12-01 키 통합)
            PcAimKind aim = (Focus != null && Focus.Active && !Focus.PhysicsRay) || Revealing ? PcAimKind.None : PcAim.Resolve(ray, holding);
            // 자르는 중인 팩은 오른쪽 클릭으로 놓지 않음 (Space를 누른 채 실수로 놓침 방지)
            if (aim == PcAimKind.PackCutting) grabDown = false;
            // 쥔 물건을 조준점이 가리키는 봉투 · 쓰레기통 · 꽂이 빈 칸에 왼쪽 클릭으로 바로 넣음 (PcBagDrop · PcTrashDrop · PcRackDrop)
            bool clickDown = mouse.leftButton.wasPressedThisFrame || (k && keys.fKey.wasPressedThisFrame);
            if (clickDown && !blocked
                && ((aim == PcAimKind.BagTarget && PcBagDrop.TryDrop(ray)) || (aim == PcAimKind.BinTarget && PcTrashDrop.TryDrop(ray))
                    || (aim == PcAimKind.RackTarget && PcRackDrop.TryDrop(ray))))
            {
                holding = false;
                aim = PcAimKind.None;
                blocked = true; // 이 클릭은 여기서 끝 (스캔 · 다시 집기로 이어지지 않게)
                grabDown = grabHeld = useDown = useHeld = false;
            }
            // 빈손으로 쓰레기에 왼쪽 클릭 = 줍기: 누르는 동안 "집기"로 바꿔 넘김 (XRI가 한두 프레임 늦게 집어도 놓치지 않게)
            if (aim == PcAimKind.Trash && clickDown && !blocked) pickingTrash = true;
            if (!useHeld) pickingTrash = false;
            if (pickingTrash)
            {
                grabDown = grabDown || clickDown;
                grabHeld = true;
                useDown = useHeld = false;
            }
            if (!holding && PcTrashDrop.HoveringFarTrash(ray)) grabDown = grabHeld = false; // 먼 쓰레기는 우클릭으로도 안 잡힘 (PcAim과 같은 기준)
            PcTrashDrop.UpdateCarry(ray); // 주운 쓰레기는 오른쪽 아래 구석에 작게 (가운데를 가리지 않게)
            // 대걸레를 쥔 채 왼쪽 클릭 = 휘두르기 (BUG-034: 도둑은 휘두르는 동안만 맞음)
            if (holding && clickDown && !blocked && aim == PcAimKind.MopSwing) mopSwing.Begin();
            // 얼룩을 보며 왼쪽 클릭을 누르는 동안 = 문지르기 (BUG-037, 휘두르기가 아니라 도둑은 안 맞음)
            mopScrubbing = holding && useHeld && !blocked && aim == PcAimKind.MopScrub;
            // 화면 보기 중에는 화면 UI를 마우스(GraphicRaycaster)로 누름 → 손 레이의 UI 누르기는 끔 (한 번 클릭이 두 번 눌리지 않게)
            bool mouseUi = (Focus != null && Focus.UsesMouse) || CardShop.UI.Hud.PcPauseScreen.Active; // 화면 고정 일시정지 메뉴도 마우스로
            if (ray.enableUIInteraction == mouseUi) ray.enableUIInteraction = !mouseUi;
            // 계산대 작업 자리 들어가기(빈손 왼쪽 클릭)에 쓴 클릭도 XRI에 넘기지 않음 (12-03)
            // 들어가기는 왼쪽 클릭만 (Space · F는 계산 결제 · 쓰기 키라 진입으로 쓰지 않음)
            bool leftDown = useDown && mouse.leftButton.wasPressedThisFrame;
            if (Checkout != null && Checkout.ConsumeClick(leftDown, holding))
            {
                blocked = true;
                grabDown = grabHeld = useDown = useHeld = false;
            }
            // 팩 꽂이 작업 자리 들어가기 (꽂이 왼쪽 클릭, 12-03). 쥔 팩을 빈 칸에 꽂는 클릭은 위에서 이미 처리됨
            if (Rack != null && Rack.ConsumeClick(leftDown, holding))
            {
                blocked = true;
                grabDown = grabHeld = useDown = useHeld = false;
            }
            // 화면 보기 들어가기 · 나가기에 쓴 클릭은 XRI에 넘기지 않음 (들어간 클릭이 화면 버튼까지 누르지 않게)
            if (Focus != null && Focus.ConsumeClick(useDown, grabDown, holding, PointerScreen))
            {
                blocked = true;
                grabDown = grabHeld = useDown = useHeld = false;
            }
            if (Focus != null && Focus.Active && !Focus.InStation) grabDown = grabHeld = false; // 보는 중 오른쪽 클릭 = 돌아가기 (작업 자리는 E · 우클릭을 각 자리가 씀)
            // 누름 버튼은 "쓰기"로 누름: 버튼을 가리키고 누르기 시작해야 함 (누른 채 쓸고 지나가며 눌리지 않게)
            if (!useHeld || holding || Revealing) pressingButton = false;
            else if (useDown && PointingAtButton()) pressingButton = true;

            bool select = grab.Update(grabDown, grabHeld, holding && !toolHeld) || pressingButton || toolHeld;
            ray.selectInput.QueueManualState(select, select ? 1f : 0f);

            bool use = useHeld && !pressingButton;
            ray.activateInput.QueueManualState(use, use ? 1f : 0f);
            ray.uiPressInput.QueueManualState(useHeld, useHeld ? 1f : 0f);
            PcInputLog.Pressed(rawGrabDown, rawUseDown,
                mouse.rightButton.wasReleasedThisFrame || (k && keys.eKey.wasReleasedThisFrame),
                mouse.leftButton.wasReleasedThisFrame || (k && (keys.fKey.wasReleasedThisFrame || keys.spaceKey.wasReleasedThisFrame)),
                wasBlocked, select, use);

            Holding = holding;
            HoldControls(mouse, keys, holding);
            Prompt = PcAim.Prompt(aim);
        }

        /// <summary>조준점 아래 키 안내 (PcCrosshair가 보여 줌, 문구는 PcAim 한 곳에서). 없으면 null</summary>
        public string Prompt { get; private set; }

        bool HoldingGrab() => ray.hasSelection && ray.interactablesSelected[0] is XRGrabInteractable;

        bool PointingAtButton() => ray.interactablesHovered.Count > 0 && !(ray.interactablesHovered[0] is XRGrabInteractable);

        // R + 마우스 = 쥔 물건 돌려 보기 (팩 단서 · 카드 뒷면), 휠 = 가까이 · 멀리
        void HoldControls(Mouse mouse, Keyboard keys, bool holding)
        {
            IsRotating = holding && keys != null && keys.rKey.isPressed;
            if (!holding)
            {
                holdPoint.localRotation = Quaternion.identity;
                holdDistance = HoldDistance;
            }
            else
            {
                if (IsRotating)
                {
                    Vector2 d = mouse.delta.ReadValue() * RotateDegPerPixel;
                    // 화면 기준으로 돌림: 좌우로 끌면 세로축, 위아래로 끌면 가로축
                    holdPoint.rotation = Quaternion.AngleAxis(-d.x, transform.up) * Quaternion.AngleAxis(d.y, transform.right) * holdPoint.rotation;
                }
                float wheel = mouse.scroll.ReadValue().y;
                // 휠 한 칸 값은 Input System 설정마다 다름(±1 또는 ±120)이라 방향만 씀
                if (Mathf.Abs(wheel) > 0.01f) holdDistance = Mathf.Clamp(holdDistance + Mathf.Sign(wheel) * WheelStep, MinHold, MaxHold);
            }
            inspect = Mathf.MoveTowards(inspect, IsRotating ? 1f : 0f, Time.unscaledDeltaTime * InspectBlendSpeed);
            bool corner = holding && (PcTrashDrop.Carrying || HoldingScanner()); // 스캐너도 구석에 (12-02 피드백 B: 화면을 가림)
            Vector2 side = Vector2.Lerp(corner ? TrashSide : HoldSide, new Vector2(0f, -HoldDrop), inspect);
            holdPoint.localPosition = new Vector3(side.x, side.y, holdDistance);
            AimMop(holding);
            AimScanner(holding);
        }

        bool HoldingScanner() =>
            ray.interactablesSelected.Count > 0 && ray.interactablesSelected[0].transform.GetComponent<BarcodeScanner>() != null;

        // 오른쪽 아래에 든 스캐너의 레이저가 조준점이 닿은 곳으로 가게 손 방향을 그 프레임에 바로 계산 (BUG-040, PcScannerAim).
        // 카메라 방향에서 새로 시작하므로 지난 프레임 값에 쌓이거나 출렁이지 않음
        void AimScanner(bool holding)
        {
            if (!holding || IsRotating) return;
            var grabbed = (XRGrabInteractable)ray.interactablesSelected[0];
            BarcodeScanner scanner = grabbed.GetComponent<BarcodeScanner>();
            if (scanner == null || scanner.Tip == null) return;
            Vector3 target = PcScannerAim.AimTarget(transform, scanner.transform, Reach, hits);
            PcScannerAim.TipInAttach(grabbed.GetAttachTransform(ray), scanner.Tip, out Vector3 tipPos, out Vector3 tipForward);
            holdPoint.rotation = PcScannerAim.Solve(holdPoint.position, holdPoint.parent.rotation, tipPos, tipForward, target);
        }

        // 쥔 대걸레: 머리가 조준점이 닿은 곳(+ 휘두르기 · 문지르기 몫)에 오는 자세를 PcMopPose가 바로 계산하고, 손은 그 자리에 둠 (BUG-037).
        // 되먹임 보정 · 회전 누적이 없음. 머리가 움직인 속도는 그대로 Broom.HeadSpeed(도둑 맞히기)와 얼룩 문지르기에 쓰임
        void AimMop(bool holding)
        {
            var grabbed = holding ? ray.interactablesSelected[0] as XRGrabInteractable : null;
            Broom mop = grabbed != null ? grabbed.GetComponent<Broom>() : null;
            if (mop == null) { mopSwing.Stop(); return; }

            Vector3 target = PcMopPose.AimTarget(transform, mop.transform, hits);
            target += mopSwing.Tick(transform, Time.deltaTime, out Quaternion tilt);
            target += mopSwing.Scrub(transform, mopScrubbing, Time.deltaTime);
            mop.Swinging = mopSwing.Active; // 문지르기는 휘두르기가 아님 → 도둑 판정 안 켬
            Pose hold = PcMopPose.HoldPose(mop.transform, grabbed.GetAttachTransform(ray), mop.HeadPosition, target,
                PcMopPose.Shoulder(transform), transform.forward, tilt);
            holdPoint.SetPositionAndRotation(hold.position, hold.rotation);
        }
    }
}
