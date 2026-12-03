using System.Collections.Generic;
using UnityEngine;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 말풍선 한 가지 모양 (12-03 밤, Play 피드백: 손님 말풍선이 크고 혼잣말과 모양이 달라 누가 말하는지 헷갈림).
    /// 흰 바탕 · 잉크 글자 · 잉크 테 + 왼쪽 위 이름표(손님 분홍 · 사장님 금 · 혼잣말 하늘). 손님 · 사장님 · 혼잣말이 모두 같은 판을 씀.
    /// 흰 판은 VR 눈 편한 색 기준의 예외: 화면에 작게만 뜨는 말풍선이라 사용자가 흰색 유지를 정함.
    /// </summary>
    public static class PcTalkStyle
    {
        public const float FontSize = 21f;      // 예전 손님 말풍선(월드 글자 4cm, 가까이서 화면 높이 약 5%)보다 작게
        public const float MaxWidth = 440f;
        public static readonly Vector2 Padding = new Vector2(18f, 13f);
        public static readonly Color Fill = Color.white;
        public static readonly Color Text = new Color(0.1f, 0.1f, 0.22f);
        public static readonly Color Line = UiTheme.SoftInkLine;
        static readonly Color SelfTag = new Color(0.82f, 0.847f, 1f); // BubbleStyle.Self 이름표와 같은 하늘

        public static string Label(PcTalker who) => who == PcTalker.Customer ? "손님" : who == PcTalker.Boss ? "사장님" : "혼잣말";
        public static Color Tag(PcTalker who) => who == PcTalker.Customer ? UiTheme.SoftPink : who == PcTalker.Boss ? UiTheme.SoftGold : SelfTag;

        /// <summary>HudBox 하나를 PC 말풍선으로 (만든 뒤 한 번)</summary>
        public static HudBox NewBox(Transform canvas, string name, Vector2 anchor, Vector2 pivot) =>
            Painted(new HudBox(canvas, name, anchor, pivot, FontSize, MaxWidth, Padding, true));

        static HudBox Painted(HudBox b)
        {
            b.Paint(Fill, Text);
            return b;
        }

        public static void Show(HudBox box, PcTalker who, string text) => box.Show(text, Label(who), Tag(who), Line);
    }

    public enum PcTalker { Customer, Boss, Self }

    /// <summary>
    /// PC 말풍선 자리 (순수 계산, PcTalkBubbleTests). 화면 px · 왼쪽 아래 원점(Unity 화면 좌표).
    /// 화자 머리 위(anchor)에 꼬리 끝을 두고 판은 그 위 가운데. 화면 밖으로 나가지 않게 둘레 margin 안으로, 위쪽 topReserve 띠는 비움.
    /// 왼쪽 위 SLIME PAY 카드 · 할 일 판처럼 피할 사각형(avoid)과 겹치면 오른쪽이나 아래 중 덜 움직이는 쪽으로 비킴.
    /// 판이 머리에서 떨어지면 꼬리는 숨김(엉뚱한 곳을 가리키지 않게).
    /// </summary>
    public static class PcTalkPlacement
    {
        public const float Gap = 14f;          // 머리 위 → 판 아래 (꼬리 길이)
        const float TailInset = 16f;           // 꼬리가 판 모서리에 붙지 않게

        public static Rect Place(Vector2 anchor, Vector2 size, Vector2 screen, IReadOnlyList<Rect> avoid,
            float margin, float topReserve, out bool tail)
        {
            float x = Mathf.Clamp(anchor.x - size.x * 0.5f, margin, Mathf.Max(margin, screen.x - margin - size.x));
            float y = Mathf.Clamp(anchor.y + Gap, margin, Mathf.Max(margin, screen.y - topReserve - size.y));
            var r = new Rect(x, y, size.x, size.y);
            if (avoid != null)
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 0; i < avoid.Count; i++)
                    {
                        Rect a = avoid[i];
                        if (a.width <= 0f || !r.Overlaps(Grow(a, margin))) continue;
                        float right = a.xMax + margin, down = a.yMin - margin - size.y;
                        float costRight = right + size.x <= screen.x - margin ? right - r.x : float.MaxValue;
                        float costDown = down >= margin ? r.y - down : float.MaxValue;
                        if (costRight == float.MaxValue && costDown == float.MaxValue) continue;
                        if (costRight <= costDown) r.x = right; else r.y = down;
                    }
            tail = Mathf.Abs(r.yMin - (anchor.y + Gap)) < 1f && anchor.x >= r.xMin + TailInset && anchor.x <= r.xMax - TailInset;
            return r;
        }

        static Rect Grow(Rect a, float by) => new Rect(a.x - by, a.y - by, a.width + by * 2f, a.height + by * 2f);
    }
}
