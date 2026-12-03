using CardShop.Presentation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC 바인더 페이지 넘기기 (12-03): 마우스 휠 · A/D · ←/→ · 화면 양 끝 클릭.
    /// 바인더를 보는 동안(<see cref="PcFocusView"/>)만 돌고, 모니터에서는 돌지 않음 (A/D가 버튼 이동에 쓰이므로).
    /// 방향 판정은 순수 함수(테스트됨), 이 클래스는 입력을 읽어 <see cref="BinderView"/>에 잇기만 함.
    /// </summary>
    public static class PcBinderNav
    {
        /// <summary>화면 가로의 이 비율만큼 양 끝을 "넘기기 칸"으로 (왼쪽 · 오른쪽)</summary>
        public const float EdgeFraction = 0.07f;

        /// <summary>휠 위로 = 이전 쪽, 아래로 = 다음 쪽 (한 칸 값이 설정마다 달라 방향만 봄). 0이면 안 돌림</summary>
        public static int Wheel(float scrollY) => scrollY > 0.01f ? -1 : scrollY < -0.01f ? 1 : 0;

        /// <summary>왼쪽 키(A · ←) = -1, 오른쪽 키(D · →) = +1, 둘 다 · 둘 다 아님 = 0</summary>
        public static int Keys(bool left, bool right) => left == right ? 0 : left ? -1 : 1;

        /// <summary>화면 양 끝 클릭: 왼쪽 끝 = -1, 오른쪽 끝 = +1, 그 밖 = 0</summary>
        public static int Edge(float x, float screenWidth)
        {
            if (screenWidth <= 0f) return 0;
            float t = x / screenWidth;
            return t <= EdgeFraction ? -1 : t >= 1f - EdgeFraction ? 1 : 0;
        }

        static BinderView viewing;
        static int viewedFrame = -10;

        /// <summary>PC 화면 보기로 이 바인더를 보고 있는가 (Tick이 지난 프레임까지 불렸나). 바인더 옆 판매 판(BinderSellBar)이 씀</summary>
        public static bool IsViewing(BinderView binder) => binder != null && binder == viewing && Time.frameCount - viewedFrame <= 1;

        /// <summary>지금 PC 화면 보기로 보는 바인더 (없으면 null). "다음 할 일"(PcNextStepBar)이 고른 카드를 봄</summary>
        public static BinderView Current => IsViewing(viewing) ? viewing : null;

        /// <summary>이번 프레임의 입력으로 바인더 쪽을 넘김. 넘겼으면 true</summary>
        public static bool Tick(BinderView binder)
        {
            if (binder == null) return false;
            viewing = binder;
            viewedFrame = Time.frameCount;
            Keyboard k = Keyboard.current;
            Mouse m = Mouse.current;
            int dir = 0;
            if (k != null)
                dir = Keys(k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame,
                           k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame);
            if (m != null)
            {
                if (dir == 0) dir = Wheel(m.scroll.ReadValue().y);
                if (dir == 0 && m.leftButton.wasPressedThisFrame) dir = Edge(m.position.ReadValue().x, Screen.width);
            }
            if (dir == 0) return false;
            int before = binder.Page;
            if (dir > 0) binder.NextPage(); else binder.PreviousPage();
            return binder.Page != before;
        }
    }
}
