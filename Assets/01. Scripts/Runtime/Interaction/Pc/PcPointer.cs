using UnityEngine;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC 포인터 자리 하나 (12-01 슬라임 커서 통합). 슬라임 커서를 그리는 곳 = 손 레이가 나가는 곳 = 클릭이 닿는 곳.
    /// - 둘러보기(커서 잠김): 화면 가운데
    /// - 메뉴(일시정지) · 커서가 풀린 때: 마우스 자리 (창 안으로 제한)
    /// 순수 계산이라 EditMode 테스트로 확인합니다.
    /// </summary>
    public static class PcPointer
    {
        /// <param name="free">마우스가 자유롭게 움직이는가 (메뉴 · 커서 풀림)</param>
        /// <param name="mouse">마우스 화면 좌표 (px, 왼쪽 아래 0)</param>
        /// <param name="screen">화면 크기 (px)</param>
        public static Vector2 ScreenPosition(bool free, Vector2 mouse, Vector2 screen)
        {
            if (!free) return screen * 0.5f;
            return new Vector2(Mathf.Clamp(mouse.x, 0f, screen.x), Mathf.Clamp(mouse.y, 0f, screen.y));
        }

        /// <summary>카메라 기준 레이 방향 (손은 카메라 자식이라 이 회전을 localRotation으로 씀). 화면 가운데면 정면.</summary>
        public static Quaternion LocalAim(Camera cam, Vector2 screenPosition)
        {
            if (cam == null) return Quaternion.identity;
            Vector3 world = cam.ScreenPointToRay(screenPosition).direction;
            Vector3 local = cam.transform.InverseTransformDirection(world);
            return local.sqrMagnitude > 0f ? Quaternion.LookRotation(local, Vector3.up) : Quaternion.identity;
        }

        /// <summary>화면 좌표 → 화면 가운데 기준 캔버스 좌표 (CanvasScaler 배율로 나눔: 해상도가 바뀌어도 같은 자리)</summary>
        public static Vector2 ToCanvas(Vector2 screenPosition, Vector2 screen, float scaleFactor) =>
            (screenPosition - screen * 0.5f) / Mathf.Max(0.0001f, scaleFactor);
    }
}
