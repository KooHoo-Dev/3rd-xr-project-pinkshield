using CardShop.UI.Hud;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>12-04 Play 피드백: 혼잣말 줄과 사장님 한마디 줄이 섞이지 않게 (화자 하나에 줄 하나, 순수 계산만)</summary>
    public class PcTalkChannelTests
    {
        [Test]
        public void Channels_KeepTheirOwnSpeaker_AndPendingLines()
        {
            var self = new PcTalkChannel(PcTalker.Self);
            var boss = new PcTalkChannel(PcTalker.Boss);
            boss.Queue("영업비밀을 알아채버렸군…", 4f);
            self.Queue("아직도 심장이 콩닥거린다.");
            Assert.AreEqual("영업비밀을 알아채버렸군…", boss.Pending, "혼잣말이 와도 기다리던 사장님 말은 그대로");
            Assert.AreEqual(PcTalker.Self, self.Who);
            Assert.AreEqual("혼잣말", PcTalkStyle.Label(self.Who), "혼잣말 줄 이름표는 늘 혼잣말");
            Assert.AreEqual("사장님", PcTalkStyle.Label(boss.Who));
        }

        [Test]
        public void Take_UsesGivenSecondsOrDefault_ThenTicksDown()
        {
            var c = new PcTalkChannel(PcTalker.Self);
            Assert.IsNull(c.Take(3f), "기다리는 말이 없으면 없음");
            c.Queue("a");
            c.Queue("b");
            Assert.AreEqual("b", c.Take(3f), "같은 화자끼리는 새 말로 바꿈");
            Assert.AreEqual(3f, c.Left);
            Assert.IsFalse(c.HasPending);
            c.Queue("c", 1f);
            c.Take(3f);
            Assert.AreEqual(1f, c.Left, "정해 준 시간이 먼저");
            Assert.IsTrue(c.Tick(0.5f));
            Assert.IsFalse(c.Tick(0.6f), "시간이 다 되면 내림");
        }

        [Test]
        public void Queue_IgnoresEmpty_DropClears()
        {
            var c = new PcTalkChannel(PcTalker.Self);
            c.Queue("");
            c.Queue(null);
            Assert.IsFalse(c.HasPending);
            c.Queue("x");
            c.Drop();
            Assert.IsFalse(c.HasPending, "혼잣말 끄기 옵션이면 버림");
        }
    }
}
