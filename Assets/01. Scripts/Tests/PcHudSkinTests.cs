using CardShop.UI;
using CardShop.UI.Hud;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>12-03 UI 개편 ④: 시안 톤 — 돈 증감 글 · 스티커 색</summary>
    public class PcHudSkinTests
    {
        [Test]
        public void MoneyPop_SignedText()
        {
            Assert.AreEqual("+$12", PcMoneyPop.Text(12));
            Assert.AreEqual("−$5", PcMoneyPop.Text(-5));
            Assert.IsNull(PcMoneyPop.Text(0), "안 바뀌면 띄우지 않음");
            Assert.AreEqual("+$1,200", PcMoneyPop.Text(1200));
        }

        [Test]
        public void Sticky_IsLightSmallNote_InkReadable()
        {
            // 스티커는 작은 밝은 쪽지 (큰 판은 어두운 중간톤 규칙 밖), 글자는 진한 잉크
            Assert.Greater(UiTheme.Sticky.r + UiTheme.Sticky.g, 1.8f);
            Assert.Less(UiTheme.Ink.r + UiTheme.Ink.g + UiTheme.Ink.b, 0.8f);
        }
    }
}
