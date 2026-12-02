using System;
using CardShop.Cards;
using UnityEngine;

namespace CardShop.Presentation
{
    /// <summary>
    /// 공개용 카드 오브젝트 재사용 (Quest 성능: TMP · Rigidbody · XRGrabInteractable 카드를 매번 만들지 않음).
    /// 대여 · 반납은 <see cref="RevealPool{T}"/>(프레임워크 ObjectPool)가 하고, 여기서는 카드 보이기 · 숨기기만 붙입니다.
    /// 만드는 방법은 CardRevealer가 넘겨줍니다.
    /// </summary>
    public sealed class CardRevealPool
    {
        readonly RevealPool<CardRevealView> pool;

        public CardRevealPool(Func<CardRevealView> create) => pool = new RevealPool<CardRevealView>(create, v => v.Hide());

        /// <summary>지금까지 만든 카드 수 (미리 데우기 목표와 비교).</summary>
        public int CreatedCount => pool.CreatedCount;

        /// <summary>쉬는 카드를 꺼내(없으면 새로 만들어) 보여 줍니다.</summary>
        public CardRevealView Show(CardData card, bool isNew, Vector3 position, Quaternion rotation, float scale)
        {
            CardRevealView view = pool.Take();
            view.Show(card, isNew, position, rotation, scale);
            return view;
        }

        /// <summary>화면에서 빼서 숨기고 쉬게 합니다.</summary>
        public void Recycle(CardRevealView view) => pool.Recycle(view);

        /// <summary>화면 목록에서만 뺌 (보관함으로 날아가는 중인 카드: 연출이 끝나면 <see cref="Rest"/>).</summary>
        public void Detach(CardRevealView view) => pool.Detach(view);

        /// <summary>목록에 없는 카드를 숨기고 쉬게 합니다 (이미 쉬는 카드면 무시).</summary>
        public void Rest(CardRevealView view) => pool.Rest(view);

        /// <summary>keep이 true인 카드만 남기고 화면의 카드를 모두 쉬게 합니다.</summary>
        public void RecycleAll(Predicate<CardRevealView> keep = null) => pool.RecycleAll(keep);

        /// <summary>미리 하나 만들어 쉬게 둠 (퇴근 후 데우기).</summary>
        public void AddSpare() => pool.AddSpare();
    }
}
