using System;
using System.Collections.Generic;
using CardShop.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// 화면 보기(모니터 · 바인더) 동안의 입력 (12-01 긴급 수정). <see cref="PcFocusView"/>가 들어갈 때 <see cref="Begin"/>, 나올 때 <see cref="End"/>.
    /// ① 마우스: 화면 캔버스에 보통 UI 레이캐스터(GraphicRaycaster, 카메라 = 지금 카메라)를 잠시 붙여 마우스 자리 그대로 누름.
    ///    예전에는 손 레이(XR)로만 눌러서, 모니터 몸체 콜라이더 · 커서 자리 계산 · 일시정지 상태가 하나라도 어긋나면 눌리지 않았음 (PcClick 로그).
    ///    GraphicRaycaster는 콜라이더에 막히지 않고(blockingObjects 없음) 운영체제 마우스 자리를 그대로 씀.
    /// ② 키보드: ↑↓←→ · WASD = 가까운 버튼으로 이동, Enter · Space = 누르기 (Esc = 나가기는 UiBack).
    ///    들어가면 첫 버튼을 고르고, 고른 버튼 둘레에 금 테를 그림. 마우스로 누르면 그 버튼이 고른 것이 됨.
    /// 일시정지 메뉴가 위에 뜨면 잠시 멈춤 (메뉴 뒤 화면이 눌리지 않게).
    /// 12-02: 화면 고정(Screen Space Overlay) 캔버스도 다룸 — PC 일시정지 메뉴(<see cref="CardShop.UI.Hud.PcPauseScreen"/>)가 같은 방식으로 씀.
    /// </summary>
    public sealed class PcScreenInput : MonoBehaviour
    {
        const float FramePad = 6f;     // 금 테가 버튼 밖으로 나오는 폭 (px, 1080p)

        Camera cam;
        Canvas overlay;                // 금 테를 그리는 화면 캔버스 (PcFocusView의 안내 캔버스)
        RectTransform frame;
        Image frameImage;
        Func<bool> paused;
        readonly List<Transform> roots = new List<Transform>(); // 입력 범위 (이 아래의 캔버스 · 버튼만 다룸)
        Selectable current;
        readonly List<GraphicRaycaster> added = new List<GraphicRaycaster>();
        readonly List<(Canvas canvas, Camera before)> cameras = new List<(Canvas, Camera)>();
        readonly List<Selectable> candidates = new List<Selectable>();
        readonly List<(Graphic graphic, Vector4 before)> padded = new List<(Graphic, Vector4)>();
        const float PadRatio = 0.18f;  // 버튼 판정을 짧은 변의 이 비율만큼 사방으로 넓힘 (12-02 널널한 클릭)
        readonly Vector3[] corners = new Vector3[4];

        public static PcScreenInput Create(Transform parent, Camera camera, Canvas overlay, Func<bool> paused)
        {
            var go = new GameObject("PcScreenInput");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<PcScreenInput>();
            s.cam = camera;
            s.overlay = overlay;
            s.paused = paused;
            s.BuildFrame();
            return s;
        }

        void BuildFrame()
        {
            var go = new GameObject("SelectFrame", typeof(RectTransform));
            go.transform.SetParent(overlay.transform, false);
            frame = (RectTransform)go.transform;
            frame.anchorMin = frame.anchorMax = frame.pivot = Vector2.zero;
            frameImage = go.AddComponent<Image>();
            frameImage.sprite = UiSprites.Frame(8);
            frameImage.type = Image.Type.Sliced;
            frameImage.pixelsPerUnitMultiplier = 2f;
            frameImage.color = UiTheme.Gold;
            frameImage.raycastTarget = false;
            go.SetActive(false);
        }

        /// <param name="navRoot">이 아래의 캔버스 · 버튼만 다룸 (바인더 = 바인더 캔버스, 일시정지 메뉴 = 메뉴 판)</param>
        public void Begin(Transform navRoot) => Begin(new[] { navRoot });

        /// <param name="navRoots">이 아래들의 캔버스 · 버튼만 다룸 (모니터 = HomeComputer.CollectScreenRoots, BUG-036)</param>
        public void Begin(IReadOnlyList<Transform> navRoots)
        {
            End();
            if (navRoots != null) foreach (Transform t in navRoots) if (t != null && !roots.Contains(t)) roots.Add(t);
            if (roots.Count == 0) return;
            var seen = new HashSet<Canvas>(); // 루트끼리 겹쳐도(부모 · 자식) 한 번만
            foreach (Transform r in roots)
                foreach (Canvas c in r.GetComponentsInChildren<Canvas>(true))
                {
                    if (!seen.Add(c)) continue;
                    if (c.renderMode == RenderMode.WorldSpace)
                    {
                        cameras.Add((c, c.worldCamera));
                        c.worldCamera = cam; // 마우스 자리 → 레이 변환에 씀
                    }
                    if (c.GetComponent<GraphicRaycaster>() != null) continue;
                    var g = c.gameObject.AddComponent<GraphicRaycaster>();
                    g.blockingObjects = GraphicRaycaster.BlockingObjects.None; // 모니터 몸체 콜라이더에 막히지 않게
                    added.Add(g);
                }
            Widen();
            current = null;
        }

        /// <summary>t가 입력 범위(루트 중 하나의 아래) 안인가 — 범위 판정은 여기 한 곳</summary>
        bool InRange(Transform t)
        {
            if (t == null) return false;
            foreach (Transform r in roots) if (r != null && t.IsChildOf(r)) return true;
            return false;
        }

        bool HasRange => roots.Count > 0;

        /// <summary>true면 ←→ · A/D를 버튼 이동에 쓰지 않음 (바인더 페이지 넘기기가 씀 — <see cref="PcBinderNav"/>)</summary>
        public bool ReserveHorizontal { get; set; }

        // 버튼 그림의 클릭 판정만 넓힘 (raycastPadding 음수 = 바깥으로). 모양은 그대로, 끝나면 되돌림
        void Widen()
        {
            var seen = new HashSet<Graphic>(); // 두 번 넓히면 되돌릴 값이 넓힌 값이 됨
            var targets = new List<Graphic>();
            foreach (Transform root in roots)
            foreach (Selectable s in root.GetComponentsInChildren<Selectable>(true))
            {
                Graphic g = s.targetGraphic;
                if (g != null && g.raycastTarget && seen.Add(g)) targets.Add(g);
            }
            // BUG-078: 이웃 버튼과 겹치지 않게 변마다 틈의 절반까지만 (ButtonPadding)
            foreach (Graphic g in targets)
            {
                Rect r = g.rectTransform.rect;
                float pad = Mathf.Min(r.width, r.height) * PadRatio;
                Canvas canvas = g.canvas;
                Vector4 p = new Vector4(pad, pad, pad, pad);
                if (canvas != null)
                {
                    // 캔버스 좌표 → 그림 자기 좌표 배율 (부모가 크기를 바꿔도 맞게)
                    float unit = Mathf.Max(0.0001f, g.transform.lossyScale.x / Mathf.Max(0.0001f, canvas.transform.lossyScale.x));
                    p = ButtonPadding.Compute(CanvasRect(g, canvas), NeighborRects(g, canvas, targets), pad * unit) / unit;
                }
                padded.Add((g, g.raycastPadding));
                g.raycastPadding = -p;
            }
        }

        // 버튼 그림의 사각형을 소속 캔버스 안 좌표로 (같은 캔버스끼리만 이웃으로 비교)
        static Rect CanvasRect(Graphic g, Canvas canvas)
        {
            var c = new Vector3[4];
            g.rectTransform.GetWorldCorners(c);
            Transform t = canvas.transform;
            Vector2 a = t.InverseTransformPoint(c[0]), b = t.InverseTransformPoint(c[2]);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        static List<Rect> NeighborRects(Graphic self, Canvas canvas, List<Graphic> all)
        {
            var list = new List<Rect>();
            foreach (Graphic o in all)
                if (o != self && o.canvas == canvas && o.isActiveAndEnabled) list.Add(CanvasRect(o, canvas));
            return list;
        }

        public void End()
        {
            foreach (var (graphic, before) in padded) if (graphic != null) graphic.raycastPadding = before;
            padded.Clear();
            foreach (GraphicRaycaster g in added) if (g != null) Destroy(g);
            added.Clear();
            foreach (var (canvas, before) in cameras) if (canvas != null) canvas.worldCamera = before;
            cameras.Clear();
            if (current != null && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == current.gameObject)
                EventSystem.current.SetSelectedGameObject(null);
            current = null;
            roots.Clear();
            ReserveHorizontal = false;
            if (frame != null) frame.gameObject.SetActive(false);
        }

        void Update()
        {
            if (!HasRange) return;
            bool stop = paused != null && paused();
            foreach (GraphicRaycaster g in added) if (g != null) g.enabled = !stop;
            if (stop) return;

            // 마우스로 누른 버튼을 고른 것으로
            GameObject sel = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (sel != null && InRange(sel.transform) && sel.TryGetComponent(out Selectable s) && Usable(s)) current = s;
            if (!Usable(current)) Choose(First());

            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) Move(Vector2.up);
            else if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) Move(Vector2.down);
            else if (!ReserveHorizontal && (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame)) Move(Vector2.left);
            else if (!ReserveHorizontal && (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame)) Move(Vector2.right);
            if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) Submit();
        }

        void LateUpdate()
        {
            bool show = HasRange && Usable(current) && !(paused != null && paused());
            if (frame.gameObject.activeSelf != show) frame.gameObject.SetActive(show);
            if (!show) return;
            // 고른 버튼의 화면 사각형 (카메라가 다가가는 중에도 매 프레임)
            ((RectTransform)current.transform).GetWorldCorners(corners);
            bool flat = OnOverlay(current.transform);
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            foreach (Vector3 w in corners)
            {
                Vector2 p = flat ? (Vector2)w : (Vector2)cam.WorldToScreenPoint(w); // 화면 캔버스의 월드 좌표 = 화면 픽셀
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            float scale = Mathf.Max(0.0001f, overlay.scaleFactor);
            frame.anchoredPosition = min / scale - new Vector2(FramePad, FramePad);
            frame.sizeDelta = (max - min) / scale + new Vector2(FramePad, FramePad) * 2f;
            Color c = UiTheme.Gold;
            c.a = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f); // 살짝 숨 쉬듯
            frameImage.color = c;
        }

        // 화면에 보이고 누를 수 있는 버튼만 (숨은 쪽 · 화면 밖 ◀▶ 버튼은 빼고)
        bool Usable(Selectable s)
        {
            if (s == null || !s.isActiveAndEnabled || !s.IsInteractable() || !InRange(s.transform)) return false;
            Vector2 p = ScreenOf(s.transform, out bool front);
            return front && p.x >= 0f && p.x <= Screen.width && p.y >= 0f && p.y <= Screen.height;
        }

        static bool OnOverlay(Transform t)
        {
            Canvas c = t.GetComponentInParent<Canvas>();
            return c != null && c.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay;
        }

        // 버튼의 화면 자리 (px). 화면 캔버스는 월드 좌표가 곧 화면 픽셀
        Vector2 ScreenOf(Transform t, out bool front)
        {
            if (OnOverlay(t)) { front = true; return t.position; }
            Vector3 p = cam.WorldToScreenPoint(t.position);
            front = p.z > 0f;
            return p;
        }

        Vector2 ScreenOf(Transform t) => ScreenOf(t, out _);

        void Collect()
        {
            candidates.Clear();
            foreach (Transform r in roots)
                foreach (Selectable s in r.GetComponentsInChildren<Selectable>(false))
                    if (Usable(s) && !candidates.Contains(s)) candidates.Add(s);
        }

        // 화면에서 왼쪽 위에 가장 가까운 버튼 (읽는 순서의 처음)
        Selectable First()
        {
            Collect();
            Selectable best = null;
            float bestScore = float.MaxValue;
            foreach (Selectable s in candidates)
            {
                Vector2 p = ScreenOf(s.transform);
                float score = -p.y * 2f + p.x; // 위쪽 먼저, 그다음 왼쪽
                if (score < bestScore) { bestScore = score; best = s; }
            }
            return best;
        }

        // 그 방향으로 가장 가까운 버튼 (옆으로 벗어난 만큼 더 멀게 침)
        void Move(Vector2 dir)
        {
            if (current == null) { Choose(First()); return; }
            Collect();
            Vector2 from = ScreenOf(current.transform);
            Selectable best = null;
            float bestScore = float.MaxValue;
            foreach (Selectable s in candidates)
            {
                if (s == current) continue;
                Vector2 d = ScreenOf(s.transform) - from;
                float along = Vector2.Dot(d, dir);
                if (along <= 1f) continue;
                float side = Mathf.Abs(d.x * dir.y - d.y * dir.x);
                float score = along + side * 2f;
                if (score < bestScore) { bestScore = score; best = s; }
            }
            if (best != null) Choose(best);
        }

        void Choose(Selectable s)
        {
            current = s;
            if (s == null || EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(s.gameObject); // 버튼의 "고름" 색도 같이
        }

        void Submit()
        {
            if (!Usable(current) || EventSystem.current == null) return;
            ExecuteEvents.Execute(current.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
        }

        void OnDestroy() => End();
    }
}
