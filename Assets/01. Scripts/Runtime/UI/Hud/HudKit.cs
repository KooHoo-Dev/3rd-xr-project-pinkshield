using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 화면 고정 UI를 코드로 만드는 작은 도구 (WorldUiKit의 화면판). 판 모양 기준은 VR과 같음:
    /// 어두운 중간톤 판(CardBack) + 미색 글자(SoftText) + 금 테 — 흰 판 금지 (VR 눈 편한 색 기준 · UI는 카드 문양 기준).
    /// 화면 UI는 클릭을 막지 않게 모두 raycastTarget을 끔 (클릭은 조준점 · 세상 물건으로 감).
    /// </summary>
    public static class HudKit
    {
        public static readonly Vector2 Reference = new Vector2(1920f, 1080f);
        const float CornerMultiplier = 2f; // 둥근 판 모서리 32px 그림 → 화면 16px

        /// <summary>층 하나 = 화면 고정 캔버스 하나. 레이캐스터를 붙이지 않음 (클릭을 막지 않음)</summary>
        public static Canvas NewCanvas(Transform parent, string name, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = Reference;
            scaler.matchWidthOrHeight = 1f; // 조준점 · 돌아가기 판과 같게 (세로 기준)
            return canvas;
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pivot)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            return rt;
        }

        /// <summary>부모를 꽉 채우는 칸</summary>
        public static RectTransform Fill(Transform parent, string name)
        {
            RectTransform rt = Rect(parent, name, Vector2.zero, new Vector2(0.5f, 0.5f));
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>둥근 판 (바탕 + 테두리). 테두리 색 알파 0이면 테두리 없음</summary>
        public static Image Panel(RectTransform rt, Color fill, Color line, out Image frame)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = UiSprites.Rounded();
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = CornerMultiplier;
            img.color = fill;
            img.raycastTarget = false;

            frame = Fill(rt, "Frame").gameObject.AddComponent<Image>();
            frame.sprite = UiSprites.Frame(6);
            frame.type = Image.Type.Sliced;
            frame.pixelsPerUnitMultiplier = CornerMultiplier;
            frame.color = line;
            frame.raycastTarget = false;
            frame.enabled = line.a > 0f;
            return img;
        }

        public static TextMeshProUGUI Text(Transform parent, string name, float size, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            if (UiFonts.Main != null) t.font = UiFonts.Main;
            UiFonts.Apply(t);
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.richText = true;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>글자에 맞춘 크기 (가로는 maxWidth까지, 그 안에서 줄바꿈)</summary>
        public static Vector2 Measure(TMP_Text t, string text, float maxWidth)
        {
            Vector2 one = t.GetPreferredValues(text, maxWidth, 0f);
            float w = Mathf.Min(one.x, maxWidth);
            float h = t.GetPreferredValues(text, w, 0f).y;
            return new Vector2(Mathf.Ceil(w) + 2f, Mathf.Ceil(h));
        }

        /// <summary>나타날 때 톡 튀는 크기 (0.9 → 1.04 → 1)</summary>
        public static float Pop(float t01) =>
            t01 >= 1f ? 1f : t01 < 0.6f ? Mathf.Lerp(0.9f, 1.04f, t01 / 0.6f) : Mathf.Lerp(1.04f, 1f, (t01 - 0.6f) / 0.4f);
    }
}
