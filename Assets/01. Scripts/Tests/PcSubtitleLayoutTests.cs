using CardShop.UI.Hud;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>BUG-076: 계산 자리에서 사장님 말풍선 · [Space] 결제 완료 판이 겹치지 않고 화면 가운데 아래(스캔 자리)를 비우는지.</summary>
    public class PcSubtitleLayoutTests
    {
        [Test]
        public void Normal_KeepsBottomCenterAndSize()
        {
            Assert.AreEqual(new Vector2(0.5f, 0f), PcSubtitleLayout.Anchor(false));
            Assert.AreEqual(new Vector2(0f, PcSubtitleLayout.Bottom), PcSubtitleLayout.LinePosition(false));
            Assert.AreEqual(PcBossLineStyle.FontSize, PcSubtitleLayout.FontSize(false));
            Assert.AreEqual(PcBossLineStyle.MaxWidth, PcSubtitleLayout.MaxWidth(false));
        }

        [Test]
        public void Checkout_LineGoesBottomLeftAndSmaller()
        {
            Assert.AreEqual(Vector2.zero, PcSubtitleLayout.Anchor(true));
            Assert.Less(PcSubtitleLayout.FontSize(true), PcBossLineStyle.FontSize);
            Assert.Less(PcSubtitleLayout.MaxWidth(true), PcBossLineStyle.MaxWidth);
        }

        // 화면 비율 4:3 ~ 21:9 (세로 1080 기준 캔버스 가로), 말풍선 최대 폭 · 네 줄 높이에서도
        [TestCase(1440f)]
        [TestCase(1920f)]
        [TestCase(2560f)]
        public void Checkout_LineAndPayLabel_DoNotOverlap(float canvasWidth)
        {
            Rect line = PcSubtitleLayout.CheckoutLineRect(new Vector2(PcSubtitleLayout.CheckoutMaxWidth, 200f));
            Rect pay = PcSubtitleLayout.PayRect(canvasWidth);
            Assert.IsFalse(line.Overlaps(pay), $"가로 {canvasWidth}: 말풍선 {line} · 결제 판 {pay}");
        }

        [TestCase(1440f)]
        [TestCase(1920f)]
        public void Checkout_KeepsCenterStripClear(float canvasWidth)
        {
            // 화면 가운데 아래 (가로 가운데 1/5) = 계산대 · 바코드 · 봉투가 보이는 자리
            var center = new Rect(canvasWidth * 0.4f, 0f, canvasWidth * 0.2f, 400f);
            Rect line = PcSubtitleLayout.CheckoutLineRect(new Vector2(PcSubtitleLayout.CheckoutMaxWidth, 200f));
            Assert.IsFalse(line.Overlaps(center), "말풍선이 가운데를 가림");
            Assert.IsFalse(PcSubtitleLayout.PayRect(canvasWidth).Overlaps(center), "결제 판이 가운데를 가림");
        }

        [Test]
        public void SelfTalk_StacksAboveLine_InBothModes()
        {
            foreach (bool checkout in new[] { false, true })
            {
                Vector2 alone = PcSubtitleLayout.TalkPosition(checkout, false, 90f);
                Vector2 above = PcSubtitleLayout.TalkPosition(checkout, true, 90f);
                Assert.AreEqual(PcSubtitleLayout.Bottom, alone.y);
                Assert.AreEqual(PcSubtitleLayout.Bottom + 90f + PcSubtitleLayout.Gap, above.y);
                Assert.AreEqual(PcSubtitleLayout.LinePosition(checkout).x, above.x, "같은 줄 정렬");
            }
        }
    }
}
