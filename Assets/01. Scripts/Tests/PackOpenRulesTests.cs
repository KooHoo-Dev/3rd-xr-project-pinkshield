using CardShop.Core;
using CardShop.Interaction;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>BUG-075: 영업 종료 후 ~ 퇴근 전 팩 개봉 시점 규칙.</summary>
    public class PackOpenRulesTests
    {
        [TestCase(GamePhaseId.Settlement, false, true)]
        [TestCase(GamePhaseId.AfterHours, false, true)]
        [TestCase(GamePhaseId.Business, false, false)]
        [TestCase(GamePhaseId.Business, true, false)]
        [TestCase(GamePhaseId.Intro, false, false)]
        [TestCase(GamePhaseId.Intro, true, true)]
        [TestCase(GamePhaseId.Home, false, false)]
        [TestCase(GamePhaseId.Title, true, false)]
        public void CanOpen_ByPhase(GamePhaseId phase, bool gift, bool expected) =>
            Assert.AreEqual(expected, PackOpenRules.CanOpen(phase, gift));

        [Test]
        public void HeldPackBecomesOpenable_PresentsOnPc()
        {
            Assert.IsTrue(PackOpenRules.ShouldPresentHeld(true, true, false, true));
        }

        [Test]
        public void ShouldNotPresent_WhenVrNotHeldAlreadyPresentedOrClosed()
        {
            Assert.IsFalse(PackOpenRules.ShouldPresentHeld(false, true, false, true)); // VR
            Assert.IsFalse(PackOpenRules.ShouldPresentHeld(true, false, false, true)); // 쥐지 않음
            Assert.IsFalse(PackOpenRules.ShouldPresentHeld(true, true, true, true));   // 이미 띄움
            Assert.IsFalse(PackOpenRules.ShouldPresentHeld(true, true, false, false)); // 열 수 없는 시점
        }
    }
}
