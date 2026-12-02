using System;
using System.Collections.Generic;
using CardShop.Cards;

namespace CardShop.Logic
{
    /// <summary>바인더 정렬 (11-20 플레이 피드백 F1, Q4: 둘만). PC 화면은 판매가 · 보유 수량을 더해 넷을 돌려 씁니다.</summary>
    public enum BinderSortOrder
    {
        Dex = 0,     // 도감순 (카드 DB 순서)
        Rarity = 1,  // 레어도순: 높은 등급부터, 같은 등급 안에서는 도감순
        Price = 2,   // 판매가 높은순 (기준가), 같으면 도감순 — PC
        Count = 3,   // 보유 수량 많은순, 같으면 도감순 — PC
    }

    /// <summary>
    /// 바인더 정렬 규칙 (순수 C#, BinderSortTests). 속성 탭 · 등급 필터 · 이름 검색으로 거른 카드를 정렬해 BinderLayout에 넘길 ID 목록을 만듭니다.
    /// 도감 번호(칸에 쓰는 번호)는 정렬과 상관없이 도감순 그대로입니다 (BinderCursor.NumberOf).
    /// </summary>
    public static class BinderSort
    {
        /// <summary>VR: 누를 때마다 도감순 ⇄ 레어도순 (예전 그대로).</summary>
        public static BinderSortOrder Next(BinderSortOrder order) =>
            order == BinderSortOrder.Dex ? BinderSortOrder.Rarity : BinderSortOrder.Dex;

        /// <summary>PC: 도감순 → 레어도순 → 판매가순 → 보유 수량순 → 도감순</summary>
        public static BinderSortOrder NextExtended(BinderSortOrder order) => (BinderSortOrder)(((int)order + 1) % 4);

        /// <summary>버튼 글자 = 지금 정렬.</summary>
        public static string Label(BinderSortOrder order)
        {
            switch (order)
            {
                case BinderSortOrder.Rarity: return "레어도순";
                case BinderSortOrder.Price: return "판매가순";
                case BinderSortOrder.Count: return "수량순";
                default: return "도감순";
            }
        }

        /// <summary>탭 · 필터에 맞는 카드 ID를 정렬해서. 비어 있는(null) 카드는 뺍니다.</summary>
        /// <param name="owned">있으면 가진 카드를 앞으로, 안 가진 카드(빈 칸)는 뒤로 — 각 무리 안의 순서는 그대로 (11-21 2차 V4)</param>
        /// <param name="filter">등급 필터 · 이름 검색 (기본값 = 없음)</param>
        /// <param name="discovered">이름 검색이 맞출 수 있는(발견한) 카드. 비우면 모두</param>
        /// <param name="countOf">보유 수량 (수량순 정렬에만 씀)</param>
        public static List<string> Ids(IEnumerable<CardData> cardsInOrder, BinderTab tab, BinderSortOrder order, Func<string, bool> owned = null,
            BinderFilter filter = default, Func<string, bool> discovered = null, Func<string, int> countOf = null)
        {
            var picked = new List<(CardData card, int dex)>();
            if (cardsInOrder != null)
            {
                int dex = 0;
                foreach (CardData c in cardsInOrder)
                {
                    if (c == null) continue;
                    if (BinderTabs.Contains(tab, c.element) && filter.Matches(c, discovered)) picked.Add((c, dex));
                    dex++;
                }
            }

            // List.Sort는 안정 정렬이 아니므로 같은 값은 도감순으로 직접 가림
            Comparison<(CardData card, int dex)> compare = null;
            if (order == BinderSortOrder.Rarity)
                compare = (a, b) => Then(((int)b.card.rarity).CompareTo((int)a.card.rarity), a.dex, b.dex);     // 높은 등급 먼저
            else if (order == BinderSortOrder.Price)
                compare = (a, b) => Then(b.card.basePrice.CompareTo(a.card.basePrice), a.dex, b.dex);           // 비싼 것 먼저
            else if (order == BinderSortOrder.Count && countOf != null)
                compare = (a, b) => Then(countOf(b.card.id).CompareTo(countOf(a.card.id)), a.dex, b.dex);       // 많이 가진 것 먼저
            if (compare != null) picked.Sort(compare);

            var ids = new List<string>(picked.Count);
            foreach ((CardData card, int _) in picked) if (owned == null || owned(card.id)) ids.Add(card.id);
            if (owned != null) foreach ((CardData card, int _) in picked) if (!owned(card.id)) ids.Add(card.id);
            return ids;
        }

        static int Then(int primary, int dexA, int dexB) => primary != 0 ? primary : dexA.CompareTo(dexB);
    }
}
