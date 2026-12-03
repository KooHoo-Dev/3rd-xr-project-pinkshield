using CardShop.Cards;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// 화면 가운데 결과판의 카드 한 칸 (12-03 UI 개편, 월드 PackResultSlot의 화면판).
    /// 카드 그림은 배경 · 캐릭터 · 앞그림 세 겹으로 그림 (BUG-046: 캐릭터만이 아니라 배경까지 함께 보이게).
    /// 배경이 없으면 속성 색. 테두리 = 등급 색, 아래에 슬라임 돔 등급 마크(◆★ 대신, UI는 카드 문양 기준) · 등급 이름, 새 카드면 NEW.
    /// 크기는 부모가 정함 (63:88 카드 비율 + 아래 등급 줄).
    /// 12-03 저녁: "배경 · 그림이 카드 아래로 튀어나옴" → 안쪽을 네모(RectMask2D) 대신 둥근 모양(Mask)으로 잘라 둥근 테두리 모서리 밖으로
    /// 그림 모서리가 나오지 않게, 캐릭터는 안쪽 칸보다 크지 않게, 등급 빛은 아래 등급 줄까지 번지지 않게(<see cref="GlowBelow"/>).
    /// </summary>
    public sealed class PcResultCardTile : MonoBehaviour
    {
        public const float Aspect = 63f / 88f;
        public const float ChipHeight = 40f;
        const float Border = 5f;
        /// <summary>등급 빛이 카드 아래로 번지는 폭 (px). 옆 · 위(18px)보다 작게 해 아래 등급 줄과 겹치지 않게</summary>
        public const float GlowBelow = 4f;
        const int MaxMarks = 3;

        RectTransform rt, card;
        Image glow, frame, fill, newBadge;
        RawImage background, character, foreground;
        TextMeshProUGUI cardName, label;
        readonly Image[] marks = new Image[MaxMarks];

        public RectTransform Rect => rt;

        public static PcResultCardTile Create(Transform parent)
        {
            RectTransform r = HudKit.Rect(parent, "Card", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            var t = r.gameObject.AddComponent<PcResultCardTile>();
            t.rt = r;
            t.Build();
            return t;
        }

        void Build()
        {
            card = HudKit.Rect(rt, "Face", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            glow = Img(HudKit.Fill(card, "Glow"), UiSprites.Glow(), Color.clear);
            glow.rectTransform.offsetMin = new Vector2(-18f, -GlowBelow);
            glow.rectTransform.offsetMax = new Vector2(18f, 18f);
            frame = Img(HudKit.Fill(card, "Frame"), UiSprites.Rounded(), Color.white);
            RectTransform inner = HudKit.Fill(card, "Inner");
            inner.offsetMin = new Vector2(Border, Border);
            inner.offsetMax = new Vector2(-Border, -Border);
            Image clip = inner.gameObject.AddComponent<Image>(); // 둥근 모양으로 자름 (네모로 자르면 둥근 테두리 모서리 밖으로 그림이 나옴)
            clip.sprite = UiSprites.Rounded();
            clip.type = Image.Type.Sliced;
            clip.raycastTarget = false;
            inner.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            fill = Img(HudKit.Fill(inner, "Element"), null, UiTheme.OsCard);
            background = Raw(inner, "Background");
            character = Raw(inner, "Character");
            foreground = Raw(inner, "Foreground");

            RectTransform namePlate = HudKit.Rect(inner, "NamePlate", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
            namePlate.anchorMin = new Vector2(0f, 0f);
            namePlate.anchorMax = new Vector2(1f, 0f);
            namePlate.sizeDelta = new Vector2(0f, 34f);
            Img(namePlate, null, new Color(0.12f, 0.09f, 0.2f, 0.78f));
            cardName = HudKit.Text(namePlate, "Name", 19f, UiTheme.SoftText, TextAlignmentOptions.Center);
            Stretch(cardName.rectTransform);
            cardName.textWrappingMode = TextWrappingModes.NoWrap;
            cardName.overflowMode = TextOverflowModes.Ellipsis;

            newBadge = Img(HudKit.Rect(card, "New", new Vector2(1f, 1f), new Vector2(1f, 1f)), UiSprites.Rounded(), UiTheme.SoftPink);
            newBadge.rectTransform.anchoredPosition = new Vector2(6f, 8f);
            newBadge.rectTransform.sizeDelta = new Vector2(58f, 28f);
            TextMeshProUGUI n = HudKit.Text(newBadge.rectTransform, "Text", 18f, UiTheme.Ink, TextAlignmentOptions.Center);
            Stretch(n.rectTransform);
            n.text = "<b>NEW</b>";

            for (int i = 0; i < MaxMarks; i++)
                marks[i] = Img(HudKit.Rect(rt, "Mark" + i, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f)), UiSprites.Dome(), Color.white);
            label = HudKit.Text(rt, "Rarity", 18f, UiTheme.SoftText, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            label.rectTransform.pivot = new Vector2(0.5f, 0f);
            label.rectTransform.sizeDelta = new Vector2(160f, 20f);
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        /// <summary>카드 한 장을 그림. width = 칸 너비 (카드 높이 = 너비 / Aspect, 아래 등급 줄 ChipHeight)</summary>
        public void Show(CardData data, bool isNew, CardRarityStyles styles, float width)
        {
            float h = width / Aspect;
            rt.sizeDelta = new Vector2(width, h + ChipHeight);
            card.sizeDelta = new Vector2(width, h);

            CardRarity r = data != null ? data.rarity : CardRarity.Normal;
            Color c = styles != null ? styles.Get(r).frameColor : Color.white;
            frame.color = c;
            Color g = c;
            g.a = r >= CardRarity.Unique ? 0.55f : r == CardRarity.SuperRare ? 0.35f : 0f;
            glow.color = g;
            glow.enabled = g.a > 0f;
            fill.color = styles != null && data != null ? styles.GetElementColor(data.element) : UiTheme.OsCard;

            Texture2D bg = data != null ? data.background : null;
            SetArt(background, bg, (width - Border * 2f) / (h - Border * 2f), cover: true);
            SetArt(character, data != null ? data.character : null, 1f, cover: false,
                side: CharacterSide(width - Border * 2f, h - Border * 2f, styles != null ? styles.Get(r).charScale : 1f));
            SetArt(foreground, data != null ? data.foreground : null, (width - Border * 2f) / (h - Border * 2f), cover: true);

            cardName.text = data != null ? data.displayName : "";
            newBadge.gameObject.SetActive(isNew);

            int count = Mathf.Clamp(RarityMarks.Count(r), 1, MaxMarks);
            const float dome = 22f, gap = 4f;
            for (int i = 0; i < MaxMarks; i++)
            {
                bool on = i < count;
                marks[i].gameObject.SetActive(on);
                if (!on) continue;
                marks[i].sprite = RarityMarks.Rainbow(r) ? UiSprites.RainbowDome() : UiSprites.Dome();
                marks[i].type = Image.Type.Simple;
                marks[i].color = RarityMarks.Tint(r);
                marks[i].rectTransform.sizeDelta = new Vector2(dome, dome * 0.75f);
                marks[i].rectTransform.anchoredPosition = new Vector2((i - (count - 1) * 0.5f) * (dome + gap), ChipHeight - dome * 0.75f - 2f);
            }
            label.text = styles != null ? styles.Get(r).label : r.ToString();
            label.color = c;
            label.rectTransform.anchoredPosition = Vector2.zero;
        }

        /// <summary>캐릭터 그림 한 변 (순수 계산): 등급 배율을 곱하되 안쪽 칸 너비 · 높이를 넘지 않음</summary>
        public static float CharacterSide(float innerWidth, float innerHeight, float charScale) =>
            Mathf.Min(innerWidth * Mathf.Clamp(charScale, 0.5f, 1.4f), innerWidth, innerHeight);

        // 그림 한 겹. cover: 칸을 꽉 채우게 잘라 냄 (배경 · 앞그림), 아니면 정사각 그림을 칸 너비에 맞춰 가운데 (캐릭터)
        static void SetArt(RawImage img, Texture2D tex, float boxAspect, bool cover, float side = 0f)
        {
            img.enabled = tex != null;
            if (tex == null) return;
            img.texture = tex;
            RectTransform r = img.rectTransform;
            if (cover)
            {
                r.anchorMin = Vector2.zero;
                r.anchorMax = Vector2.one;
                r.offsetMin = r.offsetMax = Vector2.zero;
                float texAspect = (float)tex.width / Mathf.Max(1, tex.height);
                img.uvRect = texAspect > boxAspect
                    ? new Rect((1f - boxAspect / texAspect) * 0.5f, 0f, boxAspect / texAspect, 1f)
                    : new Rect(0f, (1f - texAspect / boxAspect) * 0.5f, 1f, texAspect / boxAspect);
                return;
            }
            img.uvRect = new Rect(0f, 0f, 1f, 1f);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(side, side);
            r.anchoredPosition = new Vector2(0f, 10f);
        }

        static Image Img(RectTransform r, Sprite sprite, Color color)
        {
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            if (sprite != null) img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static RawImage Raw(Transform parent, string name)
        {
            var img = HudKit.Fill(parent, name).gameObject.AddComponent<RawImage>();
            img.raycastTarget = false;
            return img;
        }

        static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }
    }
}
