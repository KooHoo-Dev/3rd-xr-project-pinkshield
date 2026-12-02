using System.Collections.Generic;

namespace CardShop.Logic
{
    /// <summary>
    /// 알림 쪽지 차례 (PC_UI_전면개편_설계 3-5). 순수 C#, NoticeQueueTests.
    /// - 경고(Warning)가 좋은 소식(Good)보다 먼저. 같은 종류끼리는 온 순서
    /// - 같은 문구가 이미 기다리는 중이면 합침 (도둑 경고 연타 등)
    /// - 기다리는 것은 최대 <see cref="Capacity"/>개. 넘치면 가장 덜 급한 · 가장 오래된 것을 버림
    /// - 오래 기다린 알림은 버림 (<see cref="StaleSeconds"/>, 그 순간에만 의미 있는 알림이라)
    /// </summary>
    public sealed class NoticeQueue
    {
        public const int Capacity = 3;
        public const float StaleSeconds = 6f;

        public readonly struct Item
        {
            public readonly string Message;
            public readonly NoticeKind Kind;
            public readonly float At;
            public Item(string message, NoticeKind kind, float at) { Message = message; Kind = kind; At = at; }
        }

        readonly List<Item> items = new List<Item>();

        public int Count => items.Count;

        /// <returns>새로 들어갔으면 true (합쳐지거나 숨김 종류면 false)</returns>
        public bool Push(string message, NoticeKind kind, float now)
        {
            if (kind == NoticeKind.Hidden || string.IsNullOrEmpty(message)) return false;
            for (int i = 0; i < items.Count; i++)
                if (items[i].Message == message) return false;
            items.Add(new Item(message, kind, now));
            if (items.Count > Capacity) items.RemoveAt(LeastUrgent());
            return true;
        }

        /// <summary>다음에 보여 줄 알림을 꺼냄. 없으면 false</summary>
        public bool TryPop(float now, out Item item)
        {
            items.RemoveAll(x => now - x.At > StaleSeconds);
            item = default;
            if (items.Count == 0) return false;
            int best = Best();
            item = items[best];
            items.RemoveAt(best);
            return true;
        }

        /// <summary>다음에 보여 줄 알림을 꺼내지 않고 봄 (지금 보여도 되는지 먼저 따질 때). 없으면 false</summary>
        public bool TryPeek(float now, out Item item)
        {
            items.RemoveAll(x => now - x.At > StaleSeconds);
            item = default;
            if (items.Count == 0) return false;
            item = items[Best()];
            return true;
        }

        public void Clear() => items.Clear();

        int Best()
        {
            int best = 0;
            for (int i = 1; i < items.Count; i++)
                if (Rank(items[i].Kind) > Rank(items[best].Kind)) best = i; // 같은 순위면 먼저 온 것 (앞쪽)
            return best;
        }

        int LeastUrgent()
        {
            int worst = 0;
            for (int i = 1; i < items.Count; i++)
                if (Rank(items[i].Kind) < Rank(items[worst].Kind)) worst = i; // 같은 순위면 오래된 것 (앞쪽)
            return worst;
        }

        static int Rank(NoticeKind kind) => kind == NoticeKind.Warning ? 2 : kind == NoticeKind.Good ? 1 : 0;
    }
}
