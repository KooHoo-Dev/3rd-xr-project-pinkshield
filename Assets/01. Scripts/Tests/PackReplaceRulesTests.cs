using CardShop.Interaction;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>BUG-064: 개봉 연출 중에는 새 팩을 올리지 않고, 뜯긴 팩은 늦어도 안전 시간 뒤에 지움</summary>
    public class PackReplaceRulesTests
    {
        [Test]
        public void OffersNext_OnlyWhenAllowedHasLeftAndRevealIdle()
        {
            Assert.IsTrue(PackReplaceRules.ShouldOfferNext(true, 1, false));
            Assert.IsFalse(PackReplaceRules.ShouldOfferNext(true, 1, true), "연출 중에는 올리지 않음");
            Assert.IsFalse(PackReplaceRules.ShouldOfferNext(true, 0, false), "몫이 없음");
            Assert.IsFalse(PackReplaceRules.ShouldOfferNext(false, 2, false), "퇴근 후가 아님");
        }

        [Test]
        public void SafetySeconds_IsEffectPlusMargin_AndNeverNegative()
        {
            Assert.AreEqual(0.85f + PackReplaceRules.SafetyMargin, PackReplaceRules.SafetySeconds(0.85f), 1e-4f);
            Assert.AreEqual(PackReplaceRules.SafetyMargin, PackReplaceRules.SafetySeconds(-3f), 1e-4f);
            Assert.Greater(PackReplaceRules.SafetySeconds(0.85f), 0.85f, "연출보다 늦게 지움 (연출을 자르지 않음)");
        }
    }
}
