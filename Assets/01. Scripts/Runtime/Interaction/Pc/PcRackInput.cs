using CardShop.Cleanup;
using CardShop.Core;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC 팩 꽂이 작업 자리 (12-03 어지럼 줄이기). 꽂이(<see cref="PackRack"/>)를 왼쪽 클릭하면 (빈손이거나 흐트러진 팩을 쥔 채)
    /// 꽂이 전체가 보이게 시점이 고정되고 커서가 풀립니다 (<see cref="PcStation"/>). Esc · [돌아가기]로 나옴.
    /// 작업 자리 안: 쥔 팩 + 빈 칸 왼쪽 클릭 = 꽂기 (기존 PcRackDrop, 커서 자리로), 꽂힌 팩 우클릭 = 꺼내 들기 (PcRackDrop.TakeBack).
    /// 오른쪽 클릭이 "꺼내기"라 나가기는 Esc만. 카드 진열대(ShelfController)는 씬 구조를 본 뒤 따로 (12-03 결정).
    /// </summary>
    public sealed class PcRackInput
    {
        const float ViewPitchDeg = 20f;  // 꽂이를 조금 내려다보는 각도
        const float PadMeters = 0.25f;

        readonly PcHand hand;
        readonly PcFocusView focus;
        readonly Camera cam;
        PcStation station;

        public PcRackInput(PcHand hand, PcFocusView focus, Camera camera)
        {
            this.hand = hand;
            this.focus = focus;
            cam = camera;
        }

        /// <summary>PcHand가 클릭을 XRI에 넘기기 전에 부름. 꽂이 작업 자리에 들어가는 데 쓴 클릭이면 true</summary>
        public bool ConsumeClick(bool useDown, bool holding)
        {
            if (!useDown || station != null || focus.Active || focus.Blend > 0f) return false;
            var ray = hand.Interactor;
            if (holding && !(ray.interactablesSelected[0] is XRGrabInteractable g && g.GetComponent<RackPack>() != null)) return false;
            if (!ray.TryGetCurrent3DRaycastHit(out RaycastHit hit)) return false;
            PackRack rack = hit.collider.GetComponentInParent<PackRack>();
            if (rack == null)
            {
                RackPack pack = hit.collider.GetComponentInParent<RackPack>();
                rack = pack != null ? pack.Rack : null;
            }
            return rack != null && Enter(rack);
        }

        bool Enter(PackRack rack)
        {
            if (rack.SlotCount == 0) return false;
            Vector3 first = rack.SlotPosition(0);
            var b = new Bounds(first, Vector3.zero);
            for (int i = 1; i < rack.SlotCount; i++) b.Encapsulate(rack.SlotPosition(i));
            float horiz = Mathf.Max(b.size.x, b.size.z) + PadMeters * 2f;
            Vector3 toPlayer = cam.transform.position - b.center;
            toPlayer.y = 0f;
            toPlayer = toPlayer.sqrMagnitude > 1e-4f ? toPlayer.normalized : -rack.transform.forward;
            float pitch = ViewPitchDeg * Mathf.Deg2Rad;
            Vector3 facing = toPlayer * Mathf.Cos(pitch) + Vector3.up * Mathf.Sin(pitch);

            var s = new PcStation
            {
                Watch = rack.transform, RightClickExits = false, RightClickTakesBack = true,
                Hint = "돌아가기  <color=#E2BE6A>[Esc]</color>",
            };
            focus.FitView(s, b.center, facing, Vector3.up, new Vector2(horiz, b.size.y + horiz * 0.5f + PadMeters));
            s.Exited = () => { if (station == s) station = null; };
            if (!focus.Begin(s)) return false;
            station = s;
            return true;
        }
    }
}
