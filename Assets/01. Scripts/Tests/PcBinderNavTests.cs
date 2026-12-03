using CardShop.Interaction.Pc;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>12-03 PC 바인더 쪽 넘기기 방향 판정 (휠 · 키 · 양 끝 클릭)</summary>
    public class PcBinderNavTests
    {
        [Test]
        public void Wheel_UpIsPrevious_DownIsNext()
        {
            Assert.AreEqual(-1, PcBinderNav.Wheel(1f));
            Assert.AreEqual(1, PcBinderNav.Wheel(-120f));
            Assert.AreEqual(0, PcBinderNav.Wheel(0f));
        }

        [Test]
        public void Keys_BothOrNoneDoNothing()
        {
            Assert.AreEqual(-1, PcBinderNav.Keys(true, false));
            Assert.AreEqual(1, PcBinderNav.Keys(false, true));
            Assert.AreEqual(0, PcBinderNav.Keys(true, true));
            Assert.AreEqual(0, PcBinderNav.Keys(false, false));
        }

        [Test]
        public void Edge_OnlyOuterStripsTurn()
        {
            Assert.AreEqual(-1, PcBinderNav.Edge(10f, 1920f));
            Assert.AreEqual(1, PcBinderNav.Edge(1910f, 1920f));
            Assert.AreEqual(0, PcBinderNav.Edge(960f, 1920f));
            Assert.AreEqual(0, PcBinderNav.Edge(100f, 0f), "화면 너비 0이면 무시");
        }
    }
}
