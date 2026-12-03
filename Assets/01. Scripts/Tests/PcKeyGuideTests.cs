using System.Linq;
using CardShop.Core;
using CardShop.Interaction.Pc;
using CardShop.Tutorial;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>12-03 UI 개편 1단계: 화면 아래 키 줄 — 자리 고르기 순서와 실제 조작 기준 문구</summary>
    public class PcKeyGuideTests
    {
        static PcKeyContext R(bool paused = false, bool focus = false, PcStationKind? station = null,
            bool binder = false, bool reveal = false, bool holding = false) =>
            PcKeyGuide.Resolve(paused, focus, station, binder, reveal, holding);

        static string Keys(PcKeyContext c) => string.Join("|", PcKeyGuide.For(c).Select(h => h.Key + " " + h.Label));

        [Test]
        public void Resolve_PausedHidesEverything()
        {
            Assert.AreEqual(PcKeyContext.Hidden, R(paused: true, focus: true, station: PcStationKind.Checkout, holding: true));
            Assert.AreEqual(0, PcKeyGuide.For(PcKeyContext.Hidden).Count);
            Assert.AreEqual("", PcKeyGuide.Line(PcKeyContext.Hidden));
        }

        [Test]
        public void Resolve_StationKinds()
        {
            Assert.AreEqual(PcKeyContext.Checkout, R(focus: true, station: PcStationKind.Checkout, holding: true));
            Assert.AreEqual(PcKeyContext.Rack, R(focus: true, station: PcStationKind.Rack));
            Assert.AreEqual(PcKeyContext.PackTear, R(focus: true, station: PcStationKind.PackTear, holding: true));
            Assert.AreEqual(PcKeyContext.Reveal, R(focus: true, station: PcStationKind.PackTear, reveal: true));
        }

        [Test]
        public void Station_FlagsFollowKind()
        {
            var checkout = new PcStation { Kind = PcStationKind.Checkout };
            Assert.IsTrue(checkout.EHoldsScanner && checkout.SpaceIsPay && !checkout.RightClickTakesBack);
            var rack = new PcStation { Kind = PcStationKind.Rack };
            Assert.IsTrue(rack.RightClickTakesBack && !rack.EHoldsScanner && !rack.SpaceIsPay);
            var tear = new PcStation();
            Assert.AreEqual(PcStationKind.PackTear, tear.Kind, "기본은 팩 개봉");
            Assert.IsFalse(tear.EHoldsScanner || tear.SpaceIsPay || tear.RightClickTakesBack);
        }

        [Test]
        public void Resolve_ScreensThenRevealThenHoldingThenWalk()
        {
            Assert.AreEqual(PcKeyContext.Binder, R(focus: true, binder: true));
            Assert.AreEqual(PcKeyContext.Monitor, R(focus: true));
            Assert.AreEqual(PcKeyContext.Reveal, R(reveal: true, holding: true));
            Assert.AreEqual(PcKeyContext.Holding, R(holding: true));
            Assert.AreEqual(PcKeyContext.Walk, R());
        }

        [Test]
        public void Checkout_EHoldsScanner_SpacePays()
        {
            string s = Keys(PcKeyContext.Checkout);
            StringAssert.Contains("E 꾹 스캐너", s);
            StringAssert.Contains("Space 결제", s);
            StringAssert.DoesNotContain("계산 완료", s, "옛 시안 'E = 계산 완료' 아님");
        }

        [Test]
        public void PackTear_SpaceHoldOrDrag_NoPlainClick()
        {
            string s = Keys(PcKeyContext.PackTear);
            StringAssert.Contains("Space 꾹 뜯기", s);
            StringAssert.Contains("드래그", s);
            Assert.IsFalse(PcKeyGuide.For(PcKeyContext.PackTear).Any(h => h.Key == "좌클릭"), "그냥 클릭은 뜯지 않음 (넘기기용)");
            StringAssert.Contains("한 장 넘기기", Keys(PcKeyContext.Reveal));
        }

        [Test]
        public void Binder_PagesWithAdAndArrows()
        {
            StringAssert.Contains("A/D · ←→ 쪽 넘기기", Keys(PcKeyContext.Binder));
        }

        [Test]
        public void NoOldShortcuts_FEntryTabBinderCComputer()
        {
            foreach (PcKeyContext c in System.Enum.GetValues(typeof(PcKeyContext)))
                foreach (PcKeyHint h in PcKeyGuide.For(c))
                {
                    Assert.AreNotEqual("F", h.Key, $"{c}: F는 작업 자리 진입 키가 아님");
                    Assert.AreNotEqual("C", h.Key, $"{c}: C 컴퓨터 단축키 없음");
                    Assert.IsFalse(h.Key.StartsWith("Tab"), $"{c}: Tab 없음 (바인더 아님 · PC 손목 지갑은 12-03 밤에 뺌, 왼쪽 위 카드가 지갑)");
                }
        }

        [Test]
        public void Line_UsesKeyChips()
        {
            string line = PcKeyGuide.Line(PcKeyContext.Rack);
            StringAssert.Contains(PcAim.Key("좌클릭") + " 빈 칸에 꽂기", line);
            StringAssert.Contains(PcAim.Key("Esc") + " 나가기", line);
        }

        // ---------------------------------------------------------------- 구버전 문구 정정 (12-03 UI 개편 1단계)
        static TutorialStep Pc(string key) => TutorialPcText.ToPc(TutorialDefaults.Steps()).Find(s => s.key == key);

        [Test]
        public void Resolve_ResultPanel_AfterRevealBeforeHolding()
        {
            Assert.AreEqual(PcKeyContext.Result, PcKeyGuide.Resolve(false, false, null, false, false, true, true));
            Assert.AreEqual(PcKeyContext.Reveal, PcKeyGuide.Resolve(false, false, null, false, true, false, true));
            Assert.AreEqual(PcKeyContext.Checkout, PcKeyGuide.Resolve(false, true, PcStationKind.Checkout, false, false, false, true));
            Assert.AreEqual(PcKeyContext.Hidden, PcKeyGuide.Resolve(true, false, null, false, false, false, true));
            string keys = Keys(PcKeyContext.Result);
            StringAssert.Contains("좌클릭 결과 닫기", keys);
            StringAssert.DoesNotContain("Esc", keys, "Esc는 휴식 메뉴 (결과판을 닫지 않음, DEC-049)");
            StringAssert.DoesNotContain("Space", keys, "Space로는 닫지 않음");
            StringAssert.DoesNotContain("걸으면 닫힘", keys);
            StringAssert.DoesNotContain("Tab", keys);
            StringAssert.DoesNotContain("F ", keys);
        }

        [Test]
        public void Tutorial_Checkout_EnterByClick_EScanner_SpacePay()
        {
            StringAssert.Contains("계산대를 왼쪽 클릭", Pc(TutorialPcText.EnterKey).line + Pc(TutorialPcText.EnterKey).idleHint);
            Assert.AreEqual(TutorialSignal.CheckoutStationEntered, Pc(TutorialPcText.EnterKey).doneOn);
            Assert.AreEqual(TutorialPcText.EnterKey, Pc("pay-grab").after, "계산 자리에 들어간 뒤 스캐너");
            StringAssert.Contains("E", Pc("pay-grab").idleHint);
            StringAssert.Contains("E를 누른 채", Pc("pay-scan").idleHint);
            StringAssert.DoesNotContain("F", Pc("pay-scan").idleHint, "F는 안내하지 않음");
            StringAssert.Contains("Space", Pc("pay-pay").line);
            StringAssert.DoesNotContain("결제 버튼", Pc("pay-pay").line + Pc("pay-pay").idleHint);
        }

        [Test]
        public void Tutorial_Tear_SpaceHoldOrDrag()
        {
            TutorialStep tear = Pc("intro-tear");
            StringAssert.Contains("Space", tear.line);
            StringAssert.Contains("오른쪽으로 끌", tear.line);
            StringAssert.Contains("오른쪽으로 끌기", tear.idleHint);
        }

        [Test]
        public void Wording_ScannerLabel_PosPay_OnPc()
        {
            Assert.AreEqual("스캐너\n(E 꾹)", PcWording.Convert("스캐너\n(잡고 트리거)"));
            Assert.AreEqual("Space로 결제하세요", PcWording.Convert("결제 버튼을 눌러 주세요"));
            Assert.AreEqual("Space 꾹, 또는 왼쪽 클릭한 채 오른쪽으로 쭉!", PcWording.Convert("오른손 검지 트리거를 누른 채 흰 선을 따라 옆으로!"));
        }
    }
}
