using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardShop.UI
{
    /// <summary>PC 시안 버튼 종류 (UIUX 개선안 c-btn)</summary>
    public enum PcButtonKind
    {
        /// <summary>가장 중요한 버튼 (분홍, 진분홍 두께)</summary>
        Pink,
        /// <summary>보통 버튼 (보라, 진보라 두께)</summary>
        Purple,
        /// <summary>종이 버튼 (크림, 베이지 두께)</summary>
        Cream,
    }

    /// <summary>
    /// PC 전용 시안 톤 (`UIUX 개선안.html` C안 + KBM 절충안, DEC-052). VR이 쓰는 <see cref="UiTheme"/>은 그대로 두고,
    /// PC에서만 켜지는 덮개(SlimeOS 장바구니 · 창 톤, 바인더 옆 판, 휴식 메뉴 버튼)가 이 색과 버튼 모양을 씁니다.
    /// 시안의 "굵은 잉크 테 + 색 두께(아래 그림자)"가 핵심이라, 버튼은 <see cref="UiSkin.StyleButton"/> 위에 테 · 두께 색만 더합니다
    /// (화면 스크립트가 다시 칠해도 테는 남음). 판 둘레 잉크 테 · 바인더 · 바탕화면 색은 <see cref="PcMockupDress"/>(DEC-051)가 맡음.
    /// </summary>
    public static class PcUiTone
    {
        static Color Hex(int rgb, float a = 1f) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);

        /// <summary>굵은 테 · 어두운 바탕 #130E1D</summary>
        public static readonly Color Border = Hex(0x130E1D);
        /// <summary>판 바탕 #2B213D · 더 어두운 칸 #171222</summary>
        public static readonly Color Panel = Hex(0x2B213D);
        public static readonly Color PanelDark = Hex(0x171222);
        /// <summary>창 제목 줄 #4C3575 · 작업 표시줄 #2B1E42</summary>
        public static readonly Color TitleBar = Hex(0x4C3575);
        public static readonly Color OsBar = Hex(0x2B1E42);
        /// <summary>게시글 칸 #3A2E52 · 분홍 왼쪽 띠 #EC4899</summary>
        public static readonly Color Post = Hex(0x3A2E52);
        public static readonly Color Pink = Hex(0xEC4899);
        public static readonly Color PinkShadow = Hex(0x9D174D);
        public static readonly Color Purple = Hex(0x7C5CFA);
        public static readonly Color PurpleShadow = Hex(0x4C1D95);
        public static readonly Color Cream = Hex(0xFAF5E8);
        public static readonly Color CreamShadow = Hex(0xBDB39D);
        /// <summary>종이 위 글자 #231C30</summary>
        public static readonly Color TextDark = Hex(0x231C30);
        /// <summary>가격 스티커 #FACC15</summary>
        public static readonly Color GoldTag = Hex(0xFACC15);
        /// <summary>휴식 화면 덮개 rgba(14,10,22,0.76)</summary>
        public static readonly Color Dim = new Color(14f / 255f, 10f / 255f, 22f / 255f, 0.76f);

        // 문자열 색 (TMP rich text)
        public const string GoldHex = "#FACC15";
        public const string MutedHex = "#A99BC2";
        public const string MinusHex = "#FB7185";
        public const string PlusHex = "#7FCFA8";
        /// <summary>배송 단계 띠의 지금 단계 (노란 리본 #FEF08A를 어두운 판용으로 반투명 띠)</summary>
        public const string RibbonMark = "#CA8A0466";

        const string BorderName = "PcBorder";

        /// <summary>
        /// 버튼을 시안 모양으로: 종류 색(UiSkin) + 굵은 잉크 테(Outline) + 종류별 두께 색.
        /// 같은 버튼에 여러 번 불러도 테는 하나만 붙습니다.
        /// </summary>
        public static void StyleButton(Button button, PcButtonKind kind)
        {
            if (button == null) return;
            UiSkin.StyleButton(button, kind == PcButtonKind.Pink ? UiButtonKind.Primary : kind == PcButtonKind.Cream ? UiButtonKind.Paper : UiButtonKind.Normal);
            ColorBlock cb = button.colors;
            if (kind == PcButtonKind.Pink) cb.normalColor = cb.selectedColor = Pink;
            else if (kind == PcButtonKind.Purple) cb.normalColor = cb.selectedColor = Purple;
            else cb.normalColor = cb.selectedColor = Cream;
            button.colors = cb;
            AddRim(button);
        }

        /// <summary>
        /// 이미 칠해진 버튼(색은 화면 스크립트가 정함)에 테 · 두께 색만 더합니다 — 화면이 Primary · Normal을 자주 바꿔 칠하는 곳(마켓)용.
        /// </summary>
        public static void AddRim(Button button)
        {
            if (button == null || !(button.targetGraphic is Image image)) return;
            // Outline도 Shadow를 물려받으므로 종류를 정확히 가려서 찾음 (Shadow = UiSkin이 붙인 아래 두께)
            Outline rim = null;
            Shadow depth = null;
            foreach (Shadow s in image.GetComponents<Shadow>())
            {
                if (s.GetType() == typeof(Outline)) rim = (Outline)s;
                else if (s.GetType() == typeof(Shadow) && depth == null) depth = s;
            }
            if (rim == null) rim = image.gameObject.AddComponent<Outline>();
            rim.effectColor = Border;
            rim.effectDistance = new Vector2(3f, -3f);
            if (depth != null) depth.effectColor = DepthFor(button.colors.normalColor);
        }

        /// <summary>버튼 바탕색에 맞는 아래 두께 색 (분홍 → 진분홍, 종이 → 베이지, 그 밖 → 진보라)</summary>
        public static Color DepthFor(Color normal)
        {
            if (Near(normal, UiTheme.ButtonPrimary) || Near(normal, Pink)) return PinkShadow;
            if (Near(normal, UiTheme.Paper) || Near(normal, Cream)) return CreamShadow;
            return PurpleShadow;
        }

        /// <summary>판 위에 굵은 잉크 테를 그림 (판 바로 위 · 글자 아래). 둥근 정도는 판과 맞춤</summary>
        public static Image Rim(Transform panel, float thicknessPx, float cornerMm)
        {
            Transform old = panel.Find(BorderName);
            Image rim = old != null ? old.GetComponent<Image>() : WorldUiKit.AddImage(panel, BorderName, Vector2.zero, Vector2.one, Border);
            rim.raycastTarget = false;
            rim.sprite = UiSprites.Frame(Mathf.Max(1, Mathf.RoundToInt(thicknessPx)));
            rim.type = Image.Type.Sliced;
            rim.pixelsPerUnitMultiplier = UiSprites.Radius / Mathf.Max(1f, cornerMm);
            rim.color = Border;
            return rim;
        }

        /// <summary>둥근 판 (바탕 · 칸)</summary>
        public static Image Rounded(Transform parent, string name, Vector2 min, Vector2 max, Color color, float cornerMm)
        {
            Image image = WorldUiKit.AddImage(parent, name, min, max, color);
            image.raycastTarget = false;
            image.sprite = UiSprites.Rounded();
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = UiSprites.Radius / Mathf.Max(1f, cornerMm);
            return image;
        }

        /// <summary>글자 한 줄 (왼쪽 정렬, 자동 크기)</summary>
        public static TMP_Text Label(Transform parent, string name, Vector2 min, Vector2 max, float size, Color color)
        {
            TMP_Text t = WorldUiKit.AddText(parent, name, "", min, max, size, color, WorldUiKit.KoreanFont);
            t.alignment = TextAlignmentOptions.MidlineLeft;
            t.enableAutoSizing = true;
            t.fontSizeMin = size * 0.6f;
            t.fontSizeMax = size;
            t.raycastTarget = false;
            return t;
        }

        static bool Near(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.08f;
    }
}
