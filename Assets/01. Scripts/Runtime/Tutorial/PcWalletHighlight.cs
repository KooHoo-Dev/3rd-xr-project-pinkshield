using CardShop.Core;
using CardShop.UI.Hud;
using UnityEngine;

namespace CardShop.Tutorial
{
    /// <summary>
    /// PC 튜토리얼 "지갑 보기"(after-wallet) 동안 왼쪽 위 SLIME PAY 상태 카드에 깜빡이는 금 테를 둘러 줌 (12-03 밤).
    /// PC는 손목 지갑(WristWallet)이 없고 상태 카드가 지갑이라, 손목을 돌리라는 대신 "여기!"로 가리킴.
    /// 단계 진행은 건드리지 않음 — 그 단계가 떠 있는지만 읽고 그리기만 (끝나면 테도 꺼짐).
    /// </summary>
    public sealed class PcWalletHighlight : MonoBehaviour
    {
        TutorialDirector director;
        bool shown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (!PlayerPlatform.IsPc || FindAnyObjectByType<PcWalletHighlight>() != null) return;
            new GameObject("PcWalletHighlight").AddComponent<PcWalletHighlight>();
        }

        void LateUpdate()
        {
            if (director == null) director = FindAnyObjectByType<TutorialDirector>();
            bool want = director != null && director.ActiveKey == TutorialPcText.WalletKey;
            PcStatusBar bar = PcStatusBar.Current;
            if (bar == null || want == shown) return;
            shown = want;
            bar.Highlight(want);
        }
    }
}
