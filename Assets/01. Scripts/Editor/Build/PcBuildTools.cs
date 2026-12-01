using System.IO;
using System.Linq;
using CardShop.Core;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.XR.Management;

namespace CardShop.EditorTools
{
    /// <summary>
    /// PC판 (PC_포팅_설계). 메뉴 두 가지:
    /// - Tools > CardShop > 플레이 방식 > 자동 · PC · VR : 에디터 Play를 마우스 · 키보드로 할지 (자동 = 헤드셋이 켜져 있으면 VR)
    /// - Tools > CardShop > PC > Build Windows : Windows 빌드. 빌드하는 동안만 Windows의 "시작할 때 XR 켜기"를 꺼서,
    ///   심사위원 PC에 VR 프로그램(SteamVR 등)이 깔려 있어도 헤드셋을 찾지 않고 바로 PC 모드로 시작하게 합니다 (끝나면 되돌림 → 에디터 Link 테스트는 그대로).
    /// </summary>
    public static class PcBuildTools
    {
        public const string OutputDir = "Builds/PC"; // .gitignore의 /Builds/ 에 포함
        const string ExeName = "SlimeCardShop.exe";

        const string ModeMenu = "Tools/CardShop/플레이 방식/";

        [MenuItem(ModeMenu + "자동 (헤드셋 있으면 VR)", priority = 40)] static void ModeAuto() => SetMode(PlayerPlatform.Mode.Auto);
        [MenuItem(ModeMenu + "PC (마우스 · 키보드)", priority = 41)] static void ModePc() => SetMode(PlayerPlatform.Mode.Pc);
        [MenuItem(ModeMenu + "VR", priority = 42)] static void ModeVr() => SetMode(PlayerPlatform.Mode.Vr);

        [MenuItem(ModeMenu + "자동 (헤드셋 있으면 VR)", true)] static bool ModeAutoCheck() => Check(PlayerPlatform.Mode.Auto);
        [MenuItem(ModeMenu + "PC (마우스 · 키보드)", true)] static bool ModePcCheck() => Check(PlayerPlatform.Mode.Pc);
        [MenuItem(ModeMenu + "VR", true)] static bool ModeVrCheck() => Check(PlayerPlatform.Mode.Vr);

        static PlayerPlatform.Mode CurrentMode => (PlayerPlatform.Mode)EditorPrefs.GetInt(PlayerPlatform.EditorPrefKey, 0);

        static void SetMode(PlayerPlatform.Mode mode)
        {
            EditorPrefs.SetInt(PlayerPlatform.EditorPrefKey, (int)mode);
            Debug.Log($"[PcBuildTools] 에디터 플레이 방식: {mode} (다음 Play부터)");
        }

        static bool Check(PlayerPlatform.Mode mode)
        {
            Menu.SetChecked(ModeMenu + mode switch
            {
                PlayerPlatform.Mode.Pc => "PC (마우스 · 키보드)",
                PlayerPlatform.Mode.Vr => "VR",
                _ => "자동 (헤드셋 있으면 VR)",
            }, CurrentMode == mode);
            return true;
        }

        [MenuItem("Tools/CardShop/PC/Build Windows", priority = 60)]
        public static void BuildWindows() => Build();

        /// <summary>배치 모드: -executeMethod CardShop.EditorTools.PcBuildTools.BuildFromCommandLine</summary>
        public static void BuildFromCommandLine()
        {
            BuildReport report = Build();
            EditorApplication.Exit(report != null && report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        static BuildReport Build()
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                Debug.LogError("[PcBuildTools] 빌드 씬이 없습니다.");
                return null;
            }

            XRGeneralSettings xr = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
            bool xrWasOn = xr != null && xr.InitManagerOnStart;
            if (xr != null) xr.InitManagerOnStart = false;
            try
            {
                Directory.CreateDirectory(OutputDir);
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = Path.Combine(OutputDir, ExeName),
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None,
                });
                BuildSummary s = report.summary;
                if (s.result == BuildResult.Succeeded)
                    Debug.Log($"[PcBuildTools] 빌드 성공: {s.outputPath} ({s.totalTime.TotalSeconds:0}초). 폴더째 압축해서 내면 됩니다.");
                else
                    Debug.LogError($"[PcBuildTools] 빌드 실패: {s.result}, 오류 {s.totalErrors}건");
                return report;
            }
            finally
            {
                if (xr != null)
                {
                    xr.InitManagerOnStart = xrWasOn; // 에디터 Link · VR 테스트는 그대로
                    EditorUtility.SetDirty(xr);
                }
            }
        }
    }
}
