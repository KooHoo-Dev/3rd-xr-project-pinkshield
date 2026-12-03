using UnityEngine;

namespace CardShop.Decor
{
    /// <summary>
    /// 간판 네온 점등 곡선 (12-03 PC 타이틀 다듬기). 순수 계산이라 EditMode에서 검사합니다.
    /// 관 하나(테두리 · 글자 한 자)가 켜질 때: 살짝 켜짐 → 한 번 약하게 꺼짐 → 부드럽게 끝까지. 눈부신 번쩍임 없이 "은은한 점등감"만.
    /// </summary>
    public static class NeonIgnition
    {
        /// <summary>관 하나가 0에서 끝까지 켜지는 시간 (초)</summary>
        public const float Duration = 0.42f;
        /// <summary>테두리가 켜지기 시작한 뒤 첫 글자까지 (초)</summary>
        public const float BorderLead = 0.3f;
        /// <summary>글자 사이 간격 기본값 (초)</summary>
        public const float DefaultLetterGap = 0.08f;

        /// <summary>켜지기 시작한 지 t초 뒤 밝기 (0~1). t &lt; 0이면 0, Duration 이후 1.</summary>
        public static float Level(float t)
        {
            if (t <= 0f) return 0f;
            if (t >= Duration) return 1f;
            float k = t / Duration;
            if (k < 0.18f) return Mathf.Lerp(0f, 0.55f, k / 0.18f);         // 처음 들어옴
            if (k < 0.3f) return Mathf.Lerp(0.55f, 0.2f, (k - 0.18f) / 0.12f); // 한 번 약하게 꺼짐
            return Mathf.Lerp(0.2f, 1f, Mathf.SmoothStep(0f, 1f, (k - 0.3f) / 0.7f)); // 차분히 끝까지
        }

        /// <summary>i번째 글자가 켜지기 시작하는 때 (테두리 시작 = 0)</summary>
        public static float LetterStart(int index, float letterGap) => BorderLead + Mathf.Max(0, index) * Mathf.Max(0f, letterGap);

        /// <summary>글자 count개짜리 간판 전체 점등이 끝나는 때</summary>
        public static float TotalTime(int count, float letterGap) =>
            count <= 0 ? Duration : LetterStart(count - 1, letterGap) + Duration;
    }
}
