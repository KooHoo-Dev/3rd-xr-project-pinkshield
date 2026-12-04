using UnityEngine;
using UnityEngine.UI;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// 하이라이트 하나의 화면 조각 (12-04, <see cref="PcTargetHighlightSystem"/>가 풀로 씀). 화면 캔버스에 그려서 벽 · 선반 뒤 대상도 보임.
    /// - 대상이 화면 안: 대상 위 위아래로 떠다니는 ▼ + 대상 둘레 고리(숨) + 밖으로 퍼지는 고리
    /// - 대상이 화면 밖 · 등 뒤: 화면 테두리 안쪽에 대상 쪽을 가리키는 화살표 (어두운 동그라미 받침)
    /// ▼ · 화살표는 글꼴 대신 코드로 그린 삼각형 (글꼴에 ▼가 없어도 깨지지 않게).
    /// </summary>
    public sealed class PcTargetHighlightView
    {
        const float ArrowSize = 34f;       // px (1080p 기준)
        const float ArrowBob = 8f;
        const float EdgeSize = 30f;
        const float EdgeBack = 52f;
        const float RippleGrow = 0.6f;     // 퍼지는 고리가 이만큼 더 커짐
        static readonly Color Shadow = new Color(0.169f, 0.129f, 0.251f, 0.7f); // UiTheme.Ink 계열 (밝은 바닥에서도 보이게)

        static Sprite triangle;

        readonly RectTransform arrow, arrowShadow, ring, ripple, edge, edgeBack;
        readonly Image arrowImg, arrowShadowImg, ringImg, rippleImg, edgeImg, edgeBackImg;
        bool worldOn, edgeOn;

        public PcTargetHighlightView(RectTransform parent, int index)
        {
            ring = Img(parent, "Ring" + index, UiSprites.Ring(10), out ringImg);
            ripple = Img(parent, "Ripple" + index, UiSprites.Ring(6), out rippleImg);
            arrowShadow = Img(parent, "ArrowShadow" + index, Triangle(), out arrowShadowImg);
            arrow = Img(parent, "Arrow" + index, Triangle(), out arrowImg);
            edgeBack = Img(parent, "EdgeBack" + index, UiSprites.Circle(), out edgeBackImg);
            edge = Img(parent, "Edge" + index, Triangle(), out edgeImg);
            arrow.sizeDelta = new Vector2(ArrowSize, ArrowSize);
            arrowShadow.sizeDelta = new Vector2(ArrowSize + 8f, ArrowSize + 8f);
            edge.sizeDelta = new Vector2(EdgeSize, EdgeSize);
            edgeBack.sizeDelta = new Vector2(EdgeBack, EdgeBack);
            SetWorld(false);
            SetEdge(false);
        }

        /// <param name="arrowPos">▼ 끝 자리 (캔버스 좌표, 가운데 기준)</param>
        /// <param name="ringPos">고리 가운데</param>
        /// <param name="ringSize">고리 지름 (px)</param>
        /// <param name="alpha">만료 흐려짐 × 근접 · 호버 감쇠</param>
        /// <param name="scale">근접 감쇠로 줄인 크기</param>
        public void ShowWorld(Vector2 arrowPos, Vector2 ringPos, float ringSize, Color color, float breath, float ripple01, float alpha, float scale)
        {
            SetEdge(false);
            SetWorld(true);
            Vector2 tip = arrowPos + new Vector2(0f, ArrowBob * breath + ArrowSize * 0.5f * scale);
            arrow.anchoredPosition = arrowShadow.anchoredPosition = tip;
            arrow.localScale = arrowShadow.localScale = Vector3.one * scale;
            arrowImg.color = WithAlpha(color, alpha);
            arrowShadowImg.color = WithAlpha(Shadow, alpha);

            ring.anchoredPosition = ripple.anchoredPosition = ringPos;
            float size = ringSize * Mathf.Lerp(0.96f, 1.04f, breath);
            ring.sizeDelta = new Vector2(size, size);
            ringImg.color = WithAlpha(color, alpha * Mathf.Lerp(0.45f, 0.85f, breath));
            float grow = ringSize * (1f + RippleGrow * ripple01);
            ripple.sizeDelta = new Vector2(grow, grow);
            rippleImg.color = WithAlpha(color, alpha * 0.6f * (1f - ripple01));
        }

        /// <param name="pos">가장자리 자리 (캔버스 좌표)</param>
        /// <param name="angleDeg">대상 쪽 각도 (0 = 오른쪽, 90 = 위)</param>
        public void ShowEdge(Vector2 pos, float angleDeg, Color color, float breath, float alpha)
        {
            SetWorld(false);
            SetEdge(true);
            edge.anchoredPosition = edgeBack.anchoredPosition = pos;
            edge.localRotation = Quaternion.Euler(0f, 0f, angleDeg + 90f); // 삼각형은 아래(-90°)를 가리킴
            float s = Mathf.Lerp(0.92f, 1.08f, breath);
            edge.localScale = edgeBack.localScale = Vector3.one * s;
            edgeImg.color = WithAlpha(color, alpha);
            edgeBackImg.color = WithAlpha(Shadow, alpha);
        }

        public void Hide()
        {
            SetWorld(false);
            SetEdge(false);
        }

        void SetWorld(bool on)
        {
            if (worldOn == on && arrow.gameObject.activeSelf == on) return;
            worldOn = on;
            arrow.gameObject.SetActive(on);
            arrowShadow.gameObject.SetActive(on);
            ring.gameObject.SetActive(on);
            ripple.gameObject.SetActive(on);
        }

        void SetEdge(bool on)
        {
            if (edgeOn == on && edge.gameObject.activeSelf == on) return;
            edgeOn = on;
            edge.gameObject.SetActive(on);
            edgeBack.gameObject.SetActive(on);
        }

        static Color WithAlpha(Color c, float a)
        {
            c.a *= Mathf.Clamp01(a);
            return c;
        }

        static RectTransform Img(RectTransform parent, string name, Sprite sprite, out Image img)
        {
            RectTransform rt = HudKit.Rect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            return rt;
        }

        /// <summary>아래를 가리키는 삼각형 ▼ (64 × 64, 가장자리 부드럽게)</summary>
        static Sprite Triangle()
        {
            if (triangle != null) return triangle;
            const int S = 64;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false)
            {
                name = "HighlightTriangle",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            Vector2 a = new Vector2(32f, 5f), b = new Vector2(59f, 58f), c = new Vector2(5f, 58f); // 반시계, 끝이 아래
            var pixels = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = Mathf.Min(Side(a, b, p), Mathf.Min(Side(b, c, p), Side(c, a, p)));
                    pixels[y * S + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(d + 0.5f) * 255f));
                }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            triangle = Sprite.Create(tex, new Rect(0f, 0f, S, S), new Vector2(0.5f, 0.5f), 100f);
            triangle.hideFlags = HideFlags.DontSave;
            return triangle;
        }

        // 선분 a→b의 왼쪽(안쪽)으로 얼마나 들어왔나 (픽셀)
        static float Side(Vector2 a, Vector2 b, Vector2 p)
        {
            Vector2 e = b - a;
            return (e.x * (p.y - a.y) - e.y * (p.x - a.x)) / e.magnitude;
        }
    }
}
