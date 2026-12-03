using CardShop.Interaction.Pc;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>12-03 PC 계산 작업 자리: 끌기 판정 · 봉투 넓힌 담기 칸</summary>
    public class PcCheckoutRulesTests
    {
        [Test]
        public void IsDrag_BelowThresholdIsClick()
        {
            Assert.IsFalse(PcCheckoutRules.IsDrag(new Vector2(100f, 100f), new Vector2(105f, 103f)));
            Assert.IsTrue(PcCheckoutRules.IsDrag(new Vector2(100f, 100f), new Vector2(112f, 100f)));
        }

        [Test]
        public void InExpandedRect_AcceptsInsideAndNearOutside()
        {
            Vector2 min = new Vector2(100f, 100f), max = new Vector2(200f, 180f); // 짧은 변 80 → 40% = 32px 여유
            Assert.IsTrue(PcCheckoutRules.InExpandedRect(new Vector2(150f, 140f), min, max));
            Assert.IsTrue(PcCheckoutRules.InExpandedRect(new Vector2(75f, 140f), min, max), "왼쪽 25px 밖도 담김");
            Assert.IsFalse(PcCheckoutRules.InExpandedRect(new Vector2(60f, 140f), min, max), "40px 밖은 안 담김");
            Assert.IsFalse(PcCheckoutRules.InExpandedRect(new Vector2(150f, 300f), min, max));
        }
    }
}
