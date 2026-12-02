using UnityEngine;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC 마우스 둘러보기 계산 (BUG-040). PcRig는 결과(좌우 회전량 · 위아래 각도)만 카메라에 넣습니다.
    /// 예전: 마우스 1칸 = 0.12° (1600 DPI 마우스로 1cm에 약 75°, 보통 FPS의 4~7배), 위아래도 같은 속도, ±80°
    ///   → 좌우로 움직일 때 손이 조금만 위아래로 흔들려도 시점이 꿀렁여 VR 머리 흔들림처럼 어지러웠음.
    ///   커서를 다시 잠근 첫 프레임의 큰 이동량이 그대로 들어가 시점이 휙 튀기도 했음.
    /// 지금: 기본 0.07° (감도 "아주 빠르게" ≈ 예전 보통), 위아래 0.85배, 위 70° · 아래 75°,
    ///   다시 잠근 뒤 2프레임은 버림, 한 프레임에 한 축 최대 20°.
    /// 부드럽게 하기(스무딩)는 넣지 않음: 조준점이 늦게 따라오면 클릭이 빗나감 (BUG-036 같은 문제).
    /// 순수 계산이라 PcLookTests에서 확인합니다.
    /// </summary>
    public sealed class PcLook
    {
        public const float DegPerCount = 0.07f;   // 마우스 1칸(픽셀)당 각도, 감도 보통
        public const float VerticalScale = 0.85f; // 위아래는 좌우보다 조금 느리게
        public const float MaxUp = 70f;           // 올려다보기 한계 (°)
        public const float MaxDown = 75f;         // 내려다보기 한계 (°, 바닥 쓰레기 · 아래 칸이 보이게)
        public const float MaxStepDeg = 20f;      // 한 프레임에 한 축으로 돌 수 있는 최대 각도
        public const int SkipFramesAfterLock = 2; // 커서를 다시 잠근 뒤 버리는 프레임 수

        int skip;

        /// <summary>위아래 각도 (Unity Euler x: + = 아래, − = 위)</summary>
        public float Pitch { get; private set; }

        /// <summary>커서를 다시 잠갔음: 다음 몇 프레임의 이동량을 버림 (잠그며 포인터가 가운데로 옮겨 간 몫)</summary>
        public void Relocked() => skip = SkipFramesAfterLock;

        /// <summary>시점을 수평 정면으로 (구역을 옮긴 뒤)</summary>
        public void ResetPitch() => Pitch = 0f;

        /// <summary>이번 프레임 마우스 이동량(픽셀)으로 위아래 각도를 바꾸고, 좌우로 돌 각도(°, + = 오른쪽)를 돌려줌</summary>
        public float Tick(Vector2 delta, float sensitivity)
        {
            if (skip > 0) { skip--; return 0f; }
            Vector2 d = Step(delta, sensitivity);
            Pitch = ClampPitch(Pitch - d.y);
            return d.x;
        }

        /// <summary>이동량 → 각도 (x = 좌우, y = 위아래, 위아래 배수 · 한 프레임 최대 적용)</summary>
        public static Vector2 Step(Vector2 delta, float sensitivity)
        {
            float k = DegPerCount * Mathf.Max(0f, sensitivity);
            return new Vector2(
                Mathf.Clamp(delta.x * k, -MaxStepDeg, MaxStepDeg),
                Mathf.Clamp(delta.y * k * VerticalScale, -MaxStepDeg, MaxStepDeg));
        }

        public static float ClampPitch(float pitch) => Mathf.Clamp(pitch, -MaxUp, MaxDown);
    }
}
