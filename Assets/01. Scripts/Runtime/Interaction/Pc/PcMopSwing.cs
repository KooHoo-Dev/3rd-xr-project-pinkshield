using UnityEngine;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC 대걸레 동작 두 가지. 순수 계산이라 손 · 물건을 모르고, PcHand가 매 프레임 결과를 머리 목표에 더함 (<see cref="PcMopPose"/>).
    /// ① 휘두르기 (BUG-034): 왼쪽 클릭 → <see cref="Seconds"/> 동안 머리가 조준점의 오른쪽에서 왼쪽으로 크게 지나감.
    ///    가로로 Width를 짧게 지나가므로 머리 속도가 맞음 문턱을 넘고, 조준점(도둑)을 가운데에서 스침 → 겨눈 채 휘두르면 맞음.
    ///    기울기는 "그 순간의 각도"만 돌려줌 (BUG-037: 예전엔 손 회전에 매 프레임 곱해져 0.3초 동안 수백 도가 돎).
    /// ② 문지르기 (BUG-037): 얼룩을 보며 왼쪽 클릭을 누르는 동안 머리가 화면 앞뒤(바닥 위 앞 방향)로 ±<see cref="ScrubAmp"/>, 초당 <see cref="ScrubHz"/>번.
    ///    문지르기는 휘두르기가 아니므로 도둑을 치지 않음 (Broom.Swinging은 ①만).
    /// </summary>
    public sealed class PcMopSwing
    {
        public const float Seconds = 0.3f;
        const float Width = 0.9f;       // 좌우로 지나가는 폭 (m)
        const float Lift = 0.08f;       // 가운데에서 살짝 들림 (m)
        public const float TiltDeg = 40f; // 휘두르며 기울이는 최대 각
        public const float ScrubAmp = 0.15f;  // 문지르기 앞뒤 폭 (m, 한쪽)
        public const float ScrubHz = 3f;      // 문지르기 왕복 (번/초)
        const float ScrubEase = 6f;           // 문지르기 폭이 커지고 줄어드는 빠르기 (1/초) — 멈출 때 툭 끊기지 않게

        float t = -1f;
        float scrubPhase, scrubAmount;

        public bool Active => t >= 0f;

        /// <summary>휘두르기 시작 (휘두르는 중이면 무시 — 연타로 겹치지 않게)</summary>
        public void Begin() { if (!Active) t = 0f; }

        public void Stop()
        {
            t = -1f;
            scrubPhase = scrubAmount = 0f;
        }

        /// <summary>이번 프레임 머리 목표에 더할 휘두르기 몫(월드)과 그 순간의 기울기(누적 아님). 끝나면 0 · 기울기 없음</summary>
        public Vector3 Tick(Transform aim, float dt, out Quaternion tilt)
        {
            tilt = Quaternion.identity;
            if (!Active) return Vector3.zero;
            t += dt;
            float k = t / Seconds;
            if (k >= 1f) { t = -1f; return Vector3.zero; }
            Vector3 offset = SwingOffset(k, aim.right, aim.up, out float deg);
            tilt = Quaternion.AngleAxis(deg, aim.forward);
            return offset;
        }

        /// <summary>순수: 휘두르기 진행 k(0~1)의 머리 몫과 기울기 각(도). 각은 늘 ±TiltDeg 안</summary>
        public static Vector3 SwingOffset(float k, Vector3 right, Vector3 up, out float tiltDeg)
        {
            k = Mathf.Clamp01(k);
            float e = k * k * (3f - 2f * k);                        // 천천히 → 빠르게 → 천천히
            float x = Mathf.Lerp(0.5f, -0.5f, e) * Width;          // 오른쪽 → 왼쪽
            tiltDeg = Mathf.Lerp(TiltDeg, -TiltDeg, e);
            return right * x + up * (Mathf.Sin(k * Mathf.PI) * Lift);
        }

        /// <summary>이번 프레임 머리 목표에 더할 문지르기 몫 (월드). scrubbing이 꺼지면 폭이 부드럽게 0으로</summary>
        public Vector3 Scrub(Transform aim, bool scrubbing, float dt)
        {
            scrubAmount = Mathf.MoveTowards(scrubAmount, scrubbing ? 1f : 0f, dt * ScrubEase);
            if (scrubAmount <= 0f) { scrubPhase = 0f; return Vector3.zero; }
            scrubPhase += dt;
            return ScrubOffset(scrubPhase, aim.forward) * scrubAmount;
        }

        /// <summary>순수: 문지르기 시간 time(초)의 앞뒤 몫. 앞 방향은 바닥 위로 눕힌 시선 방향 — 늘 ±ScrubAmp 안</summary>
        public static Vector3 ScrubOffset(float time, Vector3 viewForward)
        {
            Vector3 flat = Vector3.ProjectOnPlane(viewForward, Vector3.up);
            flat = flat.sqrMagnitude > 1e-6f ? flat.normalized : Vector3.forward;
            return flat * (Mathf.Sin(time * ScrubHz * 2f * Mathf.PI) * ScrubAmp);
        }
    }
}
