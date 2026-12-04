using UnityEngine;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 아래 말풍선 줄(사장님 · 혼잣말)과 계산 자리 [Space] 결제 완료 판의 자리 (BUG-076, 순수 계산).
    /// - 평소: 사장님 말풍선은 화면 아래 가운데 (예전 그대로).
    /// - 계산 자리: 화면 가운데 아래가 계산대 · 바코드 · 봉투 자리라, 말풍선은 왼쪽 아래 구석으로 조금 작게,
    ///   결제 완료 판은 오른쪽 아래 구석으로 작게 → 둘이 겹치지 않고 스캔 시야도 비움.
    /// 크기는 1080p 기준 px. 맨 아래 키 줄(PcKeyDock, 아래 14px)보다 위에 둠.
    /// </summary>
    public static class PcSubtitleLayout
    {
        public const float Bottom = 84f;          // 화면 아래에서 (키 줄 위)
        public const float Gap = 22f;             // 사장님 줄과 혼잣말 줄 사이 (이름표 칩 높이 반 포함)

        // 계산 자리 사장님 말풍선: 왼쪽 아래, 글자 29 → 25 · 최대 폭 1080 → 520 (4:3 화면에서도 가운데 1/5에 닿지 않게)
        public const float CheckoutLeft = 32f;
        public const float CheckoutFontSize = 25f;
        public const float CheckoutMaxWidth = 520f;

        // [Space] 결제 완료 판: 오른쪽 아래 (예전: 아래 가운데 y 130, 760×96, 글자 44)
        public const float PayRight = 40f;
        public const float PayWidth = 420f;
        public const float PayHeight = 76f;
        public const float PayFontSize = 36f;

        /// <summary>사장님 말풍선 · 혼잣말 줄이 붙는 화면 기준점 (anchor = pivot)</summary>
        public static Vector2 Anchor(bool checkout) => checkout ? Vector2.zero : new Vector2(0.5f, 0f);

        public static float FontSize(bool checkout) => checkout ? CheckoutFontSize : PcBossLineStyle.FontSize;

        public static float MaxWidth(bool checkout) => checkout ? CheckoutMaxWidth : PcBossLineStyle.MaxWidth;

        /// <summary>사장님 말풍선 자리 (Anchor 기준)</summary>
        public static Vector2 LinePosition(bool checkout) => new Vector2(checkout ? CheckoutLeft : 0f, Bottom);

        /// <summary>혼잣말 줄 자리: 사장님 말풍선이 떠 있으면 그 위</summary>
        public static Vector2 TalkPosition(bool checkout, bool lineVisible, float lineHeight) =>
            new Vector2(checkout ? CheckoutLeft : 0f, lineVisible ? Bottom + lineHeight + Gap : Bottom);

        /// <summary>결제 완료 판: 오른쪽 아래 기준점 · 피벗 (1, 0)과 그 자리</summary>
        public static readonly Vector2 PayAnchor = new Vector2(1f, 0f);
        public static Vector2 PayPosition => new Vector2(-PayRight, Bottom);

        /// <summary>점검용: 계산 자리 사장님 말풍선 사각형 (캔버스 px, 왼쪽 아래 원점)</summary>
        public static Rect CheckoutLineRect(Vector2 size) =>
            new Rect(CheckoutLeft, Bottom, Mathf.Min(size.x, CheckoutMaxWidth), size.y);

        /// <summary>점검용: 캔버스 가로 canvasWidth에서 결제 완료 판 사각형</summary>
        public static Rect PayRect(float canvasWidth) =>
            new Rect(canvasWidth - PayRight - PayWidth, Bottom, PayWidth, PayHeight);
    }
}
