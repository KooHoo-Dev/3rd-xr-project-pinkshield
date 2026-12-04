using System.Collections.Generic;
using UnityEngine;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC 화면 버튼 클릭 판정 넓히기 계산 (순수, ButtonPaddingTests). BUG-077: 바인더 속성 탭처럼 버튼이 촘촘히 붙은 줄에서
    /// 모든 버튼을 사방 똑같이(짧은 변의 18%) 넓혔더니 이웃 버튼의 넓힌 자리가 서로 겹쳐, 겹친 곳을 누르면 아래(나중에 그려진) 버튼이 눌렸음
    /// ('공기'를 가리켰는데 '무속성'이 눌림). 이웃과의 틈이 좁은 쪽은 틈의 절반까지만 넓혀 서로 겹치지 않게 합니다.
    /// </summary>
    public static class ButtonPadding
    {
        /// <summary>
        /// 변마다 넓힐 크기(양수) — Unity raycastPadding 순서(왼쪽, 아래, 오른쪽, 위)로 돌려줌. 부르는 쪽이 부호를 바꿔 넣음.
        /// <paramref name="others"/>는 같은 캔버스 안 이웃 버튼의 사각형(같은 좌표계). 마주 보는 변에 이웃이 없으면 pad 그대로.
        /// </summary>
        public static Vector4 Compute(Rect self, IReadOnlyList<Rect> others, float pad)
        {
            float left = pad, bottom = pad, right = pad, top = pad;
            if (others != null)
                for (int i = 0; i < others.Count; i++)
                {
                    Rect o = others[i];
                    bool sharesY = o.yMin < self.yMax && o.yMax > self.yMin;
                    bool sharesX = o.xMin < self.xMax && o.xMax > self.xMin;
                    if (sharesY)
                    {
                        if (o.center.x < self.center.x) left = Mathf.Min(left, Half(self.xMin - o.xMax));
                        else right = Mathf.Min(right, Half(o.xMin - self.xMax));
                    }
                    if (sharesX)
                    {
                        if (o.center.y < self.center.y) bottom = Mathf.Min(bottom, Half(self.yMin - o.yMax));
                        else top = Mathf.Min(top, Half(o.yMin - self.yMax));
                    }
                }
            return new Vector4(left, bottom, right, top);
        }

        static float Half(float gap) => Mathf.Max(0f, gap * 0.5f);
    }
}
