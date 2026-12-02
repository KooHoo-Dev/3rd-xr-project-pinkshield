using System;
using CardShop.Cards;
using CardShop.Interaction;
using CardShop.Logic;
using CardShop.Presentation;
using UnityEngine;

namespace CardShop.Cleanup
{
    /// <summary>
    /// 바닥 쓰레기 (기획서 5-1: 집어서 쓰레기통에). 쓰레기 오브젝트 자체에 붙습니다(HeldItem과 함께).
    /// 카드처럼 잡은 자리 그대로 들고 다니고(동적 어태치), 레이저로 멀리서 잡으면 레이저 끝에 매달려 옵니다.
    /// 들고 있는 동안 쓰레기통에 "여기에 버리기" 표시가 뜹니다.
    /// Step 3: CleanupDirector가 모양 견본(재질)별 풀에서 꺼내 다시 씀 — 버리거나 영업이 끝나면 부수지 않고 <see cref="Recycle"/>로 돌아감.
    /// 버리는 소리(깡통 · 종이 93)는 중앙 오디오(SoundRequested)로.
    /// </summary>
    [RequireComponent(typeof(HeldItem))]
    public sealed class TrashSpot : CleanupSpot
    {
        HeldItem held;
        TrashBin bin;

        /// <summary>풀로 돌려보내는 일 (CleanupDirector가 넣음). 없으면 예전처럼 부숨</summary>
        public Action<TrashSpot> Recycle { get; set; }

        public void Init(TrashBin trashBin)
        {
            bin = trashBin;
            if (held != null) return; // 풀에서 다시 꺼낸 것: 잡기 · 놓기 구독은 처음 한 번만
            held = GetComponent<HeldItem>();
            held.Grabbed += OnGrabbed;
            held.Released += OnReleased;
        }

        /// <summary>풀에서 다시 꺼냄: 안 치운 상태로, 이 자리를 쉬는 자리로, 다시 잡을 수 있게</summary>
        public void Reuse(Vector3 position, Quaternion rotation)
        {
            Revive();
            if (held == null) held = GetComponent<HeldItem>();
            held.PlaceAt(position, rotation);
            held.SetGrabbable(true);
        }

        /// <summary>영업 끝 · 버림: 풀이 있으면 꺼서 돌려보내고, 없으면 부숨</summary>
        public override void Discard()
        {
            if (bin != null) bin.EndCarry(transform);
            if (Recycle != null) Recycle(this);
            else Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (held != null)
            {
                held.Grabbed -= OnGrabbed;
                held.Released -= OnReleased;
            }
            if (bin != null) bin.EndCarry(transform);
        }

        void OnGrabbed(HeldItem _)
        {
            if (!IsDone && bin != null) bin.BeginCarry(transform);
        }

        void OnReleased(HeldItem item)
        {
            if (bin != null) bin.EndCarry(transform);
            if (IsDone || bin == null || (bin.IsPaused != null && bin.IsPaused()) || !bin.Contains(transform.position)) return;
            item.PlaceAt(transform.position, transform.rotation);
            item.SetGrabbable(false);
            SoundId drop = GrabSoundRules.DropSound(GrabSoundRules.TrashKind(name)); // 깡통 · 종이 93 (BUG-041)
            SoundRelay.Request(new SoundRequested(drop, transform.position, GrabSoundRules.Fallback(drop)));
            gameObject.SetActive(false); // 통 안으로 사라짐
            Complete();
        }
    }
}
