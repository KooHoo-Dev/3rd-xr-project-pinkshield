using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// 화면 고정 글 판 하나: 둥근 판 + (선택) 왼쪽 위 이름표 칩 + 본문. 글에 맞춰 크기가 바뀌고, 톡 튀며 나타나고 흐려지며 사라짐.
    /// 자막 · 혼잣말 · 할 일 · 알림이 같이 씁니다 (모양 한 곳).
    /// </summary>
    public sealed class HudBox
    {
        const float PopSeconds = 0.18f;
        const float TagHeight = 34f;

        public readonly RectTransform Root;
        readonly CanvasGroup group;
        readonly Image fill, frame;
        readonly RectTransform tag;
        readonly Image tagFill;
        readonly TextMeshProUGUI tagText;
        readonly TextMeshProUGUI body;
        readonly Vector2 padding;
        float maxWidth;
        float shownAt = -99f;

        /// <param name="anchor">화면 기준점 (예: 아래 가운데 (0.5, 0))</param>
        /// <param name="padding">글 둘레 여백 (px, 1080p 기준)</param>
        /// <param name="leftInset">본문 왼쪽에 더 비울 칸 (아이콘 자리)</param>
        public HudBox(Transform canvas, string name, Vector2 anchor, Vector2 pivot, float fontSize, float maxWidth,
            Vector2 padding, bool withTag, float leftInset = 0f)
        {
            this.padding = padding;
            this.maxWidth = maxWidth;
            Root = HudKit.Rect(canvas, name, anchor, pivot);
            group = Root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            fill = HudKit.Panel(Root, UiTheme.CardBack, UiTheme.SoftGold, out frame);

            body = HudKit.Text(Root, "Body", fontSize, UiTheme.SoftText, TextAlignmentOptions.TopLeft);
            RectTransform br = body.rectTransform;
            br.anchorMin = br.anchorMax = new Vector2(0f, 1f);
            br.pivot = new Vector2(0f, 1f);
            br.anchoredPosition = new Vector2(padding.x + leftInset, -padding.y);
            LeftInset = leftInset;

            if (withTag)
            {
                tag = HudKit.Rect(Root, "Tag", new Vector2(0f, 1f), new Vector2(0f, 0.5f));
                tag.anchoredPosition = new Vector2(18f, 0f); // 판 윗변에 반쯤 걸침
                tagFill = HudKit.Panel(tag, UiTheme.SoftGold, new Color(0f, 0f, 0f, 0f), out _);
                tagText = HudKit.Text(tag, "Label", fontSize * 0.72f, UiTheme.Ink, TextAlignmentOptions.Center);
                tagText.textWrappingMode = TextWrappingModes.NoWrap;
                RectTransform tr = tagText.rectTransform;
                tr.anchorMin = Vector2.zero;
                tr.anchorMax = Vector2.one;
                tr.offsetMin = tr.offsetMax = Vector2.zero;
            }
            Root.gameObject.SetActive(false);
        }

        public float LeftInset { get; }
        public bool Visible => Root.gameObject.activeSelf;
        public Vector2 Size => Root.sizeDelta;
        public TextMeshProUGUI Body => body;

        /// <param name="tagLabel">이름표 글 (null이면 이름표 숨김)</param>
        public void Show(string text, string tagLabel, Color tagColor, Color line, bool pop = true)
        {
            SetText(text);
            frame.color = line;
            frame.enabled = line.a > 0f;
            if (tag != null)
            {
                bool hasTag = !string.IsNullOrEmpty(tagLabel);
                tag.gameObject.SetActive(hasTag);
                if (hasTag)
                {
                    tagText.text = tagLabel;
                    tagFill.color = tagColor;
                    tag.sizeDelta = new Vector2(tagText.GetPreferredValues(tagLabel).x + 28f, TagHeight);
                }
            }
            Root.gameObject.SetActive(true);
            if (pop) shownAt = Time.unscaledTime;
            Tick(1f);
        }

        /// <summary>글만 바꿈 (크기도 다시 맞춤)</summary>
        public void SetText(string text)
        {
            Vector2 size = HudKit.Measure(body, text, maxWidth - padding.x * 2f - LeftInset);
            body.text = text;
            body.rectTransform.sizeDelta = size;
            Root.sizeDelta = new Vector2(size.x + padding.x * 2f + LeftInset, size.y + padding.y * 2f);
        }

        public void Hide() => Root.gameObject.SetActive(false);

        /// <summary>글자 크기 · 최대 폭을 바꾸고 지금 글로 크기를 다시 맞춤 (계산 자리 말풍선, BUG-076)</summary>
        public void Restyle(float fontSize, float newMaxWidth)
        {
            body.fontSize = fontSize;
            if (tagText != null)
            {
                tagText.fontSize = fontSize * 0.72f;
                if (tag.gameObject.activeSelf) tag.sizeDelta = new Vector2(tagText.GetPreferredValues(tagText.text).x + 28f, TagHeight);
            }
            maxWidth = newMaxWidth;
            SetText(body.text ?? string.Empty);
        }

        /// <summary>판 바탕 · 글자 색을 바꿈 (PC 말풍선 = 흰 바탕 · 잉크 글자, <see cref="PcTalkStyle"/>)</summary>
        public void Paint(Color fillColor, Color textColor)
        {
            fill.color = fillColor;
            body.color = textColor;
        }

        /// <summary>다시 톡 (놓쳤을 때 눈길 끌기)</summary>
        public void Nudge() => shownAt = Time.unscaledTime;

        /// <summary>매 프레임: 튀는 크기 · 투명도</summary>
        public void Tick(float alpha)
        {
            float t = Mathf.Clamp01((Time.unscaledTime - shownAt) / PopSeconds);
            Root.localScale = Vector3.one * HudKit.Pop(t);
            group.alpha = Mathf.Clamp01(alpha);
        }
    }
}
