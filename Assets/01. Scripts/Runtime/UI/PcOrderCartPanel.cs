using System;
using System.Collections.Generic;
using System.Text;
using CardShop.Cards;
using CardShop.Core;
using CardShop.Logic;
using CardShop.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardShop.UI
{
    /// <summary>
    /// PC 전용: SlimeOS "슬라임 홈쇼핑" 창 오른쪽에 장바구니 · 배송 관리 칸을 붙입니다 (UIUX 개선안 3번 화면, DEC-052).
    /// - 상품 칸마다 [담기 ⇄ 빼기] (가격 버튼 = 바로 주문은 그대로), 오른쪽 칸에 담은 목록 · 총 발주 금액 · 주문 후 예상 잔액 · [일괄 발주하기]
    /// - 아래에 주문한 분야의 "주문함 → 도착 → 개봉함" 띠
    /// 규칙은 순수 C#(<see cref="OrderCart"/> · <see cref="OrderSteps"/>) · 돈은 <see cref="ShopEconomy.CheckoutCart"/> 그대로라 VR과 같은 상태를 바꿉니다.
    /// VR 모니터는 이 칸이 없고 상품 칸도 원래 폭 그대로 (PcSlimeOsLayer가 PC에서만 붙임). 새 단축키 없음 — 모니터 화면 보기의 왼쪽 클릭.
    /// </summary>
    public sealed class PcOrderCartPanel : MonoBehaviour
    {
        const float Split = 0.655f;   // 상품 칸 · 상태 줄이 쓰는 왼쪽 몫 (창 너비 대비)
        const float ColLeft = 0.675f, ColRight = 0.975f, ColBottom = 0.03f, ColTop = 0.885f;
        const int MaxRows = 5, MaxDeliveries = 3;
        const float RefreshSeconds = 0.25f;

        struct Quick
        {
            public UpgradeKind kind;
            public Button buy, toggle;
            public TMP_Text label;
        }

        readonly OrderCart cart = new OrderCart();
        readonly List<Quick> quick = new List<Quick>();
        readonly TMP_Text[] rows = new TMP_Text[MaxRows];
        readonly Button[] removeButtons = new Button[MaxRows];
        GameObject content;
        TMP_Text empty, summary, message, deliveries, checkoutLabel;
        Button checkout;
        string messageText = "";
        float nextRefresh;

        /// <summary>마켓 창(캔버스 루트)에 붙임. 이미 붙어 있으면 그것을 돌려줌</summary>
        public static PcOrderCartPanel Attach(MarketScreen market)
        {
            if (market == null || market.transform.childCount == 0) return null;
            if (market.TryGetComponent(out PcOrderCartPanel existing)) return existing;
            var panel = market.gameObject.AddComponent<PcOrderCartPanel>();
            panel.Build(market.transform.GetChild(0));
            return panel;
        }

        void Build(Transform c)
        {
            content = c.gameObject;
            TMP_FontAsset font = WorldUiKit.KoreanFont;
            // 1) 상품 칸 · 상태 줄을 왼쪽으로 좁힘 (비율 앵커라 x만 줄이면 됨), 칸마다 [담기]
            foreach (Transform child in c)
            {
                if (!(child is RectTransform rt)) continue;
                bool card = child.name.StartsWith("Card_", StringComparison.Ordinal);
                if (!card && child.name != "Status" && child.name != "Message") continue;
                rt.anchorMin = new Vector2(rt.anchorMin.x * Split, rt.anchorMin.y);
                rt.anchorMax = new Vector2(rt.anchorMax.x * Split, rt.anchorMax.y);
                if (card && Enum.TryParse(child.name.Substring(5), out UpgradeKind kind)) AddQuick(child, kind, font);
            }

            // 2) 오른쪽 칸: 장바구니 · 합계 · 일괄 발주 · 배송 단계
            Image col = PcUiTone.Rounded(c, "PcCartColumn", new Vector2(ColLeft, ColBottom), new Vector2(ColRight, ColTop), PcUiTone.PanelDark, 10f);
            PcUiTone.Rim(col.transform, 3f, 10f);
            Transform t = col.transform;
            PcUiTone.Label(t, "Header", new Vector2(0.06f, 0.92f), new Vector2(0.94f, 0.99f), 26f, UiTheme.SoftGold).text = PcOrderCartText.Header;
            const float rowTop = 0.9f, rowH = 0.062f;
            for (int i = 0; i < MaxRows; i++)
            {
                float y1 = rowTop - i * rowH, y0 = y1 - rowH + 0.008f;
                Image bg = PcUiTone.Rounded(t, "Row" + i, new Vector2(0.05f, y0), new Vector2(0.95f, y1), PcUiTone.Post, 6f);
                rows[i] = PcUiTone.Label(bg.transform, "Text", new Vector2(0.05f, 0f), new Vector2(0.7f, 1f), 20f, UiTheme.SoftText);
                int index = i;
                removeButtons[i] = WorldUiKit.AddButton(bg.transform, "빼기", new Vector2(0.73f, 0.12f), new Vector2(0.97f, 0.88f), font);
                removeButtons[i].GetComponentInChildren<TMP_Text>().fontSize = 17f;
                PcUiTone.StyleButton(removeButtons[i], PcButtonKind.Cream);
                removeButtons[i].onClick.AddListener(() => OnRemove(index));
            }
            empty = PcUiTone.Label(t, "Empty", new Vector2(0.06f, rowTop - rowH * 2f), new Vector2(0.94f, rowTop), 19f, UiTheme.SoftSub);
            empty.alignment = TextAlignmentOptions.Center;
            empty.text = PcOrderCartText.EmptyCart;

            summary = PcUiTone.Label(t, "Summary", new Vector2(0.06f, 0.45f), new Vector2(0.94f, 0.57f), 21f, UiTheme.SoftText);
            Image dash = WorldUiKit.AddImage(t, "SummaryLine", new Vector2(0.06f, 0.575f), new Vector2(0.94f, 0.578f), new Color(1f, 1f, 1f, 0.18f));
            dash.raycastTarget = false;
            checkout = WorldUiKit.AddButton(t, PcOrderCartText.CheckoutLabel(default), new Vector2(0.06f, 0.36f), new Vector2(0.94f, 0.44f), font);
            checkoutLabel = checkout.GetComponentInChildren<TMP_Text>();
            checkoutLabel.fontSize = 24f;
            PcUiTone.StyleButton(checkout, PcButtonKind.Pink);
            checkout.onClick.AddListener(OnCheckout);
            message = PcUiTone.Label(t, "Message", new Vector2(0.06f, 0.285f), new Vector2(0.94f, 0.355f), 17f, UiTheme.SoftGold);
            message.alignment = TextAlignmentOptions.Center;

            Image line = WorldUiKit.AddImage(t, "DeliveryLine", new Vector2(0.06f, 0.277f), new Vector2(0.94f, 0.28f), new Color(1f, 1f, 1f, 0.18f));
            line.raycastTarget = false;
            PcUiTone.Label(t, "DeliveryHeader", new Vector2(0.06f, 0.215f), new Vector2(0.94f, 0.27f), 20f, UiTheme.SoftGold).text = "배송 단계";
            deliveries = PcUiTone.Label(t, "Deliveries", new Vector2(0.06f, 0.02f), new Vector2(0.94f, 0.215f), 18f, UiTheme.SoftText);
            deliveries.alignment = TextAlignmentOptions.TopLeft;

            cart.Changed += Refresh;
            Refresh();
        }

        void AddQuick(Transform card, UpgradeKind kind, TMP_FontAsset font)
        {
            Button buy = card.GetComponentInChildren<Button>(true);
            if (buy == null) return;
            var buyRt = (RectTransform)buy.transform;
            buyRt.anchorMax = new Vector2(0.6f, buyRt.anchorMax.y);
            Button toggle = WorldUiKit.AddButton(card, "담기", new Vector2(0.64f, buyRt.anchorMin.y), new Vector2(0.94f, buyRt.anchorMax.y), font);
            TMP_Text label = toggle.GetComponentInChildren<TMP_Text>();
            label.fontSize = 20f;
            PcUiTone.StyleButton(toggle, PcButtonKind.Purple);
            toggle.onClick.AddListener(() => OnToggle(kind));
            quick.Add(new Quick { kind = kind, buy = buy, toggle = toggle, label = label });
        }

        void OnDestroy() => cart.Changed -= Refresh;

        void Update()
        {
            if (content == null || !content.activeInHierarchy || Time.unscaledTime < nextRefresh) return;
            Refresh(); // 초인종(주문함 → 도착) · 상자 열기(개봉함) · 가격 버튼으로 바로 산 것을 따라감
        }

        void OnToggle(UpgradeKind kind)
        {
            GameContext ctx = GameContext.Instance;
            if (ctx == null || ctx.Session == null) return;
            BuyResult r = cart.Toggle(ctx.Upgrades, ctx.Session, kind);
            bool ok = r == BuyResult.Ok || r == BuyResult.NotEnoughMoney;
            messageText = ok ? "" : PcOrderCartText.ToggleDenied(r, NameOf(ctx, kind));
            Sfx.Play(ok ? SoundId.UiClick : SoundId.UiDeny, transform.position);
            Refresh();
        }

        void OnRemove(int index)
        {
            GameContext ctx = GameContext.Instance;
            if (ctx == null || ctx.Session == null || index >= cart.Count) return;
            cart.Toggle(ctx.Upgrades, ctx.Session, cart.Kinds[index]);
            Sfx.Play(SoundId.UiClick, transform.position);
        }

        void OnCheckout()
        {
            GameContext ctx = GameContext.Instance;
            if (ctx == null || ctx.Session == null) return;
            CartResult r = ctx.ShopEconomy.CheckoutCart(cart, ctx.Upgrades, out List<UpgradeKind> ordered, out int total);
            messageText = PcOrderCartText.Result(r, ordered.Count, total);
            Sfx.Play(r == CartResult.Ok ? SoundId.PosPay : SoundId.UiDeny, transform.position);
            Refresh();
        }

        void Refresh()
        {
            nextRefresh = Time.unscaledTime + RefreshSeconds;
            GameContext ctx = GameContext.Instance;
            if (ctx == null || ctx.Session == null || summary == null) return;
            GameSession s = ctx.Session;
            UpgradeRules rules = ctx.Upgrades;
            if (cart.Prune(rules, s) > 0) return; // Changed → 다시 불림

            foreach (Quick q in quick)
            {
                BuyResult check = rules.Check(s, q.kind);
                bool inCart = cart.Contains(q.kind);
                bool usable = inCart || check == BuyResult.Ok || check == BuyResult.NotEnoughMoney;
                q.label.text = PcOrderCartText.ToggleLabel(inCart, usable);
                q.toggle.interactable = usable;
                PcUiTone.AddRim(q.buy); // 마켓이 가격 버튼을 다시 칠해도 테 · 두께 색을 시안대로
            }

            for (int i = 0; i < MaxRows; i++)
            {
                bool has = i < cart.Count;
                GameObject row = rows[i].transform.parent.gameObject;
                if (row.activeSelf != has) row.SetActive(has);
                if (!has) continue;
                UpgradeKind kind = cart.Kinds[i];
                UpgradeCatalog.Level next = rules.NextLevel(s.Upgrades, kind);
                rows[i].text = PcOrderCartText.Row(NameOf(ctx, kind), next != null ? next.price : 0);
            }
            empty.gameObject.SetActive(cart.Count == 0);

            CartQuote quote = cart.Quote(rules, s);
            summary.text = PcOrderCartText.Summary(quote);
            checkoutLabel.text = PcOrderCartText.CheckoutLabel(quote);
            checkout.interactable = quote.Count > 0;
            message.text = messageText;

            var sb = new StringBuilder();
            int n = 0;
            if (rules.Catalog.tracks != null)
                foreach (UpgradeCatalog.Track track in rules.Catalog.tracks)
                {
                    OrderStep step = OrderSteps.Of(s.Upgrades, track.kind, RoomUpgradeView.OnTheWay(track.kind));
                    if (step == OrderStep.None || n >= MaxDeliveries) continue;
                    if (n > 0) sb.Append('\n');
                    sb.Append(PcOrderCartText.Delivery(track.displayName, step));
                    n++;
                }
            deliveries.text = n > 0 ? sb.ToString() : $"<color={PcUiTone.MutedHex}>{PcOrderCartText.NoDelivery}</color>";
        }

        static string NameOf(GameContext ctx, UpgradeKind kind) => ctx.Upgrades.Catalog.Get(kind)?.displayName ?? kind.ToString();
    }
}
