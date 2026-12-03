using CardShop.Interaction.Pc;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>12-03 PC 팩 뜯기: Space 꾹 · 끌기 · 되감기 · 개봉 뒤 입력 잠금. 기본값 = 0.5초 · 되감기 0.25초 · 끌기 240px</summary>
    public class PcPackTearTests
    {
        static PcPackTear Make() => new PcPackTear();

        [Test]
        public void Defaults_HalfSecondCut_240pxDrag()
        {
            var t = Make();
            Assert.AreEqual(0.5f, t.CutSeconds, 1e-6f, "12-03: 0.8 → 0.5초");
            Assert.AreEqual(0.25f, t.RewindSeconds, 1e-6f);
            Assert.AreEqual(240f, t.DragPixels, 1e-6f, "12-03: 360 → 240px");
        }

        [Test]
        public void Space_FillsInCutSeconds_ThenRewindsOnRelease()
        {
            var t = Make();
            float p = 0f;
            for (int i = 0; i < 2; i++) p = t.Step(true, false, false, 0f, 0.125f);
            Assert.AreEqual(0.5f, p, 1e-4f, "0.5초 기준 0.25초면 절반");
            p = t.Step(false, false, false, 0f, 0.125f);
            Assert.AreEqual(0f, p, 1e-4f, "0.25초 되감김 기준 0.125초면 절반 줄어 0.5 → 0");
        }

        [Test]
        public void Space_ReachesOneAtCutSeconds()
        {
            var t = Make();
            float p = 0f;
            for (int i = 0; i < 3; i++) p = t.Step(true, false, false, 0f, 0.125f);
            Assert.Less(p, 1f, "0.375초는 아직");
            p = t.Step(true, false, false, 0f, 0.125f);
            Assert.AreEqual(1f, p, 1e-4f, "0.5초에 다 잘림");
        }

        [Test]
        public void Drag_FollowsDistance_ClickWithoutMoveDoesNothing()
        {
            var t = Make();
            Assert.AreEqual(0f, t.Step(false, true, true, 500f, 0.016f), 1e-4f, "누르기만: 안 잘림 (클릭은 카드 넘기기)");
            Assert.AreEqual(0.5f, t.Step(false, false, true, 620f, 0.016f), 1e-4f, "120px = 절반");
            Assert.AreEqual(1f, t.Step(false, false, true, 740f, 0.016f), 1e-4f, "240px면 다 잘림");
            Assert.AreEqual(1f, t.Step(false, false, true, 900f, 0.016f), 1e-4f, "넘게 끌어도 1");
        }

        [Test]
        public void Drag_LeftwardDoesNotCut()
        {
            var t = Make();
            t.Step(false, true, true, 500f, 0.016f);
            Assert.AreEqual(0f, t.Step(false, false, true, 300f, 0.016f), 1e-4f);
        }

        [Test]
        public void AfterComplete_NeedsReleaseBeforeCuttingAgain()
        {
            var t = Make();
            for (int i = 0; i < 4; i++) t.Step(true, false, false, 0f, 0.125f);
            t.Complete();
            Assert.IsTrue(t.NeedRelease);
            Assert.AreEqual(0f, t.Step(true, false, false, 0f, 0.1f), 1e-4f, "Space를 계속 누르고 있어도 다시 안 잘림");
            t.Step(false, false, false, 0f, 0.016f);
            Assert.IsFalse(t.NeedRelease);
            Assert.Greater(t.Step(true, false, false, 0f, 0.1f), 0f, "뗀 뒤엔 다시 잘림");
        }
    }
}
