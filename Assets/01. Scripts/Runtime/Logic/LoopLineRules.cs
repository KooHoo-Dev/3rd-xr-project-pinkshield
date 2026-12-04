using CardShop.Cards;
using CardShop.Core;

namespace CardShop.Logic
{
    /// <summary>
    /// 그동안 대사가 비어 있던 구간에서 어떤 묶음을 말할지 (12-04, 대사 TSV 관리). 순수 C#, LoopLineRulesTests.
    /// 문장은 대사 TSV의 (context, key)에 있고, 여기는 key만 고릅니다. null이면 말하지 않음.
    /// - settlement: 정산판이 뜰 때 사장님 한마디 (2일차부터, 1일차는 튜토리얼 settle-1) — key = 퇴근 혼잣말과 같은 "오늘 일한 모습"
    /// - reveal: 카드를 다 넘긴 뒤 알바생 혼잣말 — 수퍼레어 이상 · 새 카드가 많을 때만 (평범한 팩마다 말하면 시끄러움)
    /// - binder: 그날 처음 바인더를 볼 때 혼잣말 (2일차부터, 1일차는 튜토리얼 home-binder)
    /// - final: 마지막 평가 화면 — 사장님 · 알바생 한 줄씩
    /// </summary>
    public static class LoopLineRules
    {
        public const string Settlement = "settlement", Reveal = "reveal", Binder = "binder", Final = "final";
        /// <summary>한 번 넘기기(팩 하나 · 상자 하나)에서 새 카드가 이만큼이면 "새 카드 많음"</summary>
        public const int ManyNew = 3;

        public static string SettlementKey(int day, DayLedger today) =>
            day <= 1 || today == null ? null : EveningLines.WorkMoodFor(today).ToString();

        /// <param name="bestRarity">이번에 넘긴 카드 중 가장 높은 등급 (CardRarity 숫자, 없으면 -1)</param>
        public static string RevealKey(int bestRarity, bool godPack, bool legendaryPack, int newCards)
        {
            if (godPack) return "GodPack";
            if (legendaryPack || bestRarity >= (int)CardRarity.Legendary) return "Legendary";
            if (bestRarity >= (int)CardRarity.Unique) return "Unique";
            if (bestRarity >= (int)CardRarity.SuperRare) return "SuperRare";
            return newCards >= ManyNew ? "ManyNew" : null;
        }

        public static string BinderKey(int day, int dayCount, bool endless, DayLedger today)
        {
            if (day <= 1) return null;
            if (!endless && dayCount > 1 && day >= dayCount) return "LastDay";
            if (today == null || today.packsOpened == 0) return "NoPacks";
            return today.newCards > 0 ? "New" : "Plain";
        }
    }
}
