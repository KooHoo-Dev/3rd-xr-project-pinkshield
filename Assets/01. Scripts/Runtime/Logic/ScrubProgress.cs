using System;
using CardShop.Cards;
using Core.Pure.Events;
using UnityEngine;

namespace CardShop.Logic
{
    /// <summary>
    /// 얼룩 하나의 문지르기 진행 (순수 C#, Step3_AiCleaningTests). 대걸레가 문지른 거리를 모아 Required(m)에 닿으면 한 번만 완료하고,
    /// 이벤트 버스로 <see cref="CleanupCompleted"/>(바닥 얼룩)와 청소 소리 요청(<see cref="SoundId.StainClean"/>)을 올립니다.
    /// 한 번 문지른 몫의 계산은 StainRules 그대로 (VR 손 · PC 문지르기(PcMopSwing) 모두 같은 판정).
    /// </summary>
    public sealed class ScrubProgress
    {
        readonly EventBus bus;

        /// <param name="required">다 지우는 데 문지를 거리 (m)</param>
        /// <param name="bus">완료 이벤트 · 소리 요청을 올릴 곳 (없으면 Completed 알림만)</param>
        public ScrubProgress(float required, EventBus bus = null)
        {
            Required = required;
            this.bus = bus;
        }

        public float Required { get; }
        /// <summary>남은 양 1 → 0</summary>
        public float Remaining { get; private set; } = 1f;
        public bool IsDone { get; private set; }

        /// <summary>다 지운 순간 한 번</summary>
        public event Action Completed;

        /// <summary>문지른 거리를 더함. 이번에 다 지워졌으면 true (그 뒤로는 늘 false)</summary>
        /// <param name="at">얼룩 자리 (청소 소리 위치)</param>
        public bool Add(float scrubbed, Vector3 at)
        {
            if (IsDone || scrubbed <= 0f) return false;
            Remaining = StainRules.Remaining(Remaining, scrubbed, Required);
            if (Remaining > 0f) return false;
            IsDone = true;
            bus?.Publish(new SoundRequested(SoundId.StainClean, at));
            bus?.Publish(new CleanupCompleted(CleanupKinds.FloorStain));
            Completed?.Invoke();
            return true;
        }
    }
}
