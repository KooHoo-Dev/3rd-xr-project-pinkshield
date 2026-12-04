using System.Collections.Generic;
using System.Text;
using CardShop.Logic;
using UnityEngine;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 계산 작업 자리의 주문 쪽지 (12-03 UI 개편 ③, 확정 3번: 화면 오른쪽 위 작은 쪽지 — 계산대 시야를 가리지 않음).
    /// 계산 자리에 들어가자마자 보이고 나오면 숨음 (<see cref="CardShop.Interaction.Pc.PcCheckoutInput"/>가 부름).
    /// 물건마다 찍음 · 담음 표시, 합계, 다음에 할 일 한 줄 (찍기 → 담기 → [Space] 결제). 오른쪽 위 [돌아가기] 판 바로 아래.
    /// 글 만들기는 <see cref="Text"/>(순수 계산, PcCheckoutSlipTests).
    /// </summary>
    public sealed class PcCheckoutSlip : MonoBehaviour
    {
        const float FontSize = 22f;
        const float MaxWidth = 380f;
        const float Right = -28f, Top = -112f; // [돌아가기](위 28 · 높이 64) 아래
        static readonly Vector2 Padding = new Vector2(20f, 16f);

        /// <summary>쪽지 한 줄 (물건 하나)</summary>
        public readonly struct Line
        {
            public readonly string Name;
            public readonly int Price;
            public readonly bool Scanned, Bagged;
            public Line(string name, int price, bool scanned, bool bagged) { Name = name; Price = price; Scanned = scanned; Bagged = bagged; }
        }

        HudBox box;
        string shown;
        readonly List<Line> lines = new List<Line>();

        /// <summary>쪽지 아래 가장자리가 화면 위에서 얼마인가 (px, 숨었으면 쪽지 윗줄) — 결제 완료 판이 그 밑에 붙음 (BUG-076)</summary>
        public float BottomFromTop => -Top + (box.Visible ? box.Size.y : 0f);

        public static PcCheckoutSlip Create(Transform parent)
        {
            Canvas canvas = HudKit.NewCanvas(parent, "L1 CheckoutSlip", PcUiLayers.Hud);
            var s = canvas.gameObject.AddComponent<PcCheckoutSlip>();
            var topRight = new Vector2(1f, 1f);
            s.box = new HudBox(canvas.transform, "Slip", topRight, topRight, FontSize, MaxWidth, Padding, true);
            s.box.Root.anchoredPosition = new Vector2(Right, Top);
            return s;
        }

        /// <summary>지금 손님 장바구니로 쪽지를 맞춤 (null = 손님 없음)</summary>
        public void Show(Basket basket)
        {
            lines.Clear();
            if (basket != null)
                foreach (BasketLine l in basket.Lines) lines.Add(new Line(l.Name, l.Price, l.Scanned, l.Bagged));
            string text = Text(basket != null ? lines : null);
            if (text == shown && box.Visible) { box.Tick(1f); return; }
            bool pop = !box.Visible;
            shown = text;
            box.Show(text, "주문", UiTheme.SoftGold, UiTheme.SoftGold, pop);
        }

        public void Hide()
        {
            box.Hide();
            shown = null;
        }

        /// <summary>쪽지 글 (순수 계산). null = 손님 없음</summary>
        public static string Text(IReadOnlyList<Line> items)
        {
            if (items == null || items.Count == 0) return "손님을 기다리는 중";
            var sb = new StringBuilder();
            int total = 0, scanned = 0, bagged = 0;
            foreach (Line l in items)
            {
                total += l.Price;
                if (l.Scanned) scanned++;
                if (l.Bagged) bagged++;
                string mark = l.Bagged ? "<color=#8FD6A8>[담음]</color>" : l.Scanned ? "<color=#E2BE6A>[찍음]</color>" : "<color=#A99BC2>[찍기 전]</color>";
                sb.Append(l.Bagged ? $"<s>{l.Name}</s>" : l.Name).Append("  ").Append(MoneyText.Format(l.Price)).Append("   ").Append(mark).Append('\n');
            }
            sb.Append("합계 <b>").Append(MoneyText.Format(total)).Append("</b>\n");
            if (scanned < items.Count) sb.Append($"다음: E 꾹 · 좌클릭으로 찍기 ({scanned}/{items.Count})");
            else if (bagged < items.Count) sb.Append($"다음: 찍은 물건 좌클릭 → 봉투 ({bagged}/{items.Count})");
            else sb.Append("<color=#8FD6A8>다 담았어요!  [Space] 결제</color>");
            return sb.ToString();
        }
    }
}
