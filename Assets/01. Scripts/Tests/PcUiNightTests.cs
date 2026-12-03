using CardShop.Interaction.Pc;
using CardShop.Tutorial;
using CardShop.UI;
using CardShop.UI.Hud;
using NUnit.Framework;
using UnityEngine;

namespace CardShop.Tests
{
    /// <summary>
    /// 12-03 밤 묶음 (DEC-051): 호버 이름 복구 · 상태 카드 시계 빼기 · PC 손목 지갑 → 왼쪽 위 카드 · 바인더 · SlimeOS · 휴식 시안 톤
    /// </summary>
    public class PcUiNightTests
    {
        // ---------------------------------------------------------------- 호버 이름
        [Test]
        public void Hover_NoGenericNames()
        {
            Assert.IsNull(PcHoverInfo.TitleFor(PcAimKind.Grabbable), "\"물건\" 같은 뭉뚱그린 이름은 쓰지 않음");
            Assert.IsNull(PcHoverInfo.TitleFor(PcAimKind.Button), "\"버튼\"도");
            PcHoverCard unknown = PcHoverInfo.Build(null, PcAimKind.Grabbable, $"{PcAim.Key("우클릭")} 집기", PcEnterHint.None);
            Assert.IsNull(unknown.Title, "모르는 물건은 이름 칩 없이 키만");
            StringAssert.Contains("[우클릭]", unknown.Keys);
        }

        [Test]
        public void Hover_RealNames_WithNotes()
        {
            PcHoverCard pack = PcHoverInfo.Build("카드 팩", PcAimKind.Grabbable, $"{PcAim.Key("우클릭")} 집기", PcEnterHint.None);
            Assert.AreEqual("카드 팩", pack.Title);
            Assert.IsNotNull(pack.Note);
            PcHoverCard free = PcHoverInfo.Build("무료 카드 팩 (퇴근 후 개봉)", PcAimKind.Grabbable, $"{PcAim.Key("우클릭")} 집기", PcEnterHint.None);
            Assert.AreEqual("무료 카드 팩", free.Title);
            Assert.AreEqual("퇴근 후 개봉", free.Note);
            PcHoverCard box = PcHoverInfo.Build("상자 열기", PcAimKind.Button, PcAim.Prompt(PcAimKind.Button), PcEnterHint.None);
            Assert.AreEqual("상자 열기", box.Title);
            StringAssert.Contains("10팩", box.Note);
            PcHoverCard scanner = PcHoverInfo.Build("스캐너", PcAimKind.Grabbable, $"{PcAim.Key("우클릭")} 집기", PcEnterHint.Counter);
            Assert.AreEqual("스캐너", scanner.Title);
            StringAssert.Contains("E", scanner.Note, "스캐너 설명은 계산대 설명이 아니라 E 꾹");
            StringAssert.Contains("계산 자리로", scanner.Keys);
        }

        [Test]
        public void ButtonLabel_PriceInParentheses_TitleOnly()
        {
            Assert.AreEqual("상자 열기", PcWorldNames.Split("상자 열기 (90)").title);
        }

        // ---------------------------------------------------------------- 상태 카드 · 옵션
        [Test]
        public void StatusCard_NoClockOption()
        {
            foreach (PcHudOption o in PcHudOptions.All)
                Assert.AreNotEqual(5, (int)o, "옛 시계 · 마감 막대 옵션(5)은 없음");
            Assert.AreEqual(PcStatusBar.Header, PcStatusBar.CardHeight(0f), 1e-4f);
        }

        // ---------------------------------------------------------------- PC 지갑 튜토리얼
        [Test]
        public void WalletStep_Pc_PointsTopLeftCard_EndsByTime()
        {
            TutorialStep s = TutorialPcText.ToPc(TutorialDefaults.Steps()).Find(x => x.key == TutorialPcText.WalletKey);
            Assert.IsNotNull(s);
            StringAssert.Contains("SLIME PAY", s.line);
            StringAssert.DoesNotContain("Tab", s.line);
            StringAssert.DoesNotContain("손목", s.line);
            Assert.AreEqual(TutorialSignal.None, s.doneOn, "손목을 돌릴 일이 없어 시간으로 끝남");
            Assert.AreEqual(TutorialPcText.WalletSeconds, s.seconds, 1e-4f);
            TutorialStep vr = TutorialDefaults.Steps().Find(x => x.key == TutorialPcText.WalletKey);
            Assert.AreEqual(TutorialSignal.WalletViewed, vr.doneOn, "VR은 그대로 손목 보기");
        }

        [Test]
        public void KeyDock_NoTabWallet()
        {
            foreach (PcKeyContext c in System.Enum.GetValues(typeof(PcKeyContext)))
                foreach (PcKeyHint h in PcKeyGuide.For(c))
                    Assert.AreNotEqual("지갑", h.Label, $"{c}: PC 지갑은 왼쪽 위 카드");
        }

        // ---------------------------------------------------------------- 시안 톤 색
        [Test]
        public void MockupColors_NotPureWhite_InkIsDark()
        {
            Assert.Less(PcMockupDress.BinderSheet.maxColorComponent, 0.95f, "흰 판 금지 (눈 편한 색)");
            Assert.Less(PcMockupDress.Wallpaper.maxColorComponent, 0.95f);
            Assert.Less(PcMockupDress.InkLine.maxColorComponent, 0.15f, "시안 잉크 테 #130E1D");
            Color.RGBToHSV(PcMockupDress.BinderBlue, out _, out float sat, out _);
            Assert.Greater(sat, 0.6f, "시안 남색 표지는 옛 표지(#222A45)보다 또렷함");
        }
    }
}
