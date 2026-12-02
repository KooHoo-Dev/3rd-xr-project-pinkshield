using UnityEngine;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC에서 오른쪽 아래에 든 스캐너의 레이저가 조준점이 닿은 곳을 겨누게 하는 손 방향 계산 (BUG-040).
    /// 예전 방식: 매 프레임 "지금 레이저 방향 → 목표"의 절반을 손 방향에 곱함. 물건은 한 프레임 늦게 따라오므로
    ///   마우스를 돌리는 동안 넘쳤다 돌아오며 스캐너가 출렁였음 (BUG-037 대걸레와 같은 되먹임).
    /// 지금: 스캐너 끝(tip)의 "손 자리 기준" 위치 · 방향은 물건 안에서 변하지 않으므로, 카메라 방향에서 시작해
    ///   몇 번 고쳐 계산하면 그 프레임에 바로 맞는 손 방향이 나옴 → 지난 프레임 결과를 쓰지 않아 출렁임 · 누적이 없음.
    /// <see cref="Solve"/>는 순수 계산 (PcScannerAimTests).
    /// </summary>
    public static class PcScannerAim
    {
        public const float Fallback = 1f;   // 조준점에 닿는 것이 없을 때 겨눌 거리 (m)
        const int Iterations = 4;           // 끝이 손에서 조금 떨어져 있어 몇 번 고쳐 맞춤 (4번이면 0.1° 안)

        /// <summary>조준점이 닿은 곳 (스캐너 자신 · 내 몸 · 트리거는 지나감). 없으면 Fallback 앞</summary>
        public static Vector3 AimTarget(Transform aim, Transform scanner, float reach, RaycastHit[] buffer)
        {
            Vector3 target = aim.position + aim.forward * Fallback;
            int n = Physics.RaycastNonAlloc(aim.position, aim.forward, buffer, reach, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (buffer[i].collider.transform.IsChildOf(scanner) || buffer[i].distance >= best) continue;
                if (buffer[i].collider.GetComponentInParent<CharacterController>() != null) continue; // 내 몸
                best = buffer[i].distance;
                target = buffer[i].point;
            }
            return target;
        }

        /// <summary>
        /// 손 자리(holdPoint) 방향. 끝의 위치 · 방향은 잡는 자리(attach) 기준 로컬 값.
        /// baseRotation(카메라 방향)에서 시작하므로 같은 입력이면 늘 같은 답 (지난 프레임 값에 쌓이지 않음).
        /// </summary>
        public static Quaternion Solve(Vector3 holdPosition, Quaternion baseRotation, Vector3 tipLocalPos, Vector3 tipLocalForward, Vector3 target)
        {
            Quaternion rot = baseRotation;
            for (int i = 0; i < Iterations; i++)
            {
                Vector3 want = target - (holdPosition + rot * tipLocalPos);
                if (want.sqrMagnitude < 0.0001f) break;
                rot = Quaternion.FromToRotation(rot * tipLocalForward, want.normalized) * rot;
            }
            return rot;
        }

        /// <summary>쥔 스캐너의 지금 모습에서 끝의 위치 · 방향을 잡는 자리 기준으로 (물건이 늦게 따라와도 값은 같음)</summary>
        public static void TipInAttach(Transform attach, Transform tip, out Vector3 localPos, out Vector3 localForward)
        {
            Quaternion inv = Quaternion.Inverse(attach.rotation);
            localPos = inv * (tip.position - attach.position);
            localForward = inv * tip.forward;
        }
    }
}
