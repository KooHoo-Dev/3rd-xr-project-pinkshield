using System;
using System.Collections.Generic;
using CardShop.Cards;
using CardShop.Core;
using CardShop.Interaction.Pc;
using CardShop.Logic;
using Core.Pure.Events;
using Core.Pure.Persistence;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CardShop.Tests.Refactor
{
    /// <summary>
    /// 리팩토링 Step 1: 가게 경제(ShopEconomy) · 영업 루프(PhaseRouter · BusinessClock · ShopClockFace) · 저장본 · 이벤트 버스.
    /// 업그레이드 값은 UpgradeCatalog 기본값: 진열장 2단계 40 · 바인더 2단계 80. 매입가: 노말 0.2 · 레어 1.
    /// 시간은 모두 손으로 넣는 deltaTime이라 결정적입니다 (랜덤 없음).
    /// </summary>
    public class Step1_EconomyTests
    {
        UpgradeCatalog catalog;
        UpgradeRules rules;
        Fixture fixture;
        EventBus bus;
        ShopEconomy economy;
        GameSession s;
        readonly List<MoneyChanged> moneyEvents = new List<MoneyChanged>();
        readonly List<EconomyTransaction> transactions = new List<EconomyTransaction>();

        [SetUp]
        public void SetUp()
        {
            catalog = ScriptableObject.CreateInstance<UpgradeCatalog>();
            rules = new UpgradeRules(catalog);
            fixture = new Fixture();
            bus = new EventBus();
            economy = new ShopEconomy(bus);
            moneyEvents.Clear();
            transactions.Clear();
            bus.Subscribe<MoneyChanged>(moneyEvents.Add);
            bus.Subscribe<EconomyTransaction>(transactions.Add);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(catalog);
            fixture.Destroy();
        }

        GameSession Start(int money)
        {
            s = new GameSession(money);
            economy.Bind(s);
            moneyEvents.Clear(); // Bind가 보낸 SessionReset은 빼고 시작
            return s;
        }

        void Give(string id, int n) { for (int i = 0; i < n; i++) s.Collection.Add(id); }

        // ------------------------------------------------------------------ 골드 잔액 경계

        [Test]
        public void BuyUpgrade_ExactMoney_SucceedsAndLeavesZero()
        {
            Start(40);
            Assert.AreEqual(BuyResult.Ok, economy.BuyUpgrade(rules, UpgradeKind.Showcase, out int price));
            Assert.AreEqual(40, price);
            Assert.AreEqual(0, s.Wallet.Money);
            Assert.AreEqual(UpgradeStatus.Arrived, s.Upgrades.StatusOf(UpgradeKind.Showcase));
            Assert.AreEqual(40, s.Upgrades.Spent);
            Assert.AreEqual(1, moneyEvents.Count);
            Assert.AreEqual(-40, moneyEvents[0].Delta);
            Assert.AreEqual(1, transactions.Count);
            Assert.IsTrue(transactions[0].Succeeded);
            Assert.AreEqual(-40, transactions[0].Amount);
        }

        [Test]
        public void BuyUpgrade_OneShort_ChangesNothing()
        {
            Start(39);
            Assert.AreEqual(BuyResult.NotEnoughMoney, economy.BuyUpgrade(rules, UpgradeKind.Showcase, out int price));
            Assert.AreEqual(0, price);
            Assert.AreEqual(39, s.Wallet.Money, "골드 무변동");
            Assert.AreEqual(1, s.Upgrades.LevelOf(UpgradeKind.Showcase), "단계 무변동");
            Assert.AreEqual(UpgradeStatus.None, s.Upgrades.StatusOf(UpgradeKind.Showcase));
            Assert.AreEqual(0, s.Upgrades.Spent);
            Assert.AreEqual(0, moneyEvents.Count, "돈이 안 바뀌었으니 MoneyChanged 없음");
            Assert.AreEqual(1, transactions.Count, "실패도 결과 이벤트는 감");
            Assert.IsFalse(transactions[0].Succeeded);
            Assert.AreEqual(0, transactions[0].Amount);
        }

        [Test]
        public void CartCheckout_ExactTotal_BuysAllAndLeavesZero()
        {
            Start(120);
            var cart = new OrderCart();
            cart.Toggle(rules, s, UpgradeKind.Showcase);
            cart.Toggle(rules, s, UpgradeKind.Binder);

            Assert.AreEqual(CartResult.Ok, economy.CheckoutCart(cart, rules, out List<UpgradeKind> ordered, out int total));
            Assert.AreEqual(120, total);
            Assert.AreEqual(2, ordered.Count);
            Assert.AreEqual(0, s.Wallet.Money);
            Assert.AreEqual(0, cart.Count);
            Assert.AreEqual(-120, transactions[0].Amount);
        }

        [Test]
        public void CartCheckout_OneShort_RollsBackAtomically()
        {
            Start(119);
            var cart = new OrderCart();
            cart.Toggle(rules, s, UpgradeKind.Showcase);
            cart.Toggle(rules, s, UpgradeKind.Binder);

            Assert.AreEqual(CartResult.NotEnoughMoney, economy.CheckoutCart(cart, rules, out List<UpgradeKind> ordered, out int total));
            Assert.AreEqual(0, ordered.Count);
            Assert.AreEqual(0, total);
            Assert.AreEqual(119, s.Wallet.Money);
            Assert.AreEqual(UpgradeStatus.None, s.Upgrades.StatusOf(UpgradeKind.Showcase), "앞의 분야도 사지 않음 (전부 아니면 전무)");
            Assert.AreEqual(UpgradeStatus.None, s.Upgrades.StatusOf(UpgradeKind.Binder));
            Assert.AreEqual(0, s.Upgrades.Spent);
            Assert.AreEqual(2, cart.Count, "장바구니는 그대로");
            Assert.AreEqual(0, moneyEvents.Count);
            Assert.IsFalse(transactions[0].Succeeded);
        }

        [Test]
        public void NegativeAmounts_AreRefused_WithoutChanges()
        {
            Start(50);
            Assert.Throws<ArgumentOutOfRangeException>(() => economy.PaySettlement(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => s.Wallet.Add(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => s.Wallet.TrySpend(-1));
            Assert.AreEqual(50, s.Wallet.Money);
            Assert.IsFalse(economy.SettledToday, "막힌 정산은 지급한 것으로 치지 않음");
            Assert.AreEqual(0, moneyEvents.Count);
        }

        [Test]
        public void ZeroAmounts_ChangeNothing_AndSendNoMoneyEvent()
        {
            Start(50);
            Assert.IsTrue(s.Wallet.TrySpend(0));
            s.Wallet.Add(0);
            Assert.IsTrue(economy.PaySettlement(0), "0원 정산도 그날 정산으로 기록");
            Assert.AreEqual(50, s.Wallet.Money);
            Assert.AreEqual(0, moneyEvents.Count);
        }

        [Test]
        public void Commands_WithoutSession_Throw()
        {
            var lonely = new ShopEconomy(new EventBus());
            Assert.Throws<InvalidOperationException>(() => lonely.PaySettlement(10));
            Assert.Throws<ArgumentNullException>(() => new ShopEconomy(null));
        }

        // ------------------------------------------------------------------ 진열대 · 여유분 판매

        [Test]
        public void RackDrop_FullRack_RefusesAndKeepsSlots()
        {
            var slots = new List<Vector3> { new Vector3(0f, 1f, 1f), new Vector3(0.2f, 1f, 1f), new Vector3(0.4f, 1f, 1f) };
            var empty = new List<bool> { false, false, false };
            int slot = PcRackDrop.PickSlot(new Vector3(0.2f, 1f, 1f), Vector3.zero, new Vector3(0.2f, 1f, 1f), 3f, slots, empty);
            Assert.AreEqual(-1, slot, "만석이면 어느 칸도 고르지 않음 → 꽂기 거부");
            CollectionAssert.AreEqual(new[] { false, false, false }, empty, "기존 칸은 그대로");

            empty[1] = true;
            Assert.AreEqual(1, PcRackDrop.PickSlot(new Vector3(0.2f, 1f, 1f), Vector3.zero, new Vector3(0.2f, 1f, 1f), 3f, slots, empty));
        }

        [Test]
        public void SellSpares_KeepsOneEach_AndUpdatesStockAndMoneyTogether()
        {
            Start(0);
            var spares = new SpareSales(fixture.Sales(null), fixture.Db);
            Give("W-R1", 3); // 여유분 2 × 1
            Give("F-N1", 6); // 여유분 5 × 0.2 = 1

            Assert.AreEqual(SpareResult.Ok, economy.SellSpares(spares, CardRarity.Rare, out int count, out int total));
            Assert.AreEqual(7, count);
            Assert.AreEqual(3, total);
            Assert.AreEqual(3, s.Wallet.Money);
            Assert.AreEqual(1, s.Collection.CountOf("W-R1"), "최소 보유 1장 보호");
            Assert.AreEqual(1, s.Collection.CountOf("F-N1"));
            Assert.AreEqual(1, moneyEvents.Count);
            Assert.AreEqual(3, moneyEvents[0].Delta);
            Assert.AreEqual(EconomyAction.SpareSale, transactions[0].Action);
            Assert.AreEqual(3, transactions[0].Amount);
        }

        [Test]
        public void SellSpares_WorthZero_ChangesNothing()
        {
            Start(5);
            var spares = new SpareSales(fixture.Sales(null), fixture.Db);
            Give("F-N1", 4); // 여유분 3 × 0.2 = 0원

            Assert.AreEqual(SpareResult.WorthZero, economy.SellSpares(spares, CardRarity.Rare, out _, out _));
            Assert.AreEqual(4, s.Collection.CountOf("F-N1"));
            Assert.AreEqual(5, s.Wallet.Money);
            Assert.IsFalse(transactions[0].Succeeded);
            Assert.AreEqual(0, moneyEvents.Count);
        }

        [Test]
        public void SellAllUpTo_GoesThroughEconomy_AndReportsBulkSale()
        {
            Start(0);
            Give("W-R1", 2);
            Assert.AreEqual(2, economy.SellAllUpTo(fixture.Sales(null), CardRarity.Rare, out int total));
            Assert.AreEqual(2, total);
            Assert.AreEqual(2, s.Wallet.Money);
            Assert.AreEqual(EconomyAction.BulkSale, transactions[0].Action);
            Assert.IsTrue(transactions[0].Succeeded);
        }

        // ------------------------------------------------------------------ 영업 루프 · 정산

        [Test]
        public void Settlement_PaysOncePerDay()
        {
            Start(0);
            Assert.IsTrue(economy.PaySettlement(30));
            Assert.IsFalse(economy.PaySettlement(30), "같은 날 두 번째 정산은 무시");
            Assert.AreEqual(30, s.Wallet.Money);
            Assert.AreEqual(1, moneyEvents.Count);

            s.AdvanceDay();
            Assert.IsTrue(economy.PaySettlement(30), "다음 날은 다시 지급");
            Assert.AreEqual(60, s.Wallet.Money);
        }

        [Test]
        public void BusinessClock_ClosesOnce_AndFinishesOnce()
        {
            var clock = new BusinessClock();
            clock.Begin(10f, 5f);
            int closed = 0;
            for (int i = 0; i < 30; i++) if (clock.AdvanceOpen(1f, 1f)) closed++;
            Assert.AreEqual(1, closed, "마감 알림은 한 번");
            Assert.AreEqual(0f, clock.TimeLeft);
            Assert.IsTrue(clock.IsClosing);

            // 남은 청소 2곳: 정리 시간 5초가 지나야 끝
            Assert.IsFalse(clock.AdvanceAfterCustomers(1f, 2, false, out bool started));
            Assert.IsTrue(started, "손님이 다 간 첫 프레임");
            Assert.IsTrue(clock.IsCleaningUp);
            int finished = 0;
            for (int i = 0; i < 20; i++)
            {
                if (clock.AdvanceAfterCustomers(1f, 2, false, out bool again)) finished++;
                Assert.IsFalse(again, "정리 시작은 한 번만");
            }
            Assert.AreEqual(1, finished, "정산으로 넘어가는 신호는 한 번 (중복 정산 방지)");
            Assert.IsTrue(clock.IsFinished);
        }

        [Test]
        public void BusinessClock_NoCleanup_OrSkip_FinishesRightAway()
        {
            var clock = new BusinessClock();
            clock.Begin(5f, 30f);
            Assert.IsFalse(clock.AdvanceAfterCustomers(1f, 0, false, out _), "영업 중에는 끝나지 않음");
            clock.CloseNow();
            Assert.IsTrue(clock.AdvanceOpen(0f, 1f), "강제 종료 → 다음 흐름에서 마감");
            Assert.IsTrue(clock.AdvanceAfterCustomers(0f, 0, false, out _), "남은 청소가 없으면 바로");

            clock.Begin(5f, 30f);
            clock.AdvanceOpen(5f, 1f);
            Assert.IsTrue(clock.AdvanceAfterCustomers(0f, 3, true, out _), "디버그 건너뛰기면 청소가 남아도 바로");
        }

        [Test]
        public void BusinessClock_FastForward_AndBeginResets()
        {
            var clock = new BusinessClock();
            clock.Begin(100f, 30f);
            clock.AdvanceOpen(10f, 3f);
            Assert.AreEqual(70f, clock.TimeLeft, 1e-4f);
            Assert.AreEqual(0.3f, clock.Progress, 1e-4f);
            clock.AdvanceOpen(-5f, 1f); // 음수 시간은 무시
            Assert.AreEqual(70f, clock.TimeLeft, 1e-4f);

            clock.AdvanceOpen(100f, 1f);
            clock.AdvanceAfterCustomers(0f, 0, false, out _);
            clock.Begin(100f, 30f);
            Assert.IsFalse(clock.IsClosing);
            Assert.IsFalse(clock.IsFinished);
            Assert.AreEqual(100f, clock.TimeLeft);
        }

        [Test]
        public void ShopClockFace_WarnsAndEmptiesBar()
        {
            var clock = new BusinessClock();
            clock.Begin(120f, 30f);
            ShopClockFace open = ShopClockFace.Read(clock);
            Assert.AreEqual(BusinessClockRules.Format(BusinessClockRules.OpenHour), open.TimeText);
            Assert.IsFalse(open.Warn);
            Assert.AreEqual(1f, open.BarRatio, 1e-4f);

            clock.AdvanceOpen(120f - ShopClockFace.WarnSeconds, 1f);
            Assert.IsTrue(ShopClockFace.Read(clock).Warn, "30초 남으면 경고");
            Assert.AreEqual(0.25f, ShopClockFace.Read(clock).BarRatio, 1e-4f);

            clock.AdvanceOpen(100f, 1f);
            ShopClockFace closing = ShopClockFace.Read(clock);
            Assert.AreEqual(0f, closing.BarRatio);
            Assert.IsFalse(closing.Warn, "마감 뒤 손님 기다리는 동안은 깜빡이지 않음");
            Assert.AreEqual("마감! 남은 손님 계산하기", closing.Caption);

            clock.AdvanceAfterCustomers(0f, 1, false, out _);
            clock.AdvanceAfterCustomers(10f, 1, false, out _);
            ShopClockFace cleaning = ShopClockFace.Read(clock);
            Assert.IsTrue(cleaning.Warn);
            Assert.AreEqual(BusinessClockRules.Format(BusinessClockRules.HourAfterClose(10f)), cleaning.TimeText);
            StringAssert.StartsWith("청소 마감", cleaning.Caption);
        }

        // ------------------------------------------------------------------ 페이즈 전환 순서 (GameFlow의 PhaseRouter)

        sealed class FakePhase : IGamePhase
        {
            readonly List<string> journal;
            public Action OnEnter;
            public FakePhase(GamePhaseId id, List<string> journal) { Id = id; this.journal = journal; }
            public GamePhaseId Id { get; }
            public void Enter() { journal.Add($"enter {Id}"); OnEnter?.Invoke(); }
            public void Exit() => journal.Add($"exit {Id}");
            public void Tick(float deltaTime) => journal.Add($"tick {Id}");
            public void OnAdvanceRequested() { }
        }

        static PhaseRouter Router(List<string> journal, params GamePhaseId[] ids)
        {
            var router = new PhaseRouter((from, to) => journal.Add($"changed {from}>{to}"));
            foreach (GamePhaseId id in ids) router.Register(new FakePhase(id, journal));
            return router;
        }

        [Test]
        public void PhaseRouter_AnnouncesBeforeEnter_InOrder()
        {
            var journal = new List<string>();
            PhaseRouter router = Router(journal, GamePhaseId.Title, GamePhaseId.Business);
            router.GoTo(GamePhaseId.Title);
            router.GoTo(GamePhaseId.Business);
            CollectionAssert.AreEqual(new[]
            {
                "changed None>Title", "enter Title",
                "exit Title", "changed Title>Business", "enter Business",
            }, journal);
            Assert.AreEqual(GamePhaseId.Business, router.CurrentId);
        }

        [Test]
        public void PhaseRouter_NestedGoToInsideEnter_KeepsAnnouncementOrder()
        {
            // DayEnd.Enter가 바로 Business로 넘어가는 경우 (GamePhases.DayEndPhase)
            var journal = new List<string>();
            var router = new PhaseRouter((from, to) => journal.Add($"changed {from}>{to}"));
            var home = new FakePhase(GamePhaseId.Home, journal);
            var dayEnd = new FakePhase(GamePhaseId.DayEnd, journal);
            var business = new FakePhase(GamePhaseId.Business, journal);
            dayEnd.OnEnter = () => router.GoTo(GamePhaseId.Business);
            router.Register(home);
            router.Register(dayEnd);
            router.Register(business);

            router.GoTo(GamePhaseId.Home);
            journal.Clear();
            router.GoTo(GamePhaseId.DayEnd);
            CollectionAssert.AreEqual(new[]
            {
                "exit Home", "changed Home>DayEnd", "enter DayEnd",
                "exit DayEnd", "changed DayEnd>Business", "enter Business",
            }, journal, "알림 순서가 뒤집히지 않음 · Enter/Exit 한 번씩");
            Assert.AreEqual(GamePhaseId.Business, router.CurrentId);
        }

        [Test]
        public void PhaseRouter_SamePhase_ReentersOnce_AndTicksOnlyCurrent()
        {
            var journal = new List<string>();
            PhaseRouter router = Router(journal, GamePhaseId.Title, GamePhaseId.Business);
            router.Tick(1f);
            Assert.AreEqual(0, journal.Count, "시작 전 Tick은 아무것도 안 함");
            Assert.AreEqual(GamePhaseId.None, router.CurrentId);

            router.GoTo(GamePhaseId.Title);
            journal.Clear();
            router.GoTo(GamePhaseId.Title);
            CollectionAssert.AreEqual(new[] { "exit Title", "changed Title>Title", "enter Title" }, journal);

            journal.Clear();
            router.Tick(0.1f);
            CollectionAssert.AreEqual(new[] { "tick Title" }, journal);
        }

        [Test]
        public void PhaseRouter_RefusesDuplicateRegistration()
        {
            var journal = new List<string>();
            PhaseRouter router = Router(journal, GamePhaseId.Title);
            Assert.Throws<InvalidOperationException>(() => router.Register(new FakePhase(GamePhaseId.Title, journal)));
            Assert.IsNull(router.Get<FakePhase>(GamePhaseId.Final));
        }

        // ------------------------------------------------------------------ 이벤트 구독

        [Test]
        public void Rebinding_DoesNotDoubleSubscribe()
        {
            GameSession first = Start(10);
            var second = new GameSession(20);
            economy.Bind(second);
            economy.Bind(second); // 같은 세션으로 다시 불려도 겹치지 않음
            moneyEvents.Clear();

            first.Wallet.Add(5);
            Assert.AreEqual(0, moneyEvents.Count, "예전 세션의 지갑은 더 이상 알리지 않음");
            second.Wallet.Add(5);
            Assert.AreEqual(1, moneyEvents.Count, "한 번 바뀌면 한 번만");
            Assert.IsFalse(moneyEvents[0].SessionReset);
        }

        [Test]
        public void Bind_AnnouncesSessionReset()
        {
            var fresh = new GameSession(77);
            economy.Bind(fresh);
            Assert.AreEqual(1, moneyEvents.Count);
            Assert.IsTrue(moneyEvents[0].SessionReset);
            Assert.AreEqual(77, moneyEvents[0].After);
            Assert.AreEqual(0, moneyEvents[0].Delta);
        }

        [Test]
        public void BusSubscription_DisposeRemovesHandler_Once()
        {
            int calls = 0;
            IDisposable sub = bus.Subscribe<MoneyChanged>(_ => calls++);
            Assert.AreEqual(2, bus.CountSubscribers<MoneyChanged>()); // SetUp의 기록용 + 이것
            sub.Dispose();
            sub.Dispose(); // 두 번 해제해도 안전
            Assert.AreEqual(1, bus.CountSubscribers<MoneyChanged>());
            bus.Publish(new MoneyChanged(0, 1, false));
            Assert.AreEqual(0, calls);
        }

        // ------------------------------------------------------------------ 저장본 (프레임워크 SaveSystem)

        sealed class JsonCodec : IDataCodec
        {
            public string Encode<TData>(TData data) where TData : class => JsonUtility.ToJson(data);
            public TData Decode<TData>(string payload) where TData : class => JsonUtility.FromJson<TData>(payload);
        }

        sealed class MemoryStorage : ISaveStorage
        {
            readonly Dictionary<SaveKey, string> slots = new Dictionary<SaveKey, string>();
            public bool TryRead(SaveKey slot, out string content) => slots.TryGetValue(slot, out content);
            public void Write(SaveKey slot, string content) => slots[slot] = content;
            public void Delete(SaveKey slot) => slots.Remove(slot);
        }

        [Test]
        public void Snapshot_SaveAndLoad_RestoresSameState()
        {
            Start(200);
            Give("W-R1", 3);
            Give("F-N1", 1);
            s.Collection.Remove("F-N1"); // 도감에는 남고 보유는 0
            economy.BuyUpgrade(rules, UpgradeKind.Showcase, out _);
            s.Upgrades.Open(UpgradeKind.Showcase); // 2단계
            economy.BuyUpgrade(rules, UpgradeKind.Binder, out _); // 택배 와 있음
            economy.PaySettlement(15);

            var codec = new JsonCodec();
            var saves = new SaveSystem(new MemoryStorage(), codec).Register(economy.CreateSaveSection());
            var slot = new SaveKey("slot-1");
            string before = codec.Encode(economy.Capture());
            saves.Save(slot);

            // 망가뜨리기
            s.Wallet.Add(999);
            Give("SN-L", 1);
            s.Upgrades.Open(UpgradeKind.Binder);
            s.AdvanceDay();

            Assert.IsTrue(saves.Load(slot));
            Assert.AreEqual(before, codec.Encode(economy.Capture()), "저장 → 불러오기 → 다시 저장이 같은 글자");
            Assert.AreEqual(200 - 40 - 80 + 15, s.Wallet.Money);
            Assert.AreEqual(3, s.Collection.CountOf("W-R1"));
            Assert.AreEqual(0, s.Collection.CountOf("SN-L"));
            Assert.IsTrue(s.Collection.IsDiscovered("F-N1"));
            Assert.IsFalse(s.Collection.IsDiscovered("SN-L"));
            Assert.AreEqual(2, s.Upgrades.LevelOf(UpgradeKind.Showcase));
            Assert.AreEqual(UpgradeStatus.Arrived, s.Upgrades.StatusOf(UpgradeKind.Binder));
            Assert.AreEqual(120, s.Upgrades.Spent);
        }

        [Test]
        public void Snapshot_IsDeterministic_AndRejectsNegativeMoney()
        {
            Start(10);
            Give("W-R1", 1);
            Give("F-N1", 2);
            var codec = new JsonCodec();
            Assert.AreEqual(codec.Encode(economy.Capture()), codec.Encode(economy.Capture()));

            EconomySnapshot bad = economy.Capture();
            bad.money = -1;
            Assert.Throws<ArgumentOutOfRangeException>(() => economy.Restore(bad));
            Assert.AreEqual(10, s.Wallet.Money, "막힌 복원은 아무것도 바꾸지 않음");
            Assert.AreEqual(2, s.Collection.CountOf("F-N1"));
        }

        [Test]
        public void Snapshot_RestoresSettledDay()
        {
            Start(0);
            economy.PaySettlement(10);
            EconomySnapshot snap = economy.Capture();
            Assert.AreEqual(1, snap.settledDay);

            economy.Bind(s); // 다시 묶으면 정산 기록이 비지만
            economy.Restore(snap); // 저장본이 되살림
            Assert.IsFalse(economy.PaySettlement(10), "저장 전에 이미 받은 날");
        }
    }
}
