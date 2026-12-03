using CardShop.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 화면 가운데 판 틀 (12-03 UI 개편). 위 요약 머리 · 가운데 본문 · 아래 요약 줄 + 조작 줄의 세 칸.
    /// 개봉 결과판(<see cref="PcPackResultView"/>)이 쓰고, 2단계 계산 패널도 같은 틀 · 같은 자리(<see cref="PcCenterSlot"/>)를 씀.
    /// 판은 화면 가운데(앵커 · 피벗 0.5)에 고정, 크기는 <see cref="PcCenterPanelLayout"/>이 상태 카드 · 키 줄과 겹치지 않게 정함.
    /// 판 모양은 HUD와 같은 카드 재질: 진보라 판(CardBack) + 금 테(SoftGold) + 미색 글자. 클릭을 막지 않음(레이캐스터 없음).
    /// 일시정지 메뉴가 떠 있는 동안은 숨김(닫지는 않음).
    /// </summary>
    public sealed class PcCenterPanel : MonoBehaviour
    {
        public const float HeaderHeight = 72f;
        public const float FooterHeight = 92f;
        public const float Pad = 28f;
        const float PopSeconds = 0.18f;

        Canvas canvas;
        RectTransform root, body, pill;
        TextMeshProUGUI header, pillText, footer, action;
        float shownAt = -1f;
        GameFlow flow;

        /// <summary>본문 칸 (내용이 여기에 자식을 붙임). 크기는 Show 뒤에 정해짐</summary>
        public RectTransform Body => body;
        /// <summary>판 크기 (캔버스 단위)</summary>
        public Vector2 Size => root.sizeDelta;
        public bool Visible => root != null && root.gameObject.activeSelf;

        public static PcCenterPanel Create(Transform parent, string name)
        {
            Canvas c = HudKit.NewCanvas(parent, name, PcUiLayers.Screen);
            var p = c.gameObject.AddComponent<PcCenterPanel>();
            p.canvas = c;
            p.Build();
            return p;
        }

        void Build()
        {
            var center = new Vector2(0.5f, 0.5f);
            root = HudKit.Rect(canvas.transform, "Panel", center, center);
            HudKit.Panel(root, UiTheme.CardBack, UiTheme.SoftGold, out _);

            header = HudKit.Text(root, "Header", 34f, UiTheme.SoftText, TextAlignmentOptions.Center);
            Place(header.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), -Pad * 0.5f, HeaderHeight);
            header.fontStyle = FontStyles.Bold;

            pill = HudKit.Rect(root, "Pill", new Vector2(1f, 1f), new Vector2(1f, 1f));
            pill.anchoredPosition = new Vector2(-Pad, -Pad * 0.5f - 16f);
            pill.sizeDelta = new Vector2(180f, 40f);
            HudKit.Panel(pill, UiTheme.SoftPink, new Color(0f, 0f, 0f, 0f), out _);
            pillText = HudKit.Text(pill, "Label", 22f, UiTheme.Ink, TextAlignmentOptions.Center);
            pillText.rectTransform.anchorMin = Vector2.zero;
            pillText.rectTransform.anchorMax = Vector2.one;
            pillText.rectTransform.offsetMin = pillText.rectTransform.offsetMax = Vector2.zero;

            body = HudKit.Rect(root, "Body", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));

            footer = HudKit.Text(root, "Footer", 26f, UiTheme.SoftText, TextAlignmentOptions.Center);
            Place(footer.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), Pad * 0.5f + 34f, 46f, bottom: true);
            action = HudKit.Text(root, "Action", 20f, UiTheme.SoftSub, TextAlignmentOptions.Center);
            Place(action.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), Pad * 0.5f, 32f, bottom: true);

            root.gameObject.SetActive(false);
        }

        // 가로로 판을 꽉 채우는 한 줄 (위 또는 아래 기준)
        static void Place(RectTransform rt, Vector2 min, Vector2 max, float y, float height, bool bottom = false)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.pivot = new Vector2(0.5f, bottom ? 0f : 1f);
            rt.sizeDelta = new Vector2(-Pad * 2f, height);
            rt.anchoredPosition = new Vector2(0f, y);
        }

        /// <summary>판을 띄움. bodyHeight = 본문이 원하는 높이 (판 크기가 줄면 본문도 줄어듦 → 실제 본문 크기는 <see cref="Body"/>)</summary>
        public void Show(string title, string pillLabel, string summary, string actionLine, float bodyHeight)
        {
            header.text = title;
            pill.gameObject.SetActive(!string.IsNullOrEmpty(pillLabel));
            pillText.text = pillLabel ?? "";
            footer.text = summary ?? "";
            action.text = actionLine ?? "";

            Vector2 canvasSize = PcCenterPanelLayout.CanvasSize(Screen.width, Screen.height);
            Vector2 size = PcCenterPanelLayout.Size(canvasSize, HeaderHeight + bodyHeight + FooterHeight + Pad);
            root.anchoredPosition = Vector2.zero;
            root.sizeDelta = size;
            body.anchoredPosition = new Vector2(0f, -HeaderHeight);
            body.sizeDelta = new Vector2(size.x - Pad * 2f, Mathf.Max(0f, size.y - HeaderHeight - FooterHeight - Pad));
            root.localScale = Vector3.one * HudKit.Pop(0f);
            root.gameObject.SetActive(true);
            shownAt = Time.unscaledTime;
        }

        public void Hide()
        {
            if (root != null) root.gameObject.SetActive(false);
            shownAt = -1f;
        }

        /// <summary>화면 좌표(픽셀)가 판 위인지 (판 안 클릭 / 바깥 월드 클릭 구분)</summary>
        public bool Contains(Vector2 screenPoint) =>
            Visible && canvas.enabled && RectTransformUtility.RectangleContainsScreenPoint(root, screenPoint, null);

        void LateUpdate()
        {
            if (flow == null && GameContext.Instance != null) flow = GameContext.Instance.GetComponent<GameFlow>();
            canvas.enabled = !(flow != null && flow.IsPaused);
            if (shownAt < 0f) return;
            float t = (Time.unscaledTime - shownAt) / PopSeconds;
            root.localScale = Vector3.one * HudKit.Pop(Mathf.Clamp01(t));
            if (t >= 1f) shownAt = -1f;
        }
    }
}
