namespace CardShop.Logic
{
    /// <summary>바닥 쓰레기 사장님 경고가 나오는 때</summary>
    public enum TrashNagTrigger { Checkout = 0, LeftAlone = 1, ClockOut = 2 }

    /// <summary>
    /// PC 바닥 쓰레기 경고 규칙 (12-04: 상시 "치울 곳 N군데" 배지 · 위 경고 띠 대신). 순수 C#, TrashNagRuleTests.
    /// 쓰레기가 남아 있을 때 ① 손님 계산을 시작하거나 ② 새 쓰레기가 생긴 뒤 20초 동안 그대로이거나 ③ 퇴근 버튼을 누르면 한마디.
    /// 같은 때의 경고는 30초에 한 번(쿨타임), 방치 경고는 새 쓰레기가 생길 때마다 한 번만.
    /// </summary>
    public sealed class TrashNagRule
    {
        public const float LeftAloneSeconds = 20f;
        public const float CooldownSeconds = 30f;

        readonly float[] lastAt = { -999f, -999f, -999f };
        float pendingFor;
        int lastPending;
        bool leftAloneSaid;

        /// <summary>시간을 흘림. 방치 경고를 지금 해야 하면 true</summary>
        public bool Tick(int pending, float dt, float now)
        {
            if (pending <= 0) { pendingFor = 0f; lastPending = 0; leftAloneSaid = false; return false; }
            if (pending > lastPending) { pendingFor = 0f; leftAloneSaid = false; } // 새 쓰레기 → 다시 셈
            lastPending = pending;
            pendingFor += dt;
            if (leftAloneSaid || pendingFor < LeftAloneSeconds) return false;
            leftAloneSaid = true;
            return TryUse(TrashNagTrigger.LeftAlone, pending, now);
        }

        /// <summary>그때 경고해도 되면 true (쓰레기가 있고 쿨타임이 지남), 한 것으로 기억</summary>
        public bool TryUse(TrashNagTrigger trigger, int pending, float now)
        {
            if (pending <= 0) return false;
            int i = (int)trigger;
            if (now - lastAt[i] < CooldownSeconds) return false;
            lastAt[i] = now;
            return true;
        }

        /// <summary>사장님 말 (반말, "알바야")</summary>
        public static string Line(TrashNagTrigger trigger) => trigger switch
        {
            TrashNagTrigger.Checkout => "알바야, 계산도 좋은데 바닥 쓰레기부터 치우자. 손님들이 다 본다!",
            TrashNagTrigger.ClockOut => "퇴근은 아직이야, 알바야. 바닥 쓰레기 주워서 카운터 오른쪽 쓰레기통에!",
            _ => "알바야, 바닥에 쓰레기가 그대로야. 주워서 카운터 오른쪽 쓰레기통에 버려 줘.",
        };
    }
}
