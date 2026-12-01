using UnityEngine;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC판 마우스 감도 (12-01 키 조율). 일시정지 메뉴 버튼을 누를 때마다 다음 단계로 바뀌고, 껐다 켜도 남습니다(PlayerPrefs).
    /// 단계 계산은 순수 함수라 PcPortTests에서 확인합니다.
    /// </summary>
    public static class PcLookSettings
    {
        const string PrefKey = "CardShop.PcLookSensitivity";
        public const int DefaultLevel = 2;
        static readonly float[] Levels = { 0.6f, 0.8f, 1f, 1.3f, 1.7f };
        static readonly string[] Names = { "아주 느리게", "느리게", "보통", "빠르게", "아주 빠르게" };
        static int? level;

        public static int LevelCount => Levels.Length;

        public static int Level
        {
            get
            {
                if (level == null) level = Clamp(PlayerPrefs.GetInt(PrefKey, DefaultLevel));
                return level.Value;
            }
            private set
            {
                level = Clamp(value);
                PlayerPrefs.SetInt(PrefKey, level.Value);
                PlayerPrefs.Save();
            }
        }

        /// <summary>둘러보기 속도 배수 (보통 = 1)</summary>
        public static float Sensitivity => Levels[Level];

        public static string Label => LabelFor(Level);

        /// <summary>다음 단계 (마지막 다음은 처음)</summary>
        public static void Next() => Level = NextLevel(Level);

        public static int NextLevel(int current) => (Clamp(current) + 1) % Levels.Length;

        public static string LabelFor(int lv) => $"마우스 감도: {Names[Clamp(lv)]}";

        static int Clamp(int lv) => Mathf.Clamp(lv, 0, Levels.Length - 1);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() => level = null;
    }
}
