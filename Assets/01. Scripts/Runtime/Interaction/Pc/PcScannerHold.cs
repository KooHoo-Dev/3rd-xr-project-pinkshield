using CardShop.Customers;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC 계산 작업 자리(12-03): E를 누르는 순간 바코드 스캐너를 손에 들고, 떼는 순간 놓음 (놓으면 스캐너가 스스로 거치대로 돌아감).
    /// 커서가 스캐너 위에 없어도 들어지게 코드로 집고, 놓는 것도 XRI 입력 값을 기다리지 않고 바로 함 (한 프레임 늦지 않게).
    /// PcHand가 매 프레임 부름.
    /// </summary>
    public sealed class PcScannerHold
    {
        BarcodeScanner scanner;
        XRGrabInteractable held; // 이 클래스가 집은 스캐너

        /// <param name="want">E를 누르고 있음</param>
        /// <returns>지금 스캐너를 들고 있는가 (PcHand는 이 동안 "선택 중"을 유지해 XRI가 놓지 않게 함)</returns>
        public bool Update(XRRayInteractor ray, bool want)
        {
            if (ray == null) return false;
            if (!want)
            {
                Release(ray);
                return false;
            }
            if (!ray.hasSelection)
            {
                if (scanner == null) scanner = Object.FindAnyObjectByType<BarcodeScanner>();
                if (scanner == null || ray.interactionManager == null) return false;
                var grab = scanner.GetComponent<XRGrabInteractable>();
                if (grab == null || grab.isSelected) return false; // 다른 손 · 다른 것이 이미 쥠
                ray.interactionManager.SelectEnter((IXRSelectInteractor)ray, grab); // 바로 (같은 프레임)
                held = grab;
            }
            return ray.hasSelection && ray.interactablesSelected[0].transform.GetComponent<BarcodeScanner>() != null;
        }

        /// <summary>작업 자리를 나올 때 (12-03 ③): E를 누르고 있어도 지금 바로 놓음. 놓으면 스캐너가 스스로 거치대로 (BUG-047)</summary>
        public void ForceRelease(XRRayInteractor ray) { if (ray != null) Release(ray); }

        // E를 뗌: 내가 집은 스캐너를 그 자리에서 놓음 (거치대로 돌아가는 건 스캐너가 함)
        void Release(XRRayInteractor ray)
        {
            if (held == null) return;
            if (ray.interactionManager != null && ray.hasSelection && ray.interactablesSelected[0] == (IXRSelectInteractable)held)
                ray.interactionManager.SelectExit((IXRSelectInteractor)ray, held);
            held = null;
        }
    }
}
