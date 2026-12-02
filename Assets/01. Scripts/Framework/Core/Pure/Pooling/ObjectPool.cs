using System;
using System.Collections.Generic;

namespace Core.Pure.Pooling
{
    public sealed class ObjectPool<T> where T : class
    {
        private readonly Stack<T> idle = new Stack<T>();
        private readonly HashSet<T> active = new HashSet<T>(ReferenceComparer<T>.Shared);
        private readonly Func<T> create;
        private readonly Action<T> onTake;
        private readonly Action<T> onReturn;

        public ObjectPool(Func<T> create, Action<T>? onTake = null, Action<T>? onReturn = null)
        {
            this.create = create;
            this.onTake = onTake ?? IgnoreItem;
            this.onReturn = onReturn ?? IgnoreItem;
        }

        public int ActiveCount => active.Count;

        public int IdleCount => idle.Count;

        public void Prewarm(int count)
        {
            for (var index = 0; index < count; index++)
            {
                var item = create();
                onReturn(item);
                idle.Push(item);
            }
        }

        public T Take()
        {
            var item = idle.Count > 0 ? idle.Pop() : create();
            active.Add(item);
            onTake(item);
            return item;
        }

        public void Return(T item)
        {
            if (!active.Remove(item))
            {
                throw new InvalidOperationException("Item was not taken from this pool or was already returned.");
            }

            onReturn(item);
            idle.Push(item);
        }

        private static void IgnoreItem(T item)
        {
        }
    }
}
