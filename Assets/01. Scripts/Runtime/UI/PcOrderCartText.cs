using CardShop.Logic;

namespace CardShop.UI
{
    /// <summary>
    /// PC SlimeOS 장바구니 창의 문구 (순수 계산, PcOrderCartTextTests). 값은 <see cref="OrderCart"/> · <see cref="OrderSteps"/> 그대로.
    /// </summary>
    public static class PcOrderCartText
    {
        public const string Header = "장바구니 · 배송 관리";
        public const string EmptyCart = "담은 상품이 없어요\n상품 칸의 [담기]를 눌러 보세요";
        public const string NoDelivery = "배송 중인 상품이 없어요";

        /// <summary>합계 두 줄: 총 발주 금액 · 주문 후 예상 잔액 (모자라면 빨갛게)</summary>
        public static string Summary(CartQuote q)
        {
            int after = q.AfterBalance;
            string afterText = after < 0 ? $"<color={PcUiTone.MinusHex}>{MoneyText.Format(after)} (모자라요)</color>" : MoneyText.Format(after);
            return $"총 발주 금액  <b>{MoneyText.Format(q.Total)}</b>\n주문 후 예상 잔액  <b>{afterText}</b>";
        }

        /// <summary>장바구니 한 줄: 이름 · 가격</summary>
        public static string Row(string name, int price) => $"{name}  <color={PcUiTone.GoldHex}>{MoneyText.Format(price)}</color>";

        /// <summary>일괄 발주 버튼 글자</summary>
        public static string CheckoutLabel(CartQuote q) => q.Count > 0 ? $"일괄 발주하기 ({q.Count})" : "일괄 발주하기";

        /// <summary>"주문함 → 도착 → 개봉함" 띠. 지금 단계만 노란 띠 · 굵게, 지난 단계는 보통, 아직 안 온 단계는 흐리게</summary>
        public static string Strip(OrderStep step)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 1; i <= 3; i++)
            {
                var s = (OrderStep)i;
                string label = OrderSteps.Label(s);
                if (i > 1) sb.Append($" <color={PcUiTone.MutedHex}>→</color> ");
                if (s == step) sb.Append($"<mark={PcUiTone.RibbonMark}><b><color={PcUiTone.GoldHex}> {label} </color></b></mark>");
                else if (i < (int)step) sb.Append(label);
                else sb.Append($"<color={PcUiTone.MutedHex}>{label}</color>");
            }
            return sb.ToString();
        }

        /// <summary>배송 한 줄: 이름 + 띠</summary>
        public static string Delivery(string name, OrderStep step) => $"<b>{name}</b>\n<size=85%>{Strip(step)}</size>";

        /// <summary>일괄 발주 결과 문구</summary>
        public static string Result(CartResult r, int count, int total)
        {
            switch (r)
            {
                case CartResult.Ok: return $"{count}개 발주 완료 {MoneyText.Signed(-total)} · 오늘 밤 택배로 와요";
                case CartResult.Empty: return "담은 상품이 없어요";
                case CartResult.NotEnoughMoney: return "돈이 모자라요 — 몇 개를 빼 주세요";
                default: return "그사이 살 수 없게 된 상품을 뺐어요 — 합계를 다시 보고 눌러 주세요";
            }
        }

        /// <summary>[담기] 버튼 글자: 담겼으면 "빼기", 주문할 수 없으면 비움(버튼 꺼짐)</summary>
        public static string ToggleLabel(bool inCart, bool orderable) => !orderable ? "—" : inCart ? "빼기" : "담기";

        /// <summary>담기 실패 이유 (이미 주문 중 · 최고 단계)</summary>
        public static string ToggleDenied(BuyResult r, string name) =>
            r == BuyResult.Pending ? $"{name}: 이미 주문한 택배가 오는 중이에요" :
            r == BuyResult.MaxLevel ? $"{name}: 이미 최고 단계예요" : $"{name}: 담을 수 없어요";
    }
}
