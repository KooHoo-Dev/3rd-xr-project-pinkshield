using CardShop.Customers;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC: 찍은 물건을 쥔 채 조준점으로 종이봉투를 가리키고 왼쪽 클릭 → 바로 봉투에 담기 (PC_UI_전면개편_설계 3-4, 12-01 긴급 수정).
    /// 예전에는 봉투 바로 위로 가져가 오른쪽 클릭으로 놓아야 했는데, 쥔 물건이 화면 아래쪽에 있어 봉투 위를 맞추기 어려웠음.
    /// 담기 판정 · 안내(안 찍은 물건 거부 등)는 그대로 CheckoutCounter가 함: 물건을 봉투 안 자리로 옮긴 뒤 손에서 놓기만 함.
    /// 봉투 판정: ① 조준점 레이가 봉투(또는 그 자식) 콜라이더에 닿음 ② 콜라이더가 없으면 레이가 봉투 입구 가까이 지나감.
    /// </summary>
    public static class PcBagDrop
    {
        const float Reach = 3f;                 // PcHand와 같게
        const float NearMargin = 0.06f;         // ② 봉투 입구 반지름에 더하는 여유 (m)
        static readonly RaycastHit[] hits = new RaycastHit[16];
        static PaperBag cached;

        /// <summary>쥔 물건이 봉투에 담을 수 있는 물건이고, 조준점이 봉투를 가리키는가</summary>
        public static bool Aiming(XRRayInteractor ray, out ScannableItem item, out PaperBag bag)
        {
            item = null;
            bag = null;
            if (ray == null || !ray.hasSelection || !(ray.interactablesSelected[0] is XRGrabInteractable grab)) return false;
            item = grab.GetComponent<ScannableItem>();
            if (item == null) return false;
            bag = Bag();
            if (bag == null || !bag.isActiveAndEnabled) return false;

            Transform aim = ray.transform;
            int n = Physics.RaycastNonAlloc(aim.position, aim.forward, hits, Reach, ~0, QueryTriggerInteraction.Ignore);
            Collider first = null;
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                Collider c = hits[i].collider;
                if (c.transform.IsChildOf(item.transform) || hits[i].distance >= best) continue;
                if (c.GetComponentInParent<CharacterController>() != null) continue; // 내 몸
                best = hits[i].distance;
                first = c;
            }
            if (first != null && first.GetComponentInParent<PaperBag>() == bag) return true;

            // ② 봉투에 콜라이더가 없을 때: 입구 가운데와 레이 사이 거리
            Vector3 center = bag.transform.TransformPoint(new Vector3(0f, bag.InnerSize.y * 0.5f, 0f));
            float along = Vector3.Dot(center - aim.position, aim.forward);
            if (along <= 0f || along > Reach) return false;
            if (first != null && best < along - 0.15f) return false; // 봉투보다 확실히 앞에 다른 것이 있음
            float radius = Mathf.Max(bag.InnerSize.x, bag.InnerSize.z) * 0.5f * bag.transform.lossyScale.x + NearMargin;
            return (aim.position + aim.forward * along - center).magnitude <= radius;
        }

        /// <summary>가리킨 봉투에 쥔 물건을 담음. 담기를 시도했으면 true (안 찍은 물건이면 계산대가 안내하고 물건은 제자리로)</summary>
        public static bool TryDrop(XRRayInteractor ray)
        {
            if (!Aiming(ray, out ScannableItem item, out PaperBag bag)) return false;
            var grab = (XRGrabInteractable)ray.interactablesSelected[0];
            // 봉투 안쪽에 둔 뒤 바로 놓음 → CheckoutCounter.OnReleased가 bag.Contains로 담기 판정
            item.transform.position = bag.transform.TransformPoint(new Vector3(0f, bag.InnerSize.y * 0.4f, 0f));
            ray.interactionManager.SelectExit((IXRSelectInteractor)ray, (IXRSelectInteractable)grab);
            return true;
        }

        static PaperBag Bag()
        {
            if (cached == null) cached = Object.FindAnyObjectByType<PaperBag>();
            return cached;
        }
    }
}
