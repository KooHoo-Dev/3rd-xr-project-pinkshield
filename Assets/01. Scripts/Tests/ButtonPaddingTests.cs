using CardShop.Interaction.Pc;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>BUG-077: 바인더 속성 탭처럼 붙은 버튼의 넓힌 클릭 판정이 서로 겹치지 않는지.</summary>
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
    }
}
