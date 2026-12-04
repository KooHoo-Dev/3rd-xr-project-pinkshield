using CardShop.Cards;
using CardShop.Logic;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>비어 있던 구간(정산 · 카드 공개 · 바인더) 한마디 고르기 (12-04 대사 TSV 전환)</summary>
    public class LoopLineRulesTests
    {
        [Test]
        public void Settlement_SkipsDayOne_UsesWorkMood()
        {
            Assert.IsNull(LoopLineRules.SettlementKey(1, new DayLedger()), "1일차는 튜토리얼 settle-1");
            Assert.AreEqual("WorkRobbed", LoopLineRules.SettlementKey(2, new DayLedger { freePackStolen = true }));
            Assert.AreEqual("WorkBusy", LoopLineRules.SettlementKey(3, new DayLedger { customersServed = 9 }));
            Assert.IsNull(LoopLineRules.SettlementKey(3, null));
        }

        [Test]
        public void Reveal_OnlySpecialMoments()
        {
            Assert.AreEqual("GodPack", LoopLineRules.RevealKey((int)CardRarity.Unique, true, false, 0));
            Assert.AreEqual("Legendary", LoopLineRules.RevealKey((int)CardRarity.Rare, false, true, 0), "레전더리 확정 팩");
            Assert.AreEqual("Legendary", LoopLineRules.RevealKey((int)CardRarity.Legendary, false, false, 0));
            Assert.AreEqual("Unique", LoopLineRules.RevealKey((int)CardRarity.Unique, false, false, 0));
            Assert.AreEqual("SuperRare", LoopLineRules.RevealKey((int)CardRarity.SuperRare, false, false, 5));
            Assert.AreEqual("ManyNew", LoopLineRules.RevealKey((int)CardRarity.Rare, false, false, LoopLineRules.ManyNew));
            Assert.IsNull(LoopLineRules.RevealKey((int)CardRarity.Rare, false, false, 1), "평범한 팩엔 말 안 함");
            Assert.IsNull(LoopLineRules.RevealKey(-1, false, false, 0));
        }

        [Test]
        public void Binder_ByDay()
        {
            Assert.IsNull(LoopLineRules.BinderKey(1, 7, false, new DayLedger()), "1일차는 튜토리얼 home-binder");
            Assert.AreEqual("LastDay", LoopLineRules.BinderKey(7, 7, false, new DayLedger()));
            Assert.AreEqual("NoPacks", LoopLineRules.BinderKey(8, 7, true, new DayLedger()), "연장 근무엔 마지막 날 없음");
            Assert.AreEqual("New", LoopLineRules.BinderKey(3, 7, false, new DayLedger { packsOpened = 1, newCards = 2 }));
            Assert.AreEqual("Plain", LoopLineRules.BinderKey(3, 7, false, new DayLedger { packsOpened = 2 }));
        }
    }
}
