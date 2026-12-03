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
    /// 일은 <see cref="SalesRules"/> · <see cref="ShowcaseRules"/>(CardCase가 있으면 날아가 꽂힘) 그대로, 문구는 순수 계산(<see cref="DisplayText"/> 등, BinderSellBarTests).
    /// 씬은 고치지 않음: 씬이 열리면 PC에서 바인더마다 스스로 붙습니다.
    /// </summary>
    public sealed class BinderSellBar : MonoBehaviour
    {
        const float PanelW = 290f, PanelH = 440f, Gap = 24f;
        const string PcHint = "카드를 누르면 옆에서 바로 판매 · 진열";

        BinderView binder;
        RectTransform panel;
        TMP_Text title, message;
        Button displayButton, sellButton, showcaseButton;
        TMP_Text sellLabel;
        CardData shown;
        int countShown = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (!PlayerPlatform.IsPc) return;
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

            title = WorldUiKit.AddText(panel, "Title", "", new Vector2(0.1f, 0.66f), new Vector2(0.9f, 0.9f), 24f, UiTheme.Text, font);
            displayButton = MakeButton(panel, "판매 등록", 0.50f, OnDisplay);
            sellButton = MakeButton(panel, "바로 팔기", 0.35f, OnSell);
            sellLabel = sellButton.GetComponentInChildren<TMP_Text>();
            showcaseButton = MakeButton(panel, "진열장에 세우기", 0.20f, OnShowcase);
            message = WorldUiKit.AddText(panel, "Message", "", new Vector2(0.1f, 0.05f), new Vector2(0.9f, 0.19f), 18f, UiTheme.SubText, font);

            // 시안 클립보드: 나무 판 + 크림 종이 + 집게 (글자는 잉크색으로 바뀜) + 잉크 테
            UiSkin.ApplyPanel(panel, UiSurface.Clipboard);
            Transform bg = panel.Find("Background"), sheet = panel.Find("Sheet");
            if (bg != null) PcMockupDress.InkFrame((RectTransform)bg, 5f, 18f);
            if (sheet != null) PcMockupDress.InkFrame((RectTransform)sheet, 3f, 6f);
            UiSkin.StyleButton(displayButton, UiButtonKind.Normal);
            UiSkin.StyleButton(sellButton, UiButtonKind.Paper);
            UiSkin.StyleButton(showcaseButton, UiButtonKind.Paper);
            title.color = UiTheme.Ink;
            message.color = UiTheme.InkSoft;
            panel.gameObject.SetActive(false);
        }

        static Button MakeButton(RectTransform parent, string text, float bottom, UnityEngine.Events.UnityAction onClick)
        {
            Button b = WorldUiKit.AddButton(parent, text, new Vector2(0.08f, bottom), new Vector2(0.92f, bottom + 0.13f), WorldUiKit.KoreanFont);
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
            int count = ctx.Session.Collection.CountOf(card.id);
            if (card == shown && count == countShown) return;
            shown = card;
            countShown = count;
            string sub = PcMockupDress.SubOnLight;
            title.text = $"<size=70%><color={sub}>진열대 등록 · 바로 판매</color></size>\n<b>{card.displayName}</b>\n<size=78%><color={sub}>{RarityName(card.rarity)} · 보유 {count}장</color></size>";
            int price = ctx.Sales.InstantPrice(card, ctx.Session);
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
            sold ? $"{name} 판매  {MoneyText.Signed(price)}" : "낱장으로는 팔 수 없어요\n(모니터 \"판매 · 진열\"에서 묶어 팔기)";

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
