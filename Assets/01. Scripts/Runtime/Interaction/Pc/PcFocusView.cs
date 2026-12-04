using System.Collections.Generic;
using CardShop.Cards;
using CardShop.Core;
using CardShop.Presentation;
using CardShop.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC "화면 보기" (12-01 PC UI 개선, 슈퍼마켓 시뮬레이터의 컴퓨터 화면 방식). 빈손으로 집 모니터 · 바인더를 클릭하면
    /// 카메라가 그 화면 정면으로 다가가 화면이 꽉 차게 맞물리고, 커서가 풀려 마우스로 직접 누릅니다 (진짜 컴퓨터를 쓰는 느낌).
    /// - 나가기: Esc(<see cref="UiBack"/>) · 오른쪽 클릭 · 화면 오른쪽 위 [돌아가기]. 화면이 꺼지면(집을 나감 · 전환) 저절로 나감
    /// - 모니터 · 바인더 UI는 세상 속 그대로(사용자 성향: 세상 속 UI). 2D로 다시 만들지 않고 "보는 자리"만 고정해 선명하게 봄
    /// - 보는 동안: 걷기 · 둘러보기 멈춤, 손 레이는 마우스 자리 + UI만 (물건은 안 잡힘), 화면 캔버스의 3D 가림 검사 끔
    ///   (모니터 몸체 콜라이더가 캔버스 앞에 있어 레이가 UI에 닿지 못하던 것 — PcClick 로그 "UI 히트 없음 · Home/Monitor 1.44m")
    /// 카메라 자리는 <see cref="PcRig"/>가 머리 자리를 정한 뒤 <see cref="ApplyCamera"/>로 덮어씀.
    /// </summary>
    public sealed class PcFocusView : MonoBehaviour
    {
        const float BlendSeconds = 0.3f;
        const float FitMargin = 1.1f;          // 화면 둘레 여백 (1 = 딱 맞게)
        const float MonitorMaxCollider = 2.5f; // 모니터 몸체로 볼 콜라이더 크기 한도 (벽 · 바닥이 잡히지 않게, m)

        Camera cam;
        PcHand hand;
        Transform target;
        Vector3 viewPos;
        Quaternion viewRot;
        float blend;
        bool active;
        GameFlow flow;
        readonly List<TrackedDeviceGraphicRaycaster> raycasters = new List<TrackedDeviceGraphicRaycaster>();
        readonly List<bool> occlusionBefore = new List<bool>();
        Canvas hintCanvas;
        RectTransform backButton;
        System.Func<bool> backHandler;
        PcScreenInput screen;                 // 보는 동안 마우스(GraphicRaycaster) · 키보드(방향키 · Enter) 입력
        readonly List<Transform> navRoots = new List<Transform>(); // 그 입력이 다룰 범위 (모니터 = 화면 캔버스들, 바인더 = 바인더 캔버스)

        /// <summary>화면을 보는 중 (나가는 중이면 false)</summary>
        public bool Active => active;
        /// <summary>카메라가 화면 쪽으로 간 정도 (0 = 내 눈, 1 = 화면 앞)</summary>
        public float Blend => blend;
        /// <summary>화면 UI를 마우스로 누르는 중 (이때 손 레이의 UI 누르기는 끔 — PcHand). 일시정지 메뉴가 위에 뜨면 false. 작업 자리(<see cref="Begin"/>)는 UI 누르기가 아님</summary>
        public bool UsesMouse => active && !Paused && !PhysicsRay;
        /// <summary>작업 자리(계산 · 팩 개봉 · 꽂이)에 있어 손 레이가 3D 물건도 가리키는 중 (모니터 · 바인더는 false)</summary>
        public bool PhysicsRay => active && station != null && station.PhysicsRay;
        /// <summary>작업 자리에 있는 중 (모니터 · 바인더 화면 보기는 false)</summary>
        public bool InStation => active && station != null;
        /// <summary>손 레이를 화면 UI로만 제한할지 (보는 중 · 돌아오는 중이면서 작업 자리가 아닐 때). PcRig가 레이 대상을 정할 때 씀</summary>
        public bool UiOnlyRay => (active || blend > 0f) && !PhysicsRay;

        PcStation station;
        /// <summary>지금 있는 작업 자리 (모니터 · 바인더 화면 보기나 밖이면 null)</summary>
        public PcStation Station => active ? station : null;
        /// <summary>바인더 화면을 보는 중 (모니터 · 작업 자리면 false). 화면 아래 키 줄이 읽음</summary>
        public bool ViewingBinder => active && station == null && binder != null;
        bool stationWatch;
        BinderView binder;                    // 지금 보는 바인더 (모니터면 null) — 쪽 넘기기 대상
        TextMeshProUGUI hintText;
        const string HintBoth = "돌아가기  <color=#E2BE6A>[Esc]</color> · <color=#E2BE6A>[우클릭]</color>";
        const string HintEsc = "돌아가기  <color=#E2BE6A>[Esc]</color>";

        /// <summary>PC 모드의 화면 보기 (PcRig가 만듦). 작업 자리(<see cref="Begin"/>)를 여는 쪽이 찾아 씀. VR이면 null</summary>
        public static PcFocusView Current { get; private set; }

        public static PcFocusView Create(Transform parent, Camera camera, PcHand hand)
        {
            var go = new GameObject("PcFocusView");
            go.transform.SetParent(parent, false);
            var f = go.AddComponent<PcFocusView>();
            f.cam = camera;
            f.hand = hand;
            f.BuildHint();
            f.screen = PcScreenInput.Create(go.transform, camera, f.hintCanvas, () => f.Paused);
            f.backHandler = () => { if (!f.active) return false; f.Exit(); return true; };
            UiBack.Register(f.backHandler);
            Current = f;
            return f;
        }

        /// <summary>
        /// PcHand가 클릭을 XRI에 넘기기 전에 부름. 이 클릭을 화면 보기가 썼으면 true (손은 버튼을 뗄 때까지 입력을 막음).
        /// 들어가기 = 빈손으로 모니터 · 바인더에 "쓰기"(왼쪽 클릭) / 나가기 = 보는 중 오른쪽 클릭 · [돌아가기] 클릭
        /// </summary>
        public bool ConsumeClick(bool useDown, bool grabDown, bool holding, Vector2 pointer)
        {
            if (Paused) return false; // 일시정지 메뉴가 위에 떠 있는 동안은 메뉴 클릭만
            if (active)
            {
                var mouse = UnityEngine.InputSystem.Mouse.current;
                bool click = mouse != null && mouse.leftButton.wasPressedThisFrame; // Space는 화면 버튼 누르기라 [돌아가기] 판정에서 뺌
                bool onBack = click && backButton != null && RectTransformUtility.RectangleContainsScreenPoint(backButton, pointer, null);
                if (station != null)
                {
                    // 작업 자리: E(집기 키)는 스캐너 등에 쓰이므로 나가기는 오른쪽 클릭(허용된 자리만) · [돌아가기]
                    bool right = station.RightClickExits && mouse != null && mouse.rightButton.wasPressedThisFrame;
                    if (!right && !onBack) return false;
                    Exit();
                    return true;
                }
                if (!grabDown && !onBack) return false;
                Exit();
                return true;
            }
            if (!useDown || holding || blend > 0f) return false;
            return TryEnter();
        }

        bool TryEnter()
        {
            CurrentHits(out GameObject ui, out Collider col);
            binder = null;
            if (!FindMonitor(ui, col) && !FindBinder(ui, col)) return false;
            station = null;
            active = true;
            SetHint(HintBoth);
            SetOcclusion(true);
            screen.Begin(navRoots);
            screen.ReserveHorizontal = binder != null; // 바인더: ←→ · A/D는 페이지 넘기기 (PcBinderNav)
            Sfx.Play(SoundId.PauseOpen);
            return true;
        }

        /// <summary>
        /// 작업 자리에 들어감 (계산 · 팩 개봉 · 꽂이): 카메라를 station 자리로 옮기고 커서를 풂. 이미 보는 중이면 false.
        /// 화면 UI 입력(<see cref="PcScreenInput"/>)은 켜지 않음 — 방향키 · A/D를 작업 자리 입력이 씀
        /// </summary>
        public bool Begin(PcStation s)
        {
            if (s == null || active || blend > 0f || Paused) return false;
            station = s;
            stationWatch = s.Watch != null;
            target = null;
            viewPos = s.ViewPosition;
            viewRot = s.ViewRotation;
            active = true;
            SetHint(s.Hint ?? (s.RightClickExits ? HintBoth : HintEsc));
            Sfx.Play(SoundId.PauseOpen);
            return true;
        }

        public void Exit()
        {
            if (!active) return;
            active = false;
            if (station == null)
            {
                SetOcclusion(false);
                screen.End();
                return;
            }
            PcStation s = station;
            station = null;
            s.Exited?.Invoke();
        }

        /// <summary>손에 쥔 물건을 놓게 함 (작업 자리에서 Esc로 나올 때 — 곧바로 다시 집지 않게 손의 집기 기억도 지움)</summary>
        public void DropHeld() { if (hand != null) hand.DropGrab(); }

        void SetHint(string text)
        {
            if (hintText != null) hintText.text = text;
        }

        Vector3 uiPoint, colPoint;

        void CurrentHits(out GameObject ui, out Collider col)
        {
            var ray = hand.Interactor;
            ui = ray.TryGetCurrentUIRaycastResult(out UnityEngine.EventSystems.RaycastResult r) ? r.gameObject : null;
            col = ray.TryGetCurrent3DRaycastHit(out RaycastHit h) ? h.collider : null;
            uiPoint = r.worldPosition;
            colPoint = h.point;
        }

        // 집 모니터 (HomeComputer): 화면 부모 · 가운데 · 방향을 HomeComputer가 알고 있음. 화면은 -Z 쪽을 봄
        bool FindMonitor(GameObject ui, Collider col)
        {
            var pc = FindAnyObjectByType<HomeComputer>();
            if (pc == null || !pc.IsHome) return false;
            Transform p = pc.ScreenParent;
            Vector3 center = p.TransformPoint(pc.ScreenCenter);
            // BUG-027: 화면 부모(p)가 집 전체라 "p 아래 콜라이더"만 보면 벽의 불 끄고 자기 스위치도 모니터로 잡혔음
            // → 맞은 자리가 화면 가까이(대각선 반 + 15cm)일 때만
            float near = new Vector2(HomeComputer.ScreenW, HomeComputer.ScreenH).magnitude * 0.0005f * p.lossyScale.x + 0.15f;
            bool hit = (ui != null && ui.transform.IsChildOf(p) && (uiPoint - center).sqrMagnitude < near * near)
                || (col != null && col.bounds.size.magnitude < MonitorMaxCollider
                    && (((col.transform.IsChildOf(p)) && (colPoint - center).sqrMagnitude < near * near)
                        || col.bounds.SqrDistance(center) < 0.1f * 0.1f));
            if (!hit) return false;
            FrameMonitor(pc);
            return true;
        }

        void FrameMonitor(HomeComputer pc)
        {
            Transform p = pc.ScreenParent;
            Vector3 center = p.TransformPoint(pc.ScreenCenter);
            // BUG-036: 화면 캔버스는 HomeComputer 아래가 아니라 화면 부모 아래에 있음 → HomeComputer가 모아 준 목록 (화면 밖 ◀▶는 PcScreenInput이 뺌)
            navRoots.Clear();
            pc.CollectScreenRoots(navRoots);
            Quaternion rot = p.rotation * pc.ScreenRotation;
            float scale = p.lossyScale.x;
            Frame(p, center, rot * Vector3.back, rot * Vector3.up,
                new Vector2(HomeComputer.ScreenW, HomeComputer.ScreenH) * 0.001f * scale);
        }

        /// <summary>
        /// 바인더 보기 → 집 모니터 보기로 바로 옮김 (바인더에서 카드를 고르면 판매 창으로, <see cref="PcBinderSalesJump"/>).
        /// 화면 입력 범위 · 클릭 넓히기(PcScreenInput.End → Begin)와 가림 검사를 모니터 쪽으로 바꾸고, 카메라는 바인더 앞에서 모니터 앞으로 미끄러짐.
        /// 바인더를 보는 중이 아니거나 모니터가 없으면(집이 아님) false
        /// </summary>
        public bool SwitchToMonitor()
        {
            var pc = FindAnyObjectByType<HomeComputer>();
            if (!ViewingBinder || Paused || pc == null || !pc.IsHome) return false;
            SetOcclusion(false);
            screen.End();
            swapFromPos = viewPos;
            swapFromRot = viewRot;
            swap = 0f;
            binder = null;
            FrameMonitor(pc);
            SetOcclusion(true);
            screen.Begin(navRoots);
            screen.ReserveHorizontal = false;
            return true;
        }

        Vector3 swapFromPos;
        Quaternion swapFromRot;
        float swap = 1f; // 바인더 → 모니터로 옮겨 가는 정도 (1 = 다 옮김)

        // 바인더 (BinderView): 월드 캔버스 그대로. 캔버스 글자는 -forward 쪽에서 읽힘
        bool FindBinder(GameObject ui, Collider col)
        {
            BinderView found = ui != null ? ui.GetComponentInParent<BinderView>() : null;
            if (found == null && col != null) found = col.GetComponentInParent<BinderView>();
            if (found == null) return false;
            Canvas canvas = found.GetComponentInParent<Canvas>();
            RectTransform rt = canvas != null ? (RectTransform)canvas.rootCanvas.transform : found.transform as RectTransform;
            if (rt == null) return false;
            binder = found;

            var c = new Vector3[4];
            rt.GetWorldCorners(c); // 왼아래 · 왼위 · 오른위 · 오른아래
            Vector3 center = (c[0] + c[2]) * 0.5f;
            var size = new Vector2((c[3] - c[0]).magnitude, (c[1] - c[0]).magnitude);
            navRoots.Clear();
            navRoots.Add(rt);
            Frame(rt, center, -rt.forward, rt.up, size);
            return true;
        }

        // 화면이 시야(세로 · 가로 중 빡빡한 쪽)에 꽉 차는 거리에서 정면으로 봄
        void Frame(Transform t, Vector3 center, Vector3 facing, Vector3 up, Vector2 size)
        {
            target = t;
            PcStation.Fit(center, facing, up, size, cam.fieldOfView, cam.aspect, FitMargin, out viewPos, out viewRot);
        }

        /// <summary>작업 자리용: 판(가로 · 세로)이 화면에 꽉 차게 보이는 카메라 자리 (카메라 시야 · 비율 기준)</summary>
        public void FitView(PcStation s, Vector3 center, Vector3 facing, Vector3 up, Vector2 size)
        {
            PcStation.Fit(center, facing, up, size, cam.fieldOfView, cam.aspect, FitMargin, out s.ViewPosition, out s.ViewRotation);
        }

        // 보는 동안은 콜라이더가 화면 앞을 막아도 UI가 눌리게 (나갈 때 되돌림)
        void SetOcclusion(bool focusing)
        {
            if (focusing)
            {
                raycasters.Clear();
                occlusionBefore.Clear();
                if (target == null) return;
                foreach (var r in target.GetComponentsInChildren<TrackedDeviceGraphicRaycaster>(true))
                {
                    raycasters.Add(r);
                    occlusionBefore.Add(r.checkFor3DOcclusion);
                    r.checkFor3DOcclusion = false;
                }
                return;
            }
            for (int i = 0; i < raycasters.Count; i++)
                if (raycasters[i] != null) raycasters[i].checkFor3DOcclusion = occlusionBefore[i];
            raycasters.Clear();
            occlusionBefore.Clear();
        }

        void Update()
        {
            if (active && ShouldLeave()) Exit();
            if (active && station == null && binder != null && !Paused) PcBinderNav.Tick(binder); // 휠 · A/D · ←→ · 양 끝 클릭 = 쪽 넘기기
            float step = Time.unscaledDeltaTime / BlendSeconds;
            swap = Mathf.Min(1f, swap + step);
            blend = Mathf.Clamp01(blend + (active ? step : -step));
            if (hintCanvas != null) hintCanvas.enabled = active && !Paused;
        }

        bool ShouldLeave()
        {
            if (station != null)
            {
                if (stationWatch && (station.Watch == null || !station.Watch.gameObject.activeInHierarchy)) return true;
                return Flow != null && Flow.IsTransitioning;
            }
            if (target == null || !target.gameObject.activeInHierarchy) return true;
            return Flow != null && Flow.IsTransitioning;
        }

        GameFlow Flow
        {
            get
            {
                if (flow == null && GameContext.Instance != null) flow = GameContext.Instance.GetComponent<GameFlow>();
                return flow;
            }
        }

        bool Paused => Flow != null && Flow.IsPaused;

        /// <summary>PcRig가 머리 자리를 정한 직후 부름: 화면 보기 정도만큼 카메라를 화면 앞으로</summary>
        public void ApplyCamera(Transform camera)
        {
            if (blend <= 0f) return;
            float s = blend * blend * (3f - 2f * blend); // 부드럽게 출발 · 도착
            float w = swap * swap * (3f - 2f * swap);
            Vector3 pos = Vector3.Lerp(swapFromPos, viewPos, w);
            Quaternion rot = Quaternion.Slerp(swapFromRot, viewRot, w);
            camera.SetPositionAndRotation(Vector3.Lerp(camera.position, pos, s), Quaternion.Slerp(camera.rotation, rot, s));
        }

        // 오른쪽 위 [돌아가기 Esc · 우클릭]: 어두운 중간톤 판 + 미색 글자 (VR 눈 편한 색 기준과 같게)
        void BuildHint()
        {
            var go = new GameObject("PcFocusHint");
            go.transform.SetParent(transform, false);
            hintCanvas = go.AddComponent<Canvas>();
            hintCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            hintCanvas.sortingOrder = UI.Hud.PcUiLayers.FocusHint; // 슬라임 커서(PcCrosshair) 아래
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            var button = new GameObject("Back", typeof(RectTransform));
            button.transform.SetParent(go.transform, false);
            backButton = (RectTransform)button.transform;
            backButton.anchorMin = backButton.anchorMax = backButton.pivot = new Vector2(1f, 1f);
            backButton.anchoredPosition = new Vector2(-28f, -28f);
            backButton.sizeDelta = new Vector2(300f, 64f);
            var bg = button.AddComponent<Image>();
            bg.color = UiTheme.CardBack;
            bg.raycastTarget = false;
            var outline = button.AddComponent<Outline>();
            outline.effectColor = UiTheme.SoftGold;
            outline.effectDistance = new Vector2(2f, -2f);

            var label = new GameObject("Label", typeof(RectTransform));
            label.transform.SetParent(button.transform, false);
            var lr = (RectTransform)label.transform;
            lr.anchorMin = Vector2.zero;
            lr.anchorMax = Vector2.one;
            lr.offsetMin = lr.offsetMax = Vector2.zero;
            var text = label.AddComponent<TextMeshProUGUI>();
            if (WorldUiKit.KoreanFont != null) text.font = WorldUiKit.KoreanFont;
            text.fontSize = 26f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = UiTheme.SoftText;
            text.raycastTarget = false;
            text.text = HintBoth;
            hintText = text;
            hintCanvas.enabled = false;
        }

        void OnDestroy()
        {
            SetOcclusion(false);
            if (Current == this) Current = null;
            if (backHandler != null) UiBack.Unregister(backHandler);
        }
    }
}
