using System.Collections.Generic;
using CardShop.Cleanup;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC: 떨어진 팩(RackPack)을 쥔 채 조준점으로 꽂이의 빈 칸을 가리키고 왼쪽 클릭 → 그 칸에 꽂기 (BUG-038, PcBagDrop과 같은 방식).
    /// 꽂이는 "빈 칸 0.18m 안에서 놓으면 꽂힘"(PackRack.TryReturn)인데, PC는 쥔 물건이 화면 오른쪽 아래 0.45m 앞에 고정이라
    /// 칸 가까이에 놓을 방법이 없었음 → 팩을 고른 칸 자리로 옮긴 뒤 손에서 놓기만 함. 꽂기 판정 · 소리 · 튜토리얼 신호는 그대로
    /// RackPack.OnReleased → PackRack.TryReturn → Returned (일시정지 중이면 TryReturn이 거절 → 팩은 그 자리에서 떨어짐).
    /// 칸 고르기: ① 조준점 레이가 닿은 곳에서 <see cref="NearHit"/> 안의 가장 가까운 빈 칸 ② 없으면 레이와 칸 사이가 <see cref="NearRay"/> 안인 빈 칸.
    /// </summary>
    public static class PcRackDrop
    {
        const float Reach = 3f;                 // PcHand와 같게
        public const float NearHit = 0.3f;      // ① 닿은 곳 ~ 칸 (m)
        public const float NearRay = 0.12f;     // ② 레이 ~ 칸 (m)
        const float BlockMargin = 0.15f;        // ② 칸보다 이만큼 앞에 다른 것이 있으면 가려진 것
        static readonly RaycastHit[] hits = new RaycastHit[16];
        static readonly List<Vector3> slotPos = new List<Vector3>();
        static readonly List<bool> slotEmpty = new List<bool>();

        /// <summary>쥔 물건이 흐트러진 꽂이 팩이고, 조준점이 그 꽂이의 빈 칸을 가리키는가</summary>
        public static bool Aiming(XRRayInteractor ray, out RackPack pack, out int slot)
        {
            pack = null;
            slot = -1;
            if (ray == null || !ray.hasSelection || !(ray.interactablesSelected[0] is XRGrabInteractable grab)) return false;
            pack = grab.GetComponent<RackPack>();
            if (pack == null || pack.InRack || pack.Rack == null) return false;
            PackRack rack = pack.Rack;

            Transform aim = ray.transform;
            int n = Physics.RaycastNonAlloc(aim.position, aim.forward, hits, Reach, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            Vector3? hitPoint = null;
            for (int i = 0; i < n; i++)
            {
                Collider c = hits[i].collider;
                if (c.transform.IsChildOf(pack.transform) || hits[i].distance >= best) continue;
                if (c.GetComponentInParent<CharacterController>() != null) continue; // 내 몸
                best = hits[i].distance;
                hitPoint = hits[i].point;
            }

            slotPos.Clear();
            slotEmpty.Clear();
            for (int i = 0; i < rack.SlotCount; i++)
            {
                slotPos.Add(rack.SlotPosition(i));
                slotEmpty.Add(rack.IsEmptySlot(i));
            }
            slot = PickSlot(hitPoint, aim.position, aim.forward, Reach, slotPos, slotEmpty);
            return slot >= 0;
        }

        /// <summary>가리킨 빈 칸에 쥔 팩을 꽂음. 꽂기를 시도했으면 true</summary>
        public static bool TryDrop(XRRayInteractor ray)
        {
            if (!Aiming(ray, out RackPack pack, out int slot)) return false;
            var grab = (XRGrabInteractable)ray.interactablesSelected[0];
            pack.transform.position = pack.Rack.SlotPosition(slot); // 칸 자리에서 놓음 → TryReturn이 이 칸을 고름
            ray.interactionManager.SelectExit((IXRSelectInteractor)ray, (IXRSelectInteractable)grab);
            return true;
        }

        /// <summary>
        /// 꽂이 작업 자리의 오른쪽 클릭: 가리킨 팩이 꽂혀 있으면 칸에서 빼 바로 손에 쥠 (12-03). 꺼냈으면 true.
        /// 빼는 규칙(일시정지 중 거절 등)은 PackRack.TakeOut이 가짐
        /// </summary>
        public static bool TakeBack(XRRayInteractor ray)
        {
            if (ray == null || ray.hasSelection || !ray.TryGetCurrent3DRaycastHit(out RaycastHit hit)) return false;
            RackPack pack = hit.collider.GetComponentInParent<RackPack>();
            if (pack == null || pack.Rack == null || !pack.Rack.TakeOut(pack)) return false;
            var grab = pack.GetComponent<XRGrabInteractable>();
            if (grab == null || ray.interactionManager == null) return true;
            ray.interactionManager.SelectEnter((IXRSelectInteractor)ray, grab);
            return true;
        }

        /// <summary>
        /// 순수 계산 (PcRackDropTests). 빈 칸 중 ① hitPoint에서 NearHit 안의 가장 가까운 칸, 없으면 ② 레이 앞쪽 reach 안에서
        /// 레이와의 거리가 NearRay 안인 가장 가까운 칸 (hitPoint가 그 칸보다 확실히 앞이면 가려진 것으로 뺌). 없으면 -1
        /// </summary>
        public static int PickSlot(Vector3? hitPoint, Vector3 origin, Vector3 direction, float reach,
            IReadOnlyList<Vector3> slots, IReadOnlyList<bool> empty)
        {
            int best = -1;
            if (hitPoint.HasValue)
            {
                float bestSqr = NearHit * NearHit;
                for (int i = 0; i < slots.Count; i++)
                {
                    if (!empty[i]) continue;
                    float d = (slots[i] - hitPoint.Value).sqrMagnitude;
                    if (d <= bestSqr) { bestSqr = d; best = i; }
                }
                if (best >= 0) return best;
            }

            Vector3 dir = direction.normalized;
            float hitAlong = hitPoint.HasValue ? Vector3.Dot(hitPoint.Value - origin, dir) : float.MaxValue;
            float bestPerp = NearRay;
            for (int i = 0; i < slots.Count; i++)
            {
                if (!empty[i]) continue;
                float along = Vector3.Dot(slots[i] - origin, dir);
                if (along <= 0f || along > reach) continue;
                if (hitAlong < along - BlockMargin) continue; // 칸보다 앞에 다른 것이 있음
                float perp = (origin + dir * along - slots[i]).magnitude;
                if (perp <= bestPerp) { bestPerp = perp; best = i; }
            }
            return best;
        }
    }
}
