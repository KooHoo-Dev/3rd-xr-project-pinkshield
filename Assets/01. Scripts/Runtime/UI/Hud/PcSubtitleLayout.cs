using UnityEngine;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 말풍선 줄(사장님 · 혼잣말)과 계산 자리 [Space] 결제 완료 판의 자리 (BUG-076, 순수 계산).
    /// - 평소: 사장님 말풍선은 화면 아래 가운데 (예전 그대로).
    /// - 계산 자리: 화면 아래쪽은 포스기 · 계산대 · 바코드 · 봉투 자리라 비움.
    ///   말풍선은 왼쪽 위 SLIME PAY 카드(와 다음 할 일 줄) 바로 아래로 조금 작게,
    ///   결제 완료 판은 오른쪽 위 주문 쪽지 바로 아래로 작게 → 둘이 겹치지 않고 스캔 시야도 비움.
    /// 크기는 1080p 기준 px (캔버스 세로 기준). "위에서"는 화면 위 가장자리에서 아래로 잰 거리.
    /// </summary>
    public static class PcSubtitleLayout
    {
        public const float Bottom = 84f;          // 평소: 화면 아래에서 (키 줄 위)
        public const float Gap = 22f;             // 사장님 줄과 혼잣말 줄 사이 (이름표 칩 높이 반 포함)
        public const float StackGap = 26f;        // 위 판 아래로 띄우는 틈 (이름표 칩이 위로 걸치는 만큼, PcStatusBar와 같게)

        // 계산 자리 사장님 말풍선: SLIME PAY 카드 아래, 글자 29 → 25 · 최대 폭 1080 → 520 (4:3 화면에서도 가운데 1/5에 닿지 않게)
        public const float CheckoutLeft = 32f;
        public const float CheckoutFontSize = 25f;
        public const float CheckoutMaxWidth = 520f;

        // [Space] 결제 완료 판: 주문 쪽지 아래, 쪽지와 같은 오른쪽 줄 · 폭 (예전: 아래 가운데 y 130, 760×96, 글자 44)
        public const float PayRight = 28f;
        public const float PayWidth = 380f;
        public const float PayHeight = 64f;
        public const float PayFontSize = 32f;
        public const float PayGap = 16f;

        /// <summary>사장님 말풍선 · 혼잣말 줄이 붙는 화면 기준점 (anchor = pivot)</summary>
        public static Vector2 Anchor(bool checkout) => checkout ? new Vector2(0f, 1f) : new Vector2(0.5f, 0f);

        public static float FontSize(bool checkout) => checkout ? CheckoutFontSize : PcBossLineStyle.FontSize;

        public static float MaxWidth(bool checkout) => checkout ? CheckoutMaxWidth : PcBossLineStyle.MaxWidth;

        /// <summary>위에 붙은 판(왼쪽 위 기준 · 피벗)의 아래 가장자리가 위에서 얼마인가</summary>
        public static float BottomFromTop(Vector2 anchoredPosition, Vector2 size) => -anchoredPosition.y + size.y;

        /// <summary>사장님 말풍선 자리. aboveBottom = 계산 자리에서 그 위 판들 중 가장 아래 가장자리 (위에서)</summary>
        public static Vector2 LinePosition(bool checkout, float aboveBottom) =>
            checkout ? new Vector2(CheckoutLeft, -(aboveBottom + StackGap)) : new Vector2(0f, Bottom);

        /// <summary>혼잣말 줄 자리: 평소엔 사장님 말풍선 위, 계산 자리에선 그 아래 (말풍선이 떠 있을 때)</summary>
        public static Vector2 TalkPosition(bool checkout, bool lineVisible, float lineHeight, float aboveBottom)
        {
            float shift = lineVisible ? lineHeight + Gap : 0f;
            return checkout ? new Vector2(CheckoutLeft, -(aboveBottom + StackGap + shift)) : new Vector2(0f, Bottom + shift);
        }

        /// <summary>결제 완료 판: 오른쪽 위 기준점 · 피벗, 주문 쪽지 아래 가장자리(위에서) 밑에</summary>
        public static readonly Vector2 PayAnchor = new Vector2(1f, 1f);
        public static Vector2 PayPosition(float slipBottom) => new Vector2(-PayRight, -(slipBottom + PayGap));

        /// <summary>점검용: 캔버스 크기 안에서 계산 자리 사장님 말풍선 사각형 (왼쪽 아래 원점)</summary>
        public static Rect CheckoutLineRect(Vector2 canvas, float aboveBottom, Vector2 size)
        {
            float top = canvas.y - aboveBottom - StackGap;
            return new Rect(CheckoutLeft, top - size.y, Mathf.Min(size.x, CheckoutMaxWidth), size.y);
        }

        /// <summary>점검용: 결제 완료 판 사각형 (왼쪽 아래 원점)</summary>
        public static Rect PayRect(Vector2 canvas, float slipBottom)
        {
            float top = canvas.y - slipBottom - PayGap;
            return new Rect(canvas.x - PayRight - PayWidth, top - PayHeight, PayWidth, PayHeight);
        }
    }
}
