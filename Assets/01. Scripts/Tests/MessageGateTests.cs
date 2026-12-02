using CardShop.Logic;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>12-02 피드백 C: 한 번에 한 마디 · 같은 경고는 20초에 한 번 · "도둑을 잡았어요"는 좋은 소식</summary>
    public class MessageGateTests
    {
        [Test]
        public void Urgent_ShowsEvenWhileRevealingAndRightAfterALine()
        {
            Assert.IsTrue(MessageGate.CanShow(true, 10f, 9.9f, true, 9.9f, true));
        }

        [Test]
        public void Normal_WaitsWhileRevealing()
        {
            Assert.IsFalse(MessageGate.CanShow(false, 10f, 0f, false, 0f, true));
        }

        [Test]
        public void Normal_WaitsForGapAndForTheLineToBeRead()
        {
            Assert.IsFalse(MessageGate.CanShow(false, 10f, 9f, false, 0f, false), "새 글 사이 1.5초");
            Assert.IsFalse(MessageGate.CanShow(false, 10f, 8f, true, 8f, false), "대사가 나오고 3초 안");
            Assert.IsTrue(MessageGate.CanShow(false, 10f, 6f, true, 6f, false));
            Assert.IsTrue(MessageGate.CanShow(false, 10f, 8f, false, 0f, false), "대사가 없으면 쉼만 지나면");
        }

        [Test]
        public void IsUrgent_OnlyThiefAndLeavingCustomerWarnings()
        {
            Assert.IsTrue(MessageGate.IsUrgent("도둑이 나타났어요!", NoticeRules.Classify("도둑이 나타났어요!")));
            Assert.IsTrue(MessageGate.IsUrgent("손님이 기다리다 그냥 나갔어요", NoticeKind.Warning));
            Assert.IsFalse(MessageGate.IsUrgent("바닥에 쓰레기가 떨어졌어요", NoticeKind.Warning));
            Assert.IsFalse(MessageGate.IsUrgent("도둑을 잡았어요!", NoticeRules.Classify("도둑을 잡았어요!")));
        }

        [Test]
        public void CaughtThief_IsGoodNews()
        {
            Assert.AreEqual(NoticeKind.Good, NoticeRules.Classify("도둑을 잡았어요!"));
            Assert.AreEqual(NoticeKind.Warning, NoticeRules.Classify("도둑이 무료 팩을 훔쳐 갔어요"));
        }

        [Test]
        public void RepeatMemory_SameMessageOncePerCooldown()
        {
            var m = new RepeatMemory();
            Assert.IsTrue(m.TryUse("먼저 바코드를 찍어 주세요.", 0f));
            Assert.IsFalse(m.TryUse("먼저 바코드를 찍어 주세요.", 5f));
            Assert.IsTrue(m.TryUse("아직 봉투에 안 넣은 물건이 있어요.", 5f), "다른 말은 따로");
            Assert.IsTrue(m.TryUse("먼저 바코드를 찍어 주세요.", RepeatMemory.CooldownSeconds + 0.1f));
        }
    }
}
