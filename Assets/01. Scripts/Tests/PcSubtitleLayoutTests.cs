using CardShop.UI.Hud;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>
    /// BUG-076: 계산 자리에서 사장님 말풍선은 SLIME PAY 카드 아래, [Space] 결제 완료 판은 주문 쪽지 아래로 가서
    /// 둘이 겹치지 않고 화면 아래쪽(포스기 · 바코드 · 봉투)을 비우는지.
    /// </summary>
    public class PcSubtitleLayoutTests
    {
        const float StatusBottom = 122f;  // SLIME PAY 카드 아래 가장자리 (위 24 + 높이 98)
        const float SlipBottom = 245f;    // 주문 쪽지 세 줄 아래 가장자리 (위 112 + 높이 약 133)
        static readonly Vector2 BigLine = new Vector2(PcSubtitleLayout.CheckoutMaxWidth, 200f); // 다섯 줄쯤

        [Test]
        public void Normal_KeepsBottomCenterAndSize()
        {
            Assert.AreEqual(new Vector2(0.5f, 0f), PcSubtitleLayout.Anchor(false));
            Assert.AreEqual(new Vector2(0f, PcSubtitleLayout.Bottom), PcSubtitleLayout.LinePosition(false, 300f));
            Assert.AreEqual(PcBossLineStyle.FontSize, PcSubtitleLayout.FontSize(false));
            Assert.AreEqual(PcBossLineStyle.MaxWidth, PcSubtitleLayout.MaxWidth(false));
        }

        [Test]
        public void Checkout_LineSitsBelowPanelsAboveAndSmaller()
        {
            Assert.AreEqual(new Vector2(0f, 1f), PcSubtitleLayout.Anchor(true));
            Vector2 p = PcSubtitleLayout.LinePosition(true, StatusBottom);
            Assert.AreEqual(PcSubtitleLayout.CheckoutLeft, p.x);
            Assert.AreEqual(-(StatusBottom + PcSubtitleLayout.StackGap), p.y, 1e-4f);
            Assert.Less(PcSubtitleLayout.FontSize(true), PcBossLineStyle.FontSize);
            Assert.Less(PcSubtitleLayout.MaxWidth(true), PcBossLineStyle.MaxWidth);
        }

        [Test]
        public void BottomFromTop_TopLeftPanel()
        {
            Assert.AreEqual(122f, PcSubtitleLayout.BottomFromTop(new Vector2(32f, -24f), new Vector2(360f, 98f)), 1e-4f);
        }

        // 화면 비율 4:3 ~ 21:9 (세로 1080 기준 캔버스 가로)
        [TestCase(1440f)]
        [TestCase(1920f)]
        [TestCase(2560f)]
        public void Checkout_LineAndPayLabel_DoNotOverlap(float width)
        {
            var canvas = new Vector2(width, 1080f);
            Rect line = PcSubtitleLayout.CheckoutLineRect(canvas, StatusBottom, BigLine);
            Rect pay = PcSubtitleLayout.PayRect(canvas, SlipBottom);
            Assert.IsFalse(line.Overlaps(pay), $"가로 {width}: 말풍선 {line} · 결제 판 {pay}");
        }

        [TestCase(1440f)]
        [TestCase(1920f)]
        public void Checkout_KeepsCounterAreaClear(float width)
        {
            var canvas = new Vector2(width, 1080f);
            var counter = new Rect(0f, 0f, width, 420f);                    // 화면 아래쪽: 포스기 · 계산대 · 봉투
            var middle = new Rect(width * 0.4f, 0f, width * 0.2f, 1080f);  // 가운데 세로 띠: 손님 · 스캔 자리
            Rect line = PcSubtitleLayout.CheckoutLineRect(canvas, StatusBottom, BigLine);
            Rect pay = PcSubtitleLayout.PayRect(canvas, SlipBottom);
            Assert.IsFalse(line.Overlaps(counter), "말풍선이 계산대를 가림");
            Assert.IsFalse(pay.Overlaps(counter), "결제 판이 계산대를 가림");
            Assert.IsFalse(line.Overlaps(middle), "말풍선이 가운데를 가림");
            Assert.IsFalse(pay.Overlaps(middle), "결제 판이 가운데를 가림");
        }

        [Test]
        public void PayLabel_SitsJustBelowSlip()
        {
            Vector2 p = PcSubtitleLayout.PayPosition(SlipBottom);
            Assert.AreEqual(-PcSubtitleLayout.PayRight, p.x);
            Assert.AreEqual(-(SlipBottom + PcSubtitleLayout.PayGap), p.y, 1e-4f);
        }

        [Test]
        public void SelfTalk_StacksNextToLine_InBothModes()
        {
            Assert.AreEqual(PcSubtitleLayout.Bottom, PcSubtitleLayout.TalkPosition(false, false, 90f, 0f).y);
            Assert.AreEqual(PcSubtitleLayout.Bottom + 90f + PcSubtitleLayout.Gap, PcSubtitleLayout.TalkPosition(false, true, 90f, 0f).y);
            // 계산 자리: 말풍선 아래로 이어 붙음 (위에서 잰 거리가 커짐)
            float lineY = PcSubtitleLayout.LinePosition(true, StatusBottom).y;
            Assert.AreEqual(lineY, PcSubtitleLayout.TalkPosition(true, false, 90f, StatusBottom).y, 1e-4f);
            Assert.AreEqual(lineY - 90f - PcSubtitleLayout.Gap, PcSubtitleLayout.TalkPosition(true, true, 90f, StatusBottom).y, 1e-4f);
        }
    }
}
