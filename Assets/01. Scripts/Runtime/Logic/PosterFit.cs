using UnityEngine;

namespace CardShop.Logic
{
    /// <summary>
    /// 액자 그림 맞춤 계산 (BUG-060, PosterFitTests). 순수 계산이라 판(Quad) 크기를 바꾸지 않고 UV(타일링 · 오프셋)만 돌려줍니다.
    /// 액자는 정적 배칭이라 런타임에 크기를 못 바꾸므로 이 방식을 씁니다. 결과는 Vector4 (타일링 x, y, 오프셋 x, y) = <c>_BaseMap_ST</c> 순서.
    /// - 배경: <see cref="Cover"/> 중앙 꽉 채움 (남는 쪽은 자름, 늘이지 않음)
    /// - 캐릭터: <see cref="Contain"/> 전체가 보이게 + 줄여서 배경 여백 확보 (Clamp 텍스처의 투명 가장자리가 채움)
    /// </summary>
    public static class PosterFit
    {
        /// <param name="texAspect">그림 가로 / 세로</param>
        /// <param name="quadAspect">판 가로 / 세로</param>
        public static Vector4 Cover(float texAspect, float quadAspect)
        {
            float t = Mathf.Max(0.0001f, texAspect), q = Mathf.Max(0.0001f, quadAspect);
            float tx = 1f, ty = 1f;
            if (t > q) tx = q / t; // 그림이 더 넓음 → 좌우를 자름
            else ty = t / q;       // 그림이 더 좁음 → 위아래를 자름
            return new Vector4(tx, ty, (1f - tx) * 0.5f, (1f - ty) * 0.5f);
        }

        /// <param name="scale">판에 꽉 차는 크기 대비 비율 (1 = 꽉 참, 0.85 = 15% 작게)</param>
        /// <param name="offsetY">그림 중심을 판 높이의 이 비율만큼 아래로 (0 = 가운데, 양수 = 아래)</param>
        public static Vector4 Contain(float texAspect, float quadAspect, float scale, float offsetY)
        {
            float t = Mathf.Max(0.0001f, texAspect), q = Mathf.Max(0.0001f, quadAspect);
            float h = Mathf.Max(0.01f, scale) * Mathf.Min(1f, q / t); // 판 높이 대비 그림 높이 (넓은 그림은 폭에 맞춰 낮아짐)
            float w = h * t;                                          // 판 높이 단위의 그림 폭
            float tx = q / w, ty = 1f / h;
            return new Vector4(tx, ty, (1f - tx) * 0.5f, 0.5f - ty * (0.5f - offsetY));
        }
    }
}
