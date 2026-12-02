using System.Collections.Generic;
using CardShop.Cards;
using CardShop.Logic;
using CardShop.Presentation;
using Core.Pure.Events;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CardShop.Tests.Refactor
{
    /// <summary>
    /// 리팩토링 Step 2: 바인더 필터 · 정렬 · 커서 경계, 팩 자르기(TearCut), 카드 풀(RevealPool · 프레임워크 ObjectPool),
    /// 결과판(PackResultPanel) 비활성 안전성, 팩 개봉 · 도감 이벤트. 랜덤은 고정 시드(SystemRandomSource(1)), 시간은 손으로 넣는 값입니다.
    /// </summary>
    public class Step2_CardBinderTests
    {
        readonly List<Object> made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in made) if (o != null) Object.DestroyImmediate(o);
            made.Clear();
        }

        CardData Card(string id, CardRarity rarity, CardElement element = CardElement.Fire, int price = 10, string name = null)
        {
            var c = ScriptableObject.CreateInstance<CardData>();
            c.id = id;
            c.rarity = rarity;
            c.element = element;
            c.basePrice = price;
            c.displayName = name ?? id;
            made.Add(c);
            return c;
        }

        List<CardData> SmallDex() => new List<CardData>
        {
            Card("A", CardRarity.Rare, price: 30, name: "불꽃 슬라임"),
            Card("B", CardRarity.Normal, price: 10),
            Card("C", CardRarity.Rare, price: 30),   // A와 등급 · 값이 같음 (동점)
            Card("D", CardRarity.SuperRare, price: 50),
            Card("E", CardRarity.Normal, price: 10), // B와 동점
        };

        // ------------------------------------------------------------------ 바인더 필터 · 정렬 · 커서

        [Test]
        public void Filter_NoMatch_GivesEmptySafeLayoutAndCursor()
        {
            var cursor = new BinderCursor(SmallDex(), 4);
            cursor.ShowFilter(new BinderFilter(CardRarity.Legendary, null)); // 레전더리 없음
            Assert.AreEqual(0, cursor.ShownCount);
            Assert.AreEqual(1, cursor.PageCount, "빈 목록도 1쪽 (0쪽 나누기 없음)");
            Assert.AreEqual(0, cursor.Page);
            for (int slot = 0; slot < 4; slot++) Assert.IsNull(cursor.IdAt(slot));
            Assert.IsFalse(cursor.HasPrevious);
            Assert.IsFalse(cursor.HasNext);
            cursor.ShowPage(5);
            Assert.AreEqual(0, cursor.Page);
            cursor.ShowPage(-3);
            Assert.AreEqual(0, cursor.Page);
            Assert.AreEqual(-1, cursor.SlotOf("A"));
            Assert.IsFalse(string.IsNullOrEmpty(BinderEmptyState.Message(cursor.Filter, cursor.Tab, cursor.ShownCount)));

            cursor.ShowFilter(new BinderFilter(null, "없는 이름"));
            Assert.AreEqual(0, cursor.ShownCount, "이름 검색 0건");
        }

        [Test]
        public void Sort_Ties_AreBrokenByDexOrder_AndRepeatable()
        {
            List<CardData> dex = SmallDex();
            List<string> byRarity = BinderSort.Ids(dex, BinderTab.All, BinderSortOrder.Rarity);
            CollectionAssert.AreEqual(new[] { "D", "A", "C", "B", "E" }, byRarity, "같은 등급은 도감순");
            CollectionAssert.AreEqual(byRarity, BinderSort.Ids(dex, BinderTab.All, BinderSortOrder.Rarity), "몇 번을 해도 같음");

            CollectionAssert.AreEqual(new[] { "D", "A", "C", "B", "E" }, BinderSort.Ids(dex, BinderTab.All, BinderSortOrder.Price));

            var counts = new Dictionary<string, int> { ["A"] = 2, ["B"] = 2, ["C"] = 1, ["D"] = 0, ["E"] = 2 };
            CollectionAssert.AreEqual(new[] { "A", "B", "E", "C", "D" },
                BinderSort.Ids(dex, BinderTab.All, BinderSortOrder.Count, countOf: id => counts[id]));
        }

        [Test]
        public void Cursor_ClampsAtFirstAndLastPage()
        {
            var cursor = new BinderCursor(SmallDex(), 2); // 5장 / 2칸 = 3쪽
            Assert.AreEqual(3, cursor.PageCount);
            Assert.IsFalse(cursor.HasPrevious, "첫 쪽");
            cursor.ShowPage(cursor.Page - 1);
            Assert.AreEqual(0, cursor.Page, "첫 쪽에서 앞으로 가도 그대로 (넘어가 돌지 않음)");

            cursor.ShowPage(2);
            Assert.IsFalse(cursor.HasNext, "마지막 쪽");
            Assert.AreEqual("E", cursor.IdAt(0));
            Assert.IsNull(cursor.IdAt(1), "마지막 쪽 남는 칸은 빈 칸");
            cursor.ShowPage(cursor.Page + 1);
            Assert.AreEqual(2, cursor.Page);
        }

        [Test]
        public void SortAndRarityChips_CycleBackToStart()
        {
            BinderSortOrder order = BinderSortOrder.Dex;
            for (int i = 0; i < 4; i++) order = BinderSort.NextExtended(order);
            Assert.AreEqual(BinderSortOrder.Dex, order, "PC 정렬 4가지를 돌아 처음으로");
            Assert.AreEqual(BinderSortOrder.Dex, BinderSort.Next(BinderSort.Next(BinderSortOrder.Dex)), "VR 정렬 2가지");

            CardRarity? chip = null;
            int steps = 0;
            do { chip = BinderFilter.NextRarity(chip); steps++; } while (chip.HasValue && steps < 20);
            Assert.AreEqual(BinderFilter.Rarities.Length + 1, steps, "등급 칩: 전체 → 각 등급 → 전체");
        }

        // ------------------------------------------------------------------ 팩 자르기 (TearCut)

        [Test]
        public void TearCut_VrStroke_ProgressStaysInZeroToOne()
        {
            var cut = new TearCut(0.1f, 0.7f);
            Assert.AreEqual(0f, cut.Progress);
            Assert.IsFalse(cut.HasCut);
            cut.Stroke(-0.03f);
            Assert.AreEqual(0f, cut.Progress, "한 점은 아직 0");
            cut.Stroke(0.02f);
            Assert.AreEqual(0.5f, cut.Progress, 1e-4f);
            Assert.IsFalse(cut.Ready);
            cut.Stroke(5f); // 팩 밖은 끝에 맞춤
            cut.Stroke(-5f);
            Assert.AreEqual(1f, cut.Progress, 1e-4f, "1을 넘지 않음");
            Assert.IsTrue(cut.Ready);
            cut.Reset();
            Assert.AreEqual(0f, cut.Progress);
            Assert.IsFalse(cut.HasCut);
        }

        [Test]
        public void TearCut_VrTicks_OncePerTenPercent()
        {
            var cut = new TearCut(1f, 0.9f);
            cut.Stroke(-0.5f);
            int ticks = 0;
            for (int i = 1; i <= 16; i++)
            {
                cut.Stroke(-0.5f + i * 0.03125f); // 1/32씩 (실수 오차 없는 값)
                if (cut.TakeTick()) ticks++;
            }
            Assert.AreEqual(5, ticks, "0 → 50%: 10% 눈금 5번");
            Assert.IsFalse(cut.TakeTick(), "같은 눈금에서 두 번 울리지 않음");
        }

        [Test]
        public void TearCut_PcHold_CutsRewindsAndWaitsForRelease()
        {
            var cut = new TearCut(0.1f, 0.7f);
            Assert.IsFalse(cut.Hold(true, 0.4f, 0.8f, 0.25f));
            Assert.AreEqual(0.5f, cut.HoldProgress, 1e-4f);
            Assert.AreEqual(0.5f, cut.Progress, 1e-4f, "선 길이도 같은 비율");

            Assert.IsFalse(cut.Hold(true, 0f, 0.8f, 0.25f), "일시정지(dt 0)면 그대로");
            Assert.AreEqual(0.5f, cut.HoldProgress, 1e-4f);

            cut.Hold(false, 0.1f, 0.8f, 0.25f); // 떼면 되감김: 0.1 / 0.25 = 0.4
            Assert.AreEqual(0.1f, cut.HoldProgress, 1e-4f);
            cut.Hold(false, 1f, 0.8f, 0.25f);
            Assert.AreEqual(0f, cut.HoldProgress);
            Assert.IsFalse(cut.HasCut, "다 되감기면 선도 지움");

            Assert.IsTrue(cut.Hold(true, 1f, 0.8f, 0.25f), "끝까지 자르면 개봉 요청");
            Assert.AreEqual(0f, cut.HoldProgress);
            Assert.IsFalse(cut.Hold(true, 1f, 0.8f, 0.25f), "거부된 뒤 계속 누르고 있으면 다시 자르지 않음");
            Assert.AreEqual(0f, cut.HoldProgress);
            cut.Hold(false, 0.01f, 0.8f, 0.25f);
            Assert.IsTrue(cut.Hold(true, 1f, 0.8f, 0.25f), "한 번 뗀 뒤에는 다시 됨");
        }

        [Test]
        public void TearCut_Begin_ClearsWaitingForRelease()
        {
            var cut = new TearCut(0.1f, 0.7f);
            cut.Hold(true, 1f, 0.8f, 0.25f);
            cut.Begin(); // 팩을 내려놓았다 다시 듦
            Assert.IsFalse(cut.Hold(true, 0.4f, 0.8f, 0.25f));
            Assert.AreEqual(0.5f, cut.HoldProgress, 1e-4f, "기다림 없이 바로 자름");
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new TearCut(0f, 0.7f));
        }

        // ------------------------------------------------------------------ 카드 풀 (RevealPool)

        sealed class FakeCard
        {
            public bool Hidden;
        }

        [Test]
        public void Pool_TenPacksInARow_BorrowAndReturnBalance()
        {
            var pool = new RevealPool<FakeCard>(() => new FakeCard(), c => c.Hidden = true);
            for (int pack = 0; pack < 10; pack++)
            {
                for (int i = 0; i < 5; i++) pool.Take().Hidden = false;
                Assert.AreEqual(5, pool.TakenCount);
                pool.RecycleAll();
                Assert.AreEqual(0, pool.TakenCount, $"{pack + 1}번째 팩 뒤 빌려 간 것 없음");
            }
            Assert.AreEqual(5, pool.CreatedCount, "10팩을 열어도 5장만 만듦");
            Assert.AreEqual(5, pool.IdleCount);
            Assert.AreEqual(0, pool.ShownCount);
        }

        [Test]
        public void Pool_DetachThenRest_AndDoubleReturnIsIgnored()
        {
            var pool = new RevealPool<FakeCard>(() => new FakeCard(), c => c.Hidden = true);
            FakeCard flying = pool.Take();
            FakeCard staying = pool.Take();
            pool.Detach(flying); // 보관함으로 날아가는 중
            pool.RecycleAll(c => c == staying);
            Assert.AreEqual(2, pool.TakenCount, "날아가는 카드 · 남긴 카드는 아직 빌린 상태");
            Assert.AreEqual(1, pool.ShownCount);

            Assert.IsTrue(pool.Rest(flying));
            Assert.IsTrue(flying.Hidden);
            Assert.IsFalse(pool.Rest(flying), "두 번 반납은 무시");
            Assert.AreEqual(1, pool.IdleCount, "쉬는 목록에 두 번 들어가지 않음");
            Assert.IsFalse(pool.Rest(new FakeCard()), "남의 것은 받지 않음");
            Assert.IsFalse(pool.Rest(null));

            pool.AddSpare();
            Assert.AreEqual(3, pool.CreatedCount);
            Assert.AreEqual(2, pool.IdleCount);
        }

        // ------------------------------------------------------------------ 결과판 (PackResultPanel)

        PackResult Pack(params CardData[] cards) =>
            new PackResult { Cards = cards, IsNew = new bool[cards.Length], Special = SpecialPackType.None };

        [Test]
        public void ResultPanel_ShowUnderInactiveParent_DoesNotStartCoroutine()
        {
            var parent = new GameObject("RevealerOff");
            made.Add(parent);
            parent.SetActive(false); // 처음 열 때 부모가 꺼져 있던 경우 (12-02 오류 상황)
            PackResultPanel panel = PackResultPanel.Create(parent.transform, null);

            panel.ShowText("테스트", Vector3.zero, Quaternion.identity, 0.2f, 0.2f);
            Assert.IsTrue(panel.IsShown, "판 자체는 켜짐");
            Assert.AreEqual(Vector3.one, panel.transform.localScale, "연출 없이 바로 원래 크기");

            panel.Show(Pack(Card("A", CardRarity.Rare), Card("B", CardRarity.Normal)), null, Vector3.zero, Quaternion.identity, 0.2f, 0.2f);
            Assert.IsTrue(panel.IsShown);
            LogAssert.NoUnexpectedReceived(); // "Coroutine couldn't be started" 오류가 없어야 함

            panel.Hide();
            panel.Hide(); // 두 번 닫아도 안전
            Assert.IsFalse(panel.IsShown);
        }

        [Test]
        public void ResultPanel_Show_TurnsPanelOnBeforeCards()
        {
            var parent = new GameObject("RevealerOn");
            made.Add(parent);
            PackResultPanel panel = PackResultPanel.Create(parent.transform, null);
            Assert.IsFalse(panel.IsShown, "처음에는 꺼진 채 만들어짐");

            panel.Show(Pack(Card("A", CardRarity.Rare)), null, new Vector3(1f, 2f, 3f), Quaternion.identity, 0.2f, 0.2f);
            Assert.IsTrue(panel.IsShown);
            Assert.AreEqual(new Vector3(1f, 2f, 3f), panel.transform.position, "Place()가 먼저 자리를 잡음");
            LogAssert.NoUnexpectedReceived();
        }

        // ------------------------------------------------------------------ 카드 획득 · 도감 이벤트

        sealed class PackWorld
        {
            public EconomyConfig Economy;
            public PackOddsConfig Odds;
            public CardDatabase Db;
            public GameSession Session;
            public EventBus Bus = new EventBus();
            public PackOpeningService Service;
            public ShopEconomy ShopEconomy;
            public readonly List<PackOpened> Opened = new List<PackOpened>();
            public readonly List<EconomyTransaction> Paid = new List<EconomyTransaction>();
            public readonly List<CollectionChanged> Changed = new List<CollectionChanged>();
        }

        PackWorld World(int money)
        {
            var w = new PackWorld
            {
                Economy = ScriptableObject.CreateInstance<EconomyConfig>(),
                Odds = ScriptableObject.CreateInstance<PackOddsConfig>(),
                Db = ScriptableObject.CreateInstance<CardDatabase>(),
            };
            made.Add(w.Economy);
            made.Add(w.Odds);
            made.Add(w.Db);
            for (int r = 0; r < CardEnumUtil.RarityCount; r++) w.Db.cards.Add(Card($"T-{r}", (CardRarity)r, price: (r + 1) * 10));
            w.Db.InvalidateCache();
            w.Session = new GameSession(money);
            w.Service = new PackOpeningService(() => w.Session, new PackRoller(w.Odds, w.Db, new SystemRandomSource(1)), w.Economy, w.Bus);
            w.ShopEconomy = new ShopEconomy(w.Bus);
            w.ShopEconomy.Bind(w.Session);
            w.Bus.Subscribe<PackOpened>(w.Opened.Add);
            w.Bus.Subscribe<EconomyTransaction>(w.Paid.Add);
            w.Bus.Subscribe<CollectionChanged>(w.Changed.Add);
            return w;
        }

        [Test]
        public void PaidPack_PublishesPackOpened_Purchase_AndCollectionChanges()
        {
            PackWorld w = World(1000);
            Assert.IsTrue(w.Service.TryOpenSingle(PackClue.None, false, out PackResult result, out _));

            Assert.AreEqual(1, w.Opened.Count);
            Assert.AreSame(result, w.Opened[0].Result);
            Assert.AreEqual(PackSource.Paid, w.Opened[0].Source);
            int expectedNew = 0;
            foreach (bool n in result.IsNew) if (n) expectedNew++;
            Assert.AreEqual(expectedNew, w.Opened[0].NewCards);
            Assert.Greater(w.Opened[0].NewCards, 0, "첫 팩이라 새 카드가 있음 (도감 갱신)");
            Assert.AreEqual(result.Cards.Length, w.Changed.Count, "카드 한 장마다 장수 변화 알림");

            Assert.AreEqual(1, w.Paid.Count);
            Assert.AreEqual(EconomyAction.PackPurchase, w.Paid[0].Action);
            Assert.AreEqual(-w.Economy.packPrice, w.Paid[0].Amount);
        }

        [Test]
        public void PoorPack_PublishesFailureOnly_AndGiftCostsNothing()
        {
            PackWorld w = World(0);
            Assert.IsFalse(w.Service.TryOpenSingle(PackClue.None, false, out _, out OpenFailReason fail));
            Assert.AreEqual(OpenFailReason.NotEnoughMoney, fail);
            Assert.AreEqual(0, w.Opened.Count);
            Assert.AreEqual(0, w.Changed.Count);
            Assert.IsFalse(w.Paid[0].Succeeded);

            w.Paid.Clear();
            Assert.IsTrue(w.Service.TryOpenSingle(PackClue.None, true, out _, out _), "선물 팩은 돈 없이");
            Assert.AreEqual(PackSource.Gift, w.Opened[0].Source);
            Assert.AreEqual(0, w.Paid.Count, "돈이 안 들어 거래 알림 없음");
        }

        [Test]
        public void Box_PublishesOnePackOpenedPerPack_AndOnePurchase()
        {
            PackWorld w = World(100000);
            Assert.IsTrue(w.Service.TryOpenBox(out PackResult[] packs, out _));
            Assert.AreEqual(w.Economy.packsPerBox, packs.Length);
            Assert.AreEqual(packs.Length, w.Opened.Count);
            foreach (PackOpened e in w.Opened) Assert.AreEqual(PackSource.Box, e.Source);
            Assert.AreEqual(1, w.Paid.Count);
            Assert.AreEqual(EconomyAction.BoxPurchase, w.Paid[0].Action);
            Assert.AreEqual(-w.Economy.boxPrice, w.Paid[0].Amount);
        }

        [Test]
        public void SameSeed_OpensSamePacks()
        {
            PackWorld a = World(1000), b = World(1000);
            a.Service.TryOpenSingle(PackClue.None, false, out PackResult ra, out _);
            b.Service.TryOpenSingle(PackClue.None, false, out PackResult rb, out _);
            Assert.AreEqual(ra.Cards.Length, rb.Cards.Length);
            for (int i = 0; i < ra.Cards.Length; i++) Assert.AreEqual(ra.Cards[i].id, rb.Cards[i].id, "고정 시드면 결정적");
        }

        [Test]
        public void NewSession_RebindsCollectionEvents_WithoutDoubling()
        {
            PackWorld w = World(1000);
            GameSession old = w.Session;
            w.Session = new GameSession(1000);
            w.ShopEconomy.Bind(w.Session);
            w.Changed.Clear();

            old.Collection.Add("T-0");
            Assert.AreEqual(0, w.Changed.Count, "예전 세션의 카드는 알리지 않음");
            w.Session.Collection.Add("T-0");
            Assert.AreEqual(1, w.Changed.Count);
            Assert.AreEqual("T-0", w.Changed[0].CardId);
        }
    }
}
