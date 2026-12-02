using System;
using System.Collections.Generic;
using Core.Pure.Pooling;

namespace CardShop.Logic
{
    /// <summary>
    /// 종류(키)별 오브젝트 풀 (순수 C#, 프레임워크 ObjectPool 위, Step3_AiCleaningTests).
    /// 손님 몸은 외형 프리팹별, 바닥 쓰레기는 모양 견본(종이 · 깡통 재질)별로 따로 쉬게 둡니다 — 꺼낸 것이 다른 모양이면 안 되므로.
    /// 같은 것을 두 번 돌려주거나 이 풀 것이 아니면 무시하고 false (예외 없음: 영업 끝 정리가 두 번 불려도 안전).
    /// </summary>
    public sealed class KeyedPool<TKey, T> where T : class
    {
        readonly Dictionary<TKey, ObjectPool<T>> pools = new Dictionary<TKey, ObjectPool<T>>();
        readonly Dictionary<T, TKey> keyOf = new Dictionary<T, TKey>();
        readonly Func<TKey, T> create;
        readonly Action<T> onTake;
        readonly Action<T> onReturn;

        /// <param name="create">키의 새 것을 만듦 (쉬는 것이 없을 때)</param>
        /// <param name="onTake">꺼낼 때 (켜기 등)</param>
        /// <param name="onReturn">돌려줄 때 (끄기 · 상태 지우기)</param>
        public KeyedPool(Func<TKey, T> create, Action<T> onTake = null, Action<T> onReturn = null)
        {
            this.create = create ?? throw new ArgumentNullException(nameof(create));
            this.onTake = onTake;
            this.onReturn = onReturn;
        }

        /// <summary>지금까지 새로 만든 수 (재사용 확인용)</summary>
        public int CreatedCount { get; private set; }
        /// <summary>꺼내 쓰는 중인 수 (모든 키)</summary>
        public int ActiveCount => keyOf.Count;

        /// <summary>이 키에서 쉬는 수</summary>
        public int IdleCount(TKey key) => pools.TryGetValue(key, out ObjectPool<T> p) ? p.IdleCount : 0;

        /// <summary>키의 것을 하나 꺼냄 (쉬는 것이 없으면 새로 만듦)</summary>
        public T Take(TKey key)
        {
            T item = Pool(key).Take();
            keyOf[item] = key;
            return item;
        }

        /// <summary>쓰는 중인 것인가</summary>
        public bool IsTaken(T item) => item != null && keyOf.ContainsKey(item);

        /// <summary>돌려줌. 이미 돌려줬거나 이 풀 것이 아니면 false</summary>
        public bool Return(T item)
        {
            if (item == null || !keyOf.TryGetValue(item, out TKey key)) return false;
            keyOf.Remove(item);
            pools[key].Return(item);
            return true;
        }

        ObjectPool<T> Pool(TKey key)
        {
            if (pools.TryGetValue(key, out ObjectPool<T> p)) return p;
            p = new ObjectPool<T>(() => { CreatedCount++; return create(key); }, onTake, onReturn);
            pools.Add(key, p);
            return p;
        }
    }
}
