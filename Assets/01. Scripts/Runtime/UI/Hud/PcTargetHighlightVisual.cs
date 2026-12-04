using UnityEngine;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// 대상 하이라이트의 모양 규칙 (12-04, 순수 · PcTargetHighlightTests). 그리는 쪽은 <see cref="PcTargetHighlightView"/>.
    /// - 테마: 튜토리얼 = 금색(<see cref="UiTheme.HighlightTutorial"/>) 1.2초 부드러운 숨, 경고 = 코랄 빨강(<see cref="UiTheme.HighlightWarning"/>) 0.55초 빠른 숨
    /// - 근접 · 호버 감쇠: 가까이 가거나 호버 이름표가 뜨면 작고 옅게 (집기 · 클릭 시야를 가리지 않게)
    /// - 화면 가장자리: 대상이 화면 밖 · 등 뒤면 안전 여백 안 테두리에서 대상 쪽을 가리키는 자리 · 각도
    /// </summary>
    public static class PcTargetHighlightVisual
    {
        public const float TutorialPeriod = 1.2f;
        public const float WarningPeriod = 0.55f;

        /// <summary>이보다 가까우면 가장 옅게, 멀면 그대로 (m)</summary>
        public const float NearDistance = 0.8f;
        public const float FarDistance = 2.5f;
        public const float MinFade = 0.3f;
        /// <summary>호버 이름표가 떠 있을 때 최대 세기</summary>
        public const float HoverFade = 0.35f;
        /// <summary>화면 가장자리 화살표의 안전 여백 (화면 높이 비율)</summary>
        public const float EdgeMargin = 0.07f;

        public static Color ColorOf(HighlightKind kind) =>
            kind == HighlightKind.Warning ? UiTheme.HighlightWarning : UiTheme.HighlightTutorial;

        public static float PeriodOf(HighlightKind kind) =>
            kind == HighlightKind.Warning ? WarningPeriod : TutorialPeriod;

        /// <summary>숨 0~1 (사인, 주기 = PeriodOf)</summary>
        public static float Breath(float time, HighlightKind kind) =>
            0.5f + 0.5f * Mathf.Sin(time * Mathf.PI * 2f / PeriodOf(kind));

        /// <summary>퍼지는 고리 0→1 (한 주기마다 다시 0부터)</summary>
        public static float Ripple(float time, HighlightKind kind) => Mathf.Repeat(time / PeriodOf(kind), 1f);

        /// <summary>근접 · 호버 감쇠 (MinFade~1). 멀면 1, 가까울수록 MinFade, 호버 이름표가 대상 위에 떠 있으면 HoverFade 이하</summary>
        public static float Proximity(float distance, bool hoverLabel)
        {
            float far = Mathf.InverseLerp(NearDistance, FarDistance, distance);
            float f = Mathf.Lerp(MinFade, 1f, far);
            return hoverLabel ? Mathf.Min(f, HoverFade) : f;
        }

        /// <summary>뷰포트 점(Camera.WorldToViewportPoint)이 카메라 앞 · 화면 안인가</summary>
        public static bool IsOnScreen(Vector3 viewport) =>
            viewport.z > 0f && viewport.x >= 0f && viewport.x <= 1f && viewport.y >= 0f && viewport.y <= 1f;

        /// <summary>
        /// 화면 밖 대상을 가리키는 가장자리 자리 (뷰포트 0~1)와 화살표 각도(도, 0 = 오른쪽, 90 = 위).
        /// 등 뒤 대상은 뷰포트가 뒤집혀 나오므로 방향을 되돌리고, 바로 뒤면 아래쪽.
        /// </summary>
        /// <param name="aspect">화면 가로 ÷ 세로</param>
        public static Vector2 EdgePoint(Vector3 viewport, float aspect, out float angleDeg)
        {
            if (aspect <= 0f) aspect = 16f / 9f;
            var d = new Vector2(viewport.x - 0.5f, viewport.y - 0.5f);
            if (viewport.z < 0f) d = -d;
            if (d.sqrMagnitude < 1e-6f) d = Vector2.down;
            float hx = 0.5f - EdgeMargin / aspect, hy = 0.5f - EdgeMargin;
            float tx = Mathf.Abs(d.x) > 1e-6f ? hx / Mathf.Abs(d.x) : float.PositiveInfinity;
            float ty = Mathf.Abs(d.y) > 1e-6f ? hy / Mathf.Abs(d.y) : float.PositiveInfinity;
            float t = Mathf.Min(tx, ty);
            angleDeg = Mathf.Atan2(d.y, d.x * aspect) * Mathf.Rad2Deg;
            return new Vector2(0.5f + d.x * t, 0.5f + d.y * t);
        }
    }
}
