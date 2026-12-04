using CardShop.Interaction.Pc;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>
    /// 12-04 최종: 카드 넘기기 중 좌클릭하면 뒤쪽 계산대 · 꽂이의 카드팩이 집혀 카드 위로 떠오르던 것.
    /// 넘기는 중에는 키 뜻을 "쓰기(넘기기)"만 남기고(PcModalRule.RevealOnly), 손 레이가 3D 물건을 가리키지 않게 함(UiOnlyRay).
    /// </summary>
    public class PcRevealWorldBlockTests
    {
        static PcRawKeys Keys(bool left = false, bool right = false, bool e = false, bool f = false, bool space = false) =>
            new PcRawKeys(left, left, right, right, e, e, f, f, space, space);

        [Test]
        public void RevealOnly_LeftClickAndSpace_StillFlip()
        {
            PcKeyMeaning click = PcModalRule.RevealOnly(PcStationKeys.Map(null, Keys(left: true)));
            PcKeyMeaning space = PcModalRule.RevealOnly(PcStationKeys.Map(PcStationKind.PackTear, Keys(space: true)));
            Assert.IsTrue(click.UseDown && click.UseHeld, "좌클릭 = 넘기기");
            Assert.IsTrue(space.UseDown && space.UseHeld, "Space = 넘기기 (꾹 = 건너뛰기)");
        }

        [Test]
        public void RevealOnly_NoGrab_NoWorldClick_NoScanner()
        {
            foreach (PcStationKind? station in new PcStationKind?[] { null, PcStationKind.PackTear, PcStationKind.Checkout })
            {
                PcKeyMeaning m = PcModalRule.RevealOnly(PcStationKeys.Map(station, Keys(left: true, right: true, e: true, f: true)));
                Assert.IsFalse(m.GrabDown || m.GrabHeld, $"{station}: 집기(우클릭 · E) 꺼짐");
                Assert.IsFalse(m.ClickDown, $"{station}: 넣기 · 줍기 · 휘두르기 클릭 꺼짐");
                Assert.IsFalse(m.ScannerWanted, $"{station}: 스캐너 들기 꺼짐");
            }
        }

        [Test]
        public void RevealOnly_GrabButton_NeverPicksUpBackPack()
        {
            // 빈손으로 넘기는 동안 클릭 · E를 마구 눌러도 XRI에 "선택"이 넘어가지 않음 → 뒤쪽 팩이 들리지 않음
            var grab = new PcGrabButton();
            for (int frame = 0; frame < 10; frame++)
            {
                bool down = frame % 2 == 0;
                PcKeyMeaning m = PcModalRule.RevealOnly(PcStationKeys.Map(null, Keys(left: down, right: down, e: down)));
                Assert.IsFalse(grab.Update(m.GrabDown, m.GrabHeld, holdingGrab: false), $"frame {frame}");
            }
        }

        [Test]
        public void UiOnlyRay_WhileRevealing_OrMenu_OrScreen()
        {
            Assert.IsTrue(PcModalRule.UiOnlyRay(menu: false, focusUiOnly: false, revealing: true), "넘기는 중 = 3D 물건 안 가리킴");
            Assert.IsTrue(PcModalRule.UiOnlyRay(true, false, false), "일시정지 메뉴");
            Assert.IsTrue(PcModalRule.UiOnlyRay(false, true, false), "모니터 · 바인더");
            Assert.IsFalse(PcModalRule.UiOnlyRay(false, false, false), "평소엔 물건을 가리킴");
        }
    }
}
