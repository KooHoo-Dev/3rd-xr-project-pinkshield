using CardShop.Cards;
using CardShop.Logic;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>발주 장바구니 · 배송 단계 (PC UI, OrderCart · OrderSteps). 가격은 UpgradeCatalog 기본값: 진열장 2단계 40 · 바인더 2단계 80.</summary>
    public class OrderCartTests
    {
        UpgradeCatalog catalog;
        UpgradeRules rules;
        GameSession s;
        OrderCart cart;

        [SetUp]
        public void SetUp()
        {
            catalog = ScriptableObject.CreateInstance<UpgradeCatalog>();
            rules = new UpgradeRules(catalog);
            s = new GameSession(1000);
            cart = new OrderCart();
        }

        [TearDown] public void TearDown() => Object.DestroyImmediate(catalog);

        [Test]
        public void Toggle_AddsThenRemoves_AndNotifies()
        {
            int changes = 0;
            cart.Changed += () => changes++;
            Assert.AreEqual(BuyResult.Ok, cart.Toggle(rules, s, UpgradeKind.Showcase));
            Assert.IsTrue(cart.Contains(UpgradeKind.Showcase));
            cart.Toggle(rules, s, UpgradeKind.Showcase);
            Assert.IsFalse(cart.Contains(UpgradeKind.Showcase));
            Assert.AreEqual(2, changes);
        }

        [Test]
        public void Toggle_RefusesUnbuyable_ButAllowsWhenPoor()
        {
            rules.TryBuy(s, UpgradeKind.Showcase, out _); // 이미 주문한 분야
            Assert.AreEqual(BuyResult.Pending, cart.Toggle(rules, s, UpgradeKind.Showcase));
            Assert.AreEqual(0, cart.Count);

            var poor = new GameSession(10);
            Assert.AreEqual(BuyResult.NotEnoughMoney, cart.Toggle(rules, poor, UpgradeKind.Binder), "돈이 모자라도 담을 수는 있음");
            Assert.IsTrue(cart.Contains(UpgradeKind.Binder));
        }

        [Test]
        public void Quote_SumsNextLevelPrices_AndShowsBalanceAfter()
        {
            cart.Toggle(rules, s, UpgradeKind.Showcase);
            cart.Toggle(rules, s, UpgradeKind.Binder);
            CartQuote q = cart.Quote(rules, s);
            Assert.AreEqual(2, q.Count);
            Assert.AreEqual(120, q.Total);
            Assert.AreEqual(880, q.AfterBalance);
            Assert.IsTrue(q.Affordable);
        }

        [Test]
        public void Checkout_BuysAll_ArrivesTonight_AndEmptiesCart()
        {
            cart.Toggle(rules, s, UpgradeKind.Showcase);
            cart.Toggle(rules, s, UpgradeKind.Binder);

            Assert.AreEqual(CartResult.Ok, cart.Checkout(rules, s, out var ordered, out int total));
            Assert.AreEqual(120, total);
            CollectionAssert.AreEquivalent(new[] { UpgradeKind.Showcase, UpgradeKind.Binder }, ordered);
            Assert.AreEqual(880, s.Wallet.Money);
            Assert.AreEqual(UpgradeStatus.Arrived, s.Upgrades.StatusOf(UpgradeKind.Showcase));
            Assert.AreEqual(UpgradeStatus.Arrived, s.Upgrades.StatusOf(UpgradeKind.Binder));
            Assert.AreEqual(0, cart.Count);
        }

        [Test]
        public void Checkout_NotEnoughForTotal_BuysNothing()
        {
            var poor = new GameSession(100); // 진열장 40 또는 바인더 80은 되지만 합계 120은 안 됨
            cart.Toggle(rules, poor, UpgradeKind.Showcase);
            cart.Toggle(rules, poor, UpgradeKind.Binder);

            Assert.AreEqual(CartResult.NotEnoughMoney, cart.Checkout(rules, poor, out var ordered, out int total));
            Assert.IsEmpty(ordered);
            Assert.AreEqual(0, total);
            Assert.AreEqual(100, poor.Wallet.Money, "하나도 사지 않음");
            Assert.AreEqual(UpgradeStatus.None, poor.Upgrades.StatusOf(UpgradeKind.Showcase));
            Assert.AreEqual(2, cart.Count, "담은 것은 그대로 (빼고 다시 주문할 수 있게)");
        }

        [Test]
        public void Checkout_WhenOneBecamePending_DropsItAndBuysNothing()
        {
            cart.Toggle(rules, s, UpgradeKind.Showcase);
            cart.Toggle(rules, s, UpgradeKind.Binder);
            rules.TryBuy(s, UpgradeKind.Showcase, out _); // 담은 뒤 다른 길로 주문됨 (돈 40 나감)

            Assert.AreEqual(CartResult.Unavailable, cart.Checkout(rules, s, out var ordered, out _));
            Assert.IsEmpty(ordered);
            Assert.IsFalse(cart.Contains(UpgradeKind.Showcase));
            Assert.IsTrue(cart.Contains(UpgradeKind.Binder));
            Assert.AreEqual(960, s.Wallet.Money, "바인더는 아직 사지 않음");
        }

        [Test]
        public void Checkout_Empty_ReportsEmpty()
        {
            Assert.AreEqual(CartResult.Empty, cart.Checkout(rules, s, out _, out _));
        }

        [Test]
        public void OrderSteps_OrderedThenArrivedThenOpenedThenCleared()
        {
            UpgradeState u = s.Upgrades;
            Assert.AreEqual(OrderStep.None, OrderSteps.Of(u, UpgradeKind.Showcase, false));

            rules.TryBuy(s, UpgradeKind.Showcase, out _);
            Assert.AreEqual(OrderStep.Ordered, OrderSteps.Of(u, UpgradeKind.Showcase, onTheWay: true), "초인종 전");
            Assert.AreEqual(OrderStep.Arrived, OrderSteps.Of(u, UpgradeKind.Showcase, onTheWay: false));

            u.Open(UpgradeKind.Showcase);
            Assert.AreEqual(OrderStep.Opened, OrderSteps.Of(u, UpgradeKind.Showcase, false));
            Assert.AreEqual("개봉함", OrderSteps.Label(OrderStep.Opened));

            u.AdvanceDay();
            Assert.AreEqual(OrderStep.None, OrderSteps.Of(u, UpgradeKind.Showcase, false), "다음 날 아침에 지움");
        }
    }
}
