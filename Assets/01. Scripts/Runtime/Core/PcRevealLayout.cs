using UnityEngine;

namespace CardShop.Core
{
    /// <summary>
    /// PC 개봉 연출의 크기 · 자리를 <b>화면 비율</b>로 정하는 순수 계산 (12-02 피드백 A, BUG-031 · 042 · 045 · 039).
    /// VR은 눈앞(HMD) 기준 미터 크기 그대로. PC는 모니터와 눈 사이 거리가 있어 화면에서 크게 보여도 괜찮으므로,
    /// "화면 높이의 몇 %"로 크기를 정하고 모든 자리를 카메라 기준으로 둡니다 → 계산대에 붙어 있든 떨어져 있든 같은 화면.
    /// 조정은 이 파일의 상수 한 곳에서.
    /// </summary>
    public static class PcRevealLayout
    {
        /// <summary>눈앞 팩 · 카드 묶음 거리 (m). 가까이 두고 배율을 낮춰, 계산대에 바짝 붙어도 카드가 판에 파묻히지 않게</summary>
        public const float Distance = 0.35f;
        /// <summary>눈앞에 든 팩 높이 / 화면 높이</summary>
        public const float PackScreen = 0.5f;
        /// <summary>넘기는 카드 높이 / 화면 높이 (1팩 · 상자 같게)</summary>
        public const float CardScreen = 0.65f;
        /// <summary>10팩 한 줄 너비 / 화면 너비</summary>
        public const float RowScreenWidth = 0.85f;
        /// <summary>10팩 한 줄 거리 (m)</summary>
        public const float RowDistance = 0.5f;
        /// <summary>건너뛰기 게이지 둥근 판 지름 / 화면 높이 (BUG-058: 카드 아래 빈자리 17.5%에 들어가게)</summary>
        public const float GaugeScreen = 0.12f;
        /// <summary>카드 아랫변 ↔ 게이지 둥근 판 윗변 / 화면 높이</summary>
        public const float GaugeGapScreen = 0.015f;
        /// <summary>카드 실물 높이 (배율 1일 때, 63×88mm)</summary>
        public const float CardHeight = 0.088f;

        /// <summary>거리 distance에서 화면 세로 전체가 덮는 높이 (m)</summary>
        public static float ViewHeight(float fovDeg, float distance) =>
            2f * distance * Mathf.Tan(Mathf.Clamp(fovDeg, 1f, 179f) * 0.5f * Mathf.Deg2Rad);

        /// <summary>높이 worldHeight(m)인 물건이 거리 distance에서 화면 높이의 screenRatio가 되려면 곱할 배율</summary>
        public static float ScaleFor(float fovDeg, float distance, float worldHeight, float screenRatio) =>
            worldHeight <= 0.0001f ? 1f : screenRatio * ViewHeight(fovDeg, distance) / worldHeight;

        /// <summary>넘기는 카드 배율 (화면 높이의 CardScreen)</summary>
        public static float CardScale(float fovDeg, float distance) => ScaleFor(fovDeg, distance, CardHeight, CardScreen);

        /// <summary>
        /// 넘기는 카드 배율로 거꾸로 구한, 카드 거리에서 화면 세로 전체가 덮는 높이 (m).
        /// 카드가 화면 높이의 CardScreen이므로 FOV를 몰라도 됨
        /// </summary>
        public static float ViewHeightAtCard(float cardScale) => CardHeight * cardScale / CardScreen;

        /// <summary>10팩 한 줄에서 팩 중심 사이 간격 (m): 줄 전체가 화면 너비의 RowScreenWidth</summary>
        public static float RowStep(float fovDeg, float aspect, int count) =>
            RowScreenWidth * ViewHeight(fovDeg, RowDistance) * Mathf.Max(0.1f, aspect) / Mathf.Max(1, count);

        /// <summary>카메라 정면 · 카메라 위아래 기준 한 줄의 index번째 자리 (왼쪽 → 오른쪽). 앞면(-Z)이 카메라 쪽</summary>
        public static Pose RowPose(Vector3 camPos, Quaternion camRot, int index, int count, float step)
        {
            float offset = (index - (count - 1) * 0.5f) * step;
            return new Pose(camPos + camRot * new Vector3(offset, 0f, RowDistance), camRot);
        }

        /// <summary>카메라 정면, 화면 가운데보다 화면 높이의 raise만큼 위 (ScreenPose와 같은 자리, 순수 계산판)</summary>
        public static Pose InView(Vector3 camPos, Quaternion camRot, float fovDeg, float distance, float raise)
        {
            float tanV = Mathf.Tan(Mathf.Clamp(fovDeg, 1f, 179f) * 0.5f * Mathf.Deg2Rad);
            Vector3 dir = camRot * new Vector3(0f, raise * 2f * tanV, 1f).normalized;
            return new Pose(camPos + dir * distance, Quaternion.LookRotation(dir, camRot * Vector3.up));
        }
    }
}
