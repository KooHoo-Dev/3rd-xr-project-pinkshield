using System;
using System.Collections.Generic;
using CardShop.Cards;

namespace CardShop.Logic
{
    /// <summary>장바구니 일괄 주문의 결과.</summary>
    public enum CartResult
    {
        Ok,
        /// <summary>담긴 것이 없음</summary>
        Empty,
        /// <summary>합계가 가진 돈보다 큼 (아무것도 사지 않음)</summary>
        NotEnoughMoney,
        /// <summary>담은 뒤 사정이 바뀌어 살 수 없게 된 것이 있음 (그것만 빼고, 아무것도 사지 않음 — 합계를 다시 보게)</summary>
        Unavailable,
    }

    /// <summary>장바구니 합계 (화면 표시용).</summary>
    public readonly struct CartQuote
    {
        public readonly int Count, Total, Balance;
        public CartQuote(int count, int total, int balance) { Count = count; Total = total; Balance = balance; }
        public bool Affordable => Total <= Balance;
        /// <summary>주문 후 예상 잔액 (모자라면 음수)</summary>
        public int AfterBalance => Balance - Total;
    }

    /// <summary>
    /// 슬라임 홈쇼핑(SlimeOS)의 발주 장바구니 (PC UI, 순수 C#, OrderCartTests). 기존 주문 규칙(<see cref="UpgradeRules"/>)은 그대로 두고
    /// "여러 분야를 한 번에 주문"만 더합니다 — 한 분야에는 한 번에 한 단계만 살 수 있으므로(Pending 규칙) 담긴 것은 분야마다 하나입니다.
    /// - 담기 · 빼기는 같은 버튼 (Toggle). 돈이 모자라도 담을 수는 있고, 주문할 때 합계로 판단합니다.
    /// - 일괄 주문은 전부 사거나 아무것도 안 사거나 (돈이 모자라면 하나도 사지 않음).
    /// 상태(주문함 → 도착 → 개봉함)는 <see cref="OrderSteps"/>가 UpgradeState에서 읽습니다.
    /// </summary>
    public sealed class OrderCart
    {
        readonly List<UpgradeKind> kinds = new List<UpgradeKind>();

        public IReadOnlyList<UpgradeKind> Kinds => kinds;
        public int Count => kinds.Count;
        public bool Contains(UpgradeKind kind) => kinds.Contains(kind);

        /// <summary>담김 · 뺌 · 비움 · 주문 완료 때 (장바구니 창이 다시 그리는 신호)</summary>
        public event Action Changed;

        /// <summary>
        /// 담기 ⇄ 빼기. 담을 수 없는 것(이미 주문 중 · 최고 단계 · 모르는 분야)은 담지 않고 이유를 알립니다.
        /// 돈이 모자란 것은 담을 수 있습니다 (Ok 또는 NotEnoughMoney).
        /// </summary>
        public BuyResult Toggle(UpgradeRules rules, GameSession s, UpgradeKind kind)
        {
            if (kinds.Remove(kind)) { Changed?.Invoke(); return BuyResult.Ok; }
            BuyResult check = rules.Check(s, kind);
            if (check != BuyResult.Ok && check != BuyResult.NotEnoughMoney) return check;
            kinds.Add(kind);
            Changed?.Invoke();
            return check;
        }

        public void Clear()
        {
            if (kinds.Count == 0) return;
            kinds.Clear();
            Changed?.Invoke();
        }

        /// <summary>살 수 없게 된 것(그사이 주문함 · 최고 단계)을 빼고 뺀 개수를 돌려줍니다.</summary>
        public int Prune(UpgradeRules rules, GameSession s)
        {
            int removed = kinds.RemoveAll(k => !Buyable(rules.Check(s, k)));
            if (removed > 0) Changed?.Invoke();
            return removed;
        }

        /// <summary>담긴 것의 합계와 내 돈. 살 수 없게 된 것은 합계에 넣지 않음.</summary>
        public CartQuote Quote(UpgradeRules rules, GameSession s)
        {
            int total = 0, count = 0;
            foreach (UpgradeKind k in kinds)
            {
                UpgradeCatalog.Level next = Buyable(rules.Check(s, k)) ? rules.NextLevel(s.Upgrades, k) : null;
                if (next == null) continue;
                total += next.price;
                count++;
            }
            return new CartQuote(count, total, s.Wallet.Money);
        }

        /// <summary>
        /// 일괄 주문: 전부 사거나 하나도 안 삽니다. 성공하면 산 분야와 합계를 알리고 장바구니를 비웁니다.
        /// 사정이 바뀐 것이 있으면 그것만 빼고 Unavailable (합계가 달라졌으니 한 번 더 보고 누르게).
        /// </summary>
        public CartResult Checkout(UpgradeRules rules, GameSession s, out List<UpgradeKind> ordered, out int total)
        {
            ordered = new List<UpgradeKind>();
            total = 0;
            if (kinds.Count == 0) return CartResult.Empty;
            if (Prune(rules, s) > 0) return kinds.Count == 0 ? CartResult.Empty : CartResult.Unavailable;

            CartQuote quote = Quote(rules, s);
            if (!quote.Affordable) return CartResult.NotEnoughMoney;

            foreach (UpgradeKind k in new List<UpgradeKind>(kinds))
            {
                if (rules.TryBuy(s, k, out int price) != BuyResult.Ok) continue; // 합계를 미리 확인했으므로 일어나지 않는 길
                ordered.Add(k);
                total += price;
            }
            kinds.Clear();
            Changed?.Invoke();
            return CartResult.Ok;
        }

        static bool Buyable(BuyResult r) => r == BuyResult.Ok || r == BuyResult.NotEnoughMoney;
    }

    /// <summary>한 분야의 배송 단계 (상품 칸 · 장바구니 창의 "주문함 → 도착 → 개봉함" 표시).</summary>
    public enum OrderStep
    {
        /// <summary>주문한 것 없음</summary>
        None = 0,
        /// <summary>주문함 (택배가 오는 중, 초인종 전)</summary>
        Ordered = 1,
        /// <summary>도착 (방에 택배 상자가 와 있음)</summary>
        Arrived = 2,
        /// <summary>개봉함 (오늘 밤 상자를 열어 단계가 오름)</summary>
        Opened = 3,
    }

    /// <summary>배송 단계 읽기 (순수 C#). UpgradeState에는 "주문함"이 따로 없어(주문하면 바로 Arrived, DEC-040 U5) 초인종 여부로 가립니다.</summary>
    public static class OrderSteps
    {
        /// <param name="onTheWay">상자가 아직 초인종을 울리기 전인가 (RoomUpgradeView.OnTheWay)</param>
        public static OrderStep Of(UpgradeState state, UpgradeKind kind, bool onTheWay)
        {
            UpgradeStatus status = state.StatusOf(kind);
            if (status == UpgradeStatus.Ordered) return OrderStep.Ordered;
            if (status == UpgradeStatus.Arrived) return onTheWay ? OrderStep.Ordered : OrderStep.Arrived;
            return state.OpenedTonight(kind) ? OrderStep.Opened : OrderStep.None;
        }

        public static string Label(OrderStep step)
        {
            switch (step)
            {
                case OrderStep.Ordered: return "주문함";
                case OrderStep.Arrived: return "도착";
                case OrderStep.Opened: return "개봉함";
                default: return "";
            }
        }
    }
}
