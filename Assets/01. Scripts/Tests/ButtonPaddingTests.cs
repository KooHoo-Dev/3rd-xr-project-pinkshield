using CardShop.Interaction.Pc;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace CardShop.Tests
{
    /// <summary>BUG-078: 바인더 속성 탭처럼 붙은 버튼의 넓힌 클릭 판정이 서로 겹치지 않는지.</summary>
    public class ButtonPaddingTests
    {
        const float Pad = 10f;

        [Test]
        public void NoNeighbors_KeepsFullPadding()
        {
            Vector4 p = ButtonPadding.Compute(new Rect(0, 0, 100, 40), null, Pad);
            Assert.AreEqual(new Vector4(Pad, Pad, Pad, Pad), p);
        }

        [Test]
        public void StackedButtons_PaddingStopsAtHalfTheGap()
        {
            var self = new Rect(0, 100, 100, 40);
            var below = new Rect(0, 52, 100, 40);   // 틈 8
            var above = new Rect(0, 144, 100, 40);  // 틈 4
            Vector4 p = ButtonPadding.Compute(self, new[] { below, above }, Pad);
            Assert.AreEqual(4f, p.y, 1e-4f, "아래 = 틈 8의 절반");
            Assert.AreEqual(2f, p.w, 1e-4f, "위 = 틈 4의 절반");
            Assert.AreEqual(Pad, p.x, 1e-4f, "옆에 이웃 없음");
            Assert.AreEqual(Pad, p.z, 1e-4f);
        }

        [Test]
        public void PaddedAreasOfNeighbors_NeverOverlap()
        {
            var a = new Rect(0, 100, 100, 40);
            var c = new Rect(0, 54, 100, 40);       // 틈 6
            Vector4 pa = ButtonPadding.Compute(a, new[] { c }, Pad);
            Vector4 pc = ButtonPadding.Compute(c, new[] { a }, Pad);
            Assert.LessOrEqual(c.yMax + pc.w, a.yMin - pa.y + 1e-4f);
            var touching = new Rect(0, 60, 100, 40); // a와 맞닿음
            Assert.AreEqual(0f, ButtonPadding.Compute(touching, new[] { a }, Pad).w, 1e-4f, "맞닿은 쪽은 넓히지 않음");
        }

        [Test]
        public void SideBySide_UsesLeftRight_AndIgnoresUnrelatedRects()
        {
            var self = new Rect(0, 0, 50, 40);
            var right = new Rect(56, 0, 50, 40);     // 틈 6
            var farAbove = new Rect(0, 500, 50, 40); // 위 틈 460 → pad 그대로
            Vector4 p = ButtonPadding.Compute(self, new[] { right, farAbove }, Pad);
            Assert.AreEqual(3f, p.z, 1e-4f);
            Assert.AreEqual(Pad, p.w, 1e-4f);
            var diagonal = new Rect(52, 44, 50, 40); // 겹치는 열 · 행 없음
            Assert.AreEqual(Pad, ButtonPadding.Compute(self, new[] { diagonal }, Pad).z, 1e-4f);
        }

        // ---- ScreenPadFitter (12-04: 켜진 버튼이 바뀌면 다시 맞춤) ----

        static Button Btn(Transform parent, string name, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            Button b = go.GetComponent<Button>();
            b.targetGraphic = go.GetComponent<Image>();
            return b;
        }

        static Transform World()
        {
            var go = new GameObject("TestCanvas", typeof(Canvas));
            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace; // 크기 1 그대로
            return go.transform;
        }

        [Test]
        public void Fit_OverlapsNeverHappen_AndInactiveButtonStaysUnpadded()
        {
            Transform root = World();
            Button a = Btn(root, "A", 0, 100, 100, 40), b = Btn(root, "B", 0, 54, 100, 40); // 틈 6
            Button hidden = Btn(root, "H", 0, 8, 100, 40);
            hidden.gameObject.SetActive(false);
            var fit = new ScreenPadFitter();
            fit.Fit(new[] { root });
            Assert.AreEqual(Vector4.zero, hidden.targetGraphic.raycastPadding, "꺼진 버튼은 넓히지 않음");
            Vector4 pa = -a.targetGraphic.raycastPadding, pb = -b.targetGraphic.raycastPadding;
            Assert.LessOrEqual(pa.y + pb.w, 6f + 1e-3f, "서로 넓힌 자리가 겹치지 않음");
            Assert.AreEqual(3f, pa.y, 1e-3f);
            Object.DestroyImmediate(root.gameObject);
        }

        [Test]
        public void Refit_AfterNeighborAppears_ShrinksPaddingSoNothingOverlaps()
        {
            Transform root = World();
            Button a = Btn(root, "A", 0, 100, 100, 40);
            Button b = Btn(root, "B", 0, 54, 100, 40); // 틈 6, 처음에는 꺼져 있음 (판매 판 · 다른 페이지 칸)
            b.gameObject.SetActive(false);
            var fit = new ScreenPadFitter();
            fit.Fit(new[] { root });
            Assert.Greater(-a.targetGraphic.raycastPadding.y, 3f + 1e-3f, "이웃이 없으니 일단 넓게");
            b.gameObject.SetActive(true);
            fit.Fit(new[] { root }); // 레이아웃 바뀜 → 다시 맞춤
            Assert.AreEqual(3f, -a.targetGraphic.raycastPadding.y, 1e-3f);
            Assert.AreEqual(3f, -b.targetGraphic.raycastPadding.w, 1e-3f);
            Object.DestroyImmediate(root.gameObject);
        }

        [Test]
        public void Refit_IsRepeatable_AndRestoreGivesBackOriginal()
        {
            Transform root = World();
            Button a = Btn(root, "A", 0, 0, 100, 40);
            a.targetGraphic.raycastPadding = new Vector4(1, 2, 3, 4);
            var fit = new ScreenPadFitter();
            fit.Fit(new[] { root });
            Vector4 once = a.targetGraphic.raycastPadding;
            fit.Fit(new[] { root });
            Assert.AreEqual(once, a.targetGraphic.raycastPadding, "여러 번 맞춰도 넓힌 값 위에 쌓이지 않음");
            fit.Restore();
            Assert.AreEqual(new Vector4(1, 2, 3, 4), a.targetGraphic.raycastPadding);
            Object.DestroyImmediate(root.gameObject);
        }
    }
}
