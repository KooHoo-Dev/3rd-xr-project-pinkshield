using CardShop.Cards;
using CardShop.Core;
using CardShop.Logic;
using CardShop.Tutorial;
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
        public void Settlement_BigSale_Endless()
        {
            var big = new DayLedger { customersServed = 5 };
            big.sales.Add(new DayLedger.Sale { net = EveningLines.BigSaleNet });
            Assert.AreEqual(LoopLineRules.BigSale, LoopLineRules.SettlementKey(3, big), "진열 카드로 크게 번 날");
            var small = new DayLedger { customersServed = 5 };
            small.sales.Add(new DayLedger.Sale { net = EveningLines.BigSaleNet - 1 });
            Assert.AreNotEqual(LoopLineRules.BigSale, LoopLineRules.SettlementKey(3, small));

            var robbedBig = new DayLedger { freePackStolen = true };
            robbedBig.sales.Add(new DayLedger.Sale { net = 999 });
            Assert.AreEqual("WorkRobbed", LoopLineRules.SettlementKey(3, robbedBig), "도둑 일이 먼저");

            Assert.AreEqual(LoopLineRules.EndlessDay, LoopLineRules.SettlementKey(9, new DayLedger { customersServed = 5 }, true), "연장 근무의 무난한 날");
            Assert.AreEqual("WorkMessy", LoopLineRules.SettlementKey(9, new DayLedger { cleanupsMissed = 1 }, true), "연장 근무라도 못 치운 날은 그 말");
            Assert.AreEqual(LoopLineRules.BigSale, LoopLineRules.SettlementKey(9, big, true), "연장 근무라도 대박 판매가 먼저");
        }

        [Test]
        public void EndlessMemo_RotatesByDay_NullWhenMissing()
        {
            DialogueTable t = DialogueTable.Parse("boss\tmemo\tendless\tA\nboss\tmemo\tendless\tB\n");
            Assert.AreNotEqual(TutorialTsv.EndlessMemo(t, 8), TutorialTsv.EndlessMemo(t, 9), "날마다 돌아가며");
            Assert.AreEqual(TutorialTsv.EndlessMemo(t, 8), TutorialTsv.EndlessMemo(t, 10));
            Assert.IsNull(TutorialTsv.EndlessMemo(DialogueTable.Empty, 8), "없으면 메모 안 붙임");
            Assert.IsNull(TutorialTsv.EndlessMemo(null, 8));
        }

        [Test]
        public void ShopRemark_Priority_AndPopular()
        {
            Assert.AreEqual(ShopRemarkRules.EmptyShelf, ShopRemarkRules.BrowseKey(true, 2, true), "빈 팩 선반이 먼저");
            Assert.AreEqual(ShopRemarkRules.Messy, ShopRemarkRules.BrowseKey(false, 1, true));
            Assert.AreEqual(ShopRemarkRules.Popular, ShopRemarkRules.BrowseKey(false, 0, true));
            Assert.IsNull(ShopRemarkRules.BrowseKey(false, 0, false), "할 이야기 없으면 평소 구경 대사");

            Assert.IsTrue(ShopRemarkRules.PopularOnDisplay(new[] { CardElement.Fire, CardElement.Water }, CardElement.Water));
            Assert.IsFalse(ShopRemarkRules.PopularOnDisplay(new[] { CardElement.Fire }, CardElement.Water));
            Assert.IsFalse(ShopRemarkRules.PopularOnDisplay(new[] { CardElement.None }, CardElement.None), "인기 속성 없는 날");
            Assert.IsFalse(ShopRemarkRules.PopularOnDisplay(null, CardElement.Water));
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
