using CardShop.UI.Hud;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>BUG-076: 혼잣말 줄도 사장님 말풍선과 같은 보라 판 · 금 테 (손님 말풍선만 흰 판).</summary>
    public class SelfTalkStyleTests
    {
        [Test]
        public void SelfTalkBoxUsesBossPanel_NotWhite()
        {
            var root = new GameObject("canvas", typeof(RectTransform));
            try
            {
                HudBox box = PcBossLineStyle.NewBox(root.transform, "SelfTalk", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
                Assert.IsNotNull(box);
                Assert.AreNotEqual(Color.white, PcBossLineStyle.Fill, "흰 판이 아님");
                Assert.AreNotEqual(PcTalkStyle.Fill, PcBossLineStyle.Fill, "손님 흰 판과 다름");
                Assert.AreEqual("혼잣말", PcTalkStyle.Label(PcTalker.Self), "이름표는 그대로 혼잣말");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void ForDarkPanel_KeepsPlainTextAndNull()
        {
            Assert.AreEqual("안녕", PcBossLineStyle.ForDarkPanel("안녕"));
            Assert.IsNull(PcBossLineStyle.ForDarkPanel(null));
        }
    }
}
