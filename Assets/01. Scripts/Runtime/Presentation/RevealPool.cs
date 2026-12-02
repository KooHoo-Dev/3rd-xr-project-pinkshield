using System;
using System.Collections.Generic;
using Core.Pure.Pooling;

namespace CardShop.Presentation
{
    /// <summary>
    /// 공개 연출용 오브젝트 대여 · 반납 (순수 C#, 프레임워크 ObjectPool 위, Step2_CardBinderTests). CardRevealPool이 카드 오브젝트로 씁니다.
    /// 화면에 나온 것(Shown)을 따로 들고 있어 "이것만 남기고 모두 반납"을 할 수 있고,
    /// 보관함으로 날아가는 중인 것처럼 화면 목록에서만 빼 두었다가(Detach) 나중에 반납(Rest)할 수도 있습니다.
    /// 같은 것을 두 번 반납하면 무시하고 false — 예전 Stack 풀은 두 번 들어가 같은 카드가 두 자리에 나올 수 있었음.
    /// </summary>
    public sealed class RevealPool<T> where T : class
    {
        readonly ObjectPool<T> pool;
        readonly List<T> shown = new List<T>();

        /// <param name="create">새로 만들기</param>
        /// <param name="onRest">반납할 때 (숨기기). 미리 만들 때도 불림</param>
        public RevealPool(Func<T> create, Action<T> onRest)
        {
            if (create == null) throw new ArgumentNullException(nameof(create));
            pool = new ObjectPool<T>(() => { CreatedCount++; return create(); }, null, onRest);
        }

        /// <summary>지금까지 만든 수 (미리 데우기 목표와 비교)</summary>
        public int CreatedCount { get; private set; }
        /// <summary>빌려 간 수 (화면 + 날아가는 중)</summary>
        public int TakenCount => pool.ActiveCount;
        /// <summary>쉬는 수</summary>
        public int IdleCount => pool.IdleCount;
        /// <summary>화면 목록에 있는 수</summary>
        public int ShownCount => shown.Count;

        /// <summary>빌려서 화면 목록에 넣음 (쉬는 것이 없으면 새로 만듦)</summary>
        public T Take()
        {
            T item = pool.Take();
            shown.Add(item);
            return item;
        }

        /// <summary>화면에서 빼고 반납</summary>
        public void Recycle(T item)
        {
            if (item == null) return;
            shown.Remove(item);
            Rest(item);
        }

        /// <summary>화면 목록에서만 뺌 (반납은 나중에 <see cref="Rest"/>)</summary>
        public void Detach(T item) => shown.Remove(item);

        /// <summary>반납. 이미 반납했거나 이 풀 것이 아니면 아무것도 안 하고 false</summary>
        public bool Rest(T item)
        {
            if (item == null) return false;
            try
            {
                pool.Return(item);
                return true;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        /// <summary>keep이 true인 것만 남기고 화면의 것을 모두 반납</summary>
        public void RecycleAll(Predicate<T> keep = null)
        {
            for (int i = shown.Count - 1; i >= 0; i--)
            {
                T item = shown[i];
                if (keep != null && keep(item)) continue;
                shown.RemoveAt(i);
                Rest(item);
            }
        }

        /// <summary>하나 미리 만들어 쉬게 둠</summary>
        public void AddSpare() => pool.Prewarm(1);
    }
}
