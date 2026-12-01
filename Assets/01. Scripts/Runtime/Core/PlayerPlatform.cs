using System;
using UnityEngine;
using UnityEngine.XR;

namespace CardShop.Core
{
    /// <summary>
    /// 지금 VR(헤드셋)로 하는지 PC(마우스 · 키보드)로 하는지 (PC_포팅_설계 3-4).
    /// 같은 씬 · 같은 규칙 코드를 쓰고, PC면 PcRig가 XR Origin을 마우스 · 키보드 몸으로 바꿉니다.
    ///
    /// 고르는 순서: Android(Quest) = 늘 VR → 실행 인자 "-pc" / "-vr" → (에디터) 메뉴 Tools/CardShop/플레이 방식 → 헤드셋이 켜져 있으면 VR, 아니면 PC.
    /// </summary>
    public static class PlayerPlatform
    {
        public enum Mode { Auto = 0, Pc = 1, Vr = 2 }

        /// <summary>에디터 메뉴가 쓰는 EditorPrefs 키</summary>
        public const string EditorPrefKey = "CardShop.PlayerPlatform";

        static bool? isPc;

        /// <summary>PC(마우스 · 키보드)로 하는 중인가. 처음 물을 때 한 번 정하고 그 판 동안 그대로.</summary>
        public static bool IsPc => isPc ??= Decide(Application.platform == RuntimePlatform.Android, Environment.GetCommandLineArgs(), EditorChoice(), XRSettings.isDeviceActive);

        /// <summary>순수 판정 (테스트). 위에서부터 먼저 맞는 것.</summary>
        public static bool Decide(bool android, string[] args, Mode editorChoice, bool xrDeviceActive)
        {
            if (android) return false; // Quest 빌드는 늘 VR (시작 순간 헤드셋 상태를 잘못 읽어도 PC로 바뀌지 않게)
            if (args != null)
                foreach (string a in args)
                {
                    if (string.Equals(a, "-pc", StringComparison.OrdinalIgnoreCase)) return true;
                    if (string.Equals(a, "-vr", StringComparison.OrdinalIgnoreCase)) return false;
                }
            if (editorChoice == Mode.Pc) return true;
            if (editorChoice == Mode.Vr) return false;
            return !xrDeviceActive;
        }

        static Mode EditorChoice()
        {
#if UNITY_EDITOR
            return (Mode)UnityEditor.EditorPrefs.GetInt(EditorPrefKey, (int)Mode.Auto);
#else
            return Mode.Auto;
#endif
        }

        // 도메인 리로드를 꺼도 Play마다 다시 정하게
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() => isPc = null;
    }
}
