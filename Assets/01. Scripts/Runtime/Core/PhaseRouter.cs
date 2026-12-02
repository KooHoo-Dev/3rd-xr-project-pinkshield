using System;
using System.Collections.Generic;
using Core.Pure.States;

namespace CardShop.Core
{
    /// <summary>
    /// 페이즈 전환 순서 (순수 C#, Step1_EconomyTests). GameFlow가 들고 씁니다. 전환 자체는 프레임워크 StateMachine이 하고,
    /// 이 클래스는 "알림을 새 페이즈 Enter 직전에" 보내는 일만 더합니다:
    /// 나가는 페이즈 Exit → 지금 페이즈가 바뀜 → 알림(이전, 다음) → 새 페이즈 Enter.
    /// StateMachine.Changed는 Enter 뒤에 오므로, Enter 안에서 바로 다음 페이즈로 가면(DayEnd → Business) 알림 순서가 뒤집혀 쓰지 않습니다.
    /// 같은 페이즈로 다시 가면(StateMachine은 무시) 예전처럼 나갔다 다시 들어옵니다.
    /// </summary>
    public sealed class PhaseRouter
    {
        readonly Dictionary<GamePhaseId, IGamePhase> phases = new Dictionary<GamePhaseId, IGamePhase>();
        readonly StateMachine<GamePhaseId> machine = new StateMachine<GamePhaseId>();
        readonly Action<GamePhaseId, GamePhaseId> announce;
        GamePhaseId enteringFrom; // 지금 들어가는 페이즈의 이전 페이즈

        /// <param name="announce">페이즈가 바뀔 때 (이전, 다음). 새 페이즈 Enter 직전에 불림</param>
        public PhaseRouter(Action<GamePhaseId, GamePhaseId> announce)
        {
            this.announce = announce ?? throw new ArgumentNullException(nameof(announce));
        }

        public GamePhaseId CurrentId => machine.IsRunning ? machine.CurrentId : GamePhaseId.None;
        public IGamePhase Current => machine.IsRunning ? phases[machine.CurrentId] : null;

        public void Register(IGamePhase phase)
        {
            machine.Register(phase.Id, new PhaseState(this, phase)); // 같은 Id를 두 번 넣으면 여기서 막힘
            phases.Add(phase.Id, phase);
        }

        public T Get<T>(GamePhaseId id) where T : class, IGamePhase => phases.TryGetValue(id, out IGamePhase p) ? p as T : null;

        public void GoTo(GamePhaseId next)
        {
            enteringFrom = CurrentId;
            if (!machine.IsRunning) { machine.Start(next); return; }
            if (next != machine.CurrentId) { machine.ChangeTo(next); return; }
            IGamePhase same = phases[next];
            same.Exit();
            Enter(same);
        }

        public void Tick(float deltaTime) => machine.Tick(deltaTime);

        // 알림 → Enter (Enter 안에서 또 GoTo해도 알림은 일어난 순서대로)
        void Enter(IGamePhase phase)
        {
            announce(enteringFrom, phase.Id);
            phase.Enter();
        }

        /// <summary>StateMachine에 넣는 페이즈 껍데기. Enter만 알림을 먼저 보냅니다.</summary>
        sealed class PhaseState : ITickableState
        {
            readonly PhaseRouter router;
            readonly IGamePhase phase;

            public PhaseState(PhaseRouter router, IGamePhase phase)
            {
                this.router = router;
                this.phase = phase;
            }

            public void Enter() => router.Enter(phase);
            public void Exit() => phase.Exit();
            public void Tick(float deltaTime) => phase.Tick(deltaTime);
        }
    }
}
