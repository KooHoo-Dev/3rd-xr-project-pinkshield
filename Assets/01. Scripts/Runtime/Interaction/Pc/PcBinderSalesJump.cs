using CardShop.Cards;
using CardShop.Core;
using CardShop.Presentation;
using UnityEngine;

namespace CardShop.Interaction.Pc
{
    /// <summary>
    /// PC: 바인더 화면에서 카드를 고르면 컴퓨터 화면 [판매 · 진열] 창으로 화면이 넘어감 (12-04 복원).
    /// 모니터 쪽 넘기기는 원래대로 SalesShowcasePage가 하고(같은 CardSelected, 고른 카드가 판매 창에 바로 보임),
    /// 여기서는 카메라 · 화면 입력만 바인더 → 모니터로 옮김(<see cref="PcFocusView.SwitchToMonitor"/>). 카드를 고르는 것만으로 팔리지는 않음.
    /// 누른 클릭 처리(PcScreenInput) 도중에 입력 범위를 바꾸지 않게 다음 프레임에 옮김. 씬은 고치지 않음: PC에서 바인더마다 스스로 붙음.
    /// </summary>
    public sealed class PcBinderSalesJump : MonoBehaviour
    {
        BinderView pending;

        /// <summary>판매 창으로 넘어갈지 (순수, PcBinderSalesJumpTests): 바인더를 보는 중 · 집 · 카드를 고름 · 일시정지 아님</summary>
        public static bool ShouldJump(bool viewingBinder, bool atHome, bool picked, bool paused) =>
            viewingBinder && atHome && picked && !paused;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (!PlayerPlatform.IsPc || FindAnyObjectByType<PcBinderSalesJump>() != null) return;
            var jump = new GameObject("PcBinderSalesJump").AddComponent<PcBinderSalesJump>();
            foreach (BinderView b in FindObjectsByType<BinderView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                BinderView binder = b;
                Canvas canvas = binder.GetComponentInParent<Canvas>();
                Transform hint = canvas != null ? canvas.rootCanvas.transform.Find("Hint") : null; // 바인더 아래 안내
                if (hint != null && hint.TryGetComponent(out TMPro.TMP_Text h)) h.text = "카드를 누르면 컴퓨터 판매 창으로";
                binder.CardSelected += card => jump.OnSelected(binder, card);
            }
        }

        void OnSelected(BinderView binder, CardData card)
        {
            if (card != null) pending = binder;
        }

        void Update()
        {
            if (pending == null) return;
            pending = null;
            PcFocusView focus = PcFocusView.Current;
            GameContext ctx = GameContext.Instance;
            GameFlow flow = ctx != null ? ctx.GetComponent<GameFlow>() : null;
            bool home = flow != null && flow.CurrentPhase == GamePhaseId.Home;
            if (focus != null && ShouldJump(focus.ViewingBinder, home, true, flow != null && flow.IsPaused)) focus.SwitchToMonitor();
        }
    }
}
