namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 화면 말풍선 한 줄의 "누가 · 무엇을 · 얼마나" (순수 C#, PcTalkChannelTests).
    /// 화자 하나에 줄 하나: 혼잣말 줄은 늘 "혼잣말", 사장님 한마디 줄은 늘 "사장님" — 한 판이 두 화자로 번갈아 바뀌거나
    /// 기다리던 사장님 말이 혼잣말에 덮이는 일이 없게 (12-04 Play 피드백: 혼잣말과 NPC 대사 흐름 분리).
    /// 기다리는 말은 하나만(새 것이 오면 바꿈) — 같은 화자끼리만 바뀝니다.
    /// </summary>
    public sealed class PcTalkChannel
    {
        public PcTalker Who { get; }
        public string Pending { get; private set; }
        public float Left { get; private set; }
        float pendingSeconds = -1f;

        public PcTalkChannel(PcTalker who) { Who = who; }

        public bool HasPending => !string.IsNullOrEmpty(Pending);

        /// <param name="seconds">0보다 크면 이 시간만큼, 아니면 꺼낼 때 기본 시간(글자 수)</param>
        public void Queue(string text, float seconds = -1f)
        {
            if (string.IsNullOrEmpty(text)) return;
            Pending = text;
            pendingSeconds = seconds;
        }

        public void Drop() => Pending = null;

        /// <summary>기다리던 말을 꺼내 떠 있을 시간을 정함. 없으면 null</summary>
        public string Take(float defaultSeconds)
        {
            if (!HasPending) return null;
            string text = Pending;
            Left = pendingSeconds > 0f ? pendingSeconds : defaultSeconds;
            Pending = null;
            return text;
        }

        /// <summary>시간을 흘림. 아직 떠 있어야 하면 true</summary>
        public bool Tick(float dt)
        {
            Left -= dt;
            return Left > 0f;
        }

        public void End() => Left = 0f;
    }
}
