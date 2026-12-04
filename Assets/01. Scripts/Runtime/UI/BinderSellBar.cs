using CardShop.Cards;
using CardShop.Core;
using CardShop.Interaction.Pc;
using CardShop.Logic;
using CardShop.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardShop.UI
{
    /// <summary>
    /// PC: 바인더를 보는 동안 고른 카드를 바로 옆 판에서 [판매 등록] · [바로 팔기] · [진열장에 세우기] (12-03 저녁, 바인더 + 판매·진열 통합).
    /// 예전에는 바인더에서 카드를 고른 뒤 모니터 "판매 · 진열" 창으로 가서 눌러야 했음 → 바인더 화면 안에서 끝냄. 모니터 창은 그대로 둠(같은 규칙을 부름).
    /// 판은 바인더 쪽 캔버스의 왼쪽 바깥에 붙은 월드 UI라, 바인더 칸과 똑같이 왼쪽 클릭으로 누름. 새 단축키 없음.
    /// 12-03 밤 시안 톤(DEC-051): 시안 "진열대 등록" 클립보드처럼 나무 판 + 크림 종이 + 집게 + 잉크 테, 바인더 왼쪽에
    /// (오른쪽은 속성 색인 탭이 튀어나와 겹쳤음). 버튼은 [판매 등록] 보라 · 나머지 크림 종이 버튼.
    /// 12-03 밤 보탬(DEC-052): 위에 "판매 등록 a/b칸 · 진열장 c/d칸", 이름 옆 슬라임 돔 등급 마크 · 노란 가격 스티커(<see cref="BinderSellBarLook"/>),
    /// [레어 이하 여유분 정리](카드마다 1장 남김, <see cref="ShopEconomy.SellSpares"/>, 두 번 눌러 확정) — 낱장 매입가가 없는 카드를 묶어 팔러
    /// 모니터 "판매 · 진열"로 가던 마지막 왕복을 없앰. 모든 버튼에 시안 잉크 테.
    /// 일은 <see cref="SalesRules"/> · <see cref="ShowcaseRules"/>(CardCase가 있으면 날아가 꽂힘) 그대로, 문구는 순수 계산(<see cref="DisplayText"/> 등, BinderSellBarTests).
    /// 씬은 고치지 않음: 씬이 열리면 PC에서 바인더마다 스스로 붙습니다.
    /// </summary>
    public sealed class BinderSellBar : MonoBehaviour
    {
        const float PanelW = 290f, PanelH = 560f, Gap = 24f;
        const float ButtonH = 0.095f, ConfirmSeconds = 4f, MinConfirmGap = 0.3f;
        /// <summary>여유분 정리 대상: 이 등급 이하 (판매 등록은 수퍼레어 이상만 되므로 그 아래를 묶어 파는 버튼, SalesPanel과 같음)</summary>
        public const CardRarity SpareMax = CardRarity.Rare;
        const string PcHint = "카드를 누르면 컴퓨터 판매 창으로"; // 12-04: 고르면 판매 · 진열 창으로 넘어감 (PcBinderSalesJump)

        BinderView binder;
        RectTransform panel;
        TMP_Text title, message;
        Button displayButton, sellButton, showcaseButton;
        TMP_Text sellLabel, slots, sticker, spareLabel;
        Button spareButton;
        Image[] domes;
        CardData shown;
        int countShown = -1;
        float spareArmedUntil = -1f;

        /// <summary>바인더 옆 판을 붙일지 (12-04 숨김)</summary>
        public static bool Enabled = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            // 12-04: 바인더에서 카드를 고르면 컴퓨터 판매 창으로 넘어가므로(PcBinderSalesJump) 옆 판은 붙이지 않음. 되살리려면 이 줄을 지움
            if (!PlayerPlatform.IsPc || !Enabled) return;
            foreach (BinderView b in FindObjectsByType<BinderView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (b.GetComponent<BinderSellBar>() == null) b.gameObject.AddComponent<BinderSellBar>();
        }

        void Start()
        {
            binder = GetComponent<BinderView>();
            Canvas canvas = GetComponentInParent<Canvas>();
            if (binder == null || canvas == null) { enabled = false; return; }
            Transform root = canvas.rootCanvas.transform;
            Build(root);
            Transform hint = root.Find("Hint"); // 바인더 아래 "카드를 누르면 선택"
            if (hint != null && hint.TryGetComponent(out TMP_Text h)) h.text = PcHint;
            binder.CardSelected += OnSelected;
        }

        void OnDestroy()
        {
            if (binder != null) binder.CardSelected -= OnSelected;
        }

        void Build(Transform root)
        {
            TMP_FontAsset font = WorldUiKit.KoreanFont;
            Image hit = WorldUiKit.AddImage(root, "QuickSellBar", Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0f)); // 빈 곳 클릭이 뒤로 새지 않게
            panel = (RectTransform)hit.transform;
            panel.anchorMin = panel.anchorMax = new Vector2(0f, 0.5f);
            panel.pivot = new Vector2(1f, 0.5f);
            panel.anchoredPosition = new Vector2(-Gap, 0f);
            panel.sizeDelta = new Vector2(PanelW, PanelH);
            WorldUiKit.AddImage(panel, "Background", Vector2.zero, Vector2.one, UiTheme.Kraft); // 맨 뒤 (ApplyPanel이 없으면 맨 앞에 만들어 글자를 덮음)

            slots = PcUiTone.Label(panel, "Slots", new Vector2(0.1f, 0.865f), new Vector2(0.9f, 0.925f), 16f, UiTheme.SubText);
            title = WorldUiKit.AddText(panel, "Title", "", new Vector2(0.1f, 0.69f), new Vector2(0.9f, 0.86f), 24f, UiTheme.Text, font);
            title.enableAutoSizing = true;
            title.fontSizeMin = 15f;
            title.fontSizeMax = 24f;
            domes = BinderSellBarLook.DomeRow(panel, new Vector2(0.1f, 0.63f), new Vector2(0.38f, 0.675f));
            sticker = BinderSellBarLook.PriceSticker(panel, new Vector2(0.6f, 0.625f), new Vector2(0.9f, 0.68f));
            displayButton = MakeButton(panel, "판매 등록", 0.51f, OnDisplay);
            sellButton = MakeButton(panel, "바로 팔기", 0.40f, OnSell);
            sellLabel = sellButton.GetComponentInChildren<TMP_Text>();
            showcaseButton = MakeButton(panel, "진열장에 세우기", 0.29f, OnShowcase);
            spareButton = MakeButton(panel, "", 0.18f, OnSpare);
            spareLabel = spareButton.GetComponentInChildren<TMP_Text>();
            message = WorldUiKit.AddText(panel, "Message", "", new Vector2(0.1f, 0.04f), new Vector2(0.9f, 0.17f), 17f, UiTheme.SubText, font);
            message.enableAutoSizing = true;
            message.fontSizeMin = 12f;
            message.fontSizeMax = 17f;

            // 시안 클립보드: 나무 판 + 크림 종이 + 집게 (글자는 잉크색으로 바뀜) + 잉크 테
            UiSkin.ApplyPanel(panel, UiSurface.Clipboard);
            Transform bg = panel.Find("Background"), sheet = panel.Find("Sheet");
            if (bg != null) PcMockupDress.InkFrame((RectTransform)bg, 5f, 18f);
            if (sheet != null) PcMockupDress.InkFrame((RectTransform)sheet, 3f, 6f);
            UiSkin.StyleButton(displayButton, UiButtonKind.Normal);
            UiSkin.StyleButton(sellButton, UiButtonKind.Paper);
            UiSkin.StyleButton(showcaseButton, UiButtonKind.Paper);
            UiSkin.StyleButton(spareButton, UiButtonKind.Paper);
            foreach (Button b in new[] { displayButton, sellButton, showcaseButton, spareButton }) PcUiTone.AddRim(b);
            slots.color = UiTheme.InkSoft;
            title.color = UiTheme.Ink;
            message.color = UiTheme.InkSoft;
            panel.gameObject.SetActive(false);
        }

        static Button MakeButton(RectTransform parent, string text, float bottom, UnityEngine.Events.UnityAction onClick)
        {
            Button b = WorldUiKit.AddButton(parent, text, new Vector2(0.08f, bottom), new Vector2(0.92f, bottom + ButtonH), WorldUiKit.KoreanFont);
            TMP_Text label = b.GetComponentInChildren<TMP_Text>();
            label.fontSize = 22f;
            label.enableAutoSizing = true;
            label.fontSizeMin = 14f;
            label.fontSizeMax = 22f;
            b.onClick.AddListener(onClick);
            return b;
        }

        void OnSelected(CardData card)
        {
            message.text = "";
            countShown = -1;
            spareArmedUntil = -1f;
        }

        // 바인더를 PC 화면 보기로 보고 있고 카드를 골랐을 때만 보임
        void LateUpdate()
        {
            CardData card = binder.SelectedCard;
            bool show = card != null && PcBinderNav.IsViewing(binder);
            if (panel.gameObject.activeSelf != show) panel.gameObject.SetActive(show);
            if (!show) return;
            GameContext ctx = GameContext.Instance;
            if (ctx == null || ctx.Session == null) return;
            GameSession s = ctx.Session;
            if (spareArmedUntil > 0f && Time.unscaledTime > spareArmedUntil) { spareArmedUntil = -1f; message.text = ""; countShown = -1; }
            int count = s.Collection.CountOf(card.id);
            if (card == shown && count == countShown) return;
            shown = card;
            countShown = count;
            string sub = PcMockupDress.SubOnLight;
            slots.text = SlotsText(s.SalesDisplay.Count, ctx.Sales.SlotCount(s), s.Showcase.Count, ctx.Upgrades.ShowcaseSlots(s.Upgrades));
            BinderSellBarLook.ShowDomes(domes, card.rarity);
            title.text = $"<b>{card.displayName}</b>\n<size=78%><color={sub}>{RarityName(card.rarity)} · 보유 {count}장</color></size>";
            int price = ctx.Sales.InstantPrice(card, ctx.Session);
            sticker.transform.parent.gameObject.SetActive(price > 0);
            sticker.text = price > 0 ? MoneyText.Format(price) : "";
            spareLabel.text = spareArmedUntil > 0f ? "한 번 더 누르면 팔아요" : $"{RarityName(SpareMax)} 이하 여유분 정리";
            sellLabel.text = price > 0 ? $"바로 팔기  {MoneyText.Format(price)}" : "바로 팔기";
            displayButton.interactable = count > 0 && ctx.Sales.CanDisplay(card);
            sellButton.interactable = count > 0 && price > 0;
            showcaseButton.interactable = count > 0;
        }

        void OnDisplay()
        {
            GameContext ctx = GameContext.Instance;
            CardData card = binder.SelectedCard;
            if (ctx == null || card == null) return;
            DisplayResult r = ctx.Sales.Display(ctx.Session, card.id);
            if (r == DisplayResult.Ok) ctx.Events.RaiseHappened(GameMoment.SalesRegistered);
            Done(DisplayText(r, card.displayName, RarityName(ctx.Economy.minDisplayRarity)));
        }

        void OnSell()
        {
            GameContext ctx = GameContext.Instance;
            CardData card = binder.SelectedCard;
            if (ctx == null || card == null) return;
            bool sold = ctx.Sales.TrySellInstantly(ctx.Session, card.id, out int price);
            if (sold)
            {
                Sfx.Play(SoundId.MoneyIn, panel.position);
                ctx.Events.RaiseHappened(GameMoment.InstantSold);
            }
            Done(SellText(sold, card.displayName, price));
        }

        void OnShowcase()
        {
            GameContext ctx = GameContext.Instance;
            CardData card = binder.SelectedCard;
            if (ctx == null || card == null) return;
            CardCase box = CardCase.Instance;
            ShowcaseResult r = box != null ? box.Place(card) : ShowcaseRules.TryAdd(ctx.Session, card.id, ctx.Upgrades.ShowcaseSlots(ctx.Session.Upgrades));
            if (r == ShowcaseResult.Ok && box == null) Sfx.Play(SoundId.PileLand, panel.position);
            Done(ShowcaseText(r, card.displayName));
        }

        // 여유분 정리: 처음 누르면 견적(장수 · 금액), ConfirmSeconds 안에 한 번 더 누르면 팖 (SalesPanel 모두 팔기와 같은 방식)
        void OnSpare()
        {
            GameContext ctx = GameContext.Instance;
            if (ctx == null || ctx.Session == null) return;
            var spares = new SpareSales(ctx.Sales, ctx.Cards);
            string what = $"{RarityName(SpareMax)} 이하";
            float now = Time.unscaledTime;
            if (spareArmedUntil > 0f && now < spareArmedUntil - ConfirmSeconds + MinConfirmGap) return; // 한 번 누른 것이 두 번 들어옴
            if (spareArmedUntil < 0f || now > spareArmedUntil)
            {
                SpareQuote q = spares.Quote(ctx.Session, SpareMax);
                spareArmedUntil = q.Count > 0 && q.Total > 0 ? now + ConfirmSeconds : -1f;
                Done(SpareQuoteText(what, q.Count, q.Total));
                return;
            }
            spareArmedUntil = -1f;
            SpareResult r = ctx.ShopEconomy.SellSpares(spares, SpareMax, out int count, out int total);
            if (r == SpareResult.Ok) Sfx.Play(SoundId.MoneyIn, panel.position);
            Done(SpareText(r, what, count, total));
        }

        void Done(string text)
        {
            message.text = text;
            countShown = -1; // 보유 장수 · 버튼 다시 그림
        }

        string RarityName(CardRarity r)
        {
            CardRarityStyles styles = binder != null ? binder.Styles : null;
            return styles != null ? styles.Get(r).label : r.ToString();
        }

        // ---------------------------------------------------------------- 문구 (순수 계산)

        public static string DisplayText(DisplayResult r, string name, string minRarity)
        {
            switch (r)
            {
                case DisplayResult.Ok: return $"{name} 판매 등록 완료!\n가게 판매대에 나가요";
                case DisplayResult.RarityTooLow: return $"판매 등록은 {minRarity} 이상만 돼요";
                case DisplayResult.DisplayFull: return "판매 등록 칸이 가득 찼어요";
                case DisplayResult.NotOwned: return "가진 카드가 없어요";
                default: return "판매 등록할 수 없는 카드예요";
            }
        }

        public static string SellText(bool sold, string name, int price) =>
            sold ? $"{name} 판매  {MoneyText.Signed(price)}" : "낱장으로는 팔 수 없어요\n(아래 여유분 정리로 묶어 팔아요)";

        public static string SlotsText(int displayed, int displaySlots, int showcased, int showcaseSlots) =>
            $"판매 등록 <b>{displayed} / {displaySlots}칸</b>  ·  진열장 <b>{showcased} / {showcaseSlots}칸</b>";

        /// <summary>여유분 견적 (첫 번째 누름)</summary>
        public static string SpareQuoteText(string what, int count, int total) =>
            count <= 0 ? $"{what} 여유분이 없어요\n(카드마다 1장은 남겨요)" :
            total <= 0 ? $"{what} 여유분 {count}장은 값이 없어요" :
            $"{what} 여유분 {count}장  {MoneyText.Signed(total)}\n한 번 더 누르면 팔아요 (카드마다 1장 남김)";

        /// <summary>여유분 정리 결과 (두 번째 누름)</summary>
        public static string SpareText(SpareResult r, string what, int count, int total) =>
            r == SpareResult.Ok ? $"{what} 여유분 {count}장 판매  {MoneyText.Signed(total)}" :
            r == SpareResult.WorthZero ? $"{what} 여유분은 값이 없어요" : $"{what} 여유분이 없어요";

        public static string ShowcaseText(ShowcaseResult r, string name)
        {
            switch (r)
            {
                case ShowcaseResult.Ok: return $"{name}을(를) 진열장에 세웠어요!";
                case ShowcaseResult.Full: return "진열장이 가득 찼어요\n(슬라임 홈쇼핑에서 늘릴 수 있어요)";
                default: return "진열할 카드가 없어요\n(판매 등록 중인 카드는 빼고)";
            }
        }
    }
}
