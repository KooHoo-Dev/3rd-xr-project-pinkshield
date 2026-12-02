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
        const float ScannerAimFallback = 1f;    // 조준점에 닿는 것이 없을 때 스캐너가 겨눌 거리 (m)
        const float RotateDegPerPixel = 0.4f;
        const float WheelStep = 0.05f;          // 휠 한 칸 = 5cm
        const float MopReach = 2.2f;            // 대걸레 머리가 갈 수 있는 거리 (m)
        const float MopAbove = 0.02f;           // 바닥에서 머리를 이만큼 띄움

        XRRayInteractor ray;
        Transform holdPoint;
        readonly PcGrabButton grab = new PcGrabButton();
        float holdDistance = HoldDistance;
        bool pressingButton;                    // 쓰기 키로 누름 버튼을 누르는 중
        Vector3 mopCorrection;                  // 대걸레 머리를 조준점으로 옮기려고 손 자리에 더하는 값 (월드)
        readonly PcMopSwing mopSwing = new PcMopSwing();
        Vector3 lastSwing;                      // 지난 프레임 휘두르기 몫 (조준 보정이 휘두르기를 되돌리지 않게 뺌)
        bool blocked;                           // 커서를 다시 잠근 클릭: 버튼을 뗄 때까지 입력 무시
        bool pickingTrash;                      // 왼쪽 클릭으로 쓰레기를 줍는 중 (뗄 때까지 "집기"로 넘김)
        float inspect;                          // 0 = 오른쪽 아래, 1 = 가운데 (R로 살펴보는 중)
        LayerMask physicsMask;                  // 원래 물건 레이 대상 (메뉴 동안은 비움)
        readonly RaycastHit[] hits = new RaycastHit[16];

        public XRRayInteractor Interactor => ray;
        /// <summary>모니터 · 바인더 화면 보기 (PcRig가 넣음). 클릭을 XRI보다 먼저 받음</summary>
        public PcFocusView Focus { get; set; }
        /// <summary>슬라임 커서 화면 자리 (px, PcRig가 매 프레임 넣음)</summary>
        public Vector2 PointerScreen { get; set; }
        /// <summary>R을 누른 채 쥔 물건을 돌리는 중 (이때는 마우스로 둘러보지 않음)</summary>
        public bool IsRotating { get; private set; }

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
            bool rawGrabDown = grabDown, rawUseDown = useDown, wasBlocked = blocked; // 진단 로그용 (막히기 전 값)
            if (blocked)
            {
                if (!grabHeld && !useHeld) blocked = false;
                grabDown = grabHeld = useDown = useHeld = false;
            }

            bool holding = HoldingGrab();
            // 조준점이 지금 할 수 있는 일 — 왼쪽 클릭 처리와 조준점 안내가 같은 값을 씀 (PcAim, 12-01 키 통합)
            PcAimKind aim = Focus != null && Focus.Active ? PcAimKind.None : PcAim.Resolve(ray, holding);
            // 자르는 중인 팩은 오른쪽 클릭으로 놓지 않음 (Space를 누른 채 실수로 놓침 방지)
            if (aim == PcAimKind.PackCutting) grabDown = false;
            // 쥔 물건을 조준점이 가리키는 봉투 · 쓰레기통에 왼쪽 클릭으로 바로 넣음 (PcBagDrop · PcTrashDrop)
            bool clickDown = mouse.leftButton.wasPressedThisFrame || (k && keys.fKey.wasPressedThisFrame);
            if (clickDown && !blocked
                && ((aim == PcAimKind.BagTarget && PcBagDrop.TryDrop(ray)) || (aim == PcAimKind.BinTarget && PcTrashDrop.TryDrop(ray))))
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
            // 화면 보기 중에는 화면 UI를 마우스(GraphicRaycaster)로 누름 → 손 레이의 UI 누르기는 끔 (한 번 클릭이 두 번 눌리지 않게)
            bool mouseUi = (Focus != null && Focus.UsesMouse) || CardShop.UI.Hud.PcPauseScreen.Active; // 화면 고정 일시정지 메뉴도 마우스로
            if (ray.enableUIInteraction == mouseUi) ray.enableUIInteraction = !mouseUi;
            // 화면 보기 들어가기 · 나가기에 쓴 클릭은 XRI에 넘기지 않음 (들어간 클릭이 화면 버튼까지 누르지 않게)
            if (Focus != null && Focus.ConsumeClick(useDown, grabDown, holding, PointerScreen))
            {
                blocked = true;
                grabDown = grabHeld = useDown = useHeld = false;
            }
            if (Focus != null && Focus.Active) grabDown = grabHeld = false; // 보는 중 오른쪽 클릭 = 돌아가기
            // 누름 버튼은 "쓰기"로 누름: 버튼을 가리키고 누르기 시작해야 함 (누른 채 쓸고 지나가며 눌리지 않게)
            if (!useHeld || holding) pressingButton = false;
            else if (useDown && PointingAtButton()) pressingButton = true;

            bool select = grab.Update(grabDown, grabHeld, holding) || pressingButton;
            ray.selectInput.QueueManualState(select, select ? 1f : 0f);

            bool use = useHeld && !pressingButton;
            ray.activateInput.QueueManualState(use, use ? 1f : 0f);
            ray.uiPressInput.QueueManualState(useHeld, useHeld ? 1f : 0f);
            PcInputLog.Pressed(rawGrabDown, rawUseDown,
                mouse.rightButton.wasReleasedThisFrame || (k && keys.eKey.wasReleasedThisFrame),
                mouse.leftButton.wasReleasedThisFrame || (k && (keys.fKey.wasReleasedThisFrame || keys.spaceKey.wasReleasedThisFrame)),
                wasBlocked, select, use);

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
            Vector2 side = Vector2.Lerp(holding && PcTrashDrop.Carrying ? TrashSide : HoldSide, new Vector2(0f, -HoldDrop), inspect);
            holdPoint.localPosition = new Vector3(side.x, side.y, holdDistance);
            AimMop(holding);
            AimScanner(holding);
        }

        // 오른쪽 아래에 든 스캐너의 레이저가 조준점이 닿은 곳으로 가게 손 방향을 조금씩 돌림 (총구를 조준점에 맞추는 FPS 방식).
        // 레이저는 스캐너 끝(tip)의 정면으로 나가므로, 옆에 들면 그대로는 조준점 오른쪽 아래를 찍음
        void AimScanner(bool holding)
        {
            if (!holding || IsRotating) return;
            BarcodeScanner scanner = ((Component)ray.interactablesSelected[0]).GetComponent<BarcodeScanner>();
            if (scanner == null || scanner.Tip == null) return;

            Vector3 target = transform.position + transform.forward * ScannerAimFallback;
            int n = Physics.RaycastNonAlloc(transform.position, transform.forward, hits, Reach, ~0, QueryTriggerInteraction.Ignore); // 구역 트리거 상자에 겨누지 않게
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                Transform t = hits[i].collider.transform;
                if (t.IsChildOf(scanner.transform) || hits[i].distance >= best) continue;
                if (hits[i].collider.GetComponentInParent<CharacterController>() != null) continue; // 내 몸
                best = hits[i].distance;
                target = hits[i].point;
            }
            Transform tip = scanner.Tip;
            Vector3 want = target - tip.position;
            if (want.sqrMagnitude < 0.0001f) return;
            Quaternion fix = Quaternion.FromToRotation(tip.forward, want.normalized);
            holdPoint.rotation = Quaternion.Slerp(Quaternion.identity, fix, 0.5f) * holdPoint.rotation; // 반씩 (물건이 한 프레임 늦게 따라옴)
        }

        // 쥔 대걸레의 머리가 조준점이 닿은 곳에 오도록 손 자리를 옮김. 물건은 손 자리를 그대로 따라오므로
        // "목표 - 지금 머리"를 조금씩 더해 가면 몇 프레임 안에 맞춰짐 (머리가 움직인 속도 = 휘두르기, 도둑 맞히기에도 쓰임)
        void AimMop(bool holding)
        {
            Broom mop = holding ? ((Component)ray.interactablesSelected[0]).GetComponent<Broom>() : null;
            if (mop == null) { mopCorrection = lastSwing = Vector3.zero; mopSwing.Stop(); return; }

            Vector3 target = transform.position + transform.forward * MopReach;
            int n = Physics.RaycastNonAlloc(transform.position, transform.forward, hits, MopReach, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].collider.transform.IsChildOf(mop.transform) || hits[i].distance >= best) continue;
                if (hits[i].collider.GetComponentInParent<CharacterController>() != null) continue; // 내 몸
                best = hits[i].distance;
                target = hits[i].point + hits[i].normal * MopAbove;
            }
            mopCorrection += (target - (mop.HeadPosition - lastSwing)) * 0.5f; // 반씩: 물건이 한 프레임 늦게 따라와도 넘치지 않게
            mopCorrection = Vector3.ClampMagnitude(mopCorrection, 3f);
            lastSwing = mopSwing.Tick(transform, Time.deltaTime, out Quaternion tilt);
            mop.Swinging = mopSwing.Active;
            holdPoint.position += mopCorrection + lastSwing;
            holdPoint.rotation = tilt * holdPoint.rotation;
        }
    }
}
