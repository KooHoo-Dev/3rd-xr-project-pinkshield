using CardShop.Cards;
using CardShop.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardShop.UI
{
    /// <summary>
    /// PC 바인더 옆 판매 판의 작은 장식 (UIUX 개선안 4번 화면, DEC-052): 카드 이름 옆 슬라임 돔 등급 마크
    /// (카드에 찍힌 것과 같은 <see cref="RarityMarks"/>, ◆ · ★ 글자 대신) · 노란 가격 스티커. 클립보드 판 자체는 BinderSellBar(UiSkin + PcMockupDress).
    /// </summary>
    public static class BinderSellBarLook
    {
        /// <summary>돔 등급 마크 3칸 (안 쓰는 칸은 숨김). 이름 줄 왼쪽 위</summary>
        public static Image[] DomeRow(Transform parent, Vector2 min, Vector2 max)
        {
            RectTransform row = HudRect(parent, "Domes", min, max);
            var domes = new Image[3];
            for (int i = 0; i < domes.Length; i++)
            {
                domes[i] = WorldUiKit.AddImage(row, "Dome" + i, new Vector2(i * 0.34f, 0f), new Vector2(i * 0.34f + 0.3f, 1f), Color.white);
                domes[i].sprite = UiSprites.Dome();
                domes[i].preserveAspect = true;
                domes[i].raycastTarget = false;
            }
            return domes;
        }

        public static void ShowDomes(Image[] domes, CardRarity r)
        {
            int n = RarityMarks.Count(r);
            Color tint = RarityMarks.Tint(r);
            Sprite sprite = RarityMarks.Rainbow(r) ? UiSprites.RainbowDome() : UiSprites.Dome();
            for (int i = 0; i < domes.Length; i++)
            {
                domes[i].gameObject.SetActive(i < n);
                domes[i].sprite = sprite;
                domes[i].color = tint;
            }
        }

        /// <summary>노란 가격 스티커 (값이 없으면 숨김)</summary>
        public static TMP_Text PriceSticker(Transform parent, Vector2 min, Vector2 max)
        {
            Image tag = PcUiTone.Rounded(parent, "PriceTag", min, max, PcUiTone.GoldTag, 6f);
            PcUiTone.Rim(tag.transform, 2f, 6f);
            TMP_Text t = WorldUiKit.AddText(tag.transform, "Price", "", Vector2.zero, Vector2.one, 22f, PcUiTone.TextDark, WorldUiKit.KoreanFont);
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            return t;
        }

        static RectTransform HudRect(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            WorldUiKit.Stretch(rt, min, max);
            return rt;
        }
    }
}
