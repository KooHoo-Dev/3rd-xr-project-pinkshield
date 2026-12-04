using CardShop.Interaction.Pc;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>12-04 복원: PC 바인더에서 카드를 고르면 컴퓨터 [판매 · 진열] 창으로 화면이 넘어감 — 넘어갈 때만 정확히</summary>
    public class PcBinderSalesJumpTests
    {
        [Test]
        public void Jumps_WhenViewingBinderAtHome_AndCardPicked()
        {
            Assert.IsTrue(PcBinderSalesJump.ShouldJump(viewingBinder: true, atHome: true, picked: true, paused: false));
        }

        [Test]
        public void NoJump_OutsideBinderView_OrAwayFromHome_OrPaused_OrNoCard()
        {
            Assert.IsFalse(PcBinderSalesJump.ShouldJump(false, true, true, false), "모니터 · 걷는 중 (중복 전환 없음)");
            Assert.IsFalse(PcBinderSalesJump.ShouldJump(true, false, true, false), "집이 아님 (가게 · 퇴근 후)");
            Assert.IsFalse(PcBinderSalesJump.ShouldJump(true, true, false, false), "선택 해제");
            Assert.IsFalse(PcBinderSalesJump.ShouldJump(true, true, true, true), "일시정지 메뉴 위");
        }
    }
}
