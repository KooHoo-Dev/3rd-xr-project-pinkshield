using System.Collections.Generic;

namespace CardShop.Logic
{
    /// <summary>
    /// "한 번에 한 마디" (12-02 피드백 C: 경고 · 튜토리얼 대사 · 혼잣말이 한꺼번에 들어와 정보가 안 들어옴). 순수 C#, MessageGateTests.
    /// PC 알림 쪽지 · 혼잣말이 지금 나와도 되는지 정합니다.
    /// - 급한 경고(도둑 · 손님이 나감)는 언제나 바로
    /// - 카드 개봉 중에는 급한 경고만 (개봉에 집중)
    /// - 새 글 사이 최소 <see cref="MinGapSeconds"/> 쉼 — 읽을 틈
    /// - 튜토리얼 대사가 막 나왔으면 <see cref="LineReadSeconds"/> 동안은 대사만
    /// 기다리는 알림은 NoticeQueue가 오래되면 버림(그 순간에만 의미 있는 말이라).
    /// </summary>
    public static class MessageGate
    {
        public const float MinGapSeconds = 1.5f;
        public const float LineReadSeconds = 3f;

        static readonly string[] UrgentPrefixes = { "도둑", "손님이 기다리다" };

        /// <summary>급한 경고: 다른 글을 기다리지 않고, 개봉 중에도 나옴</summary>
        public static bool IsUrgent(string message, NoticeKind kind)
        {
            if (kind != NoticeKind.Warning || string.IsNullOrEmpty(message)) return false;
            foreach (string p in UrgentPrefixes) if (message.StartsWith(p)) return true;
            return false;
        }

        /// <param name="lastTextAt">알림 · 대사 · 혼잣말 중 마지막으로 새 글이 나온 때</param>
        /// <param name="lineShownAt">지금 대사 줄이 나온 때 (lineVisible일 때만 봄)</param>
        public static bool CanShow(bool urgent, float now, float lastTextAt, bool lineVisible, float lineShownAt, bool revealing)
        {
            if (urgent) return true;
            if (revealing) return false;
            if (now - lastTextAt < MinGapSeconds) return false;
            return !(lineVisible && now - lineShownAt < LineReadSeconds);
        }
    }

    /// <summary>
    /// 같은 말은 한동안 한 번만 (12-02 피드백 C: 같은 실수를 할 때마다 같은 경고). 순수 C#, MessageGateTests.
    /// </summary>
    public sealed class RepeatMemory
    {
        public const float CooldownSeconds = 20f;
        readonly Dictionary<string, float> shownAt = new Dictionary<string, float>();

        /// <summary>보여도 되면 true를 돌려주고 지금 보인 것으로 기억. 쉬는 시간 안이면 false</summary>
        public bool TryUse(string message, float now)
        {
            if (string.IsNullOrEmpty(message)) return false;
            if (shownAt.TryGetValue(message, out float at) && now - at < CooldownSeconds) return false;
            shownAt[message] = now;
            return true;
        }
    }
}
