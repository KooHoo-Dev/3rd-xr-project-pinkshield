using UnityEngine.InputSystem;

namespace CardShop.Interaction.Pc
{
    /// <summary>이번 프레임에 실제로 누른 키 · 버튼 (뜻을 붙이기 전)</summary>
    public readonly struct PcRawKeys
    {
        public readonly bool LeftDown, LeftHeld, RightDown, RightHeld, EDown, EHeld, FDown, FHeld, SpaceDown, SpaceHeld;

        public PcRawKeys(bool leftDown, bool leftHeld, bool rightDown, bool rightHeld, bool eDown, bool eHeld,
            bool fDown, bool fHeld, bool spaceDown, bool spaceHeld)
        {
            LeftDown = leftDown; LeftHeld = leftHeld; RightDown = rightDown; RightHeld = rightHeld;
            EDown = eDown; EHeld = eHeld; FDown = fDown; FHeld = fHeld; SpaceDown = spaceDown; SpaceHeld = spaceHeld;
        }

        public static PcRawKeys Read(Mouse mouse, Keyboard keys)
        {
            bool k = keys != null;
            return new PcRawKeys(mouse.leftButton.wasPressedThisFrame, mouse.leftButton.isPressed,
                mouse.rightButton.wasPressedThisFrame, mouse.rightButton.isPressed,
                k && keys.eKey.wasPressedThisFrame, k && keys.eKey.isPressed,
                k && keys.fKey.wasPressedThisFrame, k && keys.fKey.isPressed,
                k && keys.spaceKey.wasPressedThisFrame, k && keys.spaceKey.isPressed);
        }
    }

    /// <summary>키에 붙인 뜻: 집기(그립) · 쓰기(트리거) · 스캐너 들기 · 물건 클릭</summary>
    public readonly struct PcKeyMeaning
    {
        public readonly bool GrabDown, GrabHeld, UseDown, UseHeld;
        /// <summary>계산 자리: E를 누르는 동안 스캐너를 듦</summary>
        public readonly bool ScannerWanted;
        /// <summary>쥔 물건을 봉투 · 쓰레기통 · 꽂이에 넣거나, 쓰레기를 줍거나, 대걸레를 휘두르는 "클릭" (좌클릭 · F, 계산 자리는 좌클릭만)</summary>
        public readonly bool ClickDown;
        /// <summary>E가 스캐너 키로 쓰이는 자리인가 (계산)</summary>
        public readonly bool ToolMode;

        public PcKeyMeaning(bool grabDown, bool grabHeld, bool useDown, bool useHeld, bool scannerWanted, bool clickDown, bool toolMode)
        {
            GrabDown = grabDown; GrabHeld = grabHeld; UseDown = useDown; UseHeld = useHeld;
            ScannerWanted = scannerWanted; ClickDown = clickDown; ToolMode = toolMode;
        }
    }

    /// <summary>
    /// 자리마다 키의 뜻을 정하는 한 곳 (12-03 UI 개편 ③, 순수 계산 · PcStationKeysTests). 예전에는 PcHand 안에 계산 자리 분기가 섞여 있었음.
    /// - 평소 · 팩 뜯기 · 꽂이: 우클릭 · E = 집기, 좌클릭 · F · Space = 쓰기 (FPS식, 12-01)
    /// - 계산(<see cref="PcStationKind.Checkout"/>): 우클릭 = 집기(나가기는 PcFocusView가 먼저 씀), E = 스캐너 들기,
    ///   좌클릭 = 쓰기(스캔), <b>F는 안 씀</b>(스캔만 되고 담기는 안 되던 반쪽 동작 없앰), Space = 결제(PcCheckoutInput)
    /// </summary>
    public static class PcStationKeys
    {
        public static PcKeyMeaning Map(PcStationKind? station, PcRawKeys k)
        {
            if (station == PcStationKind.Checkout)
            {
                return new PcKeyMeaning(k.RightDown, k.RightDown || k.RightHeld, k.LeftDown, k.LeftDown || k.LeftHeld,
                    k.EHeld, k.LeftDown, true);
            }
            bool grabDown = k.RightDown || k.EDown;
            bool useDown = k.LeftDown || k.FDown || k.SpaceDown;
            // 한 프레임 안에 눌렀다 뗀 짧은 클릭도 한 프레임은 누른 것으로 (XRI는 넘긴 값을 다음 프레임에 읽음)
            return new PcKeyMeaning(grabDown, grabDown || k.RightHeld || k.EHeld,
                useDown, useDown || k.LeftHeld || k.FHeld || k.SpaceHeld,
                false, k.LeftDown || k.FDown, false);
        }
    }
}
