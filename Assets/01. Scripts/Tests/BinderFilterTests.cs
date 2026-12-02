using System.Collections.Generic;
using CardShop.Cards;
using CardShop.Logic;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>바인더 등급 필터 · 이름 검색 · 확장 정렬 · Empty State (PC UI, BinderFilter).</summary>
    public class BinderFilterTests
    {
        readonly List<CardData> cards = new List<CardData>();
        readonly HashSet<string> discovered = new HashSet<string>();
        readonly Dictionary<string, int> counts = new Dictionary<string, int>();

        [SetUp]
        public void SetUp()
        {
            // 도감순: F0(노말 불) F1(레전더리 불) W0(레어 물) W1(유니크 물) F2(레어 불)
            Add("F0", "꼬마 불꽃 슬라임", CardElement.Fire, CardRarity.Normal, 1, owned: 4);
            Add("F1", "마그마 군주 슬라임", CardElement.Fire, CardRarity.Legendary, 500, owned: 1);
            Add("W0", "물방울 슬라임", CardElement.Water, CardRarity.Rare, 5, owned: 2);
            Add("W1", "해일 수호자 슬라임", CardElement.Water, CardRarity.Unique, 100, owned: 0); // 못 모음
            Add("F2", "화염 뿔 슬라임", CardElement.Fire, CardRarity.Rare, 5, owned: 3);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (CardData c in cards) Object.DestroyImmediate(c);
            cards.Clear();
            discovered.Clear();
            counts.Clear();
        }

        void Add(string id, string name, CardElement element, CardRarity rarity, int price, int owned)
        {
            var c = ScriptableObject.CreateInstance<CardData>();
            c.id = id; c.displayName = name; c.element = element; c.rarity = rarity; c.basePrice = price; c.kind = CardKind.Slime;
            cards.Add(c);
            counts[id] = owned;
            if (owned > 0) discovered.Add(id);
        }

        bool Discovered(string id) => discovered.Contains(id);
        int CountOf(string id) => counts[id];

        List<string> Ids(BinderTab tab, BinderSortOrder order, BinderFilter filter = default) =>
            BinderSort.Ids(cards, tab, order, null, filter, Discovered, CountOf);

        [Test]
        public void DefaultFilter_ShowsEverything()
        {
            Assert.IsFalse(default(BinderFilter).IsActive);
            CollectionAssert.AreEqual(new[] { "F0", "F1", "W0", "W1", "F2" }, Ids(BinderTab.All, BinderSortOrder.Dex));
        }

        [Test]
        public void RarityFilter_KeepsOnlyThatRarity_IncludingUnownedSlots()
        {
            var rare = new BinderFilter(CardRarity.Rare, "");
            CollectionAssert.AreEqual(new[] { "W0", "F2" }, Ids(BinderTab.All, BinderSortOrder.Dex, rare));
            // 못 모은 유니크 칸("?")도 등급 필터에는 보임
            CollectionAssert.AreEqual(new[] { "W1" }, Ids(BinderTab.All, BinderSortOrder.Dex, new BinderFilter(CardRarity.Unique, "")));
        }

        [Test]
        public void Query_MatchesDiscoveredNamesOnly_CaseAndSpaceInsensitive()
        {
            CollectionAssert.AreEqual(new[] { "F0", "F1", "W0", "F2" }, Ids(BinderTab.All, BinderSortOrder.Dex, new BinderFilter(null, " 슬라임 ")));
            CollectionAssert.AreEqual(new[] { "W0" }, Ids(BinderTab.All, BinderSortOrder.Dex, new BinderFilter(null, "물방울")));
            // W1(해일 수호자)은 못 모았으므로 이름으로 찾아지지 않음 (이름이 새지 않게)
            Assert.IsEmpty(Ids(BinderTab.All, BinderSortOrder.Dex, new BinderFilter(null, "해일")));
        }

        [Test]
        public void TabRarityAndQuery_WorkTogether()
        {
            var f = new BinderFilter(CardRarity.Rare, "슬라임");
            CollectionAssert.AreEqual(new[] { "F2" }, Ids(BinderTab.Fire, BinderSortOrder.Dex, f));
        }

        [Test]
        public void PriceSort_HighestFirst_TiesByDex()
        {
            CollectionAssert.AreEqual(new[] { "F1", "W1", "W0", "F2", "F0" }, Ids(BinderTab.All, BinderSortOrder.Price));
        }

        [Test]
        public void CountSort_MostFirst_TiesByDex()
        {
            // 4 · 3 · 2 · 1 · 0
            CollectionAssert.AreEqual(new[] { "F0", "F2", "W0", "F1", "W1" }, Ids(BinderTab.All, BinderSortOrder.Count));
        }

        [Test]
        public void SortCycle_VrStaysTwoState_PcCyclesFour()
        {
            Assert.AreEqual(BinderSortOrder.Rarity, BinderSort.Next(BinderSortOrder.Dex));
            Assert.AreEqual(BinderSortOrder.Dex, BinderSort.Next(BinderSortOrder.Rarity));
            var seen = new List<BinderSortOrder> { BinderSortOrder.Dex };
            for (int i = 0; i < 4; i++) seen.Add(BinderSort.NextExtended(seen[seen.Count - 1]));
            CollectionAssert.AreEqual(new[] { BinderSortOrder.Dex, BinderSortOrder.Rarity, BinderSortOrder.Price, BinderSortOrder.Count, BinderSortOrder.Dex }, seen);
        }

        [Test]
        public void NextRarity_CyclesAllThenBackToNone()
        {
            CardRarity? r = null;
            var seen = new List<CardRarity?>();
            for (int i = 0; i < 6; i++) { r = BinderFilter.NextRarity(r); seen.Add(r); }
            Assert.AreEqual(CardRarity.Normal, seen[0]);
            Assert.AreEqual(CardRarity.Legendary, seen[4]);
            Assert.IsNull(seen[5]);
        }

        [Test]
        public void Cursor_ShowFilter_ResetsPage_CountsShown_AndResetClearsIt()
        {
            var cursor = new BinderCursor(cards, 2, null, Discovered, CountOf);
            cursor.ShowPage(2);
            Assert.AreEqual(2, cursor.Page);

            cursor.ShowFilter(new BinderFilter(CardRarity.Rare, ""));
            Assert.AreEqual(0, cursor.Page);
            Assert.AreEqual(2, cursor.ShownCount);
            Assert.AreEqual("W0", cursor.IdAt(0));

            cursor.ShowFilter(new BinderFilter(CardRarity.Legendary, "해일")); // 맞는 카드 없음
            Assert.AreEqual(0, cursor.ShownCount);
            Assert.AreEqual(1, cursor.PageCount, "빈 바인더도 1쪽");

            cursor.Reset();
            Assert.IsFalse(cursor.Filter.IsActive);
            Assert.AreEqual(5, cursor.ShownCount);
        }

        [Test]
        public void EmptyState_ExplainsWhy_OrIsNullWhenThereAreCards()
        {
            Assert.IsNull(BinderEmptyState.Message(default, BinderTab.All, 3));
            StringAssert.Contains("'해일'", BinderEmptyState.Message(new BinderFilter(null, "해일"), BinderTab.All, 0));
            string rare = BinderEmptyState.Message(new BinderFilter(CardRarity.Legendary, ""), BinderTab.Water, 0);
            StringAssert.Contains("물 속성", rare);
            StringAssert.Contains("레전더리", rare);
            Assert.IsNotNull(BinderEmptyState.Message(default, BinderTab.Fire, 0));
        }
    }
}
