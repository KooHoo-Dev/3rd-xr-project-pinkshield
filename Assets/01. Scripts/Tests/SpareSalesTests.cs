using CardShop.Cards;
using CardShop.Logic;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>여유분 정리 (PC 판매 화면의 안전한 일괄 처분, SpareSales). 매입가: 노말 0.2 · 레어 1 · 수퍼레어 5 · 유니크 25 · 레전더리 100.</summary>
    public class SpareSalesTests
    {
        Fixture f;
        GameSession s;
        SpareSales spare;

        [SetUp]
        public void SetUp()
        {
            f = new Fixture();
            s = new GameSession(0);
            spare = new SpareSales(f.Sales(null), f.Db);
        }

        [TearDown] public void TearDown() => f.Destroy();

        void Give(string id, int n) { for (int i = 0; i < n; i++) s.Collection.Add(id); }

        [Test]
        public void KeepsOneOfEachCard_AndSellsTheRest()
        {
            Give("W-R1", 3); // 레어 3장 → 여유분 2장 × 1
            Give("F-N1", 6); // 노말 6장 → 여유분 5장 × 0.2 = 1
            SpareQuote q = spare.Quote(s, CardRarity.Rare);
            Assert.AreEqual(7, q.Count);
            Assert.AreEqual(3, q.Total);

            Assert.AreEqual(SpareResult.Ok, spare.TrySell(s, CardRarity.Rare, out int count, out int total));
            Assert.AreEqual(7, count);
            Assert.AreEqual(3, total);
            Assert.AreEqual(3, s.Wallet.Money);
            Assert.AreEqual(1, s.Collection.CountOf("W-R1"));
            Assert.AreEqual(1, s.Collection.CountOf("F-N1"));
            Assert.IsTrue(s.Collection.IsDiscovered("W-R1"), "도감은 유지");
        }

        [Test]
        public void WorthZero_SellsNothing_UnlikeSellAll()
        {
            Give("F-N1", 4); // 여유분 3장 × 0.2 = 0.6 → 0원
            Assert.AreEqual(SpareResult.WorthZero, spare.TrySell(s, CardRarity.Rare, out int count, out int total));
            Assert.AreEqual(0, count);
            Assert.AreEqual(0, total);
            Assert.AreEqual(4, s.Collection.CountOf("F-N1"), "카드만 사라지는 일 없음");
            Assert.AreEqual(0, s.Wallet.Money);
        }

        [Test]
        public void OneOfEach_IsNothingToSell()
        {
            Give("F-N1", 1);
            Give("W-R1", 1);
            Assert.AreEqual(SpareResult.NothingToSell, spare.TrySell(s, CardRarity.Rare, out _, out _));
            Assert.AreEqual(1, s.Collection.CountOf("W-R1"));
        }

        [Test]
        public void HigherRarities_AreNotTouched()
        {
            Give("F-SR", 3); // 수퍼레어는 Rare 이하 정리에 안 들어감
            Give("W-R1", 2);
            Assert.AreEqual(SpareResult.Ok, spare.TrySell(s, CardRarity.Rare, out int count, out _));
            Assert.AreEqual(1, count);
            Assert.AreEqual(3, s.Collection.CountOf("F-SR"));
        }

        [Test]
        public void QuoteChangesNothing()
        {
            Give("W-R1", 5);
            spare.Quote(s, CardRarity.Legendary);
            Assert.AreEqual(5, s.Collection.CountOf("W-R1"));
            Assert.AreEqual(0, s.Wallet.Money);
        }
    }
}
