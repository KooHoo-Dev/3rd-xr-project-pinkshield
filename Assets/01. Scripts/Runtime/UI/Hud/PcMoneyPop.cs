using CardShop.Core;
using CardShop.Logic;
using TMPro;
using UnityEngine;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// 돈이 바뀌면 왼쪽 위 상태 카드 바로 옆에 "+$12" · "-$5"가 톡 떠올랐다 사라짐 (12-03 UI 개편 ④, 시안 SLIME PAY의 money-delta-pop).
    /// 같은 신호(MoneyChanged)를 따로 구독하므로 상태 카드 코드는 그대로. 카드가 숨으면(타이틀 · 화면 보기) 같이 숨음.
    /// 새 게임 · 불러오기(SessionReset)는 띄우지 않음. 글 만들기는 <see cref="Text"/>(순수 계산, PcHudSkinTests).
    /// </summary>
    public sealed class PcMoneyPop : MonoBehaviour
    {
        const float ShowSeconds = 1.4f;
        const float RiseSeconds = 0.25f;
        const float RisePixels = 8f;
        const float Gap = 12f;

        PcStatusBar status;
        TextMeshProUGUI label;
        GameContext context;
        System.IDisposable sub;
        float shownAt = -99f;

        public static PcMoneyPop Create(Transform canvas, PcStatusBar status)
        {
            var p = canvas.gameObject.AddComponent<PcMoneyPop>();
            p.status = status;
            p.label = HudKit.Text(canvas, "MoneyPop", 30f, UiTheme.SoftGreen, TextAlignmentOptions.MidlineLeft);
            p.label.textWrappingMode = TextWrappingModes.NoWrap;
            RectTransform r = p.label.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.sizeDelta = new Vector2(160f, 40f);
            p.label.gameObject.SetActive(false);
            return p;
        }

        /// <summary>표시 글 (순수 계산): +12 → "+$12", -5 → "−$5"(결과판과 같은 유니코드 마이너스), 0 → null</summary>
        public static string Text(int delta) => delta == 0 ? null : MoneyText.Signed(delta);

        void Update()
        {
            if (sub == null) Connect();
            float t = Time.unscaledTime - shownAt;
            bool show = t < ShowSeconds && status != null && status.Visible;
            if (label.gameObject.activeSelf != show) label.gameObject.SetActive(show);
            if (!show) return;
            RectTransform card = status.Card;
            float rise = Mathf.Clamp01(t / RiseSeconds);
            label.rectTransform.anchoredPosition = card.anchoredPosition + new Vector2(card.sizeDelta.x + Gap, -10f + RisePixels * rise);
            label.alpha = t > ShowSeconds - 0.3f ? (ShowSeconds - t) / 0.3f : rise;
        }

        void Connect()
        {
            context = GameContext.Instance;
            if (context == null) return;
            sub = context.Bus.Subscribe<MoneyChanged>(OnMoney);
        }

        void OnMoney(MoneyChanged e)
        {
            if (e.SessionReset) return;
            string text = Text(e.After - e.Before);
            if (text == null) return;
            label.text = text;
            label.color = e.After > e.Before ? UiTheme.SoftGreen : new Color(1f, 0.54f, 0.58f);
            shownAt = Time.unscaledTime;
        }

        void OnDestroy()
        {
            sub?.Dispose();
            sub = null;
        }
    }
}
