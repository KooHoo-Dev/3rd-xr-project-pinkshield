using UnityEngine;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// 화면 가운데 판(<see cref="PcCenterPanel"/>)의 크기 계산 (12-03 UI 개편, 순수 계산 · PcCenterPanelLayoutTests).
    /// 화면 캔버스는 1920×1080 기준 · 세로 맞춤이라 캔버스 높이는 늘 1080, 너비는 1080 × 화면 비율.
    /// 판은 가운데(0.5, 0.5)에 고정하고, 다른 화면 UI와 겹치지 않게 크기를 줄임:
    /// - 왼쪽 위 상태 카드 · 할 일 카드(x 32 ~ 372) → 양옆을 SideReserve만큼 비움 (가운데 판이라 양쪽 같게)
    /// - 오른쪽 위 [돌아가기] 판(위에서 92px까지) → 위 여백 TopMargin
    /// - 화면 아래 키 줄 · 자막(아래에서 ~84px) → 아래 여백 BottomMargin
    /// </summary>
    public static class PcCenterPanelLayout
    {
        public const float ReferenceHeight = 1080f;
        public const float MaxWidth = 1040f;
        public const float MinWidth = 520f;
        public const float MaxHeight = 680f;
        public const float TopMargin = 110f;
        public const float BottomMargin = 96f;
        /// <summary>왼쪽 위 상태 카드 오른쪽 끝(32 + 340) + 여유 40</summary>
        public const float SideReserve = 412f;

        /// <summary>화면 픽셀 크기 → 캔버스 크기 (세로 1080 맞춤)</summary>
        public static Vector2 CanvasSize(float screenWidth, float screenHeight) =>
            new Vector2(ReferenceHeight * Mathf.Max(1f, screenWidth) / Mathf.Max(1f, screenHeight), ReferenceHeight);

        /// <summary>내용이 원하는 높이(wantHeight)를 받아 실제 판 크기</summary>
        public static Vector2 Size(Vector2 canvas, float wantHeight)
        {
            float w = Mathf.Min(MaxWidth, Mathf.Max(MinWidth, canvas.x - 2f * SideReserve));
            // 가운데 고정이라 위 · 아래가 같은 만큼 줄어듦 → 큰 쪽 여백 기준
            float room = canvas.y - 2f * Mathf.Max(TopMargin, BottomMargin);
            float h = Mathf.Min(Mathf.Min(wantHeight, MaxHeight), room);
            return new Vector2(w, Mathf.Max(0f, h));
        }

        /// <summary>판이 캔버스에서 차지하는 사각형 (왼아래 원점, 캔버스 단위)</summary>
        public static Rect Area(Vector2 canvas, Vector2 size) =>
            new Rect((canvas.x - size.x) * 0.5f, (canvas.y - size.y) * 0.5f, size.x, size.y);
    }
}
