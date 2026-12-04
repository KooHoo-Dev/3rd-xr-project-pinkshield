using System.Collections.Generic;
using CardShop.Cards;

namespace CardShop.Logic
{
    /// <summary>
    /// 구경하는 손님이 가게 상태를 보고 하는 말 (12-04, customer.tsv shop/EmptyShelf · Messy · Popular). 순수 C#, ShopRemarkRulesTests.
    /// 여기는 어떤 key를 말할지만 고르고, 문장은 대사 TSV. 해당 없으면 null(평소처럼 Browse 대사).
    /// 순서: 팩 선반이 비었음 → 안 치운 청소가 있음 → 오늘 인기 1순위 속성 카드가 판매대에 있음.
    /// </summary>
    public static class ShopRemarkRules
    {
        public const string EmptyShelf = "EmptyShelf", Messy = "Messy", Popular = "Popular";

        /// <summary>구경을 시작할 때 가게 이야기를 할 확률 (해당 상황일 때만). 나머지는 원래 Browse 대사 확률대로</summary>
        public const float Chance = 0.5f;

        public static string BrowseKey(bool shelfEmpty, int pendingCleanups, bool popularOnDisplay) =>
            shelfEmpty ? EmptyShelf : pendingCleanups > 0 ? Messy : popularOnDisplay ? Popular : null;

        /// <summary>판매대 카드 중 오늘 인기 1순위 속성이 있는가 (인기 속성이 없는 날은 false)</summary>
        public static bool PopularOnDisplay(IEnumerable<CardElement> displayed, CardElement primary)
        {
            if (primary == CardElement.None || displayed == null) return false;
            foreach (CardElement e in displayed) if (e == primary) return true;
            return false;
        }
    }
}
