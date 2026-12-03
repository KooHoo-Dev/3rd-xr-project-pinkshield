using CardShop.Interaction.Pc;
using CardShop.UI.Hud;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>12-03 UI 개편 ③: 계산 자리 — 키 뜻(PcStationKeys) · 물건 다루기 상태(PcCheckoutFlow) · 주문 쪽지 글</summary>
    public class PcCheckoutFlowTests
    {
        static PcRawKeys Keys(bool left = false, bool right = false, bool e = false, bool f = false, bool space = false) =>
            new PcRawKeys(left, left, right, right, e, e, f, f, space, space);

        // ---------------------------------------------------------------- 키 뜻
        [Test]
        public void Keys_Checkout_FIgnored_SpaceNotUse_ENotGrab()
        {
            PcKeyMeaning f = PcStationKeys.Map(PcStationKind.Checkout, Keys(f: true));
            Assert.IsFalse(f.UseDown || f.UseHeld || f.ClickDown, "계산 자리에서 F는 아무 일도 안 함");
            PcKeyMeaning space = PcStationKeys.Map(PcStationKind.Checkout, Keys(space: true));
            Assert.IsFalse(space.UseDown || space.UseHeld, "Space는 결제 전용 (쓰기 아님)");
            PcKeyMeaning e = PcStationKeys.Map(PcStationKind.Checkout, Keys(e: true));
            Assert.IsFalse(e.GrabDown || e.GrabHeld, "E는 집기가 아님");
            Assert.IsTrue(e.ScannerWanted && e.ToolMode, "E = 스캐너 들기");
            PcKeyMeaning left = PcStationKeys.Map(PcStationKind.Checkout, Keys(left: true));
            Assert.IsTrue(left.UseDown && left.ClickDown, "좌클릭 = 스캔 · 담기");
            Assert.IsTrue(PcStationKeys.Map(PcStationKind.Checkout, Keys(right: true)).GrabDown, "우클릭은 그대로 (나가기는 PcFocusView가 먼저)");
        }

        [Test]
        public void Keys_Elsewhere_FpsDefaults()
        {
            foreach (PcStationKind? kind in new PcStationKind?[] { null, PcStationKind.PackTear, PcStationKind.Rack })
            {
                Assert.IsTrue(PcStationKeys.Map(kind, Keys(e: true)).GrabDown, $"{kind}: E = 집기");
                Assert.IsTrue(PcStationKeys.Map(kind, Keys(right: true)).GrabDown, $"{kind}: 우클릭 = 집기");
                Assert.IsTrue(PcStationKeys.Map(kind, Keys(space: true)).UseHeld, $"{kind}: Space = 쓰기 (팩 뜯기 꾹)");
                Assert.IsTrue(PcStationKeys.Map(kind, Keys(f: true)).ClickDown, $"{kind}: F = 쓰기 · 넣기");
                Assert.IsFalse(PcStationKeys.Map(kind, Keys(e: true)).ScannerWanted, $"{kind}: 스캐너 키 아님");
            }
        }

        // ---------------------------------------------------------------- 물건 다루기
        [Test]
        public void Flow_OutsideDoesNothing()
        {
            var f = new PcCheckoutFlow();
            Assert.IsFalse(f.Press(true, true, false, false));
            Assert.AreEqual(PcCheckoutAction.None, f.Release(true, true));
            Assert.IsFalse(f.WantsPay(true), "자리 밖 Space는 결제 아님");
        }

        [Test]
        public void Flow_ClickScannedItem_ToBag_UnscannedNotice()
        {
            var f = new PcCheckoutFlow();
            f.Enter();
            Assert.IsTrue(f.Press(true, true, false, false));
            Assert.AreEqual(PcCheckoutAction.ToBag, f.Release(false, true), "찍은 물건 클릭 = 봉투로");
            Assert.IsTrue(f.Press(true, false, false, false));
            Assert.AreEqual(PcCheckoutAction.NoticeScanFirst, f.Release(false, false), "안 찍은 물건 클릭 = 안내");
            Assert.AreEqual(PcCheckoutFlow.State.Ready, f.Now);
        }

        [Test]
        public void Flow_ScannerInHand_UnscannedClickIsScanNotPickup()
        {
            var f = new PcCheckoutFlow();
            f.Enter();
            Assert.IsFalse(f.Press(true, false, false, true), "스캐너를 든 채 안 찍은 물건 = 스캔 (건드리지 않음)");
            Assert.IsTrue(f.Press(true, true, false, true), "찍은 물건은 스캐너를 든 채로도 봉투로");
            Assert.IsFalse(f.Press(true, true, true, false), "이미 담은 물건은 안 잡음");
        }

        [Test]
        public void Flow_Drag_OverBagOrHome()
        {
            var f = new PcCheckoutFlow();
            f.Enter();
            f.Press(true, false, false, false);
            Assert.IsFalse(f.Move(false), "끄는 거리 전");
            Assert.IsTrue(f.Move(true));
            Assert.AreEqual(PcCheckoutAction.ToBag, f.Release(true, false), "봉투 위에 놓음 (담기 판정은 CheckoutCounter)");
            f.Press(true, true, false, false);
            f.Move(true);
            Assert.AreEqual(PcCheckoutAction.SnapHome, f.Release(false, true), "다른 데 놓음 = 제자리");
        }

        [Test]
        public void Flow_ExitClearsAndPayOnlyInside()
        {
            var f = new PcCheckoutFlow();
            f.Enter();
            Assert.IsTrue(f.WantsPay(true));
            f.Press(true, true, false, false);
            f.Exit();
            Assert.AreEqual(PcCheckoutFlow.State.Outside, f.Now);
            Assert.AreEqual(PcCheckoutAction.None, f.Release(true, true), "나간 뒤 뗀 클릭은 아무 일 없음");
        }

        // ---------------------------------------------------------------- 주문 쪽지
        [Test]
        public void Slip_ShowsProgressAndNextStep()
        {
            Assert.AreEqual("손님을 기다리는 중", PcCheckoutSlip.Text(null));
            var lines = new[]
            {
                new PcCheckoutSlip.Line("불꽃 팩", 10, true, true),
                new PcCheckoutSlip.Line("봉투", 5, false, false),
            };
            string s = PcCheckoutSlip.Text(lines);
            StringAssert.Contains("[담음]", s);
            StringAssert.Contains("[찍기 전]", s);
            StringAssert.Contains("(1/2)", s);
            StringAssert.Contains("찍기", s);
            StringAssert.DoesNotContain("✓", s, "글꼴에 없을 수 있는 기호는 안 씀");

            string done = PcCheckoutSlip.Text(new[] { new PcCheckoutSlip.Line("봉투", 5, true, true) });
            StringAssert.Contains("[Space] 결제", done);
        }
    }
}
