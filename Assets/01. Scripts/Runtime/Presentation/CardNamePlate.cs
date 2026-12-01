using TMPro;
using UnityEngine;

namespace CardShop.Cards
{
    /// <summary>
    /// 카드 이름 뒤 등급별 이름표 (카드_앞면_UI_개선_제안 3-2, 12-01).
    /// 등급이 오를수록 판 재질이 바뀜: 노말 크림 · 레어 광택 · 수퍼레어 홀로 · 유니크 금속 금 · 레전더리 밤하늘 + 무지개.
    /// 그림은 Resources/CardPlates/Plate_*.png (512×256, 판은 아래 128px, 위는 장식 자리, 좌우 80px 9-slice).
    /// 그림 원본 스크립트: 카드아트_작업키트/9_UI/gen_plates.py
    /// 이름 글 폭에 맞춰 판 폭을 늘리고, 등급에 맞는 글자색(레전더리는 금 그라데이션)을 넣습니다.
    /// </summary>
    public sealed class CardNamePlate : MonoBehaviour
    {
        const float TexW = 512f, TexH = 256f, PanelPx = 128f, BorderPx = 80f;
        const float PanelHeight = 0.0068f;                     // 판 높이 (m)
        const float PixelsPerUnit = PanelPx / PanelHeight;
        const float PadLeft = 0.0030f, PadRight = 0.0034f;      // 글자 앞뒤 여백 (m)
        const float ExtraRightGold = 0.0026f;                   // 유니크: 오른쪽 끝 돔 장식 자리

        static readonly string[] Files = { "Plate_N", "Plate_R", "Plate_SR", "Plate_U", "Plate_L" };
        static readonly Sprite[] Cache = new Sprite[5];

        static readonly Color[] NameColors =
        {
            new Color(0.24f, 0.19f, 0.18f), // 노말
            new Color(0.16f, 0.20f, 0.31f), // 레어
            new Color(0.24f, 0.16f, 0.35f), // 수퍼레어
            new Color(0.31f, 0.18f, 0.06f), // 유니크
            Color.white,                    // 레전더리: 아래 그라데이션을 씀
        };
        static readonly Color LegendTop = new Color(1f, 0.96f, 0.78f);
        static readonly Color LegendBottom = new Color(0.95f, 0.69f, 0.28f);

        [SerializeField] SpriteRenderer plate;
        [SerializeField] TMP_Text nameText;

        public void Configure(SpriteRenderer plateRenderer, TMP_Text name)
        {
            plate = plateRenderer;
            nameText = name;
        }

        public void Apply(CardRarity rarity)
        {
            if (plate == null || nameText == null) return;
            int tier = Mathf.Clamp((int)rarity, 0, Files.Length - 1);

            nameText.enableVertexGradient = rarity == CardRarity.Legendary;
            if (nameText.enableVertexGradient)
            {
                nameText.color = Color.white;
                nameText.colorGradient = new VertexGradient(LegendTop, LegendTop, LegendBottom, LegendBottom);
            }
            else nameText.color = NameColors[tier];

            Sprite sprite = Load(tier);
            bool show = sprite != null && !string.IsNullOrEmpty(nameText.text);
            plate.enabled = show;
            if (!show) return;

            plate.sprite = sprite;
            plate.drawMode = SpriteDrawMode.Sliced;

            // 글 폭에 맞춤: 글자 메시를 먼저 갱신해야 textBounds가 맞음
            nameText.ForceMeshUpdate();
            Bounds tb = nameText.textBounds;
            Vector3 textPos = nameText.transform.localPosition;
            float right = rarity == CardRarity.Unique ? PadRight + ExtraRightGold : PadRight;
            float width = Mathf.Max(tb.size.x + PadLeft + right, 2f * BorderPx / PixelsPerUnit);
            plate.size = new Vector2(width, TexH / PixelsPerUnit);

            // 피벗 = 판의 왼쪽 가운데 → 글 줄 가운데 높이에 맞춤
            Transform t = plate.transform;
            t.localPosition = new Vector3(textPos.x + tb.min.x - PadLeft, textPos.y + tb.center.y, t.localPosition.z);
        }

        static Sprite Load(int tier)
        {
            if (Cache[tier] != null) return Cache[tier];
            var tex = Resources.Load<Texture2D>("CardPlates/" + Files[tier]);
            if (tex == null) return null;
            // 가져오기 설정을 Sprite로 바꾸지 않아도 되게 코드에서 만듦 (PcCrosshair와 같은 방식)
            // 기본 가져오기는 2의 거듭제곱으로 늘릴 수 있어 실제 크기 비율로 테두리 · 밀도를 맞춤
            float sx = tex.width / TexW, sy = tex.height / TexH;
            var pivot = new Vector2(0f, PanelPx * 0.5f / TexH);
            var border = new Vector4(BorderPx * sx, 0f, BorderPx * sx, 0f);
            Cache[tier] = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), pivot, PixelsPerUnit * sy, 0, SpriteMeshType.FullRect, border);
            Cache[tier].name = Files[tier];
            return Cache[tier];
        }
    }
}
