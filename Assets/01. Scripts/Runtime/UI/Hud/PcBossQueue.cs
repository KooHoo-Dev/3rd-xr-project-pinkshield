using System.Collections.Generic;

namespace CardShop.UI.Hud
{
    /// <summary>사장님 말풍선에 들어오는 말의 급한 정도 (큰 쪽이 먼저)</summary>
    public enum PcBossPriority { Info = 0, Warning = 1 }

    /// <summary>
    /// PC 아래 사장님 말풍선 한 줄의 차례 (12-04, 안내 · 경고 채널을 하나로). 순수 C#, PcBossQueueTests.
    /// - 단계(step): 튜토리얼 대사 + 할 일. 할 일을 마치거나 다음 단계가 올 때까지 남음 (TutorialDirector가 차례를 정함)
    /// - 한마디(timed): 경고 · 알림 · 사장님 혼잣말. 한 번에 하나, 급한 것 먼저 · 같은 급이면 먼저 온 것. 정해진 시간 뒤 내림
    /// 한마디가 떠 있는 동안 단계는 잠깐 물러났다가 한마디가 끝나면 다시 나옴. 단계가 막 나왔으면 알림(Info)은 읽을 시간만큼 기다리고,
    /// 너무 오래 기다린 알림은 버림(지난 소식). 같은 말이 이미 떠 있거나 기다리면 다시 넣지 않음.
    /// </summary>
    public sealed class PcBossQueue
    {
        public const float StepReadSeconds = 2.5f;   // 단계가 나오고 이만큼은 알림이 덮지 않음 (경고는 바로)
        public const float InfoMaxWait = 8f;         // 이보다 오래 기다린 알림은 버림
        public const float Gap = 0.4f;               // 한마디끼리 사이

        struct Item
        {
            public string Text;
            public PcBossPriority Priority;
            public float Seconds, At;
        }

        readonly List<Item> waiting = new List<Item>();
        Item current;
        bool hasCurrent;
        float left, gapLeft, stepAge;

        public string Step { get; private set; }
        public bool StepIsBoss { get; private set; } = true;

        /// <summary>지금 보일 글 (한마디가 있으면 한마디, 아니면 단계, 둘 다 없으면 null)</summary>
        public string Text => hasCurrent ? current.Text : Step;
        /// <summary>지금 글이 사장님 말인가 (단계가 혼잣말 튜토리얼이면 false)</summary>
        public bool IsBoss => hasCurrent || StepIsBoss;
        public bool ShowingTimed => hasCurrent;
        public PcBossPriority CurrentPriority => hasCurrent ? current.Priority : PcBossPriority.Info;
        public float Left => hasCurrent ? left : 0f;
        public int Waiting => waiting.Count;

        public void SetStep(bool boss, string text)
        {
            if (string.IsNullOrEmpty(text)) { ClearStep(); return; }
            bool fresh = text != Step;
            Step = text;
            StepIsBoss = boss;
            if (fresh) stepAge = 0f;
        }

        /// <summary>단계 글만 바꿈 (✓ 완료 · 시간 멈춤 같은 상태 줄). 읽는 시간은 다시 세지 않음</summary>
        public void UpdateStep(string text)
        {
            if (Step != null && !string.IsNullOrEmpty(text)) Step = text;
        }

        public void ClearStep() => Step = null;

        public void Push(string text, PcBossPriority priority, float seconds, float now)
        {
            if (string.IsNullOrEmpty(text) || seconds <= 0f) return;
            if (hasCurrent && current.Text == text) { left = System.Math.Max(left, seconds); return; }
            foreach (Item w in waiting) if (w.Text == text) return;
            waiting.Add(new Item { Text = text, Priority = priority, Seconds = seconds, At = now });
        }

        /// <summary>시간을 흘리고 다음 한마디를 고름. 지금 글이 바뀌었으면 true</summary>
        public bool Tick(float dt, float now)
        {
            string before = Text;
            stepAge += dt;
            if (hasCurrent)
            {
                left -= dt;
                if (left > 0f) return Text != before;
                hasCurrent = false;
                gapLeft = Gap;
                return Text != before; // 사이는 다음 Tick부터 셈
            }
            if (gapLeft > 0f) { gapLeft -= dt; return Text != before; }
            waiting.RemoveAll(w => w.Priority == PcBossPriority.Info && now - w.At > InfoMaxWait);
            int pick = -1;
            for (int i = 0; i < waiting.Count; i++)
                if (pick < 0 || waiting[i].Priority > waiting[pick].Priority) pick = i;
            if (pick >= 0)
            {
                Item next = waiting[pick];
                bool stepFresh = Step != null && stepAge < StepReadSeconds;
                if (next.Priority == PcBossPriority.Warning || !stepFresh)
                {
                    waiting.RemoveAt(pick);
                    current = next;
                    hasCurrent = true;
                    left = next.Seconds;
                }
            }
            return Text != before;
        }

        /// <summary>떠 있는 한마디와 기다리는 말을 모두 버림 (단계는 그대로)</summary>
        public void ClearTimed()
        {
            waiting.Clear();
            hasCurrent = false;
        }
    }
}
