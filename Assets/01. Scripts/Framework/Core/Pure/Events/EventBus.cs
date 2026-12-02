using System;
using System.Collections.Generic;

namespace Core.Pure.Events
{
    public sealed class EventBus
    {
        private readonly Dictionary<Type, Delegate> handlers = new Dictionary<Type, Delegate>();

        public IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : struct, IEvent
        {
            var key = typeof(TEvent);
            var combined = handlers.TryGetValue(key, out var existing) ? Delegate.Combine(existing, handler) : handler;
            if (combined != null)
            {
                handlers[key] = combined;
            }

            return new Subscription(() => Unsubscribe(handler));
        }

        public void Unsubscribe<TEvent>(Action<TEvent> handler) where TEvent : struct, IEvent
        {
            var key = typeof(TEvent);
            if (!handlers.TryGetValue(key, out var existing))
            {
                return;
            }

            var remaining = Delegate.Remove(existing, handler);
            if (remaining == null)
            {
                handlers.Remove(key);
                return;
            }

            handlers[key] = remaining;
        }

        public void Publish<TEvent>(in TEvent payload) where TEvent : struct, IEvent
        {
            if (handlers.TryGetValue(typeof(TEvent), out var handler))
            {
                ((Action<TEvent>)handler).Invoke(payload);
            }
        }

        public int CountSubscribers<TEvent>() where TEvent : struct, IEvent
        {
            return handlers.TryGetValue(typeof(TEvent), out var handler) ? handler.GetInvocationList().Length : 0;
        }
    }
}
