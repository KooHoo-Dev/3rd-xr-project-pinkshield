using Core.Pure.Events;

namespace CardShop.Core
{
    /// <summary>페이즈가 바뀜 (이벤트 버스, GameContext.Bus). GameEvents.PhaseChanged와 같은 때 · 같은 순서로 갑니다 (새 페이즈 Enter 직전).</summary>
    public readonly struct PhaseChangedEvent : IEvent
    {
        public readonly GamePhaseId From, To;

        public PhaseChangedEvent(GamePhaseId from, GamePhaseId to)
        {
            From = from;
            To = to;
        }
    }

    /// <summary>일시정지가 켜지거나 꺼짐 (이벤트 버스). 헤드셋 벗음 · 포커스 잃음 · 일시정지 메뉴.</summary>
    public readonly struct PausedChangedEvent : IEvent
    {
        public readonly bool Paused;

        public PausedChangedEvent(bool paused) => Paused = paused;
    }
}
