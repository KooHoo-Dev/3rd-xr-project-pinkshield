using CardShop.Customers;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC 계산 작업 자리(12-03): E를 누르는 동안 바코드 스캐너를 손에 들고, 떼면 놓음 (놓으면 스캐너가 스스로 거치대로 돌아감).
    /// 커서가 스캐너 위에 없어도 들어지게 코드로 집음. PcHand가 매 프레임 부름.
    /// </summary>
    public sealed class PcScannerHold
    {
        BarcodeScanner scanner;

        /// <param name="want">E를 누르고 있음</param>
        /// <returns>지금 스캐너를 들고 있는가 (PcHand는 이 동안 "선택 중"을 유지해 XRI가 놓지 않게 함)</returns>
        public bool Update(XRRayInteractor ray, bool want)
        {
            if (!want || ray == null) return false;
            if (!ray.hasSelection)
            {
                if (scanner == null) scanner = Object.FindAnyObjectByType<BarcodeScanner>();
                if (scanner == null || ray.interactionManager == null) return false;
                var grab = scanner.GetComponent<XRGrabInteractable>();
                if (grab == null || grab.isSelected) return false; // 다른 손 · 다른 것이 이미 쥠
                ray.interactionManager.SelectEnter((IXRSelectInteractor)ray, grab);
            }
            return ray.hasSelection && ray.interactablesSelected[0].transform.GetComponent<BarcodeScanner>() != null;
        }
    }
}
