using CardShop.Core;
using CardShop.Logic;
using CardShop.UI;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>
    /// PC 전용 시안 덮개 (DEC-052): SlimeOS 장바구니 문구 · 배송 단계 띠, 바인더 판 칸 수 · 여유분 문구, 휴식 메뉴 제목 옆 날짜 · 시각, 버튼 두께 색.
    /// 화면은 Play로 확인하고, 여기서는 순수 계산만.
    /// </summary>
    public class PcPortUiLayerTests
    {
        // ---------------------------------------------------------------- SlimeOS 장바구니
        [Test]
        public void CartSummary_ShowsTotalAndBalance_RedWhenShort()
        {
            string ok = PcOrderCartText.Summary(new CartQuote(2, 120, 215));
            StringAssert.Contains("총 발주 금액", ok);
            StringAssert.Contains("$120", ok);
            StringAssert.Contains("$95", ok, "주문 후 예상 잔액 = 215 − 120");
            StringAssert.DoesNotContain(PcUiTone.MinusHex, ok);

            string poor = PcOrderCartText.Summary(new CartQuote(1, 300, 215));
            StringAssert.Contains(PcUiTone.MinusHex, poor, "모자라면 빨갛게");
            StringAssert.Contains("$85", poor);
            StringAssert.Contains("모자라요", poor);
        }

        [Test]
        public void CheckoutLabel_CountsItems()
        {
            Assert.AreEqual("일괄 발주하기", PcOrderCartText.CheckoutLabel(new CartQuote(0, 0, 100)));
            Assert.AreEqual("일괄 발주하기 (3)", PcOrderCartText.CheckoutLabel(new CartQuote(3, 90, 100)));
        }

        [Test]
        public void Strip_HighlightsOnlyCurrentStep_InOrder()
        {
            string s = PcOrderCartText.Strip(OrderStep.Arrived);
            int a = s.IndexOf("주문함", System.StringComparison.Ordinal);
            int b = s.IndexOf("도착", System.StringComparison.Ordinal);
            int c = s.IndexOf("개봉함", System.StringComparison.Ordinal);
            Assert.IsTrue(a >= 0 && a < b && b < c, "주문함 → 도착 → 개봉함 순서");
            Assert.AreEqual(1, Count(s, "<mark="), "지금 단계 하나만 띠");
            StringAssert.Contains("<mark=" + PcUiTone.RibbonMark + "><b><color=" + PcUiTone.GoldHex + "> 도착 ", s);
            StringAssert.Contains($"<color={PcUiTone.MutedHex}>개봉함</color>", s, "아직 안 온 단계는 흐리게");
            StringAssert.DoesNotContain($"<color={PcUiTone.MutedHex}>주문함", s, "지난 단계는 보통 글자");
        }

        [Test]
        public void Result_And_Toggle_Texts()
        {
            StringAssert.Contains("2개 발주 완료", PcOrderCartText.Result(CartResult.Ok, 2, 120));
            StringAssert.Contains("−$120", PcOrderCartText.Result(CartResult.Ok, 2, 120));
            StringAssert.Contains("모자라", PcOrderCartText.Result(CartResult.NotEnoughMoney, 0, 0));
            StringAssert.Contains("다시", PcOrderCartText.Result(CartResult.Unavailable, 0, 0));
            Assert.AreEqual("담기", PcOrderCartText.ToggleLabel(false, true));
            Assert.AreEqual("빼기", PcOrderCartText.ToggleLabel(true, true));
            Assert.AreEqual("—", PcOrderCartText.ToggleLabel(false, false));
            StringAssert.Contains("오는 중", PcOrderCartText.ToggleDenied(BuyResult.Pending, "책상"));
            StringAssert.Contains("최고 단계", PcOrderCartText.ToggleDenied(BuyResult.MaxLevel, "책상"));
        }

        // ---------------------------------------------------------------- 바인더 옆 판매 판
        [Test]
        public void BinderBar_SlotsAndSpareTexts()
        {
            string slots = BinderSellBar.SlotsText(2, 4, 1, 3);
            StringAssert.Contains("판매 등록 <b>2 / 4칸</b>", slots);
            StringAssert.Contains("진열장 <b>1 / 3칸</b>", slots);

            StringAssert.Contains("한 번 더", BinderSellBar.SpareQuoteText("레어 이하", 5, 30));
            StringAssert.Contains("+$30", BinderSellBar.SpareQuoteText("레어 이하", 5, 30));
            StringAssert.Contains("없어요", BinderSellBar.SpareQuoteText("레어 이하", 0, 0));
            StringAssert.Contains("값이 없어요", BinderSellBar.SpareQuoteText("레어 이하", 3, 0));
            StringAssert.Contains("5장 판매", BinderSellBar.SpareText(SpareResult.Ok, "레어 이하", 5, 30));
            StringAssert.Contains("없어요", BinderSellBar.SpareText(SpareResult.NothingToSell, "레어 이하", 0, 0));
            StringAssert.Contains("여유분 정리", BinderSellBar.SellText(false, "x", 0), "낱장 매입가가 없으면 바인더 안의 여유분 정리로 안내 (모니터 왕복 없음)");
        }

        // ---------------------------------------------------------------- 휴식 메뉴 제목 옆 날짜 · 시각
        [Test]
        public void PauseStamp_ByPhase()
        {
            Assert.AreEqual("3일차 17:42", PcMockupDress.StampText(3, GamePhaseId.Business, "17:42"));
            Assert.AreEqual("3일차 영업 중", PcMockupDress.StampText(3, GamePhaseId.Business, null));
            Assert.AreEqual("3일차 · 집", PcMockupDress.StampText(3, GamePhaseId.Home, null));
            Assert.AreEqual("2일차", PcMockupDress.StampText(2, GamePhaseId.AfterHours, null));
        }

        // ---------------------------------------------------------------- 버튼 두께 색
        [Test]
        public void ButtonDepth_FollowsButtonColor()
        {
            Assert.AreEqual(PcUiTone.PinkShadow, PcUiTone.DepthFor(UiTheme.ButtonPrimary));
            Assert.AreEqual(PcUiTone.PinkShadow, PcUiTone.DepthFor(PcUiTone.Pink));
            Assert.AreEqual(PcUiTone.CreamShadow, PcUiTone.DepthFor(UiTheme.Paper));
            Assert.AreEqual(PcUiTone.PurpleShadow, PcUiTone.DepthFor(PcUiTone.Purple));
            Assert.AreEqual(PcUiTone.PurpleShadow, PcUiTone.DepthFor(UiTheme.ButtonNormal));
        }

        static int Count(string s, string part)
        {
            int n = 0;
            for (int i = s.IndexOf(part, System.StringComparison.Ordinal); i >= 0; i = s.IndexOf(part, i + 1, System.StringComparison.Ordinal)) n++;
            return n;
        }
    }
}
