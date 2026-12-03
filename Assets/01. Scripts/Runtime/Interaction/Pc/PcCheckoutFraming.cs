using System.Collections.Generic;
using UnityEngine;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC 계산 작업 자리의 카메라 자리 계산 (12-03 UI 개편: "계산대 시점에서 물건이 비대하게 커 보임").
    /// 예전에는 계산대 부품의 <b>중심점</b>만 모아 그 상자를 화면에 꽉 차게(여백 1.1배) 맞춰서, 점이 모여 있으면 카메라가 0.6m까지 붙었음.
    /// 이제는 ① 부품의 렌더러 크기까지 넣고 ② 판 가로에 아래한도 ③ 여백을 넉넉히 ④ 카메라 거리에도 아래한도를 둡니다.
    /// 12-03 낮(BUG-065 · 068): 학원 PC Play에서 "멀고 위에서 내려다봐 손님 얼굴이 잘림" → 눈높이(내려다보는 각 22°)로 낮추고
    /// 여백을 줄이고 거리에 위한도(1.3m)를 둬서, 서서 계산대 앞에 선 거리로 가깝게. 손님 상반신까지 보이게.
    /// 12-03 저녁: 그래도 "카운터 앞 손님 머리 · 얼굴 윗부분이 화면 위에서 잘림" → 손님 얼굴 자리(계산대 건너편 <see cref="FaceBehind"/>m,
    /// 바닥에서 <see cref="FaceHeight"/>m)를 판 상자에 넣어(<see cref="WithFace"/>) 화면 안에 들게 하고, 내려다보는 각을 18°로 낮춤.
    /// 조정은 이 파일의 상수 한 곳에서. 계산 부분은 순수 계산이라 PcCheckoutFramingTests로 확인.
    /// </summary>
    public static class PcCheckoutFraming
    {
        /// <summary>계산대를 내려다보는 각도 (도)</summary>
        public const float PitchDeg = 18f;
        /// <summary>손님 얼굴 윗부분 높이 (바닥에서, m): 머리 꼭대기까지 들게 조금 넉넉히</summary>
        public const float FaceHeight = 1.75f;
        /// <summary>손님이 서는 곳: 계산대 가운데에서 플레이어 반대쪽으로 (m)</summary>
        public const float FaceBehind = 0.6f;
        /// <summary>계산대 둘레 여유 (m)</summary>
        public const float PadMeters = 0.15f;
        /// <summary>판 가로 아래한도 (m): 부품이 모여 있어도 이보다 좁게 맞추지 않음 (서서 계산대를 보는 정도)</summary>
        public const float MinWidth = 1.2f;
        /// <summary>판 둘레 여백 배율 (1 = 딱 맞게)</summary>
        public const float Margin = 1.05f;
        /// <summary>카메라 ↔ 판 가운데 거리 아래한도 (m)</summary>
        public const float MinDistance = 0.8f;
        /// <summary>카메라 ↔ 판 가운데 거리 위한도 (m): 계산대가 넓어도 이보다 멀리 물러나지 않음 (양 끝은 조금 잘려도 됨)</summary>
        public const float MaxDistance = 1.3f;
        /// <summary>렌더러를 계산대 부품으로 볼 크기 한도 (m): 바닥 · 벽 · 가구 통째가 잡히지 않게</summary>
        public const float MaxPartSize = 1.5f;
        /// <summary>렌더러를 넣을 거리 한도 (부품 점들의 가운데에서, m)</summary>
        public const float NearPart = 1.2f;

        /// <summary>판 크기 (가로, 세로). 가로는 계산대 바닥 넓이(가로 · 깊이 중 큰 쪽)에 여유를 더하고 아래한도를 둠</summary>
        public static Vector2 FrameSize(Bounds parts)
        {
            float horiz = Mathf.Max(Mathf.Max(parts.size.x, parts.size.z) + PadMeters * 2f, MinWidth);
            float vert = Mathf.Max(horiz * 0.6f + PadMeters, parts.size.y + PadMeters * 2f);
            return new Vector2(horiz, vert);
        }

        /// <summary>계산대를 플레이어 쪽에서 PitchDeg만큼 내려다보는 방향 (판 → 카메라)</summary>
        public static Vector3 Facing(Vector3 toPlayer, Vector3 fallback)
        {
            toPlayer.y = 0f;
            Vector3 flat = toPlayer.sqrMagnitude > 1e-4f ? toPlayer.normalized : fallback;
            flat.y = 0f;
            flat = flat.sqrMagnitude > 1e-4f ? flat.normalized : Vector3.forward;
            float pitch = PitchDeg * Mathf.Deg2Rad;
            return flat * Mathf.Cos(pitch) + Vector3.up * Mathf.Sin(pitch);
        }

        /// <summary>카메라 자리 · 방향. distance = 판 가운데까지 거리 (아래 · 위한도 적용 뒤)</summary>
        public static void Place(Bounds parts, Vector3 facing, float fovDeg, float aspect,
            out Vector3 position, out Quaternion rotation, out float distance)
        {
            PcStation.Fit(parts.center, facing, Vector3.up, FrameSize(parts), fovDeg, aspect, Margin, out position, out rotation);
            float fit = (position - parts.center).magnitude;
            distance = Mathf.Clamp(fit, MinDistance, MaxDistance);
            if (!Mathf.Approximately(fit, distance)) position = parts.center + facing.normalized * distance;
        }

        /// <summary>부품 중심점들로 상자를 만들고, 그 근처의 작은 렌더러(물건 · 포스기 · 봉투 · 스캐너)까지 넣음</summary>
        public static Bounds Gather(List<Vector3> points, IEnumerable<Renderer> renderers)
        {
            var b = new Bounds(points[0], Vector3.zero);
            foreach (Vector3 p in points) b.Encapsulate(p);
            Vector3 middle = b.center;
            if (renderers == null) return b;
            foreach (Renderer r in renderers)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                Bounds rb = r.bounds;
                if (rb.size.magnitude > MaxPartSize || (rb.center - middle).sqrMagnitude > NearPart * NearPart) continue;
                b.Encapsulate(rb);
            }
            return b;
        }

        /// <summary>판 상자에 손님 얼굴 자리를 넣음. facing = 판 → 카메라(플레이어 쪽), floorY = 바닥 높이</summary>
        public static Bounds WithFace(Bounds parts, Vector3 facing, float floorY)
        {
            Vector3 flat = new Vector3(facing.x, 0f, facing.z);
            flat = flat.sqrMagnitude > 1e-6f ? flat.normalized : Vector3.forward;
            Vector3 face = parts.center - flat * FaceBehind;
            face.y = floorY + FaceHeight;
            parts.Encapsulate(face);
            return parts;
        }

        /// <summary>진입 때 콘솔에 남기는 한 줄 (Play로 숫자 확인)</summary>
        public static string Describe(Bounds parts, float distance, float fovDeg, float aspect)
        {
            Vector2 size = FrameSize(parts);
            return $"[PcCheckout] 계산대 시점: 거리 {distance:0.00}m ({MinDistance:0.0}~{MaxDistance:0.0}) · 내려다봄 {PitchDeg:0}° · 판 {size.x:0.00}×{size.y:0.00}m · 부품 상자 {parts.size.x:0.00}×{parts.size.y:0.00}×{parts.size.z:0.00}m · 시야각 {fovDeg:0}° · 비율 {aspect:0.00}";
        }
    }
}
