using System;
using System.Collections.Generic;
using CardShop.Cards;
using Core.Pure.Events;
using Core.Pure.Persistence;

namespace CardShop.Logic
{
    /// <summary>
    /// 돈 · 재고(가진 카드) · 업그레이드를 바꾸는 가게 명령을 한곳에서 받는 서비스 (순수 C#, Step1_EconomyTests). GameContext.ShopEconomy.
    /// 값 계산은 기존 순수 규칙(OrderCart · UpgradeRules · SpareSales · SalesRules)이 그대로 하고, 이 클래스는
    /// ① 명령마다 결과를 <see cref="EconomyTransaction"/>으로, ② 지갑이 바뀔 때마다 <see cref="MoneyChanged"/>를 이벤트 버스로 보냅니다.
    /// 실패한 명령은 아무것도 바꾸지 않습니다 (규칙들이 먼저 확인하고 나서 바꾸므로 — 1원 모자라도 돈 · 단계 · 장바구니 그대로).
    /// 팩 · 상자 구매(PackOpeningService)와 손님 결제는 Step 2 · 3에서 옮깁니다. 그래도 돈이 바뀌면 MoneyChanged는 갑니다 (지갑 이벤트).
    /// </summary>
    public sealed class ShopEconomy
    {
        public static readonly SaveKey SaveKey = new SaveKey("economy");

        readonly EventBus bus;
        GameSession session;
        int settledDay; // 정산을 지급한 마지막 일차 (같은 날 두 번 지급하지 않게)

        public ShopEconomy(EventBus bus)
        {
            this.bus = bus ?? throw new ArgumentNullException(nameof(bus));
        }

        public GameSession Session => session;
        public int Money => session != null ? session.Wallet.Money : 0;

        /// <summary>새 게임의 세션으로 갈아 끼웁니다. 이전 지갑 구독은 끊고(중복 구독 없음), 지금 돈을 SessionReset으로 알립니다.</summary>
        public void Bind(GameSession next)
        {
            if (session != null)
            {
                session.Wallet.Changed -= OnWalletChanged;
                session.Collection.Changed -= OnCollectionChanged;
            }
            session = next;
            settledDay = 0;
            if (session == null) return;
            session.Wallet.Changed += OnWalletChanged;
            session.Collection.Changed += OnCollectionChanged;
            bus.Publish(new MoneyChanged(session.Wallet.Money, session.Wallet.Money, true));
            bus.Publish(new CollectionChanged(null)); // 새 게임: 바인더 등은 통째로 다시 그림
        }

        void OnWalletChanged(int before, int after) => bus.Publish(new MoneyChanged(before, after, false));
        void OnCollectionChanged(string cardId) => bus.Publish(new CollectionChanged(cardId));

        /// <summary>일일 정산 지급. 같은 일차에 이미 지급했으면 아무것도 하지 않고 false (영업 마감이 두 번 불려도 한 번만).</summary>
        public bool PaySettlement(int amount)
        {
            RequireSession();
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (settledDay == session.Day)
            {
                Publish(EconomyAction.Settlement, false, 0);
                return false;
            }
            settledDay = session.Day;
            session.Wallet.Add(amount);
            Publish(EconomyAction.Settlement, true, amount);
            return true;
        }

        /// <summary>오늘 정산을 이미 지급했는가</summary>
        public bool SettledToday => session != null && settledDay == session.Day;

        /// <summary>업그레이드 한 분야 주문 (UpgradeRules.TryBuy).</summary>
        public BuyResult BuyUpgrade(UpgradeRules rules, UpgradeKind kind, out int price)
        {
            RequireSession();
            BuyResult r = rules.TryBuy(session, kind, out price);
            Publish(EconomyAction.UpgradeOrder, r == BuyResult.Ok, -price);
            return r;
        }

        /// <summary>발주 장바구니 일괄 주문 (OrderCart.Checkout — 전부 사거나 하나도 안 삼).</summary>
        public CartResult CheckoutCart(OrderCart cart, UpgradeRules rules, out List<UpgradeKind> ordered, out int total)
        {
            RequireSession();
            CartResult r = cart.Checkout(rules, session, out ordered, out total);
            Publish(EconomyAction.CartCheckout, r == CartResult.Ok, -total);
            return r;
        }

        /// <summary>여유분 정리 (SpareSales.TrySell — 카드마다 1장은 남김).</summary>
        public SpareResult SellSpares(SpareSales spares, CardRarity maxRarity, out int count, out int total)
        {
            RequireSession();
            SpareResult r = spares.TrySell(session, maxRarity, out count, out total);
            Publish(EconomyAction.SpareSale, r == SpareResult.Ok, total);
            return r;
        }

        /// <summary>등급 이하 모두 팔기 (SalesRules.SellAllUpTo). 판 장수를 돌려줍니다.</summary>
        public int SellAllUpTo(SalesRules sales, CardRarity maxRarity, out int total)
        {
            RequireSession();
            int count = sales.SellAllUpTo(session, maxRarity, out total);
            Publish(EconomyAction.BulkSale, count > 0, total);
            return count;
        }

        // ------------------------------------------------------------------ 저장본 (프레임워크 Save 규약)

        /// <summary>지금 경제 상태를 저장본으로 (아무것도 바꾸지 않음)</summary>
        public EconomySnapshot Capture()
        {
            RequireSession();
            var snap = new EconomySnapshot
            {
                money = session.Wallet.Money,
                upgradeSpent = session.Upgrades.Spent,
                settledDay = settledDay,
            };

            var kinds = new List<UpgradeKind>(session.Upgrades.TouchedKinds());
            kinds.Sort();
            foreach (UpgradeKind k in kinds)
            {
                int level = session.Upgrades.LevelOf(k);
                UpgradeStatus status = session.Upgrades.StatusOf(k);
                if (level <= 1 && status == UpgradeStatus.None) continue; // 처음 상태는 적지 않음 (복원 뒤에도 같은 글자가 나오게)
                snap.upgrades.Add(new EconomySnapshot.UpgradeEntry { kind = (int)k, level = level, status = (int)status });
            }

            var ids = new List<string>(session.Collection.Owned.Keys);
            ids.Sort(StringComparer.Ordinal);
            foreach (string id in ids)
                snap.owned.Add(new EconomySnapshot.CardCount { id = id, count = session.Collection.CountOf(id) });

            snap.discovered.AddRange(session.Collection.Discovered);
            snap.discovered.Sort(StringComparer.Ordinal);
            return snap;
        }

        /// <summary>저장본대로 되돌립니다. 돈이 바뀌면 MoneyChanged가 갑니다.</summary>
        public void Restore(EconomySnapshot snap)
        {
            RequireSession();
            if (snap == null) throw new ArgumentNullException(nameof(snap));

            var upgrades = new List<(UpgradeKind, int, UpgradeStatus)>();
            foreach (EconomySnapshot.UpgradeEntry e in snap.upgrades)
                upgrades.Add(((UpgradeKind)e.kind, e.level, (UpgradeStatus)e.status));
            var cards = new List<KeyValuePair<string, int>>();
            foreach (EconomySnapshot.CardCount c in snap.owned)
                cards.Add(new KeyValuePair<string, int>(c.id, c.count));

            session.Wallet.Restore(snap.money); // 음수면 여기서 막힘 (아무것도 바꾸기 전)
            session.Upgrades.Restore(upgrades, snap.upgradeSpent);
            session.Collection.Restore(cards, snap.discovered);
            settledDay = snap.settledDay;
        }

        /// <summary>프레임워크 SaveSystem에 등록할 경제 구역</summary>
        public ISaveSection CreateSaveSection() => new SaveSection<EconomySnapshot>(SaveKey, Capture, Restore);

        void Publish(EconomyAction action, bool ok, int amount) =>
            bus.Publish(new EconomyTransaction(action, ok, ok ? amount : 0));

        void RequireSession()
        {
            if (session == null) throw new InvalidOperationException("ShopEconomy.Bind(세션)을 먼저 불러야 합니다.");
        }
    }
}
