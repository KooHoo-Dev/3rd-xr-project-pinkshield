using CardShop.Core;
using CardShop.Interaction.Pc;
using TMPro;
using UnityEngine;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 화면 아래 키 줄 (L1, 12-03 UI 개편 1단계 — 시안 HUD의 키 칩 줄). 지금 자리에서 쓸 수 있는 키만 한 줄로 보여 줍니다.
    /// 무엇을 보여 줄지는 <see cref="PcKeyGuide"/>가 정하고, 여기서는 지금 자리를 읽어 그리기만 함.
    /// 자막(아래 84px)보다 아래, 화면 맨 아래에 얇게. 일시정지 동안은 PcHud가 층째 숨김.
    /// 조준점 아래 안내(PcAim)는 "가리킨 물건에 할 일", 이 줄은 "이 자리의 기본 키"라 둘 다 둡니다.
    /// </summary>
    public sealed class PcKeyDock : MonoBehaviour
    {
        const float FontSize = 22f;
        const float MaxWidth = 1500f;
        const float Bottom = 14f;
        static readonly Vector2 Padding = new Vector2(22f, 10f);
        const float Alpha = 0.92f;

        HudBox box;
        PcKeyContext shown = (PcKeyContext)(-1);
        bool dockOn = true;
        PcHand hand;
        GameFlow flow;

        public static PcKeyDock Create(Transform canvas)
        {
            var d = canvas.gameObject.AddComponent<PcKeyDock>();
            var bottom = new Vector2(0.5f, 0f);
            d.box = new HudBox(canvas, "KeyDock", bottom, bottom, FontSize, MaxWidth, Padding, false);
            d.box.Root.anchoredPosition = new Vector2(0f, Bottom);
            d.box.Body.textWrappingMode = TextWrappingModes.NoWrap;
            return d;
        }

        /// <summary>지금 보이는 자리 (테스트 · 디버그용)</summary>
        public PcKeyContext Context => shown;

        void LateUpdate()
        {
            PcKeyContext now = Read();
            bool on = PcHudOptions.IsOn(PcHudOption.KeyDock); // 옵션으로 끔: 자리 판정은 계속, 그리기만 안 함 (12-03 ②)
            if (now != shown || on != dockOn)
            {
                shown = now;
                dockOn = on;
                string line = on ? PcKeyGuide.Line(now) : null;
                if (string.IsNullOrEmpty(line)) box.Hide();
                else box.Show(line, null, UiTheme.SoftGold, UiTheme.SoftGold, false);
            }
            if (box.Visible) box.Tick(Alpha);
        }

        PcKeyContext Read()
        {
            if (flow == null && GameContext.Instance != null) flow = GameContext.Instance.GetComponent<GameFlow>();
            if (hand == null) hand = FindAnyObjectByType<PcHand>();
            bool paused = flow != null && flow.IsPaused;
            if (flow != null && (flow.CurrentPhase == GamePhaseId.Title || flow.CurrentPhase == GamePhaseId.None)) paused = true;

            PcFocusView focus = PcFocusView.Current;
            PcStation station = focus != null ? focus.Station : null;
            return PcKeyGuide.Resolve(paused, focus != null && focus.Active, station != null,
                station != null && station.EHoldsScanner, station != null && station.RightClickTakesBack,
                focus != null && focus.ViewingBinder, hand != null && hand.Revealing, hand != null && hand.Holding,
                PcPackResultView.Instance != null && PcPackResultView.Instance.Visible);
        }
    }
}
