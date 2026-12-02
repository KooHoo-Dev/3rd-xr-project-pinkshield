using UnityEngine;

namespace CardShop.Core
{
    /// <summary>
    /// PC "화면 고정" 자리 계산 (12-02, BUG-026 · 028): 카메라가 지금 보는 방향 정면, 화면 가운데보다 조금 위.
    /// <see cref="HeadPose"/>는 머리 <b>수평</b> 정면(VR: 고개를 숙여도 눈높이)이라, 계산대를 내려다보는 PC 시점에서는 화면 밖으로 나갔음.
    /// 앞면(-Z)이 카메라 쪽, 윗변이 화면 위쪽. 눈앞 팩 · 상자 카드 묶음이 같은 자리를 씀.
    /// </summary>
    public static class ScreenPose
    {
        /// <summary>화면 가운데보다 세로로 화면 높이의 이 비율만큼 위 (조준점을 가리지 않을 만큼만)</summary>
        public const float PcRaise = 0.06f;

        public static Pose InView(Camera cam, float distance, float raise)
        {
            float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            Vector3 dir = cam.transform.TransformDirection(new Vector3(0f, raise * 2f * tanV, 1f).normalized);
            return new Pose(cam.transform.position + dir * distance, Quaternion.LookRotation(dir, cam.transform.up));
        }
    }
}
