using System;
using CardShop.Core;
using CardShop.Interaction.Pc;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace CardShop.Interaction
{
    /// <summary>
    /// 자르기 개봉 (설계서 7-2 TearGestureOpen, 개봉연출 설계 2장 ②).
    /// 1) 왼손 그립으로 팩을 잡으면 팩이 머리 정면에 떠서 고정됩니다(월드 고정, 잡은 순간의 시선 기준).
    /// 2) 오른손 트리거를 누른 채 팩 윗부분의 가이드 선을 따라 가로로 그으면 자른 만큼 선이 채워집니다.
    ///    자르는 지점 = 오른손 끝이 팩 가까이 있으면 그 위치, 아니면 오른손 레이저가 팩 면에 닿는 점 (BUG-002).
    ///    끊어 그어도 이어지며, 팩 너비의 cutThreshold 이상 자르면 개봉 요청.
    /// 3) 왼손 그립을 놓으면 고정이 풀리고 자르던 진행도도 초기화됩니다.
    /// 오른손으로 잡은 팩은 일반 물건처럼 들기만 합니다.
    /// PC (PC_UI_전면개편_설계 3-4b, 12-01 긴급 수정): 열 수 있을 때(퇴근 후 · 1일차 선물 팩) 오른쪽 클릭으로 집으면
    /// 화면 가운데보다 세로 pcScreenRaise(6%, BUG-026에서 20% → 6%) 위에 카메라를 따라 고정 → **Space를 꾹 누르는 동안** 윗부분이 스르륵 잘리고
    /// (pcCutSeconds), 중간에 떼면 되감김. 다 잘리면 개봉 요청. 뜯긴 뒤 넘기기는 RevealInput(Space · 왼쪽 클릭, 뗀 뒤부터 셈).
    /// 열 수 없을 때(영업 중 진열)는 다른 물건처럼 들기만 함. 예전 "왼쪽 클릭으로 고정 → 좌우로 끌어 자르기"는 없앰.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable), typeof(BoxCollider))]
    public sealed class TearGestureOpen : MonoBehaviour, IPackOpenMethod
    {
        [Header("눈앞 고정")]
        [Tooltip("너무 가까우면(35cm) 눈이 피로해 45cm로 늘리고, 대신 크기를 키움 (시연 피드백 A1)")]
        [SerializeField] float presentDistance = 0.45f;
        [SerializeField] float presentDrop = 0.08f;
        [Tooltip("눈앞에 떠 있는 동안의 팩 크기 배율. 자르기 판정은 팩 로컬 좌표라 함께 커짐")]
        [SerializeField] float presentScale = 1.5f;

        [Header("자르기")]
        [Tooltip("팩 너비 중 이만큼 자르면 개봉")]
        [SerializeField, Range(0.3f, 1f)] float cutThreshold = 0.7f;
        [Tooltip("자르는 선 위아래로 이 거리 안이면 인정 (m)")]
        [SerializeField] float cutBandHeight = 0.04f;
        [Tooltip("손끝으로 자를 때: 팩 앞뒤로 이 거리 안이면 인정 (m)")]
        [SerializeField] float cutBandDepth = 0.08f;
        [Tooltip("레이저로 자를 때: 손에서 팩까지 이 거리 안이면 인정 (m)")]
        [SerializeField] float rayMaxDistance = 0.8f;
        [Tooltip("자르는 선의 위치: 팩 윗변에서 아래로 (m)")]
        [SerializeField] float cutLineFromTop = 0.012f;

        static readonly Color GuideColor = new Color(1f, 1f, 1f, 1f);
        static readonly Color CutColor = new Color(1f, 0.85f, 0.2f, 1f);
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public event Action Requested;

        [Header("PC (마우스 · 키보드)")]
        [Tooltip("팩 가운데를 화면 가운데보다 세로로 이만큼(화면 높이 비율) 위에 둠. 0.06 = 정면에서 살짝 위 (BUG-026: 0.2는 화면 위쪽이라 어색했음)")]
        [SerializeField, Range(0f, 0.4f)] float pcScreenRaise = ScreenPose.PcRaise;
        [Tooltip("Space를 이만큼 꾹 누르면 끝까지 잘림 (초)")]
        [SerializeField] float pcCutSeconds = 0.8f;
        [Tooltip("중간에 떼면 이 시간에 걸쳐 되감김 (초)")]
        [SerializeField] float pcRewindSeconds = 0.25f;

        float pcProgress;        // 0~1 자른 정도 (PcPackTear 결과)
        readonly Pc.PcPackTear pcTear = new Pc.PcPackTear(); // Space 꾹 · 끌기 · 되감기 계산, 개봉 뒤에는 입력을 뗄 때까지 잠금
        PcStation station;       // 12-03: PC에서 팩을 눈앞에 든 동안 시점 고정 + 커서 풀림

        /// <summary>PC: 눈앞(정면 살짝 위)에 띄운 상태 (조준점 키 안내용)</summary>
        public bool PcPresented => presented && PlayerPlatform.IsPc;
        /// <summary>PC: 자른 정도 0~1 (0보다 크면 오른쪽 클릭으로 놓지 않음 — PcHand가 읽음)</summary>
        public float PcProgress => PlayerPlatform.IsPc && presented ? pcProgress : 0f;

        XRGrabInteractable grab;
        Rigidbody body;
        RigidbodyInterpolation interpolationBeforePresent;
        float width, cutY;
        bool presented;
        Vector3 scaleBeforePresent = Vector3.one;
        XRBaseInputInteractor cutter;
        float cutMin, cutMax;
        int lastTick;
        Transform guideLine, cutLine;


        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            body = GetComponent<Rigidbody>();
            var box = GetComponent<BoxCollider>();
            width = box.size.x;
            cutY = box.center.y + box.size.y * 0.5f - cutLineFromTop;
            guideLine = CreateLine("CutGuide", GuideColor, 0.0015f);
            cutLine = CreateLine("CutProgress", CutColor, 0.003f);
            ShowLines(false);
        }

        void OnEnable()
        {
            grab.selectEntered.AddListener(OnSelectEntered);
            grab.selectExited.AddListener(OnSelectExited);
        }

        void OnDisable()
        {
            grab.selectEntered.RemoveListener(OnSelectEntered);
            grab.selectExited.RemoveListener(OnSelectExited);
            if (presented) EndPresent();
        }

        void OnSelectEntered(SelectEnterEventArgs args)
        {
            if (args.interactorObject.handedness == InteractorHandedness.Left) BeginPresent();
            else if (PlayerPlatform.IsPc && PcCanOpenNow()) BeginPresent(); // PC: 오른쪽 클릭으로 집으면 바로 눈앞 (정면 살짝 위)
        }

        // PackOpener와 같은 규칙: 퇴근 후 · 1일차 인트로의 선물 팩. 영업 중에는 진열하러 들고 다니므로 띄우지 않음
        bool PcCanOpenNow()
        {
            GameFlow flow = GameContext.Instance != null ? GameContext.Instance.GetComponent<GameFlow>() : null;
            if (flow == null) return true;
            var view = GetComponent<PackView>();
            return flow.CurrentPhase == GamePhaseId.AfterHours || (view != null && view.IsGift && flow.CurrentPhase == GamePhaseId.Intro);
        }

        void OnSelectExited(SelectExitEventArgs args)
        {
            if (presented && (args.interactorObject.handedness == InteractorHandedness.Left || PlayerPlatform.IsPc)) EndPresent();
        }

        void BeginPresent()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            presented = true;
            // XRI가 팩을 손 위치로 끌고 가지 않게 하고, 우리가 정한 자리에 둡니다.
            grab.trackPosition = false;
            grab.trackRotation = false;

            // 앞면(-Z)이 플레이어를 향하고 윗변(+Y)이 위
            bool pc = PlayerPlatform.IsPc;
            Pose p = pc ? PcPose(cam) : HeadPose.InFront(cam.transform, presentDistance, presentDrop);
            transform.SetPositionAndRotation(p.position, p.rotation);
            scaleBeforePresent = transform.localScale;
            transform.localScale = scaleBeforePresent * (pc ? PcPresentScale(cam) : presentScale);
            pcProgress = 0f;
            pcTear.Reset();
            if (pc) BeginStation(cam);
            if (body != null)
            {
                // Transform만 옮기면 Rigidbody 보간이 손 위치로 되돌려 놓을 수 있습니다 (BUG-003과 같은 원인).
                interpolationBeforePresent = body.interpolation;
                body.interpolation = RigidbodyInterpolation.None;
                body.position = p.position;
                body.rotation = p.rotation;
            }

            cutter = HandFinder.Find(InteractorHandedness.Right, grab.interactionManager);
            if (cutter == null) Debug.LogWarning("[TearGestureOpen] 오른손 인터랙터를 찾지 못해 자를 수 없습니다.", this);
            ResetCut();
            ShowLines(true);
        }

        // PC: 지금 시점 그대로 고정하고 커서를 풂 (고개를 돌려도 팩이 따라다니는 어지럼 방지). Esc · 오른쪽 클릭으로 나오면 팩을 놓음
        void BeginStation(Camera cam)
        {
            PcFocusView focus = PcFocusView.Current;
            if (focus == null) return;
            // 오른쪽 클릭은 평소처럼 "놓기"(PcGrabButton)가 받고, 놓이면 EndPresent가 작업 자리를 나옴 → RightClickExits는 끔
            var s = new PcStation
            {
                ViewPosition = cam.transform.position, ViewRotation = cam.transform.rotation, Watch = transform,
                RightClickExits = false, Hint = "돌아가기  <color=#E2BE6A>[Esc]</color> · <color=#E2BE6A>[우클릭]</color>",
            };
            s.Exited = () => { if (station == s) { station = null; ReleaseFromHand(); } };
            if (focus.Begin(s)) station = s;
        }

        void ReleaseFromHand()
        {
            if (PcFocusView.Current != null) PcFocusView.Current.DropHeld();
            if (grab != null && grab.isSelected && grab.interactionManager != null)
                grab.interactionManager.SelectExit(grab.firstInteractorSelecting, grab);
        }

        void EndPresent()
        {
            presented = false;
            if (station != null)
            {
                station = null; // Exited가 다시 팩을 놓으려 하지 않게 먼저 비움
                if (PcFocusView.Current != null) PcFocusView.Current.Exit();
            }
            pcProgress = 0f;
            transform.localScale = scaleBeforePresent;
            grab.trackPosition = true;
            grab.trackRotation = true;
            if (body != null) body.interpolation = interpolationBeforePresent;
            cutter = null;
            ResetCut();
            ShowLines(false);
        }

        void Update()
        {
            if (!presented || cutter == null) return;
            if (PlayerPlatform.IsPc) { PcUpdate(); return; }

            if (!cutter.activateInput.ReadIsPerformed() || !TryGetCutPoint(out Vector3 local)) return;
            float x = Mathf.Clamp(local.x, -width * 0.5f, width * 0.5f);
            if (cutMax < cutMin) cutMin = cutMax = x; // 첫 획
            cutMin = Mathf.Min(cutMin, x);
            cutMax = Mathf.Max(cutMax, x);
            UpdateCutLine();
            TickAndMaybeOpen();
        }

        // 자른 비율만큼 진동 눈금, 문턱을 넘으면 개봉 요청 (VR)
        void TickAndMaybeOpen()
        {
            float progress = (cutMax - cutMin) / width;
            int tick = Mathf.FloorToInt(progress * 10f);
            if (tick > lastTick)
            {
                lastTick = tick;
                cutter.SendHapticImpulse(0.25f + progress * 0.3f, 0.03f); // 자를수록 조금씩 세짐
            }

            if (progress >= cutThreshold)
            {
                ResetCut();
                Requested?.Invoke(); // 개봉되면 팩이 사라지고, 거부되면(영업 중 등) 다시 자를 수 있음
            }
        }

        // PC: 카메라를 따라 화면 정면 살짝 위에 두고, Space를 누르는 동안 왼쪽 끝부터 스르륵 자름 (떼면 되감김).
        // 끝까지 자르면 개봉 요청 — 거부되면 Space를 뗄 때까지 다시 자르지 않음 (거부 쪽지 연타 방지)
        void PcUpdate()
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                Pose p = PcPose(cam);
                transform.SetPositionAndRotation(p.position, p.rotation);
                if (body != null) { body.position = p.position; body.rotation = p.rotation; }
            }

            var keys = UnityEngine.InputSystem.Keyboard.current;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            // 12-03: Space를 꾹 누르거나, 왼쪽 클릭을 누른 채 오른쪽으로 끌어 자름 (그냥 클릭은 자르지 않음 — 클릭은 카드 넘기기). 계산은 PcPackTear
            GameFlow flow = GameContext.Instance != null ? GameContext.Instance.GetComponent<GameFlow>() : null;
            float dt = flow != null && flow.IsPaused ? 0f : Time.deltaTime; // 일시정지 동안 멈춤 (닫으면 뗀 것이라 되감김)
            pcTear.CutSeconds = pcCutSeconds;
            pcTear.RewindSeconds = pcRewindSeconds;
            pcProgress = pcTear.Step(keys != null && keys.spaceKey.isPressed,
                mouse != null && mouse.leftButton.wasPressedThisFrame, mouse != null && mouse.leftButton.isPressed,
                mouse != null ? mouse.position.ReadValue().x : 0f, dt);

            if (pcProgress <= 0f) { if (cutMax >= cutMin) ResetCut(); return; }
            cutMin = -width * 0.5f;
            cutMax = cutMin + width * pcProgress;
            UpdateCutLine();
            if (pcProgress < 1f) return;

            pcProgress = 0f;
            pcTear.Complete();
            ResetCut();
            Requested?.Invoke(); // 개봉되면 팩이 사라지고, 거부되면(영업 중 · 돈 부족) 그대로 눈앞에
        }

        // 화면 가운데보다 세로 pcScreenRaise 위 (시야각 기준), 앞면(-Z)이 카메라 쪽 · 카메라를 따라감
        Pose PcPose(Camera cam) => ScreenPose.InView(cam, PcRevealLayout.Distance, pcScreenRaise);

        // PC 크기 (12-02 피드백 A): 팩 높이가 화면 높이의 PcRevealLayout.PackScreen이 되게. 카드도 팩 크기를 따라 커짐
        float PcPresentScale(Camera cam)
        {
            float height = GetComponent<BoxCollider>().size.y * transform.lossyScale.y;
            return PcRevealLayout.ScaleFor(cam.fieldOfView, PcRevealLayout.Distance, height, PcRevealLayout.PackScreen);
        }

        // 컨트롤러 원점(손잡이 중앙)은 팩에 닿기 전에 컨트롤러 몸체가 먼저 닿아서, 원점만 보면 거의 인정되지 않았습니다.
        bool TryGetCutPoint(out Vector3 local)
        {
            var nearFar = cutter as NearFarInteractor;

            // 1) 손끝(근접 판정 지점)이 팩 가까이 있을 때
            Transform tip = nearFar != null && nearFar.nearInteractionCaster != null ? nearFar.nearInteractionCaster.effectiveCastOrigin : null;
            if (tip != null)
            {
                local = transform.InverseTransformPoint(tip.position);
                if (InCutBand(local) && Mathf.Abs(local.z) <= cutBandDepth) return true;
            }

            // 2) 레이저(조준 방향)가 팩 면(로컬 z = 0)에 닿는 점
            Transform aim = nearFar != null && nearFar.farInteractionCaster != null ? nearFar.farInteractionCaster.effectiveCastOrigin : cutter.transform;
            Vector3 origin = transform.InverseTransformPoint(aim.position);
            Vector3 dir = transform.InverseTransformDirection(aim.forward);
            if (Mathf.Abs(dir.z) > 0.0001f)
            {
                float t = -origin.z / dir.z;
                local = origin + dir * t;
                if (t > 0f && t * transform.lossyScale.z <= rayMaxDistance && InCutBand(local)) return true;
            }

            local = default;
            return false;
        }

        bool InCutBand(Vector3 p) => Mathf.Abs(p.y - cutY) <= cutBandHeight && Mathf.Abs(p.x) <= width * 0.5f + 0.03f;

        void ResetCut()
        {
            cutMin = 1f;
            cutMax = -1f; // max < min = 아직 안 자름
            lastTick = 0;
            UpdateCutLine();
        }

        void UpdateCutLine()
        {
            bool any = cutMax > cutMin;
            cutLine.gameObject.SetActive(presented && any);
            if (!any) return;
            cutLine.localPosition = new Vector3((cutMin + cutMax) * 0.5f, cutY, cutLine.localPosition.z);
            cutLine.localScale = new Vector3(cutMax - cutMin, cutLine.localScale.y, cutLine.localScale.z);
        }

        void ShowLines(bool on)
        {
            guideLine.gameObject.SetActive(on);
            if (!on) cutLine.gameObject.SetActive(false);
        }

        // 팩 앞면(-Z) 바로 위에 얇은 막대. 머티리얼은 팩 것을 빌려 쓰고 색만 바꿉니다(빌드에서 셰이더가 빠지지 않도록).
        Transform CreateLine(string lineName, Color color, float thickness)
        {
            Renderer source = GetComponentInChildren<MeshRenderer>(); // 만들기 전에 찾아야 새 막대 자신이 잡히지 않음
            float frontZ = -GetComponent<BoxCollider>().size.z * 0.5f - 0.001f;
            GameObject go = RuntimeShapes.Create(PrimitiveType.Cube, lineName, transform, new Vector3(0f, cutY, frontZ),
                new Vector3(width, thickness, 0.0008f), source != null ? source.sharedMaterial : null, castShadows: false);
            var r = go.GetComponent<MeshRenderer>();
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor(BaseColorId, color);
            r.SetPropertyBlock(mpb);
            return go.transform;
        }
    }
}
