using UnityEngine;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC 대걸레 휘두르기 한 번 (12-02, BUG-034). 왼쪽 클릭 → <see cref="Seconds"/> 동안 머리가 조준점의 오른쪽에서 왼쪽으로 크게 지나감.
    /// 가로로 Width를 짧게 지나가므로 머리 속도가 맞음 문턱을 넘고, 조준점(도둑)을 가운데에서 스침 → 겨눈 채 휘두르면 맞음.
    /// PcHand가 매 프레임 <see cref="Tick"/>의 몫을 손 자리에 더함. 순수 계산이라 손 · 물건을 모름.
    /// </summary>
    public sealed class PcMopSwing
    {
        public const float Seconds = 0.3f;
        const float Width = 0.9f;       // 좌우로 지나가는 폭 (m)
        const float Lift = 0.08f;       // 가운데에서 살짝 들림 (m)
        const float TiltDeg = 40f;      // 휘두르며 기울이는 각

        float t = -1f;

        public bool Active => t >= 0f;

        /// <summary>휘두르기 시작 (휘두르는 중이면 무시 — 연타로 겹치지 않게)</summary>
        public void Begin() { if (!Active) t = 0f; }

        public void Stop() => t = -1f;

        /// <summary>이번 프레임 손 자리에 더할 몫(월드)과 기울기. 끝나면 0</summary>
        public Vector3 Tick(Transform aim, float dt, out Quaternion tilt)
        {
            tilt = Quaternion.identity;
            if (!Active) return Vector3.zero;
            t += dt;
            float k = t / Seconds;
            if (k >= 1f) { Stop(); return Vector3.zero; }
            float e = k * k * (3f - 2f * k);                         // 천천히 → 빠르게 → 천천히
            float x = Mathf.Lerp(0.5f, -0.5f, e) * Width;           // 오른쪽 → 왼쪽
            tilt = Quaternion.AngleAxis(Mathf.Lerp(TiltDeg, -TiltDeg, e), aim.forward);
            return aim.right * x + aim.up * (Mathf.Sin(k * Mathf.PI) * Lift);
        }
    }
}
