using CardShop.Core;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC 모드의 몸 (PC_포팅_설계 3-2 · 3-4). 씬을 고치지 않고, PC일 때만 시작하면서 XR Origin을 마우스 · 키보드 몸으로 바꿉니다.
    /// - 양손 컨트롤러를 끄고 카메라 가운데에 손 하나(<see cref="PcHand"/>)를 붙임
    /// - 머리 추적을 끄고 눈높이를 매장 기준(1.6m)에 고정, 마우스로 둘러보기
    /// - WASD 걷기는 XRI 이동 제공자(ContinuousMoveProvider)에 값만 넣음 → 놀이 영역 · 일시정지 잠금(PlayAreaGuard · PlayerMoveRules)이 그대로 걸림
    /// - 화면 가운데 조준점(<see cref="PcCrosshair"/>)
    /// XR Origin · 카메라는 그대로라, XR Origin · Camera.main을 찾는 기존 코드는 손대지 않아도 됩니다.
    /// 포인터 (12-01 슬라임 커서 통합, <see cref="PcPointer"/>): 둘러볼 때는 커서를 잠가 화면 가운데,
    /// 일시정지 메뉴에서는 커서를 풀어 마우스로 버튼을 가리킴. 어느 쪽이든 슬라임 커서 · 손 레이 · 클릭이 같은 자리.
    /// XRI(UI -200 · 상호작용 -105)보다 먼저 돌아(-300) 이번 프레임의 시선 · 포인터로 레이를 쏘게 합니다
    /// (늦게 돌면 마우스를 빨리 돌릴 때 레이가 한 프레임 전 자리를 가리켜 클릭이 빗나감).
    /// </summary>
    [DefaultExecutionOrder(-300)]
    public sealed class PcRig : MonoBehaviour
    {
        const float EyeHeight = 1.6f;          // PlayerHeightCalibrator 기본값과 같게
        const float RunMultiplier = 1.6f;      // Shift를 누르는 동안 걷기 속도 배수

        XROrigin origin;
        Transform cam;
        Transform floorOffset;
        ContinuousMoveProvider move;
        PcHand hand;
        PcCrosshair crosshair;
        PcFocusView focus;                      // 모니터 · 바인더 화면 보기 (12-01)
        CardShop.Presentation.CardRevealer revealer; // 카드 넘기는 동안 시점 고정 (12-01 키 통합)
        readonly PcLook look = new PcLook();    // 둘러보기 계산 (BUG-040: 감도 · 위아래 제한 · 다시 잠근 뒤 튐 막기)
        bool wasLocked;
        float walkSpeed;
        GameContext paused;
        bool menu;                              // 일시정지 메뉴: 커서를 풀고 마우스로 가리킴
        bool lastWant = true;                   // 지난 프레임의 "커서 잠금" (바뀔 때만 잠그거나 풂)
        static PcRig instance;

        /// <summary>
        /// 구역을 옮긴 뒤(DayTransition: 타이틀 · 가게 · 집) 시점을 스폰 방향 수평 정면으로 (12-02 시작 위치 정리).
        /// 방향(yaw)은 리그 회전 = 스폰 방향이고, PC는 카메라가 리그 정면만 보므로 위아래 각도(pitch)만 0으로 돌리면 됨.
        /// 예전에는 타이틀 버튼을 내려다보던 각도가 가게까지 이어져 바닥을 보며 시작했음.
        /// </summary>
        public static void ResetLook()
        {
            if (instance == null) return;
            instance.look.ResetPitch();
            instance.ApplyHead();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (!PlayerPlatform.IsPc) return;
            XROrigin rig = FindAnyObjectByType<XROrigin>();
            if (rig == null) { Debug.LogWarning("[PcRig] XR Origin이 없어 PC 모드를 켜지 못했습니다."); return; }
            if (rig.GetComponent<PcRig>() == null) rig.gameObject.AddComponent<PcRig>();
            Debug.Log("[PcRig] PC 모드 (마우스 · 키보드). VR로 하려면 Tools/CardShop/플레이 방식 또는 실행 인자 -vr");
        }

        void Awake()
        {
            origin = GetComponent<XROrigin>();
            cam = origin.Camera != null ? origin.Camera.transform : Camera.main.transform;
            floorOffset = origin.CameraFloorOffsetObject != null ? origin.CameraFloorOffsetObject.transform : transform;

            InteractionLayerMask layers = RightHandLayers();
            TurnOffVrOnlyParts();
            hand = PcHand.Create(cam, layers);
            crosshair = PcCrosshair.Create(transform, hand);
            focus = PcFocusView.Create(transform, origin.Camera != null ? origin.Camera : Camera.main, hand);
            hand.Focus = focus;
            Camera eye = origin.Camera != null ? origin.Camera : Camera.main;
            hand.Checkout = PcCheckoutInput.Create(transform, hand, focus, eye);
            hand.Rack = new PcRackInput(hand, focus, eye);

            move = GetComponentInChildren<ContinuousMoveProvider>(true);
            if (move != null)
            {
                move.leftHandMoveInput.inputSourceMode = XRInputValueReader.InputSourceMode.ManualValue;
                move.rightHandMoveInput.inputSourceMode = XRInputValueReader.InputSourceMode.Unused;
                move.forwardSource = cam;
                walkSpeed = move.moveSpeed;
            }
            else Debug.LogWarning("[PcRig] ContinuousMoveProvider가 없어 걸을 수 없습니다.", this);

            cam.localRotation = Quaternion.identity;
            instance = this;
            LockCursor(true);
        }

        void Start()
        {
            paused = GameContext.Instance;
            if (paused != null) paused.Events.PausedChanged += OnPausedChanged;
            revealer = FindAnyObjectByType<CardShop.Presentation.CardRevealer>(); // 처음부터 찾아 둠: 첫 개봉에서 넘기기 판정이 늦지 않게 (BUG-071 보탬)
        }

        void OnPausedChanged(bool on)
        {
            menu = on;
            if (!on) hand.BlockUntilRelease(); // 메뉴를 Space · 클릭으로 닫았으면 그 키가 게임 쪽(스캔 · 카드 넘기기)으로 새지 않게
            LockCursor(WantLock);
        }

        // VR 오른손 인터랙터의 상호작용 레이어 (끄기 전에 읽음)
        InteractionLayerMask RightHandLayers()
        {
            foreach (NearFarInteractor i in GetComponentsInChildren<NearFarInteractor>(true))
                if (i.handedness == InteractorHandedness.Right) return i.interactionLayers;
            return CardInteractionLayers.DefaultAndCard; // 못 찾으면 기본 + 카드
        }

        void TurnOffVrOnlyParts()
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                if (t.name == "Left Controller" || t.name == "Right Controller") t.gameObject.SetActive(false);

            // 머리 추적 (헤드셋이 없으면 카메라가 바닥에 붙음)
            foreach (Behaviour b in cam.GetComponents<Behaviour>())
                if (b.GetType().Name == "TrackedPoseDriver") b.enabled = false;

            var calibrator = GetComponent<PlayerHeightCalibrator>();
            if (calibrator != null) calibrator.enabled = false;

            // 돌기는 마우스, 순간이동은 없음
            foreach (SnapTurnProvider p in GetComponentsInChildren<SnapTurnProvider>(true)) p.enabled = false;
            foreach (ContinuousTurnProvider p in GetComponentsInChildren<ContinuousTurnProvider>(true)) p.enabled = false;
            foreach (TeleportationProvider p in GetComponentsInChildren<TeleportationProvider>(true)) p.enabled = false;
        }

        void Update()
        {
            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;

            // 메뉴 밖에서 커서가 풀렸으면(다른 창 · 에디터 Esc) 창을 다시 누를 때 잠금.
            // 그 클릭은 버림: 잠그는 순간 포인터가 화면 가운데로 옮겨 가므로, 쓰면 보던 자리와 다른 곳이 눌림
            // 화면 보기에 들어가고 나올 때 커서를 풀고 잠금
            bool want = WantLock;
            if (want != lastWant) { lastWant = want; LockCursor(want); }

            if (want && mouse != null && Cursor.lockState != CursorLockMode.Locked
                && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
            {
                LockCursor(true);
                hand.BlockUntilRelease();
            }

            if (move != null)
            {
                move.leftHandMoveInput.manualValue = keys != null && !Focusing && !Revealing ? Wasd(keys) : Vector2.zero;
                bool run = keys != null && keys.shiftKey.isPressed;
                move.moveSpeed = run ? walkSpeed * RunMultiplier : walkSpeed;
            }

            // 쥔 물건 돌리기(R) 중에는 마우스가 그쪽에 쓰이므로 둘러보지 않음
            // 카드를 뜯고 넘기는 동안도 둘러보지 않음 → 카드 묶음이 화면 같은 자리에 고정 (월드에 두고 고개를 돌려 놓치는 일 없게)
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            if (locked && !wasLocked) look.Relocked(); // 잠그며 포인터가 가운데로 옮겨 간 몫은 버림
            wasLocked = locked;
            if (mouse != null && locked && !hand.IsRotating && !Revealing)
            {
                float yaw = look.Tick(mouse.delta.ReadValue(), PcLookSettings.Sensitivity);
                if (Mathf.Abs(yaw) > 0f) origin.RotateAroundCameraUsingOriginUp(yaw);
            }
            ApplyHead();
            Aim(mouse);
            hand.Revealing = Revealing; // 넘기는 중 왼쪽 클릭 = 넘기기 (BUG-050)
        }

        // 슬라임 커서 · 손 레이를 같은 화면 자리로
        void Aim(Mouse mouse)
        {
            bool free = Cursor.lockState != CursorLockMode.Locked;
            Vector2 screen = new Vector2(Screen.width, Screen.height);
            Vector2 at = PcPointer.ScreenPosition(free, mouse != null ? mouse.position.ReadValue() : screen * 0.5f, screen);
            // 화면 UI만 가리키는 때: 메뉴 · 모니터 · 바인더 · 카드 뜯기 · 넘기기(뒤쪽 팩이 잡히지 않게, 12-04 최종). 작업 자리(계산 · 개봉 · 꽂이)는 3D 물건도 가리킴
            hand.SetPointer(free ? PcPointer.LocalAim(origin.Camera, at) : Quaternion.identity,
                PcModalRule.UiOnlyRay(menu, focus != null && focus.UiOnlyRay, Revealing));
            hand.PointerScreen = at;
            if (crosshair != null) crosshair.SetPointer(at);
            PcInputLog.SetPointer(at, free, menu || Focusing);
        }

        // 머리 추적 대신 눈높이 · 고개 각도를 매 프레임 직접 (XR Origin이 Camera Offset 높이를 바꿔도 눈은 1.6m)
        void LateUpdate() => ApplyHead();

        void ApplyHead()
        {
            cam.localPosition = new Vector3(0f, EyeHeight - floorOffset.localPosition.y, 0f);
            cam.localRotation = Quaternion.Euler(look.Pitch, 0f, 0f);
            if (focus != null) focus.ApplyCamera(cam); // 화면 보기: 카메라를 화면 정면으로
        }

        // 보는 중 + 돌아오는 중(카메라가 아직 화면 쪽)에는 걷기 · 둘러보기 · 잠금을 멈춤
        bool Focusing => focus != null && (focus.Active || focus.Blend > 0f);
        bool WantLock => !menu && !Focusing;

        bool Revealing
        {
            get
            {
                if (revealer == null && Time.frameCount % 30 == 0) revealer = FindAnyObjectByType<CardShop.Presentation.CardRevealer>();
                // 상자 결과판이 채워지는 동안(IsBusy)도 고정: 결과판은 그 순간 보던 화면에 놓이므로,
                // 채우는 사이 고개를 돌리면 엉뚱한 곳에 비스듬히 남았음 (BUG-052)
                // 팩 결과판은 고정하지 않음 (12-03 UI 개편: 화면 가운데 결과판이라 떠 있어도 시점 · 걷기 자유, 마지막 카드 직후 바로)
                return revealer != null && revealer.IsBusy;
            }
        }

        static Vector2 Wasd(Keyboard k)
        {
            var v = new Vector2(
                (k.dKey.isPressed ? 1f : 0f) - (k.aKey.isPressed ? 1f : 0f),
                (k.wKey.isPressed ? 1f : 0f) - (k.sKey.isPressed ? 1f : 0f));
            return v.sqrMagnitude > 1f ? v.normalized : v;
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus) LockCursor(WantLock);
        }

        void OnDestroy()
        {
            if (paused != null) paused.Events.PausedChanged -= OnPausedChanged;
            Cursor.lockState = CursorLockMode.None; // 게임을 떠나면 운영체제 커서를 돌려줌
            Cursor.visible = true;
            if (crosshair != null) Destroy(crosshair.gameObject);
        }

        // 풀어도 운영체제 화살표는 숨김: 보이는 커서는 슬라임 하나 (창 밖으로 못 나가게 Confined)
        static void LockCursor(bool on)
        {
            Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.Confined;
            Cursor.visible = false;
        }
    }
}
