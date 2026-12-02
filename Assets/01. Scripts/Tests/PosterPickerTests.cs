using System.Collections.Generic;
using CardShop.Logic;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>BUG-046 + 12-02 피드백 D: 1일차 무작위, 2일차부터 얻은 카드(높은 등급부터) 중심, 겹치지 않음</summary>
    public class PosterPickerTests
    {
        static List<PosterPicker.Candidate> Cards(params (string id, int rarity, bool owned)[] list)
        {
            var r = new List<PosterPicker.Candidate>();
            foreach (var c in list) r.Add(new PosterPicker.Candidate(c.id, c.rarity, c.owned));
            return r;
        }

        static List<PosterPicker.Candidate> Fifty(params string[] owned)
        {
            var r = new List<PosterPicker.Candidate>();
            for (int i = 0; i < 50; i++) r.Add(new PosterPicker.Candidate("C" + i, i % 5, System.Array.IndexOf(owned, "C" + i) >= 0));
            return r;
        }

        [Test]
        public void FillsEverySlot_WithoutDuplicates()
        {
            List<string> p = PosterPicker.Pick(Fifty(), 5, 1, new System.Random(1));
            Assert.AreEqual(5, p.Count);
            CollectionAssert.AllItemsAreUnique(p);
        }

        [Test]
        public void FromDayTwo_OwnedCardsFirst_HighestRarityFirst()
        {
            var cards = Cards(("A", 0, true), ("B", 4, true), ("C", 2, true), ("D", 4, false), ("E", 3, false));
            List<string> p = PosterPicker.Pick(cards, 2, 2, new System.Random(3));
            CollectionAssert.AreEqual(new[] { "B", "C" }, p);
        }

        [Test]
        public void FewOwned_RestIsRandomFromAll()
        {
            List<string> p = PosterPicker.Pick(Fifty("C7"), 5, 3, new System.Random(5));
            Assert.AreEqual("C7", p[0]);
            Assert.AreEqual(5, p.Count);
            CollectionAssert.AllItemsAreUnique(p);
        }

        [Test]
        public void DayOne_IgnoresOwnership()
        {
            // 1일차는 아무 카드나: 여러 번 뽑으면 얻은 카드가 아닌 것이 맨 앞에 오는 때가 있어야 함
            bool other = false;
            for (int seed = 0; seed < 20 && !other; seed++)
                other = PosterPicker.Pick(Fifty("C0", "C1"), 2, 1, new System.Random(seed))[0] != "C0";
            Assert.IsTrue(other);
        }

        [Test]
        public void MoreSlotsThanCards_ReturnsAllCards()
        {
            Assert.AreEqual(2, PosterPicker.Pick(Cards(("A", 0, false), ("B", 1, true)), 5, 2, new System.Random(0)).Count);
        }
    }
}
