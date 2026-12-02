using CardShop.Cards;
using Core.Pure.Events;
using UnityEngine;

namespace CardShop.Logic
{
    /// <summary>
    /// 효과음 요청 (Step 3 중앙 오디오). 쓰레기 재질 소리(91~93) · 얼룩 청소 · 빗자루 맞음처럼 매장 바닥 소리는
    /// Sfx를 직접 부르지 않고 이 이벤트를 GameContext.Bus에 올리고, SoundRelay 한 곳이 받아서 냅니다.
    /// SoundId 번호는 그대로 (SoundBank 칸).
    /// </summary>
    public readonly struct SoundRequested : IEvent
    {
        public readonly SoundId Id;
        /// <summary>Id 칸이 비었을 때 대신 낼 칸 (종이 쓰레기 칸이 비어도 조용하지 않게, BUG-041). 없으면 Id와 같음</summary>
        public readonly SoundId Fallback;
        public readonly Vector3 Position;
        /// <summary>0 = 머리에서 듣는 것처럼 · 1 = 그 자리에서만</summary>
        public readonly float Spatial;
        /// <summary>크기 배율 0~1</summary>
        public readonly float Volume;

        public SoundRequested(SoundId id, Vector3 position, SoundId fallback, float spatial = 1f, float volume = 1f)
        {
            Id = id;
            Fallback = fallback;
            Position = position;
            Spatial = Mathf.Clamp01(spatial);
            Volume = Mathf.Clamp01(volume);
        }

        public SoundRequested(SoundId id, Vector3 position, float spatial = 1f, float volume = 1f)
            : this(id, position, id, spatial, volume) { }

        /// <summary>bus가 있으면 올림. 없으면 false (부르는 쪽이 대신할지 정함)</summary>
        public static bool Publish(EventBus bus, in SoundRequested request)
        {
            if (bus == null) return false;
            bus.Publish(request);
            return true;
        }
    }
}
