using CardShop.Cards;

namespace CardShop.Logic
{
    /// <summary>
    /// 바인더 등급 필터 + 이름 검색 (PC UI, 순수 C#, BinderFilterTests). 속성 탭 · 정렬과 함께 쓰고, 셋은 서로 독립입니다.
    /// - 등급: 고르면 그 등급 카드만 (안 모은 칸 "?"도 등급은 알 수 있으므로 함께 보임). null이면 모든 등급.
    /// - 이름 검색: 이미 발견한 카드의 이름에서만 찾습니다. 안 모은 카드의 이름이 검색으로 새지 않게 (도감 빈칸 "?"의 재미).
    /// 기본값(default)은 "필터 없음"입니다.
    /// </summary>
    public readonly struct BinderFilter
    {
        /// <summary>화면의 등급 칩 순서 (노말 → 레전더리)</summary>
        public static readonly CardRarity[] Rarities =
        {
            CardRarity.Normal, CardRarity.Rare, CardRarity.SuperRare, CardRarity.Unique, CardRarity.Legendary,
        };

        public readonly CardRarity? Rarity;
        public readonly string Query;

        public BinderFilter(CardRarity? rarity, string query)
        {
            Rarity = rarity;
            Query = query == null ? "" : query.Trim();
        }

        public bool HasQuery => !string.IsNullOrEmpty(Query);
        public bool IsActive => Rarity.HasValue || HasQuery;

        public BinderFilter WithRarity(CardRarity? rarity) => new BinderFilter(rarity, Query);
        public BinderFilter WithQuery(string query) => new BinderFilter(Rarity, query);

        /// <summary>
        /// 이 카드가 필터에 맞나.
        /// <paramref name="discovered"/>: 발견한 카드인가 (null이면 모두 발견한 것으로 봄). 이름 검색은 발견한 카드에만 맞습니다.
        /// </summary>
        public bool Matches(CardData card, System.Func<string, bool> discovered = null)
        {
            if (card == null) return false;
            if (Rarity.HasValue && card.rarity != Rarity.Value) return false;
            if (!HasQuery) return true;
            if (discovered != null && !discovered(card.id)) return false;
            return card.displayName != null && card.displayName.IndexOf(Query, System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>등급 칩을 누를 때마다: 전체 → 노말 → … → 레전더리 → 전체</summary>
        public static CardRarity? NextRarity(CardRarity? current)
        {
            if (!current.HasValue) return Rarities[0];
            int i = System.Array.IndexOf(Rarities, current.Value) + 1;
            return i < Rarities.Length ? Rarities[i] : (CardRarity?)null;
        }

        public static string RarityLabel(CardRarity? rarity)
        {
            if (!rarity.HasValue) return "모든 등급";
            switch (rarity.Value)
            {
                case CardRarity.Normal: return "노말";
                case CardRarity.Rare: return "레어";
                case CardRarity.SuperRare: return "수퍼레어";
                case CardRarity.Unique: return "유니크";
                default: return "레전더리";
            }
        }
    }

    /// <summary>
    /// 바인더가 비었을 때 보여 줄 안내 (Empty State, 순수 C#). 빈 화면 대신 "왜 비었고 무엇을 하면 되는지"를 한 줄로.
    /// 보여 줄 카드가 있으면 null.
    /// </summary>
    public static class BinderEmptyState
    {
        /// <param name="shown">필터 · 탭을 거친 뒤 보이는 카드 수</param>
        public static string Message(BinderFilter filter, BinderTab tab, int shown)
        {
            if (shown > 0) return null;
            if (filter.HasQuery)
                return $"'{filter.Query}' 슬라임을 못 찾았어요\n<size=70%>이미 발견한 카드의 이름만 찾아져요</size>";
            if (filter.Rarity.HasValue)
            {
                string where = tab == BinderTab.All ? "" : $"{BinderTabs.Label(tab)} 속성에는 ";
                return $"{where}{BinderFilter.RarityLabel(filter.Rarity)} 카드가 없어요\n<size=70%>등급을 바꾸거나 속성 탭을 옮겨 보세요</size>";
            }
            return "아직 이 탭에 카드가 없어요";
        }
    }
}
