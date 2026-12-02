using System;
using System.Collections.Generic;
using Core.Pure.States;

namespace CardShop.Logic
{
    /// <summary>
    /// 손님 · 도둑 한 명의 상태 기계 (순수 C#, 프레임워크 StateMachine 위, Step3_AiCleaningTests).
    /// - 어느 상태에서 어느 상태로 갈 수 있는지는 전이표(canChange)가 정하고, 표에 없는 전이는 거절(false)합니다.
    /// - 상태마다 하나의 IState가 등록되어 들어갈 때 · 나올 때(Entered · Exited)를 정확히 한 번씩 알립니다.
    /// - 기다리기 타이머는 "그 상태의 것"입니다: 상태가 바뀌거나 <see cref="Despawn"/>되면 지워져,
    ///   풀에 돌아간 뒤 남은 타이머가 다음 손님에게 잘못 전이를 일으키지 않습니다.
    /// 일시정지는 부르는 쪽이 Tick을 부르지 않는 것으로 합니다.
    /// </summary>
    public sealed class UnitFsm<TState> where TState : struct, Enum
    {
        readonly StateMachine<TState> machine = new StateMachine<TState>();
        readonly Func<TState, TState, bool> canChange;
        readonly TState gone;

        float waitLeft;
        Action onWaitDone;

        /// <summary>상태에 들어감 (그 상태의 IState.Enter)</summary>
        public event Action<TState> Entered;
        /// <summary>상태에서 나옴 (그 상태의 IState.Exit)</summary>
        public event Action<TState> Exited;

        /// <param name="gone">"없음" 상태 (풀에서 쉬는 중). 처음 상태이자 Despawn이 가는 곳 — 어느 상태에서든 갈 수 있음</param>
        /// <param name="canChange">(지금, 다음) → 갈 수 있나. gone으로 가는 것은 표와 상관없이 늘 허용</param>
        public UnitFsm(TState gone, Func<TState, TState, bool> canChange)
        {
            this.gone = gone;
            this.canChange = canChange ?? throw new ArgumentNullException(nameof(canChange));
            foreach (TState id in (TState[])Enum.GetValues(typeof(TState)))
                machine.Register(id, new Hook(this, id));
            machine.Start(gone); // 처음 "없음"에 들어가는 것은 알리지 않음 (아직 아무도 구독하지 않음)
        }

        public TState State => machine.CurrentId;
        public bool IsGone => EqualityComparer<TState>.Default.Equals(State, gone);
        /// <summary>기다리는 중인가 (그 상태의 타이머가 남음)</summary>
        public bool IsWaiting => onWaitDone != null;

        /// <summary>
        /// 다음 상태로. 같은 상태면 아무 일 없이 true (타이머도 그대로). 전이표에 없으면 false (상태 · 타이머 그대로).
        /// 바뀌면 그 상태의 타이머는 지워짐.
        /// </summary>
        public bool TryChange(TState next)
        {
            if (EqualityComparer<TState>.Default.Equals(next, State)) return true;
            bool toGone = EqualityComparer<TState>.Default.Equals(next, gone);
            if (!toGone && !canChange(State, next)) return false;
            ClearWait();
            machine.ChangeTo(next);
            return true;
        }

        /// <summary>풀로 돌려보냄: 어느 상태에서든 "없음"으로, 타이머도 지움.</summary>
        public void Despawn() => TryChange(gone);

        /// <summary>지금 상태에서 seconds초 뒤 done (상태가 바뀌면 취소). 기다리는 중에 다시 부르면 새 타이머로 바꿈.</summary>
        public void Wait(float seconds, Action done)
        {
            waitLeft = seconds;
            onWaitDone = done ?? throw new ArgumentNullException(nameof(done));
        }

        public void ClearWait()
        {
            onWaitDone = null;
            waitLeft = 0f;
        }

        /// <summary>타이머를 흘림 (일시정지 중에는 부르지 않음). 끝난 타이머는 한 번만 부름.</summary>
        public void Tick(float deltaTime)
        {
            machine.Tick(deltaTime);
        }

        void TickWait(float dt)
        {
            if (onWaitDone == null) return;
            waitLeft -= dt;
            if (waitLeft > 0f) return;
            Action done = onWaitDone;
            onWaitDone = null; // 먼저 지움: done 안에서 새로 Wait해도 지워지지 않게
            done();
        }

        // 상태 하나 = IState 하나. 들어가고 나올 때 알리고, 지금 상태일 때만 타이머가 흐름
        sealed class Hook : ITickableState
        {
            readonly UnitFsm<TState> owner;
            readonly TState id;

            public Hook(UnitFsm<TState> owner, TState id)
            {
                this.owner = owner;
                this.id = id;
            }

            public void Enter() => owner.Entered?.Invoke(id);
            public void Exit() => owner.Exited?.Invoke(id);
            public void Tick(float deltaTime) => owner.TickWait(deltaTime);
        }
    }
}
