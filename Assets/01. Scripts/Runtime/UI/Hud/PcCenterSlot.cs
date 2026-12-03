using UnityEngine;

namespace CardShop.UI.Hud
{
    /// <summary>화면 가운데 자리를 쓰는 판 (개봉 결과판 · 2단계 계산 패널)</summary>
    public interface IPcCenterContent
    {
        /// <summary>다른 판이 가운데 자리를 가져가서 닫혀야 할 때</summary>
        void CloseFromSlot();

        /// <summary>판이 떠 있는 동안 좌클릭을 누름 (12-03 ①: 다른 키는 판에 오지 않음). 판이 그 입력을 써서 끝냈으면 true (월드로 넘기지 않음)</summary>
        bool OnPress(Vector2 pointer);
    }

    /// <summary>
    /// 화면 가운데 자리는 한 번에 판 하나만 (12-03 UI 개편, 순수 C# · PcCenterSlotTests).
    /// 새 판이 자리를 가져가면(<see cref="Claim"/>) 앞 판은 닫힘 → 개봉 결과판과 계산 패널이 동시에 뜨지 않음.
    /// 손(PcHand)이 클릭을 XRI에 넘기기 전에 <see cref="Press"/>로 지금 판에 먼저 물어봄.
    /// </summary>
    public static class PcCenterSlot
    {
        static IPcCenterContent current;

        public static IPcCenterContent Current => current;
        public static bool Busy => current != null;

        public static void Claim(IPcCenterContent content)
        {
            if (content == null || current == content) return;
            IPcCenterContent before = current;
            current = content;
            before?.CloseFromSlot();
        }

        public static void Release(IPcCenterContent content)
        {
            if (current == content) current = null;
        }

        /// <summary>지금 판에 입력을 먼저 넘김. 판이 썼으면 true</summary>
        public static bool Press(Vector2 pointer) => current != null && current.OnPress(pointer);

        /// <summary>테스트 · 씬 다시 불러오기용</summary>
        public static void Reset() => current = null;
    }
}
