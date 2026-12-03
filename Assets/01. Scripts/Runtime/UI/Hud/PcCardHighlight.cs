using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC HUD 카드 둘레에 깜빡이는 금 테 + 분홍 "여기!" 칩 (12-03 밤). 튜토리얼이 화면 카드를 가리킬 때 씀 —
    /// 첫 쓰임: "지갑 보기"에서 왼쪽 위 SLIME PAY 상태 카드(PC는 손목 지갑 대신 이 카드가 지갑).
    /// 테는 카드 밖으로 8px 넓고, 1.2초마다 밝기 · 크기가 살짝 숨쉬듯 바뀜. 그리기만 (입력 없음).
    /// </summary>
    public sealed class PcCardHighlight : MonoBehaviour
    {
        const float Margin = 8f;
        const float Period = 1.2f;

        Image frame, glow;
        RectTransform badge;
        bool on;

        public static PcCardHighlight Create(RectTransform card)
        {
            RectTransform rt = HudKit.Fill(card, "Highlight");
            rt.offsetMin = new Vector2(-Margin, -Margin);
            rt.offsetMax = new Vector2(Margin, Margin);
            var h = rt.gameObject.AddComponent<PcCardHighlight>();
            h.glow = HudKit.Panel(rt, new Color(1f, 0.82f, 0.35f, 0.12f), UiTheme.Gold, out h.frame);

            h.badge = HudKit.Rect(rt, "Tag", new Vector2(1f, 1f), new Vector2(1f, 0.5f));
            h.badge.anchoredPosition = new Vector2(-12f, 0f);
            h.badge.sizeDelta = new Vector2(96f, 30f);
            HudKit.Panel(h.badge, UiTheme.SoftPink, UiTheme.Gold, out _);
            TextMeshProUGUI t = HudKit.Text(h.badge, "Text", 18f, UiTheme.Ink, TextAlignmentOptions.Center);
            t.text = "<b>여기!</b>";
            t.rectTransform.anchorMin = Vector2.zero;
            t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;

            rt.gameObject.SetActive(false);
            return h;
        }

        public void Set(bool show)
        {
            if (on == show) return;
            on = show;
            gameObject.SetActive(show);
        }

        void Update()
        {
            float w = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / Period); // 0~1
            Color c = UiTheme.Gold;
            c.a = Mathf.Lerp(0.55f, 1f, w);
            frame.color = c;
            glow.color = new Color(1f, 0.82f, 0.35f, Mathf.Lerp(0.05f, 0.18f, w));
            badge.localScale = Vector3.one * Mathf.Lerp(0.96f, 1.06f, w);
        }
    }
}
