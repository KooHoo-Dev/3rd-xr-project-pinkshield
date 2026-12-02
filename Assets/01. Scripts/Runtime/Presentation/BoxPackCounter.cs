using CardShop.UI;
using TMPro;
using CardShop.Core;
using UnityEngine;

namespace CardShop.Presentation
{
    /// <summary>
    /// 상자 카드를 넘기는 동안 카드 묶음 위에 "3 / 10 팩" (빌드피드백_11-19_FIX설계 B4). 새 팩으로 넘어가면 숫자가 톡 커졌다 돌아옵니다.
    /// CardRevealer는 넘길 카드가 몇 번째 팩인지만 알려 줍니다.
    /// </summary>
    public sealed class BoxPackCounter : MonoBehaviour
    {
        const float Above = 0.1f;        // 카드 묶음 가운데에서 위로 (m)
        const float PopSeconds = 0.2f;
        const float FontSize = 0.3f;     // VR (TMP 3D: 1 = em 10cm)
        const float PcFontSize = 0.16f;  // PC: em 1.6cm (0.35m 거리에서 화면 높이의 약 4%)
        const float PcGap = 0.022f;      // PC: 카드 윗변 ↔ 글자 가운데 (m)
        const float PcForward = 0.01f;   // PC: 카드 앞면보다 카메라 쪽으로 (m) — 카드 테두리에 묻히지 않게

        TextMeshPro text;
        int shown = -1;
        float popAt = -1f;

        public static BoxPackCounter Create(Transform parent, TMP_FontAsset font)
        {
            var go = new GameObject("BoxPackCounter", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<BoxPackCounter>();
            c.text = go.AddComponent<TextMeshPro>();
            if (font != null) c.text.font = font;
            c.text.fontSize = FontSize;
            c.text.alignment = TextAlignmentOptions.Center;
            c.text.textWrappingMode = TextWrappingModes.NoWrap;
            ((RectTransform)go.transform).sizeDelta = new Vector2(0.3f, 0.06f);
            go.SetActive(false);
            return c;
        }

        /// <param name="pack">지금 넘기는 카드의 팩 번호 (1부터)</param>
        /// <param name="stack">카드 묶음 자세 (앞 = 머리에서 멀어지는 쪽)</param>
        /// <param name="cardScale">카드 묶음 크기 배율. PC는 카드가 화면 비율로 커지므로 카드 윗변 바로 위에 둠</param>
        public void Show(int pack, int total, Pose stack, float cardScale)
        {
            bool pc = PlayerPlatform.IsPc;
            // PC (BUG-049): 글자 아랫변이 카드 윗변에 걸려 가려졌음 → 작게(PcFontSize), 카드 윗변에서 PcGap 더 위, 카드보다 PcForward 앞(카메라 쪽)
            float above = pc ? PcRevealLayout.CardHeight * cardScale * 0.5f + PcGap : Above;
            Vector3 local = Vector3.up * above + (pc ? Vector3.back * PcForward : Vector3.zero);
            transform.SetPositionAndRotation(stack.position + stack.rotation * local, stack.rotation);
            text.fontSize = pc ? PcFontSize : FontSize;
            gameObject.SetActive(true);
            if (pack == shown) return;
            shown = pack;
            popAt = Time.unscaledTime;
            text.text = $"<mark={UiTheme.MarkStrong} padding=\"10,10,4,4\"><b>{pack}</b> / {total} 팩</mark>";
        }

        public void Hide()
        {
            shown = -1;
            gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            float t = popAt < 0f ? 1f : Mathf.Clamp01((Time.unscaledTime - popAt) / PopSeconds);
            transform.localScale = Vector3.one * Mathf.Lerp(1.3f, 1f, t);
        }
    }
}
