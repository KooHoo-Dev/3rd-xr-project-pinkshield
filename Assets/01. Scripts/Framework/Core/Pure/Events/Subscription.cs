using System;

namespace Core.Pure.Events
{
    public sealed class Subscription : IDisposable
    {
        private Action? release;

        public Subscription(Action release)
        {
            this.release = release;
        }

        public void Dispose()
        {
            release?.Invoke();
            release = null;
        }
    }
}
