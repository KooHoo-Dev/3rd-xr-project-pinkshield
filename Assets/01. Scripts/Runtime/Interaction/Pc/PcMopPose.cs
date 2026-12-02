using CardShop.Cleanup;
using UnityEngine;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC 대걸레 자세 계산 (BUG-037). 매 프레임 "대걸레가 있어야 할 자세"를 바로 구하고, 손(holdPoint)은 그 자세가 나오는 자리에 둠.
    /// 예전 방식: 손 자리에 "목표 − 지금 머리"의 절반을 계속 더해 머리를 끌어옴 + 대걸레 방향은 카메라를 그대로 따라감
    ///   → 물건이 한 프레임 늦게 따라와 출렁이고, 마우스를 돌리면 1.2m 막대가 지렛대처럼 크게 휨. 휘두르기 기울기는 매 프레임 곱해져 마구 돎.
    /// 지금: ① 머리 목표 = 조준점이 닿은 곳 바닥 위 2cm ② 막대(로컬 +Y)는 머리 → 어깨 쪽 ③ 솔의 넓은 면(로컬 X)은 화면 좌우
    ///   ④ 집은 자리(useDynamicAttach의 붙잡은 점)의 상대 자세를 거꾸로 적용해 손 자리를 구함 → 되먹임이 없어 출렁임 · 누적 회전이 없음.
    /// <see cref="Solve"/>는 순수 계산 (PcMopPoseTests).
    /// </summary>
    public static class PcMopPose
    {
        public const float Reach = 2.2f;          // 머리가 갈 수 있는 거리 (m)
        public const float Above = 0.02f;         // 닿은 면에서 머리를 이만큼 띄움 (m)
        const float ShoulderDown = 0.35f;         // 어깨 = 눈에서 아래로 (m)
        const float ShoulderSide = 0.15f;         // 어깨 = 오른쪽으로 (m)
        public const float StainMargin = 0.05f;   // 얼룩 반경 바깥으로 이만큼까지 "얼룩 조준" (m)

        // Step 3 판정 최적화: 같은 프레임에 PcAim(문지르기 조준 표시)과 PcHand(머리 자세)가 같은 조준으로 각각 레이를 쏘던 것을 한 번으로.
        // 프레임 · 조준 자리 · 방향 · 대걸레가 모두 같을 때만 지난 결과를 씀 (하나라도 다르면 새로 쏨 → 결과는 예전과 같음)
        static int cachedFrame = -1;
        static Vector3 cachedFrom, cachedDir, cachedTarget;
        static Transform cachedMop;

        /// <summary>조준점이 가리키는 머리 목표 (월드). 대걸레 자신 · 내 몸 · 트리거는 지나감. 닿는 것이 없으면 Reach 앞</summary>
        public static Vector3 AimTarget(Transform aim, Transform mop, RaycastHit[] buffer)
        {
            Vector3 from = aim.position, dir = aim.forward;
            int frame = Time.frameCount;
            if (Application.isPlaying && frame == cachedFrame && mop == cachedMop && from == cachedFrom && dir == cachedDir) return cachedTarget;
            Vector3 target = Cast(aim, mop, buffer);
            cachedFrame = frame;
            cachedMop = mop;
            cachedFrom = from;
            cachedDir = dir;
            cachedTarget = target;
            return target;
        }

        static Vector3 Cast(Transform aim, Transform mop, RaycastHit[] buffer)
        {
            Vector3 target = aim.position + aim.forward * Reach;
            int n = Physics.RaycastNonAlloc(aim.position, aim.forward, buffer, Reach, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (buffer[i].collider.transform.IsChildOf(mop) || buffer[i].distance >= best) continue;
                if (buffer[i].collider.GetComponentInParent<CharacterController>() != null) continue; // 내 몸
                best = buffer[i].distance;
                target = buffer[i].point + buffer[i].normal * Above;
            }
            return target;
        }

        /// <summary>대걸레를 쥔 채 조준점이 아직 남은 얼룩 위를 가리키는가 (PcAim.MopScrub)</summary>
        public static bool AimingStain(Transform aim, Transform mop, RaycastHit[] buffer) =>
            StainSpot.AnyNear(AimTarget(aim, mop, buffer), StainMargin);

        /// <summary>어깨 자리 (막대 끝이 향할 곳): 눈 아래 · 조금 오른쪽</summary>
        public static Vector3 Shoulder(Transform eye)
        {
            Vector3 right = Vector3.ProjectOnPlane(eye.right, Vector3.up);
            right = right.sqrMagnitude > 1e-6f ? right.normalized : Vector3.right;
            return eye.position + Vector3.down * ShoulderDown + right * ShoulderSide;
        }

        /// <summary>
        /// 손(holdPoint)이 있어야 할 자세. 실제 대걸레 · 머리 · 집은 점의 지금 자세에서 상대 위치를 읽어 <see cref="Solve"/>에 넘김
        /// (집은 동안 셋은 함께 움직이므로 상대 위치는 변하지 않음).
        /// </summary>
        public static Pose HoldPose(Transform mop, Transform attach, Vector3 headWorld, Vector3 headTarget, Vector3 shoulder,
            Vector3 viewForward, Quaternion tilt)
        {
            Quaternion inv = Quaternion.Inverse(mop.rotation);
            Vector3 headOffset = inv * (headWorld - mop.position);
            Vector3 attachPos = inv * (attach.position - mop.position);
            Quaternion attachRot = inv * attach.rotation;
            return Solve(headTarget, shoulder, viewForward, tilt, headOffset, attachPos, attachRot, out _);
        }

        /// <summary>
        /// 순수 계산. 대걸레 자세(mopPose)를 정한 뒤 손 자세를 돌려줌.
        /// headOffset · attachPos · attachRot = 대걸레 기준(회전만, 크기 포함 안 함) 머리 · 집은 점의 상대 자리.
        /// tilt = 휘두르기 기울기 (머리를 축으로 그 순간 각도만큼, 누적 없음).
        /// </summary>
        public static Pose Solve(Vector3 headTarget, Vector3 shoulder, Vector3 viewForward, Quaternion tilt,
            Vector3 headOffset, Vector3 attachPos, Quaternion attachRot, out Pose mopPose)
        {
            Vector3 up = shoulder - headTarget;
            up = up.sqrMagnitude > 1e-6f ? up.normalized : Vector3.up;
            Vector3 forward = Vector3.ProjectOnPlane(viewForward, up);
            if (forward.sqrMagnitude < 1e-6f) forward = Vector3.ProjectOnPlane(Vector3.forward, up);
            if (forward.sqrMagnitude < 1e-6f) forward = Vector3.ProjectOnPlane(Vector3.right, up);
            Quaternion rot = tilt * Quaternion.LookRotation(forward.normalized, up); // 로컬 X(솔 넓은 면) = 화면 좌우
            Vector3 pos = headTarget - rot * headOffset;                             // 머리가 목표에 오게
            mopPose = new Pose(pos, rot);
            return new Pose(pos + rot * attachPos, rot * attachRot);
        }
    }
}
