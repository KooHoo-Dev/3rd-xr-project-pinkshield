using System.Collections.Generic;
using CardShop.Core;
using CardShop.Customers;
using CardShop.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC 계산 작업 자리 (12-03 어지럼 줄이기). 영업 중 빈손으로 계산대(포스기 · 스캐너 거치대 · 봉투 · 물건)를 왼쪽 클릭하면
    /// 시점이 계산대로 고정되고 커서가 풀립니다 (<see cref="PcStation"/>). Esc · 오른쪽 클릭으로 나옴.
    /// - E를 누르는 동안 스캐너를 듦, 떼면 거치대로 (PcHand · <see cref="PcScannerHold"/>). 스캔 = 왼쪽 클릭 (판정은 굵게, BarcodeScanner)
    /// - 찍은 물건을 왼쪽 클릭하면 봉투로 담김. 끌어서 봉투 근처(넓힌 칸, <see cref="PcCheckoutRules"/>)에 놓아도 담김
    /// - 다 찍고 담으면 [Space] 결제 완료 → 바로 결제 (손님은 떠남)
    /// 담기 · 결제 규칙은 그대로 CheckoutCounter가 함 (물건을 봉투 안으로 옮겨 놓기만 하고, 놓은 것으로 알림).
    /// </summary>
    public sealed class PcCheckoutInput : MonoBehaviour
    {
        const float ViewPitchDeg = 40f;   // 계산대를 내려다보는 각도
        const float PadMeters = 0.3f;     // 계산대 둘레 여유
        const float NearCounterMeters = 1.1f; // 계산대 원점에서 이 안을 가리키면 계산대 (상판 포함)

        PcHand hand;
        PcFocusView focus;
        Camera cam;
        CheckoutCounter counter;
        PcStation station;
        Canvas canvas;
        GameObject payLabel;              // [Space] 결제 완료 판
        ScannableItem pending;            // 왼쪽 클릭을 누른 물건 (끌기 · 클릭 판정)
        bool dragging;
        Vector2 pressAt;
        float dragDepth;
        readonly List<Vector3> points = new List<Vector3>();

        public static PcCheckoutInput Create(Transform parent, PcHand hand, PcFocusView focus, Camera camera)
        {
            var go = new GameObject("PcCheckoutInput");
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<PcCheckoutInput>();
            c.hand = hand;
            c.focus = focus;
            c.cam = camera;
            c.BuildUi();
            return c;
        }

        /// <summary>PcHand가 클릭을 XRI에 넘기기 전에 부름. 계산대 들어가기에 쓴 클릭이면 true</summary>
        public bool ConsumeClick(bool useDown, bool holding)
        {
            if (!useDown || holding || station != null || focus.Active || focus.Blend > 0f) return false;
            GameFlow flow = GameContext.Instance != null ? GameContext.Instance.GetComponent<GameFlow>() : null;
            if (flow == null || flow.CurrentPhase != GamePhaseId.Business || flow.IsPaused) return false;
            var ray = hand.Interactor;
            if (!ray.TryGetCurrent3DRaycastHit(out RaycastHit hit) || !(IsCheckoutPart(hit.collider) || NearCounter(hit.point))) return false;
            // 포스기의 [결제] 같은 누름 버튼은 그대로 누르게 둠
            if (ray.interactablesHovered.Count > 0 && !(ray.interactablesHovered[0] is XRGrabInteractable)) return false;
            return Enter();
        }

        // 계산대 상판 · 둘레도 계산대로 봄 (물건 · 포스기 · 봉투만이 아니라 "계산대를 눌렀을 때" 들어가게)
        static bool NearCounter(Vector3 point)
        {
            foreach (CheckoutCounter c in FindObjectsByType<CheckoutCounter>(FindObjectsSortMode.None))
                if (c.isActiveAndEnabled && (c.transform.position - point).sqrMagnitude <= NearCounterMeters * NearCounterMeters) return true;
            return false;
        }

        static bool IsCheckoutPart(Collider c) =>
            c != null && (c.GetComponentInParent<BarcodeScanner>() != null || c.GetComponentInParent<PaperBag>() != null
                || c.GetComponentInParent<PosTerminal>() != null || c.GetComponentInParent<ScannableItem>() != null);

        bool Enter()
        {
            counter = Nearest();
            if (counter == null) return false;
            points.Clear();
            counter.CollectWorkPoints(points);
            var scanner = FindAnyObjectByType<BarcodeScanner>();
            if (scanner != null) points.Add(scanner.transform.position);
            if (points.Count == 0) return false;

            var b = new Bounds(points[0], Vector3.zero);
            foreach (Vector3 p in points) b.Encapsulate(p);
            float horiz = Mathf.Max(b.size.x, b.size.z) + PadMeters * 2f;
            Vector3 toPlayer = cam.transform.position - b.center;
            toPlayer.y = 0f;
            toPlayer = toPlayer.sqrMagnitude > 1e-4f ? toPlayer.normalized : -counter.transform.forward;
            float pitch = ViewPitchDeg * Mathf.Deg2Rad;
            Vector3 facing = toPlayer * Mathf.Cos(pitch) + Vector3.up * Mathf.Sin(pitch);

            var s = new PcStation
            {
                Watch = counter.transform, RightClickExits = true, EHoldsScanner = true, SpaceIsPay = true,
            };
            focus.FitView(s, b.center, facing, Vector3.up, new Vector2(horiz, horiz * 0.6f + PadMeters));
            s.Exited = OnExit;
            if (!focus.Begin(s)) { counter = null; return false; }
            station = s;
            return true;
        }

        CheckoutCounter Nearest()
        {
            CheckoutCounter best = null;
            float bestSqr = float.MaxValue;
            foreach (CheckoutCounter c in FindObjectsByType<CheckoutCounter>(FindObjectsSortMode.None))
            {
                if (!c.isActiveAndEnabled) continue;
                float d = (c.transform.position - cam.transform.position).sqrMagnitude;
                if (d < bestSqr) { bestSqr = d; best = c; }
            }
            return best;
        }

        void OnExit()
        {
            station = null;
            counter = null;
            pending = null;
            dragging = false;
            focus.DropHeld(); // E를 누른 채 나와도 스캐너를 곧바로 다시 집지 않게
        }

        void Update()
        {
            if (station != null && focus.Station != station) OnExit(); // 다른 길(꺼짐 · 전환)로 나옴
            GameFlow flow = GameContext.Instance != null ? GameContext.Instance.GetComponent<GameFlow>() : null;
            bool paused = flow != null && flow.IsPaused;
            canvas.enabled = station != null && !paused;
            if (station == null || paused) return;

            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keys == null || mouse == null) return;

            bool tool = keys.eKey.isPressed; // 스캐너를 든 동안은 왼쪽 클릭 = 스캔 (물건 담기 아님)
            bool ready = counter != null && counter.ReadyToPay;
            payLabel.SetActive(ready);
            // Space = 결제 시도. 덜 찍었거나 덜 담았으면 TryPay가 안내를 띄움 (스캐너를 든 채여도 됨)
            if (keys.spaceKey.wasPressedThisFrame && counter != null) counter.TryPay();

            HandleItems(mouse, tool);
        }

        // 물건: 클릭 = 봉투로, 끌어서 봉투 근처에 놓기 = 봉투로
        // tool(E로 스캐너를 든 중): 왼쪽 클릭 = 스캔이라 안 찍은 물건은 건드리지 않고, 이미 찍은 물건만 봉투로 (E를 떼지 않아도 담김)
        void HandleItems(Mouse mouse, bool tool)
        {
            Vector2 at = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame)
            {
                pending = null;
                dragging = false;
                if (hand.Interactor.TryGetCurrent3DRaycastHit(out RaycastHit hit))
                {
                    ScannableItem item = hit.collider.GetComponentInParent<ScannableItem>();
                    if (item != null && !item.IsBagged && (!tool || item.IsScanned)) { pending = item; pressAt = at; dragDepth = hit.distance; }
                }
            }
            if (pending == null) return;

            if (mouse.leftButton.isPressed)
            {
                if (!dragging && PcCheckoutRules.IsDrag(pressAt, at)) dragging = true;
                if (dragging)
                {
                    Ray r = cam.ScreenPointToRay(at);
                    pending.transform.position = r.origin + r.direction * dragDepth; // 커서를 따라다님 (손으로 집은 것이 아니라 자리만 옮김)
                }
            }
            if (!mouse.leftButton.wasReleasedThisFrame) return;

            ScannableItem done = pending;
            bool wasDrag = dragging;
            pending = null;
            dragging = false;
            if (wasDrag)
            {
                if (OverBag(at)) ToBag(done); else done.SnapHome();
            }
            else if (done.IsScanned) ToBag(done);
            else GameContext.Instance?.Events.RaiseNotice("먼저 바코드를 찍어 주세요. (E를 누르고 좌클릭)");
        }

        // 봉투 안쪽으로 옮긴 뒤 놓은 것으로 알림 → CheckoutCounter가 담기 판정 · 안내 (안 찍은 물건은 받지 않고 제자리로)
        void ToBag(ScannableItem item)
        {
            PaperBag bag = counter != null ? counter.Bag : null;
            if (bag == null) { item.SnapHome(); return; }
            item.transform.position = bag.transform.TransformPoint(new Vector3(0f, bag.InnerSize.y * 0.4f, 0f));
            item.ReleaseFromCode();
            if (!item.IsBagged) item.SnapHome();
        }

        bool OverBag(Vector2 at)
        {
            PaperBag bag = counter != null ? counter.Bag : null;
            if (bag == null) return false;
            Vector3 s = bag.InnerSize;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? -s.x : s.x, (i & 2) == 0 ? 0f : s.y * 2f, (i & 4) == 0 ? -s.z : s.z) * 0.5f;
                Vector3 sp = cam.WorldToScreenPoint(bag.transform.TransformPoint(corner));
                if (sp.z <= 0f) continue;
                min = Vector2.Min(min, sp);
                max = Vector2.Max(max, sp);
            }
            return max.x > min.x && PcCheckoutRules.InExpandedRect(at, min, max);
        }

        // 아래 가운데 안내: 평소 키 안내 한 줄 + 결제할 수 있을 때 큰 [Space] 결제 완료
        void BuildUi()
        {
            var go = new GameObject("PcCheckoutHint");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = CardShop.UI.Hud.PcUiLayers.FocusHint;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            Text(go.transform, "Keys", 28f, 40f, 60f, 1500f,
                $"{PcAim.Key("E")} 누르면 스캐너(떼면 제자리) · {PcAim.Key("좌클릭")} 스캔 · 찍은 물건 {PcAim.Key("좌클릭")} 또는 봉투로 끌기");
            payLabel = Text(go.transform, "Pay", 44f, 130f, 96f, 760f, $"{PcAim.Key("Space")} 결제 완료");
            payLabel.SetActive(false);
            canvas.enabled = false;
        }

        static GameObject Text(Transform parent, string name, float font, float y, float height, float width, string text)
        {
            var box = new GameObject(name, typeof(RectTransform));
            box.transform.SetParent(parent, false);
            var rt = (RectTransform)box.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(width, height);
            var bg = box.AddComponent<Image>();
            bg.color = UiTheme.CardBack;
            bg.raycastTarget = false;
            var outline = box.AddComponent<Outline>();
            outline.effectColor = UiTheme.SoftGold;
            outline.effectDistance = new Vector2(2f, -2f);

            var label = new GameObject("Label", typeof(RectTransform));
            label.transform.SetParent(box.transform, false);
            var lr = (RectTransform)label.transform;
            lr.anchorMin = Vector2.zero;
            lr.anchorMax = Vector2.one;
            lr.offsetMin = lr.offsetMax = Vector2.zero;
            var t = label.AddComponent<TextMeshProUGUI>();
            if (WorldUiKit.KoreanFont != null) t.font = WorldUiKit.KoreanFont;
            t.fontSize = font;
            t.alignment = TextAlignmentOptions.Center;
            t.color = UiTheme.SoftText;
            t.raycastTarget = false;
            t.text = text;
            return box;
        }
    }
}
