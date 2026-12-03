using CardShop.Core;
using CardShop.Presentation;
using CardShop.Customers;
using CardShop.Interaction.Pc;
using UnityEngine;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 왼쪽 위 "다음 할 일" 한 줄 (12-03 저녁 보완). 튜토리얼 할 일 카드(<see cref="PcObjective"/>)와 같은 자리 · 같은 판 모양에
    /// 분홍 "다음 할 일" 칩. 할 일 카드가 떠 있으면 양보해 숨음. 무엇을 쓸지는 <see cref="PcNextStep"/>(순수 계산).
    /// 옵션 "다음 할 일 안내"로 끔(그리기만). 상태는 0.2초마다 다시 모음.
    /// </summary>
    public sealed class PcNextStepBar : MonoBehaviour
    {
        const float FontSize = 22f;
        const float MaxWidth = 560f;
        const float Left = 32f;
        const float Refresh = 0.2f;
        static readonly Vector2 Padding = new Vector2(20f, 16f);

        HudBox box;
        PcObjective objective;
        PcKeyDock dock;
        GameFlow flow;
        CheckoutCounter counter;
        string shown;
        float nextRead;

        public static PcNextStepBar Create(Transform canvas, PcObjective objective, PcKeyDock dock)
        {
            var b = canvas.gameObject.AddComponent<PcNextStepBar>();
            var topLeft = new Vector2(0f, 1f);
            b.box = new HudBox(canvas, "NextStep", topLeft, topLeft, FontSize, MaxWidth, Padding, true);
            b.objective = objective;
            b.dock = dock;
            return b;
        }

        void LateUpdate()
        {
            if (Time.unscaledTime >= nextRead)
            {
                nextRead = Time.unscaledTime + Refresh;
                string want = objective != null && objective.Visible || !PcHudOptions.IsOn(PcHudOption.NextStep) ? null : PcNextStep.Resolve(Read());
                if (want != shown)
                {
                    shown = want;
                    if (want == null) box.Hide();
                    else box.Show(want, "다음 할 일", UiTheme.SoftPink, UiTheme.SoftGold);
                }
            }
            if (!box.Visible) return;
            box.Root.anchoredPosition = new Vector2(Left, objective != null ? objective.Top : PcObjective.DefaultTop);
            box.Tick(1f);
        }

        PcNextState Read()
        {
            GameContext ctx = GameContext.Instance;
            if (flow == null && ctx != null) flow = ctx.GetComponent<GameFlow>();
            if (counter == null) counter = FindAnyObjectByType<CheckoutCounter>();
            BinderView binder = PcBinderNav.Current;
            return new PcNextState
            {
                Context = dock != null ? dock.Context : PcKeyContext.Hidden,
                Phase = flow != null ? flow.CurrentPhase : GamePhaseId.None,
                CustomerAtCounter = counter != null && counter.CurrentBasket != null,
                CleanupPending = flow != null ? flow.Cleanup?.PendingCount ?? 0 : 0,
                BinderCardPicked = binder != null && binder.SelectedCard != null,
                FreePacksLeft = ctx != null && ctx.Session != null ? ctx.Session.FreePacksLeft : 0,
            };
        }
    }
}
