using UnityEngine;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 아래 사장님 말풍선 모양 (12-04, 사용자 요청: 흰 판 → 예전 보라 판으로 되돌리고 글자 약 1.2배).
    /// 짙은 보라 바탕 · 미색 글자 · 금 테 + "사장님" 금 이름표. 혼잣말 · 손님 말풍선은 흰 판(<see cref="PcTalkStyle"/>) 그대로.
    /// 크기는 1080p 기준 px. 글자 24 → 29 (×1.21), 여백 · 최대 폭도 같은 비율로 늘려 줄바꿈 자리 · 위아래 숨 쉴 틈이 그대로.
    /// </summary>
    public static class PcBossLineStyle
    {
        public const float FontSize = 29f;
        public const float MaxWidth = 1080f;
        public static readonly Vector2 Padding = new Vector2(31f, 22f);

        public static readonly Color Fill = UiTheme.CardBack;
        public static readonly Color Text = UiTheme.SoftText;
        public static readonly Color Edge = UiTheme.SoftGold;

        /// <summary>밝은 판용 진한 글자색 · 강조색을 어두운 판에서 읽히는 밝은 색으로</summary>
        public static string ForDarkPanel(string rich)
        {
            if (string.IsNullOrEmpty(rich)) return rich;
            return CardShop.UI.PaperBubble.EmphasisByColor(rich)
                .Replace(CardShop.UI.PaperBubble.Emphasis, "#FF9CC6")
                .Replace("#C23A47", "#FF8A94")
                .Replace("#ED5C99", "#FF9CC6");
        }
    }
}
