using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Core.Pure.Pooling
{
    internal sealed class ReferenceComparer<T> : IEqualityComparer<T> where T : class
    {
        public static readonly ReferenceComparer<T> Shared = new ReferenceComparer<T>();

        public bool Equals(T? left, T? right)
        {
            return ReferenceEquals(left, right);
        }

        public int GetHashCode(T item)
        {
            return RuntimeHelpers.GetHashCode(item);
        }
    }
}
