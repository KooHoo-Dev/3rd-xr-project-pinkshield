using CardShop.Cleanup;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC 쓰레기 치우기 (12-01 키 상호작용 통합): 빈손으로 쓰레기에 왼쪽 클릭 = 줍기 → 쓰레기통을 보고 왼쪽 클릭 = 버리기.
    /// - 주운 쓰레기는 화면 <b>오른쪽 아래 구석에 작게</b>(<see cref="CarryScale"/>배) 들림 — 가운데를 가리지 않으면서 쥔 것이 보임.
    ///   (12-02 Play: 처음엔 숨겼더니 들고 있는 느낌이 없었음 → BUG-033. 자리는 PcHand의 쓰레기 자리)
    ///   들고 있는 동안은 쓰레기통 표시(DropHint)와 조준점 안내가 어디로 가야 하는지 알려 줌.
    /// - 버리기 판정 · 완료 · 소리는 그대로 TrashSpot이 함: 쓰레기를 통 안 자리로 옮긴 뒤 손에서 놓기만 함 (PcBagDrop과 같은 방식).
    /// - 버릴 때 · 오른쪽 클릭으로 내려놓을 때 원래 크기로 돌아온 뒤 통 안으로 사라지거나 바닥으로 떨어짐.
    /// </summary>
    public static class PcTrashDrop
    {
        const float Reach = 3f;                 // PcHand와 같게 (쓰레기통 조준)
        /// <summary>쓰레기를 줍는 거리 (m). 12-02: 손 레이 전체(3m)였던 것을 줄임 — 멀리 있는 쓰레기가 지나가다 잡히지 않게</summary>
        public const float PickReach = 1.8f;
        static readonly RaycastHit[] hits = new RaycastHit[16];
        static TrashBin cached;
        /// <summary>들고 있는 동안 크기 배율 (구석에 작게)</summary>
        public const float CarryScale = 0.6f;
        static TrashSpot carried;
        static Vector3 carriedScale;
        static bool carriedTrackScale;

        /// <summary>쓰레기를 쥐고 있음 (PcHand가 손 자리를 구석으로)</summary>
        public static bool Carrying => carried != null;

        /// <summary>바닥에 남아 있는 쓰레기 (줍기 대상)</summary>
        public static bool IsLooseTrash(object interactable) =>
            interactable is Component c && c.TryGetComponent(out TrashSpot t) && !t.IsDone;

        /// <summary>빈손으로 가리킨 쓰레기가 줍는 거리(<see cref="PickReach"/>) 밖</summary>
        public static bool HoveringFarTrash(XRRayInteractor ray)
        {
            if (ray == null || ray.hasSelection || ray.interactablesHovered.Count == 0) return false;
            if (!IsLooseTrash(ray.interactablesHovered[0])) return false;
            var trash = (Component)ray.interactablesHovered[0];
            float d = ray.TryGetCurrent3DRaycastHit(out RaycastHit hit) ? hit.distance
                : Vector3.Distance(ray.transform.position, trash.transform.position);
            return d > PickReach;
        }

        /// <summary>쓰레기를 쥐고 조준점이 쓰레기통을 가리키는가</summary>
        public static bool Aiming(XRRayInteractor ray, out TrashSpot trash, out TrashBin bin)
        {
            trash = null;
            bin = null;
            if (ray == null || !ray.hasSelection || !(ray.interactablesSelected[0] is XRGrabInteractable grab)) return false;
            trash = grab.GetComponent<TrashSpot>();
            if (trash == null || trash.IsDone) return false;
            bin = Bin();
            if (bin == null || !bin.isActiveAndEnabled) return false;

            Transform aim = ray.transform;
            int n = Physics.RaycastNonAlloc(aim.position, aim.forward, hits, Reach, ~0, QueryTriggerInteraction.Ignore);
            Collider first = null;
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                Collider c = hits[i].collider;
                if (c.transform.IsChildOf(trash.transform) || hits[i].distance >= best) continue;
                if (c.GetComponentInParent<CharacterController>() != null) continue; // 내 몸
                best = hits[i].distance;
                first = c;
            }
            if (first != null && first.GetComponentInParent<TrashBin>() == bin) return true;

            // 통에 맞는 콜라이더가 없을 때: 레이가 통 세로축에 가장 가까워지는 곳이 통 입구 원기둥 안인가
            Vector3 rel = aim.position - bin.transform.position;
            Vector3 dir = aim.forward;
            float flat = dir.x * dir.x + dir.z * dir.z;
            if (flat < 0.0001f) return false;
            float t = Mathf.Clamp(-(rel.x * dir.x + rel.z * dir.z) / flat, 0f, Reach);
            if (first != null && best < t - 0.15f) return false; // 통보다 확실히 앞에 다른 것이 있음
            return bin.Contains(aim.position + dir * t);
        }

        /// <summary>가리킨 쓰레기통에 쥔 쓰레기를 버림. 버리기를 시도했으면 true</summary>
        public static bool TryDrop(XRRayInteractor ray)
        {
            if (!Aiming(ray, out TrashSpot trash, out TrashBin bin)) return false;
            Restore();
            // 통 안쪽(입구 아래)에 둔 뒤 바로 놓음 → TrashSpot.OnReleased가 bin.Contains로 버림 판정
            trash.transform.position = bin.transform.TransformPoint(new Vector3(0f, 0.3f, 0f));
            var grab = (XRGrabInteractable)ray.interactablesSelected[0];
            ray.interactionManager.SelectExit((IXRSelectInteractor)ray, (IXRSelectInteractable)grab);
            return true;
        }

        /// <summary>매 프레임 (PcHand): 쥔 쓰레기는 작게, 놓으면 원래 크기로</summary>
        public static void UpdateCarry(XRRayInteractor ray)
        {
            TrashSpot now = null;
            if (ray != null && ray.hasSelection && ray.interactablesSelected[0] is XRGrabInteractable g) now = g.GetComponent<TrashSpot>();
            if (now == carried) return;
            Restore();
            if (now == null) return;
            carried = now;
            carriedScale = now.transform.localScale;
            // 쥔 물건은 XRI가 매 프레임 잡을 때 크기로 되돌리므로(trackScale) 들고 있는 동안만 끔
            var grab = now.GetComponent<XRGrabInteractable>();
            carriedTrackScale = grab.trackScale;
            grab.trackScale = false;
            now.transform.localScale = carriedScale * CarryScale;
        }

        static void Restore()
        {
            if (carried != null)
            {
                carried.transform.localScale = carriedScale;
                if (carried.TryGetComponent(out XRGrabInteractable grab)) grab.trackScale = carriedTrackScale;
            }
            carried = null;
        }

        static TrashBin Bin()
        {
            if (cached == null) cached = Object.FindAnyObjectByType<TrashBin>();
            return cached;
        }
    }
}
