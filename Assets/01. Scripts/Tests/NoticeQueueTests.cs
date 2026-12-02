using CardShop.Logic;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>알림 차례: 경고 먼저 · 같은 말 합침 · 최대 3개 · 오래된 것 버림 (PC_UI_전면개편_설계 3-5)</summary>
    public class NoticeQueueTests
    {
        [Test]
        public void WarningComesBeforeGoodNews()
        {
            var q = new NoticeQueue();
            q.Push("좋은 소식", NoticeKind.Good, 0f);
            q.Push("도둑!", NoticeKind.Warning, 0.1f);
            Assert.IsTrue(q.TryPop(0.2f, out var first));
            Assert.AreEqual("도둑!", first.Message);
            Assert.IsTrue(q.TryPop(0.2f, out var second));
            Assert.AreEqual("좋은 소식", second.Message);
            Assert.IsFalse(q.TryPop(0.2f, out _));
        }

        [Test]
        public void SameKindKeepsArrivalOrder()
        {
            var q = new NoticeQueue();
            q.Push("가", NoticeKind.Warning, 0f);
            q.Push("나", NoticeKind.Warning, 0f);
            q.TryPop(0f, out var a);
            Assert.AreEqual("가", a.Message);
        }

        [Test]
        public void DuplicateWaitingMessageIsMerged()
        {
            var q = new NoticeQueue();
            Assert.IsTrue(q.Push("도둑!", NoticeKind.Warning, 0f));
            Assert.IsFalse(q.Push("도둑!", NoticeKind.Warning, 0.5f));
            Assert.AreEqual(1, q.Count);
        }

        [Test]
        public void HiddenAndEmptyAreIgnored()
        {
            var q = new NoticeQueue();
            Assert.IsFalse(q.Push("팩을 열었어요", NoticeKind.Hidden, 0f));
            Assert.IsFalse(q.Push("", NoticeKind.Warning, 0f));
            Assert.AreEqual(0, q.Count);
        }

        [Test]
        public void OverflowDropsLeastUrgentOldest()
        {
            var q = new NoticeQueue();
            q.Push("좋음1", NoticeKind.Good, 0f);
            q.Push("좋음2", NoticeKind.Good, 0f);
            q.Push("경고1", NoticeKind.Warning, 0f);
            q.Push("경고2", NoticeKind.Warning, 0f); // 넘침 → 좋음1 버림
            Assert.AreEqual(NoticeQueue.Capacity, q.Count);
            q.TryPop(0f, out _);
            q.TryPop(0f, out _);
            q.TryPop(0f, out var last);
            Assert.AreEqual("좋음2", last.Message);
        }

        [Test]
        public void StaleNoticesAreDropped()
        {
            var q = new NoticeQueue();
            q.Push("오래된 경고", NoticeKind.Warning, 0f);
            Assert.IsFalse(q.TryPop(NoticeQueue.StaleSeconds + 0.1f, out _));
            Assert.AreEqual(0, q.Count);
        }
    }
}
