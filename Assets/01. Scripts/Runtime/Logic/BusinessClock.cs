using System;

namespace CardShop.Logic
{
    /// <summary>
    /// 영업 하루의 시계 (순수 C#, Step1_EconomyTests). BusinessPhase가 시간을 넣고, 가게 벽시계(ShopTimerBoard)는 이것을 읽어 그리기만 합니다.
    /// 영업 시간 → 마감(남은 손님 결제 대기) → 손님이 모두 나간 뒤 마감 정리 → 끝(정산). 마감과 끝은 하루에 한 번만 알립니다.
    /// </summary>
    public sealed class BusinessClock
    {
        float sinceLastCustomer = -1f; // 음수 = 아직 손님이 남음

        /// <summary>오늘 영업 시간 (초)</summary>
        public float Total { get; private set; }
        /// <summary>마감 정리 시간 (초)</summary>
        public float CleanupSeconds { get; private set; }
        public float TimeLeft { get; private set; }
        /// <summary>영업 시간은 끝났고 남은 손님을 기다리는 중 (이후 정리 · 끝까지 참)</summary>
        public bool IsClosing { get; private set; }
        /// <summary>정산으로 넘어갈 때가 됨 (한 번 참이 되면 다음 Begin까지 그대로)</summary>
        public bool IsFinished { get; private set; }
        /// <summary>손님이 모두 나가고 마감 정리 시간이 흐르는 중</summary>
        public bool IsCleaningUp => IsClosing && sinceLastCustomer >= 0f;
        /// <summary>마감 정리 남은 시간(초). 정리 중이 아니면 0.</summary>
        public float CleanupTimeLeft => IsCleaningUp ? Math.Max(0f, CleanupSeconds - sinceLastCustomer) : 0f;
        /// <summary>마감 정리가 시작된 뒤 흐른 시간 (정리 중이 아니면 0)</summary>
        public float CleanupElapsed => IsCleaningUp ? Math.Min(sinceLastCustomer, CleanupSeconds) : 0f;
        /// <summary>영업 시간 중 지난 비율 0~1 (영업 시간이 0이면 1)</summary>
        public float Progress => Total > 0f ? Clamp01(1f - TimeLeft / Total) : 1f;

        /// <summary>하루 시작</summary>
        public void Begin(float businessSeconds, float cleanupSeconds)
        {
            Total = Math.Max(0f, businessSeconds);
            CleanupSeconds = Math.Max(0f, cleanupSeconds);
            TimeLeft = Total;
            IsClosing = false;
            IsFinished = false;
            sinceLastCustomer = -1f;
        }

        /// <summary>영업 시간을 흘립니다 (speed = 한가할 때 빨리 감기 배율). 이번 호출에서 마감 시각이 됐으면 true — 하루에 한 번만.</summary>
        public bool AdvanceOpen(float deltaTime, float speed)
        {
            if (IsClosing) return false;
            TimeLeft -= Math.Max(0f, deltaTime) * Math.Max(0f, speed);
            if (TimeLeft > 0f) return false;
            TimeLeft = 0f;
            IsClosing = true;
            return true;
        }

        /// <summary>디버그 · 강제 종료: 다음 AdvanceOpen에서 바로 마감</summary>
        public void CloseNow() => TimeLeft = 0f;

        /// <summary>
        /// 마감 뒤, 손님(도둑 포함)이 모두 나간 프레임마다 부릅니다. 처음 부른 프레임이면 cleanupJustStarted = true.
        /// 정산으로 넘어갈 때가 되면 true — 하루에 한 번만 (그 뒤로는 계속 false라 정산이 두 번 일어나지 않음).
        /// </summary>
        public bool AdvanceAfterCustomers(float deltaTime, int pendingCleanups, bool skipCleanup, out bool cleanupJustStarted)
        {
            cleanupJustStarted = false;
            if (!IsClosing || IsFinished) return false;
            if (sinceLastCustomer < 0f)
            {
                sinceLastCustomer = 0f;
                cleanupJustStarted = true;
            }
            else sinceLastCustomer += Math.Max(0f, deltaTime);

            if (!skipCleanup && !CleanupRules.ClosingDone(false, pendingCleanups, sinceLastCustomer, CleanupSeconds)) return false;
            IsFinished = true;
            return true;
        }

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }

    /// <summary>가게 벽시계에 보일 것 (순수 계산, ShopTimerBoard가 그대로 그림).</summary>
    public readonly struct ShopClockFace
    {
        /// <summary>이 아래로 남으면 빨갛게 깜빡임 (초)</summary>
        public const float WarnSeconds = 30f;

        public readonly string TimeText; // "13:20"
        public readonly string Caption;  // 아래 작은 글자
        public readonly bool Warn;       // 빨갛게 깜빡일 때
        public readonly float BarRatio;  // 마감까지 막대 0~1

        ShopClockFace(string timeText, string caption, bool warn, float barRatio)
        {
            TimeText = timeText;
            Caption = caption;
            Warn = warn;
            BarRatio = barRatio;
        }

        public static ShopClockFace Read(BusinessClock clock)
        {
            float hour = clock.IsCleaningUp ? BusinessClockRules.HourAfterClose(clock.CleanupElapsed)
                : clock.Total > 0f ? BusinessClockRules.HourAt(clock.Progress) : BusinessClockRules.OpenHour;
            string caption = clock.IsCleaningUp ? $"청소 마감 {BusinessClockRules.Format(BusinessClockRules.HourAfterClose(clock.CleanupSeconds))}"
                : clock.IsClosing ? "마감! 남은 손님 계산하기"
                : $"마감 {BusinessClockRules.Format(BusinessClockRules.CloseHour)}";
            bool warn = !clock.IsClosing && clock.TimeLeft <= WarnSeconds || clock.IsCleaningUp;
            float bar = clock.IsClosing || clock.Total <= 0f ? 0f : Math.Min(1f, Math.Max(0f, clock.TimeLeft / clock.Total));
            return new ShopClockFace(BusinessClockRules.Format(hour), caption, warn, bar);
        }
    }
}
