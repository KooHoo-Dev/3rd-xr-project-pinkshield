using System.Collections.Generic;
using System.Text;
using CardShop.Cards;
using CardShop.Core;
using CardShop.Interaction.Pc;
using CardShop.Logic;
using CardShop.Presentation;
using UnityEngine;

namespace CardShop.UI.Hud
{
    /// <summary>
    /// PC 개봉 결과판 — 화면 가운데 고정 (12-03 UI 개편, DEC-048). 예전 월드 결과함(계산대 더미 위 PackResultPanel · 상자 BoxResultBoard)은 VR만 씀.
    /// - 1팩: 머리 "이번 팩 결과"(특수팩 알약) · 카드 5장 · 아래 "새 카드 · 도감 · 매입가"
    /// - 상자: 머리 "상자 개봉 N팩 · M장" · 하이라이트 카드 5장 · 팩별 한 줄 · 아래 합계
    /// 막지 않음: 떠 있어도 시점 · 걷기는 자유(PcRig는 이 판을 보지 않음). 닫기 = 지금 키 그대로 (새 단축키 없음):
    /// - 좌클릭 · Space · 우클릭 · E: 판을 닫음. 커서(조준점)가 판 위면 그 입력은 여기서 끝, 판 밖이면 그대로 월드에서 동작 (<see cref="OnPress"/>)
    /// - Esc: 판만 닫음 (휴식 메뉴는 안 열림, UiBack)
    /// - 저절로: 걸어서 자리를 뜨면 · 작업 자리 · 화면 보기에 들어가면 · 새 팩을 열거나 영업이 시작되면(CardRevealer가 닫음)
    /// 가운데 자리는 <see cref="PcCenterSlot"/>로 계산 패널과 나눠 씀 (동시에 뜨지 않음).
    /// </summary>
    public sealed class PcPackResultView : MonoBehaviour, IPcCenterContent
    {
        const float PackCardWidth = 168f;
        const float BoxCardWidth = 128f;
        const float CardGap = 22f;
        const float RowsHeight = 160f;
        /// <summary>판을 띄운 자리에서 이만큼(m) 걸어가면 저절로 닫힘</summary>
        public const float WalkAwayMeters = 0.75f;

        PcCenterPanel panel;
        readonly List<PcResultCardTile> tiles = new List<PcResultCardTile>();
        TMPro.TextMeshProUGUI rowsLeft, rowsRight;
        System.Func<bool> backHandler;
        Vector3 openedAt;
        bool focusAtOpen; // 띄울 때 이미 작업 자리(팩 뜯기 등)였는지 — 그 자리는 닫는 이유가 아님

        public static PcPackResultView Instance { get; private set; }
        public bool Visible => panel != null && panel.Visible;

        public static PcPackResultView Create(Transform parent)
        {
            var go = new GameObject("PcPackResultView");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<PcPackResultView>();
            v.panel = PcCenterPanel.Create(go.transform, "L4 PackResult");
            v.backHandler = () => { if (!v.Visible) return false; v.Close(); return true; };
            Instance = v;
            return v;
        }

        // ------------------------------------------------------------------ 띄우기

        public void ShowPack(PackResult pack, CardRarityStyles styles)
        {
            if (pack == null || pack.Cards == null) return;
            SetRows(null, null);
            float h = LayoutCards(Pairs(pack), styles, PackCardWidth, 0f);
            Count(new[] { pack }, out int newCount, out float buyback);
            string pill = pack.Special != SpecialPackType.None ? RevealText.SpecialLabel(pack.Special) : null;
            Open("이번 팩 결과", pill, Summary(newCount, buyback), h);
        }

        public void ShowBox(IReadOnlyList<PackResult> packs, CardRarityStyles styles, int highlightCount = 5)
        {
            if (packs == null || packs.Count == 0) return;
            var best = new List<(CardData, bool)>();
            foreach ((int p, int c) in RevealQueue.PickHighlights(packs, highlightCount))
                best.Add((packs[p].Cards[c], packs[p].IsNew != null && packs[p].IsNew[c]));
            float cardsH = LayoutCards(best, styles, BoxCardWidth, 0f);
            Count(packs, out int newCount, out float buyback);
            int total = 0, specials = 0;
            var left = new StringBuilder();
            var right = new StringBuilder();
            for (int i = 0; i < packs.Count; i++)
            {
                total += packs[i].Cards.Length;
                if (packs[i].Special != SpecialPackType.None) specials++;
                (i < (packs.Count + 1) / 2 ? left : right).AppendLine(BoxRow(packs[i], i + 1, styles));
            }
            SetRows(left.ToString(), right.ToString());
            PlaceRows(cardsH + 14f);
            Open($"상자 개봉 {packs.Count}팩 · {total}장", specials > 0 ? $"특수팩 {specials}" : null,
                Summary(newCount, buyback), cardsH + 14f + RowsHeight);
        }

        void Open(string title, string pill, string summary, float bodyHeight)
        {
            string action = $"{PcAim.Key("좌클릭")} · {PcAim.Key("Space")} · {PcAim.Key("Esc")} 닫기   ·   카드는 계산대 더미에 있고, 퇴근할 때 보관함으로";
            panel.Show(title, pill, summary, action, bodyHeight);
            PcCenterSlot.Claim(this);
            UiBack.Unregister(backHandler);
            UiBack.Register(backHandler); // 나중에 등록한 것이 먼저 → Esc가 휴식 메뉴보다 이 판을 먼저 닫음
            openedAt = CameraPosition();
            focusAtOpen = Focusing();
        }

        public void Close()
        {
            if (panel != null) panel.Hide();
            UiBack.Unregister(backHandler);
            PcCenterSlot.Release(this);
        }

        // ------------------------------------------------------------------ 입력

        public void CloseFromSlot() => Close();

        /// <summary>판이 떠 있는 동안의 첫 입력: 판을 닫고, 조준점이 판 위였으면 그 입력은 여기서 씀(true)</summary>
        public bool OnPress(Vector2 pointer)
        {
            if (!Visible) return false;
            bool inside = panel.Contains(pointer);
            Close();
            return inside;
        }

        /// <summary>저절로 닫을지 (순수 계산): 판이 뜬 뒤 작업 자리 · 화면 보기에 새로 들어갔거나, 띄운 자리에서 걸어서 멀어짐</summary>
        public static bool ShouldAutoClose(bool enteredFocus, Vector3 openedAt, Vector3 now)
        {
            if (enteredFocus) return true;
            Vector3 d = now - openedAt;
            d.y = 0f;
            return d.sqrMagnitude > WalkAwayMeters * WalkAwayMeters;
        }

        void LateUpdate()
        {
            if (!Visible) return;
            bool focusing = Focusing();
            if (focusAtOpen && !focusing)
            {
                focusAtOpen = false;            // 팩 뜯던 자리에서 막 나옴: 걸어서 멀어지는 거리는 여기서부터 잼
                openedAt = CameraPosition();
                return;
            }
            if (focusAtOpen) return;            // 그 자리에 있는 동안은 카메라가 고정이라 잴 것이 없음
            if (ShouldAutoClose(focusing, openedAt, CameraPosition())) Close();
        }

        static bool Focusing()
        {
            PcFocusView f = PcFocusView.Current;
            return f != null && (f.Active || f.Blend > 0f);
        }

        static Vector3 CameraPosition()
        {
            Camera cam = Camera.main;
            return cam != null ? cam.transform.position : Vector3.zero;
        }

        // ------------------------------------------------------------------ 내용

        static List<(CardData, bool)> Pairs(PackResult pack)
        {
            var list = new List<(CardData, bool)>();
            for (int i = 0; i < pack.Cards.Length; i++)
                list.Add((pack.Cards[i], pack.IsNew != null && i < pack.IsNew.Length && pack.IsNew[i]));
            return list;
        }

        // 카드 칸을 본문 위쪽 가운데 한 줄로. 본문이 좁으면 칸을 줄임. 돌려주는 값 = 줄 높이
        float LayoutCards(List<(CardData card, bool isNew)> cards, CardRarityStyles styles, float wantWidth, float top)
        {
            while (tiles.Count < cards.Count) tiles.Add(PcResultCardTile.Create(panel.Body));
            int n = cards.Count;
            Vector2 canvas = PcCenterPanelLayout.CanvasSize(Screen.width, Screen.height);
            float bodyW = PcCenterPanelLayout.Size(canvas, PcCenterPanelLayout.MaxHeight).x - PcCenterPanel.Pad * 2f;
            float w = TileWidth(bodyW, n, wantWidth);
            for (int i = 0; i < tiles.Count; i++)
            {
                bool used = i < n;
                tiles[i].gameObject.SetActive(used);
                if (!used) continue;
                tiles[i].Show(cards[i].card, cards[i].isNew, styles, w);
                tiles[i].Rect.anchoredPosition = new Vector2((i - (n - 1) * 0.5f) * (w + CardGap), -top - 12f);
            }
            return n == 0 ? 0f : 12f + w / PcResultCardTile.Aspect + PcResultCardTile.ChipHeight;
        }

        /// <summary>칸 너비 (순수 계산): 원하는 너비, 단 n칸 + 사이 간격이 본문 너비 안에 들어오게</summary>
        public static float TileWidth(float bodyWidth, int count, float want)
        {
            if (count <= 0) return want;
            float fit = (bodyWidth - CardGap * (count - 1)) / count;
            return Mathf.Max(40f, Mathf.Min(want, fit));
        }

        void SetRows(string left, string right)
        {
            if (rowsLeft == null)
            {
                rowsLeft = HudKit.Text(panel.Body, "RowsLeft", 21f, UiTheme.SoftText, TMPro.TextAlignmentOptions.TopLeft);
                rowsRight = HudKit.Text(panel.Body, "RowsRight", 21f, UiTheme.SoftText, TMPro.TextAlignmentOptions.TopLeft);
            }
            rowsLeft.gameObject.SetActive(left != null);
            rowsRight.gameObject.SetActive(right != null);
            rowsLeft.text = left ?? "";
            rowsRight.text = right ?? "";
        }

        void PlaceRows(float top)
        {
            for (int i = 0; i < 2; i++)
            {
                RectTransform r = (i == 0 ? rowsLeft : rowsRight).rectTransform;
                r.anchorMin = new Vector2(i * 0.5f, 1f);
                r.anchorMax = new Vector2(i * 0.5f + 0.5f, 1f);
                r.pivot = new Vector2(0.5f, 1f);
                r.sizeDelta = new Vector2(-16f, RowsHeight);
                r.anchoredPosition = new Vector2(0f, -top);
            }
        }

        /// <summary>상자 결과판 팩 한 줄 (◆★ 기호 없이 등급 이름 · 색): "3팩  최고 유니크  새 2장  갓팩!"</summary>
        public static string BoxRow(PackResult pack, int number, CardRarityStyles styles)
        {
            CardRarity best = pack.BestRarity;
            string hex = RevealText.RarityHex(styles, best) ?? ColorUtility.ToHtmlStringRGB(UiTheme.SoftGold);
            string label = styles != null ? styles.Get(best).label : best.ToString();
            int fresh = 0;
            if (pack.IsNew != null) foreach (bool b in pack.IsNew) if (b) fresh++;
            var sb = new StringBuilder($"{number}팩  최고 <color=#{hex}>{label}</color>");
            if (fresh > 0) sb.Append($"  새 {fresh}장");
            if (pack.Special != SpecialPackType.None) sb.Append($"  <color=#{ColorUtility.ToHtmlStringRGB(UiTheme.SoftGold)}>{RevealText.SpecialLabel(pack.Special)}!</color>");
            return sb.ToString();
        }

        static void Count(IReadOnlyList<PackResult> packs, out int newCount, out float buyback)
        {
            newCount = 0;
            buyback = 0f;
            GameContext ctx = GameContext.Instance;
            foreach (PackResult p in packs)
                for (int i = 0; i < p.Cards.Length; i++)
                {
                    if (p.IsNew != null && i < p.IsNew.Length && p.IsNew[i]) newCount++;
                    if (p.Cards[i] != null && ctx != null && ctx.Rarity != null) buyback += ctx.Rarity.BuybackPrice(p.Cards[i].rarity);
                }
        }

        static string Summary(int newCount, float buyback)
        {
            GameContext ctx = GameContext.Instance;
            int discovered = ctx != null && ctx.Session != null ? ctx.Session.Collection.DiscoveredCount : 0;
            int total = ctx != null && ctx.Cards != null ? ctx.Cards.Count : 0;
            string gold = ColorUtility.ToHtmlStringRGB(UiTheme.SoftGold);
            return RevealText.ResultSummary(newCount, discovered, total, ColorUtility.ToHtmlStringRGB(UiTheme.SoftGreen), gold)
                + "   ·   " + RevealText.ResultValue(buyback, gold);
        }

        void OnDestroy()
        {
            UiBack.Unregister(backHandler);
            PcCenterSlot.Release(this);
            if (Instance == this) Instance = null;
        }
    }
}
