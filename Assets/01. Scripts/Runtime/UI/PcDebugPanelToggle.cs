using CardShop.Core;
using UnityEngine;

namespace CardShop.UI
{
    /// <summary>
    /// PC: 보라색 테스트 판(<see cref="PhaseDebugPanel"/>, 다음 · 재화 +100 · 레전더리 확정 팩 …)을 처음에는 닫아 둠 (12-04, 화면 위 HUD와 겹쳐 보였음).
    /// 에디터 · 모든 빌드에서 닫힌 채 시작 (예전에는 에디터에서 열려 있었고, Release 빌드에서는 숨기는 코드가 빠져 열린 채였음).
    /// 열기는 원래 있던 일시정지 메뉴 [디버그 패널 보이기](에디터 · Development 빌드만, DebugCheats.PanelVisible). 새 단축키 없음. 씬은 고치지 않음. VR은 그대로.
    /// </summary>
    public static class PcDebugPanelToggle
    {
        /// <summary>처음에 열어 둘지 (순수, 테스트): PC는 늘 닫힘</summary>
        public static bool OpenAtStart(bool isPc, bool isEditor) => !isPc && isEditor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (!PlayerPlatform.IsPc) return;
            PhaseDebugPanel p = Object.FindAnyObjectByType<PhaseDebugPanel>(FindObjectsInactive.Include);
            if (p != null) p.gameObject.SetActive(OpenAtStart(true, Application.isEditor));
        }
    }
}
