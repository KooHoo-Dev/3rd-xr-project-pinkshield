using System;
using System.Collections.Generic;
using CardShop.Core;
using CardShop.Interaction.Pc;
using UnityEngine;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 공용 대상 하이라이트 (12-04). 튜토리얼 안내 · 사장님 경고가 "어디를" 봐야 하는지 화면에 보여 줌. VR은 만들지 않음.
    /// - 화면 안 대상: 대상 위 ▼ + 둘레 고리 (화면 캔버스라 벽 뒤에서도 보임). 가까이 가거나 호버 이름표가 뜨면 작고 옅게.
    /// - 화면 밖 · 등 뒤 대상: 화면 테두리 안쪽 화살표, 시야에 들어오면 저절로 숨음.
    /// - 튜토리얼(<see cref="SetTutorialTarget"/>): TutorialView가 단계 대상 중 첫 번째를 넣음. 사장님 말풍선 단계가 끝나면(<see cref="PcBossQueue"/>) 바로 지움.
    /// - 경고(<see cref="ShowWarningTargets"/>): PcTrashNag 같은 경고가 대상 여러 개를 넣음. 처리하면 하나씩, 시간이 지나면 흐려지며 사라짐.
    /// - 모달(결과판 · 카드 넘기기 · 바인더 · 컴퓨터 · 계산 자리 · 일시정지, <see cref="PcModalRule.HidesTargetHighlight"/>)이면 바로 숨김.
    /// - 시간: 숨김 · 일시정지 · 튜토리얼 시간 멈춤 동안은 만료 시간을 세지 않음. 숨(펄스)은 일시정지 때만 멈춤 (튜토리얼 대상은 멈춘 시간에도 숨 쉬게).
    /// 목록은 <see cref="TargetHighlightRegistry"/>, 모양 규칙은 <see cref="PcTargetHighlightVisual"/>, 화면 조각은 <see cref="PcTargetHighlightView"/>.
    /// </summary>
    public sealed class PcTargetHighlightSystem : MonoBehaviour
    {
        const int PoolSize = 1 + TargetHighlightRegistry.MaxWarnings;
        const float ArrowGap = 0.06f;            // 대상 윗면에서 ▼ 끝까지 (m)
        const float RingMin = 56f, RingMax = 240f; // 고리 지름 (px, 1080p 기준)
        const float HoverRadius = 0.18f;         // 조준점(화면 가운데)에서 이만큼(뷰포트) 안이면 호버 이름표가 이 대상 것으로 봄
        const float TopLimit = 0.93f;            // ▼가 화면 위로 나가지 않게 (뷰포트)

        readonly TargetHighlightRegistry registry = new TargetHighlightRegistry();
        readonly List<PcTargetHighlightView> views = new List<PcTargetHighlightView>(PoolSize);
        Canvas canvas;
        RectTransform root;
        PcHud hud;
        GameFlow flow;
        PcCrosshair crosshair;
        PcHand hand;
        float clock, findPcAt;

        /// <summary>점검 · 테스트용 목록</summary>
        public TargetHighlightRegistry Registry => registry;
        /// <summary>모달 · 일시정지로 숨긴 상태인가</summary>
        public bool Hidden { get; private set; }

        public static PcTargetHighlightSystem Create(Transform parent, PcHud hud)
        {
            Canvas canvas = HudKit.NewCanvas(parent, "L1 TargetHighlight", PcUiLayers.TargetHighlight);
            var s = canvas.gameObject.AddComponent<PcTargetHighlightSystem>();
            s.canvas = canvas;
            s.hud = hud;
            s.root = HudKit.Fill(canvas.transform, "Markers");
            for (int i = 0; i < PoolSize; i++) s.views.Add(new PcTargetHighlightView(s.root, i));
            return s;
        }

        /// <summary>튜토리얼 대상 하나 (null이면 지움)</summary>
        public void SetTutorialTarget(Transform target) => registry.SetTutorialTarget(target);

        /// <summary>경고 대상 여러 개 (최대 4)를 seconds 동안. resolved(대상)가 true가 되면 그 대상만 바로 사라짐</summary>
        public int ShowWarningTargets(IReadOnlyList<Transform> targets, float seconds, Func<Transform, bool> resolved = null) =>
            registry.ShowWarningTargets(targets, seconds, resolved);

        public void ClearAll()
        {
            registry.ClearAll();
            HideViews(0);
        }

        /// <summary>하이라이트를 숨길 때인가 (순수, 테스트): 일시정지거나 모달 자리 · 카드 넘기기 · 결과판 (호버 이름표와 같은 규칙)</summary>
        public static bool ShouldHide(bool paused, PcKeyContext context, bool revealing = false, bool resultShown = false) =>
            paused || PcModalRule.HidesTargetHighlight(context, revealing, resultShown);

        void Start()
        {
            GameContext context = GameContext.Instance;
            if (context != null) flow = context.GetComponent<GameFlow>();
        }

        void LateUpdate()
        {
            bool paused = flow != null && flow.IsPaused;
            bool stopped = flow != null && flow.IsTimeStopped;
            PcKeyContext key = hud != null && hud.KeyDock != null ? hud.KeyDock.Context : PcKeyContext.Walk;
            FindPcParts();
            bool revealing = hand != null && hand.Revealing;
            bool result = PcPackResultView.Instance != null && PcPackResultView.Instance.Visible;
            Hidden = ShouldHide(paused, key, revealing, result);

            registry.SyncStep(hud != null && hud.Subtitle != null && hud.Subtitle.StepActive);
            registry.Tick(Time.unscaledDeltaTime, !stopped && !Hidden);
            if (!paused) clock += Time.unscaledDeltaTime;

            bool show = !Hidden && registry.Items.Count > 0;
            if (canvas.enabled != show) canvas.enabled = show;
            if (show) Draw();
        }

        void Draw()
        {
            Camera cam = Camera.main;
            if (cam == null) { HideViews(0); return; }
            float aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 16f / 9f;
            bool label = crosshair != null && crosshair.HoverLabelVisible;
            Vector2 size = root.rect.size;
            int used = 0;
            IReadOnlyList<TargetHighlightMarker> items = registry.Items;
            for (int i = 0; i < items.Count && used < views.Count; i++)
            {
                TargetHighlightMarker m = items[i];
                if (!m.TryGetBounds(out Bounds b)) continue; // 튜토리얼 대상이 잠깐 꺼진 동안
                PcTargetHighlightView view = views[used++];
                Color color = PcTargetHighlightVisual.ColorOf(m.Kind);
                float breath = PcTargetHighlightVisual.Breath(clock, m.Kind);
                Vector3 vp = cam.WorldToViewportPoint(b.center);
                if (!PcTargetHighlightVisual.IsOnScreen(vp))
                {
                    Vector2 at = PcTargetHighlightVisual.EdgePoint(vp, aspect, out float angle);
                    view.ShowEdge(ToCanvas(at, size), angle, color, breath, m.Fade);
                    continue;
                }
                bool hoverThis = label && new Vector2(vp.x - 0.5f, vp.y - 0.5f).magnitude < HoverRadius;
                float near = PcTargetHighlightVisual.Proximity(Vector3.Distance(cam.transform.position, b.center), hoverThis);
                Vector3 top = cam.WorldToViewportPoint(TargetHighlightMarker.Top(b, ArrowGap));
                var arrowAt = new Vector2(top.x, Mathf.Min(top.z > 0f ? top.y : vp.y, TopLimit));
                view.ShowWorld(ToCanvas(arrowAt, size), ToCanvas(vp, size), RingSize(cam, b, size.y),
                    color, breath, PcTargetHighlightVisual.Ripple(clock, m.Kind), m.Fade * near, Mathf.Lerp(0.7f, 1f, near));
            }
            HideViews(used);
        }

        // 대상 bounds를 화면에 비춘 지름 (캔버스 px)
        float RingSize(Camera cam, Bounds b, float canvasHeight)
        {
            float radius = Mathf.Min(b.extents.magnitude, 1.5f);
            Vector3 c = cam.WorldToViewportPoint(b.center);
            Vector3 e = cam.WorldToViewportPoint(b.center + cam.transform.up * radius);
            float d = Mathf.Abs(e.y - c.y) * canvasHeight * 2f;
            return Mathf.Clamp(d * 1.15f, RingMin, RingMax);
        }

        static Vector2 ToCanvas(Vector2 viewport, Vector2 size) =>
            new Vector2((viewport.x - 0.5f) * size.x, (viewport.y - 0.5f) * size.y);

        // 조준점(호버 이름표) · 손(카드 넘기기 중)은 PcRig가 만듦 — 없으면 1초마다 다시 찾음
        void FindPcParts()
        {
            if ((crosshair != null && hand != null) || Time.unscaledTime < findPcAt) return;
            findPcAt = Time.unscaledTime + 1f;
            if (crosshair == null) crosshair = FindAnyObjectByType<PcCrosshair>();
            if (hand == null) hand = FindAnyObjectByType<PcHand>();
        }

        void HideViews(int from)
        {
            for (int i = from; i < views.Count; i++) views[i].Hide();
        }
    }
}
