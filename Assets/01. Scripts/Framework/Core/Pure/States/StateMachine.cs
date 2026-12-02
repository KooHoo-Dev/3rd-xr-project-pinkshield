using System;
using System.Collections.Generic;

namespace Core.Pure.States
{
    public sealed class StateMachine<TStateId> where TStateId : struct, Enum
    {
        private readonly Dictionary<TStateId, IState> states = new Dictionary<TStateId, IState>();
        private IState? current;

        public event Action<TStateId, TStateId>? Changed;

        public TStateId CurrentId { get; private set; }

        public bool IsRunning => current != null;

        public StateMachine<TStateId> Register(TStateId id, IState state)
        {
            if (states.ContainsKey(id))
            {
                throw new InvalidOperationException($"State {id} is already registered.");
            }

            states.Add(id, state);
            return this;
        }

        public void Start(TStateId id)
        {
            if (current != null)
            {
                throw new InvalidOperationException($"State machine already started in {CurrentId}.");
            }

            current = Resolve(id);
            CurrentId = id;
            current.Enter();
        }

        public void ChangeTo(TStateId id)
        {
            if (current == null)
            {
                throw new InvalidOperationException("Start must be called before ChangeTo.");
            }

            if (EqualityComparer<TStateId>.Default.Equals(id, CurrentId))
            {
                return;
            }

            var next = Resolve(id);
            var previousId = CurrentId;
            current.Exit();
            current = next;
            CurrentId = id;
            next.Enter();
            Changed?.Invoke(previousId, id);
        }

        public void Tick(float deltaTime)
        {
            if (current is ITickableState tickable)
            {
                tickable.Tick(deltaTime);
            }
        }

        private IState Resolve(TStateId id)
        {
            return states.TryGetValue(id, out var state)
                ? state
                : throw new KeyNotFoundException($"State {id} is not registered.");
        }
    }
}
