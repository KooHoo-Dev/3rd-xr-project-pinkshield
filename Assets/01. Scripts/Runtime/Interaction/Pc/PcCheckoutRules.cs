using UnityEngine;

namespace CardShop.Interaction.Pc
{
    /// <summary>PC 계산 작업 자리의 순수 판정 (12-03, 테스트됨): 끌기 시작 거리 · 봉투 넓힌 담기 칸.</summary>
    public static class PcCheckoutRules
    {
        /// <summary>이만큼 움직이면 "클릭"이 아니라 "끌기"로 봄 (px)</summary>
        public const float DragPixels = 10f;
        /// <summary>봉투 화면 사각형을 사방으로 이 비율만큼 넓혀 담기 칸으로 (널널하게)</summary>
        public const float BagExpand = 0.4f;

        public static bool IsDrag(Vector2 start, Vector2 now, float threshold = DragPixels) =>
            (now - start).sqrMagnitude >= threshold * threshold;

        /// <summary>점 p가 사각형(min~max)을 짧은 변 × fraction만큼 사방으로 넓힌 안인가</summary>
        public static bool InExpandedRect(Vector2 p, Vector2 min, Vector2 max, float fraction = BagExpand)
        {
            Vector2 size = max - min;
            float pad = Mathf.Min(size.x, size.y) * fraction;
            return p.x >= min.x - pad && p.x <= max.x + pad && p.y >= min.y - pad && p.y <= max.y + pad;
        }
    }
}
